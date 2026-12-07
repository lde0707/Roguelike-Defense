using UnityEngine;
namespace Rushitadel.Presentation
{
    // UI animation uses real time because the reward screen pauses combat.
    public sealed class WebPanelReveal : MonoBehaviour
    {
        CanvasGroup group;RectTransform rect;Vector2 destination;float age;
        void Awake()
        {
            rect=GetComponent<RectTransform>();destination=rect.anchoredPosition;
            group=gameObject.AddComponent<CanvasGroup>();group.alpha=0;group.interactable=false;
            rect.anchoredPosition=destination+Vector2.down*16;
        }
        void Update()
        {
            age+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01((age-.12f)/.3f);float smooth=t*t*(3-2*t);
            group.alpha=smooth;rect.anchoredPosition=destination+Vector2.down*(16*(1-smooth));
            if(t>=1){group.interactable=true;enabled=false;}
        }
    }
}
