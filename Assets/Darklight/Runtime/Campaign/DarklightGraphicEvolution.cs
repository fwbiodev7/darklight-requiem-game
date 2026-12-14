using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public static class DarklightGraphicEvolution
    {
        public const string Root = "Darklight/GraphicEvolution/";

        [Serializable] public sealed class ProfileCatalog
        {
            public int schemaVersion;
            public string name;
            public RegionProfile[] profiles;
        }

        [Serializable] public sealed class RegionProfile
        {
            public int regionIndex, phaseNumber;
            public string name, id, lut;
            public float lutContribution = .4f, transitionSeconds = 1.25f;
            public ColorTransform colorTransform;
            public WeatherRef weather;
            public string[] effects;
            public StateSet states;
            public QualitySet quality;
        }

        [Serializable] public sealed class ColorTransform
        {
            public float saturation = 1f, contrast = 1f, exposureEV = 0f;
        }

        [Serializable] public sealed class WeatherRef { public int rainBudgetReference; }

        [Serializable] public sealed class StateSet
        {
            public StateScale exploration, combat, transformation, boss, victory, portal;
        }

        [Serializable] public sealed class StateScale
        {
            public float lutMultiplier = 1f, ambientMultiplier = 1f;
        }

        [Serializable] public sealed class QualitySet
        {
            public QualityBudget economic, balanced, ultra;
        }

        [Serializable] public sealed class QualityBudget
        {
            public int particleBudget = 64, fogLayers = 2;
            public bool reflections = true, normals = false;
        }

        [Serializable] sealed class AnimationCatalog
        {
            public int schemaVersion;
            // Parsed manually via SimpleClip helper since Unity JsonUtility does not deserialize Dictionaries.
        }

        public sealed class ClipData
        {
            public string Name;
            public Sprite[] Frames;
            public float FrameSeconds;
            public bool Loop;
        }

        static bool loaded;
        static RegionProfile[] profiles;
        static Texture2D identityLut;
        static readonly Dictionary<string, Texture2D> lutCache = new();
        static readonly Dictionary<string, Sprite> textureCache = new();
        static readonly Dictionary<string, ClipData> clipCache = new();

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            var json = Resources.Load<TextAsset>(Root + "Profiles/profiles");
            if (json != null)
            {
                try
                {
                    var cat = JsonUtility.FromJson<ProfileCatalog>(json.text);
                    profiles = cat?.profiles;
                }
                catch (Exception e) { Debug.LogWarning("GE3 profiles load failed: " + e.Message); }
            }
            identityLut = Resources.Load<Texture2D>(Root + "LUT/00_identity");
        }

        public static RegionProfile ProfileForRegion(int regionIndex)
        {
            EnsureLoaded();
            if (profiles == null) return null;
            for (int i = 0; i < profiles.Length; i++)
                if (profiles[i] != null && profiles[i].regionIndex == regionIndex) return profiles[i];
            return regionIndex >= 0 && regionIndex < profiles.Length ? profiles[regionIndex] : null;
        }

        public static Texture2D IdentityLut { get { EnsureLoaded(); return identityLut; } }

        public static Texture2D GetLut(string path)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(path)) return identityLut;
            if (lutCache.TryGetValue(path, out var tex)) return tex;
            tex = Resources.Load<Texture2D>(Root + path);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            lutCache[path] = tex ?? identityLut;
            return lutCache[path];
        }

        public static Sprite GetTexture(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name)) return null;
            if (textureCache.TryGetValue(name, out var sp)) return sp;
            sp = Resources.Load<Sprite>(Root + "Textures/" + name);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>(Root + "Textures/" + name);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 256f, 0, SpriteMeshType.FullRect);
                    sp.name = name;
                }
            }
            textureCache[name] = sp;
            return sp;
        }

        static float ClipDurationSeconds(string name) => name switch
        {
            "rain_far" or "rain_near" => .090f,
            "splash" => .065f,
            "ripple" or "candle_flame" => .125f,
            "distant_lightning" => .075f,
            "drip" => .110f,
            "spark" => .080f,
            _ => .120f
        };

        static bool ClipLoops(string name) =>
            name is not ("splash" or "ripple" or "drip" or "distant_lightning");

        public static ClipData GetClip(string name)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(name)) return null;
            if (clipCache.TryGetValue(name, out var existing)) return existing;
            var frames = new List<Sprite>(8);
            for (int i = 1; i <= 8; i++)
            {
                string path = $"{Root}Animations/{name}/sprite_{i:00}";
                var sp = Resources.Load<Sprite>(path);
                if (sp == null)
                {
                    var tex = Resources.Load<Texture2D>(path);
                    if (tex != null)
                    {
                        tex.filterMode = FilterMode.Point;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 256f, 0, SpriteMeshType.FullRect);
                        sp.name = $"{name}_{i:00}";
                    }
                }
                if (sp != null) frames.Add(sp);
            }
            if (frames.Count == 0)
            {
                clipCache[name] = null;
                return null;
            }
            var data = new ClipData
            {
                Name = name,
                Frames = frames.ToArray(),
                FrameSeconds = ClipDurationSeconds(name),
                Loop = ClipLoops(name)
            };
            clipCache[name] = data;
            return data;
        }
    }
}
