using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Darklight
{
    // Opt-in verification of the exported player's actual sprite renderer.
    public sealed class DarklightCombatArtBuildCheck : MonoBehaviour
    {
        internal static bool Recording { get; private set; }
        static bool recordFrames;
        const int CaptureRate = 48;
        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly string[] Forms = { "", "RupturaArcana_", "UltimateLoki_" };

        [Serializable] sealed class Receipt
        {
            public bool passed;
            public string[] walks, attacks, failures;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--requiem-combat-art-capture");
            if (index < 0 || index + 1 >= args.Length) return;
            if (!DarklightProgress.HasIsolatedTestStorage)
            {
                Debug.LogError("Combat artwork audit requires --darklight-isolated-session.");
                Application.Quit(3);
                return;
            }

            var check = new GameObject("CombatArtBuildCheck").AddComponent<DarklightCombatArtBuildCheck>();
            int probe = Array.IndexOf(args, "--requiem-loadout-check");
            if (probe >= 0 && probe+3 < args.Length)
            {
                Recording = true;
                recordFrames = Array.IndexOf(args, "--requiem-transition-frames") >= 0;
                check.StartCoroutine(check.CheckLoadout(args[index+1], int.Parse(args[probe+1]), int.Parse(args[probe+2]), int.Parse(args[probe+3])));
            }
            else check.StartCoroutine(check.Run(args[index + 1], true));
        }

        // Opt-in renderer and input timing probe for the isolated Windows candidate.
        IEnumerator CheckLoadout(string directory, int cosmetic, int form, int weapon)
        {
            Directory.CreateDirectory(directory);
            Application.runInBackground = true;
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
            yield return new WaitForSecondsRealtime(.8f);
            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--requiem-gold-review")>=0 && DarklightProgress.HasIsolatedTestStorage)
            {
                for(int i=0;i<14;i++)
                {
                    yield return new WaitForSecondsRealtime(.96f);
                    yield return new WaitForEndOfFrame();
                    DarklightNativeCapture.Screen(Path.Combine(directory,$"gold{i:D2}.png"),true);
                }
                game.ShowAwards();
                yield return new WaitForSecondsRealtime(1.2f);
                yield return new WaitForEndOfFrame();
                DarklightNativeCapture.Screen(Path.Combine(directory,"conquistas.png"),true);
                Application.Quit(DarklightProgress.Load()?.ObsidianSeen==true?0:1);
                yield break;
            }
            game.EnterTraining();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--requiem-contact31")>=0 && DarklightProgress.HasIsolatedTestStorage)
            {
                yield return null;
                game.PrepareTrainingForm(0);
                yield return new WaitForSecondsRealtime(.7f);
                var dummy=game.MapEnemies[0];
                var location=lab.Player.transform.position+Vector3.right*1.12f;
                dummy.transform.position=location;
                dummy.GetComponent<Rigidbody2D>().position=location;
                Physics2D.SyncTransforms();
                Time.captureDeltaTime=1f/60;
                yield return new WaitForEndOfFrame();
                float initial=dummy.Health.CurrentHealth;
                var trace=new List<string>();
                lab.Player.Model.Tick(.016f,new CombatInput{lightPressed=true,aim=Vector2.right},game.AttackSpeed);
                for(int n=0;n<36;n++)
                {
                    yield return new WaitForEndOfFrame();
                    trace.Add(FormattableString.Invariant($"{n},{dummy.Health.CurrentHealth},{lab.Player.Model.State}"));
                    DarklightNativeCapture.Screen(Path.Combine(directory,$"hit{n:D2}.png"),true);
                }
                File.WriteAllLines(Path.Combine(directory,"contact.csv"),trace);
                Application.Quit(dummy.Health.CurrentHealth<initial?0:2);
                yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--requiem-impact-review")>=0)
            {
                game.PrepareTrainingForm(0);
                yield return new WaitForSecondsRealtime(.8f);
                var fx=new DarklightLivingParticles(null,DarklightDeliveryAssets.Load<Shader>("Darklight/Rendering/AtmosphereOverlay"));
                var camera=lab.WorldCamera;
                Vector2 center=camera.transform.position;
                var end=new WaitForEndOfFrame();
                for(int frame=0;frame<96;frame++)
                {
                    fx.Tick(game,center,Vector2.one*12,30000,3,1f/60,1,false,center);
                    if(frame%32==0)
                        for(int i=0;i<4;i++)fx.Strike(center+new Vector2(i%2==0?-2:2,i<2?1.1f:-1.1f),new Vector2(1,.35f),i%2==1,i>=2,frame>=32,frame>=64?2:0);
                    yield return end;
                    if(frame%32<20)DarklightNativeCapture.Screen(Path.Combine(directory,$"impact{frame:D3}.png"),true);
                }
                fx.Dispose();
                Application.Quit(0);
                yield break;
            }
            yield return null;
            if (!game.TryEquipCosmetic(cosmetic)) throw new InvalidOperationException("Skin unavailable");
            game.Progress.equippedWeapon = weapon;
            game.Weapons.Restore();
            // Separate the skin menu load from the first animation delta.
            if (form > 0) { yield return null; yield return null; }
            if (form > 0 && recordFrames) Time.captureDeltaTime = 1f / CaptureRate;
            game.PrepareTrainingForm(form);
            if (form > 0) yield return ObserveTransition(directory, game, lab.WorldCamera, "enter");
            if (game.Transforming || game.PresentedForm != form || game.EquippedCosmetic != cosmetic)
            {
                Debug.LogError($"Form mismatch: requested {cosmetic}/{form}, got {game.EquippedCosmetic}/{game.PresentedForm}, progress {game.TransformationProgress}, paused {lab.Paused}");
                Application.Quit(2);
                yield break;
            }
            lab.SetPaused(true);
            var player = lab.Player;
            var view = player.GetComponent<DarklightCharacterView>();
            var renderer = player.GetComponentInChildren<SpriteRenderer>();
            var rows = new List<string>{"direction,action,pass,setupMs,firstTickMs,firstFrameMs,peakTickMs,distinctSprites,activeTexture,passed"};
            var failures = new List<string>();
            using var capture = new GameFrames(lab.WorldCamera, directory);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--requiem-shadow-review") >= 0)
            {
                var lighting = game.GetComponent<DarklightRemaster>();
                lighting.SetQuality(2,false);
                var lamp = new GameObject("QA local light").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                lamp.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                lamp.color = new Color(1,.72f,.38f);
                lamp.intensity = 1.25f;
                lamp.pointLightOuterRadius = 5;
                lamp.transform.SetParent(lighting.transform,false);
                lighting.SyncScene();
                lighting.RegisterReviewLight(lamp);
                var art = player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                var report = new List<string>();
                foreach (int side in new[]{-1,0,1})
                {
                    lamp.transform.position = player.transform.position + new Vector3(side*1.65f,1.65f,0);
                    for(int i=0;i<5;i++)yield return new WaitForEndOfFrame();
                    var projection = lighting.ShadowDirection(player.transform.position,out float length);
                    var shadow = art.transform.parent.Find("SombraDaFiguraInteira")?.GetComponent<MeshRenderer>();
                    report.Add($"{side} {projection} {length} {art.sortingOrder} {shadow?.enabled} {shadow?.sharedMaterial?.shader.name} {shadow?.bounds}");
                    DarklightNativeCapture.Screen(Path.Combine(directory,$"arena{side}.png"));
                    capture.Write("Shadow",side.ToString(),player.transform.position);
                    if (shadow != null)
                    {
                        shadow.enabled = false;
                        capture.Write("Reference",side.ToString(),player.transform.position);
                        shadow.enabled = true;
                    }
                    if (shadow == null || (side != 0 && side*projection.x >= 0)) failures.Add(side.ToString());
                }
                foreach (int preset in new[]{0,1,2,3})
                {
                    lighting.SetQuality(preset,false);
                    for(int i=0;i<3;i++) yield return new WaitForEndOfFrame();
                    capture.Write("Preset",preset.ToString(),player.transform.position);
                    if(lighting.ProjectionMode!=preset) failures.Add("Preset "+preset);
                }
                File.WriteAllLines(Path.Combine(directory,"shadow.txt"),report);
                Application.Quit(failures.Count==0?0:2);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--requiem-reaction-review") >= 0)
            {
                var samples = new List<string>();
                foreach (var state in new[]{CombatState.Dodge,CombatState.Parry,CombatState.Hurt,CombatState.Dead})
                for (int d = 0; d < 8; d++)
                {
                    player.ResetModel();
                    var actor = player.Model;
                    actor.StoriesSkin = cosmetic == 1;
                    actor.FormStyle = form;
                    var aim = Heading(d);
                    actor.Tick(.01f,new CombatInput{aim=aim});
                    view.Present(actor,Vector2.zero);
                    if(state==CombatState.Hurt || state==CombatState.Dead) actor.Hurt(state==CombatState.Dead,.24f);
                    else actor.Tick(.01f,new CombatInput{aim=aim,move=aim,dodgePressed=state==CombatState.Dodge,parryPressed=state==CombatState.Parry});
                    for(int i=0;i<6;i++)
                    {
                        if(i>0) actor.Tick(state==CombatState.Dead?.16f:.043f,default);
                        view.Present(actor,Vector2.zero);
                        yield return new WaitForEndOfFrame();
                        var art=player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                        string atlas=art.sprite.texture.name;
                        bool correct=actor.State==state && atlas.Contains("Arcane") && atlas.EndsWith("_"+Directions[d]) &&
                            atlas.Contains("UltimateLoki")== (form==2);
                        samples.Add($"{d},{state},{i},{atlas},{correct}");
                        if(!correct) failures.Add(samples[samples.Count-1]);
                        capture.Write(state.ToString(), Directions[d]+"-"+i,player.transform.position);
                    }
                }
                File.WriteAllLines(Path.Combine(directory,"reactions.csv"),samples);
                File.WriteAllLines(Path.Combine(directory,"failures.txt"),failures);
                Application.Quit(failures.Count==0?0:2);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--requiem-idle-review") >= 0)
            {
                var samples = new List<string>();
                for (int d = 0; d < 8; d++)
                {
                    player.ResetModel();
                    var idle = player.Model;
                    idle.StoriesSkin = cosmetic == 1;
                    idle.FormStyle = form;
                    var aim = new CombatInput { aim = Heading(d) };
                    for (int i = 0; i <= 48; i++)
                    {
                        idle.Tick(i == 0 ? .001f : 1f/16, aim);
                        view.Present(idle, Vector2.zero);
                        yield return new WaitForEndOfFrame();
                        if (d == 0 || d == 4 || i % 8 == 0)
                            capture.Write("Idle-" + Directions[d], i.ToString("D2"), player.transform.position);
                        if (i == 0 || i == 24 || i == 48)
                        {
                            var art = player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                            samples.Add($"{d} {i} {art.sprite.name} {art.sharedMaterial.shader.name} {art.sprite.rect} {art.sprite.pivot} {art.sprite.pixelsPerUnit} {art.transform.position} vertices={art.sprite.vertices.Length}");
                        }
                    }
                }
                File.WriteAllLines(Path.Combine(directory,"idle.txt"), samples);
                Application.Quit(0);
                yield break;
            }
            for (int direction=0; direction<8; direction++)
            {
                Vector2 aim = Heading(direction);
                foreach (string action in new[]{"Light","Heavy"})
                for (int pass=0; pass<2; pass++)
                {
                    player.ResetModel();
                    var model = player.Model;
                    if (model.Loadout.weapon != weapon) throw new InvalidOperationException("Weapon mismatch");
                    model.StoriesSkin = cosmetic == 1;
                    model.FormStyle = form;
                    model.Tick(.016f, new CombatInput{ aim=aim });
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    view.Present(model, Vector2.zero);
                    double setup = watch.Elapsed.TotalMilliseconds;
                    yield return new WaitForEndOfFrame();
                    var poses = new HashSet<Sprite>();
                    bool light = action=="Light";
                    string active = "";
                    double first=0, peak=0, frame=0;
                    var input=new CombatInput{ aim=aim, lightPressed=light, heavyPressed=!light, heavyReleased=!light };
                    bool captured=false;
                    bool reviewCut = pass == 0 && cosmetic == 1 && weapon == 0 &&
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--requiem-cut-review") >= 0;
                    double began=Time.realtimeSinceStartupAsDouble;
                    for(int tick=0;tick<150;tick++)
                    {
                        watch.Restart();
                        model.Tick(1f/60f, input);
                        view.Present(model,Vector2.zero);
                        double cost=watch.Elapsed.TotalMilliseconds;
                        if(tick==0)first=cost;
                        peak=Math.Max(peak,cost);
                        if(model.State!=CombatState.Attack)break;
                        input=new CombatInput{aim=aim};
                        if(renderer.enabled && renderer.sprite!=null)
                        {
                            poses.Add(renderer.sprite);
                            // ActiveThisTick is cleared by the next Unity update even when the lab is paused.
                            if(model.ActiveThisTick)
                            {
                                active=renderer.sprite.texture.name;
                                if(pass==0 && !captured && tick>1)
                                {
                                    capture.Write(action,Directions[direction],player.transform.position);
                                    captured=true;
                                }
                            }
                            if (reviewCut)
                            {
                                // Exactly one rendered sample per 60 Hz simulation step,
                                // including repeated holds and the recovery segment.
                                yield return new WaitForEndOfFrame();
                                capture.Write("Cut-"+action+"-"+Directions[direction],tick.ToString("D3"),player.transform.position);
                                if (!DarklightStoriesBank.HasEmbeddedTrail(renderer.sprite))
                                    failures.Add($"Missing authored sweep on {renderer.sprite.name}, tick {tick}");
                            }
                        }
                        if(tick==0)
                        {
                            if(!reviewCut) yield return new WaitForEndOfFrame();
                            frame=(Time.realtimeSinceStartupAsDouble-began)*1000;
                        }
                    }
                    bool ok=active.Length>0 && poses.Count>=2 && DarklightCharacterView.DirectionIndex(model.Facing)==direction;
                    if(cosmetic==1 && weapon==0)
                    {
                        string prefix=form==0 ? (light?"NormalLight":"NormalHeavy") : (light?"UltimateLoki_SwordLight":"UltimateLoki_TimeSeverance");
                        ok &= active=="FabiusStoriesV3_"+prefix+"_"+Directions[direction];
                    }
                    if(!ok)failures.Add(Directions[direction]+" "+action+" "+active);
                    rows.Add(FormattableString.Invariant($"{Directions[direction]},{action},{pass},{setup:F3},{first:F3},{frame:F3},{peak:F3},{poses.Count},{active},{ok}"));
                    File.WriteAllLines(Path.Combine(directory,"combat.csv"),rows);
                    yield return null;
                }
            }
            if (form > 0)
            {
                player.ResetModel();
                lab.SetPaused(false);
                if (recordFrames) Time.captureDeltaTime = 1f / CaptureRate;
                if (!game.TryTransformPlayer()) failures.Add("Exit refused");
                else yield return ObserveTransition(directory, game, lab.WorldCamera, "exit");
                if (game.Transforming || game.PresentedForm != 0) failures.Add("Exit incomplete");
            }
            File.WriteAllLines(Path.Combine(directory,"failures.txt"), failures);
            Application.Quit(failures.Count==0?0:2);
        }

        static IEnumerator ObserveTransition(string directory, DarklightCampaign game, Camera camera, string label)
        {
            float deadline = Time.realtimeSinceStartup + 45;
            var samples = new List<string>{"elapsed,progress,halfHeight,form"};
            int next = 0;
            var target = camera.targetTexture;
            var image = recordFrames ? new Texture2D(target.width, target.height, TextureFormat.RGB24, false) : null;
            var end = new WaitForEndOfFrame();
            do
            {
                yield return end;
                float t = game.TransformationProgress;
                samples.Add(FormattableString.Invariant($"{game.StoriesRevealElapsed:F4},{t:F4},{camera.orthographicSize:F4},{game.PresentedForm}"));
                if (recordFrames && next < 240)
                {
                    var previous = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0,0,target.width,target.height), 0,0,false);
                        File.WriteAllBytes(Path.Combine(directory, $"{label}-{next:D3}.png"), image.EncodeToPNG());
                    }
                    finally { RenderTexture.active = previous; }
                    next++;
                }
            } while (game.Transforming && Time.realtimeSinceStartup < deadline);
            if (recordFrames) { Time.captureDeltaTime = 0; Destroy(image); }
            File.WriteAllLines(Path.Combine(directory, label + ".csv"), samples);
        }

        public IEnumerator Run(string output, bool standalone = false, bool captureFrames = true)
        {
            bool wasSilent = DarklightAutomation.Silent;
            bool audioPaused = AudioListener.pause;
            float audioVolume = AudioListener.volume;
            bool ranInBackground = Application.runInBackground;
            DarklightAutomation.Silent = true;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
            Application.runInBackground = true;
            yield return null;
            var walks = new List<string>();
            var attacks = new List<string>();
            var failures = new List<string>();
            try
            {
                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                if (game == null || lab == null || lab.Player == null)
                    throw new InvalidOperationException("Campaign player did not load.");
                game.PreviewCampaign();
                yield return null;
                game.SelectSkin(0, false);
                if (!game.TryEquipCosmetic(1))
                    throw new InvalidOperationException("Deus das Histórias did not load.");
                if (game.LadySkin != DarklightLadySkins.Sylvie)
                    failures.Add("Sylvie not selected with Deus das Histórias");
                var sylvie = DarklightCastArtContract.Verify(DarklightCastArtContract.Skins());
                if (!sylvie.complete || sylvie.checkedFrames != 232)
                    failures.Add($"Sylvie: {sylvie.checkedFrames}/232, {sylvie.defects.Count} defects");
                if (!game.TryEquipCosmetic(0) || game.LadySkin != DarklightLadySkins.ReadPreference() ||
                    !game.TryEquipCosmetic(1) || game.LadySkin != DarklightLadySkins.Sylvie)
                    failures.Add("Companion skin did not follow cosmetic changes");
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null) enemy.enabled = false;

                var player = lab.Player;
                var view = player.GetComponent<DarklightCharacterView>();
                var renderer = player.GetComponentInChildren<SpriteRenderer>();
                Vector3 origin = player.transform.position;
                using var capture = captureFrames ? new GameFrames(lab.WorldCamera, output) : null;
                game.Progress.formsUnlocked = 3;
                game.Progress.weaponUnlocks |= 4;
                for (int form = 0; form < Forms.Length; form++)
                {
                    game.Progress.equippedWeapon = 2;
                    game.Weapons.Restore();
                    lab.SetPaused(false);
                    player.ResetModel();
                    if (game.Form > 0 && game.Form != form && !game.TryTransformPlayer())
                        throw new InvalidOperationException("Could not leave the previous form.");
                    float deadline = Time.realtimeSinceStartup + 15f;
                    while (game.Transforming && Time.realtimeSinceStartup < deadline) yield return null;
                    if (form > 0 && game.Form != form)
                    {
                        game.Progress.preferredForm = form;
                        game.Blood.Set(100);
                        if (!game.TryTransformPlayer()) throw new InvalidOperationException($"Could not enter form {form}.");
                        deadline = Time.realtimeSinceStartup + 15f;
                        while (game.Transforming && Time.realtimeSinceStartup < deadline) yield return null;
                    }
                    if (game.Transforming || game.PresentedForm != form)
                        throw new InvalidOperationException($"Expected presented form {form}, got {game.PresentedForm}.");

                    lab.SetPaused(true);
                    CheckWalks(player, view, renderer, origin, form, true, walks, failures, null);
                    if (form != 2) continue;
                    game.Progress.equippedWeapon = 0;
                    game.Weapons.Restore();
                    CheckWalks(player, view, renderer, origin, form, false, walks, failures, capture);
                    for (int direction = 0; direction < Directions.Length; direction++)
                    {
                        CheckStrike(player, view, renderer, direction, false, attacks, failures, null);
                        CheckStrike(player, view, renderer, direction, true, attacks, failures, capture);
                    }
                }
            }
            finally
            {
                var result = new Receipt
                {
                    passed = failures.Count == 0 && walks.Count == 32 && attacks.Count == 16,
                    walks = walks.ToArray(),
                    attacks = attacks.ToArray(),
                    failures = failures.ToArray()
                };
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "combat-art.json"), JsonUtility.ToJson(result, true));
                DarklightAutomation.Silent = wasSilent;
                AudioListener.pause = audioPaused;
                AudioListener.volume = audioVolume;
                Application.runInBackground = ranInBackground;
                if (standalone) Application.Quit(result.passed ? 0 : 3);
            }
        }

        sealed class GameFrames : IDisposable
        {
            readonly Camera camera;
            readonly RenderTexture target;
            readonly Texture2D image;
            readonly string output;
            static readonly Vector3 FrameCenter = new Vector3(0f, 1.12f, 0f);

            public GameFrames(Camera camera, string output)
            {
                this.camera = camera;
                this.output = Path.Combine(output, "game-frames");
                target = new RenderTexture(640, 360, 24) { filterMode = FilterMode.Point };
                target.Create();
                image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            }

            public void Write(string group, string pose, Vector3 actor)
            {
                Vector3 previous = camera.transform.position;
                float oldSize = camera.orthographicSize;
                var renderTarget = RenderTexture.active;
                try
                {
                    var center = actor + FrameCenter;
                    camera.transform.position = new Vector3(center.x, center.y, previous.z);
                    camera.orthographicSize = 2.4f;
                    DarklightNativeCapture.Render(camera, target);
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    image.Apply(false);
                    string directory = Path.Combine(output, group);
                    Directory.CreateDirectory(directory);
                    string index = pose.Substring(pose.LastIndexOf('_') + 1);
                    File.WriteAllBytes(Path.Combine(directory, index + ".png"), image.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = renderTarget;
                    camera.transform.position = previous;
                    camera.orthographicSize = oldSize;
                }
            }

            public void Dispose()
            {
                target.Release();
                Destroy(target);
                Destroy(image);
            }
        }

        static Vector2 Heading(int direction) => Quaternion.Euler(0, 0, -45f * direction) * Vector2.down;

        static void CheckWalks(DarklightFighter player, DarklightCharacterView view, SpriteRenderer renderer,
            Vector3 origin, int form, bool fists, List<string> passed, List<string> failures, GameFrames capture)
        {
            for (int direction = 0; direction < Directions.Length; direction++)
            {
                player.ResetModel();
                var model = player.Model;
                model.FormStyle = form;
                Vector2 heading = Heading(direction);
                string name = $"FabiusStoriesV3_{Forms[form]}{(fists ? "ArcaneWalk_" : "Walk_")}{Directions[direction]}";
                player.transform.position = origin;
                view.Present(model, Vector2.zero);
                var poses = new HashSet<Sprite>();
                for (int step = 0; step < 18; step++)
                {
                    player.transform.position = origin + (Vector3)(heading * step * .148f);
                    model.Tick(.06f, new CombatInput { move = heading, aim = heading });
                    view.Present(model, heading);
                    if (renderer.sprite != null && renderer.sprite.texture.name == name && poses.Add(renderer.sprite) &&
                        Directions[direction] is "E" or "W" or "SE" or "SW")
                        capture?.Write("Walk-" + Directions[direction], renderer.sprite.name, player.transform.position);
                }
                player.transform.position = origin;
                if (poses.Count == 8) passed.Add($"{name}: {poses.Count} poses");
                else failures.Add($"{name}: only {poses.Count} authored motion poses reached the renderer; last={renderer.sprite?.name}");
            }
        }

        static void CheckStrike(DarklightFighter player, DarklightCharacterView view, SpriteRenderer renderer,
            int direction, bool special, List<string> passed, List<string> failures, GameFrames capture)
        {
            player.ResetModel();
            var model = player.Model;
            model.FormStyle = 2;
            Vector2 aim = Heading(direction);
            model.Tick(.01f, new CombatInput { aim = aim, weaponSpecialPressed = special, heavyPressed = !special, heavyHeld = !special });
            if (!special) model.Tick(.01f, new CombatInput { aim = aim, heavyReleased = true });
            string name = "FabiusStoriesV3_UltimateLoki_TimeSeverance_" + Directions[direction];
            string action = special ? "Special" : "Heavy";
            bool activePose = false;
            var poses = new HashSet<Sprite>();
            for (int step = 0; step < 60 && model.State == CombatState.Attack; step++)
            {
                model.Tick(.02f, new CombatInput { aim = aim });
                view.Present(model, Vector2.zero);
                if (renderer.sprite != null && renderer.sprite.texture.name == name)
                {
                    if (model.ActiveThisTick) activePose = true;
                    if (poses.Add(renderer.sprite))
                        capture?.Write("TimeSeverance-" + Directions[direction], renderer.sprite.name, player.transform.position);
                }
            }
            if (activePose) passed.Add($"{action} {name}");
            else failures.Add($"{action} {name}: artwork did not reach the renderer during contact");
        }
    }
}



