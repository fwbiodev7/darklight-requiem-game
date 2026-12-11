using System;
using System.Collections;
using UnityEngine;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        static readonly string[] PhaseTeasers={
            "Quando as luzes se apagam, uma espada ainda responde.",
            "Entre os discos esquecidos, as vozes perdidas ainda procuram quem as escute.",
            "As pedras da catedral lembram um sangue que você ainda não compreende.",
            "Atrás das portas do laboratório, alguém tentou transformar o Véu em uma arma.",
            "Do outro lado da ponte, até as memórias podem ganhar forma.",
            "No alto de Vespera, o eclipse esconde mais do que seu criador prometeu.",
            "Uma inscrição antiga conhece o símbolo da sua espada.",
            "A cidade perdeu o amanhecer. Uma luz ainda resiste no abrigo.",
            "No silêncio do trono, uma voz familiar pode responder de outro jeito.",
            "No coração do eclipse, o futuro dos dois mundos espera uma escolha."
        };
        RectTransform loadingRoot;UnityEngine.UI.Image loadingPreview,loadingPulse,loadingGem;
        UnityEngine.UI.Text loadingTitle,loadingChapter,loadingTeaser,loadingState,loadingHint;
        bool phaseLoading,loadingReady,loadingContinue;float loadingStarted;
        readonly DarklightLoadingProgress loadingProgress=new();int pendingMapChapter=-1;
        float loadingRailLeft=48,loadingRailTop=320,loadingRailWidth=544,loadingPulseHeight=3;
        public float LoadingProgress=>loadingProgress.Value;
        void SetLoadingProgress(float progress,string stage){if(phaseLoading)loadingProgress.Report(progress,stage);}
        public bool PhaseLoading=>phaseLoading;
        public int LoadingChapter{get;private set;}=-1;
        public static string PhaseTeaser(int chapter)=>PhaseTeasers[Mathf.Clamp(chapter,0,PhaseTeasers.Length-1)];
        RectTransform loadingChapterArt,loadingRail,loadingMascotRect;
        UnityEngine.UI.Image loadingScenery;
        UnityEngine.UI.Text loadingLabel;
        DarklightLoadingMascot loadingMascot;
        Sprite loadingTitleScene,loadingChapterScene;
        bool loadingFromTitle;
        void EnsureLoadingScreen()
        {
            if(loadingRoot!=null)return;
            loadingRoot=RectAt(uiRoot,"PassagemDeFase",0,0,640,360);
            var bg=loadingRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.color=new Color(.018f,.022f,.035f,1);bg.raycastTarget=true;
            loadingTitleScene=DarklightCrimsonMenu.Artwork("SceneTransit");
            loadingChapterScene=DarklightCrimsonMenu.Artwork("SceneChapter");
            loadingScenery=ImageAt(loadingRoot,"Céu do eclipse",0,0,640,360,null);
            var logo=ImageAt(loadingRoot,"Marca",20,14,112,35,DarklightCrimsonMenu.Artwork("TitleWordmark"));
            logo.material=null;logo.preserveAspect=true;logo.enabled=logo.sprite!=null;
            loadingChapterArt=RectAt(loadingRoot,"DestinoDaCampanha",0,0,640,360);
            var separator=ImageAt(loadingChapterArt,"Friso",188,60,264,11,DarklightCrimsonMenu.Artwork("Divider"));
            separator.material=null;separator.enabled=separator.sprite!=null;
            loadingTitle=TextAt(loadingChapterArt,"Destino",128,36,384,24,22);
            loadingTitle.font=menuHeadingFont;loadingTitle.alignment=TextAnchor.MiddleCenter;
            loadingChapter=TextAt(loadingChapterArt,"Capitulo",150,70,340,16,10);
            loadingChapter.font=menuReadingFont;loadingChapter.alignment=TextAnchor.MiddleCenter;
            loadingChapter.color=new Color(.8f,.67f,.61f);
            var previewFrame=ImageAt(loadingChapterArt,"Moldura do destino",80,99,302,157,null);
            DarklightCrimsonMenu.Frame(previewFrame);
            loadingPreview=ImageAt(loadingChapterArt,"PreviaDoMapa",86,105,290,145,null);
            loadingPreview.preserveAspect=true;
            var omenFrame=ImageAt(loadingChapterArt,"Moldura do presságio",394,107,170,142,null);
            DarklightCrimsonMenu.Frame(omenFrame);
            var omen=TextAt(loadingChapterArt,"TituloDoPressagio",408,123,142,23,13);
            omen.text="DO OUTRO LADO...";omen.font=menuReadingFont;omen.alignment=TextAnchor.MiddleCenter;
            var omenRule=ImageAt(loadingChapterArt,"Friso do presságio",405,142,148,8,DarklightCrimsonMenu.Artwork("Divider"));
            omenRule.material=null;omenRule.enabled=omenRule.sprite!=null;
            loadingTeaser=TextAt(loadingChapterArt,"Pressagio",409,158,140,72,12);
            loadingTeaser.font=menuReadingFont;loadingTeaser.alignment=TextAnchor.MiddleLeft;
            loadingTeaser.horizontalOverflow=HorizontalWrapMode.Wrap;loadingTeaser.verticalOverflow=VerticalWrapMode.Truncate;
            var rail=ImageAt(loadingRoot,"MolduraDoSelo",0,0,1,9,null);
            DarklightCrimsonMenu.Button(rail,false,true);loadingRail=rail.rectTransform;
            loadingPulse=ImageAt(loadingRoot,"Pulso",0,0,0,5,null);
            loadingPulse.color=new Color(.87f,.035f,.16f);
            var shine=ImageAt(loadingPulse.rectTransform,"ReflexoCarmesim",0,0,0,1,null);
            shine.color=new Color(1,.46f,.53f);shine.rectTransform.anchorMax=new Vector2(1,1);
            loadingGem=ImageAt(loadingRoot,"PontaDoSelo",0,0,5,5,null);loadingGem.color=new Color(1,.65f,.7f);
            loadingGem.rectTransform.pivot=new Vector2(.5f,.5f);loadingGem.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            loadingLabel=TextAt(loadingRoot,"Carregando",0,0,0,16,10);
            loadingState=TextAt(loadingRoot,"Estado",70,311,265,15,8);loadingState.font=menuReadingFont;
            loadingHint=TextAt(loadingRoot,"Continuar",345,311,227,15,8);
            loadingState.color=new Color(.7f,.74f,.81f);loadingHint.font=menuReadingFont;loadingHint.alignment=TextAnchor.MiddleRight;
            loadingMascot=DarklightLoadingMascot.Attach(loadingRoot,Vector2.zero);
            loadingMascotRect=(RectTransform)loadingMascot.transform;
            loadingRoot.gameObject.SetActive(false);
        }
        void LayoutLoadingTheme()
        {
            loadingScenery.sprite=loadingFromTitle?loadingTitleScene:loadingChapterScene;
            loadingScenery.color=loadingScenery.sprite!=null?Color.white:new Color(.02f,.014f,.031f);
            loadingChapterArt.gameObject.SetActive(!loadingFromTitle);
            loadingRailLeft=loadingFromTitle?134:72;loadingRailTop=loadingFromTitle?273:299;
            loadingRailWidth=loadingFromTitle?372:496;loadingPulseHeight=6;
            PlaceGothic(loadingRail,loadingRailLeft-4,loadingRailTop-3,loadingRailWidth+8,12);
            PlaceGothic(loadingLabel.rectTransform,loadingFromTitle?220:70,loadingFromTitle?245:283,loadingFromTitle?200:180,16);
            loadingLabel.text="CARREGANDO...";
            loadingLabel.font=loadingFromTitle?menuHeadingFont:menuReadingFont;
            loadingLabel.fontSize=loadingFromTitle?13:10;
            loadingLabel.alignment=loadingFromTitle?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            loadingState.gameObject.SetActive(!loadingFromTitle);
            PlaceGothic(loadingHint.rectTransform,345,loadingRailTop+12,loadingFromTitle?163:227,15);
        }
        void ShowLoadingScreen(int chapter)
        {
            EnsureLoadingScreen();LayoutLoadingTheme();LoadingChapter=chapter;loadingReady=false;loadingContinue=false;loadingStarted=Time.unscaledTime;loadingProgress.Reset();
            panel="Loading";lab.SetPaused(true);AudioDirector?.StopCombat();music.Pause();ambient.Pause();
            SetHUDVisible(false);overlay.gameObject.SetActive(false);loadingRoot.gameObject.SetActive(true);loadingRoot.SetAsLastSibling();
            loadingMascot.PlayVariant(DarklightLoadingMascot.Variant.GatoRuptura);
            loadingTitle.text=DarklightStory.Places[chapter].ToUpperInvariant();loadingChapter.text="CAPÍTULO "+(chapter+1)+"  ·  "+DarklightStory.Chapters[chapter];
            loadingTeaser.text="“"+PhaseTeaser(chapter)+"”";loadingPreview.sprite=null;loadingPreview.enabled=false;TickLoadingScreen();
        }
        void TickLoadingScreen()
        {
            if(!phaseLoading||loadingRoot==null||!loadingRoot.gameObject.activeSelf)return;loadingRoot.SetAsLastSibling();
            // A dynamic font atlas can be rebuilt after a new chapter introduces glyphs.
            if(font!=null&&font.material.mainTexture!=null)font.material.mainTexture.filterMode=FilterMode.Point;
            float elapsed=Time.unscaledTime-loadingStarted;
            float mascotPath=loadingFromTitle?150+loadingProgress.Value*46:285+loadingProgress.Value*41;
            PlaceGothic(loadingMascotRect,mascotPath+11,loadingRailTop-46,42,42);
            loadingState.text=loadingProgress.Stage+(loadingReady?"":new string('.',(int)(elapsed*3)%4));
            loadingPulse.rectTransform.anchoredPosition=new Vector2(loadingRailLeft,-loadingRailTop);loadingPulse.rectTransform.sizeDelta=new Vector2(loadingRailWidth*loadingProgress.Value,loadingPulseHeight);
            if(loadingGem!=null){loadingGem.enabled=loadingProgress.Value>0;loadingGem.rectTransform.anchoredPosition=new Vector2(Mathf.Round(loadingRailLeft+loadingRailWidth*loadingProgress.Value),-loadingRailTop-loadingPulseHeight*.5f);loadingGem.gameObject.SetActive(loadingProgress.Value>0);}
            loadingHint.text=Mathf.RoundToInt(loadingProgress.Value*100)+"%"+(loadingReady?(lab.Input.UsingGamepad?"  A: CONTINUAR":"  ENTER: CONTINUAR"):"");
            if(loadingReady&&elapsed>.65f&&(lab.Input.Menu("Submit").WasPressedThisFrame()||UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true))loadingContinue=true;
        }
        internal void PreviewApprovedLoading(bool fromTitle)
        {
            loadingFromTitle=fromTitle;phaseLoading=true;ShowLoadingScreen(2);
            loadingPreview.sprite=DarklightCrimsonMenu.Artwork("Cathedral");loadingPreview.enabled=loadingPreview.sprite!=null;
            if(fromTitle)SetLoadingProgress(.62f,"CARREGANDO");
            else {loadingProgress.Complete();loadingReady=true;}
            TickLoadingScreen();
        }
        internal void EndApprovedLoadingPreview()
        {
            phaseLoading=false;LoadingChapter=-1;loadingRoot.gameObject.SetActive(false);Close();
        }
        void BeginPhaseTransition(int chapter,Action load,Action ready)
        {
            if(phaseLoading)return;if(chapter<0||chapter>=DarklightStory.Chapters.Length)throw new ArgumentOutOfRangeException(nameof(chapter));
            loadingFromTitle=CinematicFront;phaseLoading=true;StartCoroutine(PortalPhase(chapter,load,ready));
        }
        IEnumerator LoadPhase(int chapter,Action load,Action ready)
        {
            // Present the loading screen before the synchronous map construction begins.
            yield return null;yield return null;
            var preview=Resources.LoadAsync<Sprite>("Darklight/Loading/preview"+(chapter+1));yield return preview;
            loadingPreview.sprite=chapter==2?DarklightCrimsonMenu.Artwork("Cathedral"):preview.asset as Sprite;loadingPreview.enabled=loadingPreview.sprite!=null;SetLoadingProgress(.04f,"CARREGANDO O DESTINO");
            var approved=DarklightMapDefinition.ForChapter(chapter);
            if(approved.Approved && chapter!=2)
            {
                loadingPreview.sprite=DarklightDeliveryAssets.Load<Sprite>(DarklightApprovedMaps.Folder(chapter)+"Map");
                loadingPreview.enabled=loadingPreview.sprite!=null;
            }
            else if(!approved.Approved)
            {
                var map=Resources.LoadAsync<Sprite>("Darklight/Maps/map"+(chapter+1));yield return map;
            }
            SetLoadingProgress(.10f,"CENÁRIO CARREGADO");yield return null;
            Exception failure=null;string progressBefore=JsonUtility.ToJson(Progress);
            pendingMapChapter=-1;try{load();}catch(Exception ex){failure=ex;}
            if(failure==null&&pendingMapChapter>=0)yield return DarklightLoadingSequence.Run(BuildMapInStages(pendingMapChapter),error=>failure=error);
            if(failure==null)
            {
                loadingProgress.Complete();panel="Loading";lab.SetPaused(true);SetHUDVisible(false);overlay.gameObject.SetActive(false);loadingRoot.gameObject.SetActive(true);loadingReady=true;
                float readyAt=Time.unscaledTime;while(Time.unscaledTime-readyAt<.8f&&!loadingContinue)yield return null;
            }
            phaseLoading=false;LoadingChapter=-1;loadingRoot.gameObject.SetActive(false);Close();
            if(failure!=null){Debug.LogException(failure);Progress=JsonUtility.FromJson<DarklightProgress>(progressBefore);LoadMap(Progress.chapter);Open("Pause");Notice("Não foi possível preparar a próxima fase. Seu ponto anterior foi preservado.");yield break;}
            ready?.Invoke();
        }
        void TravelToChapter(int chapter)
        {
            BeginPhaseTransition(chapter,()=>{StopPower();SaveCheckpoint();Progress.chapter=chapter;Progress.checkpoint=0;Progress.bossPhase=1;Progress.missionWave=0;Progress.completed=false;LoadMap(chapter);},()=>{SaveCheckpoint();Speak(DarklightStory.Introductions[chapter]);});
        }
    }
}

