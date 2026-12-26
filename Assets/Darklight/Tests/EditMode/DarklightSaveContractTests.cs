using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    [TestFixture]
    public sealed class DarklightSaveContractTests
    {
        string isolatedSavePath;
        IDisposable storageScope;

        [SetUp]
        public void SetUp()
        {
            string testDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/save-contracts"));
            Directory.CreateDirectory(testDir);
            isolatedSavePath = Path.Combine(testDir, "test-save-" + Guid.NewGuid().ToString("N") + ".json").Replace('\\', '/');
            storageScope = DarklightProgress.IsolateStorageForTests(isolatedSavePath);
        }

        [TearDown]
        public void TearDown()
        {
            storageScope?.Dispose();
            foreach (string ext in new[] { "", ".bak", ".tmp", ".unreadable" })
            {
                string target = isolatedSavePath + ext;
                if (File.Exists(target))
                {
                    try { File.Delete(target); } catch { }
                }
            }
        }

        [Test]
        public void NewProgressHasConsistentInitialContract()
        {
            var p = new DarklightProgress();
            Assert.That(p.version, Is.EqualTo(DarklightProgress.CurrentVersion), "New saves use the current contract version");
            Assert.That(p.level, Is.EqualTo(1));
            Assert.That(p.potions, Is.EqualTo(3));
            Assert.That(p.weaponUnlocks, Is.EqualTo(1), "Initial save must unlock Katana (slot 0)");
            Assert.That(p.equippedWeapon, Is.EqualTo(0));
            Assert.That(p.chapter, Is.EqualTo(0));
            Assert.That(p.checkpoint, Is.EqualTo(0));
        }

        [Test]
        public void TitleCracksTrackCampaignProgressWithoutUnlockingTheEnding()
        {
            Assert.That(DarklightMenuBackdrop.CrackStage(null), Is.Zero);
            var progress = new DarklightProgress();
            for (int chapter = 0; chapter < DarklightStory.Chapters.Length; chapter++)
            {
                progress.chapter = chapter;
                progress.checkpoint = 0;
                Assert.That(DarklightMenuBackdrop.CrackStage(progress), Is.EqualTo(chapter));
                progress.checkpoint = 3;
                Assert.That(DarklightMenuBackdrop.CrackStage(progress), Is.EqualTo(chapter + 1));
            }

            progress.Save();
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.False);
            progress.completed = true;
            Assert.That(DarklightMenuBackdrop.CrackStage(progress), Is.Zero);
        }

        [Test]
        public void LegacyTitleStaysLockedUntilCampaignCompletion()
        {
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.False);
            var progress = new DarklightProgress { chapter = 9, checkpoint = 4, ending = 2 };
            progress.Save();
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.False);

            progress.completed = true;
            progress.Save();
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.True);

            var next = new DarklightProgress();
            next.Save();
            next.Save(); // Rotate the last finished campaign out of the backup as well.

            Assert.That(DarklightProgress.Load().completed, Is.False);
            Assert.That(DarklightProgress.Load().chapter, Is.Zero);
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.True);
        }

        [TestCase(1, 5, "\"completed\":true")]
        [TestCase(2, 9, "\"completed\":true")]
        [TestCase(2, 0, "\"legacyFinaleCompleted\":true")]
        [TestCase(2, 0, "\"extremeUnlocked\":true")]
        public void LegacyTitleRecognizesCompletionFromAnOlderBackup(int version, int chapter, string completion)
        {
            new DarklightProgress().Save();
            File.WriteAllText(isolatedSavePath + ".bak",
                $"{{\"version\":{version},\"chapter\":{chapter},\"level\":1,{completion}}}");

            Assert.That(DarklightProgress.Load().completed, Is.False);
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.True);

            new DarklightProgress().Save();
            Assert.That(DarklightProgress.LegacyTitleUnlocked, Is.True);
        }

        [Test]
        public void SaveAndLoadRoundtripPreservesAllCoreProgressFields()
        {
            var original = new DarklightProgress
            {
                chapter = 2,
                checkpoint = 3,
                level = 5,
                xp = 120,
                points = 4,
                attack = 2,
                vitality = 1,
                mastery = 3,
                potions = 2,
                shards = 15,
                weaponUnlocks = 7, // Katana (1) | Daggers (2) | Chain/Punhos (4)
                equippedWeapon = 2, // Punhos da Ruina slot
                difficulty = 1
            };

            original.Save();
            Assert.That(File.Exists(isolatedSavePath), Is.True, "Primary save file must exist on disk");

            var loaded = DarklightProgress.Load();
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.chapter, Is.EqualTo(2));
            Assert.That(loaded.checkpoint, Is.EqualTo(3));
            Assert.That(loaded.level, Is.EqualTo(5));
            Assert.That(loaded.xp, Is.EqualTo(120));
            Assert.That(loaded.points, Is.EqualTo(4));
            Assert.That(loaded.attack, Is.EqualTo(2));
            Assert.That(loaded.vitality, Is.EqualTo(1));
            Assert.That(loaded.mastery, Is.EqualTo(3));
            Assert.That(loaded.weaponUnlocks, Is.EqualTo(7));
            Assert.That(loaded.equippedWeapon, Is.EqualTo(2), "Slot 2 (Chain/Punhos) must be preserved exactly");
            Assert.That(loaded.difficulty, Is.EqualTo(1));
        }

        [Test]
        public void SavingAfterRecoveryKeepsTheLastReadableBackup()
        {
            var progress = new DarklightProgress { chapter = 2, level = 4 };
            progress.Save();
            progress.level = 5;
            progress.Save();
            string backup = File.ReadAllText(isolatedSavePath + ".bak");
            File.WriteAllText(isolatedSavePath, "broken");
            var recovered = DarklightProgress.Load();
            Assert.That(recovered.level, Is.EqualTo(4));
            recovered.level = 6;
            recovered.Save();
            Assert.That(DarklightProgress.Load().level, Is.EqualTo(6));
            Assert.That(File.ReadAllText(isolatedSavePath + ".bak"), Is.EqualTo(backup));
            Assert.That(File.ReadAllText(isolatedSavePath + ".unreadable"), Is.EqualTo("broken"));
            File.WriteAllText(isolatedSavePath, "broken again");
            Assert.That(DarklightProgress.Load().level, Is.EqualTo(4));
        }

        [Test]
        public void CorruptPrimarySaveFallsBackGracefullyToBackup()
        {
            var backup = new DarklightProgress
            {
                chapter = 1,
                checkpoint = 4,
                level = 3,
                weaponUnlocks = 3,
                equippedWeapon = 1
            };

            // Write valid backup file and corrupt primary file
            string backupPath = isolatedSavePath + ".bak";
            File.WriteAllText(backupPath, JsonUtility.ToJson(backup));
            File.WriteAllText(isolatedSavePath, "corrupt_invalid_json");

            var recovered = DarklightProgress.Load();
            Assert.That(recovered, Is.Not.Null, "Must recover from valid .bak file");
            Assert.That(recovered.chapter, Is.EqualTo(1));
            Assert.That(recovered.checkpoint, Is.EqualTo(4));
            Assert.That(recovered.level, Is.EqualTo(3));
            Assert.That(recovered.equippedWeapon, Is.Zero);
            Assert.That(recovered.legacyEquippedWeapon, Is.EqualTo(1));
        }

        [Test]
        public void MissingSaveFilesReturnNullWithoutThrowing()
        {
            if (File.Exists(isolatedSavePath)) File.Delete(isolatedSavePath);
            if (File.Exists(isolatedSavePath + ".bak")) File.Delete(isolatedSavePath + ".bak");

            Assert.DoesNotThrow(() =>
            {
                var p = DarklightProgress.Load();
                Assert.That(p, Is.Null, "Loading a non-existent save must safely return null");
            });
        }

        [Test]
        public void WeaponEnumIdsMaintainStrictNumericalContinuity()
        {
            // Validates that enum integer values cannot shift or break save compatibility
            Assert.That((int)DarklightWeaponId.Katana, Is.EqualTo(0));
            Assert.That((int)DarklightWeaponId.Daggers, Is.EqualTo(1));
            Assert.That((int)DarklightWeaponId.Chain, Is.EqualTo(2), "Slot 2 integer value must remain 2 for Punhos da Ruina");
            Assert.That((int)DarklightWeaponId.AbyssRider, Is.EqualTo(3));
        }

        [Test]
        public void AudioPreferencesClampVolumeSafely()
        {
            // Verify VolumePercent logic contract
            float normal = DarklightCampaign.VolumePercent(0.5f);
            Assert.That(normal, Is.EqualTo(50f).Within(0.01f));

            float clampedLow = DarklightCampaign.VolumePercent(-0.5f);
            Assert.That(clampedLow, Is.EqualTo(0f));

            float clampedHigh = DarklightCampaign.VolumePercent(1.5f);
            Assert.That(clampedHigh, Is.EqualTo(100f));
        }
    }
}
