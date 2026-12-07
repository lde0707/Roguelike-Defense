#if UNITY_EDITOR
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection;
using UnityEngine; using UnityEngine.SceneManagement; using UnityEditor; using UnityEditor.SceneManagement;
using Rushitadel.Combat; using Rushitadel.Progression; using Rushitadel.Player; using Rushitadel.Presentation;
public static class BossRhythmValidation {
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("BossRhythm",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod] static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BossRhythm",false)){SessionState.SetBool("BossRhythm",false);new GameObject("Boss rhythm validation").AddComponent<BossRhythmProbe>();}};}
}
public sealed class BossRhythmProbe:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 string folder; int failures;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT");Directory.CreateDirectory(folder);RunStore.TestDirectory=Path.Combine(folder,"saves");Application.runInBackground=true;}
 void Check(bool ok,string text){if(!ok)failures++;File.AppendAllText(Path.Combine(folder,"results.txt"),(ok?"PASS ":"FAIL ")+text+"\n");}
 IEnumerator Start(){
 bool one=Array.IndexOf(Environment.GetCommandLineArgs(),"--one-twin")>=0; for(int theme=one?3:0;theme<4;theme++)for(int phase=0;phase<3;phase++){
 Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=phase+1,runId=Guid.NewGuid().ToString(),campaign=new CampaignState{phase=RunPhase.Boss}};
 SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();var director=CampaignDirector.Instance;director.enabled=false;var boss=director.Boss;boss.StopAllCoroutines();boss.PreviewPhase=phase;if(one)boss.TwinHealth(0).TakeDamage(boss.TwinHealth(0).MaximumHealth);
 var player=PlayerHealth.Instance;foreach(var t in player.GetComponentsInChildren<TowerController>())t.enabled=false;
 player.transform.position=new Vector3(Camera.main.transform.position.x,Camera.main.transform.position.y-2,0);
 bool done=false;boss.StartCoroutine(Observe((IEnumerator)typeof(CampaignBoss).GetMethod("RetroPattern",F).Invoke(boss,new object[]{5}),()=>done=true));
 var seen=new HashSet<BossLaser>();var previous=new Dictionary<BossLaser,bool>();var lengths=new Dictionary<BossLaser,float>();int pulses=0;float elapsed=0;bool aimed=true,warning=true,length=true;Time.timeScale=3;
 while(!done&&elapsed<25){yield return null;elapsed+=Time.deltaTime;
 foreach(var laser in FindObjectsByType<BossLaser>(FindObjectsSortMode.None)){
 var id=laser;if(seen.Add(id)){
 Vector2 heading=(Vector2)typeof(BossLaser).GetField("heading",F).GetValue(laser);Vector2 expected=((Vector2)player.transform.position-(Vector2)laser.Socket.position).normalized;
 aimed &= Vector2.Dot(heading,expected)>.98f;warning &= laser.WindupSeconds/Rushitadel.Combat.CombatTempo.SpeedMultiplier>=.85f;
 }
 bool was=previous.TryGetValue(id,out var v)&&v;if(laser.IsDamaging&&!was)pulses++;previous[id]=laser.IsDamaging;
 if(laser.IsDamaging)lengths[id]=Mathf.Max(lengths.TryGetValue(id,out var distance)?distance:0,laser.Length);
 }
 }
 foreach(var distance in lengths.Values)length &= distance>3; string label=theme+"/"+phase;Check(done,label+" completes");Check(seen.Count==2,label+" both salvos emitted count="+seen.Count);Check(aimed,label+" lasers aim into player arena");Check(pulses==6,label+" six separated pulses actual="+pulses);Check(warning,label+" warning >=850ms");Check(length,label+" beam reaches arena");
 }
 Time.timeScale=1;File.AppendAllText(Path.Combine(folder,"results.txt"),"FINISHED failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);
 }
 IEnumerator Observe(IEnumerator routine,Action done){yield return routine;done();}
}
#endif
