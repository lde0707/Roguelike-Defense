#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using UnityEngine;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;
using Rushitadel.Progression;using Rushitadel.Presentation;using Rushitadel.Player;using Rushitadel.Combat;
public static class BossPhaseValidation {
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("PhaseValidation",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("PhaseValidation",false)){SessionState.SetBool("PhaseValidation",false);new GameObject("Phase validation").AddComponent<BossPhaseProbe>();}};}
}
public sealed class BossPhaseProbe:MonoBehaviour {
 string folder;int failures;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT");Directory.CreateDirectory(folder);RunStore.TestDirectory=Path.Combine(folder,"saves");Application.runInBackground=true;}
 void Check(bool ok,string label){if(!ok)failures++;File.AppendAllText(Path.Combine(folder,"results.txt"),(ok?"PASS ":"FAIL ")+label+"\n");}
 IEnumerator Start(){for(int theme=0;theme<4;theme++){
 Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=1,runId=Guid.NewGuid().ToString(),campaign=new CampaignState{phase=RunPhase.Boss}};
 SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();var director=CampaignDirector.Instance;director.enabled=false;var boss=director.Boss;boss.StopAllCoroutines();foreach(var tower in PlayerHealth.Instance.GetComponentsInChildren<TowerController>())tower.enabled=false;
 var feedback=boss.GetComponent<BossPhaseFeedback>();Check(feedback!=null&&feedback.TransitionsShown==0,"no entrance cue "+theme);
 boss.Health.TakeDamage(boss.Health.MaximumHealth*.31f);yield return null;yield return null;
 Check(boss.Phase==1&&feedback.TransitionsShown==1&&feedback.IsVisible,"health threshold triggers phase 2 "+theme);
 var voice=feedback.GetComponentInChildren<AudioSource>();Check(voice!=null&&voice.clip!=null&&voice.isPlaying,"transition audio plays "+theme);
 Check(!voice.GetComponent<AudioChannel>().music&&Mathf.Abs(voice.GetComponent<AudioChannel>().baseVolume-.38f)<.001f,"effects volume channel "+theme);
 yield return new WaitForSeconds(.12f);Capture(Path.Combine(folder,"phase-"+theme+".png"));
 Check(feedback.TransitionsShown==1,"no duplicate cue "+theme);
 Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);Check(feedback.IsVisible&&!voice.isPlaying,"pause freezes visual and sound "+theme);Time.timeScale=1;
 yield return new WaitForSeconds(.9f);Check(!feedback.IsVisible&&!voice.isPlaying,"effect and sound finish "+theme);
 boss.Health.TakeDamage(boss.Health.MaximumHealth*.36f);yield return null;yield return null;
 Check(boss.Phase==2&&feedback.TransitionsShown==2,"phase 3 cue once "+theme);
 boss.Health.TakeDamage(boss.Health.MaximumHealth*2);yield return null;yield return null;
 Check(feedback==null||(!feedback.IsVisible&&feedback.TransitionsShown==2),"death does not trigger another cue "+theme);
 SceneManager.LoadScene("Title");yield return null;yield return null;Check(FindObjectsByType<BossPhaseFeedback>().Length==0,"scene cleanup "+theme);
 }
 Time.timeScale=1;File.AppendAllText(Path.Combine(folder,"results.txt"),"FINISHED failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);}
 void Capture(string path){var camera=Camera.main;var texture=new RenderTexture(1920,1080,24);var old=RenderTexture.active;RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=texture});RenderTexture.active=texture;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=old;Destroy(image);texture.Release();Destroy(texture);}
}
#endif
