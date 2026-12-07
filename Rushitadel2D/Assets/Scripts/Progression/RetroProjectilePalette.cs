using UnityEngine;
namespace Rushitadel.Progression
{
    // Shared palette materials, not per-bullet material instances. Cream hostile cores
    // and dark outlines remain distinct from the player's blue/white shots.
    internal static class RetroProjectilePalette
    {
        private static readonly Material[] palettes=new Material[5];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        { for(int i=0;i<palettes.Length;i++){if(palettes[i]!=null)Object.Destroy(palettes[i]);palettes[i]=null;} }
        public static void Apply(GameObject projectile,BossKind kind,int side)
        {
            int index=(int)kind+(kind==BossKind.Twins&&side==1?1:0);
            if(palettes[index]==null)
            {
                var shader=Resources.Load<Shader>("ProjectileArt/RetroProjectile");if(shader==null)return;
                var material=new Material(shader){name="Retro boss palette "+index};
                Color body=index switch{0=>new Color(.82f,.42f,.65f),1=>new Color(.95f,.39f,.18f),2=>new Color(.38f,.65f,.85f),3=>new Color(.29f,.72f,.66f),_=>new Color(.82f,.65f,.25f)};
                material.SetColor("_Dark",new Color(.17f,.13f,.23f));material.SetColor("_Middle",body);
                material.SetColor("_Core",new Color(1,.91f,.68f));palettes[index]=material;
            }
            foreach(var sprite in projectile.GetComponentsInChildren<SpriteRenderer>())
                if(sprite.GetComponent<Rushitadel.Presentation.HostileProjectileOutline>()==null)sprite.sharedMaterial=palettes[index];
        }
    }
}
