using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightCombatArtPresentationTests
    {
        [UnityTest]
        public IEnumerator RuaDasCinzasRendersAllFistWalksAndBothMysticInputs()
        {
            string root = DarklightTestOutput.GetDirectory("combat-art-presentation");
            string run = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(run);
            string save = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/combat-art-test", Guid.NewGuid() + ".json"));
            using var isolation = DarklightProgress.IsolateStorageForTests(save);
            bool headless = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
            void SceneReady(Scene scene, LoadSceneMode mode)
            {
                if (!headless) return;
                foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    camera.enabled = false;
            }
            SceneManager.sceneLoaded += SceneReady;
            DarklightCombatArtBuildCheck probe = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                probe = new GameObject("Combat art presentation check").AddComponent<DarklightCombatArtBuildCheck>();
                yield return probe.Run(run, captureFrames: !headless);
                string receipt = File.ReadAllText(Path.Combine(run, "combat-art.json"));
                Assert.That(receipt, Does.Contain("\"passed\": true"), receipt);
            }
            finally
            {
                SceneManager.sceneLoaded -= SceneReady;
                if (probe != null) UnityEngine.Object.Destroy(probe.gameObject);
            }
        }
    }
}


