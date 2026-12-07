using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Rushitadel.Combat;
using Rushitadel.Player;

namespace Rushitadel.Presentation
{
    // Scene-local presentation only: never changes time scale, transforms of combatants,
    // colliders, damage, invulnerability or camera aiming. Fixed pools bound rapid-fire cost.
    [DefaultExecutionOrder(160)]
    public sealed class CombatHitFeedback : MonoBehaviour
    {
        sealed class Particle{public SpriteRenderer view;public Vector3 velocity;public float age,duration,size;public bool ring;public Color color;}
        sealed class Flash{public SpriteRenderer view,source;public float remaining,duration;public readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();}
        const int ParticleCapacity=96, FlashCapacity=64;
        readonly Particle[] particles=new Particle[ParticleCapacity];
        readonly Flash[] flashes=new Flash[FlashCapacity];
        readonly AudioSource[] voices=new AudioSource[8];AudioSource playerVoice;
        readonly AudioClip[] hits=new AudioClip[4],kills=new AudioClip[3],hurts=new AudioClip[2];
        readonly List<SpriteRenderer> renderers=new List<SpriteRenderer>(24);
        readonly System.Random random=new System.Random(725);
        Image[] edges=new Image[4];Material silhouette;Texture2D pixelTexture,ringTexture;Sprite pixel,ring;
        int particleCursor,playerParticleCursor,flashCursor,playerFlashCursor,voiceCursor;
        readonly AudioSource[] breakVoices=new AudioSource[3];
        readonly AudioClip[] breaks=new AudioClip[3];
        int breakVoiceCursor;
        float nextBreakSound;
        public int ProjectileBreaksShown{get;private set;}
        public int ProjectileBreakSoundsPlayed{get;private set;}
        public static void ProjectileBroken(Vector3 position)
        {
            if(!Application.isPlaying||Time.timeScale<=0)return;
            var feedback=Get();feedback.ProjectileBreaksShown++;
            if(Time.unscaledTime<feedback.nextBreakSound)return;
            feedback.nextBreakSound=Time.unscaledTime+.065f;
            feedback.Burst(position,new Color(.87f,.94f,1),3,false,false);
            var voice=feedback.breakVoices[feedback.breakVoiceCursor++%feedback.breakVoices.Length];
            voice.Stop();voice.pitch=.96f+(float)feedback.random.NextDouble()*.08f;
            voice.PlayOneShot(feedback.breaks[feedback.random.Next(feedback.breaks.Length)],.28f);
            feedback.ProjectileBreakSoundsPlayed++;
        }
        float nextHitSound,nextKillSound,nextEnemyBurst,nextPlayerSound,edgeAge=1,edgeDuration=.28f;
        public static CombatHitFeedback Instance{get;private set;}
        public int EnemyHitsShown{get;private set;}public int PlayerHitsShown{get;private set;}
        public int EnemySoundsPlayed{get;private set;}public int PlayerSoundsPlayed{get;private set;}
        public int ActiveParticles{get;private set;}public int ActiveFlashes{get;private set;}
        public float HurtOpacity{get;private set;}
        public const int MaximumParticles=ParticleCapacity;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetStatic()=>Instance=null;
        static CombatHitFeedback Get(){if(Instance==null)Instance=new GameObject("Combat hit feedback").AddComponent<CombatHitFeedback>();return Instance;}
        public static void EnemyHit(EnemyController enemy,float actualDamage,bool lethal)
        {
            if(!Application.isPlaying||Time.timeScale<=0||enemy==null||actualDamage<=0)return;
            Get().ShowEnemy(enemy,lethal);
        }
        public static void PlayerHit(PlayerHealth player,float actualDamage)
        {
            if(!Application.isPlaying||Time.timeScale<=0||player==null||actualDamage<=0)return;
            Get().ShowPlayer(player);
        }
        void Awake()
        {
            Instance=this;var shader=Resources.Load<Shader>("Feedback/HitSilhouette");silhouette=new Material(shader);
            pixelTexture=new Texture2D(1,1);pixelTexture.SetPixel(0,0,Color.white);pixelTexture.Apply();pixel=Sprite.Create(pixelTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);
            ringTexture=new Texture2D(32,32);ringTexture.filterMode=FilterMode.Point;var colors=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f));colors[y*32+x]=d>12.5f&&d<14.5f?Color.white:Color.clear;}
            ringTexture.SetPixels(colors);ringTexture.Apply();ring=Sprite.Create(ringTexture,new Rect(0,0,32,32),Vector2.one*.5f,32);
            for(int i=0;i<particles.Length;i++)particles[i]=new Particle{view=View("Impact particle",130)};
            for(int i=0;i<flashes.Length;i++){flashes[i]=new Flash{view=View("Hit silhouette",125)};flashes[i].view.sharedMaterial=silhouette;}
            for(int i=0;i<voices.Length;i++)voices[i]=Voice();playerVoice=Voice();
            for(int i=0;i<breaks.Length;i++){breakVoices[i]=Voice();breaks[i]=Sound("Projectile break "+i,.095f,520+i*35,.12f);}
            for(int i=0;i<hits.Length;i++)hits[i]=Sound("Metal hit "+i,.13f,380+i*53,.25f);
            for(int i=0;i<kills.Length;i++)kills[i]=Sound("Armor break "+i,.23f,105+i*22,.5f);
            for(int i=0;i<hurts.Length;i++)hurts[i]=Sound("Player damage "+i,.26f,160+i*35,.32f);
            var canvasObject=new GameObject("Damage edges");canvasObject.transform.SetParent(transform,false);var canvas=canvasObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;
            for(int i=0;i<4;i++)
            {
                var go=new GameObject("Damage edge "+i,typeof(RectTransform),typeof(Image));go.transform.SetParent(canvasObject.transform,false);edges[i]=go.GetComponent<Image>();edges[i].raycastTarget=false;edges[i].color=Color.clear;
                var r=edges[i].rectTransform;r.anchorMin=i==0?Vector2.zero:i==1?new Vector2(0,.98f):i==2?Vector2.zero:new Vector2(.985f,0);
                r.anchorMax=i==0?new Vector2(1,.02f):i==1?Vector2.one:i==2?new Vector2(.015f,1):Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            }
        }
        SpriteRenderer View(string label,int order){var go=new GameObject(label);go.transform.SetParent(transform,false);var s=go.AddComponent<SpriteRenderer>();s.sprite=pixel;s.sortingOrder=order;s.enabled=false;return s;}
        AudioSource Voice(){var go=new GameObject("Impact voice");go.transform.SetParent(transform,false);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;var channel=go.AddComponent<AudioChannel>();channel.baseVolume=.65f;s.volume=.65f*(GameSettings.Live!=null?GameSettings.Live.effects:1);return s;}
        AudioClip Sound(string label,float duration,float hz,float noise)
        {
            const int rate=22050;int count=Mathf.CeilToInt(rate*duration);var samples=new float[count];
            for(int i=0;i<count;i++){float t=i/(float)rate;float envelope=Mathf.Min(1,t/.003f)*Mathf.Exp(-t*22)*Mathf.Clamp01((duration-t)/.02f);float tone=Mathf.Sin(2*Mathf.PI*(hz*t-hz*.3f*t*t/duration));samples[i]=(tone*.55f+((float)random.NextDouble()*2-1)*noise)*envelope*.65f;}
            var clip=AudioClip.Create(label,count,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void ShowEnemy(EnemyController enemy,bool lethal)
        {
            EnemyHitsShown++;FlashBody(enemy.transform,false);
            if(Time.unscaledTime>=nextEnemyBurst){nextEnemyBurst=Time.unscaledTime+.018f;Burst(enemy.transform.position,lethal?new Color(1,.63f,.24f):new Color(1,.88f,.56f),lethal?8:4,false,lethal);}
            if(lethal&&Time.unscaledTime>=nextKillSound){nextKillSound=Time.unscaledTime+.10f;Play(kills[random.Next(kills.Length)],.55f,enemy.transform.position);}
            else if(!lethal&&Time.unscaledTime>=nextHitSound){nextHitSound=Time.unscaledTime+.055f;Play(hits[random.Next(hits.Length)],.32f,enemy.transform.position);}
        }
        void ShowPlayer(PlayerHealth player)
        {
            PlayerHitsShown++;FlashBody(player.transform,true);edgeAge=0;
            Burst(player.transform.position,new Color(1,.48f,.4f),7,true,true);
            if(Time.unscaledTime>=nextPlayerSound){nextPlayerSound=Time.unscaledTime+.16f;playerVoice.pitch=.97f+(float)random.NextDouble()*.06f;playerVoice.PlayOneShot(hurts[random.Next(hurts.Length)],.85f);PlayerSoundsPlayed++;}
        }
        void Play(AudioClip clip,float volume,Vector3 at){var source=voices[voiceCursor++%voices.Length];source.Stop();source.pitch=.92f+(float)random.NextDouble()*.16f;source.panStereo=Camera.main!=null?Mathf.Clamp((at.x-Camera.main.transform.position.x)*.06f,-.35f,.35f):0;source.PlayOneShot(clip,volume);EnemySoundsPlayed++;}
        void FlashBody(Transform target,bool player)
        {
            renderers.Clear();target.GetComponentsInChildren(false,renderers);int count=0;
            foreach(var source in renderers)
            {
                if(source==null||!source.enabled||source.sprite==null||source.GetComponentInParent<CombatHitFeedback>()!=null||source.sortingOrder>108&&player)continue;
                // Ignore small status/particle overlays; keep the body and mounted turrets readable.
                if(source.bounds.size.magnitude<.12f)continue;
                if(player&&source.name!="Modular Hull"&&source.name!="Transformation Sprite")continue;
                Flash f=null;foreach(var existing in flashes)if(existing.source==source){f=existing;break;}
                if(f==null)f=flashes[player?48+playerFlashCursor++%16:flashCursor++%48];
                f.source=source;f.duration=player?.14f:.085f;f.remaining=f.duration;f.view.enabled=true;f.view.color=player?new Color(1,.82f,.78f,.7f):new Color(1,.96f,.8f,.7f);SyncFlash(f);
                if(++count>=(player?16:8))break;
            }
        }
        void SyncFlash(Flash f){var s=f.source;s.GetPropertyBlock(f.properties);f.view.SetPropertyBlock(f.properties);f.view.sprite=s.sprite;f.view.flipX=s.flipX;f.view.flipY=s.flipY;f.view.sortingLayerID=s.sortingLayerID;f.view.sortingOrder=s.sortingOrder+1;f.view.transform.SetPositionAndRotation(s.transform.position,s.transform.rotation);f.view.transform.localScale=s.transform.lossyScale;}
        void Burst(Vector3 at,Color color,int count,bool player,bool strong)
        {
            for(int i=0;i<count;i++)
            {
                var p=particles[player?72+playerParticleCursor++%24:particleCursor++%72];float angle=(float)random.NextDouble()*Mathf.PI*2;
                p.view.enabled=true;p.view.sprite=pixel;p.view.transform.position=at;p.view.transform.rotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);p.color=color;p.ring=false;p.age=0;p.duration=strong?.22f:.14f;p.size=strong?.07f:.045f;p.velocity=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*(strong?2.2f:1.5f);
            }
            if(strong){var p=particles[player?72+playerParticleCursor++%24:particleCursor++%72];p.view.enabled=true;p.view.sprite=ring;p.view.transform.position=at;p.view.transform.rotation=Quaternion.identity;p.color=color;p.ring=true;p.age=0;p.duration=.24f;p.size=player?.55f:.22f;p.velocity=Vector3.zero;}
        }
        void LateUpdate()
        {
            float dt=Time.deltaTime;
            // Fade a lethal hit on the game-over screen even though gameplay has stopped.
            if(Time.timeScale<=0&&PlayerHealth.Instance!=null&&!PlayerHealth.Instance.IsAlive)dt=Time.unscaledDeltaTime;
            ActiveParticles=ActiveFlashes=0;
            foreach(var p in particles){if(!p.view.enabled)continue;p.age+=dt;if(p.age>=p.duration){p.view.enabled=false;continue;}float t=p.age/p.duration;p.view.transform.position+=p.velocity*dt;p.view.transform.localScale=p.ring?Vector3.one*(p.size+t*.9f):new Vector3(p.size*(1-t),p.size*2.4f*(1-t),1);var c=p.color;c.a=(1-t)*(p.ring?.55f:1);p.view.color=c;ActiveParticles++;}
            foreach(var f in flashes){if(!f.view.enabled)continue;f.remaining-=dt;if(f.remaining<=0||f.source==null||!f.source.enabled){f.view.enabled=false;f.source=null;continue;}SyncFlash(f);var c=f.view.color;c.a=.7f*f.remaining/f.duration;f.view.color=c;ActiveFlashes++;}
            edgeAge+=dt;HurtOpacity=Mathf.Clamp01(1-edgeAge/edgeDuration)*.22f;foreach(var e in edges)e.color=new Color(.9f,.18f,.12f,HurtOpacity);
        }
        void OnDestroy(){foreach(var c in breaks)if(c!=null)Destroy(c);if(Instance==this)Instance=null;foreach(var c in hits)if(c!=null)Destroy(c);foreach(var c in kills)if(c!=null)Destroy(c);foreach(var c in hurts)if(c!=null)Destroy(c);if(silhouette!=null)Destroy(silhouette);if(pixel!=null)Destroy(pixel);if(ring!=null)Destroy(ring);if(pixelTexture!=null)Destroy(pixelTexture);if(ringTexture!=null)Destroy(ringTexture);}
    }
}
