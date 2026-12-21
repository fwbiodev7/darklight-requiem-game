using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Pilot 2.5D simulated depth layers for Map 08 (Véspera sob Eclipse).
    /// Adds drifting abyssal mist, soft eclipse parallax band, and cliff-edge ambient occlusion
    /// strictly behind the walkable map (-199..-197) without modifying any gameplay collision or art files.
    /// Set Enabled = false to roll back instantaneously.
    /// </summary>
    public sealed class DarklightMap08DepthPilot : MonoBehaviour
    {
        public static bool Enabled = true;
        Transform farMist, nearMist, eclipseGlow;
        Vector3 farOrigin, nearOrigin, glowOrigin;
        Texture2D mistTex, aoTex;
        Sprite mistSprite, aoSprite;

        public static void Attach(Transform container, int chapter, DarklightMapDefinition map)
        {
            if (!Enabled || chapter != 7 || container == null || map?.Art == null) return;
            var host = new GameObject("DepthPilot_Map08").transform;
            host.SetParent(container, false);
            host.gameObject.AddComponent<DarklightMap08DepthPilot>().Build(map);
        }

        void Build(DarklightMapDefinition map)
        {
            var bounds = map.Bounds;
            mistTex = BuildMistTexture(128, 64);
            mistSprite = Sprite.Create(mistTex, new Rect(0, 0, mistTex.width, mistTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            aoTex = BuildSoftBandTexture(64, 32);
            aoSprite = Sprite.Create(aoTex, new Rect(0, 0, aoTex.width, aoTex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);

            // 1. Far abyssal violet mist band (slow horizontal parallax).
            farMist = SpawnQuad("AbyssMistFar", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.22f, 0),
                new Vector3(bounds.width * 1.15f / 8f, bounds.height * 0.34f / 4f, 1f),
                new Color(0.24f, 0.11f, 0.34f, 0.24f), -199);
            farOrigin = farMist.localPosition;

            // 2. Near abyssal haze closer to the suspended walkways.
            nearMist = SpawnQuad("AbyssMistNear", mistSprite, new Vector3(bounds.center.x, bounds.yMin + bounds.height * 0.14f, 0),
                new Vector3(bounds.width * 1.25f / 8f, bounds.height * 0.24f / 4f, 1f),
                new Color(0.14f, 0.06f, 0.22f, 0.30f), -198);
            nearOrigin = nearMist.localPosition;

            // 3. Upper crimson eclipse atmospheric lift (height separation vs cold violet abyss below).
            eclipseGlow = SpawnQuad("EclipseUpperGlow", aoSprite, new Vector3(bounds.center.x, bounds.yMax - bounds.height * 0.16f, 0),
                new Vector3(bounds.width * 0.95f / 4f, bounds.height * 0.30f / 2f, 1f),
                new Color(0.62f, 0.10f, 0.18f, 0.16f), -199);
            glowOrigin = eclipseGlow.localPosition;

            // 4. Lower cliff-edge ambient occlusion shadows anchoring the suspended stone tiers.
            float[] tierHeights = { 0.18f, 0.44f, 0.72f };
            for (int i = 0; i < tierHeights.Length; i++)
            {
                float y = bounds.yMin + bounds.height * tierHeights[i];
                SpawnQuad($"TierEdgeAO_{i}", aoSprite, new Vector3(bounds.center.x, y, 0),
                    new Vector3(bounds.width * 0.85f / 4f, 0.65f, 1f),
                    new Color(0.03f, 0.01f, 0.06f, 0.22f), -197);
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

        void LateUpdate()
        {
            if (DarklightCampaign.Instance?.ReducedFlashes == true) return;
            float t = Time.unscaledTime;
            var cam = DarklightCombatLab.Instance?.WorldCamera;
            float cx = cam != null ? cam.transform.position.x * 0.04f : 0f;
            if (farMist != null)
                farMist.localPosition = farOrigin + new Vector3(Mathf.Sin(t * 0.22f) * 0.95f - cx, Mathf.Sin(t * 0.14f) * 0.16f, 0f);
            if (nearMist != null)
                nearMist.localPosition = nearOrigin + new Vector3(Mathf.Cos(t * 0.31f) * 1.35f - cx * 1.6f, Mathf.Cos(t * 0.18f) * 0.12f, 0f);
            if (eclipseGlow != null)
                eclipseGlow.localPosition = glowOrigin + new Vector3(-cx * 0.5f, 0f, 0f);
        }

        void OnDestroy()
        {
            if (mistSprite != null) Destroy(mistSprite);
            if (aoSprite != null) Destroy(aoSprite);
            if (mistTex != null) Destroy(mistTex);
            if (aoTex != null) Destroy(aoTex);
        }
    }
}
