#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Darklight.Tests
{
    public sealed class DarklightHUDIsolation1080Tests
    {
        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator CaptureNative1080IsolationComparison()
        {
            string session = Path.Combine(Application.dataPath, "../work/hud-isolation-tests", Guid.NewGuid().ToString());
            string save = Path.Combine(session, "save.json");
            using var storage = DarklightProgress.IsolateStorageForTests(save);
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../qa0665/HUD_Isolation"));
            Directory.CreateDirectory(output);

            bool silent = DarklightAutomation.Silent, pause = AudioListener.pause;
            float volume = AudioListener.volume;
            try
            {
                DarklightAutomation.Silent = true; AudioListener.pause = true; AudioListener.volume = 0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null; yield return null;

                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                for (int i = 0; i < 240 && (game.Map == null || string.IsNullOrEmpty(game.LevelRootName)); i++) yield return null;
                for (int i = 0; i < 400 && ((bool)typeof(DarklightCampaign).GetField("phaseLoading", Hidden).GetValue(game) || (bool)typeof(DarklightCampaign).GetField("screenTransitionBusy", Hidden).GetValue(game)); i++) yield return null;

                game.StartWinterPrologue();
                yield return null; yield return null; yield return null;
                game.WinterPrologue.Teleport(DarklightWinterPrologue.Pixel(720, 580));
                game.WinterPrologue.Interact();
                yield return null; yield return null;

                // Render fixed HUD at true 1920x1080 (NO resize, native FrameSession(1920, 1080))
                Capture1080(Path.Combine(output, "03-hud-after-1920x1080.png"));

                // 2) Create independent ScreenSpace-like 1920x1080 diagnostic Canvas on layer 5
                var diagGo = new GameObject("DiagNative1080");
                var diagCanvas = diagGo.AddComponent<Canvas>();
                diagCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                diagCanvas.planeDistance = 0.5f;
                diagCanvas.sortingOrder = 500;
                var camGo = new GameObject("DiagCam1080");
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.cullingMask = 1 << 5;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f, 1f);
                cam.allowHDR = false;
                cam.allowMSAA = false;
                diagCanvas.worldCamera = cam;
                diagGo.layer = 5;

                RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
                {
                    var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                    r.gameObject.layer = 5;
                    r.SetParent(parent, false);
                    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
                    r.anchoredPosition = new Vector2(x, -y);
                    r.sizeDelta = new Vector2(w, h);
                    return r;
                }

                var panelRect = Box(diagGo.transform, "DiagPanel", 60, 60, 680, 260);
                var panelImg = panelRect.gameObject.AddComponent<Image>();
                DarklightHUD4Bank.ApplyPanel(panelImg);
                panelImg.pixelsPerUnitMultiplier = 0.5f;

                var portraitRect = Box(panelRect, "DiagPortrait", 24, 34, 144, 144);
                var portraitImg = portraitRect.gameObject.AddComponent<Image>();
                portraitImg.sprite = DarklightCampaign.SkinFace(0, 0);
                portraitImg.preserveAspect = true;
                portraitImg.material = null;

                var barFrameRect = Box(panelRect, "DiagBarFrame", 190, 82, 420, 35);
                var barFrameImg = barFrameRect.gameObject.AddComponent<Image>();
                barFrameImg.sprite = DarklightHUD4Bank.BarFrameHealth;
                barFrameImg.material = null;

                var barFillRect = Box(panelRect, "DiagBarFill", 190, 82, 420, 35);
                var barFillImg = barFillRect.gameObject.AddComponent<Image>();
                barFillImg.sprite = DarklightHUD4Bank.BarFillHealth;
                barFillImg.type = Image.Type.Filled;
                barFillImg.fillMethod = Image.FillMethod.Horizontal;
                barFillImg.fillAmount = 0.78f;
                barFillImg.material = null;

                var iconRect = Box(panelRect, "DiagWaveIcon", 190, 134, 54, 54);
                var iconImg = iconRect.gameObject.AddComponent<Image>();
                iconImg.sprite = DarklightHUD4Bank.WaveVortex;
                iconImg.preserveAspect = true;
                iconImg.material = null;

                var pixelify = Resources.Load<Font>("Darklight/Fonts/PixelifySans");
                if (pixelify != null && pixelify.material != null && pixelify.material.mainTexture != null)
                    pixelify.material.mainTexture.filterMode = FilterMode.Bilinear;

                Text DiagText(string label, float x, float y, float w, float h, int size, Color color)
                {
                    var tr = Box(panelRect, "T_" + label, x, y, w, h);
                    var t = tr.gameObject.AddComponent<Text>();
                    t.font = pixelify;
                    t.fontSize = size;
                    t.text = label;
                    t.color = color;
                    t.alignment = TextAnchor.MiddleLeft;
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    var sh = tr.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0, 0, 0, 0.85f);
                    sh.effectDistance = new Vector2(2, -2);
                    return t;
                }

                DiagText("FABIUS  •  100 / 100 HP  (NATIVO 1920x1080)", 190, 26, 460, 44, 28, new Color(1f, 0.86f, 0.60f));
                DiagText("ONDA DO VÉU  •  FUNDAÇÕES 3/3 VESTÍGIOS", 260, 138, 400, 44, 22, Color.white);
                DiagText("PORTUGUÊS: ÁÃÇÉÊÍÓÔÕÚ  —  Sem escala 640x360!", 24, 198, 630, 44, 22, new Color(0.75f, 0.96f, 0.88f));

                var rt = new RenderTexture(1920, 1080, 24) { filterMode = FilterMode.Point, antiAliasing = 1 };
                rt.Create();
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                DarklightNativeCapture.Render(cam, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(output, "02-isolation-native-1920x1080.png"), tex.EncodeToPNG());
                RenderTexture.active = prev;
                cam.targetTexture = null;
                rt.Release();
                Object.Destroy(rt);
                Object.Destroy(tex);
                Object.Destroy(camGo);
                Object.Destroy(diagGo);

                File.WriteAllText(Path.Combine(output, "report.txt"),
                    $"worldRT={lab.WorldCamera.targetTexture?.width}x{lab.WorldCamera.targetTexture?.height}\n" +
                    $"canvasMode={lab.PixelHUD.canvas.renderMode}\n" +
                    $"canvasScale={lab.PixelHUD.canvas.scaleFactor}\n" +
                    $"scalerScale={lab.PixelHUD.scaler.scaleFactor}\n" +
                    $"scalerMode={lab.PixelHUD.scaler.uiScaleMode}\n" +
                    $"fontFilter={(pixelify?.material?.mainTexture != null ? pixelify.material.mainTexture.filterMode.ToString() : "null")}\n");
            }
            finally
            {
                DarklightAutomation.Silent = silent; AudioListener.pause = pause; AudioListener.volume = volume;
            }
        }

        static void Capture1080(string path)
        {
            var prev = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                using var session = new DarklightNativeCapture.FrameSession(1920, 1080);
                session.RenderFrame();
                RenderTexture.active = session.Target;
                tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = prev;
                if (tex != null) Object.Destroy(tex);
            }
        }
    }
}
#endif
