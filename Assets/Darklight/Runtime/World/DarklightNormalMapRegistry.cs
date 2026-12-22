using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// On-demand, VRAM-budgeted lookup and URP 2D MaterialPropertyBlock binding for
    /// Sprite Fusion tangent-space normal maps.
    ///
    /// Why on-demand instead of Resources.LoadAll:
    /// Each 3904x1952 RGBA32 uncompressed normal sheet is ~29.1 MB. Loading all 16
    /// direction sheets at once would waste ~465 MB of VRAM/RAM. This registry loads
    /// only the active sheet(s) on demand, enforces a small LRU cap for large character
    /// sheets, caches negative lookups, and unloads assets when Normal Maps are disabled.
    /// </summary>
    public static class DarklightNormalMapRegistry
    {
        public const string Root = "Darklight/NormalMaps/";
        public const int MaxResidentStorySheets = 4; // ~116 MB worst-case instead of ~465 MB.

        static readonly int NormalTexId = Shader.PropertyToID("_DLNormalMap");
        static readonly int UseNormalId = Shader.PropertyToID("_UseNormalMap");
        static readonly int NormalStrengthId = Shader.PropertyToID("_NormalStrength");

        static readonly Dictionary<string, Texture2D> mapCache = new();
        static readonly Dictionary<string, Texture2D> storyCache = new();
        static readonly List<string> storyLruOrder = new();
        static readonly HashSet<string> knownMissing = new();

        public static int ResidentMapCount => mapCache.Count;
        public static int ResidentStoryCount => storyCache.Count;
        public static int IndexedCount => mapCache.Count + storyCache.Count;

        public static long EstimatedResidentBytes
        {
            get
            {
                long total = 0;
                foreach (var kv in mapCache)
                    if (kv.Value != null) total += (long)kv.Value.width * kv.Value.height * 4L;
                foreach (var kv in storyCache)
                    if (kv.Value != null) total += (long)kv.Value.width * kv.Value.height * 4L;
                return total;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            mapCache.Clear();
            storyCache.Clear();
            storyLruOrder.Clear();
            knownMissing.Clear();
        }

        /// <summary>
        /// Explicitly unloads cached normal map textures from RAM/VRAM.
        /// Called when Normal Maps are toggled off or on chapter transitions.
        /// </summary>
        public static int UnloadUnused(bool includeMap08 = true)
        {
            int unloaded = 0;
            foreach (var kv in storyCache)
            {
                if (kv.Value != null)
                {
                    Resources.UnloadAsset(kv.Value);
                    unloaded++;
                }
            }
            storyCache.Clear();
            storyLruOrder.Clear();

            if (includeMap08)
            {
                foreach (var kv in mapCache)
                {
                    if (kv.Value != null)
                    {
                        Resources.UnloadAsset(kv.Value);
                        unloaded++;
                    }
                }
                mapCache.Clear();
            }

            knownMissing.Clear();
            return unloaded;
        }

        /// <summary>
        /// Resolve a tangent-space normal map on demand for a source sprite texture.
        /// </summary>
        public static Texture2D FindFor(Texture source, int chapterHint = -1)
        {
            if (source == null || string.IsNullOrEmpty(source.name)) return null;
            string name = source.name;

            if (name.StartsWith("FabiusStoriesV3_", System.StringComparison.Ordinal))
                return FindStorySheet(name);

            if (chapterHint == 7 || name.StartsWith("Layer", System.StringComparison.Ordinal) || name == "Map")
            {
                if (chapterHint != 7) return null;
                return FindMap08Texture(name);
            }

            return null;
        }

        static Texture2D FindMap08Texture(string sourceName)
        {
            if (mapCache.TryGetValue(sourceName, out var hit) && hit != null) return hit;
            if (knownMissing.Contains("m8:" + sourceName)) return null;

            string relPath = sourceName == "Map"
                ? Root + "ApprovedMaps/08/Map_n"
                : Root + "ApprovedMaps/08/Foregrounds/" + sourceName + "_n";

            var tex = Resources.Load<Texture2D>(relPath);
            if (tex == null)
            {
                knownMissing.Add("m8:" + sourceName);
                return null;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            mapCache[sourceName] = tex;
            return tex;
        }

        static Texture2D FindStorySheet(string sourceName)
        {
            if (storyCache.TryGetValue(sourceName, out var hit) && hit != null)
            {
                TouchLru(sourceName);
                return hit;
            }
            if (knownMissing.Contains("st:" + sourceName)) return null;

            var tex = Resources.Load<Texture2D>(Root + "FabiusStories/" + sourceName + "_n");
            if (tex == null)
            {
                knownMissing.Add("st:" + sourceName);
                return null;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            while (storyLruOrder.Count >= MaxResidentStorySheets)
            {
                string oldest = storyLruOrder[0];
                storyLruOrder.RemoveAt(0);
                if (storyCache.TryGetValue(oldest, out var evicted))
                {
                    storyCache.Remove(oldest);
                    if (evicted != null) Resources.UnloadAsset(evicted);
                }
            }

            storyCache[sourceName] = tex;
            storyLruOrder.Add(sourceName);
            return tex;
        }

        static void TouchLru(string key)
        {
            int idx = storyLruOrder.IndexOf(key);
            if (idx >= 0 && idx < storyLruOrder.Count - 1)
            {
                storyLruOrder.RemoveAt(idx);
                storyLruOrder.Add(key);
            }
        }

        /// <summary>
        /// Bind or disable normal mapping on a SpriteRenderer's MaterialPropertyBlock.
        /// Returns true if a normal map is actively bound.
        /// </summary>
        public static bool Apply(SpriteRenderer renderer, MaterialPropertyBlock block, bool enabled, float strength, int chapterHint = -1)
        {
            if (renderer == null || renderer.sprite == null || block == null) return false;
            var normal = enabled ? FindFor(renderer.sprite.texture, chapterHint) : null;
            if (normal != null)
            {
                block.SetTexture(NormalTexId, normal);
                block.SetFloat(UseNormalId, 1f);
                block.SetFloat(NormalStrengthId, Mathf.Clamp(strength, 0f, 2f));
                return true;
            }
            block.SetFloat(UseNormalId, 0f);
            return false;
        }
    }
}
