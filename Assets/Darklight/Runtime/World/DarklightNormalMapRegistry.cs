using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Global on-demand, VRAM-budgeted lookup and URP 2D MaterialPropertyBlock binding for
    /// Sprite Fusion tangent-space normal maps across ALL 10 approved maps + 8-direction character sheets.
    ///
    /// Uses lazy Resources.Load + bounded LRU eviction soVRAM stays well within the RTX 3050 6 GB budget
    /// and unloads cleanly when Normal Maps are disabled or on chapter transitions.
    /// </summary>
    public static class DarklightNormalMapRegistry
    {
        public const string Root = "Darklight/NormalMaps/";
        public const int MaxResidentStorySheets = 4; // Bounded LRU for 3904x1952 sheets.
        public const int MaxResidentMapTextures = 48; // Active chapter map + foregrounds.

        static readonly int NormalTexId = Shader.PropertyToID("_DLNormalMap");
        static readonly int UseNormalId = Shader.PropertyToID("_UseNormalMap");
        static readonly int NormalStrengthId = Shader.PropertyToID("_NormalStrength");

        readonly struct MapKey : System.IEquatable<MapKey>
        {
            public readonly int Chapter;
            public readonly string Name;
            public MapKey(int chapter, string name) { Chapter = chapter; Name = name; }
            public bool Equals(MapKey other) => Chapter == other.Chapter && string.Equals(Name, other.Name, System.StringComparison.Ordinal);
            public override bool Equals(object obj) => obj is MapKey other && Equals(other);
            public override int GetHashCode() => unchecked((Chapter * 397) ^ (Name != null ? System.StringComparer.Ordinal.GetHashCode(Name) : 0));
        }

        static readonly Dictionary<MapKey, Texture2D> mapCache = new();
        static readonly Dictionary<string, Texture2D> storyCache = new();
        static readonly List<string> storyLruOrder = new();
        static readonly HashSet<MapKey> knownMissingMap = new();
        static readonly HashSet<string> knownMissingStory = new();
        static int cachedMapChapter = -1;

        public static int ResidentMapCount => mapCache.Count;
        public static int ResidentStoryCount => storyCache.Count;
        public static int IndexedCount => mapCache.Count + storyCache.Count;

        public static long EstimatedResidentBytes
        {
            get
            {
                long total = 0;
                foreach (var kv in mapCache)
                    if (kv.Value != null) total += EstimateTextureBytes(kv.Value);
                foreach (var kv in storyCache)
                    if (kv.Value != null) total += EstimateTextureBytes(kv.Value);
                return total;
            }
        }

        static long EstimateTextureBytes(Texture2D tex)
        {
            long pixels = (long)tex.width * tex.height;
            return tex.format == TextureFormat.BC5 ? pixels : pixels * 4L;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            mapCache.Clear();
            storyCache.Clear();
            storyLruOrder.Clear();
            knownMissingMap.Clear();
            knownMissingStory.Clear();
            cachedMapChapter = -1;
        }

        /// <summary>
        /// Explicitly unloads cached normal map textures from RAM/VRAM.
        /// Called when Normal Maps are toggled off or when switching chapters.
        /// </summary>
        public static int UnloadUnused(bool includeActiveMap = true)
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

            if (includeActiveMap)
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
                cachedMapChapter = -1;
            }

            knownMissingMap.Clear();
            knownMissingStory.Clear();
            return unloaded;
        }

        /// <summary>
        /// Resolve a tangent-space normal map on demand for any of the 10 approved maps
        /// or 8-direction character sheets.
        /// </summary>
        public static Texture2D FindFor(Texture source, int chapterHint = -1)
        {
            if (source == null || string.IsNullOrEmpty(source.name)) return null;
            string name = source.name;

            if (name.StartsWith("FabiusStoriesV3_", System.StringComparison.Ordinal))
                return FindStorySheet(name);

            if (chapterHint >= 0 && chapterHint < 10 &&
                (name == "Map" || name.StartsWith("Layer", System.StringComparison.Ordinal)))
                return FindMapTexture(chapterHint, name);

            return null;
        }

        static Texture2D FindMapTexture(int chapter, string sourceName)
        {
            // Release previous chapter's map normal textures automatically on chapter switch.
            if (cachedMapChapter != chapter && cachedMapChapter >= 0)
            {
                foreach (var kv in mapCache)
                    if (kv.Value != null) Resources.UnloadAsset(kv.Value);
                mapCache.Clear();
            }
            cachedMapChapter = chapter;

            var key = new MapKey(chapter, sourceName);
            if (mapCache.TryGetValue(key, out var hit) && hit != null) return hit;
            if (knownMissingMap.Contains(key)) return null;

            string folder = $"{Root}ApprovedMaps/{chapter + 1:00}/";
            string relPath = sourceName == "Map"
                ? folder + "Map_n"
                : folder + "Foregrounds/" + sourceName + "_n";

            var tex = Resources.Load<Texture2D>(relPath);
            if (tex == null)
            {
                knownMissingMap.Add(key);
                return null;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            if (mapCache.Count < MaxResidentMapTextures)
                mapCache[key] = tex;
            return tex;
        }

        static Texture2D FindStorySheet(string sourceName)
        {
            if (storyCache.TryGetValue(sourceName, out var hit) && hit != null)
            {
                TouchLru(sourceName);
                return hit;
            }
            if (knownMissingStory.Contains(sourceName)) return null;

            var tex = Resources.Load<Texture2D>(Root + "FabiusStories/" + sourceName + "_n");
            if (tex == null)
            {
                knownMissingStory.Add(sourceName);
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
