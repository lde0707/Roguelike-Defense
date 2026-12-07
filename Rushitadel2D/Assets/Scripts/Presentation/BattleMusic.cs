using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rushitadel.Presentation
{
    // A scene-owned, seamless original composition. UI settings remain authoritative.
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class BattleMusic : MonoBehaviour
    {
        private static BattleMusic instance;
        private AudioSource source;
        private float envelope;
        public AudioSource Source => source;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){instance=null;SceneManager.sceneLoaded-=Loaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        private static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name=="inGame")Ensure();
        }
        public static BattleMusic Ensure()
        {
            if(instance==null)instance=new GameObject("Battle music - Quiet Circuit").AddComponent<BattleMusic>();
            return instance;
        }
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;source=GetComponent<AudioSource>();source.playOnAwake=false;
            source.spatialBlend=0;source.loop=true;source.ignoreListenerPause=true;source.volume=0;
            source.clip=Resources.Load<AudioClip>("Audio/QuietCircuit");
            if(source.clip!=null)source.Play();
            else Debug.LogError("Missing battle music: Audio/QuietCircuit");
        }
        private void Update()
        {
            bool ended=GameFrontend.Instance!=null&&GameFrontend.Instance.CurrentPage=="result";
            bool dead=Rushitadel.Player.PlayerHealth.Instance!=null&&!Rushitadel.Player.PlayerHealth.Instance.IsAlive;
            float target=ended||dead?0:Time.timeScale<=0?.28f:1;
            envelope=Mathf.MoveTowards(envelope,target,Time.unscaledDeltaTime*.8f);
            source.volume=.38f*envelope*(GameSettings.Live!=null?GameSettings.Live.music:.7f);
        }
        private void OnDestroy(){if(instance==this)instance=null;}
    }
}
