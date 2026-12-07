using System.Collections.Generic;
using UnityEngine;
using Rushitadel.Progression;

namespace Rushitadel.Presentation
{
    // Presentation only. Observe real health phases immediately, independently of
    // long attack coroutines. No damage, invulnerability, camera shake or time stop.
    public sealed class BossPhaseFeedback : MonoBehaviour
    {
        sealed class Halo { public SpriteRenderer body; public LineRenderer line; public int echo; public Color tint; }
        readonly List<Halo> halos=new();
        CampaignBoss boss;
        AudioSource voice;
        AudioClip chime;
        Material material;
        int highestPhase;
        float age=1;
        bool paused;
        const float Duration=.75f;
        public int TransitionsShown { get; private set; }
        public bool IsVisible => age<Duration;

        public void Configure(CampaignBoss owner)
        {
            boss=owner;highestPhase=owner.Phase;
            material=new Material(Shader.Find("Sprites/Default"));
            var sound=new GameObject("Phase transition sound");sound.transform.SetParent(transform,false);
            voice=sound.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;
            var channel=sound.AddComponent<AudioChannel>();channel.baseVolume=.38f;
            voice.volume=.38f*(GameSettings.Live!=null?GameSettings.Live.effects:1);
            chime=CreateChime();voice.clip=chime;
            int index=0;
            foreach(var animation in owner.GetComponentsInChildren<ThemeBossAnimation>())
            {
                var body=animation.GetComponent<SpriteRenderer>();if(body==null)continue;
                Color tint=owner.Kind==BossKind.Lava?new Color(1,.63f,.3f):
                    owner.Kind==BossKind.Butterfly?new Color(.94f,.65f,.86f):
                    owner.Kind==BossKind.Twins&&index%2==1?new Color(1,.86f,.43f):new Color(.55f,.85f,1);
                for(int echo=0;echo<2;echo++)
                {
                    var go=new GameObject("Phase halo");go.transform.SetParent(transform,false);
                    var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;
                    line.useWorldSpace=true;line.loop=true;line.positionCount=32;
                    line.widthMultiplier=.035f;line.sortingLayerID=body.sortingLayerID;
                    line.sortingOrder=body.sortingOrder-1;line.enabled=false;
                    halos.Add(new Halo{body=body,line=line,echo=echo,tint=tint});
                }
                index++;
            }
        }

        void Update()
        {
            if(boss==null||boss.Health==null)return;
            if(!boss.Health.IsAlive){Hide();voice.Stop();return;}
            if(Time.timeScale<=0){if(!paused){voice.Pause();paused=true;}return;}
            if(paused){voice.UnPause();paused=false;}
            if(boss.Phase>highestPhase)
            {
                // A large hit skipping a phase produces one cue for the destination.
                highestPhase=boss.Phase;TransitionsShown++;age=0;
                voice.pitch=highestPhase>=2?1.12f:1;voice.Play();
            }
            if(age>=Duration)return;
            age+=Time.deltaTime;
            foreach(var halo in halos)
            {
                float t=(age-halo.echo*.13f)/(Duration-halo.echo*.13f);
                bool visible=t>=0&&t<1&&halo.body!=null&&halo.body.enabled&&halo.body.gameObject.activeInHierarchy;
                halo.line.enabled=visible;if(!visible)continue;
                var bounds=halo.body.bounds;float expansion=.15f+t*.65f;
                var radius=new Vector2(bounds.extents.x+expansion,bounds.extents.y*.8f+expansion);
                for(int i=0;i<32;i++)
                {
                    float angle=i*Mathf.PI*2/32;
                    halo.line.SetPosition(i,bounds.center+new Vector3(Mathf.Cos(angle)*radius.x,Mathf.Sin(angle)*radius.y,0));
                }
                var color=halo.tint;color.a=.34f*(1-t);
                halo.line.startColor=halo.line.endColor=color;
            }
        }

        void Hide(){age=Duration;foreach(var halo in halos)if(halo.line!=null)halo.line.enabled=false;}
        static AudioClip CreateChime()
        {
            const int rate=22050;const float duration=.46f;
            var samples=new float[Mathf.CeilToInt(rate*duration)];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                // Soft two-note retro rise, no noise burst or harsh high-frequency square wave.
                float first=Mathf.Sin(2*Mathf.PI*330*t)*Mathf.Exp(-t*12);
                float u=Mathf.Max(0,t-.11f);
                float second=t>=.11f?Mathf.Sin(2*Mathf.PI*495*u)*Mathf.Exp(-u*9)*Mathf.Min(1,u/.008f):0;
                float envelope=Mathf.Min(1,t/.008f)*Mathf.Clamp01((duration-t)/.07f);
                samples[i]=(first*.42f+second*.5f)*envelope;
            }
            var clip=AudioClip.Create("Boss phase rise",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void OnDestroy(){if(material!=null)Destroy(material);if(chime!=null)Destroy(chime);}
    }
}
