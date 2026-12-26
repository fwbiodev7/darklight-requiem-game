#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Darklight.Tests
{
    // Opt-in graphical Editor benchmark. Copy this identical fixture to both revisions.
    public sealed class Veil065BenchmarkTests
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        const int EnemyCount=6;
        [Serializable] public sealed class Row
        {
            public int map, frames, cpuSamples, gpuSamples, enemies, attacks;
            public string phase;
            public double fpsMean, fpsOnePercentLow, frameMeanMs, frameP95Ms, cpuMeanMs, gpuMeanMs;
            public long processRamPeakBytes, unityReservedPeakBytes, graphicsDriverEstimatePeakBytes;
        }
        [Serializable] public sealed class Report
        {
            public string schema="veil065-benchmark-1", revision, fixtureSha256, unity, graphicsApi, gpu, cpu, utc;
            public string environment="Editor PlayMode offscreen HUD composite 1920x1080", ramScope="Unity Editor process working set", vramScope="Unity graphics driver allocation estimate, not physical or process VRAM";
            public string stimulus="Exploration uses real navigation and SafeStep. Combat uses six real enemies and neutral-state TriggerAttack, alternating authored light and heavy. Test health is increased.";
            public int width,height,quality,vSync,targetFrameRate,processorCount,systemRamMb,gpuMemoryMb,particleDensity,antiAliasing,textureMipmapLimit,cosmeticSkin,seed=65025;
            public float sampleSeconds,warmupSeconds,fixedDeltaTime;
            public bool silent,isolatedSave;
            public List<Row> rows=new List<Row>();
        }
        DarklightCampaign game;DarklightCombatLab lab;IDisposable storage;string output,session,previousSession;
        bool oldSilent,oldPause;int oldTarget,oldVsync;float oldScale;UnityEngine.Random.State oldRandom;
        Report report;Process process;readonly FrameTiming[] timing=new FrameTiming[1];
        static float Duration(string name,float fallback,float minimum)
        {
            var text=Environment.GetEnvironmentVariable(name);
            if(string.IsNullOrEmpty(text))return fallback;
            Assert.That(float.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var value),Is.True,name);
            Assert.That(value,Is.InRange(minimum,120f),name);return value;
        }
        static void Set(object owner,string field,object value)=>owner.GetType().GetField(field,Hidden).SetValue(owner,value);
        [UnitySetUp] public IEnumerator Load()
        {
            output=Environment.GetEnvironmentVariable("VEIL065_BENCHMARK_OUTPUT");
            if(string.IsNullOrEmpty(output))Assert.Ignore("Opt-in benchmark requires VEIL065_BENCHMARK_OUTPUT. Use Veil065-RunBenchmark.ps1.");
            Directory.CreateDirectory(output);
            oldSilent=DarklightAutomation.Silent;oldPause=AudioListener.pause;oldTarget=Application.targetFrameRate;oldVsync=QualitySettings.vSyncCount;oldScale=Time.timeScale;oldRandom=UnityEngine.Random.state;
            DarklightAutomation.Silent=true;AudioListener.pause=true;Time.timeScale=1;
            previousSession=SessionState.GetString("Darklight.Tests.Output","");SessionState.SetString("Darklight.Tests.Output",output);
            session=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/veil065-benchmark",Guid.NewGuid().ToString("N")));
            storage=DarklightProgress.IsolateStorageForTests(Path.Combine(session,"campaign.json"));
            Assert.That(DarklightAutomation.ProtectSaves&&DarklightProgress.HasIsolatedTestStorage,Is.True);
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");yield return null;yield return null;
            game=DarklightCampaign.Instance;lab=DarklightCombatLab.Instance;Assert.That(game,Is.Not.Null);Assert.That(lab,Is.Not.Null);game.SelectSkin(0,false);
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            // Headless Game View is 640x480 regardless of -screen-width. Render the
            // complete world viewport and HUD into a fixed target on every measured frame.
            outputTexture=new RenderTexture(1920,1080,24){antiAliasing=1};
            Assert.That(outputTexture.Create());
            outputCamera=new GameObject("VeilBenchmarkOutput").AddComponent<Camera>();
            outputCamera.orthographic=true;outputCamera.orthographicSize=5;
            outputCamera.transform.position=new Vector3(0,0,-10);
            outputCamera.depth=100;outputCamera.cullingMask=1<<30;
            outputCamera.targetTexture=outputTexture;
            var canvas=lab.PixelHUD.canvas;
            foreach(var child in canvas.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=outputCamera;
            canvas.planeDistance=1;lab.PixelHUD.scaler.scaleFactor=3;canvas.scaleFactor=3;
            Canvas.ForceUpdateCanvases();yield return null;
            Assert.That(outputCamera.pixelWidth,Is.EqualTo(1920));
            Assert.That(outputCamera.pixelHeight,Is.EqualTo(1080));
            Assert.That(SystemInfo.graphicsDeviceType,Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            process=Process.GetCurrentProcess();
            report=new Report {revision=Environment.GetEnvironmentVariable("VEIL065_BENCHMARK_REVISION"),fixtureSha256=Environment.GetEnvironmentVariable("VEIL065_BENCHMARK_FIXTURE_SHA256"),unity=Application.unityVersion,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),gpu=SystemInfo.graphicsDeviceName,cpu=SystemInfo.processorType,utc=DateTime.UtcNow.ToString("O"),width=outputCamera.pixelWidth,height=outputCamera.pixelHeight,quality=QualitySettings.GetQualityLevel(),particleDensity=DarklightParticleSettings.Density,antiAliasing=QualitySettings.antiAliasing,textureMipmapLimit=QualitySettings.globalTextureMipmapLimit,cosmeticSkin=game.EquippedCosmetic,vSync=QualitySettings.vSyncCount,targetFrameRate=Application.targetFrameRate,processorCount=SystemInfo.processorCount,systemRamMb=SystemInfo.systemMemorySize,gpuMemoryMb=SystemInfo.graphicsMemorySize,sampleSeconds=Duration("VEIL065_BENCHMARK_SECONDS",30,10),warmupSeconds=Duration("VEIL065_BENCHMARK_WARMUP",5,2),fixedDeltaTime=Time.fixedDeltaTime,silent=true,isolatedSave=true};
            Save();
        }
        void Save(){if(report!=null)File.WriteAllText(Path.Combine(output,"benchmark.json"),JsonUtility.ToJson(report,true));}
        RenderTexture outputTexture;
        Camera outputCamera;
        void AssertSilent()
        {
            foreach(var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))Assert.That(source.isPlaying,Is.False,"Benchmark started an audio source.");
        }
        [UnityTearDown] public IEnumerator Restore()
        {
            if(report!=null)Save();
            if(game!=null){var scene=game.gameObject.scene;if(scene.IsValid()&&scene.isLoaded){SceneManager.SetActiveScene(SceneManager.CreateScene("Veil065BenchmarkCleanup"));yield return SceneManager.UnloadSceneAsync(scene);}}
            if(outputCamera!=null) Object.Destroy(outputCamera.gameObject);
            if(outputTexture!=null){outputTexture.Release();Object.Destroy(outputTexture);}
            storage?.Dispose();storage=null;process?.Dispose();
            if(output!=null){SessionState.SetString("Darklight.Tests.Output",previousSession??"");DarklightAutomation.Silent=oldSilent;AudioListener.pause=oldPause;Application.targetFrameRate=oldTarget;QualitySettings.vSyncCount=oldVsync;Time.timeScale=oldScale;UnityEngine.Random.state=oldRandom;}
        }
        [UnityTest, Timeout(5400000)] public IEnumerator TenMapsExplorationAndCombat()
        {
            Assert.That(DarklightStory.Chapters.Length,Is.EqualTo(10));
            for(int map=0;map<10;map++)
            foreach(bool combat in new[]{false,true})
            {
                UnityEngine.Random.InitState(report.seed+map);
                game.PreviewChapter(map);Set(game,"chapterCleared",true);Set(game,"encounterStarted",false);yield return null;yield return null;
                var player=lab.Player.GetComponent<Rigidbody2D>();lab.Player.GetComponent<HealthSystem>().SetMaxHealth(1000000,false);
                var route=new List<Vector2>();int next=1,routeDirection=1;
                if(combat)
                {
                    var center=game.Map.SafeSpawn(game.Map.Arenas[0]);player.position=center;lab.Player.transform.position=center;
                    var spawn=typeof(DarklightCampaign).GetMethod("Spawn",Hidden);
                    for(int i=0;i<EnemyCount;i++)spawn.Invoke(game,new object[]{(RequiemEnemyKind)(i%3),game.Map.SafeSpawn(center+new Vector2(i%3-1,i/3==0?-1:1)*1.6f),false});
                    var enemies=(List<DarklightEnemy>)typeof(DarklightCampaign).GetField("enemies",Hidden).GetValue(game);
                    Assert.That(enemies.Count,Is.EqualTo(EnemyCount));
                    foreach(var enemy in enemies)enemy.GetComponent<HealthSystem>().SetMaxHealth(1000000,false);
                    Set(game,"encounterStarted",true);
                }
                else
                {
                    Assert.That(DarklightNavigation.Instance.FindPath(game.Map.Spawn,game.Map.SafeSpawn(game.Map.Ally),route),Is.True,"Exploration route map "+map);
                    Assert.That(route.Count,Is.GreaterThan(1));player.position=route[0];lab.Player.transform.position=route[0];
                }
                Physics2D.SyncTransforms();
                var frames=new List<double>(16384);double cpu=0,gpu=0;int cpuCount=0,gpuCount=0,attacks=0;long ram=0,reserved=0,gfx=0;
                ulong lastTiming=0;float start=Time.realtimeSinceStartup,measurement=start+report.warmupSeconds,end=measurement+report.sampleSeconds,nextMemory=measurement;
                while(Time.realtimeSinceStartup<end)
                {
                    if(combat)
                    {
                        if(lab.Player.Model.State==CombatState.Neutral){var attack=attacks%2==0?lab.Player.loadout.lights[0]:lab.Player.loadout.heavy;lab.Player.Model.TriggerAttack(attack,Vector2.up);attacks++;}
                    }
                    else
                    {
                        var delta=route[next]-player.position;
                        if(delta.sqrMagnitude<.09f){next+=routeDirection;if(next>=route.Count){routeDirection=-1;next=route.Count-2;}else if(next<0){routeDirection=1;next=1;}}
                        else DarklightNavigation.SafeStep(player,Vector2.ClampMagnitude(delta,Time.unscaledDeltaTime*3));
                    }
                    FrameTimingManager.CaptureFrameTimings();yield return null;
                    if(Time.realtimeSinceStartup<measurement)continue;
                    frames.Add(Time.unscaledDeltaTime*1000.0);
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0&&timing[0].frameStartTimestamp!=lastTiming){lastTiming=timing[0].frameStartTimestamp;if(timing[0].cpuFrameTime>0){cpu+=timing[0].cpuFrameTime;cpuCount++;}if(timing[0].gpuFrameTime>0){gpu+=timing[0].gpuFrameTime;gpuCount++;}}
                    if(Time.realtimeSinceStartup>=nextMemory){process.Refresh();ram=Math.Max(ram,process.WorkingSet64);reserved=Math.Max(reserved,Profiler.GetTotalReservedMemoryLong());gfx=Math.Max(gfx,Profiler.GetAllocatedMemoryForGraphicsDriver());nextMemory=Time.realtimeSinceStartup+1;}
                }
                AssertSilent();Assert.That(frames.Count,Is.GreaterThan(100));
                frames.Sort();double total=0,slowest=0;foreach(var value in frames)total+=value;int slowCount=Math.Max(1,(int)Math.Ceiling(frames.Count*.01));for(int i=frames.Count-slowCount;i<frames.Count;i++)slowest+=frames[i];
                report.rows.Add(new Row {map=map+1,phase=combat?"combat":"exploration",enemies=combat?EnemyCount:0,attacks=combat?attacks:0,frames=frames.Count,fpsMean=1000/(total/frames.Count),fpsOnePercentLow=1000/(slowest/slowCount),frameMeanMs=total/frames.Count,frameP95Ms=frames[Math.Max(0,(int)Math.Ceiling(frames.Count*.95)-1)],cpuSamples=cpuCount,gpuSamples=gpuCount,cpuMeanMs=cpuCount>0?cpu/cpuCount:-1,gpuMeanMs=gpuCount>0?gpu/gpuCount:-1,processRamPeakBytes=ram,unityReservedPeakBytes=reserved,graphicsDriverEstimatePeakBytes=gfx});Save();
            }
            Assert.That(report.rows.Count,Is.EqualTo(20));
        }
    }
}
#endif
