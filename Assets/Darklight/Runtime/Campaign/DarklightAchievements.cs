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
        static readonly string[] Tasks={"Recupere a memória ancestral.","Salve os sobreviventes.","Purifique Kael.","Domine as armas no capítulo final.","Alcance 100% de conclusão em Darklight: Requiem."};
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
        internal void ShowAwards()
        {
            var data=panel=="Main"?DarklightProgress.Load():Progress;
            awardMask=data?.AchievementMask??0;
            awardCount=data?.Earned??0;
            awardsOpen=true;awardTime=0;indexAward=awardCount==24?24:0;
            if(awards)Destroy(awards.gameObject);
            awards=Plate(overlay,0,0,640,360,new Color(.012f,.021f,.034f,.995f)).rectTransform;
            awards.gameObject.AddComponent<CanvasGroup>().alpha=0;
            Inscription(awards,0,10,640,24,14,"CONQUISTAS",Brass);
            Inscription(awards,0,35,640,14,7,awardCount==24?"100% — CONCLUÍDO":$"{awardCount} / 24    •    {awardCount*100/24}%",awardCount==24?Brass:Jade);
            Plate(awards,99,54,442,6,new Color(.22f,.24f,.24f));
            awardFill=Plate(awards,100,55,0,4,Jade);
            for(int row=0;row<3;row++)
            {
                float y=86+row*57;
                Inscription(awards,0,y-20,640,12,6,row==0?"CAPÍTULOS":row==1?"RELÍQUIAS":"OBJETIVOS",Brass);
                int count=row==2?4:10;
                for(int col=1;col<count;col++)
                {
                    int n=row*10+col;
                    bool pair=(awardMask&(3<<(n-1)))==(3<<(n-1));
                    Plate(awards,320+(col-1-(count-1)*.5f)*49,y+13,49,2,pair?Jade:new Color(.2f,.24f,.25f));
                }
            }
            if(awardCount==24)Plate(awards,319,214,2,27,Brass);
            for(int i=0;i<(awardCount==24?25:24);i++)
            {
                int row=i/10;
                float x=i==24?320:320+(i%10-(row==2?1.5f:4.5f))*49;
                float y=i==24?239:86+row*57;
                var rim=Plate(awards,x-14,y,28,28,Brass);
                rims[i]=rim;nodes[i]=rim.rectTransform;
                Plate(nodes[i],1,1,26,26,Ink);
                var glyph=RectAt(nodes[i],"Selo",4,4,20,20).gameObject.AddComponent<AchievementIcon>();
                glyph.Assign(i,Unlocked(i)?i==24?Brass:Jade:new Color(.34f,.37f,.41f));
            }
            awardStatus=Inscription(awards,0,269,640,13,6,"",Jade);
            awardName=Inscription(awards,0,283,640,16,9,"",Brass);
            awardInfo=Inscription(awards,0,303,640,14,7,"",Color.white);
            backAward=Plate(awards,266,326,108,22,new Color(.07f,.17f,.16f)).rectTransform;
            Inscription(backAward,0,0,108,22,7,"VOLTAR",Brass);
            UpdateAwardSelection();
        }
        bool Unlocked(int n)=>n==24?awardCount==24:(awardMask&(1<<n))!=0;
        void UpdateAwardSelection()
        {
            for(int i=0;i<(awardCount==24?25:24);i++)
            {
                nodes[i].localScale=Vector3.one*(i==indexAward?1.17f:1);
                rims[i].color=i==indexAward?Brass:Unlocked(i)?Jade:new Color(.18f,.22f,.25f);
            }
            awardStatus.text=indexAward==24?"CONQUISTA SUPREMA":Unlocked(indexAward)?"DESBLOQUEADA":"BLOQUEADA";
            awardName.text=AwardName(indexAward);awardInfo.text=AwardTask(indexAward);
        }
        void NavigateAwards()
        {
            awardTime+=Time.unscaledDeltaTime;
            if(awardTime<.4f)awards.GetComponent<CanvasGroup>().alpha=Mathf.Clamp01(awardTime*6);
            else if(awards.GetComponent<CanvasGroup>().alpha<1)awards.GetComponent<CanvasGroup>().alpha=1;
            awardFill.rectTransform.sizeDelta=new Vector2(440*awardCount/24f*Mathf.SmoothStep(0,1,awardTime*1.4f),4);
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
                if(Mathf.Abs(nav.x)>Mathf.Abs(nav.y))
                {
                    int start=indexAward/10*10,len=start==20?4:10;
                    if(indexAward!=24)indexAward=start+(indexAward-start+len+(nav.x>0?1:-1))%len;
                }
                else if(nav.y<0)indexAward=indexAward<10?indexAward+10:indexAward<20?Mathf.Clamp(indexAward+7,20,23):awardCount==24?24:indexAward;
                else indexAward=indexAward==24?21:indexAward>=20?indexAward-7:indexAward>=10?indexAward-10:indexAward;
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
            queued|=current&~observed;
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

    internal sealed class AchievementIcon:MaskableGraphic
    {
        static readonly ulong[] seals={
            0x183c7e1818183c00,0x42427e5a5a7e4200,0x183c66c3663c1800,0x183c187e5a424200,
            0x18187e183c666600,0x4224183c7e181800,0x6642247e24181800,0x187e5a7e3c181800,
            0x3c667e5a42426600,0x81c3a55a7e423c00,0x183c7e5a7e3c1800,0x3c665a425a663c00,
            0x183c5a997e3c1800,0x183c665a243c1800,0x3c18187e5a663c00,0x7e5a243c245a7e00,
            0x18245a7e5a241800,0x7e665a3c24181800,0x183c66ff663c1800,0x18423c7e3c421800,
            0x7e425a5a427e6000,0x6666007e5a424200,0x183c7edb7e181800,0x814224182442a500,0x99dbff7e3c7e0000};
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
            float step=r.width/8;
            for(int i=0;i<64;i++)if((seals[id]&(1UL<<i))!=0)Dot(i%8*step,i/8*step,step,color);
            if(pulse>0)for(int i=0;i<7;i++)
            {
                float t=Mathf.Repeat(i*.31f-pulse,1);
                Dot(i*5-3,t*32,1.7f,new Color(1,.82f,.35f,Mathf.Sin(t*Mathf.PI)));
            }
        }
    }
}
