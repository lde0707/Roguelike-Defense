using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Rushitadel.Combat;

namespace Rushitadel.Progression
{
    public sealed partial class CampaignBoss
    {
        // World-space corridor includes a full player body plus the largest bullet outline.
        // Keep it fixed within a phrase; move it only after clearing the previous phrase.
        public float RetroSafeX { get; private set; }
        private float retroBottom, retroTop;
        private const float CorridorHalfWidth = .95f;
        private static readonly string[] RetroNames = {
            "꽃잎 개화", "조준 부채", "쌍나선", "계단 탄막", "별빛 장미",
            "교대 삼연 광선", "결정 연사", "물결 직조", "열리는 탄문", "연쇄 삼연 광선",
            "호위 편대", "예고 돌진", "대칭 피날레" };

        private void ClearRetroProjectiles()
        {
            foreach(var shot in bullets)
                if(shot!=null && shot.GetComponent<BossShotMotion>()!=null)
                { shot.gameObject.SetActive(false); Destroy(shot.gameObject); }
            foreach(var beam in lasers)if(beam!=null){beam.gameObject.SetActive(false);Destroy(beam.gameObject);}
            bullets.RemoveAll(s=>s==null || !s.gameObject.activeSelf);
            lasers.Clear();
        }

        // Slab intersection against an inflated lower-arena escape strip.
        // Straight trajectories are deliberately used: curves come from emitter phase,
        // so a bullet cannot unexpectedly turn back into a previously clear lane.
        public static bool RetroRayHitsLane(Vector2 origin,Vector2 direction,float laneX,float bottom,float top,float halfWidth)
        {
            float enter=0,exit=100;
            for(int axis=0;axis<2;axis++)
            {
                float o=axis==0?origin.x:origin.y,d=axis==0?direction.x:direction.y;
                float lo=axis==0?laneX-halfWidth:bottom,hi=axis==0?laneX+halfWidth:top;
                if(Mathf.Abs(d)<.00001f){if(o<lo||o>hi)return false;continue;}
                float a=(lo-o)/d,b=(hi-o)/d;if(a>b){float swap=a;a=b;b=swap;}
                enter=Mathf.Max(enter,a);exit=Mathf.Min(exit,b);if(enter>exit)return false;
            }
            return exit>=0;
        }

        private bool RetroClear(Vector2 origin,Vector2 direction,float padding=.42f)
            =>!RetroRayHitsLane(origin,direction,RetroSafeX,retroBottom-padding,retroTop+padding,CorridorHalfWidth+padding);

        private void RetroFire(Vector2 origin,float angle,int side=0,float speed=2.1f,float radius=.11f)
        {
            Vector2 direction=Quaternion.Euler(0,0,angle)*Vector2.down;
            if(!RetroClear(origin,direction))return;
            var shot=FireAt(origin,direction,PartOrb(side),14,speed,radius);
            if(shot!=null)RetroProjectilePalette.Apply(shot.gameObject,Kind,side);
        }

        private Transform RetroSource(int side)
        {
            if(Kind==BossKind.Twins&&!TwinAlive(side))return null;
            return BarrageSource(side);
        }

        private IEnumerator RetroPattern(int pattern)
        {
            ClearRetroProjectiles();
            var camera=Camera.main;float cy=camera!=null?camera.transform.position.y:0;
            float cx=camera!=null?camera.transform.position.x:0;
            retroBottom=cy-(camera!=null?camera.orthographicSize:5.4f)-1;
            retroTop=cy+.8f;
            RetroSafeX=cx+(((pattern+(int)Kind)%3)-1)*2.2f;
            string theme=Kind==BossKind.Butterfly?"나비":Kind==BossKind.Lava?"화염":Kind==BossKind.Ice?"빙결":"수압·전격";
            PatternLabel=theme+" · "+RetroNames[pattern];
            for(int side=0;side<2;side++){var source=RetroSource(side);if(source!=null)CuePart(source,1.35f,4,.5f);}
            // A short, quiet mint marker identifies the opening without obscuring bullets.
            bool laserPhrase=pattern==5||pattern==9||((Kind==BossKind.Lava||Kind==BossKind.Twins)&&(pattern==10||pattern==12));
            if(!laserPhrase)for(int side=-1;side<=1;side+=2)
                RetroGuide(new Vector2(RetroSafeX+side*CorridorHalfWidth,retroBottom+1),new Vector2(RetroSafeX+side*CorridorHalfWidth,retroTop),1.35f,new Color(.65f,.85f,.73f,.38f));
            yield return new WaitForSeconds(1.35f);
            switch(pattern)
            {
                case 0: yield return RetroBloom(false);break;
                case 1: yield return RetroAimedFans();break;
                case 2: yield return RetroStreams(false);break;
                case 3: yield return RetroCurtain();break;
                case 4: yield return RetroBloom(true);break;
                case 5: yield return RetroBeams(2);break;
                case 6: yield return RetroCrystals();break;
                case 7: yield return RetroStreams(true);break;
                case 8: yield return RetroGates();break;
                case 9: yield return RetroBeams(3);break;
                case 10: yield return RetroFormation(false,false);break;
                case 11: yield return RetroFormation(true,false);break;
                default: yield return RetroFormation(false,true);break;
            }
            yield return new WaitForSeconds(.65f);
        }

        private IEnumerator RetroBloom(bool rose)
        {
            int petals=Kind==BossKind.Butterfly?5:Kind==BossKind.Lava?4:6;
            for(int wave=0;wave<(rose?4:3)+Phase;wave++)
            {
                for(int side=0;side<2;side++)
                {
                    var source=RetroSource(side);if(source==null)continue;
                    for(int n=0;n<24;n++)
                    {
                        float a=n*15+wave*(rose?11:5)*(side==0?1:-1);
                        if(Kind==BossKind.Lava)a+=(wave%2)*7.5f;
                        if(Kind==BossKind.Ice)a=Mathf.Round(a/10)*10;
                        if(Kind==BossKind.Twins)a+=side==0?wave*4:-wave*4;
                        float speed=1.65f+.55f*(1+Mathf.Cos(n*Mathf.PI/12*petals))*.5f;
                        RetroFire(source.position,a,side,speed);
                    }
                }
                yield return new WaitForSeconds(rose?.6f:.8f);
            }
        }

        private IEnumerator RetroAimedFans()
        {
            // Lock every fan's aim during its own visible warning, never chase after release.
            for(int wave=0;wave<3+Phase;wave++)
            {
                int side=wave%2;var source=RetroSource(side);if(source==null)continue;
                Vector2 origin=source.position,aim=Aim(origin);
                float angle=Vector2.SignedAngle(Vector2.down,aim);
                RetroGuide(origin,origin+aim*11,.65f,new Color(1,.72f,.4f,.5f));
                yield return new WaitForSeconds(.65f);
                for(int i=-5;i<=5;i++)RetroFire(origin,angle+i*11,side,Kind==BossKind.Twins?2.5f:2.15f);
                yield return new WaitForSeconds(.45f);
            }
        }

        private IEnumerator RetroStreams(bool weave)
        {
            // Different emitter choreography, not just recoloured copies of one spiral.
            int beats=16+Phase*2;
            for(int beat=0;beat<beats;beat++)
            {
                for(int side=0;side<2;side++)
                {
                    var source=RetroSource(side);if(source==null)continue;
                    float mirror=side==0?1:-1;
                    if(Kind==BossKind.Butterfly)
                    {
                        float angle=mirror*(weave?Mathf.Sin(beat*.36f)*55:beat*12-80);
                        for(int arm=-1;arm<=1;arm++)RetroFire(source.position,angle+arm*28,side,1.85f,.10f);
                    }
                    else if(Kind==BossKind.Lava)
                    {
                        if(beat%4==3)continue; // three drum hits, one breath
                        float angle=mirror*(-48+(beat/4)*24+(beat%3)*8);
                        for(int arm=-1;arm<=1;arm++)RetroFire(source.position,angle+arm*17,side,2.15f,.11f);
                    }
                    else if(Kind==BossKind.Ice)
                    {
                        if(beat%2!=0)continue;
                        for(int arm=0;arm<6;arm++)RetroFire(source.position,arm*60+mirror*beat*7,side,1.75f+(beat%4)*.12f,.11f);
                    }
                    else
                    {
                        float angle=mirror*Mathf.Sin(beat*.38f)*58;
                        // Water draws wide slow ribbons; electricity threads faster needles.
                        for(int arm=-1;arm<=1;arm++)RetroFire(source.position,angle+arm*(side==0?24:14),side,side==0?1.8f:2.3f,side==0?.12f:.085f);
                    }
                }
                yield return new WaitForSeconds(Kind==BossKind.Lava?.25f:.24f);
            }
        }

        private IEnumerator RetroCurtain()
        {
            for(int wave=0;wave<4+Phase;wave++)
            {
                for(int side=0;side<2;side++)
                {
                    var source=RetroSource(side);if(source==null)continue;
                    // Fan emission stays attached to the actual boss; staggered velocity
                    // turns concentric arcs into a descending stair instead of spawning walls.
                    for(int n=-6;n<=6;n++)RetroFire(source.position,n*12+(wave%2)*6,side,1.65f+(wave%2)*.25f);
                }
                yield return new WaitForSeconds(.85f);
            }
        }

        private IEnumerator RetroCrystals()
        {
            for(int wave=0;wave<7+Phase;wave++)
            {
                int side=wave%2;var source=RetroSource(side);if(source==null)continue;
                for(int layer=0;layer<2;layer++)for(int n=0;n<12;n++)
                    RetroFire(source.position,n*30+wave*8+layer*15,side,1.75f+layer*.45f,layer==0?.12f:.09f);
                yield return new WaitForSeconds(.55f);
            }
        }

        private IEnumerator RetroGates()
        {
            for(int wave=0;wave<4+Phase;wave++)
            {
                for(int side=0;side<2;side++)
                {
                    var source=RetroSource(side);if(source==null)continue;
                    int opening=(wave%3-1)*3;
                    for(int n=-7;n<=7;n++)
                        if(Mathf.Abs(n-opening)>1)
                            RetroFire(source.position,n*10+(side==0?1:-1)*wave*3,side,1.9f);
                }
                yield return new WaitForSeconds(.9f);
            }
        }

        private IEnumerator RetroBeams(int salvos)
        {
            // Each salvo has its own 950 ms warning. Three short flashes share one
            // sampled target, with harmless gaps; there is no tracking after release.
            const float on=.30f, gap=.28f, warning=.95f;
            float hold=(3*on+2*gap)*CombatTempo.SpeedMultiplier;
            for(int salvo=0;salvo<salvos;salvo++)
            {
                int side=salvo%2;
                var source=RetroSource(side);
                if(source==null){side=1-side;source=RetroSource(side);}
                if(source==null)yield break;
                var player=Rushitadel.Player.PlayerHealth.Instance;
                var camera=Camera.main;
                Vector2 target=player!=null?(Vector2)player.transform.position:
                    new Vector2(camera!=null?camera.transform.position.x:0,retroBottom+2);
                // Never silently reject an aimed attack because it crosses the bullet
                // lane. The orange ray explicitly warns that this attack requires a dodge.
                var beam=Laser(source,PartBeam(side),(target-(Vector2)source.position).normalized,
                    Kind==BossKind.Lava?.29f:.24f,hold,0,Accent,warning*CombatTempo.SpeedMultiplier);
                if(beam!=null)beam.SetPulseTarget(target,on,gap);
                yield return new WaitForSeconds(warning+BossLaser.PilotSeconds/CombatTempo.SpeedMultiplier
                    +hold/CombatTempo.SpeedMultiplier+BossLaser.FadeSeconds/CombatTempo.SpeedMultiplier+.16f);
                // Brief punctuation, not a second simultaneous wall while dodging beams.
                for(int n=-4;n<=4;n++)RetroFire(source.position,n*20+salvo*7,side,1.9f);
                yield return new WaitForSeconds(.28f);
            }
        }

        private IEnumerator RetroFormation(bool dash,bool finale)
        {
            if(Kind==BossKind.Lava||Kind==BossKind.Twins)
            {
                if(dash)yield return RetroAimedFans();
                else {yield return RetroBeams(finale?3:2);yield return RetroBloom(finale);}
                yield break;
            }
            int copies=finale?3:2;
            var parts=new List<AttackPart>();
            for(int side=0;side<2;side++)for(int copy=0;copy<copies;copy++)
            {
                var part=MakePart(side,copy);if(part==null)continue;parts.Add(part);
                // Deployment above the combat band never cuts across the player's lane.
                Vector2 target=new Vector2((Camera.main!=null?Camera.main.transform.position.x:0)+(side==0?-1:1)*(2.1f+copy*.8f),Mathf.Max(retroTop+1.3f,transform.position.y-.3f)-copy*.15f);
                StartCoroutine(MovePart(part,target,.7f));
            }
            yield return new WaitForSeconds(.8f);
            if(dash)
            {
                foreach(var part in parts)
                {
                    if(!PartAlive(part))continue;
                    Vector2 start=part.shot.transform.position;
                    if(Mathf.Abs(start.x-RetroSafeX)<CorridorHalfWidth+.85f)continue;
                    Vector2 end=new Vector2(start.x,retroBottom+1.7f);
                    RetroGuide(start,end,.9f,new Color(1,.65f,.35f,.6f));
                    yield return new WaitForSeconds(.9f);
                    yield return MovePart(part,end,.8f,true);
                    yield return MovePart(part,start,1.1f);
                }
            }
            else for(int wave=0;wave<(finale?5:3);wave++)
            {
                foreach(var part in parts)
                {
                    if(!PartAlive(part))continue;CuePart(part.shot.transform,.1f,.35f,.2f);
                    for(int n=-3;n<=3;n++)RetroFire(part.shot.transform.position,n*20+(wave%2)*10,part.side,1.9f);
                }
                yield return new WaitForSeconds(.7f);
            }
            foreach(var part in parts)if(PartAlive(part))StartCoroutine(MovePart(part,part.origin,.7f));
            yield return new WaitForSeconds(.8f);
            foreach(var part in parts)if(part.shot!=null&&!part.borrowed)Destroy(part.shot.gameObject);
            attackParts.Clear();
        }

        private void RetroGuide(Vector2 from,Vector2 to,float seconds,Color color)
        {
            var obj=new GameObject("Pattern warning");obj.transform.SetParent(transform,true);
            var line=obj.AddComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=2;
            line.SetPosition(0,from);line.SetPosition(1,to);line.startWidth=line.endWidth=.025f;
            var mat=new Material(Shader.Find("Sprites/Default"));partResources.Add(mat);line.sharedMaterial=mat;
            line.startColor=line.endColor=color;line.sortingOrder=24;
            StartCoroutine(RemoveGuide(obj,mat,seconds));
        }
        private IEnumerator RemoveGuide(GameObject obj,Material mat,float seconds)
        {
            yield return new WaitForSeconds(seconds);if(obj!=null)Destroy(obj);partResources.Remove(mat);if(mat!=null)Destroy(mat);
        }
    }
}
