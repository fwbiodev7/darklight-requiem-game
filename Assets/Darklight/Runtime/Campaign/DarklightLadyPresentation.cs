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
            public Vector2[] muzzles;
        }

        readonly SpriteRenderer art;
        readonly Sprite idle;
        readonly Sheet sheet;
        Vector2 lastPosition;
        Vector2 walkHeading;
        float stride, defeatTime, motionGrace;
        int direction;

        public DarklightLadyPresentation(SpriteRenderer renderer, Vector2 position)
            : this(renderer, position, DarklightLadySkins.Requiem) { }

        public DarklightLadyPresentation(SpriteRenderer renderer, Vector2 position, int skin)
        {
            art = renderer;
            idle = renderer.sprite;
            lastPosition = position;
            sheet = SheetFor(skin);
        }

        /// <summary>Drops the cached sheets. Unity keeps statics alive across play sessions in the editor.</summary>
        internal static void ClearCache() => sheets.Clear();

        static Sheet SheetFor(int skin)
        {
            if (sheets.TryGetValue(skin, out var cached)) return cached;
            var loaded = new Sheet
            {
                prefix = DarklightLadySkins.Prefix(skin),
                frames = new Sprite[2, Directions.Length, 5]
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
            TextAsset metadata = Resources.Load<TextAsset>(DarklightLadySkins.SupportRoot(skin) + "/Muzzles");
            if (metadata != null) loaded.muzzles = JsonUtility.FromJson<MuzzleCalibration>(metadata.text)?.frames;
            if (skin != DarklightLadySkins.Requiem)
            {
                // A skin is a whole-body replacement. Any frame the new sheet does not carry keeps the
                // approved Lady art rather than rendering a hole in the silhouette.
                var approved = SheetFor(DarklightLadySkins.Requiem);
                for (int action = 0; action < 2; action++)
                    for (int way = 0; way < Directions.Length; way++)
                        for (int frame = 0; frame < 5; frame++)
                            loaded.frames[action, way, frame] ??= approved.frames[action, way, frame];
                if (loaded.muzzles == null || loaded.muzzles.Length != Directions.Length) loaded.muzzles = approved.muzzles;
            }
            sheets[skin] = loaded;
            return loaded;
        }

        /// <summary>Frame lookup for validation tooling; resolves the same fallback the renderer uses.</summary>
        internal Sprite Frame(int action, int direction, int frame) =>
            sheet.frames[Mathf.Clamp(action, 0, 1), Mathf.Clamp(direction, 0, Directions.Length - 1), Mathf.Clamp(frame, 0, 4)];

        public void Present(Vector2 position, Vector2 velocity, CombatModel model, AttackDefinition attack,float delta)
        {
            Vector2 movement = position - lastPosition;
            lastPosition = position;
            if (model.State == CombatState.Attack)
            {
                stride = 0;
                motionGrace=0;
                direction = DarklightCharacterView.DirectionIndex(model.Facing);
                int phase = DarklightCastActionFrames.AttackPhase(model, attack);
                art.sprite = sheet.frames[1, direction, phase] ?? idle;
            }
            else if (velocity.sqrMagnitude > .01f)
            {
                if(movement.sqrMagnitude>.000001f)
                {
                    Vector2 heading=movement.normalized;
                    if(walkHeading==Vector2.zero||Vector2.Dot(walkHeading,heading)<0)
                        walkHeading=heading;
                    else walkHeading=Vector2.Lerp(walkHeading,heading,1-Mathf.Exp(-20f*delta)).normalized;
                    direction=DarklightCharacterView.DirectionIndex(walkHeading);
                    stride=Mathf.Repeat(stride+movement.magnitude,1.4f);
                    motionGrace=.12f;
                }
                else motionGrace=Mathf.Max(0,motionGrace-delta);

                // Frames rendered between physics steps keep the current foot placement.
                if(motionGrace>0)
                    art.sprite=sheet.frames[0,direction,Mathf.Min(4,(int)(stride/1.4f*5))]??idle;
                else PresentIdle();
            }
            else PresentIdle();
        }

        void PresentIdle()
        {
            stride=motionGrace=0;
            walkHeading=Vector2.zero;
            art.sprite=direction==0?idle:sheet.frames[1,direction,0]??idle;
        }

        public Vector2 Muzzle(Vector2 facing)
        {
            int way = DarklightCharacterView.DirectionIndex(facing);
            Vector2 offset = sheet.muzzles?.Length == Directions.Length ? sheet.muzzles[way] : Vector2.up * .65f;
            return art.transform.TransformPoint(offset);
        }

        public void Pause(Vector2 position) => lastPosition = position;
        public void ResetDefeat() { defeatTime=0;art.sprite=idle; }

        public void PresentDefeat(float delta)
        {
            defeatTime += delta;
            var sprite = DarklightCastActionFrames.Get(sheet.prefix, "Defeat", direction, DarklightCastActionFrames.FallPhase(defeatTime));
            if (sprite != null) art.sprite = sprite;
        }
    }
}
