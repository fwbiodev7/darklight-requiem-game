using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightChallengeTests
    {
        static bool Has(DarklightProgress p, DarklightChallenge c) => (p.AchievementMask & (1 << (int)c)) != 0;

        [TestCase(1)][TestCase(2)]
        public void LegacyChaptersRemainHistoryAndNeverBecomeChallenges(int version)
        {
            var original = new DarklightProgress { version = version, expansionFlags = 15, lastAwardIndex = 3,
                awardDates = new string[25], relics = new bool[10], stageResults = new DarklightStageResult[10] };
            for (int i=0;i<10;i++) { original.relics[i]=true;original.stageResults[i]=new DarklightStageResult { completed=true };original.awardDates[i]="2026-12-20"; }
            original.awardDates[10]="2026-12-21";original.awardDates[24]="2026-12-22";
            var restored=DarklightProgress.Decode(JsonUtility.ToJson(original));
            Assert.That(restored.version,Is.EqualTo(DarklightProgress.CurrentVersion));Assert.That(restored.challengeMask,Is.Zero);
            Assert.That(restored.AchievementMask,Is.EqualTo(0xfffc00));Assert.That(restored.Earned,Is.EqualTo(14));
            Assert.That(restored.ObsidianAvailable,Is.True);Assert.That(restored.stageResults[3].completed,Is.True);
            Assert.That(restored.legacyChapterAwardDates[3],Is.EqualTo("2026-12-20"));Assert.That(restored.GetAwardDate(3),Is.Null);
            Assert.That(restored.GetAwardDate(10),Is.EqualTo("2026-12-21"));Assert.That(restored.GetAwardDate(24),Is.EqualTo("2026-12-22"));
            Assert.That(restored.lastAwardIndex,Is.EqualTo(-1));
            var twice=DarklightProgress.Decode(JsonUtility.ToJson(restored));
            Assert.That(twice.legacyChapterAwardDates[3],Is.EqualTo("2026-12-20"));Assert.That(twice.ObsidianAvailable,Is.True);
        }

        [Test] public void PartialLegacyCompletionDoesNotUnlockRewardOrNewChallenges()
        {
            var p=DarklightProgress.Decode("{\"version\":2,\"chapter\":4,\"level\":3,\"challengeMask\":1023,\"awardDates\":[\"2026-12-01\"]}");
            Assert.That(p.challengeMask,Is.Zero);Assert.That(p.ObsidianAvailable,Is.False);
            Assert.That(p.legacyChapterAwardDates[0],Is.EqualTo("2026-12-01"));
            Assert.That(p.RecordAwardUnlocked(0),Is.True);Assert.That(p.RecordAwardUnlocked(0),Is.False);
        }

        [Test] public void CurrentSavePreservesChallengesAndLimitsCountTo24()
        {
            var p=new DarklightProgress {challengeMask=-1,expansionFlags=15,relics=new bool[10]};
            for(int i=0;i<10;i++)p.relics[i]=true;
            p.RecordAwardUnlocked(2);
            var restored=DarklightProgress.Decode(JsonUtility.ToJson(p));
            Assert.That(restored.challengeMask,Is.EqualTo(1023));Assert.That(restored.Earned,Is.EqualTo(24));
            Assert.That(restored.AchievementMask,Is.EqualTo(0xffffff));Assert.That(restored.ObsidianAvailable,Is.True);
            Assert.That(restored.GetAwardDate(2),Is.EqualTo(p.GetAwardDate(2)));Assert.That(restored.GetAwardDate(24),Is.Null);
            Assert.That(restored.RecordAwardUnlocked(24),Is.True);Assert.That(restored.Earned,Is.EqualTo(24));
        }

        [Test] public void FiveKillsMaySpanConfrontationsAndDamageBreaksSequence()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            for(int i=0;i<4;i++)attempt.Defeat(false,0);
            attempt.Damage(1,.9f);attempt.Defeat(false,0);Assert.That(Has(p,DarklightChallenge.BladeDance),Is.False);
            attempt.Finish();attempt.Begin(p,1);for(int i=0;i<4;i++)attempt.Defeat(false,0);
            Assert.That(Has(p,DarklightChallenge.BladeDance),Is.True);
        }

        [Test] public void HeavyMultiHitCountsOnceAndMissBreaksSequence()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            for(int i=0;i<9;i++){attempt.Hit(i,true,0,0);attempt.Hit(i,true,0,0);}
            Assert.That(Has(p,DarklightChallenge.AbyssalPrecision),Is.False);
            attempt.ObserveAttack(9,true,true);attempt.ObserveAttack(9,true,false);
            attempt.Hit(10,true,0,0);Assert.That(Has(p,DarklightChallenge.AbyssalPrecision),Is.False);
            for(int i=11;i<20;i++)attempt.Hit(i,true,0,0);
            Assert.That(Has(p,DarklightChallenge.AbyssalPrecision),Is.True);
        }

        [Test] public void WeaponsAndFormsRequireConfirmedHitsInOneConfrontation()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            attempt.Hit(0,false,0,0);attempt.Defeat(false,0);attempt.Finish();attempt.Begin(p,1);
            attempt.Hit(1,false,2,1);Assert.That(Has(p,DarklightChallenge.WeaponMaster),Is.False);
            attempt.Hit(2,false,0,0);attempt.Hit(3,false,0,2);
            Assert.That(Has(p,DarklightChallenge.WeaponMaster),Is.True);Assert.That(Has(p,DarklightChallenge.ChaosHarmony),Is.True);
        }

        [TestCase(0,false,false)][TestCase(1,true,false)][TestCase(2,false,false)][TestCase(2,true,true)]
        public void BossVictoryUsesEffectiveForm(int form,bool stories,bool expected)
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);attempt.Defeat(true,form,stories);
            Assert.That(Has(p,DarklightChallenge.BeyondTime),Is.EqualTo(expected));
        }

        [Test] public void EmptyOrCancelledEncounterCannotAwardVictoryChallenges()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,.1f);attempt.Finish(true);
            Assert.That(p.challengeMask,Is.Zero);attempt.Begin(p,1);attempt.Reset();attempt.Defeat(true,2);attempt.Finish(true);
            Assert.That(p.challengeMask,Is.Zero);
        }

        [Test] public void LowHealthAndLuciusWithoutHealingAwardOnlyOnVictory()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            attempt.Damage(90,.1f);attempt.Defeat(true,0);attempt.Finish(true);
            Assert.That(Has(p,DarklightChallenge.AgainstFate),Is.True);Assert.That(Has(p,DarklightChallenge.Brothers),Is.True);
            Assert.That(Has(p,DarklightChallenge.Untouchable),Is.False);
        }

        [Test] public void HealingInvalidatesBrothersWhileZeroHealingDoesNot()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            attempt.Heal(1);attempt.Defeat(true,0);attempt.Finish(true);Assert.That(Has(p,DarklightChallenge.Brothers),Is.False);
            attempt.Begin(p,1);attempt.Heal(0);attempt.Defeat(true,0);attempt.Finish(true);
            Assert.That(Has(p,DarklightChallenge.Brothers),Is.True);Assert.That(Has(p,DarklightChallenge.Untouchable),Is.True);
        }

        [Test] public void DeathAndProfileChangeDiscardAttempts()
        {
            var p=new DarklightProgress();var attempt=new DarklightChallengeAttempt();attempt.Begin(p,1);
            attempt.Damage(100,0);attempt.Defeat(true,2);attempt.Finish(true);Assert.That(p.challengeMask,Is.Zero);
            attempt.Begin(p,1);for(int i=0;i<4;i++)attempt.Defeat(false,0);
            var other=new DarklightProgress();attempt.Begin(other,1);attempt.Defeat(false,0);
            Assert.That(Has(other,DarklightChallenge.BladeDance),Is.False);
        }

        [Test] public void LegacyBackupMigratesInMemoryWithoutChangingOriginalBytes()
        {
            string directory=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"DarklightChallenges-"+System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            string path=System.IO.Path.Combine(directory,"campaign.json");
            const string original="{\"version\":2,\"chapter\":3,\"level\":5,\"awardDates\":[\"2026-12-02\"]}";
            try
            {
                System.IO.File.WriteAllText(path,"{}");System.IO.File.WriteAllText(path+".bak",original);
                var loaded=DarklightProgress.LoadFromPath(path);
                Assert.That(loaded.version,Is.EqualTo(DarklightProgress.CurrentVersion));Assert.That(loaded.chapter,Is.EqualTo(3));Assert.That(loaded.challengeMask,Is.Zero);
                Assert.That(loaded.legacyChapterAwardDates[0],Is.EqualTo("2026-12-02"));
                Assert.That(System.IO.File.ReadAllText(path+".bak"),Is.EqualTo(original));
                Assert.That(System.IO.File.ReadAllText(path),Is.EqualTo("{}"));
            }
            finally { System.IO.File.Delete(path);System.IO.File.Delete(path+".bak");System.IO.Directory.Delete(directory); }
        }

        [Test] public void DiscoveriesAreIndependentAndIdempotent()
        {
            var p=new DarklightProgress();Assert.That(p.UnlockChallenge(DarklightChallenge.PastEchoes),Is.True);
            Assert.That(p.GetAwardDate((int)DarklightChallenge.PastEchoes),Is.Not.Null);
            Assert.That(p.UnlockChallenge(DarklightChallenge.PastEchoes),Is.False);Assert.That(p.UnlockChallenge(DarklightChallenge.VeilExplorer),Is.True);
            Assert.That(p.UnlockChallenge((DarklightChallenge)24),Is.False);Assert.That(p.Earned,Is.EqualTo(2));
            Assert.That(DarklightChallengeCatalog.Names.Length,Is.EqualTo(10));Assert.That(DarklightChallengeCatalog.Tasks.Length,Is.EqualTo(10));
        }
    }
}
