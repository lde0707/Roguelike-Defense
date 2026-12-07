#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using Rushitadel.Combat;using Rushitadel.Player;using Rushitadel.Progression;using Rushitadel.Presentation;using Rushitadel.Spawning;
public static class CombatFeedbackValidation
{
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("CombatFeedbackCheck",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.update+=()=>{if(Application.isBatchMode&&EditorApplication.isPlaying)EditorApplication.isPaused=false;};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("CombatFeedbackCheck",false)){SessionState.SetBool("CombatFeedbackCheck",false);new GameObject("Combat feedback audit").AddComponent<CombatFeedbackProbe>();}};}
}
public sealed class CombatFeedbackProbe:MonoBehaviour
{
 static string Folder=>Path.GetFullPath(Environment.GetEnvironmentVariable("RUSHITADEL_FEEDBACK_OUTPUT") ?? Path.Combine(Application.dataPath,"../../output/combat-feedback"));int checks,failures;
 void Awake(){DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/checks.txt","");RunStore.TestDirectory=Folder+"/test-saves";Application.runInBackground=true;Application.logMessageReceived+=(m,s,t)=>{if((t==LogType.Error||t==LogType.Exception)&&!s.Contains("UnityEditor.Search")&&!m.StartsWith("Curl error")){failures++;File.AppendAllText(Folder+"/errors.txt",m+"\n"+s+"\n");}};}
 void Check(bool ok,string name){checks++;if(!ok)failures++;File.AppendAllText(Folder+"/checks.txt",(ok?"PASS ":"FAIL ")+name+"\n");}
 IEnumerator Battle(){Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=1,stage=1,runId=Guid.NewGuid().ToString()};SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();var director=CampaignDirector.Instance;director.enabled=false;director.StopAllCoroutines();foreach(var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))t.enabled=false;var health=PlayerHealth.Instance;health.GetComponent<PlayerAttackController>().enabled=false;foreach(var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))Destroy(e.gameObject);yield return null;}
 IEnumerator Start()
 {
  yield return Battle();var player=PlayerHealth.Instance;var spawner=FindFirstObjectByType<EnemySpawner>();spawner.TakeCampaignControl();var enemy=spawner.SpawnCampaignEnemy(1,false,0);enemy.ConfigureRun(2000,0,true);enemy.transform.position=player.transform.position+new Vector3(1.6f,1.5f,0);foreach(var a in enemy.GetComponents<MonoBehaviour>())if(a!=enemy)a.enabled=false;
  float hp=enemy.CurrentHealth;enemy.TakeDamage(float.NaN);enemy.TakeDamage(-1);enemy.TakeDamage(0);Check(enemy.CurrentHealth==hp&&CombatHitFeedback.Instance==null,"invalid enemy hits emit nothing");
  Vector3 position=player.transform.position;float scale=Time.timeScale;enemy.TakeDamage(10);var fx=CombatHitFeedback.Instance;Check(fx!=null&&fx.EnemyHitsShown==1&&enemy.CurrentHealth==hp-10,"accepted enemy damage produces feedback exactly once");Check(Time.timeScale==scale&&player.transform.position==position,"feedback preserves combat clock and player position");
  yield return null;Check(fx.ActiveParticles>0&&fx.ActiveFlashes>0,"enemy flash and pixel particles rendered");Capture("enemy-hit.png");
  int nodes=fx.transform.childCount,sounds=fx.EnemySoundsPlayed;for(int i=0;i<200;i++)enemy.TakeDamage(.1f);yield return null;Check(fx.transform.childCount==nodes&&fx.ActiveParticles<=CombatHitFeedback.MaximumParticles,"rapid fire uses fixed visual pools");Check(fx.EnemySoundsPlayed-sounds<=2,"rapid hit sounds throttled");
  yield return new WaitForSeconds(.4f);Check(fx.ActiveParticles==0&&fx.ActiveFlashes==0,"enemy effects expire without leftover overlays");
  var web=player.GetComponent<PlayerWebRuntime>();if(web!=null)typeof(PlayerWebRuntime).GetField("shield",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(web,0f);
  int count=fx.PlayerHitsShown;float before=player.CurrentHealth;player.TakeDamage(10);Check(player.CurrentHealth<before&&fx.PlayerHitsShown==count+1,"accepted player damage emits feedback");before=player.CurrentHealth;player.TakeDamage(10);Check(player.CurrentHealth==before&&fx.PlayerHitsShown==count+1,"invulnerable followup produces no false hit");player.TakeDamage(float.NaN);player.TakeDamage(-5);Check(fx.PlayerHitsShown==count+1,"invalid player damage emits nothing");
  yield return null;Check(fx.HurtOpacity>0&&fx.ActiveFlashes>0,"player silhouette and edge warning visible");Capture("player-hit.png");
  player.Heal(5);player.RestoreHealth(100);Check(fx.PlayerHitsShown==count+1,"heal and restore do not produce damage effects");
  if(web!=null){typeof(PlayerWebRuntime).GetField("shield",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(web,50f);before=player.CurrentHealth;player.TakeDamage(10);Check(player.CurrentHealth==before&&fx.PlayerHitsShown==count+1,"fully absorbed shield hit has no health damage effect");typeof(PlayerWebRuntime).GetField("shield",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(web,0f);}
  count=fx.PlayerHitsShown;player.TakeEnvironmentalDamage(3);Check(fx.PlayerHitsShown==count+1,"environmental damage also signals actual health loss");
  var saved=GameSettings.Live.Copy();var muted=saved.Copy();muted.effects=0;GameSettings.PreviewAudio(muted);bool silent=true;foreach(var source in fx.GetComponentsInChildren<AudioSource>())silent&=source.volume==0;Check(silent,"all hit voices respect effects volume mute");GameSettings.PreviewAudio(saved);
  count=fx.PlayerHitsShown;Time.timeScale=0;player.TakeEnvironmentalDamage(3);player.TakeDamage(3);Check(fx.PlayerHitsShown==count,"paused game does not emit player feedback");Time.timeScale=1;
  int enemies=fx.EnemyHitsShown;enemy.TakeDamage(enemy.CurrentHealth+1);enemy.TakeDamage(1);Check(fx.EnemyHitsShown==enemies+1,"lethal enemy impact emitted only once");yield return null;Capture("enemy-break.png");
  player.RestoreHealth(1);count=fx.PlayerHitsShown;player.TakeEnvironmentalDamage(2);Check(!player.IsAlive&&Time.timeScale==0&&fx.PlayerHitsShown==count+1,"fatal player damage keeps game over and feedback");yield return new WaitForSecondsRealtime(.45f);Check(fx.HurtOpacity==0&&fx.ActiveParticles==0&&fx.ActiveFlashes==0,"fatal effects finish while game is paused");
  SceneManager.LoadScene("Title");yield return null;yield return null;Check(CombatHitFeedback.Instance==null,"return to title destroys pooled feedback and voices");
  yield return Battle();player=PlayerHealth.Instance;player.TakeEnvironmentalDamage(3);Check(CombatHitFeedback.Instance!=null&&CombatHitFeedback.Instance.PlayerHitsShown==1,"new run recreates clean feedback service");
  Check(Resources.Load<Shader>("Feedback/HitSilhouette").isSupported,"hit silhouette shader supported");
  File.AppendAllText(Folder+"/checks.txt",$"FINISHED checks={checks} failures={failures}\n");EditorApplication.Exit(failures==0?0:1);
 }
 void Capture(string file)
 {
  var camera=Camera.main;var rt=new RenderTexture(1920,1080,24);var oldTarget=camera.targetTexture;camera.targetTexture=rt;var old=RenderTexture.active;
  var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None);foreach(var c in canvases)if(c.renderMode==RenderMode.ScreenSpaceOverlay){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1;}
  Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var texture=new Texture2D(1920,1080,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1920,1080),0,0);texture.Apply();File.WriteAllBytes(Folder+"/"+file,texture.EncodeToPNG());Destroy(texture);RenderTexture.active=old;camera.targetTexture=oldTarget;rt.Release();Destroy(rt);foreach(var c in canvases)if(c.renderMode==RenderMode.ScreenSpaceCamera)c.renderMode=RenderMode.ScreenSpaceOverlay;
 }
}
#endif
