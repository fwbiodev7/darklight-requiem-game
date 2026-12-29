using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightThunderAudio0662Tests
    {
        [TestCase("dl-thunder0662-swing-",.28f)]
        [TestCase("dl-thunder0662-impact-",.64f)]
        [TestCase("dl-thunder0662-dodge-",.22f)]
        public void DedicatedCueHasThreeShortMonoVariationsWithHeadroom(string prefix,float duration)
        {
            var all=Resources.LoadAll<AudioClip>("Darklight/Audio/Thunder0662");int count=0;
            foreach(var clip in all)
            {
                if(!clip.name.StartsWith(prefix))continue;
                var importer=(UnityEditor.AudioImporter)UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.forceToMono,Is.False);
                Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
                count++;Assert.That(clip.channels,Is.EqualTo(1));
                Assert.That(clip.length,Is.EqualTo(duration).Within(.002));
                var data=new float[clip.samples];Assert.That(clip.GetData(data,0),Is.True);
                float peak=0,sum=0;
                foreach(float value in data){peak=Mathf.Max(peak,Mathf.Abs(value));sum+=value;}
                Assert.That(peak,Is.InRange(.60f,.67f));
                Assert.That(Mathf.Abs(sum/data.Length),Is.LessThan(.004));
            }
            Assert.That(count,Is.EqualTo(3));
        }
        [Test]
        public void HammerUsesActualHeavyDefinitionAndTwoVoiceBudget()
        {
            var profile=DarklightDivineHammerProfile.Create();
            try
            {
                Assert.That(DarklightSoundDirector.IsThunderHammer(profile.heavy),Is.True);
                Assert.That(profile.lights[0],Is.SameAs(profile.heavy));
                Assert.That(profile.heavy.kind,Is.EqualTo(StrikeKind.Heavy));
                Assert.That(DarklightSoundDirector.ThunderVoiceLimit,Is.EqualTo(2));
                Assert.That(DarklightSoundDirector.IsThunderHammer(null),Is.False);
            }
            finally{Object.DestroyImmediate(profile.heavy);}
        }
    }
}
