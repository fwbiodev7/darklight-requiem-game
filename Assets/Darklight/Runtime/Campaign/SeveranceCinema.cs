using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        public bool CinemaPlaying => cinema != null;
        SeveranceCinema cinema;

        public void PlayStoryFilm(int id, Action next = null, bool inspection = false)
        {
            if (CinemaPlaying) return;
            if ((DarklightAutomation.Silent && !(inspection && DarklightProgress.HasIsolatedTestStorage)) ||
                Training || ExploringNewRegion || (previewMode && !WinterPrologueActive && !inspection) ||
                SeveranceCinema.Seen(id))
            {
                next?.Invoke();
                return;
            }
            cinema = new GameObject("SeveranceCinema",typeof(RectTransform)).AddComponent<SeveranceCinema>();
            cinema.transform.SetParent(transform,false);
            cinema.Begin(this,lab,id,()=> { cinema=null; next?.Invoke(); });
        }

        internal void ArconteFilm()
        {
            if (Progress.chapter==9 && OnlyUltimateLokiForm && Form==DarklightPlayableScope.FinalForm)
                PlayStoryFilm(8);
        }
    }

    public sealed class SeveranceCinema : MonoBehaviour
    {
        static readonly (float end,string line)[][] lines =
        {
            null,
            new[]{(5f,"O inverno não chegou. Ele foi deixado para trás."),(10f,"As engrenagens pararam antes dos sinos."),(15f,"Quem roubou o fogo ainda espera lá em cima."),(20.24f,"Três vestígios. Um juramento quebrado.")},
            new[]{(3f,"As correntes não cederam pelo peso."),(6f,"Romperam de dentro para fora."),(10f,"O metal ainda lembra aquele calor.")},
            new[]{(4f,"A última carga não era minério."),(8f,"Era gente."),(12f,"Desceram depois que a luz apagou."),(15.07f,"O contrapeso nunca voltou.")},
            null,
            new[]{(3f,"Vespera já conheceu dias melhores."),(7f,"Agora, restam apenas cinzas."),(10.71f,"Ainda há um caminho à frente.")},
            new[]{(3f,"Antes da Ruptura, contávamos até três."),(5f,"Um — para respirar."),(8f,"Dois — para lembrar a promessa."),(10.79f,"Três.")},
            null,null
        };
        static string Marker(int id)=>Path.Combine(Path.GetDirectoryName(DarklightProgress.Path),"cinema-v1",$"CS{id:00}.seen");
        public static bool Seen(int id)=>File.Exists(Marker(id));
        VideoPlayer player;
        DarklightCombatLab lab;
        DarklightCampaign game;
        Action completed;
        CanvasGroup screen,caption;
        RawImage picture;
        Text subtitle;
        RectTransform safe,skip;
        Image progress;
        float scale,volume,hold,elapsed,fade,stalled;
        double lastTime;
        int index;
        bool paused,ending,record,restored,started;
        Rect area;

        public void Begin(DarklightCampaign owner,DarklightCombatLab world,int id,Action next)
        {
            game=owner;lab=world;index=id;completed=next;
            paused=lab.Paused;scale=Time.timeScale;volume=AudioListener.volume;
            lab.Input.Mobile.ReleaseAll();
            lab.SetPaused(true);
            Time.timeScale=0;
            try
            {
                BuildOverlay();
                player=gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake=false;
                player.source=VideoSource.Url;
                player.url=Application.streamingAssetsPath+"/Severance/CS"+id.ToString("00")+".mp4";
                player.renderMode=VideoRenderMode.APIOnly;
                player.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
                player.audioOutputMode=DarklightAutomation.Silent?VideoAudioOutputMode.None:VideoAudioOutputMode.Direct;
                player.errorReceived+=Failed;
                player.loopPointReached+=End;
                player.Prepare();
            }
            catch(Exception ex){ Failed(player,ex.Message); }
        }
        static RectTransform Box(Transform parent,string name,Vector2 min,Vector2 max)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
            return r;
        }
        static Text Label(RectTransform parent,int px,string value)
        {
            var t=Box(parent,"Pixelify",Vector2.zero,Vector2.one).gameObject.AddComponent<Text>();
            t.font=Resources.Load<Font>("Darklight/Fonts/PixelifySans");
            t.alignment=TextAnchor.MiddleCenter;t.color=new Color32(255,244,213,255);
            t.fontSize=px;t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=px;
            t.text=value;t.raycastTarget=false;
            t.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-1);
            return t;
        }
        void BuildOverlay()
        {
            var canvas=gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            gameObject.AddComponent<GraphicRaycaster>();
            screen=gameObject.AddComponent<CanvasGroup>();screen.alpha=0;
            Box(transform,"Black",Vector2.zero,Vector2.one).gameObject.AddComponent<Image>().color=Color.black;
            picture=Box(transform,"Film",Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
            picture.enabled=false;picture.raycastTarget=false;
            picture.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            safe=Box(transform,"Safe",Vector2.zero,Vector2.one);
            var panel=Box(safe,"Legenda",new Vector2(.115f,.075f),new Vector2(.885f,.202f));
            caption=panel.gameObject.AddComponent<CanvasGroup>();caption.alpha=0;
            DarklightHUD4Bank.ApplyPanel(panel.gameObject.AddComponent<Image>(),new Color(1,1,1,.84f));
            subtitle=Label(panel,38,"");
            subtitle.rectTransform.anchorMin=new Vector2(.035f,.06f);
            subtitle.rectTransform.anchorMax=new Vector2(.965f,.94f);
            skip=Box(safe,"Pular",new Vector2(.76f,.84f),new Vector2(.98f,.98f));
            skip.gameObject.AddComponent<Image>().color=new Color(0,0,0,.54f);
            Label(skip,24,Application.isMobilePlatform?"SEGURE PARA PULAR":"SEGURE  ESC / A");
            progress=Box(skip,"Progresso",Vector2.zero,new Vector2(1,.05f)).gameObject.AddComponent<Image>();
            progress.color=new Color32(240,195,100,255);
            progress.rectTransform.pivot=Vector2.zero;
        }
        void Update()
        {
            float dt=Time.unscaledDeltaTime;
            elapsed+=dt;
            fade=Mathf.MoveTowards(fade,ending?0:1,dt/.24f);
            if(screen)screen.alpha=fade;
            AudioListener.volume=volume*(1-fade);
            if(player && player.isPrepared && player.audioOutputMode==VideoAudioOutputMode.Direct && player.audioTrackCount>0)
                player.SetDirectAudioVolume(0,Mathf.Clamp01(game.MasterVolume*game.EffectsVolume*fade*Mathf.Clamp01((elapsed-.24f)/.25f)));
            if(ending){if(fade<=0)Restore(true);return;}
            if(area!=Screen.safeArea)
            {
                area=Screen.safeArea;
                safe.offsetMin=area.min;safe.offsetMax=area.max-new Vector2(Screen.width,Screen.height);
                subtitle.resizeTextMaxSize=Mathf.Max(14,Mathf.RoundToInt(area.height*.036f*DarklightSettings0662.Current.text));
            }
            if(!player.isPrepared){if(elapsed>12)Failed(player,"Tempo de preparação excedido");return;}
            if(!started && fade>=1)
            {
                started=true;
                picture.GetComponent<AspectRatioFitter>().aspectRatio=(float)player.width/player.height;
                player.Play();
            }
            if(!started)return;
            if(player.texture!=null){picture.texture=player.texture;picture.enabled=true;}
            double now=player.time;
            stalled=now>lastTime?0:stalled+dt;lastTime=now;
            if(stalled>6){Failed(player,"Reprodução interrompida");return;}
            ShowLine((float)now);
            var pointer=UnityEngine.InputSystem.Pointer.current;
            bool pressed=Keyboard.current?.escapeKey.isPressed==true || Gamepad.current?.buttonSouth.isPressed==true ||
                (pointer!=null && pointer.press.isPressed && RectTransformUtility.RectangleContainsScreenPoint(skip,pointer.position.ReadValue()));
            hold=pressed?hold+dt:0;
            progress.rectTransform.localScale=new Vector3(Mathf.Clamp01(hold),1,1);
            if(hold>=1)End(player);
        }
        void ShowLine(float time)
        {
            if(lines[index]==null)return;
            float start=0;
            foreach(var cue in lines[index])
            {
                if(time<cue.end)
                {
                    subtitle.text=cue.line;
                    float t=Mathf.Clamp01(Mathf.Min(time-start,cue.end-time)/.22f);
                    caption.alpha=Mathf.SmoothStep(0,1,t);
                    ((RectTransform)caption.transform).anchoredPosition=Vector2.down*(1-t)*area.height*.006f;
                    return;
                }
                start=cue.end;
            }
            caption.alpha=0;
        }
        void End(VideoPlayer source){if(!ending){record=true;ending=true;}}
        void Failed(VideoPlayer source,string message){Debug.LogWarning($"CS{index:00}: {message}");ending=true;}
        void OnDisable()=>Restore(false);
        void Restore(bool resume)
        {
            if(restored)return;
            restored=true;
            if(player){player.errorReceived-=Failed;player.loopPointReached-=End;player.Stop();}
            Time.timeScale=scale;AudioListener.volume=volume;
            if(lab){lab.Input.Mobile.ReleaseAll();lab.SetPaused(paused);}
            if(!resume)return;
            if(record)
            {
                try{string file=Marker(index);Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,"1");}
                catch(Exception e){Debug.LogWarning(e.Message);}
            }
            Destroy(gameObject);
            completed?.Invoke();
        }
    }
}
