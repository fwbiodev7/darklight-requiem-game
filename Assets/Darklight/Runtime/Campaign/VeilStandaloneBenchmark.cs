using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Darklight
{
    // Explicit player-only QA. Normal player startup never creates this component.
    public sealed class VeilStandaloneBenchmark : MonoBehaviour
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        [Serializable] public sealed class Sample
        {
            public int map, frames, attacks, cpuSamples, gpuSamples;
            public string phase;
            public double fpsMean, fpsOnePercentLow, frameMeanMs, frameP95Ms, cpuMeanMs=-1, gpuMeanMs=-1;
            public long processRamPeakBytes=-1, unityReservedPeakBytes, graphicsDriverEstimatePeakBytes;
        }
        [Serializable] public sealed class Receipt
        {
            public string schema="veil-player-benchmark-1", status="running", error, startedUtc, completedUtc;
            public string unity, gpu, cpu, graphicsApi, revision, environment="Windows standalone 1920x1080";
            public string vramScope="Unity driver estimate in rows. Dedicated process GPU memory sampled externally through Windows PDH when available.";
            public string stimulus="Same as Editor probe. Six real enemies with raised health, alternating light and heavy attacks. Exploration follows real navigation.";
            public int width, height, quality, density, vSync, targetFrameRate, runtimeErrors, seed=65025;
            public float sampleSeconds, warmupSeconds;
            public bool success, silent, isolatedSave, frameTimingEnabled;
            public List<Sample> rows=new List<Sample>();
        }
        Receipt report; string output; float timeoutAt; int runtimeErrors;
        DarklightCampaign game; DarklightCombatLab lab;
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly Stack<IEnumerator> routines=new Stack<IEnumerator>();
        static string Argument(string[] args,string name,string fallback=null)
        {
            int i=Array.IndexOf(args,name);
            if(i<0)return fallback;
            if(i+1>=args.Length || args[i+1].StartsWith("--",StringComparison.Ordinal))throw new ArgumentException(name+" requires a value");
            return args[i+1];
        }
        static float Seconds(string[] args,string name,float fallback,float min)
        {
            string value=Argument(args,name);
            if(value==null)return fallback;
            if(!float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds)||float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<min||seconds>120)throw new ArgumentException(name+" is outside its supported range");
            return seconds;
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"--veil-player-benchmark")<0)return;
            try
            {
                if(Array.IndexOf(args,"-darklightSilent")<0 || Array.IndexOf(args,"--darklight-isolated-session")<0 || !DarklightProgress.HasIsolatedTestStorage)throw new InvalidOperationException("Benchmark requires explicit silence and isolated storage");
                DarklightAutomation.Silent=true; AudioListener.pause=true;
                string path=Path.GetFullPath(Argument(args,"--veil-player-benchmark"));
                string real=Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar);
                if(path.Equals(real,StringComparison.OrdinalIgnoreCase)||path.StartsWith(real+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Use an output outside personal saves");
                Directory.CreateDirectory(path);
                if(File.Exists(Path.Combine(path,"benchmark.json")))throw new IOException("Benchmark evidence already exists");
                var host=new GameObject("VeilStandaloneBenchmark");DontDestroyOnLoad(host);
                var probe=host.AddComponent<VeilStandaloneBenchmark>();probe.output=path;
                probe.report=new Receipt {unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,cpu=SystemInfo.processorType,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),startedUtc=DateTime.UtcNow.ToString("O"),revision=Argument(args,"--veil-revision","unlabelled"),sampleSeconds=Seconds(args,"--veil-sample-seconds",30,10),warmupSeconds=Seconds(args,"--veil-warmup-seconds",5,2),silent=true,isolatedSave=true,frameTimingEnabled=FrameTimingManager.IsFeatureEnabled()};
                probe.timeoutAt=Time.realtimeSinceStartup+5400;
                Application.runInBackground=true;Application.logMessageReceived+=probe.OnLog;
                QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
                probe.Save();
            }
            catch(Exception e){Debug.LogError("Standalone benchmark refused: "+e);Application.Quit(2);}
        }
#endif
        void OnLog(string condition,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)runtimeErrors++;}
        void Save(){if(report!=null&&output!=null)File.WriteAllText(Path.Combine(output,"benchmark.json"),JsonUtility.ToJson(report,true));}
        void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        IEnumerator Start()
        {
            if(report==null)yield break;
            routines.Push(Run());
            while(routines.Count>0)
            {
                object current=null;bool moved=false;Exception failure=null;
                try
                {
                    if(Time.realtimeSinceStartup>timeoutAt)throw new TimeoutException("Standalone benchmark exceeded 90 minutes");
                    moved=routines.Peek().MoveNext();if(moved)current=routines.Peek().Current;
                }
                catch(Exception e){failure=e;}
                if(failure!=null){Finish(failure);yield break;}
                if(!moved){routines.Pop();continue;}
                if(current is IEnumerator nested){routines.Push(nested);continue;}
                yield return current;
            }
            Finish(null);
        }
        void Finish(Exception error)
        {
            report.runtimeErrors=runtimeErrors;report.success=error==null&&report.rows.Count==20&&runtimeErrors==0;
            report.status=report.success?"completed":"failed";report.error=error?.ToString();report.completedUtc=DateTime.UtcNow.ToString("O");
            Application.logMessageReceived-=OnLog;Save();Application.Quit(report.success?0:1);
        }
        static void Set(object owner,string field,object value)=>owner.GetType().GetField(field,Hidden).SetValue(owner,value);
        IEnumerator Run()
        {
            yield return null;yield return null;
            if(DarklightCampaign.Instance==null){yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");yield return null;yield return null;}
            game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;
            Require(game!=null&&lab!=null,"Campaign failed to initialize");Require(DarklightProgress.HasIsolatedTestStorage&&DarklightAutomation.Silent,"Isolation or silence lost");
            game.SelectSkin(0,false);
            // Run after display defaults and map creation to avoid a monitor refresh-rate cap.
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;yield return null;
            report.width=Screen.width;report.height=Screen.height;
            Require(report.width==1920&&report.height==1080,"Player resolution is not 1920x1080");
            Require(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"A graphical device is required");
            report.quality=QualitySettings.GetQualityLevel();report.density=DarklightParticleSettings.Density;report.vSync=QualitySettings.vSyncCount;report.targetFrameRate=Application.targetFrameRate;Save();
            for(int map=0;map<10;map++)foreach(bool combat in new[]{false,true})
            {
                UnityEngine.Random.InitState(report.seed+map);
                game.PreviewChapter(map);Set(game,"chapterCleared",true);Set(game,"encounterStarted",false);yield return null;yield return null;
                var body=lab.Player.GetComponent<Rigidbody2D>();lab.Player.GetComponent<HealthSystem>().SetMaxHealth(1000000,false);
                var route=new List<Vector2>();int next=1,direction=1;
                if(combat)
                {
                    var center=game.Map.SafeSpawn(game.Map.Arenas[0]);body.position=center;lab.Player.transform.position=center;
                    var spawn=typeof(DarklightCampaign).GetMethod("Spawn",Hidden);
                    for(int i=0;i<6;i++)spawn.Invoke(game,new object[]{(RequiemEnemyKind)(i%3),game.Map.SafeSpawn(center+new Vector2(i%3-1,i/3==0?-1:1)*1.6f),false});
                    var enemies=(List<DarklightEnemy>)typeof(DarklightCampaign).GetField("enemies",Hidden).GetValue(game);Require(enemies.Count==6,"Expected six opponents");
                    foreach(var enemy in enemies)enemy.GetComponent<HealthSystem>().SetMaxHealth(1000000,false);
                    Set(game,"encounterStarted",true);
                }
                else
                {
                    Require(DarklightNavigation.Instance.FindPath(game.Map.Spawn,game.Map.SafeSpawn(game.Map.Ally),route)&&route.Count>1,"No exploration route map "+(map+1));
                    body.position=route[0];lab.Player.transform.position=route[0];
                }
                Physics2D.SyncTransforms();
                var frames=new List<double>(16384);var row=new Sample {map=map+1,phase=combat?"combat":"exploration"};
                double cpu=0,gpu=0;ulong last=0;float begin=Time.realtimeSinceStartup+report.warmupSeconds,end=begin+report.sampleSeconds,memoryAt=begin;
                while(Time.realtimeSinceStartup<end)
                {
                    if(combat){if(lab.Player.Model.State==CombatState.Neutral){var attack=row.attacks%2==0?lab.Player.loadout.lights[0]:lab.Player.loadout.heavy;lab.Player.Model.TriggerAttack(attack,Vector2.up);row.attacks++;}}
                    else
                    {
                        var delta=route[next]-body.position;
                        if(delta.sqrMagnitude<.09f){next+=direction;if(next>=route.Count){direction=-1;next=route.Count-2;}else if(next<0){direction=1;next=1;}}
                        else DarklightNavigation.SafeStep(body,Vector2.ClampMagnitude(delta,Time.unscaledDeltaTime*3));
                    }
                    FrameTimingManager.CaptureFrameTimings();yield return null;
                    if(Time.realtimeSinceStartup<begin)continue;
                    frames.Add(Time.unscaledDeltaTime*1000.0);
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].frameStartTimestamp!=last)
                    {
                        last=timing[0].frameStartTimestamp;
                        if(timing[0].cpuFrameTime>0){cpu+=timing[0].cpuFrameTime;row.cpuSamples++;}
                        if(timing[0].gpuFrameTime>0){gpu+=timing[0].gpuFrameTime;row.gpuSamples++;}
                    }
                    if(Time.realtimeSinceStartup>=memoryAt)
                    {
                        row.processRamPeakBytes=Math.Max(row.processRamPeakBytes,WorkingSet());row.unityReservedPeakBytes=Math.Max(row.unityReservedPeakBytes,Profiler.GetTotalReservedMemoryLong());row.graphicsDriverEstimatePeakBytes=Math.Max(row.graphicsDriverEstimatePeakBytes,Profiler.GetAllocatedMemoryForGraphicsDriver());memoryAt=Time.realtimeSinceStartup+1;
                    }
                }
                foreach(var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))Require(!source.isPlaying,"An audio source started playback");
                Require(frames.Count>100,"Too few frames");frames.Sort();row.frames=frames.Count;
                double sum=0,slow=0;foreach(double f in frames)sum+=f;int count=Math.Max(1,(int)Math.Ceiling(frames.Count*.01));for(int i=frames.Count-count;i<frames.Count;i++)slow+=frames[i];
                row.frameMeanMs=sum/frames.Count;row.fpsMean=1000/row.frameMeanMs;row.fpsOnePercentLow=1000/(slow/count);row.frameP95Ms=frames[(int)Math.Ceiling(frames.Count*.95)-1];row.cpuMeanMs=row.cpuSamples>0?cpu/row.cpuSamples:-1;row.gpuMeanMs=row.gpuSamples>0?gpu/row.gpuSamples:-1;
                report.rows.Add(row);Save();
            }
        }
        [StructLayout(LayoutKind.Sequential)] struct MemoryCounters
        {
            public uint cb,pageFaults;public UIntPtr peakWorkingSet,workingSet,peakPaged,paged,peakNonPaged,nonPaged,pagefile,peakPagefile;
        }
        [DllImport("psapi.dll",SetLastError=true)] static extern bool GetProcessMemoryInfo(IntPtr process,ref MemoryCounters counters,uint size);
        static long WorkingSet()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            using(var process=Process.GetCurrentProcess())
            { var info=new MemoryCounters {cb=(uint)Marshal.SizeOf<MemoryCounters>()}; if(GetProcessMemoryInfo(process.Handle,ref info,info.cb))return checked((long)info.workingSet.ToUInt64()); }
#endif
            return -1;
        }
    }
}
