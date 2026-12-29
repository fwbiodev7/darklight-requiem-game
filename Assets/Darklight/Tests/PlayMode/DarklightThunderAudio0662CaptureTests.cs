#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Darklight.Tests
{
    // Explicitly opt in. Captures real game frames and cue requests; never plays audio.
    public sealed class DarklightThunderAudio0662CaptureTests
    {
        [Serializable] sealed class Cue { public int frame; public string prefix; public float requestedTime; }
        [Serializable] sealed class Timeline { public int fps=60,frames; public string evidence="Real Unity world+HUD frames; sound composed offline from authored cue requests. Not a device audio recording."; public List<Cue> events=new(); }
        IDisposable storage;
        Scene scene;
        bool saved,silent,pause,audioEnabled;
        int targetRate,vsync;
        float captureDelta;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(!saved)yield break;
            if(scene.IsValid()&&scene.isLoaded)foreach(var root in scene.GetRootGameObjects())Object.Destroy(root);
            yield return null;
            storage?.Dispose();storage=null;
            DarklightAutomation.Silent=silent;AudioListener.pause=pause;
            DarklightThunderPresentation.AudioEnabled=audioEnabled;
            Time.captureDeltaTime=captureDelta;Application.targetFrameRate=targetRate;QualitySettings.vSyncCount=vsync;
        }
        [UnityTest]
        public IEnumerator CaptureRealHammerAndDodgeFramesWithSilentCueTimeline()
        {
            string flag=Environment.GetEnvironmentVariable("DARKLIGHT_THUNDER_AUDIO_CAPTURE");
            if(string.IsNullOrWhiteSpace(flag))Assert.Ignore("Opt in with DARKLIGHT_THUNDER_AUDIO_CAPTURE=1 or an output directory.");
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)Assert.Ignore("A real graphics device is required.");
            string output=flag=="1"?Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0662-thunder-audio")):Path.GetFullPath(flag);
            Directory.CreateDirectory(output);Directory.CreateDirectory(Path.Combine(output,"frames"));
            silent=DarklightAutomation.Silent;pause=AudioListener.pause;audioEnabled=DarklightThunderPresentation.AudioEnabled;
            targetRate=Application.targetFrameRate;vsync=QualitySettings.vSyncCount;captureDelta=Time.captureDeltaTime;saved=true;
            DarklightAutomation.Silent=true;AudioListener.pause=true;DarklightThunderPresentation.AudioEnabled=true;
            storage=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/thunder-tests",Guid.NewGuid()+".json"));
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            scene=SceneManager.GetActiveScene();yield return null;yield return null;
            var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
            Assert.That(game,Is.Not.Null);Assert.That(lab?.Player,Is.Not.Null);
            game.PreviewCampaign();yield return null;
            Assert.That(game.TryEquipCosmetic(2),Is.True);
            foreach(var enemy in game.MapEnemies)if(enemy!=null)enemy.enabled=false;
            lab.SetPaused(false);Assert.That(game.Active,Is.True);
            Time.captureDeltaTime=1f/60;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            var timeline=new Timeline();int frame=0;
            Action<string,float,Vector2?> record=(prefix,time,position)=>timeline.events.Add(new Cue{frame=frame,prefix=prefix,requestedTime=time});
            DarklightSoundDirector.ThunderCueRequested+=record;
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                using(var session=new DarklightNativeCapture.FrameSession(1280,720))
                {
                    for(frame=0;frame<270;frame++)
                    {
                        if(frame==12||frame==90||frame==168)
                        {
                            var direction=frame==12?Vector2.right:frame==90?Vector2.up:Vector2.down;
                            lab.Player.Model.TriggerAttack(lab.Player.loadout.heavy,direction);
                            Assert.That(lab.Player.Model.State,Is.EqualTo(CombatState.Attack));
                        }
                        if(frame==230)lab.Player.Model.Tick(1f/60,new CombatInput{dodgePressed=true,move=Vector2.left,aim=Vector2.left},1);
                        yield return null;
                        session.RenderFrame();
                        var prior=RenderTexture.active;
                        try { RenderTexture.active=session.Target;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply(); }
                        finally { RenderTexture.active=prior; }
                        File.WriteAllBytes(Path.Combine(output,"frames",frame.ToString("D05")+".png"),texture.EncodeToPNG());
                    }
                }
                timeline.frames=frame;
                File.WriteAllText(Path.Combine(output,"events.json"),JsonUtility.ToJson(timeline,true));
                Assert.That(timeline.events.FindAll(e=>e.prefix==DarklightSoundDirector.ThunderSwingPrefix).Count,Is.EqualTo(3));
                Assert.That(timeline.events.FindAll(e=>e.prefix==DarklightSoundDirector.ThunderImpactPrefix).Count,Is.EqualTo(3));
                Assert.That(timeline.events.FindAll(e=>e.prefix==DarklightSoundDirector.ThunderDodgePrefix).Count,Is.EqualTo(1));
                Assert.That(game.AudioDirector.ActiveVoices,Is.Zero,"Capture must remain silent.");
            }
            finally { DarklightSoundDirector.ThunderCueRequested-=record;Object.Destroy(texture); }
        }
    }
}
#endif
