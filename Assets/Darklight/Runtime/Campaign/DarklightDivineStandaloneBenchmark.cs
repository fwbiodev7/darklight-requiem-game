using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace Darklight
{
    // Opt-in player QA only. Frame samples include instrumentation overhead; screenshot
    // encoding, map loads and warmup are excluded. No personal save or volume changes.
    public sealed class DarklightDivineStandaloneBenchmark : MonoBehaviour
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        [Serializable] public sealed class Row
        {
            public string phase; public int chapter,cosmetic,width,height,worldWidth,worldHeight,frames,attacks,cpuSamples,gpuSamples,gcSamples,drawSamples;
            public float loadMs,seconds;
            public double frameMeanMs,p95Ms,p99Ms,fpsMean,onePercentLowFps,cpuMeanMs=-1,gpuMeanMs=-1,gcMeanBytes=-1,drawMean=-1;
            public long gcMaxBytes=-1,managedPeakBytes,unityReservedPeakBytes,driverEstimatePeakBytes;
            public int gcCollections; public bool p95Within120Fps;
        }
        [Serializable] public sealed class Receipt
        {
            public string schema="darklight-divine-066-benchmark-1",status="running",error,startedUtc,finishedUtc,version,unity,cpu,gpu,graphicsApi,os,savePath;
            public string conditions="1920x1080 window, VSync off, uncapped. Baseline cosmetic0 vs thunder2. Same six durable combat opponents; attack profiles differ by cosmetic. ABBA combats. Ten-map navigation for each cosmetic. Real guardian/storm stay active during storm row; raised player health is a QA fixture.";
            public string metricScope="Wall-clock frames include coroutine/profiler overhead. CPU/GPU FrameTiming may be unavailable: -1 and zero samples are missing data. GC recorder includes benchmark overhead. Driver memory is an estimate, not dedicated VRAM. PNG encoding excluded.";
            public bool success,frameTimingEnabled,isolated,silent,allRowsP95Within120Fps,thunderLights,thunderSecondaryMotion,thunderAudio,reducedFlashes;
            public int runtimeErrors,quality,particleDensity;public float sampleSeconds=10,warmupSeconds=3;
            public List<Row> rows=new();
        }
        Receipt receipt; string output; DarklightCampaign game; DarklightCombatLab lab;
        readonly FrameTiming[] timings=new FrameTiming[1]; readonly Stack<IEnumerator> routines=new();
        int runtimeErrors;float deadline;bool screenshots,winterOnly;
        static string Value(string[] args,string flag,string fallback=null)
        {
            int i=Array.IndexOf(args,flag);if(i<0)return fallback;
            if(i+1>=args.Length||args[i+1].StartsWith("-",StringComparison.Ordinal))throw new ArgumentException(flag+" requires a value");
            return args[i+1];
        }
        static float Seconds(string[] args,string flag,float fallback,float minimum)
        {
            string value=Value(args,flag);if(value==null)return fallback;
            if(!float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float result)||(float.IsNaN(result)||float.IsInfinity(result))||result<minimum||result>60)throw new ArgumentException("Invalid duration: "+flag);
            return result;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
#if UNITY_STANDALONE && !UNITY_EDITOR
            var args=Environment.GetCommandLineArgs();if(Array.IndexOf(args,"--darklight-divine-benchmark")<0)return;
            try
            {
                if(Array.IndexOf(args,"-darklightSilent")<0||!DarklightProgress.HasIsolatedTestStorage)throw new InvalidOperationException("Explicit -darklightSilent and --darklight-isolated-session are required");
                if(Array.IndexOf(args,"--veil-player-benchmark")>=0)throw new InvalidOperationException("Run only one benchmark at a time");
                string root=Path.GetFullPath(Value(args,"--darklight-divine-benchmark"));
                string personal=Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar);
                if(root.Equals(personal,StringComparison.OrdinalIgnoreCase)||root.StartsWith(personal+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Output must be outside personal saves");
                string output=Path.Combine(root,"divine066-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));Directory.CreateDirectory(output);
                var host=new GameObject("DivineStandaloneBenchmark");DontDestroyOnLoad(host);
                var run=host.AddComponent<DarklightDivineStandaloneBenchmark>();run.output=output;
                run.receipt=new Receipt{startedUtc=DateTime.UtcNow.ToString("O"),version=Application.version,unity=Application.unityVersion,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),os=SystemInfo.operatingSystem,isolated=true,silent=true,frameTimingEnabled=FrameTimingManager.IsFeatureEnabled(),savePath=DarklightProgress.Path,sampleSeconds=Seconds(args,"--darklight-divine-sample-seconds",10,5),warmupSeconds=Seconds(args,"--darklight-divine-warmup-seconds",3,2)};
                run.screenshots=Array.IndexOf(args,"--darklight-divine-screenshots")>=0;run.deadline=Time.realtimeSinceStartup+1800;
                run.winterOnly=Array.IndexOf(args,"--darklight-winter-benchmark")>=0;
                if(run.winterOnly)run.receipt.conditions="Winter prologue, 1920x1080 D3D11, VSync off. Real movement input along the main path; rendering and footprints active.";
                DarklightAutomation.Silent=true;AudioListener.pause=true;Application.runInBackground=true;
                Screen.SetResolution(1920,1080,FullScreenMode.Windowed);QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                Application.logMessageReceived+=run.OnLog;run.Save();
            }
            catch(Exception error){Debug.LogError("Divine benchmark refused: "+error);Application.Quit(2);}
#endif
        }
        void OnLog(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)runtimeErrors++;}
        void Save()=>File.WriteAllText(Path.Combine(output,"benchmark.json"),JsonUtility.ToJson(receipt,true));
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static void Set(object owner,string field,object value)=>owner.GetType().GetField(field,Hidden).SetValue(owner,value);
        static object Call(object owner,string method,params object[] values)=>owner.GetType().GetMethod(method,Hidden).Invoke(owner,values);
        IEnumerator Start()
        {
            if(receipt==null)yield break;routines.Push(Run());
            while(routines.Count>0)
            {
                bool moved=false;object current=null;Exception failure=null;
                try{if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Benchmark exceeded 30 minutes");moved=routines.Peek().MoveNext();if(moved)current=routines.Peek().Current;}
                catch(Exception error){failure=error;}
                if(failure!=null){Finish(failure);yield break;}
                if(!moved){(routines.Pop() as IDisposable)?.Dispose();continue;}
                if(current is IEnumerator nested){routines.Push(nested);continue;}
                yield return current;
            }
            Finish(null);
        }
        void Finish(Exception error)
        {
            while(routines.Count>0)(routines.Pop() as IDisposable)?.Dispose();
            receipt.runtimeErrors=runtimeErrors;receipt.success=error==null&&runtimeErrors==0&&receipt.rows.Count==(winterOnly?1:25);
            receipt.status=receipt.success?"completed":"failed";receipt.error=error?.ToString();receipt.finishedUtc=DateTime.UtcNow.ToString("O");
            receipt.allRowsP95Within120Fps=receipt.success;foreach(var row in receipt.rows)receipt.allRowsP95Within120Fps&=row.p95Within120Fps;
            Application.logMessageReceived-=OnLog;Save();Application.Quit(receipt.success?0:1);
        }
        IEnumerator Run()
        {
            yield return null;yield return null;
            if(DarklightCampaign.Instance==null){yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");yield return null;yield return null;}
            game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;Require(game!=null&&lab!=null,"Campaign initialization failed");
            Require(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"A graphical standalone player is required; do not use -nographics");
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return null;yield return null;
            Require(Screen.width==1920&&Screen.height==1080,"The real output surface is not 1080p");
            game.SelectSkin(0,false);
            receipt.thunderLights=DarklightThunderPresentation.LightsEnabled;receipt.thunderSecondaryMotion=DarklightThunderPresentation.SecondaryMotionEnabled;receipt.thunderAudio=DarklightThunderPresentation.AudioEnabled;receipt.reducedFlashes=game.ReducedFlashes;
            receipt.quality=DarklightRemaster.QualityLevel;receipt.particleDensity=DarklightParticleSettings.Density;Save();
            if(winterOnly)
            {
                while(game.PhaseLoading || game.Map==null || string.IsNullOrEmpty(game.LevelRootName))yield return null;
                yield return Measure(0,0,"winter");
                yield break;
            }
            // Equal map routes, cold load measured separately from steady frame statistics.
            for(int chapter=0;chapter<10;chapter++)foreach(int cosmetic in new[]{0,2})yield return Measure(chapter,cosmetic,"exploration");
            // ABBA order reduces directional cache/order bias; attack profiles remain distinct.
            foreach(int cosmetic in new[]{0,2,2,0})yield return Measure(0,cosmetic,"combat");
            yield return Measure(6,2,"guardian-storm");
        }
        IEnumerator Measure(int chapter,int cosmetic,string phase)
        {
            UnityEngine.Random.InitState(66000+chapter);float load=Time.realtimeSinceStartup;
            if(winterOnly)
            {
                game.StartWinterPrologue(false,false);
                Require(game.WinterPrologueActive,"Winter entry failed");
            }
            else
            {
                game.PreviewChapter(chapter);Set(game,"chapterCleared",true);Set(game,"encounterStarted",false);
                Require(game.TryEquipCosmetic(cosmetic),"Cosmetic unavailable: "+cosmetic);
            }
            yield return null;yield return null;
            var row=new Row{chapter=winterOnly?0:chapter+1,cosmetic=cosmetic,phase=phase,loadMs=(Time.realtimeSinceStartup-load)*1000};
            var body=lab.Player.GetComponent<Rigidbody2D>();lab.Player.GetComponent<HealthSystem>().SetMaxHealth(1000000,false);
            var route=new List<Vector2>();int next=1,direction=1;bool combat=phase=="combat";
            if(winterOnly)route.AddRange(game.WinterPrologue.MainRoute);
            else if(phase=="guardian-storm")
            {
                body.position=game.DivineSanctuaryPoint;lab.Player.transform.position=body.position;
                Call(game,"BeginDivineTrial");Require(game.DivineTrialActive,"Storm did not start");
                // Keep the real trial within its warning period for the entire sample.
                // Repeated attempts are reported as a stress stimulus, not story completion.
            }
            else if(combat)
            {
                body.position=game.Map.SafeSpawn(game.Map.Arenas[0]);lab.Player.transform.position=body.position;
                for(int i=0;i<6;i++)Call(game,"Spawn",(RequiemEnemyKind)(i%3),game.Map.SafeSpawn(body.position+new Vector2(i%3-1,i/3==0?-1:1)*1.6f),false);
                var foes=(List<DarklightEnemy>)typeof(DarklightCampaign).GetField("enemies",Hidden).GetValue(game);
                Require(foes.Count==6,"Expected six combat opponents");foreach(var foe in foes)foe.Health.SetMaxHealth(1000000,false);
            }
            else
            {
                Require(DarklightNavigation.Instance.FindPath(game.Map.Spawn,game.Map.SafeSpawn(game.Map.Relic),route)&&route.Count>1,"No navigation route for map "+chapter);
                body.position=route[0];lab.Player.transform.position=body.position;
            }
            Physics2D.SyncTransforms();
            using var gc=Counter(ProfilerCategory.Memory,"GC Allocated In Frame");using var draw=Counter(ProfilerCategory.Render,"Draw Calls Count");
            var frames=new List<double>(32768);double cpu=0,gpu=0,gcBytes=0,drawCalls=0;ulong lastTiming=0;
            float begin=Time.realtimeSinceStartup+receipt.warmupSeconds,end=begin+receipt.sampleSeconds,memoryAt=begin;
            int collections=GC.CollectionCount(0)+GC.CollectionCount(1)+GC.CollectionCount(2);
            float stormRestartAt=Time.realtimeSinceStartup+12;
            while(Time.realtimeSinceStartup<end)
            {
                if(winterOnly)
                {
                    if(Vector2.Distance(route[next],body.position)<.18f)
                    {
                        if(next==route.Count-1)direction=-1;else if(next==0)direction=1;
                        next+=direction;
                    }
                    lab.Input.Mobile.SetMove(877,(route[next]-body.position).normalized);
                }
                else if(combat && lab.Player.Model.State==CombatState.Neutral){lab.Player.Model.TriggerAttack(row.attacks%2==0?lab.Player.loadout.lights[0]:lab.Player.loadout.heavy,Vector2.up);row.attacks++;}
                else if(phase=="exploration")
                {
                    var delta=route[next]-body.position;
                    if(delta.sqrMagnitude<.09f){next+=direction;if(next>=route.Count){direction=-1;next=route.Count-2;}else if(next<0){direction=1;next=1;}}
                    else DarklightNavigation.SafeStep(body,Vector2.ClampMagnitude(delta,Time.unscaledDeltaTime*3));
                }
                else if(phase=="guardian-storm")
                {
                    // Preserve repeated, real windup/impact cycles without granting a legacy.
                    Require(game.DivineTrialActive,"Guardian/storm trial stopped during measurement");
                    if(Time.realtimeSinceStartup>=stormRestartAt){Set(game,"divineTime",0f);stormRestartAt+=12;}
                }
                FrameTimingManager.CaptureFrameTimings();yield return null;
                if(Time.realtimeSinceStartup<begin){collections=GC.CollectionCount(0)+GC.CollectionCount(1)+GC.CollectionCount(2);continue;}
                frames.Add(Time.unscaledDeltaTime*1000.0);
                if(FrameTimingManager.GetLatestTimings(1,timings)>0&&timings[0].frameStartTimestamp>lastTiming)
                {
                    lastTiming=timings[0].frameStartTimestamp;
                    if(timings[0].cpuFrameTime>0){cpu+=timings[0].cpuFrameTime;row.cpuSamples++;}
                    if(timings[0].gpuFrameTime>0){gpu+=timings[0].gpuFrameTime;row.gpuSamples++;}
                }
                if(gc.Valid&&gc.Count>0){gcBytes+=gc.LastValue;row.gcMaxBytes=Math.Max(row.gcMaxBytes,gc.LastValue);row.gcSamples++;}
                if(draw.Valid&&draw.Count>0){drawCalls+=draw.LastValue;row.drawSamples++;}
                if(Time.realtimeSinceStartup>=memoryAt)
                {
                    row.managedPeakBytes=Math.Max(row.managedPeakBytes,GC.GetTotalMemory(false));row.unityReservedPeakBytes=Math.Max(row.unityReservedPeakBytes,Profiler.GetTotalReservedMemoryLong());row.driverEstimatePeakBytes=Math.Max(row.driverEstimatePeakBytes,Profiler.GetAllocatedMemoryForGraphicsDriver());memoryAt=Time.realtimeSinceStartup+1;
                }
            }
            if(winterOnly)
            {
                lab.Input.Mobile.Release(877);
                Require(game.WinterPrologue.Footprints>1 && Vector2.Distance(route[0],body.position)>.5f,"Winter input did not produce movement and footprints");
            }
            row.gcCollections=GC.CollectionCount(0)+GC.CollectionCount(1)+GC.CollectionCount(2)-collections;
            row.width=Screen.width;row.height=Screen.height;var target=lab.WorldCamera.targetTexture;row.worldWidth=target!=null?target.width:lab.WorldCamera.pixelWidth;row.worldHeight=target!=null?target.height:lab.WorldCamera.pixelHeight;
            Require(row.width==1920&&row.height==1080,"Resolution changed during measurement");Require(frames.Count>=2,"Too few frame samples");
            frames.Sort();row.frames=frames.Count;double sum=0,slow=0;foreach(double ms in frames)sum+=ms;int worst=Math.Max(1,(int)Math.Ceiling(frames.Count*.01));for(int i=frames.Count-worst;i<frames.Count;i++)slow+=frames[i];
            row.frameMeanMs=sum/frames.Count;row.fpsMean=1000/row.frameMeanMs;row.onePercentLowFps=1000/(slow/worst);row.p95Ms=frames[(int)Math.Ceiling(frames.Count*.95)-1];row.p99Ms=frames[(int)Math.Ceiling(frames.Count*.99)-1];row.seconds=(float)(sum/1000);
            if(row.cpuSamples>0)row.cpuMeanMs=cpu/row.cpuSamples;if(row.gpuSamples>0)row.gpuMeanMs=gpu/row.gpuSamples;if(row.gcSamples>0)row.gcMeanBytes=gcBytes/row.gcSamples;if(row.drawSamples>0)row.drawMean=drawCalls/row.drawSamples;
            row.p95Within120Fps=row.p95Ms<=1000.0/120;
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))Require(!source.isPlaying,"Unexpected audio playback");
            Require(DarklightProgress.HasIsolatedTestStorage,"Save isolation was lost");receipt.rows.Add(row);Save();
            using(var raw=new StreamWriter(Path.Combine(output,"row-"+receipt.rows.Count.ToString("D2")+"-sorted-frame-ms.csv"))){raw.WriteLine("frame_ms_sorted");foreach(double ms in frames)raw.WriteLine(ms.ToString("R",CultureInfo.InvariantCulture));}
            if(screenshots){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,"row-"+receipt.rows.Count.ToString("D2")+".png"));yield return null;}
            if(phase=="guardian-storm")Call(game,"CancelDivineTrial");
        }
        static ProfilerRecorder Counter(ProfilerCategory category,string name)
        {
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            foreach(var handle in handles){var d=ProfilerRecorderHandle.GetDescription(handle);if(d.Category.Equals(category)&&d.Name==name)return ProfilerRecorder.StartNew(category,name,1);}
            return default;
        }
    }
}
