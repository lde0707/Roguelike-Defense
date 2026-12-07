using System.Collections.Generic;
using UnityEngine;

namespace Rushitadel.World
{
    public enum PressureTheme { Grass, Fire, Ice, Water, Electric }
    public sealed class ThemePressureVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private SpriteRenderer[] accents;
        [SerializeField] private Sprite square;
        [SerializeField] private Sprite circle;
        [SerializeField] private bool rear;
        private static readonly Dictionary<string,Sprite[]> frames=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFrameCache()
        {
            foreach(var sequence in frames.Values)
                if(sequence!=null)foreach(var frame in sequence)if(frame!=null)Destroy(frame);
            frames.Clear();
        }
        private SpriteRenderer strip;
        private Material stripMaterial;
        private Sprite[] sequence;
        private Vector2 size;
        private float elapsed;
        public int FrameIndex {get;private set;}
        public int FrameCount=>sequence?.Length??0;
        public void Configure(SpriteRenderer background,SpriteRenderer[] details,Sprite quad,Sprite round,bool isRear)
        {fill=background;accents=details;square=quad;circle=round;rear=isRear;}
        public static string ThemeFolder(PressureTheme value)=>value==PressureTheme.Grass?"Grass":value==PressureTheme.Fire?"Fire":value==PressureTheme.Ice?"Ice":"WaterElectric";
        public static string HazardName(PressureTheme value)=>value switch
        {PressureTheme.Grass=>"CREEPING VINES",PressureTheme.Fire=>"LAVA SURGE",PressureTheme.Ice=>"FREEZING GROUND",_=>"ELECTRIC TSUNAMI"};
        public void SetSize(Vector2 value){size=value;Layout();}
        public void ApplyTheme(PressureTheme value)
        {
            if(!rear)return;
            if(fill!=null)fill.enabled=false;
            if(accents!=null)foreach(var accent in accents)if(accent!=null)accent.enabled=false;
            string folder=ThemeFolder(value);
            if(!frames.TryGetValue(folder,out sequence)||sequence==null||sequence.Length==0||System.Array.Exists(sequence,frame=>frame==null||frame.texture==null))
            {
                sequence=new Sprite[12];
                for(int i=0;i<sequence.Length;i++)
                {
                    var tex=Resources.Load<Texture2D>("PressureArt/"+folder+"/"+i.ToString("00"));
                    if(tex==null){Debug.LogError("Missing pressure frame "+folder+"/"+i);continue;}
                    sequence[i]=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
                }
                frames[folder]=sequence;
            }
            if(strip==null)
            {
                var go=new GameObject("Continuous ground pursuit");go.transform.SetParent(transform,false);
                strip=go.AddComponent<SpriteRenderer>();strip.sortingOrder=40;
                stripMaterial=new Material(Resources.Load<Shader>("PressureArt/CliffBlend"));
                strip.sharedMaterial=stripMaterial;
            }
            elapsed=0;FrameIndex=0;Present();
        }
        private void Layout()
        {
            if(strip==null||strip.sprite==null)return;
            strip.transform.localPosition=Vector3.zero;
            strip.transform.localScale=new Vector3(size.x/strip.sprite.bounds.size.x,size.y/strip.sprite.bounds.size.y,1);
            // One quad and one animation clock: no overlaps, per-tile phases or moving world-space dither.
            stripMaterial.SetFloat("_Width",Mathf.Abs(size.x*transform.lossyScale.x));
        }
        private void Present()
        {
            if(sequence==null||strip==null)return;
            strip.sprite=sequence[FrameIndex];
            if(strip.sprite==null)return;
            stripMaterial.mainTexture=strip.sprite.texture;
            Layout();
        }
        private void Start(){if(rear)ApplyTheme(ForwardPressureController.Instance!=null?ForwardPressureController.Instance.Theme:PressureTheme.Grass);}
        private void Update()
        {
            if(!rear||sequence==null||Time.timeScale<=0)return;
            elapsed+=Time.deltaTime;int next=(int)(elapsed*10)%sequence.Length;
            if(next==FrameIndex)return;FrameIndex=next;Present();
        }
        private void OnDestroy(){if(stripMaterial!=null)Destroy(stripMaterial);}
    }
}
