using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        readonly Dictionary<UnityEngine.UI.Image,UnityEngine.UI.Text> menuBorders=new();
        RectTransform cinematicRoot;
        UnityEngine.UI.Image gameLogo;
        UnityEngine.UI.Text menuSubtitle,menuTagline,menuSave,menuVersion;
        CanvasGroup menuFade;
        DarklightMenuBackdrop cinematicBackdrop;
        float menuSoundAt;
        bool CinematicFront=>panel=="Credits"&&(creditsReturnPanel=="Main"||creditsReturnPanel=="Victory"||creditsReturnPanel=="Options"&&returnPanel=="Main")||panel=="Difficulty"&&difficultyForNewGame||panel=="Main"||panel=="Skins"&&returnPanel=="Main"||panel=="ConfirmNew"||panel=="LoadGames"||panel=="Extras"||panel=="Regions"||panel=="RegionDetails"||((panel=="Options"||panel=="Controls"||panel=="BindingDevice"||panel=="BindingSlot"||panel=="BindingConflict")&&returnPanel=="Main");

        bool CinematicPause=>!CinematicFront&&panel!=""&&panel!="Dialogue"&&panel!="Death"&&panel!="Loading";

        void CreateCinematicMenu()
        {
            cinematicRoot=RectAt(overlay,"VesperaCinematografica",0,0,640,360);
            cinematicRoot.SetAsFirstSibling();
            cinematicBackdrop=cinematicRoot.gameObject.AddComponent<DarklightMenuBackdrop>();
            cinematicBackdrop.Initialize();
            menuSubtitle=TextAt(menuRoot,"SubtituloRequiem",28,90,240,16,12);
            menuSubtitle.text="R E Q U I E M";
            gameLogo=ImageAt(menuRoot,"LogoDarklight",28,32,260,87,Resources.Load<Sprite>("Darklight/Branding/GameLogo"));gameLogo.preserveAspect=true;gameLogo.raycastTarget=false;
            menuTagline=TextAt(menuRoot,"FraseTematica",28,110,270,12,7);
            menuTagline.text="Entre o sangue e o eclipse.";
            menuVersion=TextAt(menuRoot,"Versao",553,339,75,10,5);menuVersion.text="BETA 1.0";menuVersion.alignment=TextAnchor.MiddleRight;
            menuFade=menuRoot.gameObject.AddComponent<CanvasGroup>();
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
            menuSave=TextAt(buttons[0].rect,"ResumoDoSave",22,21,234,10,4);
            menuSave.text=MenuSaveSummary(saved);menuSave.color=saved!=null?new Color(.66f,.68f,.69f):new Color(.38f,.4f,.42f);
            Button("NOVO JOGO",()=>{difficultyForNewGame=true;returnPanel="Main";Open("Difficulty");});
            Button("CARREGAR JOGO",()=>Open("LoadGames"));
            Button("ARENA DE TREINAMENTO",EnterTraining);
            Button("CONFIGURAÇÕES",()=>Open("Options"));
            Button("VISUAL",()=>Open("Skins"));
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
            bodyText.text="Escolha a campanha atual ou a copia anterior.\n\nCarregar preserva os atributos, armas e memorias do arquivo escolhido.";
            var current=ReadMenuSave(DarklightProgress.Path);var backup=ReadMenuSave(DarklightProgress.Path+".bak");
            Button("SAVE ATUAL",()=>LoadMenuSave(DarklightProgress.Path),current!=null);
            Button("COPIA ANTERIOR",()=>LoadMenuSave(DarklightProgress.Path+".bak"),backup!=null);
            Button("VOLTAR",()=>Open(returnPanel));
            for(int i=0;i<2;i++)
            {
                var label=TextAt(buttons[i].rect,"ResumoDoArquivo",22,19,232,10,4);
                label.text=MenuSaveSummary(i==0?current:backup);label.color=new Color(.6f,.62f,.66f);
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
        }
        void LayoutCinematicPanel(bool front)
        {
            bool paused=CinematicPause;bool themed=front||paused;
            bool scenic = front || panel=="Training" || panel=="TrainingForms" || panel=="TrainingEnemies" ||
                panel=="Weapons" || panel=="Transformations" || panel=="Options" || panel=="Credits";
            cinematicRoot.gameObject.SetActive(scenic);menuBackdrop.enabled=!scenic;
            if(scenic)cinematicBackdrop.ShowPanel(panel);
            if(paused){menuBackdrop.sprite=null;menuBackdrop.color=new Color(.015f,.012f,.025f,.55f);}
            menuRoot.Find("Moldura").gameObject.SetActive(!themed);
            bool brandedMain=front&&panel=="Main"&&gameLogo.sprite!=null;
            gameLogo.gameObject.SetActive(brandedMain);heading.gameObject.SetActive(!brandedMain);
            menuSubtitle.gameObject.SetActive(front&&panel=="Main"&&!brandedMain);
            menuSubtitle.text=paused?"DARKLIGHT: REQUIEM":"R E Q U I E M";
            menuSubtitle.fontSize=paused?9:12;menuSubtitle.rectTransform.anchoredPosition=new Vector2(28,paused?-58:-90);menuSubtitle.rectTransform.sizeDelta=new Vector2(290,16);menuTagline.gameObject.SetActive(front&&panel=="Main");menuTagline.rectTransform.anchoredPosition=new Vector2(28,brandedMain?-122:-110);menuVersion.gameObject.SetActive(front);
            SetHUDVisible(!themed);menuFade.alpha=themed?.7f:1;
            menuRoot.anchoredPosition=themed?Vector2.zero:new Vector2(24,-16);menuRoot.sizeDelta=themed?new Vector2(640,360):new Vector2(592,328);
            heading.rectTransform.anchoredPosition=themed?new Vector2(28,paused?-34:-58):new Vector2(22,-18);
            heading.rectTransform.sizeDelta=themed?new Vector2(320,36):new Vector2(548,24);heading.fontSize=paused?18:front?14:10;
            menuFooter.rectTransform.anchoredPosition=themed?new Vector2(28,-338):new Vector2(22,-305);menuFooter.rectTransform.sizeDelta=themed?new Vector2(505,12):new Vector2(548,12);menuFooter.fontSize=themed?4:6;
            bodyText.gameObject.SetActive(panel!="Main");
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
                cinematicBackdrop.SetSkin(SelectedSkin);
            }
            for(int i=0;i<buttons.Count;i++)StyleCinematicButton(i,Mathf.Max(0,selection-7));
            LayoutGothicMenuChrome();
        }
        void StyleCinematicButton(int i,int first)
        {
            if(panel=="Death"&&!Training){StyleGameOverButton(i);return;}
            if(panel=="Pause"||panel=="Options")first=0;var b=buttons[i];b.rect.gameObject.SetActive(panel=="Options"||panel=="Pause"?true:i>=first&&i<first+8);
            if(!CinematicFront&&!CinematicPause&&panel!="Options")
            {
                b.rect.anchoredPosition=new Vector2(22,-(62+(i-first)*28));b.image.sprite=UIArt(!b.enabled?3:i==selection?2:1,extras[7]);b.image.color=Color.white;b.text.color=b.enabled?new Color(.96f,.9f,.86f):Color.gray;return;
            }
            bool tall=panel=="Main"&&i==0||panel=="LoadGames"&&i<2;
            float x=28, y=CinematicPause?98+(i-first)*28:116+(i-first)*27;
            float width=CinematicPause?270:260, h=24;
            switch(panel)
            {
                case "Main":
                    x=219;width=202;h=tall?29:20;y=i==0?117:149+(i-1)*22;break;
                case "Pause":
                    x=207;width=226;h=20;y=103+i*23;break;
                case "LoadGames":
                    x=64;width=226;h=tall?40:26;y=122+i*48;break;
                case "Credits":
                    x=36;width=154;h=23;y=99+i*28;break;
                case "Transformations":
                    x=36;width=176;h=27;y=156+i*32;break;
                case "Options":
                    width=i<6?178:372;x=i<6?28:236;
                    y=i<6?101+i*27:98+(i-6)*28;h=settingsSliders.ContainsKey(i)?26:24;break;
                case "Skins":
                    width=208;y=108+(i-first)*32;h=26;break;
            }
            b.rect.anchoredPosition=new Vector2(x,-y);b.rect.sizeDelta=new Vector2(width,h);
            b.text.rectTransform.sizeDelta=new Vector2(width-34,tall?17:h);LayoutAudioSlider(i,width);
            if(panel=="Controls"||panel=="BindingSlot"||panel=="BindingConflict")b.text.fontSize=5;
            bool focused=b.enabled&&(i==selection||panel=="Options"&&i==optionsCategory);
            DarklightCrimsonMenu.Button(b.image,focused,b.enabled);
            b.text.color=b.enabled?new Color(1f,.93f,.84f):new Color(.56f,.53f,.55f);
            if(menuBorders.TryGetValue(b.image,out var cursor))
            {
                cursor.color=focused?new Color(1f,.82f,.68f):new Color(.68f,.55f,.55f);
                cursor.rectTransform.sizeDelta=new Vector2(10,h);
            }
        }
        void TickCinematicMenu(){if(CinematicFront||CinematicPause)menuFade.alpha=Mathf.MoveTowards(menuFade.alpha,1,Time.unscaledDeltaTime*3);UpdateGothicArsenal();UpdateGothicForm();if(font.material.mainTexture!=null)font.material.mainTexture.filterMode=FilterMode.Point;}
        void MenuSound()
        {
            if(DarklightAutomation.Silent||tones==null||InterfaceVolume<=0||Time.unscaledTime<menuSoundAt)return;
            menuSoundAt=Time.unscaledTime+.055f;AudioDirector?.Play("interface-click_",DarklightAudioCategory.Interface,.15f);
        }
    }
}


