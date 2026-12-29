#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Darklight.Tests
{
    // Editor-only, explicit opt-in. No Resources folder, scene asset, build hook or campaign change.
    public sealed class DarklightWinterPrologueTests
    {
        internal static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../qa0662/winter"));
        static readonly MethodInfo LateView = typeof(DarklightCharacterView).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnityTest]
        public IEnumerator CaptureNewMapAndOriginalComparison()
        {
            if (Environment.GetEnvironmentVariable("DARKLIGHT_WINTER_PREVIEW") != "1")
                Assert.Ignore("Local proposal only: set DARKLIGHT_WINTER_PREVIEW=1 to opt in.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Winter preview needs a graphics device for genuine PlayMode evidence.");
            Directory.CreateDirectory(Output);
            string save = Path.Combine(Application.dataPath,"../work/winter-tests", "isolated-progress-" + Guid.NewGuid() + ".json");
            using var storage = DarklightProgress.IsolateStorageForTests(save);
            bool silent = DarklightAutomation.Silent, audioPause = AudioListener.pause;
            float volume = AudioListener.volume;
            GameObject root = null;
            try
            {
                DarklightAutomation.Silent = true; AudioListener.pause = true; AudioListener.volume = 0;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null; yield return null;
                var game = DarklightCampaign.Instance; var lab = DarklightCombatLab.Instance;
                Assert.That(game, Is.Not.Null); Assert.That(lab?.Player, Is.Not.Null);
                game.PreviewCampaign();
                // Map construction is a coroutine; wait for the real scene, not just the first frame.
                for (int i = 0; i < 180 && (game.Map == null || game.LevelRootName == ""); i++) yield return null;
                for (int i = 0; i < 20; i++) yield return null;
                lab.SetPaused(true); game.SelectSkin(0, false);
                game.Progress.equippedWeapon = 0; game.Weapons.Restore();
                foreach (var enemy in game.MapEnemies) if (enemy != null) enemy.enabled = false;
                var player = lab.Player; var view = player.GetComponent<DarklightCharacterView>();
                var art = player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                player.ResetModel(); player.Model.Tick(1f / 30, new CombatInput { aim = Vector2.down });
                view.Present(player.Model, Vector2.zero, 1f / 30); LateView.Invoke(view, null);
                Assert.That(art.sprite, Is.Not.Null);
                string originalSprite = art.sprite.name;
                Capture(Path.Combine(Output, "00-original-phase1.png"));
                var timing = new List<string> { "scenario,width,height,samples,total_ms,render_ms_mean,render_ms_p95,working_set_bytes,unity_allocated_bytes" };
                Measure("original-phase1", timing, lab);

                // Hide the complete original level and every non-player sprite before creating new geometry.
                game.enabled = false; player.enabled = false;
                var body = player.GetComponent<Rigidbody2D>(); body.simulated = false;
                foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    if (!renderer.transform.IsChildOf(player.transform)) renderer.enabled = false;
                foreach (var light in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                    if (light.lightType != Light2D.LightType.Global) { light.enabled = false; light.intensity = 0; light.gameObject.SetActive(false); }
                var atmosphere = DarklightAtmosphereController.Current;
                if (atmosphere != null)
                {
                    // Retain native Gothic actor-light/normal-map contracts; hide only its old map FX root.
                    atmosphere.SetEffectsEnabled(true);
                    var oldFxRoot = typeof(DarklightAtmosphereController).GetField("effectsRoot", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(atmosphere) as Transform;
                    if (oldFxRoot != null) oldFxRoot.gameObject.SetActive(false);
                }
                var follow = lab.WorldCamera.GetComponent<DarklightLabCamera>();
                if (follow != null) follow.enabled = false;
                root = new GameObject("WinterPrologue_OptIn_TestOnly");
                var winter = root.AddComponent<DarklightWinterProloguePreview>();
                winter.Initialize(lab, game, art);
                Assert.That(winter.InRoute(winter.Pixel(620, 940)), Is.True);
                Assert.That(winter.InRoute(winter.Pixel(90, 350)), Is.False, "Cliffs and pines are outside the new navigation.");
                Assert.That(winter.InRoute(winter.Pixel(1260, 590)), Is.True, "New lift branch must be reachable.");
                winter.Step(1f / 30, Vector2.zero);
                Assert.That(art.sprite.name, Is.EqualTo(originalSprite), "Fabius uses the existing complete game sprite.");
                Assert.That(art.color, Is.EqualTo(Color.white));
                Capture(Path.Combine(Output, "01-winter-entry.png"));
                var log = new List<string> { "frame,time,x,y,sprite,footprints,snow,wind" };
                var frames = new List<string>(); string gif = Path.Combine(Output, "GifFrames"); Directory.CreateDirectory(gif);
                // Real player model and complete authored frames, deterministic 30 Hz movement, no storyboard mockup.
                int frame = 0;
                foreach (var waypoint in winter.MainRoute)
                {
                    int guard = 0;
                    while (Vector2.Distance(player.transform.position, waypoint) > .09f && guard++ < 240)
                    {
                        winter.Step(1f / 30, (waypoint - (Vector2)player.transform.position).normalized);
                        if ((frame++ % 10) == 0 && frames.Count < 72)
                        {
                            string name = frames.Count.ToString("D3") + ".png";
                            Capture(Path.Combine(gif, name)); frames.Add(name);
                            log.Add(FormattableString.Invariant($"{frame},{winter.Clock:F3},{player.transform.position.x:F3},{player.transform.position.y:F3},{art.sprite.name},{winter.FootprintCount},{winter.SnowCount},{winter.Wind:F3}"));
                        }
                        Assert.That(winter.InRoute(player.transform.position), Is.True);
                    }
                    Assert.That(guard, Is.LessThan(240), "New independent route must remain traversable.");
                }
                Capture(Path.Combine(Output, "02-winter-monastery.png"));
                winter.Teleport(winter.Pixel(1260, 590)); winter.Step(1f / 30, Vector2.zero);
                Capture(Path.Combine(Output, "03-winter-rune-lift.png"));
                winter.Teleport(winter.Pixel(720, 580)); winter.Step(1f / 30, Vector2.zero);
                Capture(Path.Combine(Output, "04-winter-crossroads.png"));
                int count = winter.FootprintCount;
                for (int i = 0; i < 300; i++) winter.Step(1f / 30, Vector2.zero);
                Assert.That(winter.FootprintCount, Is.LessThanOrEqualTo(count));
                Assert.That(winter.FootprintCount, Is.Zero, "Temporary tracks disappear without altering the map texture.");
                float clock = winter.Clock; winter.Paused = true; winter.Step(1, Vector2.up);
                Assert.That(winter.Clock, Is.EqualTo(clock)); winter.Paused = false;
                winter.Effects = false; winter.Step(1f / 30, Vector2.zero);
                Capture(Path.Combine(Output, "05-winter-effects-off.png")); Measure("winter-effects-off", timing, lab);
                winter.Effects = true; winter.Step(1f / 30, Vector2.zero);
                Capture(Path.Combine(Output, "06-winter-effects-on.png")); Measure("winter-effects-on", timing, lab);
                Measure("winter-effects-on-repeat", timing, lab);
                winter.Effects = false; winter.Step(1f / 30, Vector2.zero); Measure("winter-effects-off-repeat", timing, lab);
                winter.Effects = true; winter.Step(1f / 30, Vector2.zero);
                File.WriteAllLines(Path.Combine(gif, "frames.txt"), frames);
                File.WriteAllText(Path.Combine(gif, "timing.txt"), "Deterministic 30 Hz player simulation, capture every 10 steps (3 fps), 1920x1080. Genuine Unity camera + HUD. Not a measured gameplay FPS sample.");
                File.WriteAllLines(Path.Combine(Output, "winter-captures.csv"), log);
                File.WriteAllLines(Path.Combine(Output, "render-cost.csv"), timing);
                File.WriteAllText(Path.Combine(Output, "runtime-receipt.txt"),
                    $"Unity={Application.unityVersion}\nGPU={SystemInfo.graphicsDeviceName}\nAPI={SystemInfo.graphicsDeviceType}\nCPU={SystemInfo.processorType}\nPipeline={GraphicsSettings.currentRenderPipeline?.name}\nQuality={QualitySettings.names[QualitySettings.GetQualityLevel()]}\nGothicQuality={DarklightRemaster.QualityLevel}\nNormalMapsSetting={DarklightRemaster.NormalMapsEnabled}\nEnvironmentNormalMap=none; new art has baked material shading, no fabricated normals\nParticleFX=bounded test pool + reused urban_steam clip\nOriginalSprite={originalSprite}\nPixelFilter={art.sprite.texture.filterMode}\nTestOnly=true; personal storage isolated; audio silent; official campaign unchanged\n");
                // Optional local manual session; never extends normal tests or official gameplay.
                if (int.TryParse(Environment.GetEnvironmentVariable("DARKLIGHT_WINTER_INTERACTIVE_SECONDS"), out int seconds) && seconds > 0)
                {
                    winter.Interactive = true; winter.Teleport(winter.MainRoute[0]);
                    float until = Time.realtimeSinceStartup + Mathf.Clamp(seconds, 1, 600);
                    while (Time.realtimeSinceStartup < until && !winter.ExitRequested) yield return null;
                }
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                DarklightTestCleanup.ResetCampaignAndStorage();
                DarklightAutomation.Silent = silent; AudioListener.pause = audioPause; AudioListener.volume = volume;
                foreach (string suffix in new[] { "", ".bak", ".tmp", ".visual", ".visual.tmp" }) if (File.Exists(save + suffix)) File.Delete(save + suffix);
            }
        }

        static void Capture(string path)
        {
            var active = RenderTexture.active; Texture2D image = null;
            try
            {
                using var capture = new DarklightNativeCapture.FrameSession(1920, 1080);
                capture.RenderFrame(); RenderTexture.active = capture.Target;
                image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(1024));
            }
            finally { RenderTexture.active = active; if (image != null) Object.DestroyImmediate(image); }
        }

        static void Measure(string scenario, List<string> rows, DarklightCombatLab lab)
        {
            // Blocking GPU flush includes CPU submission + GPU completion; not standalone FPS or VRAM.
            using var session = new DarklightNativeCapture.FrameSession(1920, 1080);
            for (int i = 0; i < 20; i++) { session.RenderFrame(); session.FlushGpu(); }
            const int samples = 90; var times = new double[samples]; var watch = new Stopwatch();
            for (int i = 0; i < samples; i++)
            {
                watch.Restart(); session.RenderFrame(); session.FlushGpu(); watch.Stop(); times[i] = watch.Elapsed.TotalMilliseconds;
            }
            double sum = 0; foreach (double ms in times) sum += ms; Array.Sort(times);
            rows.Add(string.Join(",", scenario, "1920", "1080", samples.ToString(), sum.ToString("F3", CultureInfo.InvariantCulture),
                (sum / samples).ToString("F3", CultureInfo.InvariantCulture), times[(int)Math.Ceiling(samples * .95) - 1].ToString("F3", CultureInfo.InvariantCulture),
                Process.GetCurrentProcess().WorkingSet64.ToString(), UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong().ToString()));
        }
    }

    // Lives exclusively in the test assembly and is created only by the explicit test above.
    public sealed class DarklightWinterProloguePreview : MonoBehaviour
    {
        const float Ppu = 48; const int SnowBudget = 42, TrackBudget = 24;
        DarklightCombatLab lab; DarklightCampaign game; DarklightCharacterView view; SpriteRenderer actor;
        readonly List<Object> owned = new(); readonly List<SpriteRenderer> modules = new();
        readonly SpriteRenderer[] snow = new SpriteRenderer[SnowBudget], tracks = new SpriteRenderer[TrackBudget], breath = new SpriteRenderer[4];
        readonly Vector2[] snowPosition = new Vector2[SnowBudget]; readonly float[] trackBorn = new float[TrackBudget];
        readonly Light2D[] torches = new Light2D[4];
        DarklightGraphicEvolution.ClipData steam; Material fxMaterial; Vector2 lastTrack; int trackCursor;
        DarklightRemaster lighting;
        public Vector2[] MainRoute { get; private set; }
        Vector2[] branch, west;
        public bool Interactive, Paused, ExitRequested, Effects = true;
        public float Clock { get; private set; }
        public float Wind { get; private set; }
        public int SnowCount => Effects ? SnowBudget : 0;
        public int FootprintCount { get { int n = 0; foreach (var t in tracks) if (t != null && t.enabled) n++; return n; } }
        public Vector2 Pixel(float x, float y) => new((x - 768) / Ppu, (512 - y) / Ppu);
        static readonly MethodInfo LateView = typeof(DarklightCharacterView).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo LightLate = typeof(Light2D).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo ActorLight = typeof(DarklightRemaster).GetMethod("UpdateActorLighting", BindingFlags.Instance | BindingFlags.NonPublic);

        public void Initialize(DarklightCombatLab owner, DarklightCampaign campaign, SpriteRenderer renderer)
        {
            lab = owner; game = campaign; actor = renderer; view = lab.Player.GetComponent<DarklightCharacterView>();
            lighting = Object.FindFirstObjectByType<DarklightRemaster>();
            MainRoute = Points(new[] { new Vector2(620, 940), new(630, 875), new(685, 815), new(760, 750), new(795, 695), new(775, 640), new(720, 580), new(718, 520), new(747, 467), new(815, 423), new(900, 400), new(995, 368), new(1065, 320), new(1080, 287) });
            branch = Points(new[] { new Vector2(720, 580), new(840, 578), new(930, 620), new(1030, 642), new(1140, 628), new(1260, 590) });
            west = Points(new[] { new Vector2(720, 580), new(620, 584), new(530, 604), new(442, 594), new(400, 565) });
            var map = Texture("WinterPrologueMap-v2.png");
            var back = Sprite.Create(map, new Rect(0, 0, map.width, map.height), new Vector2(.5f, .5f), Ppu); owned.Add(back);
            fxMaterial = new Material(Shader.Find("Sprites/Default")); owned.Add(fxMaterial);
            var background = Create("NewWinterTerrain", back, -30000); background.sharedMaterial = fxMaterial;
            // Generated original modules are separate sprites, never an edit of the campaign atlas.
            var atlas = Texture("WinterPrologueModules-v2.png");
            var sprites = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                sprites[i] = Sprite.Create(atlas, new Rect((i % 3) * 512, (1 - i / 3) * 512, 512, 512), new Vector2(.5f, .15f), 160);
                owned.Add(sprites[i]);
            }
            AddModule("OriginalPowderTile", sprites[1], Pixel(830, 755), -29000, .8f);
            AddModule("OriginalSlateTile", sprites[0], Pixel(1250, 612), -28999, .52f);
            AddModule("RuneShard", sprites[2], Pixel(920, 660), -28998, .5f);
            AddModule("RuinedRuneGear", sprites[3], Pixel(460, 685), -28997, .65f);
            AddModule("BrokenButtress", sprites[4], Pixel(1050, 485), -28996, .65f);
            AddModule("WarmBrazier", sprites[5], Pixel(650, 670), -28995, .55f);
            Sprite flake = PixelSprite(false), footprint = PixelSprite(true);
            for (int i = 0; i < SnowBudget; i++)
            {
                snow[i] = Create("SnowDepth" + i % 3 + "_" + i, flake, i % 3 == 2 ? 22000 : -8000 + i);
                snow[i].transform.localScale = Vector3.one * (.55f + (i % 3) * .45f);
                snowPosition[i] = new Vector2(-15 + Mathf.Repeat(i * 7.137f, 30), -10 + Mathf.Repeat(i * 3.731f, 20));
            }
            for (int i = 0; i < TrackBudget; i++) { tracks[i] = Create("TemporaryFootprint" + i, footprint, -10000); tracks[i].enabled = false; trackBorn[i] = -100; }
            steam = DarklightGraphicEvolution.GetClip("urban_steam");
            for (int i = 0; i < breath.Length; i++) { breath[i] = Create("ColdBreath" + i, steam?.Frames?[0] ?? flake, 22001); breath[i].enabled = false; }
            Vector2[] torchPixels = { new(562, 912), new(465, 552), new(1257, 555), new(1080, 263) };
            for (int i = 0; i < torches.Length; i++)
            {
                var go = new GameObject("WinterWarmLight" + i); go.transform.SetParent(transform); go.transform.position = Pixel(torchPixels[i].x, torchPixels[i].y);
                torches[i] = go.AddComponent<Light2D>(); torches[i].lightType = Light2D.LightType.Point; torches[i].color = new Color(1, .61f, .22f);
                torches[i].pointLightOuterRadius = 3.2f; torches[i].pointLightInnerRadius = .15f; torches[i].intensity = .65f;
                typeof(DarklightRemaster).GetMethod("RegisterReviewLight", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(lighting, new object[] { torches[i] });
            }
            // Label is in the captured HUD canvas; it never changes the approved HUD source asset.
            var labelObject = new GameObject("WinterPrologueProposalLabel", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            labelObject.transform.SetParent(lab.PixelHUD.canvas.transform, false);
            var label = labelObject.GetComponent<UnityEngine.UI.Text>();
            var existingText = lab.PixelHUD.canvas.GetComponentInChildren<UnityEngine.UI.Text>(true);
            label.font = existingText != null ? existingText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 9; label.alignment = TextAnchor.LowerCenter; label.color = new Color(.78f, .9f, 1);
            label.text = "ESTUDO CONCEITUAL | DARKLIGHT: SEVERANCE | WINTER PROLOGUE | MAPA EXPERIMENTAL INDEPENDENTE";
            var labelRect = labelObject.GetComponent<RectTransform>(); labelRect.anchorMin = new Vector2(0, 0); labelRect.anchorMax = new Vector2(1, 0);
            labelRect.pivot = new Vector2(.5f, 0); labelRect.sizeDelta = new Vector2(0, 17); labelRect.anchoredPosition = new Vector2(0, 5); owned.Add(labelObject);
            lab.WorldCamera.orthographicSize = 4.2f; lab.WorldCamera.aspect = 16f / 9;
            Teleport(MainRoute[0]); Step(1f / 30, Vector2.zero);
        }
        Vector2[] Points(Vector2[] points) { for (int i = 0; i < points.Length; i++) points[i] = Pixel(points[i].x, points[i].y); return points; }
        Texture2D Texture(string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(Path.Combine(DarklightWinterPrologueTests.Output, name)))) throw new InvalidDataException(name);
            texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp; owned.Add(texture); return texture;
        }
        Sprite PixelSprite(bool footprint)
        {
            int w = footprint ? 7 : 3, h = footprint ? 10 : 3; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (footprint ? ((x == 1 || x == 2) && y >= 1 && y <= 4) || ((x == 4 || x == 5) && y >= 5 && y <= 8) : x == 1 || y == 1) pixels[y * w + x] = Color.white;
            tex.SetPixels(pixels); tex.Apply(); tex.filterMode = FilterMode.Point; owned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * .5f, 48); owned.Add(sprite); return sprite;
        }
        SpriteRenderer Create(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite; r.sortingOrder = order; r.sharedMaterial = fxMaterial; return r;
        }
        void AddModule(string name, Sprite sprite, Vector2 at, int order, float scale)
        { var r = Create(name, sprite, order); r.transform.position = at; r.transform.localScale = Vector3.one * scale; modules.Add(r); }
        public bool InRoute(Vector2 p) => Near(p, MainRoute, .68f) || Near(p, branch, .56f) || Near(p, west, .58f);
        static bool Near(Vector2 p, Vector2[] route, float radius)
        {
            for (int i = 1; i < route.Length; i++)
            { Vector2 edge = route[i] - route[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - route[i - 1], edge) / edge.sqrMagnitude); if ((p - route[i - 1] - edge * t).sqrMagnitude <= radius * radius) return true; }
            return false;
        }
        public void Teleport(Vector2 p) { lab.Player.transform.position = p; lab.Player.GetComponent<Rigidbody2D>().position = p; lastTrack = p; }
        public void Step(float delta, Vector2 movement, bool dodge = false, bool attack = false)
        {
            if (Paused) return;
            float dt = Mathf.Clamp(delta, 0, .05f); Clock += dt;
            Vector2 position = lab.Player.transform.position;
            lab.Player.Model.Tick(dt, new CombatInput { move = movement, aim = movement.sqrMagnitude > .01f ? movement : lab.Player.Model.Facing, dodgePressed = dodge, lightPressed = attack });
            Vector2 motion = lab.Player.Model.Motion * DarklightMovementConfig.CanonicalWalkSpeed;
            Vector2 next = position + motion * dt;
            if (InRoute(next)) TeleportKeepingTracks(next);
            else
            {
                Vector2 x = position + new Vector2(motion.x * dt, 0), y = position + new Vector2(0, motion.y * dt);
                if (InRoute(x)) TeleportKeepingTracks(x); else if (InRoute(y)) TeleportKeepingTracks(y);
            }
            view.Present(lab.Player.Model, movement, dt); LateView.Invoke(view, null);
            position = lab.Player.transform.position;
            float halfW = lab.WorldCamera.orthographicSize * lab.WorldCamera.aspect;
            lab.WorldCamera.transform.position = new Vector3(Mathf.Clamp(position.x, -16 + halfW, 16 - halfW), Mathf.Clamp(position.y + .65f, -10.6667f + 4.2f, 10.6667f - 4.2f), -10);
            UpdateWeather(dt, position);
            foreach (var light in torches) if (light.isActiveAndEnabled) LightLate?.Invoke(light, null);
            if (lighting != null) ActorLight?.Invoke(lighting, null);
        }
        void TeleportKeepingTracks(Vector2 p) { lab.Player.transform.position = p; lab.Player.GetComponent<Rigidbody2D>().position = p; }
        void UpdateWeather(float dt, Vector2 position)
        {
            bool reduced = game.ReducedFlashes; float intensity = DarklightAtmosphereController.Current?.Intensity ?? .85f;
            Wind = reduced ? .35f : .35f + Mathf.Pow(Mathf.Max(0, Mathf.Sin(Clock * .66f)), 3) * 1.4f;
            if (Effects && (position - lastTrack).sqrMagnitude > .045f)
            {
                var track = tracks[trackCursor]; track.transform.position = position; track.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-lab.Player.Model.Facing.x, lab.Player.Model.Facing.y) * Mathf.Rad2Deg);
                trackBorn[trackCursor] = Clock; trackCursor = (trackCursor + 1) % TrackBudget; lastTrack = position;
            }
            for (int i = 0; i < TrackBudget; i++)
            { float alpha = Mathf.Clamp01(1 - (Clock - trackBorn[i]) / 7); tracks[i].enabled = Effects && alpha > 0; tracks[i].color = new Color(.12f, .19f, .29f, alpha * .55f * intensity); }
            for (int i = 0; i < SnowBudget; i++)
            {
                int layer = i % 3; snowPosition[i] += new Vector2(-Wind * (.26f + layer * .18f), -.18f - layer * .19f) * dt;
                snowPosition[i] = new Vector2(Mathf.Repeat(snowPosition[i].x + 16, 32) - 16, Mathf.Repeat(snowPosition[i].y + 10.6667f, 21.3334f) - 10.6667f);
                snow[i].transform.position = snowPosition[i]; snow[i].enabled = Effects && intensity > 0;
                snow[i].color = new Color(.76f, .84f, 1, intensity * (.22f + layer * .12f));
            }
            for (int i = 0; i < breath.Length; i++)
            {
                float age = Mathf.Repeat(Clock + i * .12f, 2.8f); breath[i].enabled = Effects && age < .8f && intensity > 0;
                breath[i].transform.position = position + Vector2.up * 1.08f + new Vector2(-age * (.25f + Wind * .1f), age * .12f);
                breath[i].transform.localScale = Vector3.one * (.08f + age * .12f); breath[i].color = new Color(.8f, .87f, 1, (1 - age / .8f) * .2f * intensity);
                if (steam?.Frames?.Length > 0) breath[i].sprite = steam.Frames[Mathf.FloorToInt(Clock / steam.FrameSeconds + i) % steam.Frames.Length];
            }
            for (int i = 0; i < torches.Length; i++) torches[i].intensity = Effects ? .65f * intensity * (reduced ? 1 : 1 + Mathf.Sin(Clock * 2.3f + i) * .045f) : 0;
        }
        void Update()
        {
            if (!Interactive) return;
            var keyboard = Keyboard.current; var pad = Gamepad.current; Vector2 move = pad?.leftStick.ReadValue() ?? Vector2.zero;
            if (keyboard != null)
            {
                move += new Vector2((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0),
                    (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
                if (keyboard.pKey.wasPressedThisFrame) Paused = !Paused;
                if (keyboard.fKey.wasPressedThisFrame) Effects = !Effects;
                if (keyboard.escapeKey.wasPressedThisFrame) ExitRequested = true;
            }
            Step(Time.unscaledDeltaTime, Vector2.ClampMagnitude(move, 1), keyboard?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true,
                Mouse.current?.leftButton.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true);
        }
        void OnGUI()
        {
            if (!Interactive) return;
            GUI.Box(new Rect(12, 12, 600, 77), "ESTUDO CONCEITUAL — DARKLIGHT: SEVERANCE — WINTER PROLOGUE\nWASD / direcional: mover | Espaço / A: esquiva | clique / X: pose de ataque\nF: efeitos | P: pausa | Esc: sair. Proposta local; campanha e saves isolados.");
        }
        void OnDestroy() { foreach (var resource in owned) if (resource != null) Object.DestroyImmediate(resource); }
    }
}
#endif
