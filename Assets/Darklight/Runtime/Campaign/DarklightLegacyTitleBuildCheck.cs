using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        const string LegacyTitleProbeFlag = "--requiem-legacy-title-check";
        static string legacyTitleProbeStage;
        static string legacyTitleProbeOutput;
        static string legacyTitleProbeError;

        [Serializable]
        sealed class LegacyTitleReceipt
        {
            public string stage, error, gpu;
            public bool success, startupLocked, startupUnlocked, victoryReached, returnedToTitle;
            public bool newCampaignSaved, unlockPreserved, navigationPassed, buttonsPassed;
            public bool graphicsChanged, graphicsReset, displayPagePassed, preferencesRestored;
            public int customShadowQuality, customShadowStrength, customActorLighting;
            public int width, height, samples, runtimeErrors;
            public float meanFps, p95FrameMs, originalMeanFps;
            public long unityAllocatedBytes;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PrepareLegacyTitleProbe()
        {
            legacyTitleProbeStage = legacyTitleProbeOutput = legacyTitleProbeError = null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, LegacyTitleProbeFlag);
            if (index < 0) return;

            DarklightAutomation.Silent = true;
            try
            {
                if (index + 2 >= args.Length)
                    throw new ArgumentException(LegacyTitleProbeFlag + " requires a stage and an output folder.");
                legacyTitleProbeOutput = Path.GetFullPath(args[index + 2]);
                Directory.CreateDirectory(legacyTitleProbeOutput);
                legacyTitleProbeStage = args[index + 1];
                if (legacyTitleProbeStage is not ("complete" or "reopen" or "reopen-new" or "legacy" or "legacy-backup" or "graphics"))
                    throw new ArgumentException("Unknown title probe stage.");

                if (Application.isEditor || Array.IndexOf(args, "--darklight-isolated-session") >= 0 ||
                    Array.IndexOf(args, "--darklight-manual-save-dir") < 0 ||
                    !DarklightProgress.HasIsolatedTestStorage)
                    throw new InvalidOperationException("Use an empty QA folder with --darklight-manual-save-dir in the Windows player.");

                string profile = Path.GetDirectoryName(DarklightProgress.Path);
                string marker = Path.Combine(profile, ".legacy-title-qa");
                if (legacyTitleProbeStage is "reopen" or "reopen-new")
                {
                    string prior = legacyTitleProbeStage == "reopen" ? "complete" : "reopen";
                    TitleProbeRequire(File.Exists(marker) && File.ReadAllText(marker) == prior &&
                        File.Exists(DarklightProgress.Path), "The preceding successful probe run must use the same QA profile.");
                }
                else
                {
                    using var items = Directory.EnumerateFileSystemEntries(profile).GetEnumerator();
                    TitleProbeRequire(!items.MoveNext(), "Choose a fresh, empty QA profile.");
                    const string oldCompletion = "{\"version\":2,\"chapter\":9,\"checkpoint\":4,\"level\":1,\"ending\":1,\"completed\":true}";
                    if (legacyTitleProbeStage == "legacy")
                        File.WriteAllText(DarklightProgress.Path, oldCompletion);
                    else if (legacyTitleProbeStage == "legacy-backup")
                    {
                        File.WriteAllText(DarklightProgress.Path + ".bak", oldCompletion);
                        File.WriteAllText(DarklightProgress.Path, "{\"version\":2,\"chapter\":0,\"level\":1}");
                    }
                }
            }
            catch (Exception error)
            {
                legacyTitleProbeError = error.ToString();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LaunchLegacyTitleProbe()
        {
            if (legacyTitleProbeStage == null && legacyTitleProbeError == null) return;
            if (legacyTitleProbeError != null || Instance == null)
            {
                string error = legacyTitleProbeError ?? "Missing campaign scene.";
                if (Directory.Exists(legacyTitleProbeOutput))
                    File.WriteAllText(Path.Combine(legacyTitleProbeOutput, "receipt.json"),
                        JsonUtility.ToJson(new LegacyTitleReceipt { stage = legacyTitleProbeStage, error = error }, true));
                Debug.LogError(error);
                Application.Quit(2);
                return;
            }
            Application.runInBackground = true;
            Instance.StartCoroutine(Instance.ObserveLegacyTitleProbe());
        }

        IEnumerator ObserveLegacyTitleProbe()
        {
            var receipt = new LegacyTitleReceipt { stage = legacyTitleProbeStage };
            void TrackError(string message, string stack, LogType type)
            {
                if (type is LogType.Error or LogType.Assert or LogType.Exception) receipt.runtimeErrors++;
            }
            Application.logMessageReceived += TrackError;
            bool graphics = receipt.stage == "graphics";
            using (var sequence = graphics ? RunGraphicsProbe(receipt) : RunLegacyTitleProbe(receipt))
            {
                while (true)
                {
                    object pause;
                    try
                    {
                        if (!sequence.MoveNext()) break;
                        pause = sequence.Current;
                    }
                    catch (Exception error)
                    {
                        receipt.error = error.ToString();
                        break;
                    }
                    yield return pause;
                }
            }
            Application.logMessageReceived -= TrackError;
            receipt.success = string.IsNullOrEmpty(receipt.error) && receipt.runtimeErrors == 0 &&
                (!graphics || receipt.preferencesRestored);
            if (receipt.success && (receipt.stage is "complete" or "reopen"))
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(DarklightProgress.Path), ".legacy-title-qa"), receipt.stage);
            File.WriteAllText(TitleProbeFile("receipt.json"), JsonUtility.ToJson(receipt, true));
            Application.Quit(receipt.success ? 0 : 2);
        }

        System.Collections.Generic.IEnumerator<object> RunLegacyTitleProbe(LegacyTitleReceipt receipt)
        {
            float deadline = Time.realtimeSinceStartup + 60;
            while (!SplashReady() && Time.realtimeSinceStartup < deadline) yield return null;
            TitleProbeRequire(SplashReady(), "Timed out waiting for the main menu.");
            yield return new WaitForSecondsRealtime(.75f);

            bool newProfile = receipt.stage == "complete";
            TitleProbeRequire(panel == "Main", "Expected the main menu after startup.");
            TitleProbeRequire(DarklightProgress.LegacyTitleUnlocked == !newProfile && LegacyTitleVisible() == !newProfile,
                "Startup menu art does not match the saved unlock state.");
            receipt.startupLocked = newProfile;
            receipt.startupUnlocked = !newProfile;
            string[] originalButtons = MainButtonLabels();
            TitleProbeRequire(originalButtons.Length >= 8 && originalButtons[0] == "CONTINUAR" &&
                originalButtons[1] == "NOVO JOGO" && buttons[0].enabled == (DarklightProgress.Load() != null),
                "Main menu buttons or Continue availability changed.");

            if (newProfile)
            {
                DarklightNativeCapture.Screen(TitleProbeFile("menu-before.png"));
                yield return new WaitForSecondsRealtime(.75f);
                float before = Time.realtimeSinceStartup;
                int originalFrames = 0;
                while (Time.realtimeSinceStartup - before < 4)
                {
                    yield return null;
                    originalFrames++;
                }
                receipt.originalMeanFps = originalFrames / (Time.realtimeSinceStartup - before);
                PreviewChapter(DarklightStory.Chapters.Length - 1);
                Progress.checkpoint = 4;
                Progress.Save();
                Open("Main");
                yield return new WaitForSecondsRealtime(.35f);
                DarklightNativeCapture.Screen(TitleProbeFile("menu-cracks.png"));
                TitleProbeRequire(!DarklightProgress.LegacyTitleUnlocked, "The last chapter alone unlocked title art.");
                Finish(1);
                TitleProbeRequire(panel == "Victory" && DarklightProgress.Load()?.completed == true &&
                    DarklightProgress.LegacyTitleUnlocked && !LegacyTitleVisible(), "Finishing did not save the unlock or open Victory.");
                receipt.victoryReached = true;
                Activate(FindTitleProbeButton("MENU PRINCIPAL"));
                TitleProbeRequire(panel == "Main" && LegacyTitleVisible(), "Returning from Victory did not reveal the new title.");
                receipt.returnedToTitle = true;
                receipt.buttonsPassed = EqualButtonLabels(originalButtons, MainButtonLabels()) && buttons[0].enabled;
                TitleProbeRequire(receipt.buttonsPassed, "The main menu changed its button list after campaign completion.");
                yield return new WaitForSecondsRealtime(.75f);
                DarklightNativeCapture.Screen(TitleProbeFile("menu-shatter.png"));
                yield return new WaitForSecondsRealtime(1.25f);
                DarklightNativeCapture.Screen(TitleProbeFile("menu-after.png"));
            }
            else
            {
                DarklightNativeCapture.Screen(TitleProbeFile("menu-reopened.png"));
                receipt.buttonsPassed = true;
            }

            int oldSelection = selection;
            MoveSelection(1);
            TitleProbeRequire(selection != oldSelection && buttons[selection].enabled, "Navigation did not reach an enabled main-menu button.");
            Activate(FindTitleProbeButton("CONFIGURAÇÕES"));
            TitleProbeRequire(panel == "Options", "Settings button did not open its panel.");
            Activate(FindTitleProbeButton("VOLTAR"));
            TitleProbeRequire(panel == "Main" && LegacyTitleVisible(), "The Settings back button did not restore the unlocked title.");
            receipt.navigationPassed = true;

            // Measure the regular player loop with the visual active, after the menu settles.
            yield return new WaitForSecondsRealtime(1);
            var frames = new float[1024];
            float start = Time.realtimeSinceStartup;
            while (receipt.samples < frames.Length && Time.realtimeSinceStartup - start < 4)
            {
                yield return null;
                frames[receipt.samples++] = Time.unscaledDeltaTime * 1000;
            }
            TitleProbeRequire(receipt.samples > 0 && LegacyTitleVisible(), "No live frames of the alternate title were measured.");
            TitleProbeRequire(gameLogo != null && gameLogo.isActiveAndEnabled && gameLogo.sprite != null,
                "The original title logo is missing.");
            float elapsed = Time.realtimeSinceStartup - start;
            Array.Sort(frames, 0, receipt.samples);
            receipt.meanFps = receipt.samples / Mathf.Max(.001f, elapsed);
            receipt.p95FrameMs = frames[Mathf.Clamp(Mathf.CeilToInt(receipt.samples*.95f)-1, 0, receipt.samples-1)];
            receipt.unityAllocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
            receipt.width = Screen.width;
            receipt.height = Screen.height;
            receipt.gpu = SystemInfo.graphicsDeviceName;

            if (receipt.stage == "reopen")
            {
                Activate(FindTitleProbeButton("NOVO JOGO"));
                TitleProbeRequire(panel == "Difficulty", "The new-game button did not open difficulty selection.");
                Activate(0);
                TitleProbeRequire(panel == "ConfirmNew", "A completed save did not receive the new-game confirmation.");
                Activate(FindTitleProbeButton("INICIAR CAMPANHA"));
                deadline = Time.realtimeSinceStartup + 90;
                while ((PhaseLoading || screenTransitionBusy || panel != "Dialogue") &&
                    Time.realtimeSinceStartup < deadline) yield return null;
                var freshSave = DarklightProgress.Load();
                TitleProbeRequire(panel == "Dialogue" && freshSave != null && !freshSave.completed &&
                    freshSave.chapter == 0 && JsonUtility.ToJson(freshSave).Contains("\"legacyTitleUnlocked\":true"),
                    "The new campaign did not save the historical title unlock.");
                receipt.newCampaignSaved = true;
                Open("Main");
                TitleProbeRequire(DarklightProgress.LegacyTitleUnlocked && LegacyTitleVisible(), "New Game removed the alternate title.");
                receipt.unlockPreserved = true;
                yield return new WaitForSecondsRealtime(.75f);
                DarklightNativeCapture.Screen(TitleProbeFile("menu-after-new-game.png"));
            }
            else if (receipt.stage == "reopen-new")
            {
                TitleProbeRequire(DarklightProgress.Load()?.completed == false && DarklightProgress.LegacyTitleUnlocked,
                    "The current unfinished campaign did not retain its historical title unlock.");
                receipt.unlockPreserved = true;
            }
        }

        static readonly string[] ProbedGraphicsKeys =
        {
            "Darklight.ShadowQuality", "Darklight.ShadowStrength", "Darklight.ActorLighting",
            "Darklight.VisualQuality", "Darklight.Atmosphere", DarklightParticleSettings.PreferenceKey
        };

        System.Collections.Generic.IEnumerator<object> RunGraphicsProbe(LegacyTitleReceipt receipt)
        {
            float deadline = Time.realtimeSinceStartup + 60;
            while (!SplashReady() && Time.realtimeSinceStartup < deadline) yield return null;
            TitleProbeRequire(SplashReady(), "Timed out waiting for the options entry point.");
            yield return new WaitForSecondsRealtime(.75f);

            var original = Array.ConvertAll(ProbedGraphicsKeys,
                key => (present: PlayerPrefs.HasKey(key), value: PlayerPrefs.GetInt(key)));
            bool restored = false;
            void RestoreGraphics()
            {
                if (restored) return;
                for (int i = 0; i < original.Length; i++)
                {
                    string key = ProbedGraphicsKeys[i];
                    if (original[i].present) PlayerPrefs.SetInt(key, original[i].value);
                    else PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
                bool matches = true;
                for (int i = 0; i < original.Length; i++)
                {
                    string key = ProbedGraphicsKeys[i];
                    matches &= PlayerPrefs.HasKey(key) == original[i].present &&
                        (!original[i].present || PlayerPrefs.GetInt(key) == original[i].value);
                }
                receipt.preferencesRestored = matches;
                restored = matches;
            }

            Application.quitting += RestoreGraphics;
            try
            {
                Activate(FindTitleProbeButton("CONFIGURAÇÕES"));
                TitleProbeRequire(panel == "Options", "Could not open Settings.");
                Activate(FindTitleProbeButton("VÍDEO"));
                yield return null;
                int profile = FindTitleProbeButtonByPrefix("PERFIL GRÁFICO:");
                DarklightNativeCapture.Screen(TitleProbeFile("graphics-before.png"));

                int originalPreset = DarklightRemaster.QualityLevel;
                Activate(profile);
                TitleProbeRequire(DarklightRemaster.QualityLevel != originalPreset && !DarklightRemaster.CustomGraphics,
                    "The graphical profile did not switch to another preset.");
                int shadows = DarklightRemaster.ShadowQuality;
                int strength = DarklightRemaster.ShadowStrength;
                int lighting = DarklightRemaster.ActorLighting;
                int atmosphere = PlayerPrefs.GetInt("Darklight.Atmosphere", 1);

                Activate(FindTitleProbeButtonByPrefix("SOMBRAS:"));
                TitleProbeRequire(DarklightRemaster.ShadowQuality != shadows, "Shadow quality did not change.");
                AdjustGraphicsWithDirection("INTENSIDADE DAS SOMBRAS:", -1);
                TitleProbeRequire(DarklightRemaster.ShadowStrength != strength, "Shadow strength did not change.");
                AdjustGraphicsWithDirection("ILUMINAÇÃO DOS PERSONAGENS:", -1);
                TitleProbeRequire(DarklightRemaster.ActorLighting != lighting, "Character lighting did not change.");
                Activate(FindTitleProbeButtonByPrefix("ATMOSFERA:"));
                TitleProbeRequire(PlayerPrefs.GetInt("Darklight.Atmosphere", 1) != atmosphere, "Atmosphere toggle did not change.");
                int previousDensity = DarklightParticleSettings.Density;
                AdjustGraphicsWithDirection("DENSIDADE DAS PARTÍCULAS:", -1);
                int density = (previousDensity + 3) % 4;
                TitleProbeRequire(DarklightParticleSettings.Density == density &&
                    PlayerPrefs.GetInt(DarklightParticleSettings.PreferenceKey, -1) == density,
                    "Particle density did not change and save.");

                receipt.customShadowQuality = DarklightRemaster.ShadowQuality;
                receipt.customShadowStrength = DarklightRemaster.ShadowStrength;
                receipt.customActorLighting = DarklightRemaster.ActorLighting;
                TitleProbeRequire(DarklightRemaster.CustomGraphics &&
                    buttons[FindTitleProbeButtonByPrefix("PERFIL GRÁFICO:")].text.text.Contains("PERSONALIZADO"),
                    "The graphics menu did not show the custom profile.");
                receipt.graphicsChanged = true;
                yield return null;
                DarklightNativeCapture.Screen(TitleProbeFile("graphics-custom.png"));

                Activate(FindTitleProbeButton("AJUSTES DE TELA"));
                FindTitleProbeButtonByPrefix("TELA:");
                FindTitleProbeButtonByPrefix("RESOLUCAO:");
                yield return null;
                DarklightNativeCapture.Screen(TitleProbeFile("graphics-display.png"));
                Activate(FindTitleProbeButton("AJUSTES GRÁFICOS"));
                receipt.displayPagePassed = DarklightRemaster.CustomGraphics &&
                    DarklightRemaster.ShadowQuality == receipt.customShadowQuality &&
                    DarklightRemaster.ShadowStrength == receipt.customShadowStrength &&
                    DarklightRemaster.ActorLighting == receipt.customActorLighting &&
                    DarklightParticleSettings.Density == density;
                TitleProbeRequire(receipt.displayPagePassed, "Navigating to display settings lost custom graphics settings.");

                Activate(FindTitleProbeButton("RESTAURAR PADRÕES GRÁFICOS"));
                TitleProbeRequire(!DarklightRemaster.CustomGraphics &&
                    DarklightRemaster.QualityLevel == 2 && DarklightRemaster.ShadowQuality == DarklightRemaster.QualityLevel &&
                    DarklightRemaster.ShadowStrength == 100 && DarklightRemaster.ActorLighting == 100 &&
                    PlayerPrefs.GetInt("Darklight.Atmosphere", 1) == 1 &&
                    DarklightParticleSettings.Density == DarklightParticleSettings.DefaultDensity &&
                    !buttons[FindTitleProbeButtonByPrefix("PERFIL GRÁFICO:")].text.text.Contains("PERSONALIZADO"),
                    "Reset did not restore preset graphics settings.");
                receipt.graphicsReset = true;
                yield return null;
                DarklightNativeCapture.Screen(TitleProbeFile("graphics-restored.png"));
                Activate(FindTitleProbeButton("VOLTAR"));
                receipt.navigationPassed = panel == "Main";
                TitleProbeRequire(receipt.navigationPassed, "Leaving Settings did not return to the main menu.");
            }
            finally
            {
                Application.quitting -= RestoreGraphics;
                RestoreGraphics();
            }
        }

        void AdjustGraphicsWithDirection(string label, int direction)
        {
            int previousDirection = settingsDirection;
            try
            {
                settingsDirection = direction;
                Activate(FindTitleProbeButtonByPrefix(label));
            }
            finally { settingsDirection = previousDirection; }
        }

        int FindTitleProbeButtonByPrefix(string label)
        {
            int index = buttons.FindIndex(button => button.enabled &&
                button.text.text.StartsWith(label, StringComparison.OrdinalIgnoreCase));
            if (index < 0) throw new InvalidOperationException("Missing enabled graphics control " + label);
            return index;
        }

        bool SplashReady() => UnityEngine.Rendering.SplashScreen.isFinished && panel == "Main" &&
            overlay != null && lab != null && lab.WorldCamera != null && lab.WorldCamera.targetTexture != null;

        bool LegacyTitleVisible()
        {
            foreach (Transform child in overlay.GetComponentsInChildren<Transform>(true))
                if (child.name == "ArvoreDoLegado" && child.gameObject.activeInHierarchy) return true;
            return false;
        }

        string[] MainButtonLabels() => buttons.ConvertAll(button => button.text.text).ToArray();
        static bool EqualButtonLabels(string[] first, string[] second)
        {
            if (first.Length != second.Length) return false;
            for (int i = 0; i < first.Length; i++)
                if (first[i] != second[i]) return false;
            return true;
        }

        int FindTitleProbeButton(string label)
        {
            int index = buttons.FindIndex(button => button.enabled && string.Equals(button.text.text, label, StringComparison.OrdinalIgnoreCase));
            if (index < 0) throw new InvalidOperationException("Missing enabled menu button " + label);
            return index;
        }

        static void TitleProbeRequire(bool condition, string error)
        {
            if (!condition) throw new InvalidOperationException(error);
        }

        static string TitleProbeFile(string file) => Path.Combine(legacyTitleProbeOutput, file);
    }
}
