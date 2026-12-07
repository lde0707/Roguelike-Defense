#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Linq;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.UI;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using Rushitadel.Combat;using Rushitadel.Presentation;using Rushitadel.Progression;using Rushitadel.Spawning;using Rushitadel.Player;using Rushitadel.World;
public static class ResumeArtValidation{
 public static void Run(){SessionState.SetInt("ResumeRestartIndex",0);EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("ResumeArtCheck",true);EditorApplication.isPlaying=true;}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("ResumeRestartPending",false)){SessionState.SetBool("ResumeRestartPending",false);EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;}if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ResumeArtCheck",false)){SessionState.SetBool("ResumeArtCheck",false);new GameObject("Resume art probe").AddComponent<ResumeArtProbe>();}};}
}
public sealed class ResumeArtProbe:MonoBehaviour{
 string folder;int failures,checks;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("RESUME_ART_OUTPUT")+"/play-"+SessionState.GetInt("ResumeRestartIndex",0);Directory.CreateDirectory(folder);File.WriteAllText(folder+"/checks.txt","");RunStore.TestDirectory=Environment.GetEnvironmentVariable("RESUME_ART_OUTPUT")+"/test-saves";Application.runInBackground=true;Application.logMessageReceived+=Log;}
 void Log(string m,string s,LogType t){if((t==LogType.Error||t==LogType.Exception)&&!s.Contains("UnityEditor.Search")&&!m.StartsWith("Curl error")){failures++;File.AppendAllText(folder+"/errors.txt",m+"\n"+s+"\n");}}
 void Check(bool ok,string m){checks++;if(!ok)failures++;File.AppendAllText(folder+"/checks.txt",(ok?"PASS ":"FAIL ")+m+"\n");}
 void Click(string name){FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.name==name&&b.gameObject.activeInHierarchy).onClick.Invoke();}
 IEnumerator Wait(string scene){float until=Time.realtimeSinceStartup+20;while(SceneManager.GetActiveScene().name!=scene||GameFrontend.Instance==null||(bool)typeof(GameFrontend).GetField("transitioning",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(GameFrontend.Instance)){if(Time.realtimeSinceStartup>until){Check(false,"Scene transition timeout "+scene);EditorApplication.Exit(1);yield break;}yield return null;}yield return null;}
 IEnumerator Start(){
  yield return null;yield return null;
  var data=new RunData{slot=1,seed=731,theme=1,stage=1,runId=Guid.NewGuid().ToString()};RandomPlayerWeb.Ensure(data.campaign,data.seed);if(SessionState.GetInt("ResumeRestartIndex",0)==0)Check(RunStore.Write(data,out string error),"Initial isolated save "+error);else Check(RunStore.Read(1,out data,out string readError),"Same saved run survives Editor restart "+readError);
  for(int cycle=0;cycle<3;cycle++){
   typeof(GameFrontend).GetMethod("ContinueSlot",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(GameFrontend.Instance,new object[]{1});yield return Wait("inGame");
   CampaignDirector.Instance.StopAllCoroutines();CampaignDirector.Instance.enabled=false;var spawner=FindFirstObjectByType<EnemySpawner>();spawner.TakeCampaignControl();GameFrontend.Instance.ShowBattle();
   foreach(var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))t.enabled=false;PlayerHealth.Instance.GetComponent<PlayerAttackController>().enabled=false;
   foreach(var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))Destroy(e.gameObject);foreach(var b in FindObjectsByType<EnemyProjectileController>(FindObjectsSortMode.None))Destroy(b.gameObject);yield return null;
   foreach(var key in new[]{new[]{"A","boss_a_idle_","boss_a_attack_"},new[]{"B","boss_Type_B_body_idle_",null},new[]{"B","boss_Type_B_weapon_idle_","boss_Type_B_weapon_attack_"},new[]{"C","boss_Type_C_boss_",null},new[]{"C","boss_Type_C_fly_",null},new[]{"D","boss_Type_D_a_idle_","boss_Type_D_a_attack_"},new[]{"D","boss_Type_D_b_idle_","boss_Type_D_b_attack_"}}){
    var clip=typeof(ThemeBossAnimation).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,key);
    foreach(var state in new[]{"idle","attack"}){var frames=(Sprite[])clip.GetType().GetField(state).GetValue(clip);Check((state!="idle"||frames.Length>0)&&frames.All(s=>s!=null&&s.texture!=null),"Boss clip alive: "+key[1]+state);}
   }
   foreach(var pressure in FindObjectsByType<ThemePressureVisual>(FindObjectsSortMode.None).Where(p=>p.FrameCount>0)){
    foreach(PressureTheme theme in Enum.GetValues(typeof(PressureTheme))){pressure.ApplyTheme(theme);Check(pressure.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.name=="Continuous ground pursuit"&&s.sprite!=null),"Pressure frames alive: "+theme);}pressure.ApplyTheme(PressureTheme.Fire);
   }
   var center=Camera.main.transform.position;
   for(int theme=0;theme<5;theme++)for(int variant=0;variant<7;variant++){
    var enemy=Instantiate((GameObject)typeof(EnemySpawner).GetField("enemyPrefab",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(spawner)).GetComponent<EnemyController>();enemy.gameObject.SetActive(true);(enemy.GetComponent<EnemyArchetype>()??enemy.gameObject.AddComponent<EnemyArchetype>()).Configure(variant,1,(PressureTheme)theme);enemy.transform.position=new Vector3(center.x-4.2f+variant*1.4f,center.y+3.8f-theme*1.2f,0);foreach(var component in enemy.GetComponents<MonoBehaviour>())component.enabled=false;
    var bullet=new GameObject("Resume bullet sample").AddComponent<EnemyProjectileController>();bullet.transform.position=enemy.transform.position+Vector3.down*.55f;bullet.ConfigureBoss(24,0,.12f,100,0);EnemyProjectileArt.Apply(bullet,(PressureTheme)theme,variant);bullet.Launch(Vector2.down);
    if(theme==0&&variant==0)enemy.TakeDamage(1);
   }
   yield return null;yield return new WaitForSecondsRealtime(.3f);
   foreach(var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(s=>s.enabled&&s.sprite!=null)){
    var m=sr.sharedMaterial;Check(m!=null&&m.shader!=null&&m.shader.isSupported&&m.shader.name!="Hidden/InternalErrorShader",$"cycle {cycle} {sr.name}: material={(m!=null?m.name:"NULL")} shader={(m!=null&&m.shader!=null?m.shader.name:"NULL")}");
   }
   Check(FindObjectsByType<EnemyArchetype>(FindObjectsSortMode.None).All(e=>e.GetComponent<SpriteRenderer>().sprite!=null),"Every enemy still has a sprite");
   Check(FindObjectsByType<EnemyProjectileController>(FindObjectsSortMode.None).All(b=>b.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.enabled&&s.sprite!=null)),"Every hostile bullet remains visible");
   Capture("cycle-"+cycle+".png");
   GameFrontend.Instance.ShowPause();Click("타이틀로 Button");Click("확인 Button");yield return Wait("Title");
  }
  File.AppendAllText(folder+"/checks.txt",$"FINISHED checks={checks} failures={failures}\n");if(SessionState.GetInt("ResumeRestartIndex",0)<1){SessionState.SetInt("ResumeRestartIndex",1);SessionState.SetBool("ResumeRestartPending",true);SessionState.SetBool("ResumeArtCheck",true);EditorApplication.isPlaying=false;}else EditorApplication.Exit(failures==0?0:1);
 }
 void Capture(string file){var c=Camera.main;var rt=new RenderTexture(1920,1080,24);c.targetTexture=rt;var old=RenderTexture.active;Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(c,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(folder+"/"+file,tex.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);}
 void OnDestroy(){Application.logMessageReceived-=Log;}
}
#endif