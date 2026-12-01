#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests.EndToEnd
{
    public sealed class DarklightFullCampaignEndToEndTests
    {
        [TearDown] public void TearDown() => Darklight.Tests.DarklightTestCleanup.ResetCampaignAndStorage();
        [UnityTest, Timeout(7500000)]
        public IEnumerator NewGameCompletesTenPhasesThroughRealInputsAndObjectives()
        {
            yield return RunIsolated(10, 4);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NewGameEarnsTheFirstCheckpointThroughRealInputs()
        {
            yield return RunIsolated(1, 1);
        }

        static IEnumerator RunIsolated(int chapter, int checkpoint)
        {
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/full-campaign-e2e", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            bool oldSilent = DarklightAutomation.Silent;
            float oldVolume = AudioListener.volume;
            bool completed = false, partial = false;
            using (DarklightProgress.IsolateStorageForTests(Path.Combine(directory, "campaign.json")))
            using (var log = new StreamWriter(Path.Combine(directory, "events.jsonl")))
            {
                try
                {
                    DarklightAutomation.Silent = true; AudioListener.volume = 0;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                    yield return null;
                    yield return DarklightCampaignEndToEnd.Run(new DarklightEndToEndOptions {
                        StopAfterChapter = chapter, StopAfterCheckpoint = checkpoint,
                        EvidenceDirectory = directory,
                        CaptureScreenshots = !Application.isBatchMode,
                        TotalTimeoutSeconds = chapter == 10 ? 7200 : 500
                    }, sample => {
                        log.WriteLine(JsonUtility.ToJson(sample)); log.Flush();
                        completed |= sample.kind == "completed";
                        partial |= sample.kind == "checkpoint";
                    });
                    Assert.That(chapter == 10 ? completed : partial, Is.True, "Required completion event missing.");
                }
                finally
                {
                    InputSystem.settings.backgroundBehavior = oldBackground;
                    InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
                    AudioListener.volume = oldVolume;
                    DarklightAutomation.Silent = oldSilent;
                }
            }
        }
    }
}
#endif

