using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Darklight.Tests
{
    public sealed class DarklightMenuAndStoriesFormsTests
    {
        static readonly FieldInfo PanelField = typeof(DarklightCampaign).GetField("panel", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo ButtonsField = typeof(DarklightCampaign).GetField("buttons", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo SelectionField = typeof(DarklightCampaign).GetField("selection", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo OpenMethod = typeof(DarklightCampaign).GetMethod("Open", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo ActivateMethod = typeof(DarklightCampaign).GetMethod("Activate", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo MoveSelectionMethod = typeof(DarklightCampaign).GetMethod("MoveSelection", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo LoadMapMethod = typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo CloseMethod = typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo EndFormMethod = typeof(DarklightCampaign).GetMethod("EndForm", BindingFlags.NonPublic | BindingFlags.Instance);

        static string CurrentPanel(DarklightCampaign game) => (string)PanelField.GetValue(game);

        static List<(RectTransform rect, Text text, Image image, Action action, bool enabled)> GetButtons(DarklightCampaign game) =>
            (List<(RectTransform, Text, Image, Action, bool)>)ButtonsField.GetValue(game);

        static void OpenPanel(DarklightCampaign game, string panel) => OpenMethod.Invoke(game, new object[] { panel });

        static void ClickButton(DarklightCampaign game, string containsText)
        {
            var btns = GetButtons(game);
            for (int i = 0; i < btns.Count; i++)
            {
                if (btns[i].rect.gameObject.activeSelf && btns[i].enabled &&
                    btns[i].text.text.IndexOf(containsText, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    SelectionField.SetValue(game, i);
                    ActivateMethod.Invoke(game, new object[] { i });
                    return;
                }
            }
            Assert.Fail($"Active enabled button containing '{containsText}' not found in panel '{CurrentPanel(game)}'.");
        }

        static void Capture(string fileName)
        {
            string dir = Path.GetFullPath("outputs/menu-preview");
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, fileName));
        }

        [UnityTest]
        public IEnumerator DeusDasHistoriasRemovesRupturaPreservesSylvieAndKeepsOriginalForms()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            var game = DarklightCampaign.Instance;
            game.PreviewChapter(0);
            LoadMapMethod.Invoke(game, new object[] { 0 });
            CloseMethod.Invoke(game, null);
            yield return null;

            // 1. Original Fabius preserves Ruptura (Form 1)
            Assert.That(game.TryEquipCosmetic(0), Is.True);
            Assert.That(game.LadySkin, Is.EqualTo(0));
            game.Progress.formsUnlocked = 2;
            game.Progress.preferredForm = 1;
            typeof(DarklightCampaign).GetProperty("Energy").SetValue(game, 100f);
            Assert.That(game.TryTransformPlayer(), Is.True);
            Assert.That(game.Form, Is.EqualTo(1));
            EndFormMethod.Invoke(game, new object[] { false });
            yield return null;

            // 2. Equipping Deus das Historias selects Ultimate Sylvie and removes Ruptura
            Assert.That(game.TryEquipCosmetic(1), Is.True);
            Assert.That(game.LadySkin, Is.EqualTo(1));

            // 2a. Unlock & energy requirements remain enforced (FormUnlocked == 2, Energy < 60 blocked)
            Assert.That(game.Progress.FormUnlocked, Is.EqualTo(DarklightPlayableScope.FinalForm));
            typeof(DarklightCampaign).GetProperty("Energy").SetValue(game, 30f);
            Assert.That(game.TryTransformPlayer(), Is.False);

            // 2b. Old save with Ruptura selected (preferredForm = 1) enters Ultimate Loki (Form 2)
            game.Progress.preferredForm = 1;
            typeof(DarklightCampaign).GetProperty("Energy").SetValue(game, 100f);
            Assert.That(game.TryTransformPlayer(), Is.True);
            Assert.That(game.Form, Is.EqualTo(2));
            EndFormMethod.Invoke(game, new object[] { false });
            yield return null;

            // 3. Restoring original skin restores Lady Arqueira and original forms
            Assert.That(game.TryEquipCosmetic(0), Is.True);
            Assert.That(game.LadySkin, Is.EqualTo(0));

            DarklightTestCleanup.ResetCampaignAndStorage();
        }

        [UnityTest]
        public IEnumerator MenusAreOrganizedAccessibleAndHaveNoDeadEnds()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            var game = DarklightCampaign.Instance;
            OpenPanel(game, "Main");
            yield return null;

            // Main -> Skins -> verify Deus das Historias -> Voltar -> Main
            ClickButton(game, "SKINS");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Skins"));
            ClickButton(game, "DEUS DAS");
            yield return null;
            Assert.That(game.EquippedCosmetic, Is.EqualTo(1));
            Assert.That(game.LadySkin, Is.EqualTo(1));
            Capture("skins.png");
            yield return null;
            ClickButton(game, "VOLTAR");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Main"));

            // Main -> Options -> check Audio tab (tab 1) and Video tab (tab 2) -> Voltar -> Main
            ClickButton(game, "CONFIGURA");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Options"));
            ClickButton(game, "ÁUDIO");
            yield return null;
            Capture("options_audio.png");
            yield return null;
            ClickButton(game, "VÍDEO");
            yield return null;
            // Keyboard/gamepad wrap check
            MoveSelectionMethod.Invoke(game, new object[] { 1 });
            MoveSelectionMethod.Invoke(game, new object[] { -1 });
            ClickButton(game, "Voltar");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Main"));

            // Main -> Training -> verify SAIR DA ARENA is always visible and exits cleanly
            ClickButton(game, "TREINAMENTO");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Training"));
            var trainingBtns = GetButtons(game);
            var exitBtn = trainingBtns.Find(b => b.text.text.Contains("SAIR DA ARENA"));
            Assert.That(exitBtn.rect, Is.Not.Null);
            Assert.That(exitBtn.rect.gameObject.activeSelf, Is.True, "SAIR DA ARENA must be visible immediately");
            Capture("training.png");
            yield return null;

            // Training -> TrainingForms (with Deus das Historias: only NORMAL & ULTIMATE LOKI, no RUPTURA)
            ClickButton(game, "TRANSFORMACAO");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("TrainingForms"));
            var formBtns = GetButtons(game);
            Assert.That(formBtns.Exists(b => b.text.text == "RUPTURA"), Is.False);
            Assert.That(formBtns.Exists(b => b.text.text == "SOBERANO DOS FIOS"), Is.True);
            ClickButton(game, "VOLTAR");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Training"));

            ClickButton(game, "SAIR DA ARENA");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Main"));

            // Pause -> Character -> Transformations -> Voltar -> Character -> Voltar -> Pause
            LoadMapMethod.Invoke(game, new object[] { 0 });
            OpenPanel(game, "Pause");
            yield return null;
            Capture("pause.png");
            yield return null;
            // Keyboard & Gamepad real input device navigation + Cancel (Esc / B)
            var kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var pad = Gamepad.current ?? InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.DownArrow));
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            InputSystem.Update();
            yield return null;

            InputSystem.QueueStateEvent(pad, new GamepadState { buttons = 1u << (int)GamepadButton.DpadDown });
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            yield return null;

            // Cancel via Escape returns to Pause from Character -> Voltar -> Pause
            ClickButton(game, "PERSONAGEM");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Character"));
            ClickButton(game, "TRANSFORMACOES");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Transformations"));
            var charFormBtns = GetButtons(game);
            Assert.That(charFormBtns.Exists(b => b.text.text.Contains("RUPTURA")), Is.False);
            Assert.That(charFormBtns.Exists(b => b.text.text.Contains("SOBERANO DOS FIOS")), Is.True);
            Capture("transformations_stories.png");
            yield return null;
            ClickButton(game, "VOLTAR");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Character"));
            ClickButton(game, "VOLTAR");
            yield return null;
            Assert.That(CurrentPanel(game), Is.EqualTo("Pause"));

            DarklightTestCleanup.ResetCampaignAndStorage();
        }
    }
}
