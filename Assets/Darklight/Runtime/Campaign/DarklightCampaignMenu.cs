using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        readonly Dictionary<UnityEngine.UI.Image,UnityEngine.UI.Text> menuBorders=new();
        readonly Dictionary<UnityEngine.UI.Image,UnityEngine.UI.Image> menuHalos=new();
        RectTransform cinematicRoot;
        UnityEngine.UI.Image gameLogo;
        UnityEngine.UI.Text menuSubtitle,menuTagline,menuVersion;
        CanvasGroup menuFade;
        DarklightMenuBackdrop cinematicBackdrop;
        Font menuHeadingFont, menuReadingFont;
        float menuSoundAt;
        bool CinematicFront=>panel=="Credits"&&(creditsReturnPanel=="Main"||creditsReturnPanel=="Victory"||creditsReturnPanel=="Options"&&returnPanel=="Main")||panel=="Difficulty"&&difficultyForNewGame||panel=="Main"||panel=="Skins"||panel=="ConfirmNew"||panel=="LoadGames"||panel=="Extras"||panel=="Regions"||panel=="RegionDetails"||((panel=="Options"||panel=="Controls"||panel=="BindingDevice"||panel=="BindingSlot"||panel=="BindingConflict")&&returnPanel=="Main");

        bool CinematicPause=>!CinematicFront&&panel!=""&&panel!="Dialogue"&&panel!="Death"&&panel!="Loading";

        void CreateCinematicMenu()
        {
            cinematicRoot=RectAt(overlay,"VesperaCinematografica",0,0,640,360);
            cinematicRoot.SetAsFirstSibling();
            cinematicBackdrop=cinematicRoot.gameObject.AddComponent<DarklightMenuBackdrop>();
            cinematicBackdrop.Initialize();
            menuSubtitle=TextAt(menuRoot,"SubtituloRequiem",28,90,240,16,12);
            menuSubtitle.text="S E V E R A N C E";
            var mainLogo=Resources.Load<Sprite>("Darklight/Branding/GameLogo")??DarklightCrimsonMenu.Artwork("TitleWordmark");
            gameLogo=ImageAt(menuRoot,"LogoDarklight",28,32,260,87,mainLogo);gameLogo.material=null;gameLogo.preserveAspect=true;gameLogo.raycastTarget=false;
            menuTagline=TextAt(menuRoot,"FraseTematica",28,110,270,12,7);
            menuTagline.text="Entre o sangue e o eclipse.";
            menuVersion=TextAt(menuRoot,"Versao",553,339,75,10,5);menuVersion.text="BETA 1.0";menuVersion.alignment=TextAnchor.MiddleRight;
            menuFade=menuRoot.gameObject.AddComponent<CanvasGroup>();
            menuReadingFont=Resources.Load<Font>("Darklight/Fonts/PixelifySans")??font;
            menuHeadingFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman"},22)??font;
            CreateGothicMenuChrome();
        }
        public static int MenuProgressPercent(DarklightProgress saved)
        {
            if(saved==null)return 0;
            if(saved.completed)return 100;
            return Mathf.Clamp(Mathf.FloorToInt((saved.chapter+saved.checkpoint/4f)/DarklightStory.Chapters.Length*100),0,99);
        }
        public static string MenuSaveSummary(DarklightProgress saved)=>saved==null?"NENHUMA CAMPANHA SALVA":
            "CAP. "+(saved.chapter+1)+" | "+DarklightStory.Places[saved.chapter]+" | "+MenuProgressPercent(saved)+"%";
        void BuildCinematicMain()
        {
            var saved=DarklightProgress.Load();
            Button("CONTINUAR",ContinueGame,saved!=null);
            Button("NOVO JOGO",()=>{difficultyForNewGame=true;returnPanel="Main";Open("Difficulty");});
            Button("CARREGAR JOGO",()=>Open("LoadGames"));
            Button("ARENA DE TREINAMENTO",EnterTraining);
            Button("CONFIGURAÇÕES",()=>Open("Options"));
            Button("SKINS ESPECIAIS",()=>Open("Skins"));
            Button("CONQUISTAS",ShowAwards);
            Button("CRÉDITOS",()=>Open("Credits"));
            Button("SAIR",()=>Application.Quit());
        }
        static DarklightProgress ReadMenuSave(string path)
        {
            try{return File.Exists(path)?DarklightProgress.Decode(File.ReadAllText(path)):null;}
            catch(Exception){return null;}
        }
        void BuildSavePicker()
        {
            heading.text="CARREGAR JOGO";
            bodyText.text="Escolha a campanha atual ou a cópia anterior.\n\nCarregar preserva os atributos, armas e memórias do arquivo escolhido.";
            var current=ReadMenuSave(DarklightProgress.Path);var backup=ReadMenuSave(DarklightProgress.Path+".bak");
            Button("SAVE ATUAL",()=>LoadMenuSave(DarklightProgress.Path),current!=null);
            Button("CÓPIA ANTERIOR",()=>LoadMenuSave(DarklightProgress.Path+".bak"),backup!=null);
            Button("VOLTAR",()=>Open(returnPanel));
            for(int i=0;i<2;i++)
            {
                var label=TextAt(buttons[i].rect,"ResumoDoArquivo",30,19,169,14,8);
                label.text=MenuSaveSummary(i==0?current:backup);label.font=menuReadingFont;label.color=new Color(.6f,.62f,.66f);
            }
        }
        void LoadMenuSave(string path)
        {
            var saved=ReadMenuSave(path);
            if(saved==null){RefreshPanel();return;}
            StopPower();StopMenuMusic();Progress=saved;LoadMap(saved.chapter);
            if(saved.completed)Open("Victory");else Close();
        }
        void AddCinematicBorder(UnityEngine.UI.Image image,UnityEngine.UI.Text label,int i)
        {
            DarklightCrimsonMenu.Button(image,false,true);
            bool hasIcon=image.transform.Find("IconeArma")!=null;
            var cursor=TextAt(image.transform,"Selecao",7,0,10,24,7);
            cursor.text="›";cursor.alignment=TextAnchor.MiddleCenter;
            // The equipment icon occupies the same leading slot in the arsenal.
            cursor.gameObject.SetActive(!hasIcon);
            label.alignment=TextAnchor.MiddleLeft;label.fontSize=7;
            label.rectTransform.anchoredPosition=new Vector2(hasIcon?31:22,0);
            menuBorders[image]=cursor;
            menuHalos[image]=DarklightCrimsonMenu.FocusEffect(image.rectTransform);
        }
        void LayoutCinematicPanel(bool front)
        {
            bool paused=CinematicPause;bool themed=front||paused;
            bool scenic = front || panel=="Pause" || panel=="Training" || panel=="TrainingForms" || panel=="TrainingEnemies" ||
                panel=="Weapons" || panel=="Transformations" || panel=="Options" || panel=="Credits";
            cinematicRoot.gameObject.SetActive(scenic);menuBackdrop.enabled=!scenic;
            PrepareObsidian(panel);
            if(scenic)cinematicBackdrop.ShowPanel(panel);
            if(paused){menuBackdrop.sprite=null;menuBackdrop.color=new Color(.015f,.012f,.025f,.55f);}
            menuRoot.Find("Moldura").gameObject.SetActive(!themed);
            bool brandedMain=front&&panel=="Main"&&gameLogo.sprite!=null;
            gameLogo.gameObject.SetActive(brandedMain);heading.gameObject.SetActive(!brandedMain);
            menuSubtitle.gameObject.SetActive(front&&panel=="Main"&&!brandedMain);
            menuSubtitle.text=paused?"DARKLIGHT: SEVERANCE":"S E V E R A N C E";
            menuSubtitle.fontSize=paused?9:12;menuSubtitle.rectTransform.anchoredPosition=new Vector2(28,paused?-58:-90);menuSubtitle.rectTransform.sizeDelta=new Vector2(290,16);menuTagline.gameObject.SetActive(front&&panel=="Main");menuTagline.rectTransform.anchoredPosition=new Vector2(28,brandedMain?-122:-110);menuVersion.gameObject.SetActive(panel=="Credits");
            SetHUDVisible(!themed);menuFade.alpha=themed?.7f:1;
            menuRoot.anchoredPosition=themed?Vector2.zero:new Vector2(24,-16);menuRoot.sizeDelta=themed?new Vector2(640,360):new Vector2(592,328);
            heading.rectTransform.anchoredPosition=themed?new Vector2(28,paused?-34:-58):new Vector2(22,-18);
            heading.rectTransform.sizeDelta=themed?new Vector2(320,36):new Vector2(548,24);heading.fontSize=paused?18:front?14:10;
            menuFooter.rectTransform.anchoredPosition=themed?new Vector2(28,-338):new Vector2(22,-305);menuFooter.rectTransform.sizeDelta=themed?new Vector2(505,12):new Vector2(548,12);menuFooter.fontSize=themed?4:6;
            bodyText.gameObject.SetActive(panel!="Main");menuFooter.gameObject.SetActive(true);
            if(paused)
            {
                bodyText.rectTransform.anchoredPosition=new Vector2(328,-137);bodyText.rectTransform.sizeDelta=new Vector2(278,175);bodyText.fontSize=6;bodyText.lineSpacing=1.7f;
                bodyText.horizontalOverflow=HorizontalWrapMode.Wrap;bodyText.verticalOverflow=VerticalWrapMode.Truncate;
                portrait.gameObject.SetActive(false);
            }
            if(front)
            {
                bodyText.rectTransform.anchoredPosition=new Vector2(306,-125);bodyText.rectTransform.sizeDelta=new Vector2(146,156);bodyText.fontSize=6;bodyText.lineSpacing=1.7f;
                bodyText.horizontalOverflow=HorizontalWrapMode.Wrap;bodyText.verticalOverflow=VerticalWrapMode.Truncate;
                if(panel=="Main"){heading.text="DARKLIGHT";heading.fontSize=28;heading.rectTransform.anchoredPosition=new Vector2(28,-48);heading.rectTransform.sizeDelta=new Vector2(290,36);}
                if(panel=="Skins"){bodyText.rectTransform.anchoredPosition=new Vector2(28,-224);bodyText.rectTransform.sizeDelta=new Vector2(276,102);}
                portrait.gameObject.SetActive(false);
            }
            for(int i=0;i<buttons.Count;i++)StyleCinematicButton(i,Mathf.Max(0,selection-7));
            LayoutGothicMenuChrome();
        }
        void StyleCinematicButton(int i,int first)
        {
            if(panel=="Death"&&!Training){StyleGameOverButton(i);return;}
            bool showAll = panel is "Options" or "Pause" or "Main" or "Training" or "Skins" or "Transformations" or "TrainingForms" or "TrainingEnemies";
            if(panel=="Pause"||panel=="Options"||panel=="Main")first=0;var b=buttons[i];b.rect.gameObject.SetActive(showAll||i>=first&&i<first+8);
            if(!CinematicFront&&!CinematicPause&&panel!="Options")
            {
                b.rect.anchoredPosition=new Vector2(22,-(62+(i-first)*28));b.image.sprite=UIArt(!b.enabled?3:i==selection?2:1,extras[7]);b.image.color=Color.white;b.text.color=b.enabled?new Color(.96f,.9f,.86f):Color.gray;return;
            }
            bool focused=b.enabled&&(i==selection||panel=="Options"&&i==optionsCategory);
            bool saveSummary=panel=="LoadGames"&&i<2;
            bool centered=panel=="Main"||panel=="Training";
            float x=28,y=CinematicPause?98+(i-first)*28:116+(i-first)*27;
            float width=CinematicPause?270:260,h=24;
            float textX=22;
            int textSize=9;
            Font rowFont=menuReadingFont;
            switch(panel)
            {
                case "Main":
                    x=focused?233:246;width=focused?174:148;h=focused?23:17;
                    y=(i==0?133:157+(i-1)*19)-(focused&&i>0?3:0);textX=4;textSize=focused?15:12;break;
                case "Pause":
                    x=205;width=230;h=23;y=108+i*25;textX=32;rowFont=font;textSize=9;break;
                case "LoadGames":
                    x=88;width=206;h=saveSummary?37:30;y=119+i*48;textX=30;textSize=14;break;
                case "Credits":
                    x=72;width=136;h=22;y=93+i*28;textX=31;rowFont=menuHeadingFont;textSize=12;break;
                case "Weapons":
                    x=64;width=200;h=28;y=107+i*36;textX=42;rowFont=menuHeadingFont;textSize=14;break;
                case "Transformations":
                    bool isFormBack=i==buttons.Count-1;
                    x=!isFormBack?37:439;width=!isFormBack?181:84;h=!isFormBack?29:18;y=!isFormBack?132+i*38:324;textX=!isFormBack?39:16;textSize=!isFormBack?13:10;break;
                case "Training":
                    x=78;width=252;h=19;y=74+i*20;textX=18;textSize=9;break;
                case "Options":
                    bool isTab=i<6,isOptBack=i==buttons.Count-1;
                    width=isTab||isOptBack?136:388;x=isTab||isOptBack?34:210;
                    y=isTab?90+i*31:isOptBack?292:90+(i-6)*28;h=isTab?26:isOptBack?22:24;textX=isTab||isOptBack?16:16;textSize=isTab?9:isOptBack?10:9;break;
                case "Skins":
                    bool isSkinBack=i==buttons.Count-1;
                    x=34;width=194;y=isSkinBack?284:88+i*44;h=isSkinBack?26:35;
                    textX=16;textSize=9;break;
            }
            bool decorated=panel=="Main"||panel=="Pause"||panel=="Credits"||panel=="LoadGames"||panel=="Weapons"||
                panel=="Options"||panel=="Transformations"||panel=="Training"||panel=="Skins"||panel=="TrainingForms"||panel=="TrainingEnemies";
            if(!decorated){rowFont=font;textSize=7;}
            b.rect.anchoredPosition=new Vector2(x,-y);b.rect.sizeDelta=new Vector2(width,h);
            b.text.alignment=centered&&panel!="Training"?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            b.text.font=rowFont;b.text.fontSize=textSize;
            b.text.rectTransform.anchoredPosition=new Vector2(textX,saveSummary?-2:0);
            b.text.rectTransform.sizeDelta=new Vector2(width-textX-4,saveSummary?19:h);
            bool fitDivineName=panel=="Skins"||panel=="Transformations";
            b.text.horizontalOverflow=fitDivineName?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            b.text.verticalOverflow=VerticalWrapMode.Overflow;
            b.text.resizeTextForBestFit=fitDivineName;b.text.resizeTextMinSize=7;b.text.resizeTextMaxSize=textSize;
            if(b.text.TryGetComponent<UnityEngine.UI.Outline>(out var outline))outline.effectDistance=new Vector2(.45f,-.45f);
            if(b.rect.Find("IconeArma") is RectTransform icon&&panel=="Weapons")PlaceGothic(icon,8,3,24,22);
            var mark=b.rect.Find("MarcadorDaOpção");
            if(mark!=null)PlaceGothic((RectTransform)mark,width-19,(h-11)*.5f,11,11);
            LayoutAudioSlider(i,width);
            if(panel=="Controls"||panel=="BindingSlot"||panel=="BindingConflict")b.text.fontSize=5;
            DarklightCrimsonMenu.Button(b.image,focused,b.enabled);
            if(menuHalos.TryGetValue(b.image,out var halo))
            {
                halo.enabled=focused;
                if(focused)halo.color=new Color(1,1,1,ReducedFlashes?.38f:.83f);
            }
            b.text.color=b.enabled?new Color(1f,.93f,.84f):new Color(.56f,.53f,.55f);
            if(menuBorders.TryGetValue(b.image,out var cursor))
            {
                cursor.gameObject.SetActive(b.rect.Find("IconeArma")==null&&
                    (panel=="Main"?focused:!(panel=="Options"&&i>=6&&i<buttons.Count-1)));
                cursor.color=focused?new Color(1f,.82f,.68f):new Color(.68f,.55f,.55f);
                cursor.rectTransform.sizeDelta=new Vector2(10,h);cursor.rectTransform.anchoredPosition=new Vector2(panel=="Main"?17:6,0);
            }
            if(panel=="Main" && titleTheme==2 && goldButtons!=null)
            {
                if(halo!=null)halo.enabled=false;
                if(cursor!=null)cursor.gameObject.SetActive(false);
                b.image.sprite=goldButtons[!b.enabled?3:!focused?0:GoldPressed()?2:1];
                b.image.type=UnityEngine.UI.Image.Type.Simple;
                b.image.color=Color.white;
                b.text.color=b.enabled?new Color(1,.87f,.6f):Color.gray;
                b.text.fontSize=focused?13:11;
                b.rect.sizeDelta=new Vector2(width,focused?27:22);
                b.rect.anchoredPosition=new Vector2(x,-y+2);
                b.text.rectTransform.anchoredPosition=new Vector2(textX,-2);
            }
        }
        void TickCinematicMenu(){if(CinematicFront||CinematicPause)menuFade.alpha=Mathf.MoveTowards(menuFade.alpha,1,Time.unscaledDeltaTime*3);UpdateGothicArsenal();UpdateGothicForm();TickObsidian();if(font.material.mainTexture!=null)font.material.mainTexture.filterMode=FilterMode.Point;}
        void MenuSound()
        {
            if(DarklightAutomation.Silent||tones==null||InterfaceVolume<=0||Time.unscaledTime<menuSoundAt)return;
            menuSoundAt=Time.unscaledTime+.055f;AudioDirector?.Play("interface-click_",DarklightAudioCategory.Interface,.15f);
        }
    }
}
