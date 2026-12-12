using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Darklight.Tests
{
    /// <summary>
    /// HUD legibility contract: every drawn element keeps an 8 px margin inside the 640x360 frame,
    /// no text is silently wider than its own box, and the portrait shows the body that is on screen.
    /// </summary>
    public sealed class DarklightHudLegibilityPlayTests
    {
        const int Width = 640, Height = 360, Margin = 8;
        DarklightCampaign game;
        DarklightCombatLab lab;
        RectTransform hud;
        readonly Vector3[] corners = new Vector3[4];

        [UnitySetUp]
        public IEnumerator LoadCampaign()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            yield return null;
            game = DarklightCampaign.Instance;
            lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            game.Progress.checkpoint = 1;
            Call("LoadMap", 0);
            Call("Close");
            Call("CallLady");
            yield return null;
            yield return null;
            hud = lab.PixelHUD.transform.Find("HUD640x360") as RectTransform;
            Assert.That(hud, Is.Not.Null, "The 640x360 HUD root is missing.");
        }

        void Call(string name, params object[] args) =>
            typeof(DarklightCampaign).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(game, args);

        string Offender(RectTransform rect, Vector2 min, Vector2 max) =>
            $"{rect.name} spans x=[{min.x:0.0},{max.x:0.0}] y=[{min.y:0.0},{max.y:0.0}]";

        [UnityTest]
        public IEnumerator EveryDrawnElementKeepsAnEightPixelMargin()
        {
            yield return null;
            var offenders = new List<string>();
            foreach (var rect in hud.GetComponentsInChildren<RectTransform>(false))
            {
                if (!rect.gameObject.activeInHierarchy) continue;
                if (rect == hud || rect.name == "Mundo640x360") continue; // the world viewport is the frame
                var graphic = rect.GetComponent<Graphic>();
                if (graphic == null || !graphic.enabled || graphic.color.a <= .01f) continue;
                if (rect.rect.width <= .01f || rect.rect.height <= .01f) continue;
                // A clipped child is measured against its mask, not against the screen edge.
                bool clipped = false;
                for (var parent = rect.parent; parent != null && parent != hud; parent = parent.parent)
                    if (parent.GetComponent<Mask>() != null || parent.GetComponent<RectMask2D>() != null) { clipped = true; break; }
                if (clipped) continue;
                rect.GetWorldCorners(corners);
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = new Vector2(float.MinValue, float.MinValue);
                foreach (var corner in corners)
                {
                    Vector3 local = hud.InverseTransformPoint(corner);
                    var point = new Vector2(local.x - hud.rect.xMin, hud.rect.yMax - local.y);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                if (min.x < Margin - .01f || min.y < Margin - .01f ||
                    max.x > Width - Margin + .01f || max.y > Height - Margin + .01f)
                    offenders.Add(Offender(rect, min, max));
            }
            Assert.That(offenders, Is.Empty,
                "HUD elements inside the 8 px margin:\n" + string.Join("\n", offenders));
        }

        [UnityTest]
        public IEnumerator EveryTextLabelFitsInsideItsOwnBox()
        {
            yield return null;
            var offenders = new List<string>();
            foreach (var text in hud.GetComponentsInChildren<Text>(false))
            {
                if (!text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text)) continue;
                var box = text.rectTransform.rect;
                Vector2 size = text.preferredWidth > .01f
                    ? new Vector2(text.preferredWidth, text.preferredHeight)
                    : new Vector2(text.preferredWidth, text.preferredHeight);
                bool overflows = text.horizontalOverflow == HorizontalWrapMode.Overflow && size.x > box.width + .5f;
                if (overflows) offenders.Add($"{text.name} \"{text.text}\" needs {size.x:0.0} px and has {box.width:0.0}");
            }
            Assert.That(offenders, Is.Empty,
                "HUD labels that do not fit their box:\n" + string.Join("\n", offenders));
        }

        [UnityTest]
        public IEnumerator ThePortraitShowsTheBodyOnScreen()
        {
            yield return null;
            Image portrait = null;
            foreach (var image in hud.GetComponentsInChildren<Image>(true))
                if (image.name == "Fábio") { portrait = image; break; }
            Assert.That(portrait, Is.Not.Null, "HUD portrait is missing.");
            Sprite expected = game.EquippedCosmetic == 1
                ? DarklightStoriesBank.Preview
                : DarklightWeaponRedesignBank.CurrentIdle(0, 0);
            Assert.That(expected, Is.Not.Null, "The equipped body has no frontal idle art.");
            Assert.That(portrait.sprite, Is.SameAs(expected),
                "HUD portrait does not show the equipped body.");
        }
    }
}
