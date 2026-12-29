using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        public float AmbientVolume=.45f,InterfaceVolume=.35f;
        int optionsCategory;

        DarklightPauseBlur pauseBlur;
        RectTransform pauseSceneRoot;UnityEngine.UI.Text skinTitle,skinDescription,skinEquipped;
        UnityEngine.UI.Image skinPreview;
        Sprite[] requiemPreviewIdle;
        readonly Dictionary<string,Sprite[]> skinPreviewCache=new();
        readonly Dictionary<int,AudioSliderRow> settingsSliders=new();
        int draggedAudioSlider=-1;
        sealed class AudioSliderRow {public UnityEngine.UI.Slider slider;public UnityEngine.UI.Text percent;public RectTransform track;public Func<float> read;public Action<float> write;}
        static readonly string[] SettingsCategories={"GERAL","ÁUDIO","VÍDEO","CONTROLES","INTERFACE","ACESSIBILIDADE"};
        static readonly Vector2Int[] WindowSizes={new(1280,720),new(1600,900),new(1920,1080)};
        void InitializeMenuPolish()
        {
            pauseSceneRoot=RectAt(uiRoot,"CenaAtualDesfocada",0,0,640,360);pauseSceneRoot.SetSiblingIndex(overlay.GetSiblingIndex());
            pauseBlur=pauseSceneRoot.gameObject.AddComponent<DarklightPauseBlur>();pauseBlur.Initialize(lab.WorldCamera);
            var dim=ImageAt(pauseSceneRoot,"EscurecerCena",0,0,640,360,null);dim.color=new Color(.01f,.008f,.015f,.58f);
            skinPreview=ImageAt(menuRoot,"PreviaVisualAnimada",330,105,112,201,null);skinPreview.preserveAspect=true;skinPreview.material=null;
            skinTitle=TextAt(menuRoot,"NomeVisual",462,105,146,26,12);
            skinTitle.alignment=TextAnchor.MiddleCenter;
            skinTitle.horizontalOverflow=HorizontalWrapMode.Wrap;
            skinTitle.resizeTextForBestFit=true;DarklightHUD4Bank.SetLogicalBestFit(skinTitle,8,12);
            skinTitle.color=new Color(1f,.82f,.58f);
            skinDescription=TextAt(menuRoot,"DescricaoVisual",465,137,140,117,10);
            skinDescription.horizontalOverflow=HorizontalWrapMode.Wrap;
            skinDescription.alignment=TextAnchor.MiddleCenter;
            skinDescription.lineSpacing=1.15f;
            skinDescription.resizeTextForBestFit=true;DarklightHUD4Bank.SetLogicalBestFit(skinDescription,8,10);
            skinEquipped=TextAt(menuRoot,"VisualEquipado",462,264,146,24,10);
            skinEquipped.alignment=TextAnchor.MiddleCenter;
            AmbientVolume=PlayerPrefs.GetFloat("Darklight.Ambient",.45f);InterfaceVolume=PlayerPrefs.GetFloat("Darklight.UI",.35f);InitializeAudioPreferences();
        }
        void TickMenuPolish()
        {
            bool paused=CinematicPause;
            pauseBlur.Show(paused&&panel!="Pause");pauseSceneRoot.gameObject.SetActive(paused&&panel!="Pause");
            bool skin=panel=="Skins";skinPreview.gameObject.SetActive(skin);skinTitle.gameObject.SetActive(skin);skinDescription.gameObject.SetActive(skin);skinEquipped.gameObject.SetActive(skin);
            if(panel=="Pause")bodyText.gameObject.SetActive(false);
            if(skin)
            {
                int preview=selection>=0&&selection<=3 ? selection : cosmeticSkin;
                bool available=CosmeticAvailable(preview);
                skinPreview.sprite=preview==0?DarklightWeaponRedesignBank.CurrentIdle(0,0):preview==1?DarklightStoriesBank.Preview:preview==2?DarklightThunderBank.Portrait:null;
                skinPreview.enabled=skinPreview.sprite!=null;
                // The V3 atlas includes extra transparent space around the idle pose.
                if(preview==1)PlaceGothic(skinPreview.rectTransform,198,25,304,304);
                else PlaceGothic(skinPreview.rectTransform,250,97,200,200);
                LayoutSkinDetails(preview>=3);
                skinTitle.text=SkinNames[preview];
                skinDescription.text=SkinDescription(preview);
                bool equipped=available&&cosmeticSkin==preview;
                skinEquipped.text=equipped?SkinText("EQUIPADA","EQUIPPED"):available?SkinText("DISPONÍVEL","AVAILABLE"):SkinText("EM BREVE","COMING SOON");
                skinEquipped.color=equipped?new Color(.54f,.91f,.73f):new Color(.94f,.82f,.68f);
            }
            foreach(var row in settingsSliders.Values)if(row.slider!=null){int percent=VolumePercent(row.read());row.slider.SetValueWithoutNotify(percent);row.percent.text=percent+"%";}
        }
        static string SkinText(string portuguese,string english) => Application.systemLanguage==SystemLanguage.English?english:portuguese;
        static readonly string[] PortugueseSkinNames={"FABIUS ORIGINAL","DEUS DAS LINHAS TEMPORAIS","DEUS DA TROVOADA","SOBERANO DA RUÍNA"};
        static readonly string[] EnglishSkinNames={"ORIGINAL FABIUS","GOD OF TIMELINES","GOD OF THUNDERSTORMS","SOVEREIGN OF RUIN"};
        static string[] SkinNames => Application.systemLanguage==SystemLanguage.English?EnglishSkinNames:PortugueseSkinNames;
        public static string CosmeticName(int index,bool english=false) => index>=0&&index<PortugueseSkinNames.Length?(english?EnglishSkinNames:PortugueseSkinNames)[index]:"";
        static string SkinDescription(int index) => index switch
        {
            0=>SkinText("Cavaleiro das Jornadas\n\nFORMAS\nRuptura Arcana\nSerafim Carmesim\n\nALIADA\nLady Arqueira","Knight of Journeys\n\nFORMS\nArcane Rupture\nCrimson Seraph\n\nALLY\nLady Archer"),
            1=>SkinText("Deus das Linhas Temporais\n\nMagia esmeralda, runas e domínio do tempo.\n\nALIADA\nLysara","God of Timelines\n\nEmerald magic, runes and mastery of time.\n\nALLY\nLysara"),
            2=>SkinText("Deus da Trovoada\n\nEletricidade dourada e força divina.\n\nARMA\nMartelo da Trovoada Eterna","God of Thunderstorms\n\nGolden lightning and divine strength.\n\nWEAPON\nHammer of Eternal Thunder"),
            _=>SkinText("Visual em desenvolvimento.","Appearance in development.")
        };
        void BuildVisualPicker()
        {
            heading.text=SkinText("SKINS ESPECIAIS","SPECIAL SKINS");bodyText.text="";
            for(int i=0;i<3;i++)
            {
                int index=i;
                Button(SkinNames[index]+(cosmeticSkin==index?SkinText(" [EQUIPADA]"," [EQUIPPED]"):""),()=>{TryEquipCosmetic(index);RefreshPanel();},CosmeticAvailable(index));
            }
            Button(SkinNames[3]+SkinText(" · EM BREVE"," · COMING SOON"),()=>{},false);
            Button(SkinText("VOLTAR","BACK"),()=>Open(returnPanel));
        }
        void SliderRow(string name,Func<float> read,Action<float> write)
        {
            int index=buttons.Count;
            Button(name,()=>write((VolumePercent(read())+settingsDirection)/100f));
            var root=buttons[index].rect;
            var percent=TextAt(root,"Percentual",324,0,40,12,6);percent.alignment=TextAnchor.MiddleRight;
            var track=RectAt(root,"ControleVolume",22,13,328,12);
            var back=ImageAt(track,"Trilho",0,4,328,4,null);back.color=new Color(.16f,.17f,.19f);
            var fillArea=RectAt(track,"AreaPreenchimento",0,4,328,4);
            var fill=ImageAt(fillArea,"Preenchimento",0,0,328,4,null);fill.color=new Color(.72f,.07f,.15f);
            fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.offsetMin=fill.rectTransform.offsetMax=Vector2.zero;
            var handleArea=RectAt(track,"AreaAlca",4,1,320,10);
            var handle=ImageAt(handleArea,"Alca",0,0,8,10,null);handle.color=new Color(.95f,.9f,.84f);
            handle.rectTransform.anchorMin=handle.rectTransform.anchorMax=new Vector2(0,.5f);handle.rectTransform.pivot=new Vector2(.5f,.5f);handle.rectTransform.anchoredPosition=Vector2.zero;DarklightHUD4Bank.SetLogicalSizeDelta(handle.rectTransform,new Vector2(8,0));
            var slider=track.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;
            slider.direction=UnityEngine.UI.Slider.Direction.LeftToRight;slider.transition=UnityEngine.UI.Selectable.Transition.None;
            slider.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
            slider.SetValueWithoutNotify(VolumePercent(read()));
            slider.onValueChanged.AddListener(value=>write(value/100f));
            settingsSliders[index]=new AudioSliderRow{slider=slider,percent=percent,track=track,read=read,write=write};
        }
        void WriteAudioPointer(AudioSliderRow row,Vector2 mouse)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(row.track,mouse,null,out var p);
            float value=Mathf.Clamp01((p.x-4)/Mathf.Max(1,row.track.rect.width-8));int percent=VolumePercent(value);
            if(percent!=VolumePercent(row.read()))row.write(percent/100f);
            row.slider.SetValueWithoutNotify(percent);row.percent.text=percent+"%";
        }
        void LayoutAudioSlider(int index,float width)
        {
            if(!settingsSliders.TryGetValue(index,out var row))return;
            var label=buttons[index].text;DarklightHUD4Bank.SetLogicalFontSize(label,7);label.rectTransform.anchoredPosition=new Vector2(18,0);DarklightHUD4Bank.SetLogicalSizeDelta(label.rectTransform,new Vector2(width-76,12));
            DarklightHUD4Bank.SetLogicalFontSize(row.percent,7);row.percent.rectTransform.anchoredPosition=new Vector2(width-48,0);
            row.track.sizeDelta=new Vector2(width-44,12);
            var back=row.track.Find("Trilho") as RectTransform;back.sizeDelta=new Vector2(width-44,4);
            (row.track.Find("AreaPreenchimento") as RectTransform).sizeDelta=new Vector2(width-44,4);
            (row.track.Find("AreaAlca") as RectTransform).sizeDelta=new Vector2(width-52,12);
        }
        void FlushAudioPreferences() {}
    }
}
