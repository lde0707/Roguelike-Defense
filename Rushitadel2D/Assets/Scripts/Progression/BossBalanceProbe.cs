#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Linq;using System.Reflection;
using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;
using Rushitadel.Combat;using Rushitadel.Player;using Rushitadel.Presentation;using Rushitadel.Progression;
public static class BossBalanceValidation
{
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("BossBalance",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BossBalance",false)){SessionState.SetBool("BossBalance",false);new GameObject("Boss balance regression").AddComponent<BossBalanceProbe>();}};}
}
public sealed class BossBalanceProbe:MonoBehaviour
{
 static string Folder => Path.GetFullPath(Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT") ?? Path.Combine(Application.dataPath,"../../output/boss-balance-validation"));
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 int failures,checks;
 void Awake(){DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Folder);RunStore.TestDirectory=Path.Combine(Folder,"regression-saves");Application.runInBackground=true;Application.logMessageReceived+=(m,s,t)=>{if((t==LogType.Error||t==LogType.Exception)&&!m.StartsWith("Curl error")&&!s.Contains("UnityEditor.Search")){failures++;File.AppendAllText(Path.Combine(Folder,"regression-errors.txt"),m+"\n"+s+"\n");}};}
 void Check(bool ok,string text){checks++;if(!ok)failures++;File.AppendAllText(Path.Combine(Folder,"regression.txt"),(ok?"PASS ":"FAIL ")+text+"\n");}
 IEnumerator Load(int theme,int stage){Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=stage,runId=Guid.NewGuid().ToString()};SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();var d=CampaignDirector.Instance;d.enabled=false;foreach(var t in PlayerHealth.Instance.GetComponentsInChildren<TowerController>())t.enabled=false;PlayerHealth.Instance.RestoreHealth(30);typeof(CampaignDirector).GetMethod("BeginBoss",Flags).Invoke(d,null);d.Boss.StopAllCoroutines();yield return null;}
 IEnumerator Start(){File.WriteAllText(Path.Combine(Folder,"regression.txt"),"");
 Check(Mathf.Approximately(BossBalance.TargetSeconds,60f),"one-minute target");
 Check(BossBalance.OpeningHealth<=8000f && BossBalance.Health<=7000f,"one-minute stage health budget");
 for(int stage=1;stage<=3;stage+=2)for(int theme=0;theme<4;theme++){
 yield return Load(theme,stage);var b=CampaignDirector.Instance.Boss;var emitted=b.FireAt(b.transform.position,Vector2.up,b.OrbAsset);Check(emitted!=null && (float)typeof(EnemyProjectileController).GetField("damage",Flags).GetValue(emitted)<=6f,"sustained boss bullet damage "+theme);var sockets=(System.Collections.Generic.List<Transform>)typeof(CampaignBoss).GetField("sockets",Flags).GetValue(b);var laser=(BossLaser)typeof(CampaignBoss).GetMethod("Laser",Flags).Invoke(b,new object[]{sockets[0],b.Kind==BossKind.Twins?"Twins/06-hydro-laser":b.Kind==BossKind.Butterfly?"Butterfly/06-boss-laser":b.Kind==BossKind.Lava?"Lava/07-palm-laser":"Ice/06-ring-laser",Vector2.down,.28f,1.4f,0f,null,1.25f});Check(laser!=null && laser.WindupSeconds/CombatTempo.SpeedMultiplier>=.849f,"boss laser reaction window "+theme);Destroy(laser.gameObject);Check(PlayerHealth.Instance.CurrentHealth==PlayerHealth.Instance.MaximumHealth,"full HP boss entry "+theme+"/"+stage);
 var target=b.Kind==BossKind.Twins?b.TwinHealth(0):b.Health;float initial=target.CurrentHealth;float aggregate=b.Health.CurrentHealth;
 var shot=new GameObject("Power regression").AddComponent<PlayerProjectileController>();shot.transform.position=target.transform.position;shot.LaunchArea(Vector3.up,target.transform.position,1);
 var damage=typeof(PlayerProjectileController).GetMethod("DamageTarget",Flags);
 damage.Invoke(shot,new object[]{target,target.transform.position});
 float applied=initial-target.CurrentHealth;
 Check(target.IsAlive&&applied>0&&applied<=initial*.05f,"boss center power bounded "+theme+"/"+stage+" damage="+applied);
 Check(Mathf.Abs(aggregate-b.Health.CurrentHealth-applied)<.01f,"boss aggregate charged once "+theme+"/"+stage);
 if(target.IsAlive){float before=target.CurrentHealth;damage.Invoke(shot,new object[]{target,target.transform.position+Vector3.right*shot.ImpactRadius});float edge=before-target.CurrentHealth;Check(edge>0&&edge<=applied&&edge<=initial*.05f,"boss rim power bounded "+theme+"/"+stage+" damage="+edge);}
 Destroy(shot.gameObject);b.Health.ConfigureRun(initial*(b.Kind==BossKind.Twins?2:1),0,true);b.Health.TakeDamage(b.Health.MaximumHealth*.3f);Check(b.Phase==1,"70 percent phase boundary "+theme);b.Health.TakeDamage(b.Health.MaximumHealth*.35f);Check(b.Phase==2,"35 percent phase boundary "+theme);
 }
 yield return Load(3,2);var twins=CampaignDirector.Instance.Boss;var left=twins.TwinHealth(0);var right=twins.TwinHealth(1);
 for(int i=0;i<1000&&left.IsAlive;i++)left.TakeDamage(33.55f);
 Check(!left.IsAlive&&right.IsAlive&&twins.Health.IsAlive,"one twin death preserves the other body");
 for(int i=0;i<1000&&right.IsAlive;i++)right.TakeDamage(33.55f);
 Check(!left.IsAlive&&!right.IsAlive&&!twins.Health.IsAlive,"fractional upgraded hits complete twins without residual HP="+twins.Health.CurrentHealth.ToString("G9"));
 var normal=new GameObject("ordinary regression").AddComponent<EnemyController>();normal.ConfigureRun(2000,0,true);var power=new GameObject("ordinary power").AddComponent<PlayerProjectileController>();power.transform.position=Vector3.zero;power.LaunchArea(Vector3.up,Vector3.zero,1);typeof(PlayerProjectileController).GetMethod("DamageTarget",Flags).Invoke(power,new object[]{normal,Vector3.zero});Check(!normal.IsAlive,"ordinary center execute retained");
 File.AppendAllText(Path.Combine(Folder,"regression.txt"),"FINISHED checks="+checks+" failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);
 }
}
#endif
