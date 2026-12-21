using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Bounded, pooled runtime player for all 48 curated patch-gg/pixelfx (MIT) sheets.
    /// Slices sprite sheets lazily on first use so startup and idle VRAM stay minimal.
    /// </summary>
    public sealed class DarklightPixelFXBank : MonoBehaviour
    {
        public const string ManifestResource = "Darklight/PixelFX/manifest";
        public const string FolderResource = "Darklight/PixelFX/";
        public const int PoolCapacity = 24;
        public const int AmbientCapacity = 4;

        [Serializable]
        public sealed class Entry
        {
            public string id;
            public string key;
            public string category;
            public string file;
            public int frames;
            public int columns;
            public int frameWidth;
            public int frameHeight;
            public float pivotX;
            public float pivotY;
            public float fps;
            public bool loop;
        }

        [Serializable]
        sealed class Manifest
        {
            public string source;
            public string license;
            public int count;
            public Entry[] effects;
        }

        sealed class LoadedSheet
        {
            public Entry entry;
            public Sprite[] sprites;
        }

        sealed class Slot
        {
            public SpriteRenderer renderer;
            public LoadedSheet sheet;
            public float age;
            public float life;
            public bool loop;
            public bool active;
        }

        static DarklightPixelFXBank instance;
        static Dictionary<string, Entry> catalog;
        static bool catalogAttempted;

        readonly Dictionary<string, LoadedSheet> cache = new(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> usedKeys = new(StringComparer.OrdinalIgnoreCase);
        readonly Slot[] pool = new Slot[PoolCapacity];
        readonly Slot[] ambientPool = new Slot[AmbientCapacity];
        int cursor, strikeCounter, blockCounter, storyCounter, luciusCounter, transformCounter;

        public static DarklightPixelFXBank Current => instance;
        public static int DistinctEffectCount
        {
            get { EnsureCatalog(); return catalog?.Count ?? 0; }
        }
        public int UsedKeyCount => usedKeys.Count;
        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < pool.Length; i++) if (pool[i]?.active == true) n++;
                return n;
            }
        }
        public int StartedCount { get; private set; }
        public string LastKey { get; private set; }

        static readonly string[] KatanaLight = { "hit-spark", "hit-flash", "double-slash" };
        static readonly string[] KatanaHeavy = { "crit-hit", "spin-slash", "thrust" };
        static readonly string[] FistsLight = { "uppercut", "blunt-hit", "claw-swipe", "dagger-flurry" };
        static readonly string[] FistsHeavy = { "hammer-smash", "ground-slam", "heavy-landing" };
        static readonly string[] GuardSeq = { "parry", "shield-block", "ricochet" };
        static readonly string[] RupturaLight = { "zap-hit", "chain-lightning" };
        static readonly string[] RupturaHeavy = { "dark-explosion", "void-orb", "shadow-tendrils" };
        static readonly string[] SerafimLight = { "shadow-flames", "curse" };
        static readonly string[] SerafimHeavy = { "heavy-cleave", "hex-sigil", "life-steal" };
        static readonly string[] StoriesLight = { "sword-slash", "feather-burst", "spell-charge" };
        static readonly string[] StoriesHeavy = { "mana-burst", "sunburst", "time-stop", "rune-circle", "magic-circle-cast", "divine-shield", "arcane-orb" };
        static readonly string[] LuciusSeq = { "thrust", "scythe-reap", "arcane-orb", "chain-lightning" };
        static readonly string[] AmbientByChapter = { "torch", "brazier", "candle", "spirit-flame" };

        static void EnsureCatalog()
        {
            if (catalogAttempted) return;
            catalogAttempted = true;
            catalog = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            var text = DarklightDeliveryAssets.Load<TextAsset>(ManifestResource);
            if (text == null) return;
            var manifest = JsonUtility.FromJson<Manifest>(text.text);
            if (manifest?.effects == null) return;
            for (int i = 0; i < manifest.effects.Length; i++)
            {
                var e = manifest.effects[i];
                if (e != null && !string.IsNullOrEmpty(e.key))
                    catalog[e.key] = e;
            }
        }

        public static bool HasEffect(string key)
        {
            EnsureCatalog();
            return !string.IsNullOrEmpty(key) && catalog != null && catalog.ContainsKey(key);
        }

        public static DarklightPixelFXBank EnsureInstance()
        {
            if (instance != null) return instance;
            var lab = DarklightCombatLab.Instance;
            var host = new GameObject("PixelFXBank");
            if (lab != null) host.transform.SetParent(lab.transform, false);
            else DontDestroyOnLoad(host);
            instance = host.AddComponent<DarklightPixelFXBank>();
            return instance;
        }

        LoadedSheet Load(string key)
        {
            if (cache.TryGetValue(key, out var existing)) return existing;
            EnsureCatalog();
            if (catalog == null || !catalog.TryGetValue(key, out var entry)) return null;
            var tex = DarklightDeliveryAssets.Load<Texture2D>(FolderResource + entry.file);
            if (tex == null || entry.frames <= 0 || entry.columns <= 0 || entry.frameWidth <= 0 || entry.frameHeight <= 0)
                return null;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            int rows = Mathf.CeilToInt(entry.frames / (float)entry.columns);
            float ppu = Mathf.Max(48f, Mathf.Max(entry.frameWidth, entry.frameHeight) * 0.55f);
            var pivot = new Vector2(Mathf.Clamp01(entry.pivotX), Mathf.Clamp01(entry.pivotY));
            var sprites = new Sprite[entry.frames];
            for (int i = 0; i < entry.frames; i++)
            {
                int col = i % entry.columns;
                int row = i / entry.columns;
                float x = col * entry.frameWidth;
                float y = (rows - 1 - row) * entry.frameHeight;
                if (x + entry.frameWidth > tex.width || y < 0 || y + entry.frameHeight > tex.height) continue;
                sprites[i] = Sprite.Create(tex, new Rect(x, y, entry.frameWidth, entry.frameHeight), pivot, ppu, 0, SpriteMeshType.FullRect);
            }
            var loaded = new LoadedSheet { entry = entry, sprites = sprites };
            cache[key] = loaded;
            return loaded;
        }

        public static bool Play(string key, Vector3 position, Color tint, float scale = 1f, float angleDeg = 0f, int sortingOrder = 902, bool flipX = false)
        {
            var bank = EnsureInstance();
            return bank != null && bank.Spawn(bank.pool, ref bank.cursor, key, position, tint, scale, angleDeg, sortingOrder, flipX);
        }

        public static bool PlayStrike(Vector3 position, Vector2 dir, bool heavy, bool fists, bool stories, int form, bool block = false)
        {
            var bank = EnsureInstance();
            if (bank == null) return false;
            float angle = dir.sqrMagnitude > 0.001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
            if (block)
            {
                string gk = GuardSeq[bank.blockCounter++ % GuardSeq.Length];
                return Play(gk, position, new Color(1f, 0.88f, 0.52f), 0.88f, angle);
            }
            if (stories)
            {
                int idx = bank.storyCounter++;
                string sk = heavy ? StoriesHeavy[idx % StoriesHeavy.Length] : StoriesLight[idx % StoriesLight.Length];
                Color tint = idx % 2 == 0 ? new Color(0.32f, 1f, 0.58f) : new Color(0.95f, 0.84f, 0.38f);
                return Play(sk, position, tint, heavy ? 0.96f : 0.84f, angle);
            }
            int c = bank.strikeCounter++;
            if (fists)
            {
                string fk = heavy ? FistsHeavy[c % FistsHeavy.Length] : FistsLight[c % FistsLight.Length];
                Color tint = form == 1 ? new Color(0.84f, 0.36f, 1f) : form == 2 ? new Color(1f, 0.25f, 0.28f) : new Color(1f, 0.62f, 0.36f);
                return Play(fk, position, tint, heavy ? 0.96f : 0.84f, angle);
            }
            if (form == 1)
                return Play(heavy ? RupturaHeavy[c % RupturaHeavy.Length] : RupturaLight[c % RupturaLight.Length],
                    position, new Color(0.78f, 0.32f, 1f), heavy ? 0.82f : 0.88f, angle);
            if (form == 2)
                return Play(heavy ? SerafimHeavy[c % SerafimHeavy.Length] : SerafimLight[c % SerafimLight.Length],
                    position, new Color(1f, 0.22f, 0.26f), heavy ? 0.98f : 0.86f, angle);
            return Play(heavy ? KatanaHeavy[c % KatanaHeavy.Length] : KatanaLight[c % KatanaLight.Length],
                position, Color.white, heavy ? 0.92f : 0.82f, angle);
        }

        public static bool PlayLuciusStrike(Vector3 position, Vector2 dir, bool arconte, bool parry)
        {
            var bank = EnsureInstance();
            if (bank == null) return false;
            float angle = dir.sqrMagnitude > 0.001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
            if (parry) return Play("parry", position, new Color(1f, 0.84f, 0.38f), 0.92f, angle);
            string key = LuciusSeq[bank.luciusCounter++ % LuciusSeq.Length];
            Color tint = arconte ? DarklightRemaster.ArconteLight : new Color(0.65f, 0.80f, 1f);
            return Play(key, position, tint, arconte ? 1.02f : 0.86f, angle);
        }

        public static void PlayHeal(Vector3 position, bool aoe = false) =>
            Play(aoe ? "heal-aoe" : "heal", position, new Color(0.40f, 1f, 0.68f), aoe ? 1.1f : 0.92f, 0f, 905);

        public static void PlayLevelUp(Vector3 position) =>
            Play("level-up", position, new Color(1f, 0.84f, 0.36f), 1.05f, 0f, 908);

        public static void PlayDodge(Vector3 position, bool arriving) =>
            Play(arriving ? "blink-in" : "blink-out", position, new Color(0.76f, 0.56f, 1f), 0.84f, 0f, 899);

        public static void PlayTransform(Vector3 position, int form)
        {
            var bank = EnsureInstance();
            if (bank == null) return;
            string key = form == 2 ? "eclipse" : (bank.transformCounter++ % 2 == 0 ? "magic-circle-cast" : "shadow-tendrils");
            Color tint = form == 2 ? new Color(1f, 0.28f, 0.30f) : new Color(0.76f, 0.34f, 1f);
            Play(key, position, tint, 1.12f, 0f, 898);
        }

        public static void PlayFormAbility(Vector3 position, int form)
        {
            string key = form == 1 ? "chain-lightning" : form == 2 ? "dark-explosion" : "time-stop";
            Color tint = form == 1 ? new Color(0.80f, 0.34f, 1f) : form == 2 ? new Color(1f, 0.22f, 0.24f) : new Color(0.36f, 1f, 0.62f);
            Play(key, position, tint, 1.08f, 0f, 904);
        }

        public static void ClearAmbient()
        {
            if (instance == null) return;
            for (int i = 0; i < instance.ambientPool.Length; i++)
            {
                var s = instance.ambientPool[i];
                if (s != null) { s.active = false; if (s.renderer != null) s.renderer.enabled = false; }
            }
        }

        public static void PlaceAmbientForMap(int chapter, Vector2 spawn, Vector2 ally, Vector2 relic)
        {
            var bank = EnsureInstance();
            if (bank == null) return;
            ClearAmbient();
            string primary = AmbientByChapter[Mathf.Abs(chapter) % AmbientByChapter.Length];
            string secondary = AmbientByChapter[(Mathf.Abs(chapter) + 1) % AmbientByChapter.Length];
            Color tint = (chapter % 3) switch
            {
                1 => new Color(0.75f, 0.88f, 1f),
                2 => new Color(1f, 0.56f, 0.44f),
                _ => Color.white
            };
            int c = 0;
            bank.Spawn(bank.ambientPool, ref c, primary, new Vector3(spawn.x - 1.6f, spawn.y + 1.8f, 0), tint, 0.72f, 0f, 120, false);
            bank.Spawn(bank.ambientPool, ref c, primary, new Vector3(spawn.x + 1.6f, spawn.y + 1.8f, 0), tint, 0.72f, 0f, 120, false);
            bank.Spawn(bank.ambientPool, ref c, secondary, new Vector3(ally.x + 0.9f, ally.y + 0.2f, 0), tint, 0.62f, 0f, 118, false);
            bank.Spawn(bank.ambientPool, ref c, "spirit-flame", new Vector3(relic.x, relic.y + 0.2f, 0), new Color(0.36f, 1f, 0.72f), 0.60f, 0f, 118, false);
        }

        bool Spawn(Slot[] targetPool, ref int targetCursor, string key, Vector3 position, Color tint, float scale, float angleDeg, int sortingOrder, bool flipX)
        {
            var sheet = Load(key);
            if (sheet == null || sheet.sprites.Length == 0 || sheet.sprites[0] == null) return false;

            var slot = targetPool[targetCursor];
            if (slot == null)
            {
                var obj = new GameObject("PFX");
                obj.transform.SetParent(transform, false);
                var sr = obj.AddComponent<SpriteRenderer>();
                slot = targetPool[targetCursor] = new Slot { renderer = sr };
            }
            targetCursor = (targetCursor + 1) % targetPool.Length;

            bool reduced = DarklightCampaign.Instance?.ReducedFlashes == true;
            float fps = Mathf.Max(6f, sheet.entry.fps);
            slot.sheet = sheet;
            slot.age = 0f;
            slot.life = sheet.entry.frames / fps;
            slot.loop = sheet.entry.loop;
            slot.active = true;

            var r = slot.renderer;
            r.sprite = sheet.sprites[0];
            r.transform.position = position;
            r.transform.rotation = Quaternion.Euler(0, 0, angleDeg);
            r.transform.localScale = Vector3.one * (scale * (reduced ? 0.72f : 1f));
            r.flipX = flipX;
            r.color = reduced ? new Color(tint.r, tint.g, tint.b, tint.a * 0.45f) : tint;
            r.sortingOrder = sortingOrder;
            r.enabled = true;

            usedKeys.Add(key);
            StartedCount++;
            LastKey = key;
            return true;
        }

        void AdvancePool(Slot[] targetPool, float dt)
        {
            for (int i = 0; i < targetPool.Length; i++)
            {
                var s = targetPool[i];
                if (s == null || !s.active || s.sheet == null) continue;
                s.age += dt;
                if (!s.loop && s.age >= s.life)
                {
                    s.active = false;
                    s.renderer.enabled = false;
                    continue;
                }
                float t = s.loop ? Mathf.Repeat(s.age, s.life) : s.age;
                int idx = Mathf.Clamp((int)(t * Mathf.Max(6f, s.sheet.entry.fps)), 0, s.sheet.sprites.Length - 1);
                var sp = s.sheet.sprites[idx];
                if (sp != null) s.renderer.sprite = sp;
            }
        }

        void Update()
        {
            if (DarklightCombatLab.Instance?.Paused == true) return;
            float dt = Time.unscaledDeltaTime;
            AdvancePool(pool, dt);
            AdvancePool(ambientPool, dt);
        }

        void OnDestroy()
        {
            foreach (var kv in cache)
            {
                if (kv.Value?.sprites == null) continue;
                for (int i = 0; i < kv.Value.sprites.Length; i++)
                    if (kv.Value.sprites[i] != null) Destroy(kv.Value.sprites[i]);
            }
            cache.Clear();
            if (instance == this) instance = null;
        }
    }
}
