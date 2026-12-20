using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    sealed class DarklightLadyPresentation
    {
        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly Dictionary<int, Sheet> sheets = new();
        [Serializable] sealed class MuzzleCalibration { public Vector2[] frames; }

        /// <summary>One authored body: its frame grid, muzzle calibration and sprite prefix.</summary>
        sealed class Sheet
        {
            public string prefix;
            public Sprite[,,] frames;   // [walk=0 / shot=1, direction, frame]
            public Sprite[][] idles;    // authored breathing idle per direction, null when absent
            public Sprite[][] hurts, dodges, defeats;
            public Vector2[] muzzles;
            public int[,] counts = new int[2, Directions.Length];
        }

        readonly SpriteRenderer art;
        readonly Sprite idle;
        readonly Sheet sheet;
        Vector2 lastPosition;
        Vector2 walkHeading;
        float stride, defeatTime, motionGrace, idleClock;
        int direction;
        int aimDirection = -1;
        int aimSerial = -1;
        static readonly Vector2[] AimAxes =
        {
            Vector2.down, new Vector2(-1,-1).normalized, Vector2.left, new Vector2(-1,1).normalized,
            Vector2.up, new Vector2(1,1).normalized, Vector2.right, new Vector2(1,-1).normalized
        };
        float dodgeClock = CombatModel.DodgeDuration;
        int dodgeDirection;
        bool dodging;

        public DarklightLadyPresentation(SpriteRenderer renderer, Vector2 position)
            : this(renderer, position, DarklightLadySkins.Requiem) { }

        public DarklightLadyPresentation(SpriteRenderer renderer, Vector2 position, int skin)
        {
            art = renderer;
            idle = renderer.sprite;
            lastPosition = position;
            sheet = SheetFor(DarklightLadySkins.Ready(skin) ? skin : DarklightLadySkins.Requiem);
        }

        /// <summary>Drops the cached sheets. Unity keeps statics alive across play sessions in the editor.</summary>
        internal static void ClearCache() => sheets.Clear();

        internal static Sprite RestPose(int skin) => SheetFor(skin).frames[0, 0, 0];

        static Sheet SheetFor(int skin)
        {
            if (sheets.TryGetValue(skin, out var cached)) return cached;
            var loaded = new Sheet
            {
                prefix = DarklightLadySkins.Prefix(skin),
                frames = new Sprite[2, Directions.Length, 8]
            };
            var named = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (Sprite sprite in Resources.LoadAll<Sprite>(DarklightLadySkins.SupportRoot(skin))) named[sprite.name] = sprite;
            for (int action = 0; action < 2; action++)
                for (int way = 0; way < Directions.Length; way++)
                    for (int frame = 0; frame < 5; frame++)
                    {
                        string clip = action == 0 ? "Walk" : "Shot";
                        named.TryGetValue($"{loaded.prefix}_{clip}_{Directions[way]}_{frame}", out loaded.frames[action, way, frame]);
                    }
            for (int action = 0; action < 2; action++)
                for (int way = 0; way < Directions.Length; way++)
                    loaded.counts[action, way] = 5;
            TextAsset metadata = DarklightDeliveryAssets.Load<TextAsset>(DarklightLadySkins.SupportRoot(skin) + "/Muzzles");
            if (metadata != null) loaded.muzzles = JsonUtility.FromJson<MuzzleCalibration>(metadata.text)?.frames;
            // A sibling resource folder keeps incomplete candidates from shadowing approved names.
            var authored = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (var sprite in DarklightDeliveryAssets.LoadSpriteFolder(DarklightLadySkins.SupportRoot(skin) + "Bow8"))
                authored[sprite.name] = sprite;
            for (int action = 0; action < 2; action++)
                for (int way = 0; way < Directions.Length; way++)
                {
                    string clip = action == 0 ? "Walk" : "Shot";
                    var frames = new Sprite[8];
                    bool complete = true;
                    for (int frame = 0; frame < 8; frame++)
                        complete &= authored.TryGetValue($"{loaded.prefix}_{clip}_{Directions[way]}_{frame}", out frames[frame]);
                    if (!complete) continue;
                    for (int frame = 0; frame < 8; frame++)
                        loaded.frames[action, way, frame] = frames[frame];
                    loaded.counts[action, way] = 8;
                }
            // Breathing idle: eight whole figures per direction, only when the set is complete.
            loaded.idles = new Sprite[Directions.Length][];
            loaded.hurts = new Sprite[Directions.Length][];
            loaded.dodges = new Sprite[Directions.Length][];
            loaded.defeats = new Sprite[Directions.Length][];
            for (int way = 0; way < Directions.Length; way++)
            {

                loaded.hurts[way] = CompleteCycle(authored, loaded.prefix, "Hurt", way);
                if (skin == DarklightLadySkins.Sylvie)
                    loaded.defeats[way] = CompleteCycle(authored, loaded.prefix, "Defeat", way, 5);
                else
                {
                    loaded.idles[way] = CompleteCycle(authored, loaded.prefix, "Idle", way);
                    loaded.dodges[way] = CompleteCycle(authored, loaded.prefix, "Dodge", way);
                }
            }
            if (skin != DarklightLadySkins.Requiem)
            {
                if (loaded.muzzles == null || loaded.muzzles.Length != Directions.Length)
                    loaded.muzzles = SheetFor(DarklightLadySkins.Requiem).muzzles;
            }
            sheets[skin] = loaded;
            return loaded;
        }

        static Sprite[] CompleteCycle(Dictionary<string, Sprite> authored, string prefix, string action, int way, int count = 8)
        {
            var cycle = new Sprite[count];
            for (int frame = 0; frame < cycle.Length; frame++)
                if (!authored.TryGetValue($"{prefix}_{action}_{Directions[way]}_{frame}", out cycle[frame])) return null;
            return cycle;
        }

        public void SetDodge(bool active, Vector2 movement)
        {
            if (active && !dodging)
            {
                dodgeClock = 0;
                dodgeDirection = movement.sqrMagnitude > .001f
                    ? DarklightCharacterView.DirectionIndex(movement) : direction;
            }
            dodging = active;
        }

        /// <summary>Frame lookup for validation tooling; resolves the same fallback the renderer uses.</summary>
        internal Sprite Frame(int action, int direction, int frame)
        {
            action = Mathf.Clamp(action, 0, 1);
            direction = Mathf.Clamp(direction, 0, Directions.Length - 1);
            return sheet.frames[action, direction, Mathf.Clamp(frame, 0, sheet.counts[action, direction] - 1)];
        }

        DarklightIdleMotion idleMotion;
        public void Present(Vector2 position, Vector2 velocity, CombatModel model, AttackDefinition attack,float delta)
        {
            Vector2 movement = position - lastPosition;
            lastPosition = position;
            if (movement.sqrMagnitude >= DarklightLivingPresentation.RelocationDistanceSquared)
            {
                movement = walkHeading = Vector2.zero;
                stride = motionGrace = 0;
            }
            if (delta > 0) idleClock += delta;
            if (model.State == CombatState.Hurt)
            {
                motionGrace = 0;
                direction = DarklightCharacterView.DirectionIndex(model.Facing);
                dodgeClock = CombatModel.DodgeDuration;
                var cycle = sheet.hurts[direction];
                if (cycle != null)
                    art.sprite = cycle[Mathf.Clamp((int)(model.StateTime / Mathf.Max(.001f, model.HurtDuration) * 8), 0, 7)];
                else PresentIdle();
            }
            else if (model.State == CombatState.Attack || (model.ActiveThisTick && attack != null))
            {
                stride = motionGrace = 0;
                direction = aimSerial == model.AttackSerial && aimDirection >= 0
                    ? aimDirection : DarklightCharacterView.DirectionIndex(model.Facing);
                int phase = ShotPhase(model, attack, sheet.counts[1, direction]);
                art.sprite = sheet.frames[1, direction, phase] ?? idle;
            }
            else if (dodgeClock < CombatModel.DodgeDuration && sheet.dodges[dodgeDirection] != null)
            {
                motionGrace = 0;
                direction = dodgeDirection;
                art.sprite = sheet.dodges[direction][Mathf.Clamp((int)(dodgeClock / CombatModel.DodgeDuration * 8), 0, 7)];
            }
            else if (velocity.sqrMagnitude > .01f)
            {
                if(movement.sqrMagnitude>.000001f)
                {
                    Vector2 heading=movement.normalized;
                    if(walkHeading==Vector2.zero||Vector2.Dot(walkHeading,heading)<0)
                        walkHeading=heading;
                    else walkHeading=Vector2.Lerp(walkHeading,heading,1-Mathf.Exp(-20f*delta)).normalized;
                    // Keep the current sheet for six degrees past the sector boundary.
                    float angle = direction * Mathf.PI / 4f;
                    var axis = new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle));
                    if (motionGrace <= 0 || Vector2.Dot(walkHeading, axis) < Mathf.Cos(28.5f * Mathf.Deg2Rad))
                        direction=DarklightCharacterView.DirectionIndex(walkHeading);
                    stride=Mathf.Repeat(stride+movement.magnitude,1.4f);
                    motionGrace=.12f;
                }
                else motionGrace=Mathf.Max(0,motionGrace-delta);

                // Frames rendered between physics steps keep the current foot placement.
                if(motionGrace>0)
                    art.sprite=sheet.frames[0,direction,Mathf.Min(sheet.counts[0,direction]-1,(int)(stride/1.4f*sheet.counts[0,direction]))]??idle;
                else PresentIdle();
            }
            else
            {
                // Physics can report a single zero-velocity tick during a slide.
                // Hold the planted foot briefly instead of resetting the cycle.
                motionGrace = Mathf.Max(0, motionGrace - delta);
                if (motionGrace <= 0 || model.State != CombatState.Neutral) PresentIdle();
            }
            bool resting = model.State == CombatState.Neutral && !model.ActiveThisTick
                && motionGrace <= 0 && dodgeClock >= CombatModel.DodgeDuration;
            idleMotion.Present(art, resting, delta, sheet.prefix == "Sylvie"
                ? DarklightIdleMotion.Profile.Sylvie : DarklightIdleMotion.Profile.Archer);
            dodgeClock += Mathf.Max(0, delta);
        }

        internal static int ShotPhase(CombatModel model, AttackDefinition attack, int count)
        {
            if (count != 8) return DarklightCastActionFrames.AttackPhase(model, attack);
            // Drawing six releases the string on the existing impact tick.
            if (model.ActiveThisTick) return 5;
            float elapsed = model.StateTime;
            if (elapsed < attack.startup)
                return Mathf.Clamp((int)(elapsed / Mathf.Max(.001f, attack.startup) * 5), 0, 4);
            if (elapsed < attack.startup + attack.active) return 5;
            return elapsed < attack.startup + attack.active + attack.recovery * .5f ? 6 : 7;
        }

        void PresentIdle()
        {
            stride=motionGrace=0;
            walkHeading=Vector2.zero;
            // Authored breathing cycle: eight whole figures, nine frames per second.
            var breathing = sheet.idles?[direction];
            if (breathing != null)
            {
                art.sprite = breathing[Mathf.Abs((int)(idleClock * 9f)) % breathing.Length];
                return;
            }
            if (sheet.counts[0, direction] == 8)
            {
                art.sprite = sheet.frames[0, direction, 0];
                return;
            }
            art.sprite=direction==0?idle:sheet.frames[1,direction,0]??idle;
        }

        // The bow is offset from the feet. Pick the pose whose actual muzzle-to-target
        // line best matches its axis. Keep the release pose through recovery.
        public Vector2 AimAt(Vector2 target, int serial, bool release)
        {
            float best = float.NegativeInfinity;
            int chosen = 0;
            for (int i = 0; i < AimAxes.Length; i++)
            {
                Vector2 line = target - Muzzle(AimAxes[i]);
                float score = Vector2.Dot(line.normalized, AimAxes[i]);
                if (!release && aimSerial == serial && i == aimDirection) score += .035f;
                if (score > best) { best = score; chosen = i; }
            }
            aimSerial = serial;
            aimDirection = chosen;
            return Muzzle(AimAxes[chosen]);
        }

        public Vector2 Muzzle(Vector2 facing)
        {
            int way = DarklightCharacterView.DirectionIndex(facing);
            Vector2 offset = sheet.muzzles?.Length == Directions.Length ? sheet.muzzles[way] : Vector2.up * .65f;
            return art.transform.TransformPoint(offset);
        }

        public void Pause(Vector2 position) => lastPosition = position;
        public void ResetDefeat() { defeatTime=0;dodgeClock=CombatModel.DodgeDuration;dodging=false;art.sprite=idle; }

        public void PresentDefeat(float delta)
        {
            idleMotion.Present(art, false, 0, DarklightIdleMotion.Profile.Archer);
            defeatTime += delta;
            int phase = DarklightCastActionFrames.FallPhase(defeatTime);
            var sprite = sheet.defeats[direction]?[phase] ??
                DarklightCastActionFrames.Get(sheet.prefix, "Defeat", direction, phase);
            if (sprite != null) art.sprite = sprite;
        }
    }
}
