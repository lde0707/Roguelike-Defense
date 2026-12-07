#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Rushitadel.Combat;
using Rushitadel.Progression;
using Rushitadel.World;
using Rushitadel.Presentation;
using Rushitadel.Player;
namespace Rushitadel.Editor {
public static class HostileReadabilityValidation {
 const string Key="Rushitadel.HostileReadabilityValidation";
 public static void Run(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Hostile readability validation").AddComponent<HostileReadabilityProbe>();}};}
}
public sealed class HostileReadabilityProbe:MonoBehaviour {
 int checks,failures;string folder;SettingsData saved;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("HOSTILE_CHECK_OUTPUT")??Path.GetFullPath(Path.Combine(Application.dataPath,"../../output/hostile-readability"));Directory.CreateDirectory(folder);File.WriteAllText(folder+"/checks.txt","");RunStore.TestDirectory=folder+"/test-saves";Application.runInBackground=true;Application.logMessageReceived+=Log;}
 void Log(string m,string stack,LogType t){if((t==LogType.Error||t==LogType.Exception)&&!stack.Contains("UnityEditor.Search")&&!m.StartsWith("Curl error")){failures++;File.AppendAllText(folder+"/errors.txt",m+"\n"+stack+"\n");}}
 void Check(bool ok,string text){checks++;if(!ok)failures++;File.AppendAllText(folder+"/checks.txt",(ok?"PASS ":"FAIL ")+text+"\n");}
 EnemyProjectileController Bullet(){return new GameObject("Validation bullet").AddComponent<EnemyProjectileController>();}
 IEnumerator Start(){
  Time.timeScale=1;GameSettings.Load();saved=GameSettings.Live.Copy();
  foreach(PressureTheme theme in Enum.GetValues(typeof(PressureTheme)))for(int stage=1;stage<=3;stage++){
   var template=Bullet();template.gameObject.SetActive(false);
   var root=new GameObject("Validation boss");root.AddComponent<SpriteRenderer>();root.AddComponent<EnemyController>().ConfigureRun(6800,100,true);
   var boss=root.AddComponent<CampaignBoss>();boss.Configure(template,stage,theme);boss.StopAllCoroutines();
   foreach(float amount in new[]{1f,100000f}){
    var shot=boss.FireAt(Vector2.zero,Vector2.down,boss.OrbAsset);Check(shot!=null,$"{theme} stage {stage} emitted bullet");
    shot.TakeDamage(0);shot.TakeDamage(-1);shot.TakeDamage(float.NaN);shot.TakeDamage(float.PositiveInfinity);
    Time.timeScale=0;shot.TakeDamage(amount);Time.timeScale=1;
    Check(shot.RemainingBreakHits==2,"Invalid or paused damage consumes no hit");
    int count=CombatHitFeedback.Instance!=null?CombatHitFeedback.Instance.ProjectileBreaksShown:0;
    var friendly=new GameObject("Validation friendly").AddComponent<ProjectileController>();friendly.Launch(Vector2.up,amount,10);friendly.SetModifiers(2,false,false);
    friendly.Hit(shot);friendly.Hit(shot);
    Check(shot.IsAlive&&shot.RemainingBreakHits==1,"One projectile cannot count twice; first hit survives at damage "+amount);
    Check((CombatHitFeedback.Instance!=null?CombatHitFeedback.Instance.ProjectileBreaksShown:0)==count,"First hit does not play break feedback");
    shot.Corrode(1);shot.TakeDamage(amount);
    Check(!shot.IsAlive&&shot.RemainingBreakHits==0,"Second valid hit breaks boss projectile");
    Check(CombatHitFeedback.Instance.ProjectileBreaksShown==count+1,"Break feedback emitted once");
    shot.TakeDamage(amount);Check(CombatHitFeedback.Instance.ProjectileBreaksShown==count+1,"Dead bullet does not repeat feedback");
    DestroyImmediate(shot.gameObject);DestroyImmediate(friendly.gameObject);
   }
   DestroyImmediate(root);DestroyImmediate(template.gameObject);
  }
  var normal=Bullet();normal.ConfigureBoss(24,0,.12f,10,0);normal.TakeDamage(30);Check(!normal.IsAlive,"Ordinary bullet keeps damage-based health");DestroyImmediate(normal.gameObject);
  normal=Bullet();normal.ConfigureBoss(100,0,.12f,10,0);normal.TakeDamage(30);Check(normal.CurrentHealth==70,"Heavy ordinary bullet keeps its health");
  int breaks=CombatHitFeedback.Instance.ProjectileBreaksShown;normal.Despawn();Check(CombatHitFeedback.Instance.ProjectileBreaksShown==breaks,"Expiry / despawn does not emit break sound");DestroyImmediate(normal.gameObject);
  foreach(PressureTheme theme in Enum.GetValues(typeof(PressureTheme)))for(int variant=0;variant<7;variant++){
   normal=Bullet();EnemyProjectileArt.Apply(normal,theme,variant);
   var rim=normal.GetComponentInChildren<HostileProjectileOutline>();
   Check(rim!=null&&rim.GetComponent<SpriteRenderer>().sharedMaterial.shader.isSupported,$"{theme} projectile {variant} has supported thin outline");DestroyImmediate(normal.gameObject);
  }
  yield return new WaitForSecondsRealtime(.1f);
  int sounds=CombatHitFeedback.Instance.ProjectileBreakSoundsPlayed;
  for(int i=0;i<100;i++)CombatHitFeedback.ProjectileBroken(Vector3.zero);
  Check(CombatHitFeedback.Instance.ProjectileBreakSoundsPlayed==sounds+1,"Simultaneous 100 breaks play one bounded sound");
  var muted=saved.Copy();muted.effects=0;GameSettings.PreviewAudio(muted);
  Check(CombatHitFeedback.Instance.GetComponentsInChildren<AudioSource>().All(a=>a.volume==0),"Break voices respect effects mute");GameSettings.PreviewAudio(saved);
  SceneManager.LoadScene("Title");yield return null;yield return null;
  Check(FindObjectsByType<BattleMusic>(FindObjectsSortMode.None).Length==0,"No combat music on title");
  RunSession.Pending=new RunData{slot=0,seed=731,theme=3,stage=1,runId=Guid.NewGuid().ToString()};SceneManager.LoadScene("inGame");yield return null;yield return null;
  GameFrontend.Instance.ShowBattle();CampaignDirector.Instance.StopAllCoroutines();CampaignDirector.Instance.enabled=false;
  foreach(var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))t.enabled=false;
  PlayerHealth.Instance.GetComponent<PlayerAttackController>().enabled=false;
  foreach(var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))Destroy(enemy.gameObject);
  yield return new WaitForSecondsRealtime(.5f);
  var music=FindFirstObjectByType<BattleMusic>();Check(music!=null&&music.Source.clip!=null&&music.Source.loop&&music.Source.isPlaying,"InGame automatically starts seamless BGM");
  Check(music.Source.clip.length>70&&music.Source.clip.length<80,"Original 32-bar music imported");
  BattleMusic.Ensure();Check(FindObjectsByType<BattleMusic>(FindObjectsSortMode.None).Length==1,"Music instance cannot duplicate");
  muted=saved.Copy();muted.music=0;GameSettings.PreviewAudio(muted);yield return null;Check(music.Source.volume==0,"BGM mute applies while playing");
  GameSettings.PreviewAudio(saved);yield return new WaitForSecondsRealtime(1.4f);float fullVolume=music.Source.volume;
  Time.timeScale=0;yield return new WaitForSecondsRealtime(1.2f);Check(music.Source.volume<fullVolume*.4f,"BGM ducks while combat is paused");Time.timeScale=1;
  // Controlled visual samples in the actual scene; these are presentation checks, not a difficulty playthrough.
  var camera=Camera.main;var center=camera.transform.position;
  for(int y=0;y<5;y++)for(int x=0;x<7;x++){
   normal=Bullet();normal.transform.position=new Vector3(center.x-4.2f+x*1.4f,center.y+3.5f-y*1.25f,0);
   normal.ConfigureBoss(100,0,.12f,100,0);EnemyProjectileArt.Apply(normal,(PressureTheme)y,x);normal.Launch(Vector2.down);
  }
  yield return null;yield return null;
  Capture("outlined-projectiles.png");
  foreach(var outline in FindObjectsByType<HostileProjectileOutline>(FindObjectsSortMode.None))outline.gameObject.SetActive(false);
  Capture("original-projectiles.png");
  foreach(var bullet in FindObjectsByType<EnemyProjectileController>(FindObjectsSortMode.None))Destroy(bullet.gameObject);
  yield return null;
  for(int column=0;column<5;column++){
   var template=Bullet();template.gameObject.SetActive(false);
   var root=new GameObject("Visual boss");root.transform.position=center+new Vector3(100,100,10);root.AddComponent<SpriteRenderer>();root.AddComponent<EnemyController>().ConfigureRun(6800,100,true);
   var boss=root.AddComponent<CampaignBoss>();boss.Configure(template,1,(PressureTheme)column);boss.StopAllCoroutines();
   for(int row=0;row<3;row++){
    var from=new Vector2(center.x-4+column*2,center.y+3-row*1.2f);
    var bullet=boss.FireAt(from,Vector2.down,boss.OrbAsset,24,0,.14f+row*.02f);
    if(row>0)typeof(CampaignBoss).Assembly.GetType("Rushitadel.Progression.RetroProjectilePalette").GetMethod("Apply").Invoke(null,new object[]{bullet.gameObject,boss.Kind,column==4?1:0});
    Check(bullet.GetComponentInChildren<HostileProjectileOutline>()!=null,"Boss art keeps outline through palette changes");
   }
   if(column==3||column==4){
    var socket=new GameObject("Beam validation socket");socket.transform.position=new Vector3(center.x+(column==3?-4:4),center.y-.5f,0);
    var laser=new GameObject("Beam validation").AddComponent<BossLaser>();
    laser.Configure(boss,socket.transform,Vector2.down,column==3?"Twins/06-hydro-laser":"Twins/07-lightning-tether",Color.cyan,.24f,4,0,.01f);
   }
  }
  yield return new WaitForSecondsRealtime(2.4f);
  foreach(var beam in FindObjectsByType<BossLaser>(FindObjectsSortMode.None))Check(beam.GetComponentInChildren<HostileProjectileOutline>().GetComponent<SpriteRenderer>().enabled,"Live laser renders outline");
  Capture("outlined-boss-projectiles.png");
  SceneManager.LoadScene("Title");yield return null;yield return null;
  Check(FindObjectsByType<BattleMusic>(FindObjectsSortMode.None).Length==0,"Return to title destroys battle music");
  Check(CombatHitFeedback.Instance==null,"Return to title cleans break voices and particles");
  GameSettings.PreviewAudio(saved);
  File.AppendAllText(folder+"/checks.txt",$"FINISHED checks={checks} failures={failures}\n");EditorApplication.Exit(failures==0?0:1);
 }
 void Capture(string name){var camera=Camera.main;var rt=new RenderTexture(1920,1080,24);var prev=camera.targetTexture;camera.targetTexture=rt;var old=RenderTexture.active;
  var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None);foreach(var c in canvases)if(c.renderMode==RenderMode.ScreenSpaceOverlay){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}
  Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(folder+"/"+name,tex.EncodeToPNG());RenderTexture.active=old;camera.targetTexture=prev;rt.Release();Destroy(rt);Destroy(tex);foreach(var c in canvases)if(c.renderMode==RenderMode.ScreenSpaceCamera)c.renderMode=RenderMode.ScreenSpaceOverlay;
 }
 void OnDestroy(){Application.logMessageReceived-=Log;}
}}
#endif
