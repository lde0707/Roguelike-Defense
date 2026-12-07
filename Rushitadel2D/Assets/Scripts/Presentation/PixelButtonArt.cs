using System.Collections.Generic;
using UnityEngine;

namespace Rushitadel.Presentation
{
    // Each size is drawn on its own pixel grid. Never resample an illustration or stretch a border.
    public static class PixelButtonArt
    {
        private static readonly Dictionary<Vector2Int, Sprite> cache = new();
        private static readonly List<Texture2D> generated = new();
        public static string AssetName(int w,int h) => "Pixel_"+w+"x"+h;
        public static Sprite Get(float width,float height)
        {
            int w=Mathf.Max(8,Mathf.RoundToInt(width)),h=Mathf.Max(8,Mathf.RoundToInt(height));
            var key=new Vector2Int(w,h);
            if(cache.TryGetValue(key,out var found)&&found!=null)return found;
            var texture=Resources.Load<Texture2D>("ButtonUI/"+AssetName(w,h));
            if(texture==null){texture=Draw(w,h);generated.Add(texture);}
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            sprite.name=AssetName(w,h);cache[key]=sprite;return sprite;
        }
        public static Texture2D Draw(int w,int h)
        {
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name=AssetName(w,h),filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int edge=Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y));
                bool cut=(x<3&&y<3-x)||(x<3&&h-1-y<3-x)||(w-1-x<3&&y<3-(w-1-x))||(w-1-x<3&&h-1-y<3-(w-1-x));
                if(cut)continue;
                Color32 color;
                if(edge==0)color=new Color32(19,21,32,255);
                else if(edge==1)color=new Color32(103,108,132,255);
                else if(edge==2)color=y>h/2?new Color32(68,74,99,255):new Color32(32,36,54,255);
                else {
                    int shade=(y*4/Mathf.Max(1,h))*2;
                    color=new Color32((byte)(34+shade),(byte)(37+shade),(byte)(55+shade),255);
                    if(y==h-5&&x>=10&&x<w-10)color=new Color32(74,79,100,255);
                    if(y==4&&x>=10&&x<w-10)color=new Color32(25,29,44,255);
                    // Corner inlays stay four pixels wide at every aspect ratio.
                    int cx=Mathf.Min(x,w-1-x),cy=Mathf.Min(y,h-1-y);
                    if(cx>=5&&cx<=8&&cy>=5&&cy<=8)color=(cx==5||cy==8)?new Color32(189,185,157,255):new Color32(118,118,111,255);
                }
                pixels[y*w+x]=color;
            }
            texture.SetPixels32(pixels);texture.Apply();return texture;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach(var sprite in cache.Values)if(sprite!=null)Object.Destroy(sprite);cache.Clear();
            foreach(var texture in generated)if(texture!=null)Object.Destroy(texture);generated.Clear();
        }
    }
}