#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Rushitadel.Presentation;
public static class PixelButtonValidation
{
    static int checks;static string folder;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;File.AppendAllText(folder+"/checks.txt","PASS "+message+"\n");}
    public static void Run()
    {
        try{
            folder=Environment.GetEnvironmentVariable("BUTTON_CHECK_OUTPUT");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/checks.txt","");
            RunStore.TestDirectory=folder+"/test-saves";
            // Full button dimensions from the shared frontend, plus dynamic Web/theme-card dimensions.
            var sizes=new[]{new Vector2Int(480,96),new Vector2Int(345,65),new Vector2Int(450,65),new Vector2Int(220,65),new Vector2Int(590,70),new Vector2Int(556,72),new Vector2Int(280,70),new Vector2Int(290,55),new Vector2Int(500,75),new Vector2Int(240,75),new Vector2Int(270,60),new Vector2Int(270,70),new Vector2Int(275,65),new Vector2Int(630,374),new Vector2Int(330,75),new Vector2Int(630,75),new Vector2Int(350,285),new Vector2Int(350,75),new Vector2Int(650,75),new Vector2Int(480,80),new Vector2Int(165,60),new Vector2Int(165,55),new Vector2Int(350,270),new Vector2Int(350,65),new Vector2Int(390,60),new Vector2Int(390,65),new Vector2Int(385,65),new Vector2Int(56,56),new Vector2Int(72,72)};
            string directory="Assets/Resources/ButtonUI";Directory.CreateDirectory(directory);
            foreach(var size in sizes){int w=size.x-6,h=size.y-6;var tex=PixelButtonArt.Draw(w,h);string path=directory+"/"+PixelButtonArt.AssetName(w,h)+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();var loaded=AssetDatabase.LoadAssetAtPath<Texture2D>(path);Check(loaded.width==w&&loaded.height==h,"Native asset "+w+"x"+h);}
            AssetDatabase.Refresh();
            foreach(int view in new[]{0,1,2,3,4,5,6,7,8,9,10}){
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var ui=new GameObject("Frontend preview").AddComponent<GameFrontend>();var canvas=ui.BuildEditorPreview(view).GetComponent<Canvas>();
                Validate(canvas);
                Capture(canvas,"view-"+view+".png",1920,1080);
                if(view==3){
                    Capture(canvas,"settings-1280.png",1280,720);
                    var dropdown=canvas.GetComponentsInChildren<Button>().Last(b=>b.GetComponentInChildren<Text>()!=null&&b.GetComponentInChildren<Text>().text.Contains("▼"));dropdown.onClick.Invoke();Canvas.ForceUpdateCanvases();Validate(canvas);Capture(canvas,"settings-dropdown.png",1920,1080);
                }
            }
            File.AppendAllText(folder+"/checks.txt","FINISHED checks="+checks+" failures=0\n");Time.timeScale=1;EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);if(folder!=null)File.AppendAllText(folder+"/checks.txt","FAIL "+e+"\n");Time.timeScale=1;EditorApplication.Exit(1);}
    }
    static void Validate(Canvas canvas){foreach(var button in canvas.GetComponentsInChildren<Button>(true)){
        var fill=button.transform.Find("Fill");if(fill==null)continue;
        var image=fill.GetComponent<Image>();var rect=((RectTransform)fill).rect;
        Check(image.type==Image.Type.Simple,"No sliced stretching: "+button.name);
        Check(image.sprite!=null&&image.sprite.rect.width==Mathf.RoundToInt(rect.width)&&image.sprite.rect.height==Mathf.RoundToInt(rect.height),"Image matches button dimensions: "+button.name);
        Check(image.sprite.texture.filterMode==FilterMode.Point,"Crisp pixel sampling: "+button.name);
    }}
    static void Capture(Canvas canvas,string file,int w,int h){
        var camera=new GameObject("Capture camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=540;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;
        var rt=new RenderTexture(w,h,24);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();
        foreach(var label in canvas.GetComponentsInChildren<Text>())if(label.font!=null&&label.font.material.mainTexture!=null)label.font.material.mainTexture.filterMode=FilterMode.Point;
        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(folder+"/"+file,tex.EncodeToPNG());RenderTexture.active=prev;canvas.renderMode=RenderMode.ScreenSpaceOverlay;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(camera.gameObject);
    }
}
#endif