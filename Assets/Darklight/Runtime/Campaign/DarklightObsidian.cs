using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        int titleTheme=-1, titleLimit;
        bool goldPlaying, goldCue, themeHeld, goldShown;
        float goldTime;
        Image goldArt;
        Text goldHint, goldNotice;
        Sprite[] goldButtons;
        ObsidianSky sky;

        bool GoldPressed()=>Mouse.current?.leftButton.isPressed==true || lab.Input.Menu("Submit").IsPressed();

        void PrepareObsidian(string page)
        {
            if(goldArt!=null)goldArt.gameObject.SetActive(false);
            if(goldHint!=null)goldHint.gameObject.SetActive(false);
            if(goldNotice!=null)goldNotice.gameObject.SetActive(false);
            if(page!="Main")return;
            var profile=DarklightProgress.Load();
            int max=DarklightProgress.LegacyTitleUnlocked?1:0;
            if(profile?.ObsidianAvailable==true && LoadGold())max=2;
            if(titleTheme<0 || max!=titleLimit)titleTheme=max;
            titleLimit=max;
            if(max==2 && !profile.ObsidianSeen && !goldShown && !goldPlaying)
                BeginGold(true);
            cinematicBackdrop.ForceOriginal=max>0 && titleTheme==0;
            if(max==0)return;
            if(goldHint==null)
            {
                goldHint=TextAt(menuRoot,"Tema",118,315,404,16,6);
                goldHint.alignment=TextAnchor.MiddleCenter;
            }
            goldHint.gameObject.SetActive(true);
            goldHint.text="<  "+(titleTheme==0?"ORIGINAL":titleTheme==1?"DEUS DAS LINHAS TEMPORAIS":"OBSIDIANA DOURADA")+"  >"+(titleTheme==2?"    R / Y  REVER":"");
            if(goldArt!=null)
            {
                goldArt.transform.SetAsLastSibling();
                goldArt.gameObject.SetActive(titleTheme==2);
            }
        }
        bool LoadGold()
        {
            if(goldArt!=null)return true;
            var backdrop=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Obsidiana06");
            var sheet=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/ObsidianaButtons");
            if(!backdrop || !sheet)return false;
            Sprite Frame(Texture2D tex,float y,float h)=>Sprite.Create(tex,new Rect(0,tex.height*(1-y-h*.5f),tex.width,tex.height*h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            goldButtons=new Sprite[4];
            for(int i=0;i<4;i++)goldButtons[i]=Frame(sheet,(209+i*287)/1254f,.168f);
            goldArt=ImageAt(cinematicRoot,"Obsidiana",0,0,640,360,Frame(backdrop,.5f,1));
            goldArt.material=null;
            sky=RectAt(goldArt.transform,"Céu",0,0,640,360).gameObject.AddComponent<ObsidianSky>();
            sky.raycastTarget=false;
            sky.frames=goldButtons;
            sky.scene=goldArt.sprite;
            goldNotice=TextAt(overlay,"Além da Eternidade",0,127,640,106,10);
            goldNotice.alignment=TextAnchor.MiddleCenter;
            goldNotice.color=new Color(1,.84f,.47f);
            goldNotice.text="CONQUISTA SUPREMA\n\nAlém da Eternidade\n\nMenu Obsidiana Dourada desbloqueado.";
            goldNotice.gameObject.SetActive(false);
            return true;
        }
        void BeginGold(bool first)
        {
            titleTheme=2;
            goldTime=first?-1.8f:0;
            goldCue=false;
            goldPlaying=true;
            goldArt.color=Color.clear;
            goldArt.gameObject.SetActive(true);
            cinematicBackdrop.ForceOriginal=false;
        }
        bool SelectTitleTheme(float axis)
        {
            if(titleLimit==0)return false;
            if(!goldPlaying)
            {
                bool click=Mouse.current?.leftButton.wasPressedThisFrame==true &&
                    RectTransformUtility.RectangleContainsScreenPoint(goldHint.rectTransform,Mouse.current.position.ReadValue(),goldHint.canvas.worldCamera);
                float local=0;
                if(click && RectTransformUtility.ScreenPointToLocalPointInRectangle(goldHint.rectTransform,Mouse.current.position.ReadValue(),goldHint.canvas.worldCamera,out var p))
                    local=p.x-goldHint.rectTransform.rect.center.x;
                if(titleTheme==2 && (Keyboard.current?.rKey.wasPressedThisFrame==true || Gamepad.current?.buttonNorth.wasPressedThisFrame==true || click && local>28))
                    BeginGold(false);
                else if(click || Mathf.Abs(axis)>.65f && !themeHeld)
                {
                    themeHeld=true;
                    titleTheme=(titleTheme+titleLimit+1+((click?local:axis)<0?-1:1))%(titleLimit+1);
                    PrepareObsidian("Main");
                    cinematicBackdrop.ShowPanel("Main");
                    MenuSound();
                }
                else if(Mathf.Abs(axis)<.3f)themeHeld=false;
            }
            if(!goldPlaying)return false;
            TickObsidian();
            return true;
        }
        void TickObsidian()
        {
            if(panel!="Main" || titleTheme!=2 || !goldArt)return;
            if(goldArt.transform.GetSiblingIndex()!=cinematicRoot.childCount-1)goldArt.transform.SetAsLastSibling();
            if(goldPlaying)goldTime+=Time.unscaledDeltaTime;
            float t=goldPlaying?goldTime:9;
            float reveal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.6f,5.4f,t));
            goldArt.color=new Color(1,1,1,reveal);
            float zoom=ReducedFlashes?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.6f,5,t));
            goldArt.rectTransform.sizeDelta=new Vector2(640,360)*(1+.075f*zoom);
            goldArt.rectTransform.anchoredPosition=new Vector2(-24,13.5f)*zoom;
            sky.Draw(t,ReducedFlashes);
            if(!goldPlaying)return;
            menuFade.alpha=1-Mathf.SmoothStep(0,1,t)+Mathf.SmoothStep(0,1,t-7.9f);
            if(t>=3.1f && !goldCue)
            {
                goldCue=true;
                sky.Play(DarklightAutomation.Silent?0:CategoryVolume(DarklightAudioCategory.Interface));
            }
            goldNotice.gameObject.SetActive(t>=5 && t<8);
            goldNotice.canvasRenderer.SetAlpha(Mathf.Clamp01(Mathf.Min((t-5)*3,(8-t)*3)));
            if(t<9.4f)return;
            goldPlaying=false;
            goldShown=true;
            try{DarklightProgress.RecordObsidianReveal();}
            catch(System.IO.IOException ex){Debug.LogWarning(ex.Message);}
            catch(System.UnauthorizedAccessException ex){Debug.LogWarning(ex.Message);}
        }
    }

    internal sealed class ObsidianSky:MaskableGraphic
    {
        public Sprite[] frames;
        public Sprite scene;
        AudioClip cue;
        bool generated;
        float t;
        bool reduced;
        public void Draw(float time,bool low){t=time;reduced=low;SetVerticesDirty();}
        protected override void OnDestroy()
        {
            if(cue && generated)Destroy(cue);
            if(scene)Destroy(scene);
            if(frames!=null)foreach(var s in frames)if(s)Destroy(s);
            base.OnDestroy();
        }
        public void Play(float gain)
        {
            if(!cue)cue=DarklightDeliveryAssets.Load<AudioClip>("Darklight/Rendering/ObsidianReward");
            if(cue)Debug.Log($"Obsidian reward clip: {cue.name}, {cue.length:F3} s");
            if(gain<=0)return;
            if(!cue)
            {
                const int hz=24000;
                float[] data=new float[hz*4];
                float[] notes={146.83f,220,293.66f,440,554.37f,659.25f,880,293.66f,369.99f,587.33f};
                for(int n=0;n<notes.Length;n++)
                {
                    int start=(int)(hz*Mathf.Min(n*.142f,.94f));
                    for(int i=start;i<data.Length;i++)
                    {
                        float a=(i-start)/(float)hz,x=a*notes[n]*Mathf.PI*2;
                        data[i]+=.105f*Mathf.Min(1,a*75)*Mathf.Exp(-1.65f*a)*
                            (Mathf.Sin(x)+.34f*Mathf.Sin(x*2.004f)+.19f*Mathf.Sin(x*3.92f));
                    }
                }
                for(int i=0;i<hz;i++){float a=i/(float)hz;data[i]+=.32f*Mathf.Sin(a*270+17*(1-Mathf.Exp(-24*a)))*Mathf.Exp(-6*a);}
                generated=true;
                cue=AudioClip.Create("Além da Eternidade",data.Length,1,hz,false);
                cue.SetData(data,0);
            }
            if(!TryGetComponent<AudioSource>(out var source))source=gameObject.AddComponent<AudioSource>();
            source.ignoreListenerPause=true;
            source.PlayOneShot(cue,gain);
        }
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            Vector2 origin=rectTransform.rect.min;
            void Line(Vector2 a,Vector2 b,float width,Color c)
            {
                Vector2 d=Vector2.Perpendicular(b-a).normalized*width;
                int k=m.currentVertCount;
                m.AddVert(origin+a-d,c,Vector2.zero);m.AddVert(origin+a+d,c,Vector2.zero);
                m.AddVert(origin+b+d,c,Vector2.zero);m.AddVert(origin+b-d,c,Vector2.zero);
                m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);
            }
            Vector2 center=new(320,180);
            Color gold=new(1,.69f,.22f);
            if(t>0 && t<8)
            {
                Line(new(0,180),new(640,180),180,new Color(0,0,0,.72f*Mathf.Clamp01(t)*Mathf.Clamp01(5-t)+.5f*Mathf.Clamp01(8-t)*Mathf.Clamp01(t-5)));
                for(int i=0;i<23;i++)
                {
                    Vector2 dir=new(Mathf.Sin(i*2.4f),Mathf.Cos(i*2.4f));
                    if(t<3)Line(center+dir*(12+120*Mathf.Max(0,t-1)),center+dir*300,.5f,new Color(.1f,1,.58f,.48f*Mathf.Clamp01(3-t)));
                    Vector2 prev=center;
                    for(int j=1;j<13 && j<(t-2)*6 && t<5;j++)
                    {
                        Vector2 p=center+dir*(j*30)+Vector2.Perpendicular(dir)*(11*Mathf.Sin(i+j*5));
                        Line(prev,p,.7f,gold);prev=p;
                    }
                    if(t>3 && t<5.2f)
                    {
                        float r=(t-3)*(50+i*6);
                        Line(center+dir*r,center+dir*(r+25),r*.034f,new Color(.07f,.05f,.1f));
                    }
                }
                gold.a=(reduced?.12f:.84f)*Mathf.Clamp01(1-Mathf.Abs(t-4.95f)*2);
                Line(new(0,180),new(640,180),180,gold);
            }
            if(t<5 || DarklightParticleSettings.Density==0)return;
            float now=Time.unscaledTime;
            for(int i=0;i<46;i++)
            {
                Vector2 p=new((i*173)%640+Mathf.Sin(now+i)*6,(i*37+now*(4+i%6))%360);
                gold.a=.38f+.33f*Mathf.Sin(i+now*1.35f);
                Line(p,p+Vector2.up*1.45f,.53f,gold);
            }
            for(int i=0;i<9;i++)
            {
                float x=75*i+Mathf.Sin(now*.27f+i)*20;
                Line(new(x,54+i%3*6),new(x+98,56+i%3*6),4,new Color(.9f,.8f,.67f,.042f));
            }
        }
    }
}
