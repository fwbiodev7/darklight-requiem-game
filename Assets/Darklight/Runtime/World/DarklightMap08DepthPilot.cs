using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Gothic Eclipse HD Rendering 2.0 — Environmental Depth, Cinematic Lighting,
    /// Living World wind hook, and Reactive Pixel Water across all 10 approved maps.
    /// Each map uses its own distinct DarklightGothicEclipseProfile.
    /// Preserves original class name and Attach() API for full compatibility.
    /// </summary>
    public sealed class DarklightMap08DepthPilot : MonoBehaviour
    {
        public static bool Enabled = true;
        public static bool HdPixelEvolutionEnabled = true;
        public static readonly bool[] EnabledChapters = { true, true, true, true, true, true, true, true, true, true };

        Transform farMist, midMist, nearMist, upperGlow, eclipseShaft, obsidianGlint, indirectBounce, reactiveWater;
        SpriteRenderer waterRenderer, glintRenderer, shaftRenderer, bounceRenderer;
        Vector3 farOrigin, midOrigin, nearOrigin, glowOrigin, shaftOrigin;
        Texture2D mistTex, aoTex, shaftTex, glintTex, waterTex;
        Sprite mistSprite, aoSprite, shaftSprite, glintSprite, waterSprite;
        DarklightGothicEclipseProfile profile;
        float parallaxScale = 1f;
        bool isHdActiveForMap;
        int lastQuality = -1;
        bool lastHdState;
        bool hadReactiveTint;
        int chapterIndex;

        public static void Attach(Transform container, int chapter, DarklightMapDefinition map)
        {
            if (!Enabled || chapter < 0 || chapter >= EnabledChapters.Length || !EnabledChapters[chapter]) return;
            if (container == null || map?.Art == null) return;
            var host = new GameObject($"DepthLayer_Map{chapter + 1:00}").transform;
            host.SetParent(container, false);
            host.gameObject.AddComponent<DarklightMap08DepthPilot>().Build(chapter, map);
        }

        void Build(int chapter, DarklightMapDefinition map)
        {
            chapterIndex = Mathf.Clamp(chapter, 0, DarklightGothicEclipseProfiles.Count - 1);
            profile = DarklightGothicEclipseProfiles.ForChapter(chapterIndex);
            var bounds = map.Bounds;
            parallaxScale = profile.Parallax;

            // Attach global wind & reactive world controller for this map's unique profile.
            var wind = GetComponent<DarklightWindController>() ?? gameObject.AddComponent<DarklightWindController>();
            wind.Configure(chapterIndex);

            mistTex = BuildMistTexture(128, 64);
            mistSprite = Sprite.Create(mistTex, new Rect(0, 0, mistTex.width, mistTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            aoTex = BuildSoftBandTexture(64, 32);
            aoSprite = Sprite.Create(aoTex, new Rect(0, 0, aoTex.width, aoTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            farMist = SpawnQuad("AbyssMistFar", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.22f, 0),
                new Vector3(bounds.width * 1.15f / 8f, bounds.height * 0.34f / 4f, 1f), profile.FarMist, -199);
            farOrigin = farMist.localPosition;

            nearMist = SpawnQuad("AbyssMistNear", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.14f, 0),
                new Vector3(bounds.width * 1.25f / 8f, bounds.height * 0.24f / 4f, 1f), profile.NearMist, -198);
            nearOrigin = nearMist.localPosition;

            upperGlow = SpawnQuad("UpperHeightGlow", aoSprite, new Vector3(bounds.center.x, bounds.yMax - bounds.height * 0.16f, 0),
                new Vector3(bounds.width * 0.95f / 4f, bounds.height * 0.30f / 2f, 1f), profile.UpperGlow, -199);
            glowOrigin = upperGlow.localPosition;

            for (int i = 0; i < profile.TierHeights.Length; i++)
            {
                float y = bounds.yMin + bounds.height * profile.TierHeights[i];
                SpawnQuad($"TierEdgeAO_{i}", aoSprite, new Vector3(bounds.center.x, y, 0),
                    new Vector3(bounds.width * 0.85f / 4f, 0.65f, 1f), profile.EdgeAO, -197);
            }

            // Gothic Eclipse HD Rendering 2.0 — tailored per-map atmospheric stack.
            isHdActiveForMap = HdPixelEvolutionEnabled && DarklightRemaster.HdPixelEnabled;

            midMist = SpawnQuad("AbyssMistMidHD", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.31f, 0),
                new Vector3(bounds.width * 1.18f / 8f, bounds.height * 0.26f / 4f, 1f),
                profile.MidMist, -198);
            midOrigin = midMist.localPosition;

            shaftTex = BuildDirectionalShaftTexture(96, 128, profile.ShaftAngle);
            shaftSprite = Sprite.Create(shaftTex, new Rect(0, 0, shaftTex.width, shaftTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            eclipseShaft = SpawnQuad("GothicEclipseShaftHD", shaftSprite,
                new Vector3(bounds.center.x + bounds.width * 0.04f, bounds.center.y + bounds.height * 0.06f, 0),
                new Vector3(bounds.width * 0.54f / 6f, bounds.height * 0.96f / 8f, 1f),
                profile.ShaftColor, -196);
            shaftRenderer = eclipseShaft.GetComponent<SpriteRenderer>();
            shaftOrigin = eclipseShaft.localPosition;

            glintTex = BuildObsidianGlintTexture(96, 48);
            glintSprite = Sprite.Create(glintTex, new Rect(0, 0, glintTex.width, glintTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            obsidianGlint = SpawnQuad("ObsidianReflectionHD", glintSprite,
                new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.50f, 0),
                new Vector3(bounds.width * 0.62f / 6f, bounds.height * 0.42f / 3f, 1f),
                profile.ReflectionTint, -196);
            glintRenderer = obsidianGlint.GetComponent<SpriteRenderer>();

            // Economic indirect lighting simulation (bounce glow behind walkable tier).
            indirectBounce = SpawnQuad("IndirectBounceHD", aoSprite,
                new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.46f, 0),
                new Vector3(bounds.width * 0.88f / 4f, bounds.height * 0.36f / 2f, 1f),
                profile.BounceColor, -198);
            bounceRenderer = indirectBounce.GetComponent<SpriteRenderer>();

            // Gothic Water & Reactive Surfaces (no extra cameras).
            if (profile.HasWater || profile.Wetness >= 0.45f)
            {
                waterTex = BuildPixelWaterTexture(128, 32);
                waterSprite = Sprite.Create(waterTex, new Rect(0, 0, waterTex.width, waterTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                reactiveWater = SpawnQuad("ReactiveWaterHD", waterSprite,
                    new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.19f, 0),
                    new Vector3(bounds.width * 0.92f / 8f, bounds.height * 0.16f / 2f, 1f),
                    profile.WaterTint, -197);
                waterRenderer = reactiveWater.GetComponent<SpriteRenderer>();
            }
        }

        Transform SpawnQuad(string name, Sprite sprite, Vector3 pos, Vector3 scale, Color tint, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = order;
            return go.transform;
        }

        static Texture2D BuildMistTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float verticalFade = Mathf.Sin(vy * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float vx = x / (float)(w - 1);
                    float edge = Mathf.Sin(vx * Mathf.PI);
                    float noise = Mathf.PerlinNoise(vx * 5.2f + 1.3f, vy * 3.1f + 0.7f);
                    float alpha = Mathf.Clamp01(verticalFade * edge * (0.45f + 0.55f * noise));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildSoftBandTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float vf = Mathf.Sin(vy * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float vx = x / (float)(w - 1);
                    float ef = Mathf.Sin(vx * Mathf.PI);
                    float a = vf * ef;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildDirectionalShaftTexture(int w, int h, float angleSlope)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float vertical = Mathf.Clamp01(vy * 1.15f) * Mathf.Clamp01((1f - vy) * 2.8f + 0.35f);
                for (int x = 0; x < w; x++)
                {
                    float vx = x / (float)(w - 1);
                    float beam = vx - (1f - vy) * angleSlope;
                    float primary = Mathf.Clamp01(1f - Mathf.Abs(beam - 0.34f) * 6.5f);
                    float secondary = Mathf.Clamp01(1f - Mathf.Abs(beam - 0.58f) * 10.5f) * 0.62f;
                    float edge = Mathf.Sin(vx * Mathf.PI);
                    float raw = Mathf.Max(primary, secondary) * vertical * edge;
                    float stepped = Mathf.Round(raw * 6f) / 6f;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(stepped) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildObsidianGlintTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float vf = Mathf.Sin(vy * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float vx = x / (float)(w - 1);
                    float ef = Mathf.Sin(vx * Mathf.PI);
                    float band = Mathf.Sin(vy * 22f + Mathf.Sin(vx * 7f) * 1.4f);
                    float glint = band > 0.45f ? (band - 0.45f) / 0.55f : 0f;
                    float alpha = Mathf.Round(vf * ef * glint * 4f) / 4f;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D BuildPixelWaterTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                float vf = Mathf.Sin(vy * Mathf.PI);
                // Pixel-stepped wave crest & subtle foam bands (inspired by jess-hammer/2d-pixel-water-shader, MIT).
                bool foamBand = y == h - 3 || y == h - 4;
                for (int x = 0; x < w; x++)
                {
                    float vx = x / (float)(w - 1);
                    float ef = Mathf.Sin(vx * Mathf.PI);
                    float wave = Mathf.Sin(vx * 24f + vy * 8f) * 0.5f + 0.5f;
                    float stepped = Mathf.Round((wave * 0.65f + (foamBand ? 0.35f : 0f)) * 4f) / 4f;
                    float alpha = Mathf.Clamp01(vf * ef * stepped);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        void LateUpdate()
        {
            bool hdActive = HdPixelEvolutionEnabled && DarklightRemaster.HdPixelEnabled;
            int q = DarklightRemaster.QualityLevel;
            if (q != lastQuality || hdActive != lastHdState)
            {
                lastQuality = q;
                lastHdState = hdActive;
                if (midMist != null) midMist.gameObject.SetActive(hdActive && q >= 2);
                if (eclipseShaft != null) eclipseShaft.gameObject.SetActive(hdActive && q >= 1);
                if (obsidianGlint != null) obsidianGlint.gameObject.SetActive(hdActive && q >= 2);
                if (indirectBounce != null) indirectBounce.gameObject.SetActive(hdActive && q >= 1);
                if (reactiveWater != null) reactiveWater.gameObject.SetActive(hdActive && q >= 2);
            }

            if (DarklightCampaign.Instance?.ReducedFlashes == true || profile == null) return;
            float t = Time.unscaledTime;
            var cam = DarklightCombatLab.Instance?.WorldCamera;
            float cx = cam != null ? cam.transform.position.x * 0.04f * parallaxScale : 0f;
            float windX = profile.WindDirection.x * profile.WindSpeed;

            if (farMist != null)
                farMist.localPosition = farOrigin + new Vector3(Mathf.Sin(t * 0.22f) * 0.95f * parallaxScale + windX * 0.18f - cx, Mathf.Sin(t * 0.14f) * 0.16f, 0f);
            if (midMist != null && hdActive && q >= 2)
                midMist.localPosition = midOrigin + new Vector3(Mathf.Sin(t * 0.27f + 1.2f) * 1.12f * parallaxScale + windX * 0.28f - cx * 1.25f, Mathf.Cos(t * 0.16f) * 0.10f, 0f);
            if (nearMist != null)
                nearMist.localPosition = nearOrigin + new Vector3(Mathf.Cos(t * 0.31f) * 1.35f * parallaxScale + windX * 0.38f - cx * 1.6f, Mathf.Cos(t * 0.18f) * 0.12f, 0f);
            if (upperGlow != null)
                upperGlow.localPosition = glowOrigin + new Vector3(-cx * 0.5f, 0f, 0f);
            if (eclipseShaft != null && hdActive && q >= 1)
                eclipseShaft.localPosition = shaftOrigin + new Vector3(-cx * 0.35f + Mathf.Sin(t * 0.19f) * 0.24f, 0f, 0f);

            // Reactive World: tint water, glints, and bounce softly with emerald when Ultimate Loki is active.
            float loki = DarklightWindController.Active != null ? DarklightWindController.Active.ActiveLokiResonance : 0f;
            float impact = DarklightWindController.Active != null ? DarklightWindController.Active.ActiveImpactStrength : 0f;
            if (loki > 0.01f || impact > 0.01f)
            {
                Color emerald = DarklightRemaster.UltimateLokiEmerald;
                if (waterRenderer != null && waterRenderer.gameObject.activeSelf)
                {
                    Color wc = Color.Lerp(profile.WaterTint, new Color(emerald.r, emerald.g, emerald.b, profile.WaterTint.a * 1.25f), loki * 0.45f);
                    waterRenderer.color = wc;
                }
                if (glintRenderer != null && glintRenderer.gameObject.activeSelf)
                {
                    Color gc = Color.Lerp(profile.ReflectionTint, new Color(emerald.r, emerald.g, emerald.b, profile.ReflectionTint.a * 1.35f), loki * 0.55f);
                    glintRenderer.color = gc;
                }
                if (bounceRenderer != null && bounceRenderer.gameObject.activeSelf)
                {
                    Color bc = profile.BounceColor;
                    bc.a = Mathf.Clamp01(profile.BounceColor.a + impact * 0.045f + loki * 0.035f);
                    bounceRenderer.color = Color.Lerp(bc, new Color(emerald.r, emerald.g, emerald.b, bc.a), loki * 0.35f);
                }
                hadReactiveTint = true;
            }
            else if (hadReactiveTint)
            {
                if (waterRenderer != null) waterRenderer.color = profile.WaterTint;
                if (glintRenderer != null) glintRenderer.color = profile.ReflectionTint;
                if (bounceRenderer != null) bounceRenderer.color = profile.BounceColor;
                hadReactiveTint = false;
            }
        }

        void OnDestroy()
        {
            if (mistSprite != null) Destroy(mistSprite);
            if (aoSprite != null) Destroy(aoSprite);
            if (shaftSprite != null) Destroy(shaftSprite);
            if (glintSprite != null) Destroy(glintSprite);
            if (waterSprite != null) Destroy(waterSprite);
            if (mistTex != null) Destroy(mistTex);
            if (aoTex != null) Destroy(aoTex);
            if (shaftTex != null) Destroy(shaftTex);
            if (glintTex != null) Destroy(glintTex);
            if (waterTex != null) Destroy(waterTex);
        }
    }
}
