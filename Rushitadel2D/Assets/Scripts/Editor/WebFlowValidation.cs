#if UNITY_EDITOR
using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using System;using System.Collections;using System.IO;using System.Reflection;using UnityEngine;using UnityEngine.UI;using UnityEngine.SceneManagement;using UnityEditor;using UnityEditor.SceneManagement;using Rushitadel.Presentation;using Rushitadel.Progression;using Rushitadel.Combat;using Rushitadel.Player;
public static class WebFlowValidation {
 public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");SessionState.SetBool("WebFlow",true);EditorApplication.EnterPlaymode();}
 [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WebFlow",false)){SessionState.SetBool("WebFlow",false);new GameObject("Web flow audit").AddComponent<WebFlowProbe>();}};}
}
public sealed class WebFlowProbe:MonoBehaviour {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;string folder;int failures;
 void Awake(){DontDestroyOnLoad(gameObject);folder=Environment.GetEnvironmentVariable("RUSHITADEL_BALANCE_OUTPUT");Directory.CreateDirectory(folder);RunStore.TestDirectory=Path.Combine(folder,"saves");}
 void Check(bool ok,string label){if(!ok)failures++;File.AppendAllText(Path.Combine(folder,"results.txt"),(ok?"PASS ":"FAIL ")+label+"\n");}
 IEnumerator Start(){foreach(int stage in new[]{1,3}){
 Time.timeScale=1;RunSession.Pending=new RunData{slot=1,experience=80,seed=731,theme=1,stage=stage,wave=3,runId=Guid.NewGuid().ToString(),campaign=new CampaignState{phase=RunPhase.Boss}};SceneManager.LoadScene("inGame");yield return null;yield return null;
 var d=CampaignDirector.Instance;d.enabled=false;var boss=d.Boss;boss.StopAllCoroutines();foreach(var tower in PlayerHealth.Instance.GetComponentsInChildren<TowerController>())tower.enabled=false;
 // Isolate the post-boss flow from the separately tested XP/augment selection flow.
 typeof(EnemyController).GetField("dropValue",F).SetValue(boss.Health,0);boss.Health.TakeDamage(boss.Health.MaximumHealth*2);yield return null;
 typeof(CampaignDirector).GetMethod("TryEnterMaintenance",F).Invoke(d,null);yield return new WaitForSecondsRealtime(.65f);
 var ui=GameFrontend.Instance;Check(ui.CurrentPage=="web",stage+" boss completion opens Web");Check(d.State.phase==RunPhase.Maintenance,stage+" progression waits for player");Check(d.State.defeatedBosses==1,stage+" boss reward counted once");
 if(ui.CurrentPage!="web")typeof(GameFrontend).GetMethod("ShowWebTree",F).Invoke(ui,new object[]{d});yield return null;Canvas.ForceUpdateCanvases();
 var scroll=ui.GetComponentInChildren<ScrollRect>();var root=scroll.content.Find("Web root") as RectTransform;Vector3 center=scroll.viewport.TransformPoint(scroll.viewport.rect.center);Vector3 node=root.TransformPoint(root.rect.center);
 Check(Vector2.Distance(center,node)<2,stage+" starting node centered distance="+Vector2.Distance(center,node));
 Capture(ui.GetComponentInChildren<Canvas>(),stage+"-web.png");
 var prior=scroll.normalizedPosition;scroll.content.Find("Web Node 0").GetComponent<Button>().onClick.Invoke();yield return null;
 scroll=ui.GetComponentInChildren<ScrollRect>();Check(Vector2.Distance(prior,scroll.normalizedPosition)<.001f,stage+" selection preserves view position");
 Capture(ui.GetComponentInChildren<Canvas>(),stage+"-selected.png");
 int wallet=d.Wallet,cost=d.State.playerWeb.nodes[0].cost;Check(d.BuyNode(0)&&d.State.playerWeb.nodes[0].owned&&d.Wallet==wallet-cost,stage+" node purchase applies once");Check(!d.BuyNode(0),stage+" repeat purchase rejected");
 bool savedOk=RunStore.Read(1,out var saved,out var error);Check(savedOk&&saved.campaign.pendingBossWeb&&saved.campaign.playerWeb.nodes[0].owned,stage+" Web reward and purchase saved "+error);
 if(savedOk){SceneManager.LoadScene("Title");yield return null;yield return null;RunSession.Pending=saved;SceneManager.LoadScene("inGame");yield return null;yield return null;yield return new WaitForSecondsRealtime(.6f);d=CampaignDirector.Instance;d.enabled=false;ui=GameFrontend.Instance;Check(ui.CurrentPage=="web"&&d.State.pendingBossWeb&&d.State.defeatedBosses==1&&d.State.playerWeb.nodes[0].owned,stage+" continue restores Web without duplicate reward");}
 var finish=typeof(CampaignDirector).GetMethod("FinishBossWeb");if(finish!=null){finish.Invoke(d,null);yield return null;Check(d.State.phase==(stage==1?RunPhase.Theme:RunPhase.Complete),stage+" continue reaches correct next page");}else Check(false,stage+" explicit next step exists");
 }
 Time.timeScale=1;File.AppendAllText(Path.Combine(folder,"results.txt"),"FINISHED failures="+failures+"\n");EditorApplication.Exit(failures==0?0:1);}
 void Capture(Canvas canvas,string file){var camera=Camera.main;bool own=camera==null;if(own){camera=new GameObject("Capture camera").AddComponent<Camera>();camera.orthographic=true;camera.transform.position=new Vector3(0,0,-10);}var rt=new RenderTexture(1920,1080,24);var prior=camera.targetTexture;camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();foreach(var t in canvas.GetComponentsInChildren<Text>())if(t.font!=null&&t.font.material.mainTexture!=null)t.font.material.mainTexture.filterMode=FilterMode.Point;RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,file),image.EncodeToPNG());RenderTexture.active=old;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;camera.targetTexture=prior;Destroy(image);rt.Release();Destroy(rt);if(own)Destroy(camera.gameObject);}
}
#endif
