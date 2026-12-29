using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        public bool SettingsOpen0662 => panel=="Options";
        DarklightSettings0662 draft;
        RectTransform optionsView,clipArea,rowsArea,scrollRail,thumb;
        Text changedLabel,rangeLabel;
        int footer,pressRow=-1;
        float offset,range,holdY,holdOffset,deadline;
        Vector2 pressPoint;
        bool moved,tracking,railDrag,resetBindings,resetTips;
        int oldWidth,oldHeight;
        FullScreenMode oldMode;
        const float RowH=36,ViewH=238;
        static readonly Color OptionBrass=new Color32(238,202,133,255),OptionMint=new Color32(132,237,198,255);
        static readonly int[] TabOrder={0,2,1,3,4,5};
        bool MobilePanel=>DarklightMobileQuality.Active || FindAnyObjectByType<DarklightTouchOverlay>()!=null;
        void ApplySavedVideoPreferences()
        {
            var s=DarklightSettings0662.Current;
            SetMix(s);
            ReducedFlashes=s.flashes<=.3f;
            if(lab.Coach!=null && lab.Coach.TipsEnabled!=s.tips)lab.Coach.ToggleTips();
            DarklightVideo0662.Apply();
            if(Application.isEditor||DarklightAutomation.Silent||DarklightMobileQuality.Active)return;
            if(!Array.Exists(Environment.GetCommandLineArgs(),x=>x=="-screen-width"||x=="-screen-height"||x=="-screen-fullscreen"))
                Screen.SetResolution(s.width,s.height,s.Mode);
        }
        void SetMix(DarklightSettings0662 s)
        {
            MasterVolume=s.master;MusicVolume=s.music;EffectsVolume=s.effects;AmbientVolume=s.ambient;
            InterfaceVolume=s.ui;EnemyVolume=s.enemies;PlayerVolume=s.player;
            AudioListener.volume=DarklightAutomation.Silent?0:s.master;
        }
        void DestroySettingsView()
        {
            if(optionsView!=null){optionsView.gameObject.SetActive(false);Destroy(optionsView.gameObject);optionsView=null;}
            tracking=railDrag=false;
        }
        void LeaveSettings()
        {
            if(deadline>0)RevertDisplay();
            SetMix(DarklightSettings0662.Current);
            draft=null;resetBindings=resetTips=false;offset=0;DestroySettingsView();
        }
        void RevertDisplay()
        {
            if(!Application.isEditor)Screen.SetResolution(oldWidth,oldHeight,oldMode);
            var s=DarklightSettings0662.Current;
            draft.width=s.width;draft.height=s.height;draft.mode=s.mode;
            deadline=0;
        }
        void ApplySettings()
        {
            var s=DarklightSettings0662.Current;
            if(!DarklightMobileQuality.Active && deadline==0 &&
                (s.width!=draft.width||s.height!=draft.height||s.mode!=draft.mode))
            {
                oldWidth=Screen.width;oldHeight=Screen.height;oldMode=Screen.fullScreenMode;
                if(!Application.isEditor)Screen.SetResolution(draft.width,draft.height,draft.Mode);
                deadline=Time.realtimeSinceStartup+15;
                selection=0;RefreshPanel();return;
            }
            try { draft.Commit(); }
            catch(Exception e) {
                if(deadline>0)RevertDisplay();
                RefreshPanel();changedLabel.text="Erro ao salvar";Debug.LogException(e);return;
            }
            deadline=0;
            if(resetBindings)lab.Input.RestoreBindings();
            if(resetTips)lab.Coach?.Restart();
            if(lab.Coach!=null&&lab.Coach.TipsEnabled!=draft.tips)lab.Coach.ToggleTips();
            ReducedFlashes=draft.flashes<=.3f;
            SetMix(draft);resetTips=resetBindings=false;
            selection=optionsCategory;RefreshPanel();
        }
        void RestoreOptions(bool all)
        {
            var s=DarklightSettings0662.Defaults();
            if(all)draft=s;
            else switch(optionsCategory)
            {
                case 0:draft.tips=true;resetTips=false;break;
                case 1:
                    draft.music=s.music;draft.effects=s.effects;draft.ambient=s.ambient;draft.master=s.master;
                    draft.enemies=s.enemies;draft.player=s.player;draft.ui=s.ui;break;
                case 2:
                    draft.Preset(s.preset);draft.width=s.width;draft.height=s.height;draft.mode=s.mode;
                    draft.vSync=s.vSync;draft.fps=s.fps;draft.zoom=draft.brightness=1;break;
                case 3:draft.vibration=s.vibration;draft.aimAssist=s.aimAssist;break;
                case 4:draft.hud=draft.map=1;draft.combo=true;break;
                case 5:draft.occlusion=0;draft.text=draft.flashes=draft.shake=1;break;
            }
            if(all||optionsCategory==3)resetBindings=true;
            if(all)resetTips=false;
            SetMix(draft);RefreshPanel();
        }
        void Changes()
        {
            bool dirty=resetBindings||resetTips||JsonUtility.ToJson(draft)!=JsonUtility.ToJson(DarklightSettings0662.Current);
            changedLabel.text=dirty?"Alterações não salvas":"Tudo salvo";
            changedLabel.color=dirty?OptionBrass:OptionMint;
        }
        void Option(string label,string value,Action<int> change,bool graphics=false,string feature=null)
        {
            bool supported=feature==null||DarklightVideo0662.Supports(feature);
            Button(label,()=>{
                change(settingsDirection);
                if(graphics)draft.preset=4;
                RefreshPanel();
            },supported);
            var row=buttons[^1];
            var t=OptionLabel(row.rect,"Valor",206,0,182,33,12,TextAnchor.MiddleRight);
            t.text=supported?"<  "+value+"  >":"Indisponível neste dispositivo";
            t.color=supported?OptionMint:Color.gray;
            row.image.raycastTarget=false;
        }
        void Toggle(string label,bool value,Action<bool> write,string feature=null)
            =>Option(label,value?"Sim":"Não",_=>write(!value),feature!=null,feature);
        void Percent(string label,float value,Action<float> write,int lo,int hi,string feature=null,bool custom=false)
            =>Option(label,Mathf.RoundToInt(value*100)+"%",d=>write(Mathf.Clamp(Mathf.RoundToInt(value*100)+5*d,lo,hi)/100f),custom,feature);
        void Level(string label,int value,Action<int> write,string feature)
            =>Option(label,new[]{"Desligado","Baixo","Médio","Alto"}[value],d=>write((value+4+d)%4),true,feature);
        void ShowVideo()
        {
            var s=draft;
            if(!MobilePanel){
                var sizes=new List<Vector2Int>(WindowSizes);
                foreach(var r in Screen.resolutions) {
                    var size=new Vector2Int(r.width,r.height);
                    if(size.x>=960&&size.y>=540&&!sizes.Contains(size))sizes.Add(size);
                }
                var now=new Vector2Int(s.width,s.height);
                if(!sizes.Contains(now))sizes.Add(now);
                sizes.Sort((a,b)=>a.x!=b.x?a.x.CompareTo(b.x):a.y.CompareTo(b.y));
                Option("Resolução",s.width+" x "+s.height,d=>{
                    var a=sizes[(sizes.IndexOf(now)+d+sizes.Count)%sizes.Count];s.width=a.x;s.height=a.y;});
                Option("Exibição",new[]{"Janela","Sem bordas","Tela cheia"}[s.mode],d=>s.mode=(s.mode+3+d)%3);
                Toggle("Sincronização vertical",s.vSync,v=>s.vSync=v);
            }
            Option("Perfil gráfico",new[]{"Econômico","Equilibrado","Alto","Ultra","Personalizado"}[s.preset],
                d=>s.Preset(s.preset==4?(d>0?0:3):(s.preset+4+d)%4));
            var rates=new List<int>{30,60,90,120};
            if(MobilePanel){int max=DarklightSettings0662.MaximumFPS;rates.RemoveAll(x=>x>max);}else rates.Add(0);
            Option("Limite de FPS",s.vSync?"VSync":s.fps==0?"Livre":s.fps+" FPS",d=>{
                s.vSync=false;s.fps=rates[(rates.IndexOf(s.fps)+rates.Count+d)%rates.Count];});
            Percent("Resolução interna",s.renderScale,v=>s.renderScale=v,50,100,"renderScale",true);
            Percent("Zoom da câmera",s.zoom,v=>s.zoom=v,80,140,"zoom");
            Percent("Brilho",s.brightness,v=>s.brightness=v,60,140,"brightness");
            Level("Iluminação dinâmica",s.lighting,v=>s.lighting=v,"lighting");
            Level("Sombras",s.shadows,v=>s.shadows=v,"shadows");
            Level("Densidade de partículas",s.particles,v=>s.particles=v,"particles");
            Level("Efeitos PixelFX",s.pixelFX,v=>s.pixelFX=v,"pixelFX");
            Percent("Névoa",s.fog,v=>s.fog=v,0,100,"fog",true);
            Toggle("Reflexos na água e no piso",s.reflections,v=>s.reflections=v,"reflections");
            Toggle("Normais de materiais",s.normals,v=>s.normals=v,"normals");
            Toggle("Efeitos atmosféricos",s.atmosphere,v=>s.atmosphere=v,"atmosphere");
            Toggle("Feixes de luz",s.shafts,v=>s.shafts=v,"shafts");
            Toggle("Vento e vegetação",s.wind,v=>s.wind=v,"wind");
            Toggle("Pós-processamento",s.postFX,v=>s.postFX=v,"postFX");
            Toggle("HD Pixel",s.hdPixel,v=>s.hdPixel=v,"hdPixel");
            Percent("Intensidade das sombras",s.shadowStrength/100f,v=>s.shadowStrength=Mathf.RoundToInt(100*v),0,180,null,true);
            Percent("Luz dos personagens",s.actorLight/100f,v=>s.actorLight=Mathf.RoundToInt(100*v),0,200,null,true);
            Percent("Força do relevo",s.relief/100f,v=>s.relief=Mathf.RoundToInt(100*v),0,200,null,true);
            Percent("Reflexos HD 2.5",s.hd25/100f,v=>s.hd25=Mathf.RoundToInt(100*v),0,200,null,true);
        }
        void FillOptions()
        {
            var s=draft;
            void Volume(string label,Func<float> read,Action<float> set)
            {
                int idx=buttons.Count;
                SliderRow(label,read,x=>{
                    set(VolumePercent(x)/100f);SetMix(s);
                    var row=settingsSliders[idx];row.slider.SetValueWithoutNotify(VolumePercent(read()));
                    row.percent.text=VolumePercent(read())+"%";Changes();
                });
            }
            switch(optionsCategory){
                case 0:
                    Toggle("Dicas de combate",s.tips,v=>s.tips=v);
                    Toggle("Reiniciar treino contextual",resetTips,v=>{resetTips=v;if(v)s.tips=true;});
                    if(WinterPrologueActive)break;
                    Button("Explorar regiões",()=>Open("Regions"));Button("Créditos",()=>Open("Credits"));
                    if(returnPanel=="Pause"){
                        Button("Personagem e registro",()=>Open("Character"));
                        Button("Combate e treino",()=>Open(Training?"Training":"CombatOptions"));}
                    break;
                case 1:
                    Volume("VOLUME GERAL",()=>s.master,x=>s.master=x);
                    Volume("MUSICA",()=>s.music,x=>s.music=x);
                    Volume("EFEITOS",()=>s.effects,x=>s.effects=x);
                    Volume("AMBIENTE",()=>s.ambient,x=>s.ambient=x);
                    Volume("INTERFACE",()=>s.ui,x=>s.ui=x);
                    Volume("INIMIGOS",()=>s.enemies,x=>s.enemies=x);
                    Volume("PERSONAGEM",()=>s.player,x=>s.player=x);break;
                case 2:ShowVideo();break;
                case 3:
                    if(MobilePanel)
                        Button("Personalizar controles mobile",()=>DarklightTouchOverlay.OpenControlEditor());
                    Button("Remapear comandos",()=>Open("Controls"));
                    Toggle("Restaurar comandos",resetBindings,v=>resetBindings=v);
                    Toggle("Assistência de direção",s.aimAssist,v=>s.aimAssist=v);
                    if(MobilePanel)Toggle("Vibração",s.vibration,v=>s.vibration=v);
                    break;
                case 4:
                    Percent("Escala do HUD",s.hud,v=>s.hud=v,80,120);
                    Percent("Tamanho do minimapa",s.map,v=>s.map=v,75,125);
                    Toggle("Contador de combos",s.combo,v=>s.combo=v);break;
                case 5:
                    Option("Atrás de obstáculos",new[]{"Silhueta dinâmica","Transparência","Natural"}[s.occlusion],d=>s.occlusion=(s.occlusion+3+d)%3);
                    Percent("Escala dos textos",s.text,v=>s.text=v,90,130);
                    Percent("Intensidade dos flashes",s.flashes,v=>s.flashes=v,0,100,"flashes");
                    Percent("Tremor da câmera",s.shake,v=>s.shake=v,0,100,"shake");break;
            }
        }
    }
}
