using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Bounded, pooled runtime player for all 48 curated patch-gg/pixelfx (MIT) sheets.
    /// Exclusively handles combat impacts, slashes, and sparks with aspect-preserving uniform scale,
    /// per-effect duration/speed tuning, and hit deduplication.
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

        readonly struct EffectProfile
        {
            public readonly float worldSize;
            public readonly float speed;
            public readonly float maxLife;
            public readonly bool orientToDir;

            public EffectProfile(float worldSize, float speed, float maxLife, bool orientToDir = true)
            {
                this.worldSize = worldSize;
                this.speed = speed;
                this.maxLife = maxLife;
                this.orientToDir = orientToDir;
            }
        }

        sealed class LoadedSheet
        {
            public Entry entry;
            public Sprite[] sprites;
            public float ppu;
        }

        sealed class Slot
        {
            public SpriteRenderer renderer;
            public LoadedSheet sheet;
            public float age;
            public float life;
            public float playbackFps;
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
        int lastStrikeFrame = -1;
        Vector2 lastStrikePos;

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

        static EffectProfile GetProfile(string key) => key switch
        {
            // Original gold lightning; the strike remains vertical at its bottom anchor.
            "thunder-strike" => new(3f, 1f, .40f, false),
            "thunder-ground" => new(1.9f, 1f, .40f, false),
            "thunder-dodge" => new(1.35f, 1f, .30f, true),
            "thunder-trail" => new(1.9f, 1f, .30f, true),
            // Light impacts & sparks: crisp, compact, fast.
            "hit-spark"      => new(1.15f, 1.45f, 0.34f, true),
            "hit-flash"      => new(0.95f, 1.60f, 0.24f, false),
            "blunt-hit"      => new(1.15f, 1.45f, 0.36f, false),
            "zap-hit"        => new(1.25f, 1.40f, 0.36f, true),

            // Heavy impacts: noticeably larger and punchier, capped duration.
            "crit-hit"       => new(1.85f, 1.35f, 0.52f, true),
            "ground-slam"    => new(2.15f, 2.10f, 0.72f, false),
            "heavy-landing"  => new(1.80f, 1.75f, 0.52f, false),

            // Katana slashes: oriented along strike vector.
            "sword-slash"    => new(1.55f, 1.45f, 0.38f, true),
            "double-slash"   => new(1.65f, 1.55f, 0.40f, true),
            "heavy-cleave"   => new(2.15f, 1.75f, 0.56f, true),
            "spin-slash"     => new(1.90f, 1.50f, 0.42f, true),
            "thrust"         => new(1.75f, 1.45f, 0.36f, true),
            "scythe-reap"    => new(2.05f, 1.85f, 0.58f, true),

            // Fists & Greaves.
            "uppercut"       => new(1.45f, 1.40f, 0.38f, false),
            "hammer-smash"   => new(1.95f, 1.80f, 0.58f, true),
            "claw-swipe"     => new(1.40f, 1.45f, 0.38f, true),
            "dagger-flurry"  => new(1.45f, 1.45f, 0.38f, true),

            // Guard & Parry.
            "parry"          => new(1.45f, 1.45f, 0.40f, true),
            "shield-block"   => new(1.30f, 1.45f, 0.38f, false),
            "ricochet"       => new(1.40f, 1.50f, 0.38f, true),

            // Magic / Ruptura / Serafim / Stories (snappier on strikes so nothing lingers).
            "veil-amber" or "veil-rupture" or "veil-seraph" or "veil-stories" => new(2.45f, 1f, 0f, false),
            "veil-shrine" => new(1.65f, 1f, 0f, false),
            "veil-impact" => new(1.32f, 1f, 0f, false),
            "arc065-hit" => new(1.42f, 1f, 0f, true),
            "arc065-heavy" => new(1.72f, 1f, 0f, false),
            "arc065-break" => new(1.58f, 1f, 0f, false),
            "veil-ward" => new(1.36f, 1f, 0f, false),
            "arcane-orb"        => new(1.55f, 1.90f, 0.56f, false),
            "magic-circle-cast" => new(2.30f, 2.50f, 0.92f, false),
            "mana-burst"        => new(1.85f, 1.85f, 0.58f, false),
            "rune-circle"       => new(1.90f, 2.40f, 0.72f, false),
            "spell-charge"      => new(1.25f, 1.65f, 0.42f, false),
            "time-stop"         => new(2.10f, 2.60f, 0.85f, false),
            "chain-lightning"   => new(1.90f, 1.75f, 0.52f, true),
            "eclipse"           => new(2.50f, 2.40f, 1.15f, false),
            "dark-explosion"    => new(2.10f, 2.60f, 0.72f, false),
            "shadow-flames"     => new(1.35f, 1.90f, 0.46f, false),
            "shadow-tendrils"   => new(1.95f, 2.20f, 0.68f, false),
            "blink-in"          => new(1.30f, 1.60f, 0.40f, false),
            "blink-out"         => new(1.30f, 1.60f, 0.40f, false),
            "feather-burst"     => new(1.65f, 2.00f, 0.56f, false),
            "sunburst"          => new(1.95f, 2.30f, 0.68f, false),
            "divine-shield"     => new(1.45f, 1.90f, 0.56f, false),
            "curse"             => new(1.30f, 2.20f, 0.52f, false),
            "hex-sigil"         => new(1.85f, 2.40f, 0.66f, false),
            "life-steal"        => new(1.65f, 1.85f, 0.52f, true),
            "void-orb"          => new(1.75f, 2.10f, 0.62f, false),

            // Ambient loops: subtle, unrotated.
            "brazier"        => new(0.95f, 1.00f, 0f, false),
            "torch"          => new(0.90f, 1.00f, 0f, false),
            "candle"         => new(0.68f, 1.00f, 0f, false),
            "spirit-flame"   => new(0.82f, 1.00f, 0f, false),

            // UI & progression.
            "heal"           => new(1.45f, 1.35f, 0.72f, false),
            "heal-aoe"       => new(2.10f, 1.45f, 0.85f, false),
            "achievement"    => new(1.75f, 1.15f, 1.25f, false),
            "level-up"       => new(2.00f, 1.35f, 1.05f, false),
            _                => new(1.40f, 1.35f, 0.45f, true)
        };

        // Original 64 px sheets share the existing PixelFX cache, pool and pause policy.
        static readonly string[] Ascension = { "veil-amber", "veil-rupture", "veil-seraph", "veil-stories" };

        static void RegisterVeil(string key, int fps)
        {
            catalog[key] = new Entry { key=key, file=key, frames=12, columns=4,
                frameWidth=64, frameHeight=64, pivotX=.5f, pivotY=.5f, fps=fps };
        }

        internal static Sprite ThunderDischarge(int variant, int cel)
            => DarklightThunderBoltAtlas.Frame(variant,cel);

        internal static Sprite Frame065(string key, int frame)
        {
            var sheet = EnsureInstance().Load(key);
            return sheet?.sprites[Mathf.Clamp(frame, 0, 11)];
        }

        internal static Sprite SaveGlyph(int frame)
        {
            var sheet = EnsureInstance().Load("veil-save");
            return sheet?.sprites[Mathf.Clamp(frame,0,11)];
        }

        static void EnsureCatalog()
        {
            if (catalogAttempted) return;
            catalogAttempted = true;
            catalog = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            foreach (var key in Ascension) RegisterVeil(key, 14);
            RegisterVeil("veil-shrine", 13);
            RegisterVeil("veil-save", 15);
            RegisterVeil("veil-impact", 40);
            RegisterVeil("veil-ward", 46);
            for(int region=1;region<=10;region++) RegisterVeil("region065-"+region.ToString("00"), 6);
            foreach(string name in new[]{"portal065-threshold","portal065-footsteps","portal065-convergence",
                "loki065-mantle","loki065-ward","loki065-diadem","loki065-wake","arc065-focus"})
                RegisterVeil(name,16);
            RegisterVeil("arc065-hit",42);
            RegisterVeil("arc065-heavy",34);
            RegisterVeil("arc065-break",38);
            RegisterVeil("thunder-strike",30);
            catalog["thunder-strike"].pivotY = 0f;
            RegisterVeil("thunder-ground",30);
            RegisterVeil("thunder-dodge",40);
            RegisterVeil("thunder-trail",40);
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
            // Derive PPU from largest frame dimension so 1.0 localScale == 1.0 world unit while keeping exact aspect ratio.
            float ppu = Mathf.Max(1f, Mathf.Max(entry.frameWidth, entry.frameHeight));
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
            var loaded = new LoadedSheet { entry = entry, sprites = sprites, ppu = ppu };
            cache[key] = loaded;
            return loaded;
        }

        public static void PrewarmCombat()
        {
            var bank = EnsureInstance();
            if (bank == null) return;
            string[] core = {
                "hit-spark", "hit-flash", "double-slash", "crit-hit", "spin-slash", "thrust",
                "uppercut", "blunt-hit", "hammer-smash", "ground-slam", "parry", "shield-block",
                "zap-hit", "dark-explosion", "shadow-flames", "heavy-cleave", "sword-slash",
                "feather-burst", "mana-burst", "sunburst", "scythe-reap", "arcane-orb",
                "chain-lightning", "heal", "blink-out"
            };
            for (int i = 0; i < core.Length; i++) bank.Load(core[i]);
        }

        public static bool Play(string key, Vector3 position, Color tint, float scale = 1f, float angleDeg = 0f, int sortingOrder = -1, bool flipX = false)
        {
            var bank = EnsureInstance();
            int resolvedOrder = sortingOrder < 0 ? DarklightSorting.OrderForY(position.y) + 2 : sortingOrder;
            return bank != null && bank.Spawn(bank.pool, ref bank.cursor, key, position, tint, scale, angleDeg, resolvedOrder, flipX);
        }

        public static bool PlayStrike(Vector3 position, Vector2 dir, bool heavy, bool fists, bool stories, int form, bool block = false)
        {
            var bank = EnsureInstance();
            if (bank == null) return false;
            // Deduplicate redundant calls for the same hit in the same frame and location.
            if (bank.lastStrikeFrame == Time.frameCount && ((Vector2)position - bank.lastStrikePos).sqrMagnitude < 0.04f)
                return true;
            bank.lastStrikeFrame = Time.frameCount;
            bank.lastStrikePos = position;

            float angle = dir.sqrMagnitude > 0.001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
            bool flip = dir.x < -0.05f && Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            if (stories && fists && form == 2)
            {
                DarklightRemaster.ContactLight(position, DarklightRemaster.UltimateLokiEmerald, .28f, 1.8f, .08f);
                string contact = block ? "arc065-break" : heavy ? "arc065-heavy" : "arc065-hit";
                return Play(contact, position, Color.white, 1f, angle)
                    || Play("veil-impact", position, Color.white, block ? .68f : heavy ? 1.25f : 1f);
            }
            if (block)
            {
                string gk = GuardSeq[bank.blockCounter++ % GuardSeq.Length];
                return Play(gk, position, new Color(1f, 0.88f, 0.52f), 1f, angle, -1, false);
            }
            if (stories)
            {
                int idx = bank.storyCounter++;
                string sk = heavy ? StoriesHeavy[idx % StoriesHeavy.Length] : StoriesLight[idx % StoriesLight.Length];
                Color tint = idx % 2 == 0 ? new Color(0.32f, 1f, 0.58f) : new Color(0.95f, 0.84f, 0.38f);
                return Play(sk, position, tint, heavy ? 1.05f : 0.92f, angle, -1, false);
            }
            int c = bank.strikeCounter++;
            if (fists)
            {
                string fk = heavy ? FistsHeavy[c % FistsHeavy.Length] : FistsLight[c % FistsLight.Length];
                Color tint = form == 1 ? new Color(0.84f, 0.36f, 1f) : form == 2 ? new Color(1f, 0.25f, 0.28f) : new Color(1f, 0.62f, 0.36f);
                return Play(fk, position, tint, heavy ? 1.04f : 0.92f, angle, -1, flip);
            }
            if (form == 1)
                return Play(heavy ? RupturaHeavy[c % RupturaHeavy.Length] : RupturaLight[c % RupturaLight.Length],
                    position, new Color(0.78f, 0.32f, 1f), heavy ? 1.02f : 0.94f, angle, -1, false);
            if (form == 2)
                return Play(heavy ? SerafimHeavy[c % SerafimHeavy.Length] : SerafimLight[c % SerafimLight.Length],
                    position, new Color(1f, 0.22f, 0.26f), heavy ? 1.04f : 0.92f, angle, -1, false);
            return Play(heavy ? KatanaHeavy[c % KatanaHeavy.Length] : KatanaLight[c % KatanaLight.Length],
                position, Color.white, heavy ? 1.06f : 0.94f, angle, -1, false);
        }

        public static bool PlayLuciusStrike(Vector3 position, Vector2 dir, bool arconte, bool parry)
        {
            var bank = EnsureInstance();
            if (bank == null) return false;
            float angle = dir.sqrMagnitude > 0.001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
            if (parry) return Play("parry", position, new Color(1f, 0.84f, 0.38f), 1.05f, angle);
            string key = LuciusSeq[bank.luciusCounter++ % LuciusSeq.Length];
            Color tint = arconte ? DarklightRemaster.ArconteLight : new Color(0.65f, 0.80f, 1f);
            return Play(key, position, tint, arconte ? 1.08f : 0.92f, angle);
        }

        public static void PlayHeal(Vector3 position, bool aoe = false) =>
            Play(aoe ? "heal-aoe" : "heal", position, new Color(0.40f, 1f, 0.68f), 1f, 0f, 905);

        public static void PlayLevelUp(Vector3 position, int form = 0, bool stories = false)
        {
            int variant = stories ? 3 : Mathf.Clamp(form, 0, 2);
            if (!Play(Ascension[variant], position, Color.white, 1f, 0f, 908))
                Play("level-up", position, new Color(1f, .84f, .36f), 1f, 0f, 908);
        }

        public static void PlayDodge(Vector3 position, bool arriving) =>
            Play(arriving ? "blink-in" : "blink-out", position, new Color(0.76f, 0.56f, 1f), 1f, 0f, 899);

        public static void PlayTransform(Vector3 position, int form)
        {
            var bank = EnsureInstance();
            if (bank == null) return;
            string key = form == 2 ? "eclipse" : (bank.transformCounter++ % 2 == 0 ? "magic-circle-cast" : "shadow-tendrils");
            Color tint = form == 2 ? new Color(1f, 0.28f, 0.30f) : new Color(0.76f, 0.34f, 1f);
            Play(key, position, tint, 1f, 0f, 898);
        }

        public static void PlayFormAbility(Vector3 position, int form)
        {
            string key = form == 1 ? "chain-lightning" : form == 2 ? "dark-explosion" : "time-stop";
            Color tint = form == 1 ? new Color(0.80f, 0.34f, 1f) : form == 2 ? new Color(1f, 0.22f, 0.24f) : new Color(0.36f, 1f, 0.62f);
            Play(key, position, tint, 1.05f, 0f, 904);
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
            bank.Spawn(bank.ambientPool, ref c, primary, new Vector3(spawn.x - 1.6f, spawn.y + 1.8f, 0), tint, 1f, 0f, 120, false);
            bank.Spawn(bank.ambientPool, ref c, primary, new Vector3(spawn.x + 1.6f, spawn.y + 1.8f, 0), tint, 1f, 0f, 120, false);
            bank.Spawn(bank.ambientPool, ref c, secondary, new Vector3(ally.x + 0.9f, ally.y + 0.2f, 0), tint, 0.9f, 0f, 118, false);
            bank.Spawn(bank.ambientPool, ref c, "spirit-flame", new Vector3(relic.x, relic.y + 0.2f, 0), new Color(0.36f, 1f, 0.72f), 0.9f, 0f, 118, false);
        }

        bool Spawn(Slot[] targetPool, ref int targetCursor, string key, Vector3 position, Color tint, float scaleMul, float angleDeg, int sortingOrder, bool flipX)
        {
            var sheet = Load(key);
            if (sheet == null || sheet.sprites.Length == 0 || sheet.sprites[0] == null) return false;

            var profile = GetProfile(key);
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
            float baseFps = Mathf.Max(6f, sheet.entry.fps);
            float playbackFps = baseFps * profile.speed;
            float rawLife = sheet.entry.frames / playbackFps;
            float life = !sheet.entry.loop && profile.maxLife > 0f ? Mathf.Min(rawLife, profile.maxLife) : rawLife;

            slot.sheet = sheet;
            slot.age = 0f;
            slot.life = life;
            slot.playbackFps = playbackFps;
            slot.loop = sheet.entry.loop;
            slot.active = true;

            float uniformScale = profile.worldSize * scaleMul * (reduced ? 0.74f : 1f);
            var r = slot.renderer;
            r.sprite = sheet.sprites[0];
            r.transform.position = position;
            r.transform.rotation = profile.orientToDir ? Quaternion.Euler(0, 0, angleDeg) : Quaternion.identity;
            // Strictly uniform scaling preserves the exact aspect ratio of every spritesheet.
            r.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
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
                int idx = Mathf.Clamp((int)(t * s.playbackFps), 0, s.sheet.sprites.Length - 1);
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
