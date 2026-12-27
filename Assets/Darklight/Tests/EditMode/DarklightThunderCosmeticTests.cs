using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{

    public sealed class DarklightThunderCosmeticTests
    {
        IDisposable storage;
        string path;

        [SetUp] public void IsolateStorage()
        {
            path=Path.GetFullPath(Path.Combine(Application.dataPath,"../work/divine-cosmetic-tests/",Guid.NewGuid().ToString("N")+".json"));
            storage=DarklightProgress.IsolateStorageForTests(path);
        }
        [TearDown] public void RestoreStorage()
        {
            storage?.Dispose();
            foreach(string suffix in new[]{"",".visual",".visual.tmp"})
                if(File.Exists(path+suffix))File.Delete(path+suffix);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void CosmeticSelectionRoundTripsWithoutChangingCampaignSave(int cosmetic)
        {
            File.WriteAllText(path,"campaign sentinel");
            DarklightProgress.SaveCosmetic(cosmetic);
            Assert.That(File.ReadAllText(path+".visual"),Is.EqualTo(cosmetic.ToString()));
            Assert.That(DarklightProgress.ReadCosmetic(),Is.EqualTo(cosmetic));
            Assert.That(File.ReadAllText(path),Is.EqualTo("campaign sentinel"));
            Assert.That(File.Exists(path+".visual.tmp"),Is.False);
        }

        [Test] public void ReplacingThunderWithEachLegacyCosmeticPersistsLatestSelection()
        {
            foreach(int cosmetic in new[]{2,0,2,1,2})
            {
                DarklightProgress.SaveCosmetic(cosmetic);
                Assert.That(DarklightProgress.ReadCosmetic(),Is.EqualTo(cosmetic));
                Assert.That(File.Exists(path+".visual.tmp"),Is.False);
            }
        }

        [TestCase("0",0)] [TestCase("1",1)] [TestCase("2",2)]
        [TestCase(" 2 ",2)] [TestCase("3",0)] [TestCase("-1",0)] [TestCase("broken",0)]
        public void ExistingVisualFilesKeepLegacyIdsAndRejectInvalidValues(string raw,int expected)
        {
            File.WriteAllText(path+".visual",raw);
            Assert.That(DarklightProgress.ReadCosmetic(),Is.EqualTo(expected));
        }

        [Test] public void MissingVisualPreferenceDefaultsToOriginal()
            => Assert.That(DarklightProgress.ReadCosmetic(),Is.Zero);
    }
}
