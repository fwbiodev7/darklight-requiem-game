#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightStoriesGameplayTests
    {
        const string Scene = "Assets/Darklight/Scenes/DarklightCampaign.unity";
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo MotionGrace = typeof(DarklightCharacterView).GetField("storiesMotionGrace", PrivateInstance);
        static readonly FieldInfo WalkDirection = typeof(DarklightCharacterView).GetField("storiesWalkDirection", PrivateInstance);
        static readonly FieldInfo Stride = typeof(DarklightCharacterView).GetField("storiesStride", PrivateInstance);

        [UnityTest]
        public IEnumerator SouthCampaignPlaybackIsolatesEachPresentationVariable()
        {
            yield return Run(false);
        }

        [UnityTest]
        public IEnumerator V3SouthUsesEightDistinctFramesAndStopsAtIdleInCampaign()
        {
            yield return Run(true);
        }

        [UnityTest]
        public IEnumerator V3WalkKeepsTheOriginalPixelContractInAllEightDirections()
        {
            yield return Run(true, true);
        }

        static IEnumerator Run(bool requireV3, bool allDirections = false)
        {
           string run = allDirections ? "v3-all" : requireV3 ? "v3" : "diagnostic";
            var output = DarklightTestOutput.GetDirectory("stories-south/" + run);
            var storage = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/stories-tests", Guid.NewGuid() + ".json"));
            using var isolated = DarklightProgress.IsolateStorageForTests(storage);
            var oldRate = Time.captureFramerate;
            var oldAudio = AudioListener.volume;
            var oldPause = AudioListener.pause;
            var oldSilent = DarklightAutomation.Silent;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Gamepad pad = null;
            try
            {
                DarklightAutomation.Silent = true;
                AudioListener.volume = 0;
                AudioListener.pause = true;
                Time.captureFramerate = 60;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync(Scene);
                yield return null;
                yield return null;
                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                Assert.That(game, Is.Not.Null);
                Assert.That(lab?.Player, Is.Not.Null);
                game.PreviewCampaign();
                yield return null;
                Assert.That(game.Map, Is.Not.Null);
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null) enemy.enabled = false;

                pad = InputSystem.AddDevice<Gamepad>();
                var player = lab.Player;
                var body = player.GetComponent<Rigidbody2D>();
                var view = player.GetComponent<DarklightCharacterView>();
                var art = player.GetComponentInChildren<SpriteRenderer>();
                var camera = lab.WorldCamera;
                camera.GetComponent<DarklightLabCamera>().enabled = false;
                var southRoute = Corridor(game.Map, Vector2.down);
                var probe = player.gameObject.AddComponent<DarklightStoriesPlayModeProbe>();
                probe.Renderer = art;
                var rendererScale = art.transform.localScale;
                var normalConstraints = body.constraints;
                var normalInterpolation = body.interpolation;
                var variants = requireV3
                    ? (allDirections ? Enumerable.Range(0, 8).Select(direction => "direction-" + direction).Append("turns").ToArray() : new[] { "stories", "turns" })
                    : new[] { "stories", "normal", "lady", "physics-frozen", "no-interpolation", "no-pixel-snap", "fixed-sprite", "turns", "turns-no-retention" };

                foreach (var variant in variants)
                {
                    bool directional = variant.StartsWith("direction-", StringComparison.Ordinal);
                    int defaultDirection = directional ? variant[^1] - '0' : 0;
                    Vector2 travel = Heading(defaultDirection);
                    var route = defaultDirection == 0 ? southRoute : Corridor(game.Map, travel);
                    camera.transform.position = (Vector3)(route + travel * 1.55f) + Vector3.forward * camera.transform.position.z;
                    lab.SetPaused(true);
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    probe.Sample = null;
                    probe.NoPixelSnap = variant == "no-pixel-snap";
                    probe.FreezeWalkSprite = variant == "fixed-sprite";
                    probe.WalkSprite = null;
                    body.constraints = variant == "physics-frozen"
                        ? normalConstraints | RigidbodyConstraints2D.FreezePosition
                        : normalConstraints;
                    body.interpolation = variant == "no-interpolation" ? RigidbodyInterpolation2D.None : normalInterpolation;
                    player.ResetModel();
                    body.position = route;
                    player.transform.position = route;
                    Physics2D.SyncTransforms();
                    Assert.That(game.TryEquipCosmetic(variant == "normal" || variant == "lady" ? 0 : 1), Is.True);
                    yield return null;
                    yield return null;
                    art.transform.localScale = rendererScale;

                    if (variant == "lady")
                    {
                        var idle = Resources.Load<Sprite>("Darklight/OfficialCast/Lady");
                        Assert.That(idle, Is.Not.Null);
                        art.sprite = idle;
                        var lady = typeof(DarklightCampaign).Assembly.GetType("Darklight.DarklightLadyPresentation", true);
                        object presenter = Activator.CreateInstance(lady, art, body.position);
                        var present = lady.GetMethod("Present");
                        probe.BeforeSample = () => present.Invoke(presenter, new object[]
                        {
                            (Vector2)player.transform.position, body.linearVelocity, player.Model, null, Time.deltaTime
                        });
                    }
                    else probe.BeforeSample = null;

                    var rows = new List<string>();
                    var walkSprites = new HashSet<string>();
                    var turnDirections = new HashSet<int>();
                    var stoppedSprites = new HashSet<string>();
                    int idleFrames = 0;
                    Vector2 start = body.position;
                    Vector2 lastMoving = start;
                    Vector2 settledPosition = start;
                    Vector2 settledRender = start;
                    int frame = 0, requestedDirection = defaultDirection;
                    int cadenceChanges = 0;
                    string cadenceSprite = null;
                   bool turning = variant.StartsWith("turns", StringComparison.Ordinal);
                    probe.Sample = () =>
                    {
                        var s = art.sprite;
                        if (s == null) return;
                        var physics = body.position;
                        var root = player.transform.position;
                        var render = art.transform.position;
                        var cameraPoint = camera.WorldToScreenPoint(render);
                        int shownDirection = (int)WalkDirection.GetValue(view);
                        float phase = (float)Stride.GetValue(view);
                        float grace = (float)MotionGrace.GetValue(view);
                        rows.Add(FormattableString.Invariant(
                            $"{frame},{requestedDirection},{shownDirection},{Time.fixedTime:F6},{physics.x:F6},{physics.y:F6},{root.x:F6},{root.y:F6},{render.x:F6},{render.y:F6},{cameraPoint.x:F4},{cameraPoint.y:F4},{body.linearVelocity.x:F6},{body.linearVelocity.y:F6},{s.name},{s.rect.x},{s.rect.y},{s.rect.width},{s.rect.height},{s.pivot.x:F6},{s.pivot.y:F6},{s.pixelsPerUnit},{art.transform.lossyScale.x:F6},{phase:F6},{grace:F6}"));
                        if (frame >= 5 && frame < 49)
                        {
                            if (s.name.Contains("Walk"))
                            {
                                walkSprites.Add(s.name);
                                if (requireV3 && !turning && frame >= 8 && frame <= 45 && s.name != cadenceSprite)
                                {
                                    if (cadenceSprite != null) cadenceChanges++;
                                    cadenceSprite = s.name;
                                }
                                if (requireV3 && !turning)
                                {
                                    Assert.That(s.name, Does.StartWith("FabiusStoriesV3_Walk_"), variant);
                                    Assert.That(s.rect.size, Is.EqualTo(new Vector2(976, 976)), variant);
                                    Assert.That(s.pixelsPerUnit, Is.EqualTo(272f), variant);
                                    Assert.That(s.pivot.x, Is.EqualTo(488f).Within(.01f), variant);
                                    Assert.That(s.pivot.y, Is.EqualTo(136f).Within(.01f), variant);
                                    Assert.That(s.texture.filterMode, Is.EqualTo(FilterMode.Point), variant);
                                    Assert.That(s.texture.mipmapCount, Is.EqualTo(1), variant);
                                    Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(s.texture.graphicsFormat), Is.False, variant);
                                    Assert.That(art.flipX, Is.False, variant);
                                }
                            }
                            if (turning && body.linearVelocity.sqrMagnitude > .1f && s.name.Contains("Walk"))
                                turnDirections.Add(shownDirection);
                            lastMoving = physics;
                        }
                        if (frame >= 56)
                        {
                            stoppedSprites.Add(s.name);
                            if (idleFrames++ == 0)
                            {
                                settledPosition = physics;
                                settledRender = render;
                            }
                            if (requireV3)
                            {
                                Assert.That(Vector2.Distance(physics, settledPosition), Is.LessThan(.001f));
                                Assert.That(Vector2.Distance(render, settledRender), Is.LessThan(.001f));
                            }
                        }
                        if (((directional && frame == 17) ||
                             ((variant == "stories" || variant == "normal" || variant == "lady") &&
                              (frame == 12 || frame == 17 || frame == 22 || frame == 29)) ||
                             (variant == "stories" && requireV3 && frame >= 6 && frame <= 57 && frame % 3 == 0)) &&
                            SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                            DarklightNativeCapture.Screen(Path.Combine(output, $"{variant}-{frame:00}.png"), true);
                        if (requireV3 && turning && frame >= 6 && player.Model.State == CombatState.Neutral)
                        {
                            var intent = player.Model.Motion;
                            if (intent.sqrMagnitude <= .01f)
                                Assert.That(s.name, Does.Not.Contain("Walk"), $"Frame {frame}: stop on the update that consumes the release");
                            else if (s.name.Contains("Walk"))
                                Assert.That(shownDirection, Is.EqualTo(DarklightCharacterView.DirectionIndex(intent)),
                                    $"Frame {frame}: render the accepted move command before the next physics step");
                        }
                        if (variant == "turns-no-retention") MotionGrace.SetValue(view, 0f);
                    };
                    lab.SetPaused(false);
                    for (frame = 0; frame < 69; frame++)
                    {
                        requestedDirection = turning && frame < 48 ? frame / 6 % 8 : defaultDirection;
                        var heading = Heading(requestedDirection);
                        InputSystem.QueueStateEvent(pad, new GamepadState
                        {
                            leftStick = frame < 49 ? heading : Vector2.zero,
                            rightStick = heading
                        });
                        yield return null;
                    }
                    probe.Sample = null;
                    lab.SetPaused(true);
                    var header = "frame,input_direction,walk_direction,fixed_time,physics_x,physics_y,root_x,root_y,render_x,render_y,screen_x,screen_y,velocity_x,velocity_y,sprite,rect_x,rect_y,rect_w,rect_h,pivot_x,pivot_y,ppu,scale,walk_distance,grace";
                    File.WriteAllLines(Path.Combine(output, variant + ".csv"), new[] { header }.Concat(rows));
                    Assert.That(rows.Count, Is.GreaterThan(60), variant);
                    if (variant == "physics-frozen")
                        Assert.That(Vector2.Distance(lastMoving, start), Is.LessThan(.02f), "Frozen control");
                    else if (!turning)
                        Assert.That(Vector2.Dot(lastMoving - start, travel), Is.GreaterThan(2f), variant + " did not traverse the real scene");
                    if (variant == "lady") Assert.That(walkSprites.Count, Is.EqualTo(5));
                    if (requireV3 && !turning)
                    {
                        Assert.That(walkSprites.Count, Is.EqualTo(8), variant + ": eight unique V3 sprites must be seen in gameplay");
                        Assert.That(cadenceChanges, Is.InRange(8, 12), variant + ": frame changes through the cruise window should be near Lady's cadence at full input");
                    }
                    if (requireV3 && turning)
                        Assert.That(turnDirections.Count, Is.EqualTo(8), "Fast turns must visit eight physical headings");
                    if (requireV3)
                    {
                        Assert.That(stoppedSprites.Count, Is.EqualTo(1), "Stationary frames must keep the same idle sprite");
                        Assert.That(stoppedSprites.Single(), Does.Contain("Idle"));
                    }
                }
            }
            finally
            {
                if (pad != null) InputSystem.RemoveDevice(pad);
                DarklightTestCleanup.ResetCampaignAndStorage();
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldInput;
                Time.captureFramerate = oldRate;
                AudioListener.volume = oldAudio;
                AudioListener.pause = oldPause;
                DarklightAutomation.Silent = oldSilent;
            }
        }

        static Vector2 Heading(int direction) => Quaternion.Euler(0, 0, -direction * 45f) * Vector2.down;

        static Vector2 Corridor(DarklightMapDefinition map, Vector2 heading)
        {
            var candidates = new List<Vector2> { map.Spawn };
            for (int y = -12; y <= 12; y++)
                for (int x = -12; x <= 12; x++)
                    candidates.Add(map.Spawn + new Vector2(x, y) * .5f);
            foreach (var point in candidates.OrderBy(point => (point - map.Spawn).sqrMagnitude))
            {
                bool clear = true;
                for (int i = 0; i <= 17 && clear; i++)
                {
                    var step = point + heading * i * .25f;
                    clear = (map.SafeSpawn(step) - step).sqrMagnitude < .000001f;
                }
                if (clear) return point;
            }
            Assert.Fail("No clear corridor for this heading in the campaign map");
            return map.Spawn;
        }
    }

    [DefaultExecutionOrder(10000)]
    sealed class DarklightStoriesPlayModeProbe : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        public bool NoPixelSnap;
        public bool FreezeWalkSprite;
        public Sprite WalkSprite;
        public Action BeforeSample;
        public Action Sample;

        void LateUpdate()
        {
            if (Sample == null) return;
            BeforeSample?.Invoke();
            if (NoPixelSnap) Renderer.transform.position = transform.position;
            if (FreezeWalkSprite && Renderer.sprite.name.Contains("Walk"))
            {
                WalkSprite ??= Renderer.sprite;
                Renderer.sprite = WalkSprite;
            }
            Sample();
        }
    }
}
#endif
