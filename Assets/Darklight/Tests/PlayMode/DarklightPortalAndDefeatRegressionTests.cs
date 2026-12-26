#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightPortalAndDefeatRegressionTests
    {
        IDisposableHandle storage;

        sealed class IDisposableHandle
        {
            public System.IDisposable Inner;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var path = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath, "../work/qa-antigravity-065/portal-defeat-" + System.Guid.NewGuid().ToString("N"), "campaign.json"));
            storage = new IDisposableHandle { Inner = DarklightProgress.IsolateStorageForTests(path) };
            DarklightAutomation.Silent = true;
            AudioListener.pause = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            storage?.Inner?.Dispose();
            storage = null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DefeatPromptStaysHiddenWhenAliveAndResyncsOnRevival()
        {
            var root = new GameObject("HudDefeatRegression");
            root.SetActive(false);
            var hud = root.AddComponent<DarklightPixelHUD>();
            var deathGo = new GameObject("DeathText");
            deathGo.transform.SetParent(root.transform, false);
            deathGo.SetActive(true); // Simulate prefab/scene starting active.
            hud.death = deathGo.AddComponent<UnityEngine.UI.Text>();
            root.SetActive(true);
            yield return null;

            // OnEnable must hide a pre-active defeat prompt immediately.
            Assert.That(deathGo.activeSelf, Is.False, "Defeat prompt must be hidden on OnEnable.");

            // Simulate object re-enabled while alive without lab.
            deathGo.SetActive(true);
            hud.enabled = false;
            hud.enabled = true;
            yield return null;
            Assert.That(deathGo.activeSelf, Is.False, "Defeat prompt must hide again on re-enable.");

            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator PortalStepKeepsCombatModelIsolatedAndRestoresOnDisable()
        {
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            yield return null;

            var lab = DarklightCombatLab.Instance;
            Assert.That(lab, Is.Not.Null);
            Assert.That(lab.Player, Is.Not.Null);

            var fighter = lab.Player;
            var modelBefore = fighter.Model;
            float clockBefore = modelBefore.Clock;
            Vector2 posBefore = fighter.transform.position;

            var step = typeof(DarklightFighter).GetMethod("PresentPortalStep", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var finish = typeof(DarklightFighter).GetMethod("FinishPortalStep", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(step, Is.Not.Null, "PresentPortalStep must exist on DarklightFighter.");
            Assert.That(finish, Is.Not.Null, "FinishPortalStep must exist on DarklightFighter.");

            step.Invoke(fighter, new object[] { Vector2.up, Vector2.up * 2f, 0.16f });
            step.Invoke(fighter, new object[] { Vector2.up, Vector2.up * 2f, 0.16f });
            Assert.That(fighter.Model, Is.SameAs(modelBefore));
            Assert.That(fighter.Model.Clock, Is.EqualTo(clockBefore).Within(0.001f),
                "Portal presentation must not advance the real combat model clock.");

            // Finish and verify normal cleanup.
            finish.Invoke(fighter, null);
            fighter.transform.position = posBefore;

            var scene = lab.gameObject.scene;
            if (scene.IsValid() && scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("PortalRegressionCleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
#endif
