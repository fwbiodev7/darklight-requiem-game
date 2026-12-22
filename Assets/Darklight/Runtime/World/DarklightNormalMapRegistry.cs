using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Cached lookup and URP 2D MaterialPropertyBlock binding for Sprite Fusion tangent-space normal maps.
    /// Original textures are untouched; secondary maps live under Resources/Darklight/NormalMaps/.
    /// </summary>
    public static class DarklightNormalMapRegistry
    {
        public const string Root = "Darklight/NormalMaps/";

        static readonly int NormalTexId = Shader.PropertyToID("_DLNormalMap");
        static readonly int UseNormalId = Shader.PropertyToID("_UseNormalMap");
        static readonly int NormalStrengthId = Shader.PropertyToID("_NormalStrength");

        static readonly Dictionary<string, Texture2D> cache = new();
        static readonly Dictionary<string, Texture2D> textureNameMap = new();
        static bool indexed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            cache.Clear();
            textureNameMap.Clear();
            indexed = false;
        }

        static void EnsureIndexed()
        {
            if (indexed) return;
            indexed = true;
            // Register known 0.6.4 HD Pixel Evolution lab paths without scanning all Resources.
            string[] dirs = { "ApprovedMaps/08", "ApprovedMaps/08/Foregrounds", "FabiusStories" };
            for (int d = 0; d < dirs.Length; d++)
            {
                var loaded = Resources.LoadAll<Texture2D>(Root + dirs[d]);
                if (loaded == null) continue;
                for (int i = 0; i < loaded.Length; i++)
                {
                    var tex = loaded[i];
                    if (tex == null) continue;
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    string key = tex.name.EndsWith("_n") ? tex.name.Substring(0, tex.name.Length - 2) : tex.name;
                    if (!textureNameMap.ContainsKey(key))
                        textureNameMap[key] = tex;
                }
            }
        }

        /// <summary>
        /// Resolve a tangent-space normal map for a source sprite texture.
        /// For Map 08 base/foregrounds, prefers NormalMaps/ApprovedMaps/08/.
        /// </summary>
        public static Texture2D FindFor(Texture source, int chapterHint = -1)
        {
            if (source == null || string.IsNullOrEmpty(source.name)) return null;
            string cacheKey = chapterHint >= 0 ? $"{chapterHint}:{source.name}" : source.name;
            if (cache.TryGetValue(cacheKey, out var hit)) return hit;

            EnsureIndexed();
            Texture2D found = null;

            if (chapterHint == 7)
            {
                string sub = source.name == "Map"
                    ? "ApprovedMaps/08/Map_n"
                    : $"ApprovedMaps/08/Foregrounds/{source.name}_n";
                found = Resources.Load<Texture2D>(Root + sub);
            }

            if (found == null)
                textureNameMap.TryGetValue(source.name, out found);

            if (found != null)
            {
                found.filterMode = FilterMode.Point;
                found.wrapMode = TextureWrapMode.Clamp;
            }
            cache[cacheKey] = found;
            return found;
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

        public static int IndexedCount
        {
            get
            {
                EnsureIndexed();
                return textureNameMap.Count;
            }
        }
    }
}
