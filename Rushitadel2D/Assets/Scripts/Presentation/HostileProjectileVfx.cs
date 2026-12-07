using UnityEngine;
using Rushitadel.Combat;

namespace Rushitadel.Presentation
{
    // Presentation-only history. Echoes never receive colliders, lights or damage scripts.
    [DefaultExecutionOrder(90), DisallowMultipleComponent]
    public sealed class HostileProjectileVfx : MonoBehaviour
    {
        private const int TrailBudget=64;
        private static int activeTrails, nextPhase;
        private bool ownsTrail;
        private SpriteRenderer source;
        private SpriteRenderer[] echoes;
        private EnemyProjectileController projectile;
        private MaterialPropertyBlock properties;
        private readonly Vector3[] positions=new Vector3[3];
        private readonly Quaternion[] rotations=new Quaternion[3];
        private Vector3 previous;
        private float clock, sampleTime, phase;
        private int samples;
        public float VisualClock=>clock;
        public bool HasTrail=>ownsTrail;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBudget(){activeTrails=0;nextPhase=0;}

        public void Configure(SpriteRenderer renderer)
        {
            if(properties==null)properties=new MaterialPropertyBlock();
            phase=(nextPhase++%97)*.13f;source=renderer;projectile=GetComponent<EnemyProjectileController>();
            HostileProjectileOutline.Attach(renderer);
            ResetHistory();Acquire();
        }
        private void Acquire()
        {
            if(ownsTrail||source==null||activeTrails>=TrailBudget)return;
            ownsTrail=true;activeTrails++;
            if(echoes==null)
            {
                echoes=new SpriteRenderer[2];
                for(int i=0;i<2;i++)
                {
                    var child=new GameObject("Hostile motion echo "+i);
                    child.transform.SetParent(transform,false);
                    echoes[i]=child.AddComponent<SpriteRenderer>();
                    echoes[i].enabled=false;
                }
            }
            ResetHistory();
        }
        private void ResetHistory()
        {
            samples=0;sampleTime=0;previous=transform.position;
            if(echoes!=null)foreach(var echo in echoes)echo.enabled=false;
        }
        private void LateUpdate()
        {
            if(source==null||projectile==null)return;
            if(!source.enabled||!projectile.IsAlive){ResetHistory();return;}
            if(Time.timeScale<=0)return;
            clock+=Time.deltaTime;
            source.GetPropertyBlock(properties);
            properties.SetFloat("_VisualTime",clock+phase);
            source.SetPropertyBlock(properties);
            Acquire();if(!ownsTrail)return;
            Vector3 current=source.transform.position;
            if((current-previous).sqrMagnitude>4)ResetHistory();
            float travel=(current-previous).magnitude;
            previous=current;sampleTime+=Time.deltaTime;
            if(sampleTime>=.035f)
            {
                sampleTime%=.035f;
                for(int i=2;i>0;i--){positions[i]=positions[i-1];rotations[i]=rotations[i-1];}
                positions[0]=current;rotations[0]=source.transform.rotation;samples=Mathf.Min(3,samples+1);
            }
            for(int i=0;i<2;i++)
            {
                var echo=echoes[i];int history=i+1;
                echo.enabled=samples>history&&travel>.0001f;
                if(!echo.enabled)continue;
                echo.sprite=source.sprite;echo.sharedMaterial=source.sharedMaterial;
                echo.sortingLayerID=source.sortingLayerID;echo.sortingOrder=source.sortingOrder-1;
                echo.flipX=source.flipX;echo.flipY=source.flipY;
                echo.transform.SetPositionAndRotation(positions[history],rotations[history]);
                echo.transform.localScale=source.transform.localScale*(i==0?.78f:.55f);
                var color=source.color;color.a*=i==0?.20f:.085f;echo.color=color;
                echo.SetPropertyBlock(properties);
            }
        }
        private void OnDisable(){Release();ResetHistory();}
        private void OnDestroy()=>Release();
        private void Release(){if(ownsTrail){ownsTrail=false;activeTrails=Mathf.Max(0,activeTrails-1);}}
    }
}
