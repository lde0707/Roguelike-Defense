#if UNITY_EDITOR
using System;using System.Collections;using System.IO;using System.Linq;using System.Reflection;using UnityEngine;using UnityEngine.UI;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using Rushitadel.Presentation;
public static class SettingsBackdropValidation {
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("SettingsBackdrop",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("SettingsBackdrop",false)){SessionState.SetBool("SettingsBackdrop",false);new GameObject("Settings backdrop audit").AddComponent<SettingsBackdropProbe>();}};}
}
public sealed class SettingsBackdropProbe:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;string folder;int failures;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT");Directory.CreateDirectory(folder);RunStore.TestDirectory=Path.Combine(folder,"saves");}
 void Check(bool ok,string label){if(!ok)failures++;File.AppendAllText(Path.Combine(folder,"results.txt"),(ok?"PASS ":"FAIL ")+label+"\n");}
 IEnumerator Start(){yield return null;yield return null;
 for(int context=0;context<2;context++){
 if(context==1){RunSession.Pending=new RunData{slot=0,seed=731,theme=1,stage=1,runId=Guid.NewGuid().ToString()};SceneManager.LoadScene("inGame");yield return null;yield return null;GameFrontend.Instance.ShowBattle();}
 var frontend=GameFrontend.Instance;var canvas=frontend.GetComponentInChildren<Canvas>();
 if(context==0)frontend.ShowTitle();yield return null;
 var background=canvas.transform.Find("Background");Capture(canvas,context+"-before.png");
 if(context==1)frontend.ShowPause();yield return null;
 Action back=context==0?(Action)frontend.ShowTitle:frontend.ShowPause;
 typeof(GameFrontend).GetMethod("ShowSettings",F).Invoke(frontend,new object[]{back});yield return null;
 for(int tab=0;tab<3;tab++){
 typeof(GameFrontend).GetField("settingsTab",F).SetValue(frontend,tab);typeof(GameFrontend).GetMethod("DrawSettings",F).Invoke(frontend,null);yield return null;
 var shades=canvas.GetComponentsInChildren<Image>().Where(i=>i.name=="Settings Shade").ToArray();var content=canvas.transform.Find("Page settings");
 Check(shades.Length==1&&Mathf.Approximately(shades[0].color.a,.6f),context+"/"+tab+" one 60 percent shade");
 Check(shades[0].transform.GetSiblingIndex()<content.GetSiblingIndex(),context+"/"+tab+" panel above shade");
 Check(shades[0].rectTransform.anchorMin==Vector2.zero&&shades[0].rectTransform.anchorMax==Vector2.one&&shades[0].raycastTarget,context+"/"+tab+" viewport cover and input blocker");
 Check(context==0?background!=null&&background==canvas.transform.Find("Background"):canvas.transform.Find("Background")==null,context+"/"+tab+" original backdrop preserved");
 Check(context==0||Time.timeScale==0,context+"/"+tab+" gameplay remains paused");
 if(tab==0)Capture(canvas,context+"-settings.png");
 }
 typeof(GameFrontend).GetMethod("CancelSettings",F).Invoke(frontend,null);yield return null;
 Check(frontend.CurrentPage==(context==0?"title":"pause"),context+" returns to caller");
 Check(!canvas.GetComponentsInChildren<Image>().Any(i=>i.name=="Settings Shade"),context+" shade cleaned up");
 }
 Time.timeScale=1;File.AppendAllText(Path.Combine(folder,"results.txt"),"FINISHED failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);
 }
 void Capture(Canvas canvas,string file){var camera=Camera.main;bool own=camera==null;if(own){camera=new GameObject("Capture camera").AddComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-10);}var rt=new RenderTexture(1920,1080,24);var prior=camera.targetTexture;camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();foreach(var t in canvas.GetComponentsInChildren<Text>())if(t.font!=null&&t.font.material.mainTexture!=null)t.font.material.mainTexture.filterMode=FilterMode.Point;RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,file),image.EncodeToPNG());RenderTexture.active=old;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;camera.targetTexture=prior;Destroy(image);rt.Release();Destroy(rt);if(own)Destroy(camera.gameObject);}
}
#endif
