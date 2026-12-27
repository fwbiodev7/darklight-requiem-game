using NUnit.Framework;
using UnityEngine;
namespace Darklight.Tests
{
    public sealed class DarklightDivineLegacyTests
    {
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void MigrationPreservesTenChapterCampaignAndEarlierRewards(int version)
        {
            var original = new DarklightProgress { version=version, chapter=6, level=7, shards=11, weaponUnlocks=7, expansionFlags=15 };
            original.relics[4]=true;
            var migrated=DarklightProgress.Decode(JsonUtility.ToJson(original));
            Assert.That(migrated,Is.Not.Null); Assert.That(migrated.version,Is.EqualTo(DarklightProgress.CurrentVersion));
            Assert.That(migrated.chapter,Is.EqualTo(6)); Assert.That(migrated.level,Is.EqualTo(7));
            Assert.That(migrated.shards,Is.EqualTo(11)); Assert.That(migrated.relics[4],Is.True);
            Assert.That(migrated.divineLegacyFlags,Is.Zero); Assert.That(migrated.relics.Length,Is.EqualTo(10));
        }
        [Test]
        public void BothRelicsRequiredBeforeOathAndAwardsRemainIndependentOfForms()
        {
            var p=new DarklightProgress(); int originalMask=p.AchievementMask;
            Assert.That(p.ConsecrateDivineLegacy(2),Is.False);
            Assert.That(p.ConsecrateDivineLegacy(0),Is.True);
            Assert.That(p.ConsecrateDivineLegacy(0),Is.False);
            Assert.That(p.ConsecrateDivineLegacy(2),Is.False);
            Assert.That(p.ConsecrateDivineLegacy(1),Is.True);
            Assert.That(p.ConsecrateDivineLegacy(2),Is.True);
            Assert.That(p.DivineAchievementMask,Is.EqualTo(7<<25));
            Assert.That(p.AchievementMask,Is.EqualTo(originalMask));
            Assert.That(p.formsUnlocked,Is.Zero);
            for(int i=25;i<28;i++)Assert.That(p.GetAwardDate(i),Is.Not.Null);
            var restored=DarklightProgress.Decode(JsonUtility.ToJson(p));
            Assert.That(restored.BrothersOath && restored.EternityLegacy && restored.ThunderLegacy,Is.True);
            Assert.That(restored.GetAwardDate(27),Is.EqualTo(p.GetAwardDate(27)));
        }
        [Test]
        public void TemporalTrialRequiresThreeOrderedPossibilities()
        {
            Assert.That(DarklightDivineLore.AcceptPossibility(0,1),Is.True);
            Assert.That(DarklightDivineLore.AcceptPossibility(1,0),Is.True);
            Assert.That(DarklightDivineLore.AcceptPossibility(2,2),Is.True);
            Assert.That(DarklightDivineLore.AcceptPossibility(0,0),Is.False);
            Assert.That(DarklightDivineLore.AcceptPossibility(3,2),Is.False);
        }
        [Test]
        public void InvalidNarrativeBitsCannotCreateAnOathWithoutTheRelics()
        {
            var p=DarklightProgress.Decode("{\"version\":3,\"chapter\":0,\"level\":1,\"divineLegacyFlags\":252,\"divineMemoryMask\":127}");
            Assert.That(p.BrothersOath,Is.False); Assert.That(p.divineMemoryMask,Is.EqualTo(63));
        }
        [Test]
        public void ThreeDivineAwardsDoNotReplaceTheOriginalTwentyFourOrUnlockObsidianEarly()
        {
            var p=new DarklightProgress();
            p.ConsecrateDivineLegacy(0);p.ConsecrateDivineLegacy(1);p.ConsecrateDivineLegacy(2);
            Assert.That(p.Earned,Is.Zero);Assert.That(p.AchievementMask,Is.Zero);
            Assert.That(p.ObsidianAvailable,Is.False);
            p.challengeMask=DarklightChallengeCatalog.Mask;p.expansionFlags=15;
            for(int i=0;i<p.relics.Length;i++)p.relics[i]=true;
            Assert.That(p.Earned,Is.EqualTo(24));Assert.That(p.AchievementMask,Is.EqualTo(0xffffff));
            Assert.That(p.ObsidianAvailable,Is.True);Assert.That(p.DivineAchievementMask,Is.EqualTo(7<<25));
            p.RecordAwardUnlocked(24);
            var restored=DarklightProgress.Decode(JsonUtility.ToJson(p));
            Assert.That(restored.Earned,Is.EqualTo(24));Assert.That(restored.ObsidianAvailable,Is.True);
            for(int i=24;i<28;i++)Assert.That(restored.GetAwardDate(i),Is.EqualTo(p.GetAwardDate(i)));
        }
        [Test]
        public void TemporalChoiceLabelsAndCluesDescribeTheSameOrderedLocations()
        {
            Assert.That(DarklightDivineLore.MemoryTitles[1],Is.EqualTo("A PONTE"));
            Assert.That(DarklightDivineLore.MemoryTitles[0],Is.EqualTo("O ABRIGO"));
            Assert.That(DarklightDivineLore.MemoryTitles[2],Is.EqualTo("O AMANHÃ"));
            Assert.That(DarklightDivineLore.Memories[1],Does.Contain("primeiro futuro"));
            Assert.That(DarklightDivineLore.Memories[0],Does.Contain("Depois da ponte"));
            Assert.That(DarklightDivineLore.Memories[2],Does.Contain("Por último"));
        }
#if UNITY_EDITOR
        [Test]
        public void CorruptPrimaryRecoversBothLegaciesAndDatesFromBackup()
        {
            string directory=System.IO.Path.Combine(Application.dataPath,"../work","DarklightDivineBackup-"+System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                using(DarklightProgress.IsolateStorageForTests(System.IO.Path.Combine(directory,"campaign.json")))
                {
                    var p=new DarklightProgress{divineMemoryMask=63};
                    p.ConsecrateDivineLegacy(0);p.ConsecrateDivineLegacy(1);p.ConsecrateDivineLegacy(2);p.Save();
                    new DarklightProgress().Save();
                    System.IO.File.WriteAllText(DarklightProgress.Path,"{}");
                    var restored=DarklightProgress.Load();
                    Assert.That(restored.BrothersOath,Is.True);Assert.That(restored.divineMemoryMask,Is.EqualTo(63));
                    for(int i=25;i<28;i++)Assert.That(restored.GetAwardDate(i),Is.EqualTo(p.GetAwardDate(i)));
                }
            }
            finally { System.IO.Directory.Delete(directory,true); }
        }
        [Test]
        public void ConsecratedRelicsSurviveNewCampaignSaveWithoutTouchingPlayerStorage()
        {
            string directory=System.IO.Path.Combine(UnityEngine.Application.dataPath,"../work","DarklightDivine-"+System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                using(DarklightProgress.IsolateStorageForTests(System.IO.Path.Combine(directory,"campaign.json")))
                {
                    var p=new DarklightProgress();
                    p.ConsecrateDivineLegacy(0);p.ConsecrateDivineLegacy(1);p.ConsecrateDivineLegacy(2);p.Save();
                    new DarklightProgress().Save();
                    var restored=DarklightProgress.Load();
                    Assert.That(restored.BrothersOath && restored.EternityLegacy && restored.ThunderLegacy,Is.True);
                    Assert.That(restored.GetAwardDate(27),Is.EqualTo(p.GetAwardDate(27)));
                    Assert.That(restored.chapter,Is.Zero);
                }
            }
            finally { System.IO.Directory.Delete(directory,true); }
        }
#endif
    }
}
