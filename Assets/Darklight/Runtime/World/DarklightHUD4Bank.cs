using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    /// <summary>
    /// Lossless point-filtered sprite loader for HUD Evolution 4.0 assets.
    /// Guarantees razor-sharp pixels on both Windows and Android regardless of importer defaults.
    /// </summary>
    public static class DarklightHUD4Bank
    {
        static readonly Dictionary<string, Sprite> cache = new();

        public static Sprite Load(string name, Vector4 border = default)
        {
            if (cache.TryGetValue(name, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>("Darklight/HUD4/" + name);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = "HUD4_" + name;
            cache[name] = sprite;
            return sprite;
        }

        public static Sprite PanelFrame => Load("PanelFrame", new Vector4(6, 6, 6, 6));
        public static Sprite KeyChip => Load("KeyChip", new Vector4(4, 4, 4, 4));
        public static Sprite BarFrameHealth => Load("BarFrameHealth");
        public static Sprite BarFillHealth => Load("BarFillHealth");
        public static Sprite BarFrameBlood => Load("BarFrameBlood");
        public static Sprite BarFillBlood => Load("BarFillBlood");
        public static Sprite CrownRuby => Load("CrownRuby");
        public static Sprite VestigeGemOn => Load("VestigeGemOn");
        public static Sprite VestigeGemOff => Load("VestigeGemOff");
        public static Sprite WaveVortex => Load("WaveVortex");
        public static Sprite KeyGold => Load("KeyGold");

        public static void ApplyPanel(Image image, Color? tint = null)
        {
            if (image == null) return;
            var sp = PanelFrame;
            if (sp == null) return;
            image.sprite = sp;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = tint ?? Color.white;
            image.material = null;
        }

        public static void ApplyKey(Image image)
        {
            if (image == null) return;
            var sp = KeyChip;
            if (sp == null) return;
            image.sprite = sp;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = Color.white;
            image.material = null;
        }

        sealed class TextSampling
        {
            public int factor;
            public Vector2 logicalSizeDelta;
        }
        // Weak keys avoid retaining destroyed menu labels after repeated panel rebuilds.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Text, TextSampling> sampledTexts = new();

        public static int SamplingFactor(Text text) => text != null && sampledTexts.TryGetValue(text, out var state) ? state.factor : 1;

        public static void SetLogicalFontSize(Text text, int logicalSize)
        {
            if (text != null) text.fontSize = Mathf.Max(1, logicalSize) * SamplingFactor(text);
        }

        public static void SetLogicalBestFit(Text text, int min, int max)
        {
            if (text == null) return;
            int factor = SamplingFactor(text);
            text.resizeTextMinSize = Mathf.Max(1, min) * factor;
            text.resizeTextMaxSize = Mathf.Max(Mathf.Max(1, min), max) * factor;
        }

        public static void SetLogicalScale(RectTransform rect, Vector3 scale)
        {
            if (rect == null) return;
            rect.localScale = scale / SamplingFactor(rect.GetComponent<Text>());
        }

        /// <summary>Logical sizeDelta, including stretched-anchor space, before inverse text scaling.</summary>
        public static void SetLogicalSizeDelta(RectTransform rect, Vector2 size)
        {
            if (rect == null) return;
            var text = rect.GetComponent<Text>();
            int factor = SamplingFactor(text);
            if (text != null && sampledTexts.TryGetValue(text, out var state)) state.logicalSizeDelta = size;
            var parent = rect.parent as RectTransform;
            var span = parent == null ? Vector2.zero : Vector2.Scale(parent.rect.size, rect.anchorMax - rect.anchorMin);
            rect.sizeDelta = size * factor + span * (factor - 1);
        }

        public static void RefreshTextLayout(Text text)
        {
            if (text != null && sampledTexts.TryGetValue(text, out var state))
                SetLogicalSizeDelta(text.rectTransform, state.logicalSizeDelta);
        }

        public static void RefreshTextLayouts(Transform root)
        {
            if (root == null) return;
            foreach (var text in root.GetComponentsInChildren<Text>(true)) RefreshTextLayout(text);
        }

        /// <summary>
        /// Rasterizes at 3x while retaining logical bounds, pivot, anchors, wrapping and spacing.
        /// Layout mutations after this call must use the logical setters above.
        /// </summary>
        public static void SharpenText(Text text, int factor = 3)
        {
            if (text == null || factor <= 1 || sampledTexts.TryGetValue(text, out _)) return;
            var rect = text.rectTransform;
            var size = rect.sizeDelta;
            var scale = rect.localScale;
            int fontSize = text.fontSize, min = text.resizeTextMinSize, max = text.resizeTextMaxSize;
            sampledTexts.Add(text, new TextSampling { factor = factor });
            SetLogicalSizeDelta(rect, size);
            SetLogicalScale(rect, scale);
            SetLogicalFontSize(text, fontSize);
            SetLogicalBestFit(text, min, max);
            foreach (var shadow in text.GetComponents<Shadow>()) shadow.effectDistance *= factor;
            // Dynamic font atlases are shared. Never let world/HUD point filtering override them.
            if (text.font != null && text.font.material != null && text.font.material.mainTexture != null)
                text.font.material.mainTexture.filterMode = FilterMode.Bilinear;
        }

        public static void SharpenAllTexts(Transform root, int factor = 3)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Text>(true)) SharpenText(t, factor);
        }
    }
}
