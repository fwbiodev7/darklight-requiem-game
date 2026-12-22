using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// 2.5D simulated depth layers for all 10 approved maps.
    /// Places subtle drifting mist, selective parallax, height-tier upper glow, and cliff-edge AO
    /// strictly behind the walkable composition (-199..-197) without altering collisions or approved art.
    /// Toggle Enabled or EnabledChapters[chapter] for instant per-map rollback.
    /// </summary>
    public sealed class DarklightMap08DepthPilot : MonoBehaviour
    {
        public static bool Enabled = true;
        public static bool HdPixelEvolutionEnabled = true;
        public static readonly bool[] EnabledChapters = { true, true, true, true, true, true, true, true, true, true };

        Transform farMist, midMist, nearMist, upperGlow, eclipseShaft, obsidianGlint;
        Vector3 farOrigin, midOrigin, nearOrigin, glowOrigin, shaftOrigin;
        Texture2D mistTex, aoTex, shaftTex, glintTex;
        Sprite mistSprite, aoSprite, shaftSprite, glintSprite;
        float parallaxScale = 1f;
        bool isHdLabMap;

        readonly struct ChapterDepthProfile
        {
            public readonly Color farMist;
            public readonly Color nearMist;
            public readonly Color upperGlow;
            public readonly Color edgeAO;
            public readonly float[] tierHeights;
            public readonly float parallax;

            public ChapterDepthProfile(Color farMist, Color nearMist, Color upperGlow, Color edgeAO, float[] tierHeights, float parallax = 1f)
            {
                this.farMist = farMist;
                this.nearMist = nearMist;
                this.upperGlow = upperGlow;
                this.edgeAO = edgeAO;
                this.tierHeights = tierHeights;
                this.parallax = parallax;
            }
        }

        static ChapterDepthProfile ProfileFor(int chapter) => chapter switch
        {
            // 01 Rua das Cinzas: cool rain mist below, warm lantern lift above.
            0 => new(new(.16f, .18f, .24f, .14f), new(.11f, .13f, .19f, .18f), new(.46f, .32f, .22f, .09f), new(.02f, .02f, .04f, .16f), new[] { .26f, .66f }, .65f),
            // 02 Distrito do Vinil: indigo street haze + neon rose upper lift.
            1 => new(new(.14f, .12f, .26f, .16f), new(.10f, .08f, .20f, .20f), new(.52f, .16f, .32f, .10f), new(.02f, .01f, .04f, .16f), new[] { .32f, .68f }, .65f),
            // 03 Catedral do Sangue: crimson incense mist + stained-glass lift.
            2 => new(new(.22f, .08f, .12f, .15f), new(.16f, .05f, .09f, .18f), new(.58f, .12f, .16f, .12f), new(.03f, .01f, .02f, .18f), new[] { .30f, .66f }, .70f),
            // 04 Laboratorio Eclipse: cold steel haze + cyan rim above.
            3 => new(new(.10f, .16f, .24f, .14f), new(.08f, .12f, .18f, .17f), new(.18f, .44f, .56f, .10f), new(.02f, .03f, .05f, .16f), new[] { .35f, .68f }, .55f),
            // 05 Jardim dos Ecos: violet forest mist + maple crimson upper light.
            4 => new(new(.18f, .11f, .26f, .18f), new(.12f, .08f, .20f, .22f), new(.54f, .16f, .24f, .12f), new(.02f, .01f, .04f, .20f), new[] { .24f, .50f, .74f }, .85f),
            // 06 Observatorio Vespera: deep starlight blue + moonlit upper gallery.
            5 => new(new(.11f, .15f, .28f, .20f), new(.08f, .10f, .22f, .24f), new(.28f, .42f, .68f, .14f), new(.02f, .02f, .05f, .22f), new[] { .22f, .48f, .76f }, .95f),
            // 07 Cripta dos Primeiros: damp slate fog + amber torch lift.
            6 => new(new(.14f, .12f, .18f, .16f), new(.10f, .08f, .14f, .20f), new(.48f, .28f, .14f, .11f), new(.02f, .01f, .03f, .20f), new[] { .28f, .58f }, .75f),
            // 08 Vespera sob Eclipse (pilot flagship): abyss violet + crimson eclipse.
            7 => new(new(.24f, .11f, .34f, .24f), new(.14f, .06f, .22f, .30f), new(.62f, .10f, .18f, .16f), new(.03f, .01f, .06f, .22f), new[] { .18f, .44f, .72f }, 1.00f),
            // 09 Veu Profundo: rich veil purple abyss + bright violet upper chasm.
            8 => new(new(.24f, .10f, .38f, .24f), new(.14f, .05f, .26f, .30f), new(.44f, .16f, .62f, .16f), new(.03f, .01f, .06f, .24f), new[] { .20f, .46f, .74f }, 1.05f),
            // 10 Coracao do Eclipse: crimson abyss + burning eclipse corona above.
            _ => new(new(.28f, .07f, .16f, .24f), new(.18f, .04f, .12f, .30f), new(.72f, .12f, .18f, .18f), new(.04f, .01f, .03f, .24f), new[] { .20f, .48f, .75f }, 1.10f)
        };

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
            var bounds = map.Bounds;
            var p = ProfileFor(chapter);
            parallaxScale = p.parallax;

            mistTex = BuildMistTexture(128, 64);
            mistSprite = Sprite.Create(mistTex, new Rect(0, 0, mistTex.width, mistTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            aoTex = BuildSoftBandTexture(64, 32);
            aoSprite = Sprite.Create(aoTex, new Rect(0, 0, aoTex.width, aoTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            farMist = SpawnQuad("AbyssMistFar", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.22f, 0),
                new Vector3(bounds.width * 1.15f / 8f, bounds.height * 0.34f / 4f, 1f), p.farMist, -199);
            farOrigin = farMist.localPosition;

            nearMist = SpawnQuad("AbyssMistNear", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.14f, 0),
                new Vector3(bounds.width * 1.25f / 8f, bounds.height * 0.24f / 4f, 1f), p.nearMist, -198);
            nearOrigin = nearMist.localPosition;

            upperGlow = SpawnQuad("UpperHeightGlow", aoSprite, new Vector3(bounds.center.x, bounds.yMax - bounds.height * 0.16f, 0),
                new Vector3(bounds.width * 0.95f / 4f, bounds.height * 0.30f / 2f, 1f), p.upperGlow, -199);
            glowOrigin = upperGlow.localPosition;

            for (int i = 0; i < p.tierHeights.Length; i++)
            {
                float y = bounds.yMin + bounds.height * p.tierHeights[i];
                SpawnQuad($"TierEdgeAO_{i}", aoSprite, new Vector3(bounds.center.x, y, 0),
                    new Vector3(bounds.width * 0.85f / 4f, 0.65f, 1f), p.edgeAO, -197);
            }

            // HD Pixel Evolution 1.0 graphic laboratory: strictly scoped to Mapa 08 (chapter 7)
            // until visual approval; all other maps preserve their exact 0.6.3 look.
            isHdLabMap = chapter == 7 && HdPixelEvolutionEnabled && DarklightRemaster.HdPixelEnabled;
            if (isHdLabMap)
            {
                midMist = SpawnQuad("AbyssMistMidHD", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.31f, 0),
                    new Vector3(bounds.width * 1.18f / 8f, bounds.height * 0.26f / 4f, 1f),
                    new Color(0.20f, 0.09f, 0.30f, 0.17f), -198);
                midOrigin = midMist.localPosition;

                shaftTex = BuildDirectionalShaftTexture(96, 128);
                shaftSprite = Sprite.Create(shaftTex, new Rect(0, 0, shaftTex.width, shaftTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                eclipseShaft = SpawnQuad("GothicEclipseShaftHD", shaftSprite, new Vector3(bounds.center.x + bounds.width * 0.04f, bounds.center.y + bounds.height * 0.06f, 0),
                    new Vector3(bounds.width * 0.52f / 6f, bounds.height * 0.96f / 8f, 1f),
                    new Color(0.82f, 0.34f, 0.48f, 0.09f), -196);
                shaftOrigin = eclipseShaft.localPosition;

                glintTex = BuildObsidianGlintTexture(96, 48);
                glintSprite = Sprite.Create(glintTex, new Rect(0, 0, glintTex.width, glintTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                obsidianGlint = SpawnQuad("ObsidianReflectionHD", glintSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.52f, 0),
                    new Vector3(bounds.width * 0.62f / 6f, bounds.height * 0.42f / 3f, 1f),
                    new Color(0.68f, 0.56f, 0.88f, 0.075f), -196);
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

        static Texture2D BuildDirectionalShaftTexture(int w, int h)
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
                    // Crisp diagonal eclipse rays with subtle pixel-art banding.
                    float beam = vx - (1f - vy) * 0.32f;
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

        void LateUpdate()
        {
            bool hdActive = isHdLabMap && HdPixelEvolutionEnabled && DarklightRemaster.HdPixelEnabled;
            if (midMist != null) midMist.gameObject.SetActive(hdActive);
            if (eclipseShaft != null) eclipseShaft.gameObject.SetActive(hdActive);
            if (obsidianGlint != null) obsidianGlint.gameObject.SetActive(hdActive);
            if (DarklightCampaign.Instance?.ReducedFlashes == true) return;
            float t = Time.unscaledTime;
            var cam = DarklightCombatLab.Instance?.WorldCamera;
            float cx = cam != null ? cam.transform.position.x * 0.04f * parallaxScale : 0f;
            if (farMist != null)
                farMist.localPosition = farOrigin + new Vector3(Mathf.Sin(t * 0.22f) * 0.95f * parallaxScale - cx, Mathf.Sin(t * 0.14f) * 0.16f, 0f);
            if (midMist != null && hdActive)
                midMist.localPosition = midOrigin + new Vector3(Mathf.Sin(t * 0.27f + 1.2f) * 1.12f * parallaxScale - cx * 1.25f, Mathf.Cos(t * 0.16f) * 0.10f, 0f);
            if (nearMist != null)
                nearMist.localPosition = nearOrigin + new Vector3(Mathf.Cos(t * 0.31f) * 1.35f * parallaxScale - cx * 1.6f, Mathf.Cos(t * 0.18f) * 0.12f, 0f);
            if (upperGlow != null)
                upperGlow.localPosition = glowOrigin + new Vector3(-cx * 0.5f, 0f, 0f);
            if (eclipseShaft != null && hdActive)
                eclipseShaft.localPosition = shaftOrigin + new Vector3(-cx * 0.35f + Mathf.Sin(t * 0.19f) * 0.24f, 0f, 0f);
        }

        void OnDestroy()
        {
            if (mistSprite != null) Destroy(mistSprite);
            if (aoSprite != null) Destroy(aoSprite);
            if (shaftSprite != null) Destroy(shaftSprite);
            if (glintSprite != null) Destroy(glintSprite);
            if (mistTex != null) Destroy(mistTex);
            if (aoTex != null) Destroy(aoTex);
            if (shaftTex != null) Destroy(shaftTex);
            if (glintTex != null) Destroy(glintTex);
        }
    }
}
