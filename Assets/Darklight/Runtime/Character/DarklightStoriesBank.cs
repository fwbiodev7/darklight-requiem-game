using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
using Unity.Collections;
using UnityEngine.Rendering;

namespace Darklight
{
    public static partial class DarklightStoriesBank
    {
        const string ResourceRoot = "Darklight/FabiusStories/";
        const string Resource = ResourceRoot + "FabiusStories";
        [Serializable] sealed class Catalog { public int ppu; public Frame[] frames; public Clip[] clips; }
        [Serializable] sealed class Frame
        {
            public string pose;
            public int direction;
            public PixelRect rect, previewRect;
            public Vector2 pivot, bladeTip;
            public bool hasBladeTip;
        }
        [Serializable] sealed class PixelRect { public int x,y,width,height; }
        [Serializable] sealed class Clip
        {
            public string action;
            public int direction;
            public int[] durationMs;
            public bool loop;
            [NonSerialized] public int total;
        }
        struct Pose { public Sprite Sprite; public Vector2? Tip; }

        static readonly string[] PoseNames = {
            "Idle8","Walk8","WalkB8","WalkPass8","DodgeStart8","DodgeTravel8","DodgeEnd8","Guard8",
            "Hurt8","HurtRecover8","DeathBegin8","DeathFall8","Dead8","Charge","CutWindup8",
            "Cut8","CutRecover8","Leve2","Leve3","Pesado","Carregado","KatanaAerial","ContraAtaque","OndaDoVeu"
        };
        static readonly string[] Walk = { "WalkPass8", "Walk8", "WalkPass8", "WalkPass8", "WalkB8", "WalkPass8" };
        static readonly string[] WalkFour = { "Walk8", "WalkPass8", "WalkB8", "WalkPass8" };
        const int V3BaseCell = 488;
        const int V3Columns = 4;
        const int V3WalkFrameCount = 8;
        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly Sprite[][] V3Walk = new Sprite[Directions.Length][];
        static readonly Sprite[] V3Idle = new Sprite[Directions.Length];
        const int FormCount = 2;
        static readonly string[] NamesOfForms = { "RupturaArcana", "UltimateLoki" };
        static readonly Sprite[][] FormIdle = new Sprite[NamesOfForms.Length][];
        static readonly Dictionary<(int form, int direction), Sprite[]> FormWalk = new();
        static readonly Dictionary<(int form, int direction), Sprite[]> ArcaneWalk = new();
        static readonly HashSet<string> MissingArcaneWarnings = new();
        public static IReadOnlyCollection<string> MissingArcaneAssets => MissingArcaneWarnings;
        static readonly Dictionary<(string, int), ActionClip>[] FormActions = new Dictionary<(string, int), ActionClip>[NamesOfForms.Length];
        static readonly string[] Dodge = { "DodgeStart8", "DodgeTravel8", "DodgeEnd8" };
        static readonly string[] Hurt = { "Hurt8", "HurtRecover8" };
        static readonly string[] Dead = { "DeathBegin8", "DeathFall8", "Dead8" };
        static readonly string[] ClipNames = { "Idle","Walk","Dodge","Parry","Hurt","Dead" };
        static readonly Dictionary<(string,int), Pose> Poses = new();
        static readonly Dictionary<(string,int), Clip> Clips = new();
        static bool attempted, ready;
        static Sprite preview;
        public static bool Ready { get { Load(); return ready; } }

        static void Load()
        {
            if (attempted) return;
            attempted = true;
            var file = DarklightDeliveryAssets.Load<TextAsset>(Resource + "-catalog") ?? Resources.Load<TextAsset>(Resource);
            var atlas = DarklightDeliveryAssets.Load<Texture2D>(Resource);
            if (file == null || atlas == null || atlas.filterMode != FilterMode.Point) return;
            var data = JsonUtility.FromJson<Catalog>(file.text);
            if (data == null || data.ppu <= 0 || data.frames?.Length != PoseNames.Length*8 || data.clips?.Length != ClipNames.Length*8) return;
            var frames = new Dictionary<(string,int), Frame>();
            foreach (var f in data.frames)
            {
                if (f == null || Array.IndexOf(PoseNames, f.pose) < 0 || f.direction < 0 || f.direction > 7 ||
                    f.rect == null || f.rect.x < 0 || f.rect.y < 0 || f.rect.width <= 0 || f.rect.height <= 0 ||
                    f.rect.x+f.rect.width > atlas.width || f.rect.y+f.rect.height > atlas.height ||
                    f.pivot.x < 0 || f.pivot.y < 0 || f.pivot.x > 1 || f.pivot.y > 1 ||
                    !frames.TryAdd((f.pose,f.direction), f)) return;
            }
            foreach (var c in data.clips)
            {
                if (c == null || Array.IndexOf(ClipNames,c.action) < 0 || c.direction < 0 || c.direction > 7 ||
                    c.durationMs == null || c.durationMs.Length == 0 || Clips.ContainsKey((c.action,c.direction))) return;
                foreach (int time in c.durationMs)
                {
                    if (time <= 0 || time > 2000) return;
                    c.total += time;
                }
                Clips.Add((c.action,c.direction), c);
            }
            foreach (var f in frames.Values)
            {
                var sprite = Sprite.Create(atlas, new Rect(f.rect.x,f.rect.y,f.rect.width,f.rect.height), f.pivot, data.ppu, 0, SpriteMeshType.FullRect);
                if (sprite == null) return;
                sprite.name = "FabiusStories_" + f.pose + "_" + f.direction;
                if (f.pose=="Idle8" && f.direction==0 && f.previewRect is { } crop
                    && crop.x>=f.rect.x && crop.y>=f.rect.y && crop.width>0 && crop.height>0
                    && crop.x+crop.width<=f.rect.x+f.rect.width && crop.y+crop.height<=f.rect.y+f.rect.height)
                {
                    preview=Sprite.Create(atlas,new Rect(crop.x,crop.y,crop.width,crop.height),Vector2.one*.5f,data.ppu);
                    preview.name=sprite.name+"_Preview";
                }
                Poses.Add((f.pose,f.direction), new Pose { Sprite=sprite, Tip=f.hasBladeTip ? f.bladeTip : (Vector2?)null });
            }
            // Load the authored locomotion before the controls can select it during a turn.
            for (int direction = 0; direction < Directions.Length; direction++)
            {
                V3Walk[direction] = LoadV3Walk(direction);
                V3Idle[direction] = LoadV3Idle(direction);
                LoadV3Actions(direction, "Actions", V3Actions);
                LoadV3Actions(direction, "Arcane", V3ArcaneActions);
            }
            for (int index = 0; index < NamesOfForms.Length; index++)
            {
                string form = NamesOfForms[index];
                FormIdle[index] = LoadFormIdle(form);
                if (FormIdle[index] == null) continue;
                var actions = FormActions[index] = new();
                var arcaneActions = FormArcaneActions[index] = new();
                for (int dir = 0; dir < Directions.Length; dir++)
                {
                    LoadV3Actions(dir, form + "_Actions", actions);
                    LoadV3Actions(dir, form + "_Arcane", arcaneActions);
                }
            }
            ready = true;
        }

        public static Sprite Preview => Ready ? V3Idle[0] ?? preview ?? Poses[("Idle8", 0)].Sprite : null;

        // A sparse lattice on a whole sprite provides attachment points for the mantle.
        // Keep UVs, atlas pixels, collider and pivot unchanged.
        internal static void RigMantle(Sprite sprite)
        {
            const int n = 24;
            int count = (n+1)*(n+1);
            using var pointsStorage = new NativeArray<Vector3>(count, Allocator.Temp);
            using var uvStorage = new NativeArray<Vector2>(count, Allocator.Temp);
            Vector2 pivot = sprite.pivot, origin = sprite.rect.position;
            float unit = 1f / sprite.pixelsPerUnit;
            Vector2 texel = new Vector2(1f / sprite.texture.width, 1f / sprite.texture.height);
            using var facesStorage = new NativeArray<ushort>(n*n*6, Allocator.Temp);
            var points = pointsStorage;
            var faces = facesStorage;
            var uv = uvStorage;
            int t = 0;
            Vector2 size = sprite.rect.size;
            for (int y=0; y<=n; y++)
            for (int x=0; x<=n; x++)
            {
                int a = y*(n+1)+x;
                var pixel = new Vector2(size.x * x / n, size.y * y / n);
                points[a] = (pixel-pivot)*unit;
                uv[a] = Vector2.Scale(origin+pixel, texel);
                if (x == 0 || y == 0) continue;
                faces[t++] = (ushort)(a-n-2); faces[t++] = (ushort)(a-1); faces[t++] = (ushort)a;
                faces[t++] = (ushort)(a-n-2); faces[t++] = (ushort)a; faces[t++] = (ushort)(a-n-1);
            }
            sprite.SetVertexCount(count);
            sprite.SetVertexAttribute(VertexAttribute.Position, points);
            sprite.SetVertexAttribute(VertexAttribute.TexCoord0, uv);
            sprite.SetIndices(faces);
        }

        static Sprite[] LoadFormIdle(string form)
        {
            string name = "FabiusStoriesV3_" + form + "_Idle8";
            var atlas = DarklightDeliveryAssets.Load<Texture2D>(ResourceRoot + name);
            if (atlas == null || atlas.filterMode != FilterMode.Point || atlas.mipmapCount != 1 ||
                !V3AtlasCell(atlas, V3Columns, Directions.Length / V3Columns, out int cell))
                return null;

            var sprites = new Sprite[Directions.Length];
            for (int direction = 0; direction < sprites.Length; direction++)
            {
                var normal = Poses[("Idle8", direction)].Sprite;
                var rect = new Rect(direction % V3Columns * cell,
                    atlas.height - (direction / V3Columns + 1) * cell, cell, cell);
                var pivot = new Vector2(normal.pivot.x / normal.rect.width, normal.pivot.y / normal.rect.height);
                sprites[direction] = Sprite.Create(atlas, rect, pivot, normal.pixelsPerUnit * cell / V3BaseCell, 0, SpriteMeshType.FullRect);
                sprites[direction].name = name + "_" + Directions[direction];
                if (form == "UltimateLoki") RigMantle(sprites[direction]);
            }
            return sprites;
        }

        public static bool HasFormPilot(int form) =>
            form > 0 && form <= FormIdle.Length && Ready && FormIdle[form - 1] != null;

        internal static bool TryRevealPose(int form, int direction, out Sprite pose)
        {
            pose = null;
            if (direction < 0 || direction >= Directions.Length || !Ready) return false;
            if (form != 0) return TryFormLocomotion(form, direction, false, 0, out pose);
            pose = V3Idle[direction] ?? Poses[("Idle8", direction)].Sprite;
            return pose != null;
        }

        public static bool TryFormLocomotion(int form, int direction, bool moving, float stride, out Sprite pose)
        {
            pose = null;
            if (!HasFormPilot(form) || direction < 0 || direction >= Directions.Length) return false;
            if (!moving)
            {
                pose = FormIdle[form - 1][direction];
                return pose != null;
            }
            if (!FormWalk.TryGetValue((form, direction), out var clip))
            {
                clip = LoadV3Walk(direction, NamesOfForms[form - 1]);
                FormWalk.Add((form, direction), clip);
            }
            if (clip == null) return false;
            pose = clip[Mathf.Clamp((int)(stride * clip.Length), 0, clip.Length - 1)];
            return true;
        }

        internal static bool TryArcaneLocomotion(int form, int direction, bool moving, float stride,
            out Sprite pose, out Vector2? hand)
        {
            pose = null;
            hand = null;
            if (form < 0 || form > FormCount || direction < 0 || direction >= Directions.Length || !Ready)
                return false;
            if (!moving) return TryArcaneIdle(direction, out pose, out hand, form);
            var key = (form, direction);
            if (!ArcaneWalk.TryGetValue(key, out var clip))
            {
                clip = LoadV3Walk(direction, form == 0 ? null : NamesOfForms[form - 1], arcane: true);
                ArcaneWalk.Add(key, clip);
            }
            if (clip == null)
            {
                string missing = "FabiusStoriesV3_" + (form == 0 ? "" : NamesOfForms[form - 1] + "_") +
                    "ArcaneWalk_" + Directions[direction];
                if (MissingArcaneWarnings.Add(missing))
                    Debug.LogWarning($"[DarklightStoriesBank] Missing arcane locomotion sheet '{missing}'; incompatible katana/legacy walk fallback blocked.");
                return false;
            }
            pose = clip[Mathf.Clamp((int)(stride * clip.Length), 0, clip.Length - 1)];
            return true;
        }

        static bool V3AtlasCell(Texture2D atlas, int columns, int rows, out int cell)
        {
            cell = atlas.width / columns;
            return (cell == V3BaseCell || cell == 2 * V3BaseCell) &&
                   atlas.width == columns * cell && atlas.height == rows * cell;
        }

        static Sprite[] LoadV3Walk(int direction, string form = null, bool arcane = false)
        {
            string name = "FabiusStoriesV3_" + (form == null ? "" : form + "_") +
                (arcane ? "ArcaneWalk_" : "Walk_") + Directions[direction];
            var atlas = DarklightDeliveryAssets.Load<Texture2D>(ResourceRoot + name);
            if (atlas == null || atlas.filterMode != FilterMode.Point || atlas.mipmapCount != 1 ||
                !V3AtlasCell(atlas, V3Columns, V3WalkFrameCount / V3Columns, out int cell))
                return null;

            var idle = Poses[("Idle8", direction)].Sprite;
            var pivot = new Vector2(idle.pivot.x / idle.rect.width, idle.pivot.y / idle.rect.height);
            var frames = new Sprite[V3WalkFrameCount];
            for (int frame = 0; frame < frames.Length; frame++)
            {
                int column = frame % V3Columns;
                int row = frame / V3Columns;
                var rect = new Rect(column * cell, atlas.height - (row + 1) * cell, cell, cell);
                frames[frame] = Sprite.Create(atlas, rect, pivot, idle.pixelsPerUnit * cell / V3BaseCell, 0, SpriteMeshType.FullRect);
                frames[frame].name = $"{name}_{frame}";
                if (arcane) RigMantle(frames[frame]);
            }
            return frames;
        }

        static Sprite LoadV3Idle(int direction)
        {
            string name = "FabiusStoriesV3_Idle_" + Directions[direction];
            var atlas = DarklightDeliveryAssets.Load<Texture2D>(ResourceRoot + name);
            if (atlas == null || atlas.filterMode != FilterMode.Point || atlas.mipmapCount != 1 ||
                !V3AtlasCell(atlas, 1, 1, out int cell))
                return null;

            var reference = Poses[("Idle8", direction)].Sprite;
            var pivot = new Vector2(reference.pivot.x / reference.rect.width, reference.pivot.y / reference.rect.height);
            var idle = Sprite.Create(atlas, new Rect(0, 0, cell, cell), pivot, reference.pixelsPerUnit * cell / V3BaseCell, 0, SpriteMeshType.FullRect);
            idle.name = name;
            return idle;
        }

        public static bool TryResolve(int direction, CombatModel model, bool walking, float stride, out Sprite sprite, out Vector2? bladeTip)
        {
            sprite = null;
            bladeTip = null;
            if (direction < 0 || direction > 7 || model == null || !Ready) return false;
            if (TryV3Action(direction, model, out sprite, out bladeTip)) return true;
            string pose;
            switch (model.ActiveThisTick ? CombatState.Attack : model.State)
            {
                case CombatState.Neutral:
                    pose = "Idle8";
                    if (walking)
                    {
                        var authored = V3Walk[direction];
                        if (authored != null)
                        {
                            int frame = Mathf.Clamp((int)(stride * authored.Length), 0, authored.Length - 1);
                            sprite = authored[frame];
                            return true;
                        }
                        var steps = WalkFour;
                        pose = steps[Mathf.Min(steps.Length - 1, (int)(stride * steps.Length))];
                    }
                    else
                    {
                        sprite = V3Idle[direction];
                        if (sprite != null) return true;
                    }
                    break;
                case CombatState.Dodge:
                    pose = Timed("Dodge",direction,model.StateTime,Dodge);
                    break;
                case CombatState.Parry:
                    pose = "Guard8";
                    break;
                case CombatState.Hurt:
                    pose = Timed("Hurt",direction,model.StateTime,Hurt);
                    break;
                case CombatState.Dead:
                    pose = Timed("Dead",direction,model.StateTime,Dead);
                    break;
                case CombatState.Charging:
                    pose = "Charge";
                    break;
                case CombatState.Attack:
                    if (model.Attack == null) return false;
                    string key = DarklightCombatProfiles.AttackAnimationKey(model.Attack);
                    if (!model.ActiveThisTick && model.StateTime < model.Attack.startup)
                        pose = key == "Carregado" ? "Charge" : key == "ContraAtaque" ? "Guard8" : "CutWindup8";
                    else if (model.ActiveThisTick || model.StateTime < model.Attack.startup + model.Attack.active)
                        pose = key == "Leve1" ? "Cut8" : key;
                    else pose = "CutRecover8";
                    break;
                default:
                    return false;
            }
            if (string.IsNullOrEmpty(pose) || !Poses.TryGetValue((pose,direction), out var result)) return false;
            sprite = result.Sprite;
            bladeTip = result.Tip;
            return true;
        }

        static string Timed(string action,int direction,float seconds,string[] poses)
        {
            var clip = Clips[(action,direction)];
            int position = Mathf.Max(0, Mathf.FloorToInt(seconds*1000));
            position = clip.loop ? position%clip.total : Mathf.Min(clip.total-1,position);
            for (int i=0; i<clip.durationMs.Length; i++)
            {
                if (position<clip.durationMs[i]) return poses[Mathf.Min(i,poses.Length-1)];
                position-=clip.durationMs[i];
            }
            return poses[poses.Length-1];
        }
    }
}
