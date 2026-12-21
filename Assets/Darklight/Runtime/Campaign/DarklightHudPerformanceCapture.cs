using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
namespace Darklight
{
    // Explicit, silent, disposable Player QA. No effect in ordinary gameplay.
    public sealed class DarklightHudPerformanceCapture:MonoBehaviour
    {
        static string output;
        public static bool Active=>!string.IsNullOrEmpty(output);
        [Serializable]sealed class Sample
        {
            public string scene;public int requestedWidth,requestedHeight,width,height,frames,enemies;
            public float onePercentLow,seconds,averageFps,p95FrameMs,focusedRatio,activeGameplayRatio;public bool healthInsideScreen,mapInsideScreen,fullMapInsideScreen;
            public LivingSample living;
        }
        [Serializable] sealed class LivingSample
        {
            public int density, livingCount, livingSources;
            public int cpuTimingSamples, gpuTimingSamples, drawCallSamples, gcSamples;
            public double averageCpuFrameMs, averageGpuFrameMs, averageDrawCalls, averageGcBytesPerFrame;
        }

        [Serializable]sealed class Result
        {
            public bool success,savesPreserved,preferencesPreserved,physicalControllerTested;
            public string gpu,cpu,pipeline,exception,physicalControllerStatus,measurementConditions;
            public int idleFrames;public double idleSeconds,idleMaxLatenessSeconds;
            public int ramMB;public List<Sample> samples=new();public string[] connectedGamepads;
        }
        Result result=new();DarklightCampaign game;DarklightCombatLab lab;
        readonly Dictionary<string,byte[]> saves=new();string preferences;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--requiem-hud-performance-capture");if(i<0||i+1>=args.Length)return;
            output=args[i+1];Directory.CreateDirectory(output);DarklightAutomation.Silent=true;AudioListener.volume=0;Application.runInBackground=true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(s,m)=>{if(FindAnyObjectByType<DarklightHudPerformanceCapture>()==null)new GameObject("VerificacaoHUDDesempenho").AddComponent<DarklightHudPerformanceCapture>();};
        }
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);
        static string PrefFingerprint()
        {
            var s=new System.Text.StringBuilder();
            foreach(var k in new[]{"Darklight.Master","Darklight.Music","Darklight.Effects","Darklight.Ambient","Darklight.UI","Darklight.Enemies","Darklight.Player"})s.Append(k).Append(PlayerPrefs.HasKey(k)).Append(PlayerPrefs.GetFloat(k));
            foreach(var k in new[]{"Darklight.VisualQuality","Darklight.Flashes","Darklight.FrameRate","Darklight.Fullscreen","Darklight.Height","Darklight.Lessons","Darklight.Shake","Darklight.Skin","Darklight.Tips","Darklight.VSync","Darklight.Width"})s.Append(k).Append(PlayerPrefs.HasKey(k)).Append(PlayerPrefs.GetInt(k));
            return s.Append(PlayerPrefs.HasKey("Darklight.Bindings")).Append(PlayerPrefs.GetString("Darklight.Bindings")).ToString();
        }
        bool Inside(RectTransform r)
        {
            var p=new Vector3[4];r.GetWorldCorners(p);
            return p.All(v=>v.x>=-.5f&&v.y>=-.5f&&v.x<=Screen.width+.5f&&v.y<=Screen.height+.5f);
        }
        void CapturePortrait(string id)
        {
            var portrait=(RectTransform)lab.PixelHUD.transform.Find("HUD640x360/RetratoHUD");
            var corners=new Vector3[4];
            portrait.GetWorldCorners(corners);
            var area=new Rect(Mathf.Floor(corners[0].x)-2,Mathf.Floor(corners[0].y)-2,
                Mathf.Ceil(corners[2].x-corners[0].x)+4,Mathf.Ceil(corners[2].y-corners[0].y)+4);
            var shot=new Texture2D((int)area.width,(int)area.height,TextureFormat.RGB24,false);
            try
            {
                shot.ReadPixels(area,0,0);
                File.WriteAllBytes(Path.Combine(output,"retrato-"+id+".png"),shot.EncodeToPNG());
                File.AppendAllText(Path.Combine(output,"sprites.txt"),game.FabiusPortraitSprite().name+Environment.NewLine);
            }
            finally{Destroy(shot);}
        }
        IEnumerator ReviewHUD()
        {
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            game.PreviewChapter(0);
            yield return new WaitForSecondsRealtime(9);
            yield return new WaitForEndOfFrame();
            Capture("exploracao");
            CapturePortrait("original");
            if(!game.TryEquipCosmetic(1))throw new InvalidOperationException("Stories unavailable");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return new WaitForEndOfFrame();
            Capture("historias");
            CapturePortrait("historias");
            if(!game.TryEquipCosmetic(0))throw new InvalidOperationException("Original unavailable");
            yield return null;
            game.EnterTraining();
            yield return null;
            yield return null;
            game.SelectSkin(0,false);
            Call(game,"SetTrainingForm",0);
            Call(game,"SpawnTraining",4);
            lab.SetPaused(false);
            yield return new WaitForSecondsRealtime(2.1f);
            lab.Player.Model.Tick(.016f,new CombatInput{lightPressed=true,aim=Vector2.up},game.AttackSpeed);
            yield return new WaitForSecondsRealtime(.14f);
            yield return new WaitForEndOfFrame();
            Capture("combate");
            game.RestartLuciusDuel();
            typeof(DarklightCampaign).GetProperty("TrainingDamage").SetValue(game,false);
            yield return new WaitForSecondsRealtime(2.6f);
            yield return new WaitForEndOfFrame();
            Capture("lucius");
            Call(game,"SetTrainingForm",2);
            yield return new WaitForSecondsRealtime(2.15f);
            yield return new WaitForEndOfFrame();
            Capture("transformacao");
            yield return new WaitForSecondsRealtime(3.3f);
            yield return new WaitForEndOfFrame();
            Capture("serafim");
            File.WriteAllText(Path.Combine(output,"review.txt"),$"Active={game.Active} Form={game.PresentedForm} Boss={game.CurrentBoss!=null} Errors={result.exception}");
            Application.Quit(string.IsNullOrEmpty(result.exception)?0:2);
        }
        void Capture(string name)
        {
            var t=ScreenCapture.CaptureScreenshotAsTexture();
            try{if(t.width!=Screen.width||t.height!=Screen.height)throw new InvalidOperationException("Screenshot resolution mismatch");File.WriteAllBytes(Path.Combine(output,name+".png"),t.EncodeToPNG());}
            finally{Destroy(t);}
        }
        IEnumerator Start()
        {
            preferences=PrefFingerprint();if(Directory.Exists(Application.persistentDataPath))foreach(var p in Directory.GetFiles(Application.persistentDataPath,"*.json*",SearchOption.AllDirectories))saves[p]=File.ReadAllBytes(p);
            result.gpu=SystemInfo.graphicsDeviceName;result.cpu=SystemInfo.processorType;result.ramMB=SystemInfo.systemMemorySize;result.pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.GetType().Name??"BuiltIn";
            result.connectedGamepads=Gamepad.all.Select(p=>p.description.product+" / "+p.description.interfaceName).ToArray();result.physicalControllerStatus="Device inventory only; no human/physical button evaluation performed";
            Application.logMessageReceived+=OnLog;
            while(!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;yield return new WaitForSecondsRealtime(.8f);
            game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;
            File.WriteAllText(Path.Combine(output,"ready.txt"),"Player ready; activate the actual window, then create run.request");
            while(!File.Exists(Path.Combine(output,"run.request")))yield return null;
            if(Environment.GetCommandLineArgs().Contains("--requiem-hud-review") && DarklightProgress.HasIsolatedTestStorage)
            {
                yield return ReviewHUD();
                yield break;
            }
            var args=Environment.GetCommandLineArgs();
            if (args.Contains("--requiem-surface-review"))
            {
                bool living=args.Contains("--requiem-living-review");
                if(living && (!DarklightProgress.HasIsolatedTestStorage || !args.Contains("--darklight-isolated-session")))
                {
                    result.exception="Living review requires --darklight-isolated-session.";
                    File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(result,true));
                    Application.Quit(2);
                    yield break;
                }
                if(DarklightProgress.HasIsolatedTestStorage)
                {
                    yield return ReviewSurface(living);
                    yield break;
                }
            }
            var root=lab.PixelHUD.transform.Find("HUD640x360");
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;game.GetComponent<DarklightRemaster>().SetQuality(3,false);
            result.measurementConditions="Standalone Windows Player, preset 3, VSync off, 120 FPS cap, real framebuffer, 5 seconds per sample after 6.3 second warmup; screenshot encoding excluded; automatic gameplay, not human evaluation";
            foreach(var size in new[]{new Vector2Int(1024,768),new Vector2Int(1280,720),new Vector2Int(1600,900),new Vector2Int(1920,1080)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
                for(int scenario=0;scenario<3;scenario++)
                {
                    if(game.Training)game.ExitTraining();
                    if(scenario<2){game.PreviewChapter(scenario==0?0:7);lab.SetPaused(true);}
                    else
                    {
                        game.EnterTraining();yield return null;yield return null;game.SelectSkin(1,false);Call(game,"SetTrainingForm",0);Call(game,"SpawnTraining",4);
                        lab.Player.ResetModel();game.Weapons.Request(3);game.Weapons.BeforeTick(.01f,true);lab.SetPaused(false);
                    }
                    yield return new WaitForSecondsRealtime(6.3f);
                    var sample=new Sample{scene=scenario==0?"exploration-dark":scenario==1?"exploration-bright":"motorcycle-combat-three-AI",requestedWidth=size.x,requestedHeight=size.y,width=Screen.width,height=Screen.height,enemies=game.MapEnemies.Count};
                    sample.healthInsideScreen=Inside((RectTransform)root.Find("VidaMoldura"));var mini=(RectTransform)root.Find("Minimapa");sample.mapInsideScreen=scenario==2||Inside(mini);
                    var frameTimes=new List<float>();float start=Time.realtimeSinceStartup,previous=start,nextAttack=0;int focused=0,playing=0;
                    while(Time.realtimeSinceStartup-start<5)
                    {
                        if(scenario==2&&Time.realtimeSinceStartup>=nextAttack)
                        {
                            nextAttack=Time.realtimeSinceStartup+.85f;var fighter=lab.Player;var input=new CombatInput{lightPressed=sample.frames%3!=0,weaponSpecialPressed=sample.frames%3==0,aim=Vector2.up};
                            game.AbyssRider.BeforeCombat(.01f,ref input);fighter.Model.Tick(.01f,input,game.AbyssRider.AttackClockSpeed(game.AttackSpeed));game.AbyssRider.AfterCombat();
                        }
                        yield return new WaitForEndOfFrame();float now=Time.realtimeSinceStartup;frameTimes.Add((now-previous)*1000);previous=now;sample.frames++;if(Application.isFocused)focused++;if(game.Active&&(scenario<2||!lab.Paused))playing++;
                    }
                    sample.seconds=Time.realtimeSinceStartup-start;sample.averageFps=sample.frames/sample.seconds;frameTimes.Sort();sample.p95FrameMs=frameTimes[Mathf.Min(frameTimes.Count-1,Mathf.CeilToInt(frameTimes.Count*.95f)-1)];
                    int slowCount=Mathf.Max(1,Mathf.CeilToInt(frameTimes.Count*.01f));float slowSum=0;for(int k=frameTimes.Count-slowCount;k<frameTimes.Count;k++)slowSum+=frameTimes[k];
                    sample.onePercentLow=slowSum>0?1000f*slowCount/slowSum:0;
                    sample.focusedRatio=focused/(float)sample.frames;sample.activeGameplayRatio=playing/(float)sample.frames;
                    Capture(size.x+"x"+size.y+"-"+sample.scene);
                    sample.fullMapInsideScreen=true;
                    if(scenario<2&&game.Atlas.TryOpen())
                    {
                        yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                        sample.fullMapInsideScreen=Inside((RectTransform)root.Find("Menus/MapaDaFase"));Capture(size.x+"x"+size.y+"-"+sample.scene+"-map");game.Atlas.CloseMap();
                    }
                    result.samples.Add(sample);File.WriteAllText(Path.Combine(output,"progress.json"),JsonUtility.ToJson(result,true));
                }
            }
            result.savesPreserved=saves.All(p=>File.Exists(p.Key)&&File.ReadAllBytes(p.Key).SequenceEqual(p.Value));result.preferencesPreserved=preferences==PrefFingerprint();
            result.success=result.samples.Count==12&&result.samples.All(s=>s.width==s.requestedWidth&&s.height==s.requestedHeight&&s.frames>0&&s.healthInsideScreen&&s.mapInsideScreen&&s.fullMapInsideScreen&&s.activeGameplayRatio>.99f)&&result.savesPreserved&&result.preferencesPreserved&&string.IsNullOrEmpty(result.exception);
            File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(result,true));Application.Quit(result.success?0:2);
        }
        IEnumerator ReviewSurface(bool living)
        {
            int? previousDensity=living?DarklightParticleSettings.ReviewDensity:null;
            bool previousLegacy=DarklightAtmosphereController.CompareLegacy;
            try
            {
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=120;
                game.GetComponent<DarklightRemaster>().SetQuality(3,false);
                Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
                if(living)
                {
                    DarklightAtmosphereController.CompareLegacy=false;
                    DarklightParticleSettings.ReviewDensity=0;
                }
                game.PreviewChapter(0);
                yield return new WaitForSecondsRealtime(9);
                result.measurementConditions=living
                    ?"Rua das Cinzas, 1080p, preset 3, VSync off, 120 FPS cap, densities 0-3, 8 real seconds each. Screenshot encoding excluded. Zero metric samples indicates unavailable profiler data."
                    :"Rua das Cinzas, 1080p, preset 3, 120 FPS cap, ABBA, 8 seconds each";
                if(living)
                    File.WriteAllText(Path.Combine(output,"surface.txt"),"");
                for (int run=0;run<4;run++)
                {
                    bool legacy=run==0 || run==3;
                    if(living) DarklightParticleSettings.ReviewDensity=run;
                    else DarklightAtmosphereController.CompareLegacy=legacy;
                    yield return new WaitForSecondsRealtime(2);
                    yield return new WaitForEndOfFrame();
                    var sample=new Sample{scene=(legacy?"antes":"depois")+run,width=Screen.width,height=Screen.height};
                    float strength=Shader.GetGlobalFloat("_DLSurfaceLevel");
                    File.AppendAllText(Path.Combine(output,"surface.txt"),sample.scene+" "+strength+" "+game.Progress.chapter+"\n");
                    Capture(sample.scene);
                    if(living)
                    {
                        var atmosphere=DarklightAtmosphereController.Current;
                        sample.living=new LivingSample
                        {
                            density=DarklightParticleSettings.Density,
                            livingCount=atmosphere?.LivingCount??0,
                            livingSources=atmosphere?.LivingSources??0
                        };
                        if(run==3) File.Copy(Path.Combine(output,"antes3.png"),Path.Combine(output,"alta-com-hud.png"),true);
                    }
                    yield return new WaitForSecondsRealtime(1);
                    yield return MeasureSurface(sample);
                    result.samples.Add(sample);
                    if(game.Progress.chapter!=0 || (strength>0)==(!living&&legacy) || (living&&sample.living.density!=run))
                        result.exception+="Surface state mismatch\n";
                }

                DarklightAtmosphereController.CompareLegacy=false;
                yield return new WaitForSecondsRealtime(.6f);
                yield return new WaitForEndOfFrame();
                yield return RecordSurface(living);
            }
            finally
            {
                DarklightAtmosphereController.CompareLegacy=previousLegacy;
                if(living) DarklightParticleSettings.ReviewDensity=previousDensity;
            }

            result.savesPreserved=saves.All(p=>File.Exists(p.Key)&&File.ReadAllBytes(p.Key).SequenceEqual(p.Value));
            result.preferencesPreserved=preferences==PrefFingerprint();
            result.success=result.samples.Count==4&&result.samples.All(s=>s.width==1920&&s.height==1080)
                &&result.savesPreserved&&result.preferencesPreserved&&string.IsNullOrEmpty(result.exception);
            File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(result,true));
            Application.Quit(result.success?0:2);
        }

        static ProfilerRecorder StartCounter(ProfilerCategory category,string name)
        {
            var handles=new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach(var handle in handles)
            {
                var description=ProfilerRecorderHandle.GetDescription(handle);
                if(description.Category.Equals(category)&&description.Name==name)
                    return ProfilerRecorder.StartNew(category,name,2048);
            }
            return default;
        }

        IEnumerator MeasureSurface(Sample sample)
        {
            bool living=sample.living!=null;
            using var drawCalls=living?StartCounter(ProfilerCategory.Render,"Draw Calls Count"):default;
            using var gc=living?StartCounter(ProfilerCategory.Memory,"GC Allocated In Frame"):default;
            var timing=living?new FrameTiming[1]:null;
            var endOfFrame=new WaitForEndOfFrame();
            var times=new List<float>(1300);
            ulong lastTiming=0;
            File.WriteAllText(Path.Combine(output,"interval.txt"),sample.scene);
            double start=Time.realtimeSinceStartupAsDouble,previous=start;
            while(previous-start<8)
            {
                if(living) FrameTimingManager.CaptureFrameTimings();
                yield return endOfFrame;
                double now=Time.realtimeSinceStartupAsDouble;
                times.Add((float)((now-previous)*1000));
                previous=now;
                if(living && times.Count>4)
                {
                    var metrics=sample.living;
                    if(drawCalls.Valid&&drawCalls.Count>0)
                    {
                        metrics.averageDrawCalls+=drawCalls.LastValue;
                        metrics.drawCallSamples++;
                    }
                    if(gc.Valid&&gc.Count>0)
                    {
                        metrics.averageGcBytesPerFrame+=gc.LastValue;
                        metrics.gcSamples++;
                    }
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].frameStartTimestamp>lastTiming)
                    {
                        lastTiming=timing[0].frameStartTimestamp;
                        if(timing[0].cpuFrameTime>0)
                        {
                            metrics.averageCpuFrameMs+=timing[0].cpuFrameTime;
                            metrics.cpuTimingSamples++;
                        }
                        if(timing[0].gpuFrameTime>0)
                        {
                            metrics.averageGpuFrameMs+=timing[0].gpuFrameTime;
                            metrics.gpuTimingSamples++;
                        }
                    }
                }
            }
            File.WriteAllText(Path.Combine(output,"interval.txt"),"idle");
            if(living)
            {
                var metrics=sample.living;
                if(metrics.cpuTimingSamples>0) metrics.averageCpuFrameMs/=metrics.cpuTimingSamples;
                if(metrics.gpuTimingSamples>0) metrics.averageGpuFrameMs/=metrics.gpuTimingSamples;
                if(metrics.drawCallSamples>0) metrics.averageDrawCalls/=metrics.drawCallSamples;
                if(metrics.gcSamples>0) metrics.averageGcBytesPerFrame/=metrics.gcSamples;
            }
            sample.seconds=(float)(previous-start);
            sample.frames=times.Count;
            sample.averageFps=times.Count/sample.seconds;
            times.Sort();
            sample.p95FrameMs=times[Mathf.CeilToInt(times.Count*.95f)-1];
            int slowCount=Mathf.Max(1,Mathf.CeilToInt(times.Count*.01f));
            float slowSum=0;
            for(int k=times.Count-slowCount;k<times.Count;k++) slowSum+=times[k];
            sample.onePercentLow=1000*slowCount/slowSum;
        }

        IEnumerator RecordSurface(bool living)
        {
            // The HUD canvas also displays the world. Read its input directly.
            var source=lab.WorldCamera.targetTexture;
            File.WriteAllText(Path.Combine(output,"camera.txt"),lab.WorldCamera.transform.position.ToString("F4")+" "+lab.WorldCamera.orthographicSize);
            var full=RenderTexture.GetTemporary(1920,1080,0,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            Keyboard keyboard=null;
            Gamepad pad=null;
            int savedRate=Time.captureFramerate;
            try
            {
                if(living)
                {
                    Time.captureFramerate=0;
                    yield return CaptureIdle(source,full,pixels);
                }
                keyboard=InputSystem.AddDevice<Keyboard>();
                pad=InputSystem.AddDevice<Gamepad>();
                Time.captureFramerate=24;
                using(var positions=new StreamWriter(Path.Combine(output,"motion.csv")))
                for(int i=0;i<192;i++)
                {
                    ReadWorld(source,full,pixels);
                    if(i==0) File.WriteAllBytes(Path.Combine(output,"sem-hud.png"),pixels.EncodeToPNG());
                    File.WriteAllBytes(Path.Combine(output,"frame"+i.ToString("D3")+".jpg"),pixels.EncodeToJPG(96));
                    positions.WriteLine(i+";"+lab.Player.transform.position.ToString("F3"));
                    var key=i<16?Key.D:i<50?Key.A:i<72?Key.D:i<97?Key.S:i<122?Key.W:Key.None;
                    InputSystem.QueueStateEvent(keyboard,key==Key.None?new UnityEngine.InputSystem.LowLevel.KeyboardState():new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                    if(i>=123)
                    {
                        var state=new UnityEngine.InputSystem.LowLevel.GamepadState();
                        if(i==125||i==141||i==162) state=state.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.West);
                        InputSystem.QueueStateEvent(pad,state);
                    }
                    yield return new WaitForEndOfFrame();
                }
            }
            finally
            {
                if(pad!=null) InputSystem.RemoveDevice(pad);
                Time.captureFramerate=savedRate;
                if(keyboard!=null) InputSystem.RemoveDevice(keyboard);
                RenderTexture.ReleaseTemporary(full);
                Destroy(pixels);
            }
        }

        static void ReadWorld(RenderTexture source,RenderTexture full,Texture2D pixels)
        {
            var previous=RenderTexture.active;
            try
            {
                Graphics.Blit(source,full);
                RenderTexture.active=full;
                pixels.ReadPixels(new Rect(0,0,pixels.width,pixels.height),0,0,false);
            }
            finally{RenderTexture.active=previous;}
        }

        IEnumerator CaptureIdle(RenderTexture source,RenderTexture full,Texture2D pixels)
        {
            const int fps=24, seconds=15;
            const double interval=1.0/fps;
            var endOfFrame=new WaitForEndOfFrame();
            using var timestamps=new StreamWriter(Path.Combine(output,"idle-timing.csv"));
            timestamps.WriteLine("frame,elapsed_seconds");
            double start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<fps*seconds;i++)
            {
                double due=i*interval;
                double elapsed=Time.realtimeSinceStartupAsDouble-start;
                while(elapsed<due)
                {
                    yield return endOfFrame;
                    elapsed=Time.realtimeSinceStartupAsDouble-start;
                }
                ReadWorld(source,full,pixels);
                File.WriteAllBytes(Path.Combine(output,$"idle{i:D3}.jpg"),pixels.EncodeToJPG(96));
                timestamps.WriteLine(FormattableString.Invariant($"{i},{elapsed:F6}"));
                result.idleFrames++;
                result.idleMaxLatenessSeconds=Math.Max(result.idleMaxLatenessSeconds,elapsed-due);
                yield return endOfFrame;
            }
            while(Time.realtimeSinceStartupAsDouble-start<seconds) yield return endOfFrame;
            result.idleSeconds=Time.realtimeSinceStartupAsDouble-start;
            if(result.idleMaxLatenessSeconds>=interval)
                result.exception+="Idle capture missed at least one 24 FPS deadline\n";
        }

        void OnLog(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)result.exception=(result.exception??"")+message+"\n";}
    }
}
