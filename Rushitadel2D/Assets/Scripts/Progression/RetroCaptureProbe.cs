#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Reflection;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using Rushitadel.Combat;using Rushitadel.Progression;using Rushitadel.Player;using Rushitadel.Presentation;
public static class RetroCaptureValidation{
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("RetroCapture",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("RetroCapture",false)){SessionState.SetBool("RetroCapture",false);new GameObject("Retro capture").AddComponent<RetroCaptureProbe>();}};}
}
public sealed class RetroCaptureProbe:MonoBehaviour{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 string Folder=>Path.GetFullPath(Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT") ?? Path.Combine(Application.dataPath,"../../output/retro-pattern-validation"));
 void Awake(){DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Folder);RunStore.TestDirectory=Path.Combine(Folder,"capture-saves");Application.runInBackground=true;}
 IEnumerator Start(){for(int theme=0;theme<4;theme++){
 Time.timeScale=1;RunSession.Pending=new RunData{slot=0,seed=731,theme=theme,stage=3,runId=Guid.NewGuid().ToString(),campaign=new CampaignState{phase=RunPhase.Boss}};SceneManager.LoadScene("inGame");yield return null;yield return null;var d=CampaignDirector.Instance;d.enabled=false;GameFrontend.Instance.ShowBattle();var b=d.Boss;b.StopAllCoroutines();b.PreviewPhase=2;foreach(var t in PlayerHealth.Instance.GetComponentsInChildren<TowerController>())t.enabled=false;
 b.StartCoroutine((IEnumerator)typeof(CampaignBoss).GetMethod("RetroPattern",Flags).Invoke(b,new object[]{theme==1?2:theme==2?6:0}));yield return null;PlayerHealth.Instance.transform.position=new Vector3(b.RetroSafeX,Camera.main.transform.position.y-1,0);
 int best=0;for(int frame=0;frame<110;frame++){yield return new WaitForSeconds(.05f);int count=FindObjectsByType<BossShotMotion>(FindObjectsSortMode.None).Length;if(count>best){best=count;Capture(Path.Combine(Folder,"boss-"+theme+".png"));}}
 File.AppendAllText(Path.Combine(Folder,"captures.txt"),theme+" peak bullets="+best+"\n");}
 EditorApplication.Exit(0);}
 void Capture(string path){var camera=Camera.main;var texture=new RenderTexture(1920,1080,24);var old=RenderTexture.active;RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=texture});RenderTexture.active=texture;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=old;Destroy(image);texture.Release();Destroy(texture);}
}
#endif
