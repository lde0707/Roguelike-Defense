using UnityEngine;

namespace Rushitadel.Presentation
{
    // Inner rim: does not enlarge collision bounds or narrow a bullet-hell escape gap.
    [DefaultExecutionOrder(110),DisallowMultipleComponent]
    public sealed class HostileProjectileOutline : MonoBehaviour
    {
        private static Material material;
        private SpriteRenderer source,view;
        private MaterialPropertyBlock properties;
        private void Awake(){properties=new MaterialPropertyBlock();source=transform.parent!=null?transform.parent.GetComponent<SpriteRenderer>():null;view=GetComponent<SpriteRenderer>();}
        public static void Attach(SpriteRenderer source)
        {
            if(source==null||source.GetComponentInChildren<HostileProjectileOutline>()!=null)return;
            var child=new GameObject("Hostile contrast rim");child.transform.SetParent(source.transform,false);
            var view=child.AddComponent<SpriteRenderer>();
            var rim=child.AddComponent<HostileProjectileOutline>();rim.source=source;
            rim.view=view;rim.Sync();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){if(material!=null)Destroy(material);material=null;}
        private void LateUpdate()=>Sync();
        private void Sync()
        {
            if(source==null||view==null)return;
            view.enabled=source.enabled&&source.sprite!=null&&source.gameObject.activeInHierarchy;
            if(!view.enabled)return;
            if(material==null)material=new Material(Resources.Load<Shader>("ProjectileArt/HostileOutline"));
            view.sharedMaterial=material;view.sprite=source.sprite;
            view.sortingLayerID=source.sortingLayerID;view.sortingOrder=source.sortingOrder+1;
            view.flipX=source.flipX;view.flipY=source.flipY;view.drawMode=source.drawMode;view.tileMode=source.tileMode;view.size=source.size;
            view.color=new Color(1,1,1,source.color.a);
            var rect=source.sprite.textureRect;var texture=source.sprite.texture;
            properties.SetVector("_SpriteRect",new Vector4(rect.xMin/texture.width,rect.yMin/texture.height,rect.xMax/texture.width,rect.yMax/texture.height));
            view.SetPropertyBlock(properties);
        }
    }
}
