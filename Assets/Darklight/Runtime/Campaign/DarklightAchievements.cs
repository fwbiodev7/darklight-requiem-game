using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Darklight
{
    public sealed partial class DarklightProgress
    {
        public int AchievementMask
        {
            get
            {
                int mask=(expansionFlags & 15)<<20;
                for(int i=0;i<10;i++)
                {
                    if(stageResults!=null && i<stageResults.Length && stageResults[i]?.completed==true)mask|=1<<i;
                    if(relics!=null && i<relics.Length && relics[i])mask|=1<<(10+i);
                }
                return mask;
            }
        }
        public int Earned
        {
            get
            {
                int n=0;
                for(int bits=AchievementMask;bits!=0;bits&=bits-1)n++;
                return n;
            }
        }
    }

    public sealed partial class DarklightCampaign
    {
        static readonly Color Brass=new(.94f,.72f,.36f);
        static readonly Color Jade=new(.24f,.87f,.68f);
        static readonly Color Ink=new(.03f,.05f,.066f);
        static readonly string[] Goals={"Memória ancestral","Sobreviventes","Purificação","Domínio das armas","Além da Eternidade"};
        static readonly string[] Tasks={"Recupere a memória ancestral (capítulo 7).","Salve os sobreviventes (capítulo 8).","Purifique Nero no capítulo 9.","Domine Katana e Punhos no capítulo final.","Alcance 100% de conclusão em Darklight: Requiem."};
        static string AwardName(int n)=>n<10?DarklightStory.Chapters[n]:n<20?"Relíquia de "+DarklightStory.Places[n-10]:Goals[n-20];
        static string AwardTask(int n)=>n<10?"Conclua o capítulo "+(n+1)+".":n<20?"Encontre a relíquia do capítulo "+(n-9)+".":Tasks[n-20];
        RectTransform awards,awardToast;
        Text awardName,awardInfo,awardStatus,toastTitle,toastDesc;
        Image awardFill;
        readonly RectTransform[] nodes=new RectTransform[25];
        readonly Image[] rims=new Image[25];
        int indexAward,awardMask,awardCount,queued,observed,toastIndex;
        float awardTime,repeatAward,toastTime;
        DarklightProgress observedProfile;
        bool awardsOpen;
        AchievementIcon toastIcon;
        AudioClip awardBell;
        RectTransform backAward;
        Image Plate(Transform p,float x,float y,float w,float h,Color color)
        {
            var b=ImageAt(p,"Painel",x,y,w,h,null);
            b.color=color;
            return b;
        }
        Text Inscription(Transform p,float x,float y,float w,float h,int size,string label,Color tint)
        {
            var a=TextAt(p,"Inscrição",x,y,w,h,size);
            a.text=label;a.color=tint;a.alignment=TextAnchor.MiddleCenter;
            return a;
        }
        RawImage featuredMedal;
        Texture2D medalSheet;
        static Rect MedalUV(int i)=>new Rect(i%5*.2f+.003f,(4-i/5)*.2f+.003f,.194f,.194f);
        void FrameAwards(float top,float bottom)
        {
            Color edge=new(.64f,.075f,.13f);
            Plate(awards,9,top,622,1,edge);
            Plate(awards,9,bottom,622,1,edge);
            foreach(int x in new[]{9,630})
            {
                Plate(awards,x,top,1,bottom-top,edge);
                foreach(float y in new[]{top,bottom})
                {
                    int sx=x==9?1:-1,sy=y==top?1:-1;
                    for(int i=0;i<6;i++)Plate(awards,x+sx*(12-2*i),y+sy*2*i,2,2,edge);
                    Plate(awards,x+sx*5-1,y+sy*5-1,3,3,Brass);
                }
            }
        }
        internal void ShowAwards()
        {
            var data=panel=="Main"?DarklightProgress.Load():Progress;
            awardMask=data?.AchievementMask??0;
            awardCount=data?.Earned??0;
            awardsOpen=true;awardTime=0;indexAward=awardCount==24?24:0;
            if(awards)Destroy(awards.gameObject);
            awards=Plate(overlay,0,0,640,360,new Color(.012f,.021f,.034f,.995f)).rectTransform;
            awards.gameObject.AddComponent<CanvasGroup>().alpha=0;
            var art=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Menu/Crimson/LegacyScene");
            if(art)
            {
                var bg=RectAt(awards,"Árvore das Histórias",0,0,640,360).gameObject.AddComponent<RawImage>();
                bg.texture=art;bg.color=new Color(.34f,.42f,.45f);bg.raycastTarget=false;
            }
            Plate(awards,0,0,640,53,new Color(.01f,.025f,.04f,.91f));
            Plate(awards,0,266,640,94,new Color(.01f,.025f,.04f,.93f));
            Plate(awards,0,265,640,1,Brass);
            FrameAwards(5,354);
            FrameAwards(265,348);
            Inscription(awards,0,7,640,20,12,"CONQUISTAS",new Color(1,.94f,.8f));
            medalSheet=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Medals31");
            if(medalSheet)medalSheet.filterMode=FilterMode.Point;
            Inscription(awards,0,26,640,14,7,awardCount==24?"100% — CONCLUÍDO   24/24":$"{awardCount} / 24    •    {awardCount*100/24}%",awardCount==24?Brass:Jade);
            Plate(awards,139,43,362,5,Brass);
            Plate(awards,140,44,360,3,Ink);
            awardFill=Plate(awards,140,44,0,3,Jade);
            Inscription(awards,34,57,136,16,8,"CAPÍTULOS",Brass);
            Inscription(awards,470,57,136,16,8,"RELÍQUIAS",Brass);
            Inscription(awards,255,245,130,16,7,"OBJETIVOS",Brass);
            var tree=RectAt(awards,"Ramos",0,0,640,360).gameObject.AddComponent<AwardTree>();
            tree.mask=awardMask;tree.raycastTarget=false;
            for(int i=0;i<(awardCount==24?25:24);i++)
            {
                var pos=AwardTree.Point(i);
                var rim=Plate(awards,pos.x-15,pos.y-15,30,30,Brass);
                rim.enabled=false;
                rims[i]=rim;nodes[i]=rim.rectTransform;
                float size=i==24?42:i>=20?28:34;
                var glyph=RectAt(nodes[i],"Selo",15-size/2,15-size/2,size,size).gameObject.AddComponent<AchievementIcon>();
                if(medalSheet)
                {
                    var icon=glyph.gameObject.transform;
                    var raw=RectAt(icon,"Medalhão",0,0,size,size).gameObject.AddComponent<RawImage>();
                    raw.texture=medalSheet;raw.uvRect=MedalUV(i);raw.raycastTarget=false;
                    raw.color=Unlocked(i)?Color.white:new Color(.44f,.49f,.56f);
                    glyph.medallion=true;
                }
                glyph.Assign(i,Unlocked(i)?i==24?Brass:i<10?new Color(1,.52f,.31f):i<20?Jade:Brass:new Color(.36f,.42f,.49f));
            }
            featuredMedal=RectAt(awards,"Insígnia",173,273,40,40).gameObject.AddComponent<RawImage>();
            featuredMedal.texture=medalSheet;featuredMedal.enabled=medalSheet!=null;
            Plate(awards,224,273,1,41,Brass);
            awardStatus=Inscription(awards,238,288,268,12,6,"",Jade);
            awardName=Inscription(awards,238,270,268,16,8,"",Brass);
            awardInfo=Inscription(awards,238,302,268,14,5,"",Color.white);
            backAward=Plate(awards,258,321,124,22,new Color(.16f,.022f,.048f)).rectTransform;
            Plate(backAward,0,0,124,1,Brass);Plate(backAward,0,21,124,1,Brass);
            Inscription(backAward,0,0,124,22,7,"VOLTAR",Brass);
            UpdateAwardSelection();
        }
        bool Unlocked(int n)=>n==24?awardCount==24:(awardMask&(1<<n))!=0;
        void UpdateAwardSelection()
        {
            for(int i=0;i<(awardCount==24?25:24);i++)
            {
                nodes[i].localScale=Vector3.one*(i==indexAward?1.17f:1);
                nodes[i].GetComponentInChildren<AchievementIcon>().Focus(i==indexAward);
            }
            featuredMedal.uvRect=MedalUV(indexAward);
            featuredMedal.color=Unlocked(indexAward)?Color.white:Color.gray;
            awardStatus.color=Unlocked(indexAward)?Jade:Brass;
            awardStatus.text=indexAward==24?"CONQUISTA SUPREMA":Unlocked(indexAward)?"DESBLOQUEADA":"BLOQUEADA";
            awardName.text=AwardName(indexAward);awardInfo.text=AwardTask(indexAward);
        }
        void NavigateAwards()
        {
            awardTime+=Time.unscaledDeltaTime;
            if(awardTime<.4f)awards.GetComponent<CanvasGroup>().alpha=Mathf.Clamp01(awardTime*6);
            else if(awards.GetComponent<CanvasGroup>().alpha<1)awards.GetComponent<CanvasGroup>().alpha=1;
            awardFill.rectTransform.sizeDelta=new Vector2(360*awardCount/24f*Mathf.SmoothStep(0,1,awardTime*1.4f),3);
            if(awardCount==24)awardFill.color=Color.Lerp(Brass,Color.white,.22f+.19f*Mathf.Sin(awardTime*3));
            var input=lab.Input;
            var nav=input.Menu("Navigate").ReadValue<Vector2>();
            var mouse=Mouse.current;
            bool click=mouse?.leftButton.wasPressedThisFrame==true;
            bool Over(RectTransform r)=>RectTransformUtility.RectangleContainsScreenPoint(r,mouse.position.ReadValue(),awardName.canvas.worldCamera);
            if(input.Menu("Cancel").WasPressedThisFrame() || input.Menu("Pause").WasPressedThisFrame() || click && Over(backAward))
            {
                awardsOpen=false;awards.gameObject.SetActive(false);MenuSound();return;
            }
            int old=indexAward;
            if(mouse!=null && (click || mouse.delta.ReadValue().sqrMagnitude>0))
                for(int i=0;i<(awardCount==24?25:24);i++)if(Over(nodes[i]))indexAward=i;
            if(nav.sqrMagnitude<.2f)repeatAward=0;
            else if(Time.unscaledTime>=repeatAward)
            {
                repeatAward=Time.unscaledTime+.18f;
                Vector2 axis=Mathf.Abs(nav.x)>Mathf.Abs(nav.y)?Vector2.right*Mathf.Sign(nav.x):Vector2.down*Mathf.Sign(nav.y);
                float best=float.MaxValue;
                for(int j=0;j<(awardCount==24?25:24);j++)
                {
                    var delta=AwardTree.Point(j)-AwardTree.Point(old);
                    float along=Vector2.Dot(delta,axis);
                    if(along<8)continue;
                    float score=delta.sqrMagnitude/along;
                    if(score<best){indexAward=j;best=score;}
                }
            }
            if(old!=indexAward){MenuSound();UpdateAwardSelection();}
        }
        void ObserveAwards()
        {
            if(observedProfile!=Progress)
            {
                observedProfile=Progress;
                observed=Progress?.AchievementMask??0;
                queued=0;toastTime=0;
                if(awardToast)awardToast.gameObject.SetActive(false);
            }
            if(Progress==null || Training || previewMode)return;
            int current=Progress.AchievementMask;
            int newlyUnlocked=current&~observed;
            if(current==0xffffff && observed!=0xffffff)newlyUnlocked|=1<<24;
            queued|=newlyUnlocked;
            observed|=current;
            if(!Active)
            {
                if(awardToast)awardToast.gameObject.SetActive(false);
                return;
            }
            if(toastTime<=0)
            {
                if(queued==0)return;
                toastIndex=0;
                while((queued&(1<<toastIndex))==0)toastIndex++;
                queued&=~(1<<toastIndex);
                if(!awardToast)
                {
                    awardToast=Plate(uiRoot,0,0,249,40,new Color(.018f,.042f,.052f,.96f)).rectTransform;
                    Plate(awardToast,0,0,2,40,Brass);
                    toastIcon=RectAt(awardToast,"Selo",8,8,24,24).gameObject.AddComponent<AchievementIcon>();
                    toastTitle=Inscription(awardToast,34,4,210,15,7,"",Brass);
                    toastDesc=Inscription(awardToast,34,20,210,15,6,"",Color.white);
                }
                toastTitle.text=AwardName(toastIndex);
                toastDesc.text=AwardTask(toastIndex);
                toastIcon.Assign(toastIndex,Brass);
                toastTime=3;
                if(lab?.Player!=null)DarklightPixelFXBank.Play("achievement",lab.Player.transform.position+Vector3.up*1.5f,Brass,.85f,0,910);
                if(!DarklightAutomation.Silent)
                {
                    if(!awardBell)
                    {
                        var samples=new float[18000];
                        for(int j=0;j<samples.Length;j++)
                        {
                            float a=j/24000f;
                            samples[j]=.18f*Mathf.Min(1,a*90)*Mathf.Exp(-7*a)*(Mathf.Sin(3690*a)+.6f*Mathf.Sin(5535*a)+.25f*Mathf.Sin(9290*a));
                        }
                        awardBell=AudioClip.Create("Selo",samples.Length,1,24000,false);
                        awardBell.SetData(samples,0);
                    }
                    if(!awardToast.TryGetComponent<AudioSource>(out var audio))audio=awardToast.gameObject.AddComponent<AudioSource>();
                    awardToast.gameObject.SetActive(true);
                    audio.PlayOneShot(awardBell,CategoryVolume(DarklightAudioCategory.Interface));
                }
            }
            toastTime-=Time.unscaledDeltaTime;
            awardToast.gameObject.SetActive(toastTime>0);
            awardToast.anchoredPosition=new Vector2(Mathf.SmoothStep(648,385,Mathf.Min(3-toastTime,toastTime)*3.5f),-78);
            toastIcon.Glow(toastTime);
        }
    }

    internal sealed class AwardTree:MaskableGraphic
    {
        public int mask;
        int lastBeat;
        void Update()
        {
            int beat=(int)(Time.unscaledTime*8);
            if(beat==lastBeat||DarklightCampaign.Instance?.ReducedFlashes==true)return;
            lastBeat=beat;
            if(mask!=0)SetVerticesDirty();
        }
        static readonly Vector2[] branch={new(235,205),new(171,232),new(99,211),new(46,175),new(184,160),new(113,146),new(64,106),new(236,116),new(183,94),new(126,91)};
        static readonly int[] parents={20,0,1,2,0,4,5,4,7,8};
        public static Vector2 Point(int i)
        {
            if(i>=20)return new Vector2(320,227-(i-20)*36);
            var p=branch[i%10];return i<10?p:new Vector2(640-p.x,p.y);
        }
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            for(int i=0;i<(mask==0xffffff?25:24);i++)
            {
                if(i==20)continue;
                int parent=i>=20?i-1:parents[i%10];
                var a=Point(parent+(i>=10 && i<20 && parent<10?10:0));
                var b=Point(i);
                for(int layer=0;layer<3;layer++)
                {
                    Color c=layer==0?new Color(.028f,.018f,.035f):layer==1?new Color(.37f,.23f,.12f):
                        i==24||(mask&(1<<i))!=0?new Color(1,.76f,.35f):new Color(.38f,.42f,.45f);
                    for(int j=0;j<=36;j++)
                    {
                        float t=j/36f;
                        var p=new Vector2(Mathf.Lerp(a.x,b.x,t),Mathf.SmoothStep(a.y,b.y,t));
                        float r=(layer==0?4:layer==1?2:1)*(i>=20?1.4f:1);
                        var v=rectTransform.rect.min+new Vector2(Mathf.Round(p.x),360-Mathf.Round(p.y))-Vector2.one*r;
                        int k=m.currentVertCount;
                        Color shade=layer==2 && (mask&(1<<i))!=0 && (lastBeat+j+i)%37<3?new Color(.55f,1,.8f):c;
                        m.AddVert(v,shade,Vector2.zero);m.AddVert(v+Vector2.up*r*2,shade,Vector2.zero);
                        m.AddVert(v+Vector2.one*r*2,shade,Vector2.zero);m.AddVert(v+Vector2.right*r*2,shade,Vector2.zero);
                        m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);
                        // Small gothic leaf buds on side branches for silhouette hierarchy.
                        if(layer==2 && i<20 && (j==12 || j==24))
                        {
                            bool lit=(mask&(1<<i))!=0;
                            float side=(j==12?1:-1)*4.5f;
                            var leafPos=v+new Vector2(side*(i<10?-1:1),3.5f);
                            Color leafCol=lit?new Color(.24f,.72f,.56f,.85f):new Color(.16f,.22f,.24f,.72f);
                            int lk=m.currentVertCount;
                            m.AddVert(leafPos,leafCol,Vector2.zero);m.AddVert(leafPos+Vector2.up*2.5f,leafCol,Vector2.zero);
                            m.AddVert(leafPos+Vector2.one*2.5f,leafCol,Vector2.zero);m.AddVert(leafPos+Vector2.right*2.5f,leafCol,Vector2.zero);
                            m.AddTriangle(lk,lk+1,lk+2);m.AddTriangle(lk,lk+2,lk+3);
                        }
                    }
                }
            }
        }
    }

    internal sealed class AchievementIcon:MaskableGraphic
    {
        static readonly ulong[] seals={
            0x1e386060703e0c00,0x814224183c7e1800,0x0818387cfeee7c00,0x3c42818181423c00,
            0x183c7eff7e241800,0x183c66c3663c1800,0x081c3e7f3e1c0800,0x08492a6b7f6b6b00,
            0x42427e7e427e4200,0x1818187e18183c18,0x18183c7e5a3c1800,0x3c7ec39981c37e3c,
            0x7e7e3c1818183c00,0x3c18183c42667e00,0x665a3c183a581800,0x183c5aff5a3c1800,
            0x3c7e5a7e3c241800,0x18187e1818181800,0x183c7edb7e3c1800,0x66ffff7e3c180000,
            0x0066ffdbdbdb6600,0x66185a7e7e240000,0x81422418187e1800,0x814224182442a500,0x0099dbff7e007e00};
        public bool medallion;
        bool focus;
        public void Focus(bool value){focus=value;SetVerticesDirty();}
        int id;
        float pulse;
        public void Assign(int n,Color tint){id=n;color=tint;raycastTarget=false;SetVerticesDirty();}
        public void Glow(float t){pulse=t;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            var r=rectTransform.rect;
            void Dot(float x,float y,float s,Color c)
            {
                int k=m.currentVertCount;
                Vector2 p=r.min+new Vector2(x,y);
                m.AddVert(p,c,Vector2.zero);m.AddVert(p+Vector2.up*s,c,Vector2.zero);
                m.AddVert(p+Vector2.one*s,c,Vector2.zero);m.AddVert(p+Vector2.right*s,c,Vector2.zero);
                m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);
            }
            if(medallion)
            {
                if(focus)for(int i=0;i<48;i++)
                {
                    float angle=i*Mathf.PI/24;
                    float radius=r.width*.54f;
                    Dot(r.width*.5f+Mathf.Cos(angle)*radius-1,r.height*.5f+Mathf.Sin(angle)*radius-1,2,new Color(.32f,1,.77f));
                }
                return;
            }
            float u=r.width/18;
            for(int y=-10;y<=10;y++)
            for(int x=-10;x<=10;x++)
            {
                int d=x*x+y*y;
                if(d>81 && !(focus && (x==0||y==0)))continue;
                Color edge=focus?new Color(1,.84f,.38f):color.r<.4f && color.g<.5f?Color.gray:new Color(.76f,.51f,.23f);
                Color c=d>=73?Color.black:d>=55?edge*(y>=0?1:.73f):new Color(.025f,.045f,.08f);
                if(x==0 && Mathf.Abs(y)>=8 || y==0 && Mathf.Abs(x)>=8)c=edge;
                Dot((x+8.5f)*u,(y+8.5f)*u,u,c);
            }
            float step=r.width/15;
            for(int i=0;i<64;i++)if((seals[id]&(1UL<<i))!=0)
                Dot((i%8+3.5f)*step,(i/8+3.5f)*step,step,Color.Lerp(color,Color.white,i/8*.055f));
            if(pulse>0)for(int i=0;i<7;i++)
            {
                float t=Mathf.Repeat(i*.31f-pulse,1);
                Dot(i*5-3,t*32,1.7f,new Color(1,.82f,.35f,Mathf.Sin(t*Mathf.PI)));
            }
        }
    }
}
