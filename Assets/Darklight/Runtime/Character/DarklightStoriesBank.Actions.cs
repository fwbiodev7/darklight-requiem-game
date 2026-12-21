using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public static partial class DarklightStoriesBank
    {
        [Serializable] sealed class ActionCatalog
        {
            public string[] atlases;
            public ActionClip[] clips;
        }

        [Serializable] sealed class ActionClip
        {
            public string action;
            public int startupFrames, activeFrames;
            public float seconds;
            public bool embeddedTrail;
            public ActionFrame[] frames;
            [NonSerialized] public Pose[] poses;
            [NonSerialized] public string[] pages;
            [NonSerialized] public int direction;
            [NonSerialized] public string variant;
            [NonSerialized] public bool attempted;
        }

        [Serializable] sealed class ActionFrame
        {
            public int atlas, cell;
            public bool hasBladeTip, hasBladeBase;
            public Vector2 bladeTip, bladeBase;
        }

        static readonly Dictionary<(string, int), ActionClip> V3Actions = new();

        static readonly Dictionary<(string, int), ActionClip> V3ArcaneActions = new();

        static readonly Dictionary<(string, int), ActionClip>[] FormArcaneActions =
            new Dictionary<(string, int), ActionClip>[FormCount];

        static Dictionary<(string, int), ActionClip> ArcaneActionsForForm(int form)
        {
            if (!Ready) return null;
            if (form == 0) return V3ArcaneActions;
            return form > 0 && form <= FormArcaneActions.Length ? FormArcaneActions[form - 1] : null;
        }

        public static bool TryArcaneIdle(int direction, out Sprite pose, int form = 0) =>
            TryArcaneIdle(direction, out pose, out _, form);

        static bool TryArcaneIdle(int direction, out Sprite pose, out Vector2? hand, int form)
        {
            pose = null;
            hand = null;
            var clips = ArcaneActionsForForm(form);
            if (clips == null) return false;
            // The diagonal light strikes start in a lunge. The first charge pose
            // is a grounded guard with the same stance height as the cardinal idles.
            bool diagonalLoki = form == 2 && (direction & 1) != 0;
            if (!clips.TryGetValue((diagonalLoki ? "Charging" : "Direto da Ruína", direction), out var clip) ||
                !EnsurePoses(clip)) return false;
            var frame = clip.poses[0];
            pose = frame.Sprite;
            hand = frame.Tip;
            return pose != null;
        }

        public static bool TryResolveArcaneAttack(int direction, CombatModel model, out Sprite sprite, out Vector2? hand,
            int form = 0, float deathTime = 0)
        {
            sprite = null;
            hand = null;
            var clips = ArcaneActionsForForm(form);
            if (clips == null || model == null) return false;

            if (model.State == CombatState.Dodge && model.DodgeDirection.sqrMagnitude > .01f)
                direction = DarklightCharacterView.DirectionIndex(model.DodgeDirection);
            if (TryV3Action(direction, model, out sprite, out hand, clips, deathTime, arcaneFallback: true))
                return true;

            // Reactions never consult the sword library. Keep the complete unarmed
            // figure and its own heading, including diagonals and the reverse dodge.
            if (direction < 0 || direction >= 8 || form is not (0 or 2)) return false;
            if (model.State == CombatState.Dodge)
                return TryArcaneLocomotion(form, direction, true,
                    Mathf.Clamp01(model.StateTime / CombatModel.DodgeDuration), out sprite, out _);
            if (!clips.TryGetValue(("Charging", direction), out var guard)) return false;
            int pose;
            switch (model.State)
            {
                case CombatState.Parry:
                    pose = model.StateTime < .04f ? 1 : model.StateTime < .19f ? 2 : 0;
                    break;
                case CombatState.Hurt:
                    float hit = model.StateTime / Mathf.Max(model.HurtDuration, .001f);
                    pose = hit < .24f ? 2 : hit < .78f ? 1 : 0;
                    break;
                case CombatState.Dead:
                    float fall = Mathf.Max(deathTime, model.StateTime);
                    pose = fall < .10f ? 2 : fall < .32f ? 1 : 0;
                    break;
                default: return false;
            }
            if (!EnsurePoses(guard) || pose >= guard.poses.Length) return false;
            sprite = guard.poses[pose].Sprite;
            return sprite != null;
        }

        public static bool TryResolveFormAction(int form, int direction, CombatModel model, out Sprite sprite, out Vector2? bladeTip, float deathTime)
        {
            sprite = null;
            bladeTip = null;
            if (!HasFormPilot(form)) return false;
            if (model.State == CombatState.Dodge && model.DodgeDirection.sqrMagnitude > .01f)
                direction = DarklightCharacterView.DirectionIndex(model.DodgeDirection);
            // Keep the mystic silhouette during the hold before a heavy release.
            if (form == 2 && model.State == CombatState.Charging &&
                !FormActions[form - 1].ContainsKey(("Charging", direction)))
                return TryFormLocomotion(form, direction, false, 0, out sprite);
            return TryV3Action(direction, model, out sprite, out bladeTip, FormActions[form - 1], deathTime);
        }

        static void LoadV3Actions(int direction, string variant, Dictionary<(string, int), ActionClip> actions)
        {
            string suffix = Directions[direction];
            var source = DarklightDeliveryAssets.Load<TextAsset>(ResourceRoot + "FabiusStoriesV3_" + variant + "_" + suffix);
            if (source == null) return;
            var catalog = JsonUtility.FromJson<ActionCatalog>(source.text);
            if (catalog?.atlases == null || catalog.clips == null) return;
            if (variant == "Actions")
                for (int i = 0; i < catalog.atlases.Length; i++)
                    if (catalog.atlases[i] == "FabiusStoriesV3_NormalLight_" + suffix)
                        catalog.atlases[i] = "Light041/" + catalog.atlases[i];

            foreach (var clip in catalog.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.action) || clip.frames == null || clip.frames.Length < 2 ||
                    clip.startupFrames < 0 || clip.activeFrames < 0 ||
                    clip.startupFrames + clip.activeFrames >= clip.frames.Length ||
                    actions.ContainsKey((clip.action, direction))) continue;

                clip.pages = catalog.atlases;
                clip.direction = direction;
                clip.variant = variant;
                actions.Add((clip.action, direction), clip);
            }
        }

        // An action sheet is ~29 MiB. Reading the skin list must not pin every form and direction.
        internal static System.Collections.IEnumerator PrepareAttacks(int form, int weapon, int facing)
        {
            if (!Ready || (form != 0 && !HasFormPilot(form))) yield break;
            var fists = weapon == DarklightRuinFistsProfile.WeaponIndex;
            var actions = fists ? ArcaneActionsForForm(form) : form == 0 ? V3Actions : FormActions[form-1];
            if (actions == null) yield break;
            string light = fists ? "Direto da Ruína" : form == 2 ? "SwordLight" : "Leve1";
            string heavy = fists ? "Juízo da Ruína" : form == 2 ? "TimeSeverance" : "Pesado";
            // Warm only the equipped set, starting at the current heading.
            for (int i=0; i<16; i++)
            {
                int direction=(facing+i/2)%8;
                if (!actions.TryGetValue(((i&1)==0 ? light : heavy, direction),out var clip) || clip.attempted) continue;
                yield return PreparePoses(clip);
            }
        }

        static System.Collections.IEnumerator PreparePoses(ActionClip clip)
        {
            var textures = new Texture2D[clip.pages.Length];
            foreach (var frame in clip.frames)
            {
                if (frame == null || frame.atlas < 0 || frame.atlas >= textures.Length) yield break;
                if (textures[frame.atlas] != null) continue;
                var page = clip.pages[frame.atlas];
                if (string.IsNullOrEmpty(page)) yield break;
                var request = DarklightDeliveryAssets.PreloadTexture(ResourceRoot + page);
                yield return request;
                // An attack can resolve the clip while the request is in flight.
                if (clip.attempted) yield break;
                var texture = request is AssetBundleRequest bundle ? bundle.asset as Texture2D :
                    (request as ResourceRequest)?.asset as Texture2D;
                if (texture == null) yield break;
                textures[frame.atlas] = texture;
            }
            EnsurePoses(clip, textures);
        }

        internal static Sprite GuardPose(int form, int direction, bool fists, int frame, Sprite fallback)
        {
            var actions = fists ? ArcaneActionsForForm(form) : form == 0 ? V3Actions : FormActions[form-1];
            if (actions == null || !actions.TryGetValue(("Parry", direction), out var clip) ||
                clip.frames.Length != 8 || !EnsurePoses(clip)) return fallback;
            return clip.poses[frame].Sprite ?? fallback;
        }

        static bool EnsurePoses(ActionClip clip, Texture2D[] preparedTextures = null)
        {
            if (clip.attempted) return clip.poses != null;
            clip.attempted = true;
            int cell = V3BaseCell * 2;
            var textures = new Texture2D[clip.pages.Length];
            foreach (var frame in clip.frames)
            {
                if (frame == null || frame.atlas < 0 || frame.atlas >= textures.Length || frame.cell < 0)
                    return false;
                if (textures[frame.atlas] != null) continue;
                var page = clip.pages[frame.atlas];
                if (string.IsNullOrEmpty(page)) return false;
                var texture = preparedTextures == null ? DarklightDeliveryAssets.Load<Texture2D>(ResourceRoot + page) :
                    preparedTextures[frame.atlas];
                if (texture == null || texture.filterMode != FilterMode.Point || texture.mipmapCount != 1 ||
                    texture.width != V3Columns * cell || texture.height % cell != 0) return false;
                textures[frame.atlas] = texture;
            }
            foreach (var frame in clip.frames)
                if (frame.cell >= V3Columns * (textures[frame.atlas].height / cell)) return false;

            var idle = Poses[("Idle8", clip.direction)].Sprite;
            var pivot = new Vector2(idle.pivot.x / idle.rect.width, idle.pivot.y / idle.rect.height);
            string suffix = Directions[clip.direction];
            string variant = clip.variant;
            clip.poses = new Pose[clip.frames.Length];
            for (int i = 0; i < clip.poses.Length; i++)
            {
                var frame = clip.frames[i];
                var texture = textures[frame.atlas];
                var rect = new Rect(frame.cell % V3Columns * cell,
                    texture.height - (frame.cell / V3Columns + 1) * cell, cell, cell);
                bool articulated = (variant == "Actions" && clip.action == "Leve1") ||
                    (clip.action == "Charging" && variant.EndsWith("Arcane", StringComparison.Ordinal)) ||
                    (i == 0 && variant == "UltimateLoki_Arcane" && clip.action == "Direto da Ruína");
                var sprite = Sprite.Create(texture, rect, pivot, idle.pixelsPerUnit * 2, 0,
                    SpriteMeshType.FullRect);
                string variantPrefix = variant == "Actions" ? "" : variant + "_";
                sprite.name = $"FabiusStoriesV3_{variantPrefix}{clip.action}_{suffix}_{i}";
                if (articulated)
                    RigMantle(sprite);
                clip.poses[i] = new Pose { Sprite = sprite, Tip = frame.hasBladeTip ? frame.bladeTip : (Vector2?)null };
            }
            return true;
        }

        // All four V3 sword families include a hand-drawn sweep. Its pixels already
        // follow the pose grid, including the mirrored Light041 directions.
        internal static bool HasEmbeddedTrail(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return false;
            string name = sprite.texture.name;
            return name.StartsWith("FabiusStoriesV3_NormalLight_", StringComparison.Ordinal) ||
                name.StartsWith("FabiusStoriesV3_NormalHeavy_", StringComparison.Ordinal) ||
                name.StartsWith("FabiusStoriesV3_UltimateLoki_SwordLight_", StringComparison.Ordinal) ||
                name.StartsWith("FabiusStoriesV3_UltimateLoki_TimeSeverance_", StringComparison.Ordinal);
        }

        // Ultimate uses SwordLight instead of the base Leve1 clip.
        static bool IsUltimateLokiLibrary(Dictionary<(string, int), ActionClip> library) =>
            library != null && FormActions[1] != null && ReferenceEquals(library, FormActions[1]);

        static bool IsUltimateLokiMysticAttack(AttackDefinition attack, Dictionary<(string, int), ActionClip> library) =>
            attack != null && (attack.kind is StrikeKind.Heavy or StrikeKind.Charged or StrikeKind.WeaponSpecial) &&
            library != null && ReferenceEquals(library, FormActions[1]);

        static string ResolveAttackKey(AttackDefinition attack, int direction, Dictionary<(string, int), ActionClip> library)
        {
            if (attack != null && attack.kind == StrikeKind.Light && IsUltimateLokiLibrary(library) &&
                library.ContainsKey(("SwordLight", direction)))
                return "SwordLight";
            if (IsUltimateLokiMysticAttack(attack, library) && library.ContainsKey(("TimeSeverance", direction)))
                return "TimeSeverance";
            if (attack != null && attack.kind == StrikeKind.Charged && ReferenceEquals(library, V3Actions) &&
                library.ContainsKey(("Pesado", direction)))
                return "Pesado";
            return DarklightCombatProfiles.AttackAnimationKey(attack);
        }

        internal static bool TryGetActiveBladeSegment(int form, int direction, CombatModel model, out Vector2 baseLocal, out Vector2 tipLocal)
        {
            baseLocal = default;
            tipLocal = default;
            if (!Ready || model?.Attack == null || model.State != CombatState.Attack || direction < 0 || direction >= Directions.Length)
                return false;
            var library = form > 0 && form <= FormActions.Length ? FormActions[form - 1] : V3Actions;
            if (library == null) return false;
            string key = ResolveAttackKey(model.Attack, direction, library);
            if (!library.TryGetValue((key, direction), out var clip))
            {
                // A missing Mystic segment belongs to the authored Heavy/Special sweep, never a light pose.
                if (IsUltimateLokiMysticAttack(model.Attack, library) || IsUltimateLokiLibrary(library) ||
                    !library.TryGetValue(("Leve1", direction), out clip)) return false;
            }
            if (clip?.frames == null || clip.startupFrames == 0 || clip.activeFrames == 0 || !EnsurePoses(clip)) return false;
            int index = clip.startupFrames + FrameInPhase(model.StateTime - model.Attack.startup, model.Attack.active, clip.activeFrames);
            if (index < 0 || index >= clip.frames.Length) return false;
            var frame = clip.frames[index];
            if (!frame.hasBladeBase || !frame.hasBladeTip) return false;
            // Project from sprite local space (x, y) onto 2D gameplay plane preserving horizontal reach and ground contact.
            baseLocal = new Vector2(frame.bladeBase.x, frame.bladeBase.y * .5f);
            tipLocal = new Vector2(frame.bladeTip.x, frame.bladeTip.y * .5f);
            return true;
        }

        internal static bool UsesBraidedArcanePulse(AttackDefinition attack) => attack != null &&
            (attack.kind is StrikeKind.Heavy or StrikeKind.Charged or StrikeKind.Skill or StrikeKind.Aerial or StrikeKind.WeaponSpecial ||
             attack.finisher || attack.ruinStrike is DarklightRuinStrike.SpinKick or DarklightRuinStrike.Cyclone);

        static bool TryV3Action(int direction, CombatModel model, out Sprite sprite, out Vector2? bladeTip, Dictionary<(string, int), ActionClip> actions = null, float deathTime = 0, bool arcaneFallback = false)
        {
            sprite = null;
            bladeTip = null;
            var attack = model.State == CombatState.Attack || model.ActiveThisTick ? model.Attack : null;
            var library = actions ?? V3Actions;
            string key = attack != null ? ResolveAttackKey(attack, direction, library) : model.State switch
            {
                CombatState.Dodge => "Dodge",
                CombatState.Parry => "Parry",
                CombatState.Hurt => "Hurt",
                CombatState.Dead => "Dead",
                CombatState.Charging => "Charging",
                _ => null
            };
            if (key == null) return false;
            bool hasExactPose = library.TryGetValue((key, direction), out var clip);
            if (!hasExactPose && !arcaneFallback && attack != null && !IsUltimateLokiLibrary(library))
                hasExactPose = library.TryGetValue(("Leve1", direction), out clip);
            bool sharedArcanePose = !hasExactPose;
            if (sharedArcanePose)
            {
                if (!arcaneFallback || (attack == null && model.State != CombatState.Charging)) return false;
                bool hasBraidedPose = UsesBraidedArcanePulse(attack) &&
                    library.TryGetValue(("Juízo da Ruína", direction), out clip);
                if (!hasBraidedPose && !library.TryGetValue(("Direto da Ruína", direction), out clip)) return false;
            }
            if (!EnsurePoses(clip)) return false;
            int index;
            if (attack != null)
            {
                if (clip.startupFrames == 0 || clip.activeFrames == 0) return false;
                index = DarklightAttackFrameTiming.Frame(clip.poses.Length, clip.startupFrames,
                    clip.startupFrames + clip.activeFrames, model);
            }
            else
            {
                float duration = model.State switch
                {
                    CombatState.Dodge => CombatModel.DodgeDuration,
                    CombatState.Hurt => model.HurtDuration,
                    CombatState.Charging => model.Loadout?.charged?.chargeSeconds ?? .45f,
                    _ => clip.seconds
                };
                float elapsed = model.State == CombatState.Dead ? Mathf.Max(deathTime, model.StateTime) : model.StateTime;
                int frameCount = sharedArcanePose && model.State == CombatState.Charging
                    ? clip.startupFrames : clip.poses.Length;
                index = FrameInPhase(elapsed, duration, frameCount);
            }
            sprite = clip.poses[index].Sprite;
            bladeTip = clip.poses[index].Tip;
            if (clip.variant == "Actions" && clip.action == "Leve1" && attack?.kind == StrikeKind.Light)
                bladeTip = CutTip(direction, index, sprite);
            return true;
        }

        // Tip samples on the three actual contact cells (2,3,4), in 976px
        // coordinates from the top-left. Never extrapolate into recovery.
        static readonly Vector2[,] CutPixels = {
            {new(637,449), new(690,377), new(215,651)}, // S
            {new(637,345), new(202,371), new(137,455)}, // SW
            {new(715,247), new(774,351), new(143,508)}, // W
            {new(664,247), new(195,390), new(130,468)}, // NW
            {new(553,221), new(299,247), new(839,423)}  // N
        };
        static Vector2? CutTip(int direction, int index, Sprite sprite)
        {
            if (index < 2 || index > 4) return null;
            int row=direction>4 ? 8-direction : direction;
            Vector2 point=CutPixels[row,index-2];
            if (direction>4) point.x=975-point.x;
            point.y=975-point.y;
            return (point-sprite.pivot)/sprite.pixelsPerUnit;
        }

        internal static Vector4 CutStance(int direction, CombatModel model)
        {
            var attack=model.Attack;
            if (attack?.kind != StrikeKind.Light || (model.State!=CombatState.Attack && !model.ActiveThisTick))
                return Vector4.zero;
            float time=DarklightAttackFrameTiming.PresentationTime(model);
            float load=Mathf.Clamp01(time/Mathf.Max(.001f,attack.startup));
            float strike=Mathf.Clamp01((time-attack.startup)/Mathf.Max(.001f,attack.active));
            float release=Mathf.Clamp01((time-attack.startup-attack.active)/Mathf.Max(.001f,attack.recovery));
            float reach=Mathf.SmoothStep(0,1,strike*1.45f);
            float settle=1-Mathf.SmoothStep(0,1,release*1.35f);
            float side=direction>=5 ? 1 : -1;
            float profile=direction==0 || direction==4 ? .42f : direction==2 || direction==6 ? 1 : .77f;
            float shift=(reach*.115f-load*.041f)*settle;
            float bend=load*(1-reach)*.048f + .067f*reach*settle;
            return new Vector4(side*profile*shift,bend,profile*shift*1.24f,-side);
        }

        static int FrameInPhase(float elapsed, float duration, int frames) =>
            Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(elapsed / Mathf.Max(duration, .001f)) * frames), 0, frames - 1);
    }
}
