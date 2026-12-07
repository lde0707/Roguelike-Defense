using UnityEngine;
using UnityEngine.UI;
using Rushitadel.Progression;
namespace Rushitadel.Presentation
{
    public sealed partial class GameFrontend
    {
        private int selectedWebIcon=-1;
        private bool focusWebRoot=true;
        public void ShowBossWeb(CampaignDirector director)=>ShowWebTree(director);
        private PlayerWebGraph previewWeb;
        private PlayerWebGraph displayedWeb;
        private ScrollRect webScroll;
        private Vector2 webPosition=new(.5f,0);
        private static Sprite webNodeShape;
        private static Sprite WebNodeShape
        {
            get
            {
                if(webNodeShape!=null)return webNodeShape;
                var texture=new Texture2D(24,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                var pixels=new Color32[576];
                for(int y=0;y<24;y++)for(int x=0;x<24;x++)
                    if(Mathf.Abs(x-11.5f)+Mathf.Abs(y-11.5f)<17)pixels[y*24+x]=Color.white;
                texture.SetPixels32(pixels);texture.Apply();
                return webNodeShape=Sprite.Create(texture,new UnityEngine.Rect(0,0,24,24),Vector2.one*.5f,24);
            }
        }
        private static readonly string[] WebIcons={"Survival","Mobility","Firepower","RapidTraining","PierceExtend","ExtraTrajectory","PowerAmp","EfficientCharge","Survival","HealLink","Command","Firepower","Pierce","Survival","BlastArea","EfficientCharge","Firepower","Survival","Command","Mobility","PowerAmp","Command","Survival","Mobility","Pierce","Scatter","ResidualBlast","Venom","StatusTransfer","HealLink","BlastArea","Survival","Survival","HealLink","Firepower","PierceStable","ExtraTrajectory","Mobility","HealLink","EfficientCharge"};
        private static Color WebColor(int id)=>RandomPlayerWeb.Category(id)==0?new Color32(113,186,203,255):RandomPlayerWeb.Category(id)==1?new Color32(217,153,107,255):new Color32(188,154,213,255);
        private void ShowWebTree(CampaignDirector d)
        {
            bool entering=page!="web";
            if(webScroll!=null)webPosition=webScroll.normalizedPosition;
            if(entering&&d!=null&&d.State.pendingBossWeb){focusWebRoot=true;selectedWebIcon=-1;}
            Time.timeScale=0;NewPage("web",false);back=ShowPause;
            var shade=Image(canvas.transform,"Web background",0,0,1920,1080,new Color(0,0,0,.72f));
            shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;
            shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            shade.transform.SetSiblingIndex(content.GetSiblingIndex());
            DrawWebTree(d);
            if(entering)content.gameObject.AddComponent<WebPanelReveal>();
        }
        private void DrawWebTree(CampaignDirector d)
        {
            var graph=d!=null?d.State.playerWeb:(previewWeb??=RandomPlayerWeb.Generate(731));
            if(displayedWeb!=graph){displayedWeb=graph;webPosition=new Vector2(.5f,0);selectedWebIcon=-1;focusWebRoot=true;}
            bool reward=d!=null&&d.State.pendingBossWeb;
            Label(content,reward?"보스 격파 · PLAYER WEB":"PLAYER WEB",60,35,1320,60,38);
            Label(content,"노드를 선택해 능력을 확인하고 XP로 강화하세요.",60,104,1320,40,24);
            Label(content,"보유 XP  "+(d!=null?d.Wallet:0),1420,45,440,60,30,TextAnchor.MiddleRight);
            var viewport=Rect(content,"Web viewport",60,170,1320,790);
            viewport.gameObject.AddComponent<Image>().color=new Color32(25,33,40,255);
            viewport.gameObject.AddComponent<RectMask2D>();
            var web=Rect(viewport,"Web canvas",0,0,RandomPlayerWeb.CanvasWidth,RandomPlayerWeb.CanvasHeight+viewport.sizeDelta.y*.5f);
            webScroll=viewport.gameObject.AddComponent<ScrollRect>();webScroll.viewport=viewport;webScroll.content=web;
            webScroll.horizontal=true;webScroll.vertical=true;webScroll.inertia=false;webScroll.scrollSensitivity=90;
            webScroll.movementType=ScrollRect.MovementType.Clamped;
            var root=RandomPlayerWeb.Root;
            for(int i=0;i<graph.nodes.Length;i++)
            {
                var n=graph.nodes[i];var parent=n.parent<0?root:new Vector2(graph.nodes[n.parent].x,graph.nodes[n.parent].y);
                bool open=RandomPlayerWeb.Accessible(graph,i);
                WebWire(web,parent,new Vector2(n.x,n.y),WebColor(n.upgrade)*(n.owned?1:open?.65f:.28f));
                foreach(int linked in n.links??System.Array.Empty<int>())
                    WebWire(web,new Vector2(graph.nodes[linked].x,graph.nodes[linked].y),new Vector2(n.x,n.y),new Color(.65f,.73f,.66f,(n.owned||graph.nodes[linked].owned)?.8f:.3f));
            }
            var rb=Image(web,"Web root",root.x-30,root.y-30,60,60,ink);rb.sprite=WebNodeShape;
            var rootFill=Image(rb.transform,"Root fill",3,3,54,54,panel);rootFill.sprite=WebNodeShape;rootFill.raycastTarget=false;
            Label(rb.transform,"시작",0,0,60,60,20,TextAnchor.MiddleCenter);
            for(int i=0;i<graph.nodes.Length;i++)
            {
                int index=i;var n=graph.nodes[i];bool open=RandomPlayerWeb.Accessible(graph,i);
                float size=RandomPlayerWeb.Category(n.upgrade)==0?56:72;
                var b=Button(web,"",n.x-size/2,n.y-size/2,size,size,()=>{selectedWebIcon=index;ShowWebTree(d);});
                b.GetComponent<Image>().sprite=WebNodeShape;
                var nodeFill=b.transform.Find("Fill").GetComponent<Image>();
                nodeFill.sprite=WebNodeShape;nodeFill.type=UnityEngine.UI.Image.Type.Simple;nodeFill.color=panel;
                b.name="Web Node "+index;b.GetComponent<Image>().color=n.owned?new Color32(161,211,144,255):WebColor(n.upgrade)*(open?1:.5f);
                var art=Image(b.transform,"Icon",(size-44)/2,(size-44)/2,44,44,Color.white);
                art.sprite=RetroUiArt.WebIcon(WebIcons[n.upgrade]);art.raycastTarget=false;art.preserveAspect=true;
                if(n.owned)Label(b.transform,"✓",36,-8,25,25,18);
                if(i==selectedWebIcon)b.GetComponent<Image>().color=Color.white;
            }
            Canvas.ForceUpdateCanvases();
            if(focusWebRoot)FocusWebRoot();else webScroll.normalizedPosition=webPosition;
            Button(content,"시작 노드로",1420,170,440,60,FocusWebRoot);
            Label(content,"기본 능력     외형 강화     특수 능력",1420,260,440,45,22);
            Label(content,"드래그로 이동 · 휠로 스크롤\n연결된 노드부터 구매할 수 있습니다.",1420,325,440,95,23);
            var detail=Rect(content,"Web details",1420,470,440,460);
            Image(detail,"Details border",0,0,440,460,ink).raycastTarget=false;
            Image(detail,"Details fill",3,3,434,454,panel).raycastTarget=false;
            if(selectedWebIcon>=0&&selectedWebIcon<graph.nodes.Length)
            {
                var n=graph.nodes[selectedWebIcon];
                Label(detail,RandomPlayerWeb.Titles[n.upgrade],22,20,385,45,27);
                Label(detail,RandomPlayerWeb.CategoryName(n.upgrade)+" · "+n.cost+" XP",22,75,385,35,22);
                int rank=RandomPlayerWeb.Rank(d?.State,n.upgrade);
                Label(detail,RandomPlayerWeb.Effects[n.upgrade],22,120,385,140,23);
                Label(detail,"누적 "+rank+" / "+RandomPlayerWeb.MaxRank(n.upgrade)+(RandomPlayerWeb.Category(n.upgrade)==0?"단계 · 중복 가능":"단계"),22,265,385,35,22);
                string reason="전투 런에서 구매 가능";bool can=d!=null&&d.CanBuyNode(selectedWebIcon,out reason);
                Label(detail,reason,22,303,385,35,22);
                Button(detail,n.owned?"획득 완료":"노드 구매",22,340,385,65,()=>{d.BuyNode(selectedWebIcon);ShowWebTree(d);},can);
            }
            else Label(detail,"노드를 선택하세요\n\n이곳에서 효과와 비용을 확인한 뒤\n원하는 강화를 구매할 수 있습니다.",25,35,380,300,26);
            if(d!=null&&!string.IsNullOrEmpty(d.SaveError))Button(content,"저장 실패 · 재시도",1420,405,440,55,()=>{d.SaveCheckpoint("Web 저장 재시도");ShowWebTree(d);});
            Button(content,reward?"강화 완료 · 다음 단계":"돌아가기",1420,980,440,65,()=>{if(reward)d.FinishBossWeb();else ShowPause();},d!=null);
            Label(content,reward?"강화하지 않고 다음 단계로 진행할 수도 있습니다.":"구매는 즉시 적용 · 다음 안전 지점에서 저장됩니다.",60,990,1320,50,22);
        }
        private void FocusWebRoot()
        {
            if(webScroll==null)return;
            Canvas.ForceUpdateCanvases();webScroll.StopMovement();
            var view=webScroll.viewport.rect.size;
            // Extra bottom padding permits the start node itself to sit at viewport centre.
            webScroll.content.anchoredPosition=new Vector2(view.x*.5f-RandomPlayerWeb.Root.x,RandomPlayerWeb.Root.y-view.y*.5f);
            webPosition=webScroll.normalizedPosition;focusWebRoot=false;
        }
        private void WebWire(Transform parent,Vector2 a,Vector2 b,Color color)
        {
            var delta=new Vector2(b.x-a.x,a.y-b.y);
            var wire=Image(parent,"Web connection",a.x,a.y,delta.magnitude,3,color);wire.raycastTarget=false;
            wire.rectTransform.pivot=new Vector2(0,.5f);wire.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
