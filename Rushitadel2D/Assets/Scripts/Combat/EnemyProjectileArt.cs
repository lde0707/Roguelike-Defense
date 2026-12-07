using System.Collections.Generic;
using UnityEngine;
using Rushitadel.World;

namespace Rushitadel.Combat
{
    public static class EnemyProjectileArt
    {
        private static readonly Dictionary<string,Sprite> sprites=new();
        private static readonly Dictionary<string,Material> materials=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetArtCache()
        {
            foreach(var sprite in sprites.Values)if(sprite!=null)Object.Destroy(sprite);
            foreach(var material in materials.Values)if(material!=null)Object.Destroy(material);
            sprites.Clear();materials.Clear();
        }
        public static string PathFor(PressureTheme theme,int variant)=>"EnemyProjectiles/"+EnemyArchetype.ThemeFolder(theme)+"/"+(variant<5?"N0"+(variant+1):"E0"+(variant-4));
        public static Sprite Load(string path)
        {
            if(sprites.TryGetValue(path,out var found)&&found!=null&&found.texture!=null)return found;
            var texture=Resources.Load<Texture2D>(path);
            if(texture==null){Debug.LogError("Missing enemy projectile: "+path);return null;}
            int border=texture.width>=56?4:2;
            return sprites[path]=Sprite.Create(texture,new Rect(border,border,texture.width-border*2,texture.height-border*2),Vector2.one*.5f,texture.width,0,SpriteMeshType.FullRect);
        }
        public static void Apply(EnemyProjectileController shot,PressureTheme theme,int variant)
        {
            string path=PathFor(theme,variant);
            var sprite=Load(path);if(sprite==null)return;
            foreach(var renderer in shot.GetComponentsInChildren<SpriteRenderer>())renderer.enabled=false;
            var visual=new GameObject("Round enemy projectile");visual.transform.SetParent(shot.transform,false);
            var sr=visual.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=112;
            if(!materials.TryGetValue(path,out var material)||material==null||material.shader==null)materials[path]=material=new Material(Shader.Find("Sprites/Default")){mainTexture=sprite.texture};
            sr.sharedMaterial=material;
            // Match round art to its real hitbox while leaving navigable formation gaps.
            float diameter=variant>=5?.56f:.46f;
            float scale=diameter/(sprite.bounds.size.x*Mathf.Abs(shot.transform.lossyScale.x));
            visual.transform.localScale=Vector3.one*scale;
            shot.FitVisualCollision(Vector2.one*diameter);
            var motion=shot.GetComponent<Rushitadel.Presentation.HostileProjectileVfx>();
            if(motion==null)motion=shot.gameObject.AddComponent<Rushitadel.Presentation.HostileProjectileVfx>();
            motion.Configure(sr);
        }
    }
}
