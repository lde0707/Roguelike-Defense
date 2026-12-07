#if UNITY_EDITOR
using System;using System.Collections;using System.Collections.Generic;using System.IO;using System.Linq;using System.Reflection;
using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;
using Rushitadel.Combat;using Rushitadel.Player;using Rushitadel.Presentation;using Rushitadel.Progression;
public static class BossDurationValidation
{
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("BossDuration",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BossDuration",false)){SessionState.SetBool("BossDuration",false);new GameObject("Boss duration benchmark").AddComponent<BossDurationProbe>();}};}
}
public sealed class BossDurationProbe:MonoBehaviour
{
 static string Folder => Path.GetFullPath(Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT") ?? Path.Combine(Application.dataPath,"../../output/boss-balance-validation"));
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 bool firing,reactive;int errors,shots,powers;float loss,lastHp;string file;
 void Awake(){DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Folder);RunStore.TestDirectory=Path.Combine(Folder,"duration-saves");GameSettings.StorageKey="Rushitadel.DurationProbe";GameSettings.Load();Application.runInBackground=true;Application.logMessageReceived+=(m,s,t)=>{if((t==LogType.Error||t==LogType.Exception)&&!m.StartsWith("Curl error")&&!s.Contains("UnityEditor.Search")){errors++;File.AppendAllText(Path.Combine(Folder,"duration-errors.txt"),m+"\n"+s+"\n");}};}
 void Upgrade(){var d=CampaignDirector.Instance;while(d.PendingAugments>0){bool ok=false;for(int slot=1;slot<=6&&!ok;slot++){if(d.State.turretForms[slot-1]==0){var opts=d.OfferedForms(slot);int selected=opts.FirstOrDefault(f=>!TurretForms.Support(f));ok=opts.Length>0&&d.ChooseTransformation(slot,selected>0?selected:opts[0]);}else if(!d.NeedsFirstForms){var opts=d.OfferedUpgrades(slot);ok=opts.Length>0?d.ChooseUpgrade(slot,opts[0]):d.ChooseCompletionReward(slot);}}if(!ok)break;}d.ReopenPage();}
 void BuyStatNodes(){var d=CampaignDirector.Instance;Time.timeScale=0;for(int attempt=0;attempt<160;attempt++){var nodes=d.State.playerWeb.nodes;int pick=Enumerable.Range(0,nodes.Length).Where(i=>d.CanBuyNode(i,out _)).OrderByDescending(i=>new[]{2,3,10,11,16,18,21,25,27,34}.Contains(nodes[i].upgrade)?1:0).ThenBy(i=>nodes[i].cost).DefaultIfEmpty(-1).First();if(pick<0||!d.BuyNode(pick))break;}if(!RandomPlayerWeb.Valid(d.State.playerWeb))throw new Exception("Invalid purchased web");Time.timeScale=1;}
 IEnumerator Start(){bool baseline=Environment.GetCommandLineArgs().Contains("--baseline"),survival=Environment.GetCommandLineArgs().Contains("--survival");bool strong=Environment.GetCommandLineArgs().Contains("--strong-build");reactive=survival;file=Path.Combine(Folder,baseline?"duration-baseline.csv":survival?"duration-survival.csv":strong?"duration-strong.csv":"duration-final.csv");File.WriteAllText(file,"kind,stage,initialHP,seconds,remainingHP,damageTaken,shots,powers,patterns,phases,forms,errors,upgrades,damageMultiplier,cadenceMultiplier,webNodes,spentXp\n");
 for(int stage=1;stage<=3;stage++){if(baseline&&stage==2||survival&&stage!=1||Environment.GetCommandLineArgs().Contains("--opening-only")&&stage!=1)continue;for(int theme=0;theme<4;theme++){if(Environment.GetCommandLineArgs().Contains("--twins-only")&&theme!=3)continue;
 firing=false;Time.timeScale=1;int xp=stage==1?400:stage==2?900:1300;if(strong)xp*=2;
 RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=stage,experience=xp,runId=Guid.NewGuid().ToString(),campaign=new CampaignState{phase=RunPhase.Boss}};
 SceneManager.LoadScene("inGame");yield return null;yield return null;var d=CampaignDirector.Instance;d.enabled=false;Upgrade();if(strong)BuyStatNodes();GameFrontend.Instance.ShowBattle();
 var hp=PlayerHealth.Instance;if(!survival){hp.SetMaximumHealth(100000);hp.RestoreHealth(100000);}lastHp=hp.CurrentHealth;loss=0;shots=0;powers=0;
 var b=d.Boss;var kind=b.Kind;float initial=b.Health.MaximumHealth,begin=Time.time,limit=baseline?220:240;var phases=new HashSet<int>();var labels=new HashSet<string>();firing=true;Time.timeScale=4;Application.targetFrameRate=120;QualitySettings.vSyncCount=0;
 while(b!=null&&b.Health.IsAlive&&hp.IsAlive&&Time.time-begin<limit){phases.Add(b.Phase);labels.Add(b.PatternLabel);yield return null;}
 firing=false;string row=$"{kind},{stage},{initial},{Time.time-begin:F2},{(b!=null?b.Health.CurrentHealth:0):F1},{loss:F1},{shots},{powers},{labels.Count},{phases.Count},{string.Join("/",d.State.turretForms)},{errors},{d.State.turretUpgrades.Sum()},{RandomPlayerWeb.DamageMultiplier:F2},{RandomPlayerWeb.CadenceMultiplier:F2},{d.State.playerWeb.nodes.Count(n=>n.owned)},{d.State.spentXp}";File.AppendAllText(file,row+"\n");Debug.Log("DURATION "+row);
 if(!baseline&&!survival && (b!=null&&b.Health.IsAlive || !strong&&(Time.time-begin<45 || Time.time-begin>80))){errors++;Debug.LogError("One-minute duration outside 45-80 game seconds: "+row);}
 }}PlayerPrefs.DeleteKey(GameSettings.StorageKey);File.WriteAllText(file+".done","errors="+errors);EditorApplication.Exit(errors==0?0:1);}
 void LateUpdate(){if(!firing||PlayerHealth.Instance==null||!PlayerHealth.Instance.IsAlive)return;var h=PlayerHealth.Instance;float hp=h.CurrentHealth;if(hp<lastHp)loss+=lastHp-hp;lastHp=hp;
 var cam=Camera.main;Vector2 desired=new Vector2(Mathf.Sin(Time.time*.55f)*2.6f,cam.transform.position.y-.8f);Vector2 movement=Vector2.ClampMagnitude((desired-(Vector2)h.transform.position)*2,1);if(reactive)movement=Dodge(h,desired);typeof(PlayerController).GetField("moveInput",Flags).SetValue(h.GetComponent<PlayerController>(),movement);
 var target=EnemyRegistry.ActiveEnemies.Where(e=>e!=null&&e.IsAlive).OrderBy(e=>(e.transform.position-h.transform.position).sqrMagnitude).FirstOrDefault();if(target!=null){var screen=cam.WorldToScreenPoint(target.transform.position);if(h.GetComponent<PlayerAttackController>().TryFire(screen))shots++;if(h.GetComponent<PlayerPowerShotController>().TryFire(screen))powers++;}}
 Vector2 Dodge(PlayerHealth h,Vector2 desired)
 {
  Vector2 pos=h.transform.position,best=Vector2.zero;float bestCost=float.PositiveInfinity;
  var bullets=FindObjectsByType<EnemyProjectileController>(FindObjectsSortMode.None).Where(b=>b.IsAlive).Select(b=>(point:(Vector2)b.transform.position,velocity:b.Direction*(float)typeof(EnemyProjectileController).GetField("speed",Flags).GetValue(b)*CombatTempo.SpeedMultiplier)).ToArray();
  var beams=FindObjectsByType<BossLaser>(FindObjectsSortMode.None).Select(l=>l.GetComponent<LineRenderer>()).Where(l=>l!=null).ToArray();
  for(int n=0;n<9;n++)
  {
   Vector2 dir=n==8?Vector2.zero:new Vector2(Mathf.Cos(n*Mathf.PI/4),Mathf.Sin(n*Mathf.PI/4));float cost=0;
   foreach(float t in new[]{.15f,.3f,.5f})
   {
    Vector2 point=pos+dir*4.25f*t;
    if(Mathf.Abs(point.x)>4.5f||point.y<Camera.main.transform.position.y-3.5f||point.y>Camera.main.transform.position.y+.8f)cost+=10000;
    foreach(var bullet in bullets){if(bullet.velocity.sqrMagnitude<.01f)continue;float distance=(point-bullet.point-bullet.velocity*t).magnitude;cost+=80*Mathf.Exp(-distance*distance/ .5f);}
    foreach(var beam in beams){Vector2 start=beam.GetPosition(0),delta=(Vector2)beam.GetPosition(1)-start;float u=Mathf.Clamp01(Vector2.Dot(point-start,delta)/Mathf.Max(.001f,delta.sqrMagnitude));float distance=Vector2.Distance(point,start+delta*u);cost+=180*Mathf.Exp(-distance*distance/.3f);}
   }
   cost+=Vector2.Distance(pos+dir*2,desired)*.6f;
   if(cost<bestCost){bestCost=cost;best=dir;}
  }
  return best;
 }
}
#endif
