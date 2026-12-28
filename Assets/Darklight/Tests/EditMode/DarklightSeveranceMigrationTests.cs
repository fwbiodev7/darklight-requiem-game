using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightSeveranceMigrationTests
    {
        string tempRoot, legacyDir, currentDir;

        [SetUp]
        public void SetUp()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "dl-sev-mig-" + System.Guid.NewGuid().ToString("N"));
            legacyDir = Path.Combine(tempRoot, "DARKLIGHT REQUIEM");
            currentDir = Path.Combine(tempRoot, "DARKLIGHT SEVERANCE");
            Directory.CreateDirectory(legacyDir);
            Directory.CreateDirectory(currentDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, true);
        }

        [Test]
        public void MigratesLegacySaveRelicsSkinsAchievementsAndDivineLegaciesIdempotently()
        {
            var legacy = new DarklightProgress
            {
                chapter = 6,
                checkpoint = 2,
                level = 14,
                shards = 42,
                completed = true,
                weaponUnlocks = 7,
                equippedWeapon = 2,
                preferredForm = 2,
                resonanceSelected = 1
            };
            legacy.relics[0] = true;
            legacy.relics[4] = true;
            legacy.relics[6] = true;

            string legacySavePath = Path.Combine(legacyDir, "requiem-campaign.json");
            // Simulate a legacy save with achievements/obsidian unlocked via JSON fields.
            string legacyJson = JsonUtility.ToJson(legacy, true)
                .Replace("\"obsidianUnlocked\": false", "\"obsidianUnlocked\": true")
                .Replace("\"legacyTitleUnlocked\": false", "\"legacyTitleUnlocked\": true")
                .Replace("\"obsidianSeen\": false", "\"obsidianSeen\": true");
            File.WriteAllText(legacySavePath, legacyJson);
            File.WriteAllText(legacySavePath + ".bak", legacyJson);
            File.WriteAllText(legacySavePath + ".visual", "2");

            bool firstRun = DarklightProgress.MigrateLegacyDirectory(currentDir, legacyDir);
            Assert.IsTrue(firstRun, "First migration should copy legacy save.");

            string migratedPath = Path.Combine(currentDir, "requiem-campaign.json");
            Assert.IsTrue(File.Exists(migratedPath));
            Assert.IsTrue(File.Exists(migratedPath + ".bak"));
            Assert.AreEqual("2", File.ReadAllText(migratedPath + ".visual").Trim());

            var loaded = DarklightProgress.LoadFromPath(migratedPath);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(6, loaded.chapter);
            Assert.AreEqual(14, loaded.level);
            Assert.AreEqual(42, loaded.shards);
            Assert.IsTrue(loaded.completed);
            Assert.IsTrue(loaded.ObsidianAvailable, "Obsidian/achievements unlock must survive migration.");
            string migratedJson = File.ReadAllText(migratedPath);
            Assert.IsTrue(migratedJson.Contains("\"legacyTitleUnlocked\": true"), "Legacy title achievement must survive migration.");
            Assert.IsTrue(loaded.relics[0] && loaded.relics[4] && loaded.relics[6]);
            Assert.AreEqual(7, loaded.weaponUnlocks);
            Assert.AreEqual(2, loaded.equippedWeapon);
            Assert.AreEqual(2, loaded.preferredForm);
            Assert.AreEqual(1, loaded.resonanceSelected);

            // Idempotency: second run does nothing and preserves legacy source untouched.
            bool secondRun = DarklightProgress.MigrateLegacyDirectory(currentDir, legacyDir);
            Assert.IsFalse(secondRun, "Second migration must be a no-op.");
            Assert.AreEqual(legacyJson, File.ReadAllText(legacySavePath));
        }

        [Test]
        public void NeverOverwritesNewerSaveInDestination()
        {
            var legacy = new DarklightProgress { chapter = 1, level = 2, shards = 3 };
            var newer = new DarklightProgress { chapter = 8, level = 22, shards = 99 };

            File.WriteAllText(Path.Combine(legacyDir, "requiem-campaign.json"), JsonUtility.ToJson(legacy, true));
            string destPath = Path.Combine(currentDir, "requiem-campaign.json");
            File.WriteAllText(destPath, JsonUtility.ToJson(newer, true));

            bool migrated = DarklightProgress.MigrateLegacyDirectory(currentDir, legacyDir);
            Assert.IsFalse(migrated, "Migration must not overwrite an existing valid destination save.");

            var loaded = DarklightProgress.LoadFromPath(destPath);
            Assert.AreEqual(8, loaded.chapter);
            Assert.AreEqual(22, loaded.level);
            Assert.AreEqual(99, loaded.shards);
        }
    }
}
