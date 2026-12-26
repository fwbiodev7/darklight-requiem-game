using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightLuciusMusicTests
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Set(object owner,string field,object value)=>owner.GetType().GetField(field,Private).SetValue(owner,value);
        static AudioSource Source(Transform parent)
        {
            var child=new GameObject("SilentMusicProbe");child.transform.SetParent(parent,false);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.volume=0;return source;
        }
        [Test] public void RetiredLuciusMusicHooksLeaveTheCurrentEventUntouched()
        {
            bool silent=DarklightAutomation.Silent;DarklightAutomation.Silent=true;
            var context=new GameObject("InactiveLuciusMusicMixProbe");context.SetActive(false);
            var game=context.AddComponent<DarklightCampaign>();
            var clip=AudioClip.Create("SilentPrivateTrackProbe",1024,1,22050,false);
            try
            {
                var eventSource=Source(context.transform);eventSource.clip=clip;eventSource.loop=true;eventSource.timeSamples=73;
                Set(game,"music",eventSource);
                // bc8a0541 deliberately retired the Lucius music loader and ownership.
                // Its compatibility hooks must leave the existing event source alone.
                foreach(string panel in new[]{"","Pause"})
                for(int form=0;form<=3;form++)
                {
                    Set(game,"panel",panel);
                    typeof(DarklightCampaign).GetProperty("Form").GetSetMethod(true).Invoke(game,new object[]{form});
                    game.EvaluateLuciusBossMusic(1);
                    game.ReleaseLuciusBossMusic();
                    Assert.That(game.LuciusBossMusicHasPriority,Is.False);
                    Assert.That(game.EventMusicHasPriority,Is.False);
                    Assert.That(game.EventMusicSource,Is.SameAs(eventSource));
                    Assert.That(eventSource.clip,Is.SameAs(clip));
                    Assert.That(eventSource.timeSamples,Is.EqualTo(73));
                    Assert.That(eventSource.loop,Is.True);
                    Assert.That(eventSource.isPlaying,Is.False);
                    Assert.That(context.GetComponentsInChildren<AudioSource>(true).Length,Is.EqualTo(1));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(context);
                UnityEngine.Object.DestroyImmediate(clip);DarklightAutomation.Silent=silent;
            }
        }
        [Test] public void OnlyAnUnresolvedLiveLuciusDuelSelectsThePrivateTheme()
        {
            Assert.That(DarklightLuciusMusicTrack.Select(true,true,false,true,false,false),Is.True);
            Assert.That(DarklightLuciusMusicTrack.Select(false,true,false,true,false,false),Is.False,"Lucien or another boss cannot select Lucius's track");
            Assert.That(DarklightLuciusMusicTrack.Select(true,false,false,true,false,false),Is.False,"Victory releases the event");
            Assert.That(DarklightLuciusMusicTrack.Select(true,true,true,true,false,false),Is.False,"Sparing Lucius releases the event");
            Assert.That(DarklightLuciusMusicTrack.Select(true,true,false,false,false,false),Is.False,"Player death releases the event");
            Assert.That(DarklightLuciusMusicTrack.Select(true,true,false,true,true,false),Is.False,"Map changes release the event");
            Assert.That(DarklightLuciusMusicTrack.Select(true,true,false,true,false,true),Is.False,"Main menu cannot retain the duel music");
        }
        [Test] public void PausedAndSilentSessionsNeverPermitPlayback()
        {
            Assert.That(DarklightLuciusMusicTrack.CanPlay(true,false),Is.True);
            Assert.That(DarklightLuciusMusicTrack.CanPlay(false,false),Is.False);
            Assert.That(DarklightLuciusMusicTrack.CanPlay(true,true),Is.False);
            Assert.That(DarklightLuciusMusicTrack.CanPlay(false,true),Is.False);
            string path=DarklightLuciusMusicTrack.LocalPath(Application.persistentDataPath);
            Assert.That(Path.GetFileName(path),Is.EqualTo("LuciusBoss.mp3"));
            Assert.That(path,Does.Not.StartWith(Application.dataPath),"Private track stays outside project Assets/build inclusion");
        }
        [UnityTest, Category("LocalMediaIntegration")] public IEnumerator SuppliedPrivateMp3DecodesWithoutCreatingAnAudioSource()
        {
            string path=DarklightLuciusMusicTrack.LocalPath(Application.persistentDataPath);
            if(!File.Exists(path))Assert.Ignore("Optional private MP3 is absent from this local installation. Decoder integration requires the user-supplied file.");
            Assert.That(DarklightLuciusMusicTrack.MatchesSuppliedFile(path),Is.True,"Local installation must match the exact supplied MP3");
            int before=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            bool silent=DarklightAutomation.Silent;DarklightAutomation.Silent=true;
            AudioClip clip=null;
            try
            {
                using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.MPEG))
                {
                    ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio=true;
                    var pending=request.SendWebRequest();while(!pending.isDone)yield return null;
                    Assert.That(request.result,Is.EqualTo(UnityWebRequest.Result.Success),request.error);
                    clip=DownloadHandlerAudioClip.GetContent(request);
                    Assert.That(clip,Is.Not.Null);Assert.That(clip.samples,Is.GreaterThan(0));Assert.That(clip.channels,Is.GreaterThan(0));
                }
                Assert.That(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length,Is.EqualTo(before));
            }
            finally{if(clip!=null)UnityEngine.Object.DestroyImmediate(clip);DarklightAutomation.Silent=silent;}
        }
    }
}
