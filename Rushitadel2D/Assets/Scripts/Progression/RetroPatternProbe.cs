#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Reflection;using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;using Rushitadel.Combat;using Rushitadel.Progression;using Rushitadel.Player;using Rushitadel.Presentation;
public static class RetroPatternValidation{
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("RetroProbe",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("RetroProbe",false)){SessionState.SetBool("RetroProbe",false);new GameObject("Retro pattern audit").AddComponent<RetroPatternProbe>();}};}
}
public sealed class RetroPatternProbe:MonoBehaviour{
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 string Folder=>Path.GetFullPath(Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT") ?? Path.Combine(Application.dataPath,"../../output/retro-pattern-validation"));int failures;bool full;
 void Awake(){DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Folder);full=Environment.GetCommandLineArgs().ContainsValue("--full-patterns");RunStore.TestDirectory=Path.Combine(Folder,"saves");Application.runInBackground=true;Application.logMessageReceived+=(m,s,t)=>{if((t==LogType.Exception||t==LogType.Error)&&!m.StartsWith("Curl error")&&!s.Contains("UnityEditor.Search")){failures++;File.AppendAllText(Path.Combine(Folder,"errors.txt"),m+s+"\n");}};}
 void Check(bool ok,string label){if(!ok)failures++;File.AppendAllText(Path.Combine(Folder,"patterns.txt"),(ok?"PASS ":"FAIL ")+label+"\n");}
 IEnumerator Start(){bool one=Environment.GetCommandLineArgs().ContainsValue("--one-twin");File.WriteAllText(Path.Combine(Folder,"patterns.txt"),"");for(int theme=one?3:0;theme<4;theme++)for(int phase=0;phase<(full&&!one?3:1);phase++)for(int p=0;p<(full?13:1);p++){
 Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=phase+1,runId=Guid.NewGuid().ToString()};SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();var d=CampaignDirector.Instance;d.enabled=false;foreach(var t in PlayerHealth.Instance.GetComponentsInChildren<TowerController>())t.enabled=false;typeof(CampaignDirector).GetMethod("BeginBoss",Flags).Invoke(d,null);var b=d.Boss;b.StopAllCoroutines();b.PreviewPhase=phase;if(one)b.TwinHealth(0).TakeDamage(b.TwinHealth(0).MaximumHealth);
 string name=p>=10?"ObjectPattern":p>=7?"BarragePattern":p>=5?"AnimatedPattern":b.Kind.ToString();var routine=(IEnumerator)typeof(CampaignBoss).GetMethod(name,Flags).Invoke(b,new object[]{p>=10?p-10:p});bool done=false;b.StartCoroutine(Observe(routine,()=>done=true));yield return new WaitForSeconds(.65f);Check(b.ShotsFired==0&&b.LasersFired==0,"windup "+theme+"/"+phase+"/"+p);
 if(full){var prop=typeof(CampaignBoss).GetProperty("RetroSafeX");float x=(float)prop.GetValue(b);var player=PlayerHealth.Instance;player.transform.position=new Vector3(x,Camera.main.transform.position.y-1,0);float hp=player.CurrentHealth;float start=Time.time;Time.timeScale=5;while(!done&&Time.time-start<30)yield return null;yield return new WaitForSeconds(3);Check(b.ShotsFired+b.LasersFired>0,"emission "+theme+"/"+phase+"/"+p);Check(done,"completion "+theme+"/"+phase+"/"+p);Check(player.CurrentHealth>=hp,"escape lane "+theme+"/"+phase+"/"+p+" loss="+(hp-player.CurrentHealth));}
 }
 File.AppendAllText(Path.Combine(Folder,"patterns.txt"),"FINISHED failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);}
 IEnumerator Observe(IEnumerator r,Action end){yield return r;end();}
}
static class RetroProbeArgs{public static bool ContainsValue(this string[] args,string value)=>Array.IndexOf(args,value)>=0;}
#endif
