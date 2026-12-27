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
        bool videoDisplayPage;
        DarklightPauseBlur pauseBlur;
        RectTransform pauseSceneRoot;UnityEngine.UI.Text skinTitle,skinDescription,skinEquipped;
        UnityEngine.UI.Image skinPreview;
        Sprite[] requiemPreviewIdle;
        readonly Dictionary<string,Sprite[]> skinPreviewCache=new();
        readonly Dictionary<int,AudioSliderRow> settingsSliders=new();
        int draggedAudioSlider=-1;bool audioPreferencesDirty;float audioSaveAt;
        sealed class AudioSliderRow {public UnityEngine.UI.Slider slider;public UnityEngine.UI.Text percent;public RectTransform track;public Func<float> read;public Action<float> write;}
        static readonly string[] SettingsCategories={"GERAL","ÁUDIO","VÍDEO","CONTROLES","ACESSIBILIDADE","EXTRAS"};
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
            skinTitle.resizeTextForBestFit=true;skinTitle.resizeTextMinSize=8;skinTitle.resizeTextMaxSize=12;
            skinTitle.color=new Color(1f,.82f,.58f);
            skinDescription=TextAt(menuRoot,"DescricaoVisual",465,137,140,117,10);
            skinDescription.horizontalOverflow=HorizontalWrapMode.Wrap;
            skinDescription.alignment=TextAnchor.MiddleCenter;
            skinDescription.lineSpacing=1.15f;
            skinDescription.resizeTextForBestFit=true;skinDescription.resizeTextMinSize=8;skinDescription.resizeTextMaxSize=10;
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
            if(audioPreferencesDirty&&Time.unscaledTime>=audioSaveAt&&(Mouse.current==null||!Mouse.current.leftButton.isPressed))FlushAudioPreferences();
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
            handle.rectTransform.anchorMin=handle.rectTransform.anchorMax=new Vector2(0,.5f);handle.rectTransform.pivot=new Vector2(.5f,.5f);handle.rectTransform.anchoredPosition=Vector2.zero;handle.rectTransform.sizeDelta=new Vector2(8,0);
            var slider=track.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue=0;slider.maxValue=100;slider.wholeNumbers=true;slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;
            slider.direction=UnityEngine.UI.Slider.Direction.LeftToRight;slider.transition=UnityEngine.UI.Selectable.Transition.None;
            slider.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
            slider.SetValueWithoutNotify(VolumePercent(read()));
            slider.onValueChanged.AddListener(value=>write(value/100f));
            settingsSliders[index]=new AudioSliderRow{slider=slider,percent=percent,track=track,read=read,write=write};
        }
        void SetVolume(string key,float value,Action<float> assign)
        {
            value=VolumePercent(value)/100f;assign(value);PlayerPrefs.SetFloat(key,value);audioPreferencesDirty=true;audioSaveAt=Time.unscaledTime+.3f;
        }
        void FlushAudioPreferences(){if(!audioPreferencesDirty)return;PlayerPrefs.Save();audioPreferencesDirty=false;}
        bool TickAudioDrag(Vector2 mouse)
        {
            if(draggedAudioSlider<0)return false;
            if(panel!="Options"||!settingsSliders.TryGetValue(draggedAudioSlider,out var row)){draggedAudioSlider=-1;FlushAudioPreferences();return false;}
            if(Mouse.current==null||!Mouse.current.leftButton.isPressed){draggedAudioSlider=-1;FlushAudioPreferences();return false;}
            WriteAudioPointer(row,mouse);return true;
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
            var label=buttons[index].text;label.fontSize=7;label.rectTransform.anchoredPosition=new Vector2(18,0);label.rectTransform.sizeDelta=new Vector2(width-76,12);
            row.percent.fontSize=7;row.percent.rectTransform.anchoredPosition=new Vector2(width-48,0);
            row.track.sizeDelta=new Vector2(width-44,12);
            var back=row.track.Find("Trilho") as RectTransform;back.sizeDelta=new Vector2(width-44,4);
            (row.track.Find("AreaPreenchimento") as RectTransform).sizeDelta=new Vector2(width-44,4);
            (row.track.Find("AreaAlca") as RectTransform).sizeDelta=new Vector2(width-52,12);
        }
        void BuildSettings()
        {
            heading.text="OPÇÕES";bodyText.text="";FlushAudioPreferences();draggedAudioSlider=-1;settingsSliders.Clear();
            for (int i = 0; i < SettingsCategories.Length; i++)
            {
                int tab = i;
                Button(SettingsCategories[tab], () =>
                {
                    if (optionsCategory != tab) videoDisplayPage = false;
                    optionsCategory = tab;
                    selection = tab;
                    RefreshPanel();
                });
            }
            switch(optionsCategory)
            {
                case 0:
                    Button("Dicas de combate",()=>{lab.Coach?.ToggleTips();RefreshPanel();});
                    var check=ImageAt(buttons[6].rect,"MarcadorDaOpção",0,0,11,11,null);
                    DarklightCrimsonMenu.Button(check,lab.Coach?.TipsEnabled==true,true);check.raycastTarget=false;
                    var symbol=TextAt(check.rectTransform,"Estado",0,0,11,11,8);
                    symbol.font=menuReadingFont;symbol.alignment=TextAnchor.MiddleCenter;
                    symbol.text=lab.Coach?.TipsEnabled==true?"✓":"";
                    Button("Rever treino contextual",()=>{lab.Coach?.Restart();Notice("DICAS REINICIADAS");RefreshPanel();});break;
                case 1:
                    SliderRow("VOLUME GERAL",()=>MasterVolume,v=>SetVolume("Darklight.Master",v,x=>{MasterVolume=x;AudioListener.volume=DarklightAutomation.Silent?0:x;}));
                    SliderRow("MUSICA",()=>MusicVolume,v=>SetVolume("Darklight.Music",v,x=>MusicVolume=x));
                    SliderRow("EFEITOS",()=>EffectsVolume,v=>SetVolume("Darklight.Effects",v,x=>EffectsVolume=x));
                    SliderRow("AMBIENTE",()=>AmbientVolume,v=>SetVolume("Darklight.Ambient",v,x=>AmbientVolume=x));
                    SliderRow("INTERFACE",()=>InterfaceVolume,v=>SetVolume("Darklight.UI",v,x=>InterfaceVolume=x));
                    SliderRow("INIMIGOS",()=>EnemyVolume,v=>SetVolume("Darklight.Enemies",v,x=>EnemyVolume=x));
                    SliderRow("PERSONAGEM",()=>PlayerVolume,v=>SetVolume("Darklight.Player",v,x=>PlayerVolume=x));break;
                case 2:
                    BuildVideoSettings();
                    break;
                case 3:
                    Button("REMAPEAR COMANDOS",()=>Open("Controls"));
                    Button("RESTAURAR COMANDOS",()=>{lab.Input.RestoreBindings();RefreshPanel();});break;
                case 4:
                    Button("FLASHES REDUZIDOS: "+(ReducedFlashes?"SIM":"NAO"),()=>{ReducedFlashes=!ReducedFlashes;PlayerPrefs.SetInt("Darklight.Flashes",ReducedFlashes?1:0);RefreshPanel();});
                    Button("TREMER CAMERA: "+(PlayerPrefs.GetInt("Darklight.Shake",1)==1?"SIM":"NAO"),()=>{PlayerPrefs.SetInt("Darklight.Shake",1-PlayerPrefs.GetInt("Darklight.Shake",1));RefreshPanel();});break;
                case 5:
                    Button("EXPLORAR REGIÕES",()=>Open("Regions"));Button("CRÉDITOS",()=>Open("Credits"));
                    if(returnPanel=="Pause")
                    {
                        Button("PERSONAGEM E REGISTRO",()=>Open("Character"));
                        Button("COMBATE E TREINO",()=>Open(Training?"Training":"CombatOptions"));
                    }
                    break;
            }
            Button("Voltar",()=>Open(returnPanel));
        }
        static readonly string[] ShadowQualityLabels = { "DESLIGADAS", "CONTATO", "DINÂMICAS", "DETALHADAS" };
        static readonly string[] ParticleDensityLabels = { "DESATIVADA", "BAIXA", "MÉDIA", "ALTA" };

        void BuildVideoSettings()
        {
            heading.text = videoDisplayPage ? "VÍDEO / TELA" : "VÍDEO / GRÁFICOS";
            if (videoDisplayPage)
            {
                BuildDisplaySettings();
                Button("AJUSTES GRÁFICOS", () => OpenVideoSettingsPage(false));
                return;
            }

            var remaster = GetComponent<DarklightRemaster>();
            string profile = DarklightRemaster.CustomGraphics
                ? "PERSONALIZADO"
                : DarklightRemaster.QualityNames[DarklightRemaster.QualityLevel];
            Button("PERFIL GRÁFICO: " + profile, () =>
            {
                int next = (DarklightRemaster.QualityLevel + settingsDirection + DarklightRemaster.QualityNames.Length) %
                    DarklightRemaster.QualityNames.Length;
                remaster.ApplyGraphicsPreset(next);
                RefreshPanel();
            }, remaster != null);
            Button("SOMBRAS: " + ShadowQualityLabels[DarklightRemaster.ShadowQuality], () =>
            {
                int next = (DarklightRemaster.ShadowQuality + settingsDirection + ShadowQualityLabels.Length) %
                    ShadowQualityLabels.Length;
                remaster.SetShadowQuality(next);
                RefreshPanel();
            }, remaster != null);
            Button("INTENSIDADE DAS SOMBRAS: " + DarklightRemaster.ShadowStrength + "%", () =>
            {
                remaster.SetShadowStrength(NextVideoPercent(DarklightRemaster.ShadowStrength, 180));
                RefreshPanel();
            }, remaster != null);
            Button("ILUMINAÇÃO DOS PERSONAGENS: " + DarklightRemaster.ActorLighting + "%", () =>
            {
                remaster.SetActorLighting(NextVideoPercent(DarklightRemaster.ActorLighting, 200));
                RefreshPanel();
            }, remaster != null);
            Button("EFEITOS HD 2.5 (REFLEXO/OURO): " + DarklightRemaster.Hd25EffectsPercent + "%", () =>
            {
                remaster.SetHd25Effects(NextVideoPercent(DarklightRemaster.Hd25EffectsPercent, 200));
                RefreshPanel();
            }, remaster != null);
            bool atmosphere = PlayerPrefs.GetInt("Darklight.Atmosphere", 1) == 1;
            Button("ATMOSFERA: " + (atmosphere ? "ATIVA" : "DESATIVADA"), () =>
            {
                PlayerPrefs.SetInt("Darklight.Atmosphere", atmosphere ? 0 : 1);
                PlayerPrefs.Save();
                DarklightAtmosphereController.Current?.SetEffectsEnabled(!atmosphere);
                RefreshPanel();
            });
            Button("DENSIDADE DAS PARTÍCULAS: " + ParticleDensityLabels[DarklightParticleSettings.Density], () =>
            {
                int count = ParticleDensityLabels.Length;
                DarklightParticleSettings.Density = (DarklightParticleSettings.Density + settingsDirection + count) % count;
                RefreshPanel();
            });
            Button("NORMAL MAPS (HD PIXEL): " + (DarklightRemaster.NormalMapsEnabled ? "ATIVO" : "DESATIVADO"), () =>
            {
                remaster.SetNormalMaps(!DarklightRemaster.NormalMapsEnabled);
                RefreshPanel();
            }, remaster != null);
            Button("FORÇA DO RELEVO: " + DarklightRemaster.NormalStrengthPercent + "%", () =>
            {
                remaster.SetNormalStrength(NextVideoPercent(DarklightRemaster.NormalStrengthPercent, 200));
                RefreshPanel();
            }, remaster != null);
            Button("HD PIXEL (GLOBAL 10 MAPAS): " + (DarklightRemaster.HdPixelEnabled ? "ATIVO" : "DESATIVADO"), () =>
            {
                remaster.SetHdPixel(!DarklightRemaster.HdPixelEnabled);
                RefreshPanel();
            }, remaster != null);
            Button("RESTAURAR PADRÕES GRÁFICOS", () =>
            {
                remaster.ApplyGraphicsPreset(2);
                DarklightParticleSettings.Density = DarklightParticleSettings.DefaultDensity;
                RefreshPanel();
            }, remaster != null);
            Button("AJUSTES DE TELA", () => OpenVideoSettingsPage(true));
        }

        int NextVideoPercent(int percent, int maximum)
        {
            // Submit advances, left/right moves in either direction, and wrap gives mouse-only access.
            int valueCount = maximum + 10;
            return (percent + settingsDirection * 10 + valueCount) % valueCount;
        }

        void OpenVideoSettingsPage(bool display)
        {
            videoDisplayPage = display;
            selection = SettingsCategories.Length;
            RefreshPanel();
        }

        void BuildDisplaySettings()
        {
            if(DarklightMobileQuality.Active)
            {
                Button(DarklightMobileQuality.Economy?"ECONOMIA • 30 FPS":"ADAPTATIVO • 60 FPS",() =>
                {
                    DarklightMobileQuality.Configure(!DarklightMobileQuality.Economy);
                    PlayerPrefs.SetInt("Darklight.Mobile.Economy",DarklightMobileQuality.Economy?1:0);
                    PlayerPrefs.Save();
                    RefreshPanel();
                });
                return;
            }
            Button("TELA: " + (Screen.fullScreen ? "CHEIA" : "JANELA"), () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                PlayerPrefs.SetInt("Darklight.Fullscreen", Screen.fullScreen ? 1 : 0);
                PlayerPrefs.Save();
                RefreshPanel();
            });
            Button("RESOLUCAO: " + Screen.width + " x " + Screen.height, CycleResolution);
            Button("SINCRONIZACAO: " + (QualitySettings.vSyncCount > 0 ? "SIM" : "NAO"), () =>
            {
                QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1;
                PlayerPrefs.SetInt("Darklight.VSync", QualitySettings.vSyncCount);
                PlayerPrefs.Save();
                RefreshPanel();
            });
            Button("LIMITE: " + (Application.targetFrameRate <= 0 ? "LIVRE" : Application.targetFrameRate + " FPS"), () =>
            {
                Application.targetFrameRate = Application.targetFrameRate == 60 ? 120 : 60;
                PlayerPrefs.SetInt("Darklight.FrameRate", Application.targetFrameRate);
                PlayerPrefs.Save();
                RefreshPanel();
            });
        }

        void ApplySavedVideoPreferences()
        {
            if(Application.isEditor||DarklightAutomation.Silent||DarklightMobileQuality.Active)return;
            var args=Environment.GetCommandLineArgs();bool explicitSize=Array.Exists(args,x=>x=="-screen-width"||x=="-screen-height"||x=="-screen-fullscreen");
            if(!explicitSize&&(PlayerPrefs.HasKey("Darklight.Width")||PlayerPrefs.HasKey("Darklight.Fullscreen")))
            {int width=PlayerPrefs.GetInt("Darklight.Width",1280),height=PlayerPrefs.GetInt("Darklight.Height",720);bool valid=Array.Exists(WindowSizes,size=>size.x==width&&size.y==height);Screen.SetResolution(valid?width:1280,valid?height:720,PlayerPrefs.GetInt("Darklight.Fullscreen",0)==1);}
            if(PlayerPrefs.HasKey("Darklight.VSync"))QualitySettings.vSyncCount=Mathf.Clamp(PlayerPrefs.GetInt("Darklight.VSync"),0,1);
            if(PlayerPrefs.HasKey("Darklight.FrameRate"))Application.targetFrameRate=PlayerPrefs.GetInt("Darklight.FrameRate")==120?120:60;
        }
        void CycleResolution()
        {
            int closest=0;for(int i=0;i<WindowSizes.Length;i++)if(Mathf.Abs(WindowSizes[i].x-Screen.width)<Mathf.Abs(WindowSizes[closest].x-Screen.width))closest=i;
            int next=(closest+settingsDirection+WindowSizes.Length)%WindowSizes.Length;Screen.SetResolution(WindowSizes[next].x,WindowSizes[next].y,Screen.fullScreen);
            PlayerPrefs.SetInt("Darklight.Width",WindowSizes[next].x);PlayerPrefs.SetInt("Darklight.Height",WindowSizes[next].y);PlayerPrefs.Save();RefreshPanel();
        }
        bool TickSettingsPointer(int index,Vector2 mouse,bool click)
        {
            if(panel!="Options"||!click||!settingsSliders.TryGetValue(index,out var row))return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(row.track,mouse,null,out var point);
            if(point.y>4||point.y<-16)return false;
            draggedAudioSlider=index;WriteAudioPointer(row,mouse);return true;
        }
    }
}
