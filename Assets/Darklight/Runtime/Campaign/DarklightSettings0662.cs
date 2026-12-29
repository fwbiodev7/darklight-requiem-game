using System;
using System.IO;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightProgress
    {
        internal static string VideoProfile => System.IO.Path.Combine(
            HasIsolatedTestStorage ? System.IO.Path.GetDirectoryName(IsolatedTestPath) : Application.persistentDataPath,
            "severance-settings-v2.json");
    }

    [Serializable]
    public sealed class DarklightSettings0662
    {
        public static DarklightSettings0662 Current { get; private set; } = new();
        public int occlusion;
        public int version=2, width=1920,height=1080,mode=1,preset=2,fps=120;
        public int lighting=2,shadows=2,particles=3,pixelFX=2;
        public int shadowStrength=100,actorLight=100,hd25=100,relief=100;
        public float renderScale=1,zoom=1,shake=1,brightness=1,fog=1,flashes=1;
        public float hud=1,text=1,map=1;
        public bool reflections=true,normals=true,atmosphere=true,shafts=true,wind=true,postFX=true,hdPixel=true;
        public bool vSync,vibration,aimAssist=true,combo=true,tips=true;
        public float master=1,music=.5f,effects=.7f,ambient=.45f,ui=.35f,enemies=1,player=1;
        public DarklightSettings0662 Copy() => (DarklightSettings0662)MemberwiseClone();
        public static int MaximumFPS
        {
            get {
                if (!DarklightMobileQuality.Active) return 120;
                double hz=Screen.currentResolution.refreshRateRatio.value;
                foreach(var r in Screen.resolutions)hz=Math.Max(hz,r.refreshRateRatio.value);
                return hz>=119?120:hz>=89?90:60;
            }
        }
        public void Preset(int value)
        {
            preset=lighting=shadows=pixelFX=Mathf.Clamp(value,0,3);
            particles=Mathf.Min(3,preset+1);
            normals=shafts=preset>=2;
            wind=reflections=atmosphere=postFX=hdPixel=preset>=1;
            fog=preset==0?.25f:preset==1?.65f:1;
            renderScale=preset==0?.65f:preset==1?.85f:1;
            shadowStrength=actorLight=hd25=relief=100;
            if(DarklightMobileQuality.Active)fps=Math.Min(MaximumFPS,new[]{30,60,90,120}[preset]);
        }
        public static DarklightSettings0662 Defaults()
        {
            var d=new DarklightSettings0662();
            if(DarklightMobileQuality.Active)d.Preset(SystemInfo.systemMemorySize<4096?0:1);
            d.width=Math.Max(640,Screen.currentResolution.width);
            d.height=Math.Max(360,Screen.currentResolution.height);
            return d;
        }
        static DarklightSettings0662 Migrate()
        {
            var s=Defaults();
            int I(string k,int n)=>PlayerPrefs.GetInt("Darklight."+k,n);
            float V(string k,float n)=>Mathf.Clamp01(PlayerPrefs.GetFloat("Darklight."+k,n));
            bool mobile=DarklightMobileQuality.Active;
            int level=mobile?I("Mobile.Profile",s.preset+1)-1:I("VisualQuality",2);
            s.Preset(level);
            s.shadows=I("ShadowQuality",s.shadows);s.shadowStrength=I("ShadowStrength",100);
            s.actorLight=I("ActorLighting",100);s.hd25=I("Hd25Effects",100);
            s.hdPixel=I("HdPixel",s.hdPixel?1:0)!=0;s.relief=I("NormalStrength",100);
            s.normals=I("NormalMaps",s.normals?1:0)!=0;s.particles=I("ParticleDensity",s.particles);
            s.fog=V("AtmosphereIntensity",.85f);s.atmosphere=I("Atmosphere",1)!=0;
            s.flashes=I("Flashes",0)==1?.25f:1;s.shake=I("Shake",1)==0?0:1;
            s.tips=I("Tips",1)!=0;s.width=I("Width",s.width);s.height=I("Height",s.height);
            s.mode=I("Fullscreen",1)==1?1:0;s.vSync=!mobile&&I("VSync",QualitySettings.vSyncCount)!=0;
            s.fps=mobile?(I("Mobile.Economy",s.preset==0?1:0)!=0?30:60):I("FrameRate",120);
            s.master=V("Master",1);s.music=V("Music",.5f);s.effects=V("Effects",.7f);s.ambient=V("Ambient",.45f);
            s.ui=V("UI",.35f);s.enemies=V("Enemies",1);s.player=V("Player",1);
            if(DarklightRemaster.CustomGraphics)s.preset=4;
            return s;
        }
        public static void Boot()
        {
            var s=Migrate();
            try {
                string path=DarklightProgress.VideoProfile;
                if(File.Exists(path)){
                    var saved=JsonUtility.FromJson<DarklightSettings0662>(File.ReadAllText(path));
                    if(saved!=null&&saved.version==2)s=saved;
                }
            }
            catch(Exception e){Debug.LogWarning("Perfil de vídeo indisponível. "+e.Message);}
            s.Validate();Current=s;s.ApplyTiming();
        }
        void Validate()
        {
            if(width<640||width>16384||height<360||height>8640){width=1280;height=720;}
            occlusion=Mathf.Clamp(occlusion,0,2);mode=Mathf.Clamp(mode,0,2);preset=Mathf.Clamp(preset,0,4);
            if(fps!=30&&fps!=60&&fps!=90&&fps!=120)fps=DarklightMobileQuality.Active?60:0;
            if(DarklightMobileQuality.Active){fps=Math.Min(fps,MaximumFPS);vSync=false;}
            lighting=Mathf.Clamp(lighting,0,3);shadows=Mathf.Clamp(shadows,0,3);
            particles=Mathf.Clamp(particles,0,3);pixelFX=Mathf.Clamp(pixelFX,0,3);
            fog=Mathf.Clamp01(fog);flashes=Mathf.Clamp01(flashes);shake=Mathf.Clamp01(shake);
            renderScale=Mathf.Clamp(renderScale,.5f,1);zoom=Mathf.Clamp(zoom,.8f,1.4f);brightness=Mathf.Clamp(brightness,.6f,1.4f);
            hud=Mathf.Clamp(hud,.8f,1.2f);map=Mathf.Clamp(map,.75f,1.25f);text=Mathf.Clamp(text,.9f,1.3f);
        }
        public void ApplyTiming()
        {
            if(DarklightMobileQuality.Active){
                DarklightMobileQuality.SetProfile(Mathf.Clamp((preset==4?lighting:preset)+1,1,3));
                DarklightMobileQuality.Configure(fps==30);
            }
            QualitySettings.vSyncCount=vSync?1:0;
            Application.targetFrameRate=fps==0?-1:fps;
        }
        public FullScreenMode Mode => mode==0?FullScreenMode.Windowed:mode==1?FullScreenMode.FullScreenWindow:FullScreenMode.ExclusiveFullScreen;
        public void Commit()
        {
            Validate();
            string path=DarklightProgress.VideoProfile;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".new",JsonUtility.ToJson(this,true));
            if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
            Current=Copy();
            ApplyTiming();
            DarklightVideo0662.Apply();
        }
    }
}
