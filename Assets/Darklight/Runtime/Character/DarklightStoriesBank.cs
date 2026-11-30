using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public static class DarklightStoriesBank
    {
        const string Resource = "Darklight/FabiusStories/FabiusStories";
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
            var file = Resources.Load<TextAsset>(Resource);
            var atlas = Resources.Load<Texture2D>(Resource);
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
            ready = true;
        }

        public static Sprite Preview => Ready ? preview??Poses[("Idle8",0)].Sprite : null;

        public static bool TryResolve(int direction, CombatModel model, bool walking, float stride, out Sprite sprite, out Vector2? bladeTip)
        {
            sprite = null;
            bladeTip = null;
            if (direction < 0 || direction > 7 || model == null || !Ready) return false;
            string pose;
            switch (model.State)
            {
                case CombatState.Neutral:
                    pose = "Idle8";
                    if (walking)
                    {
                        var steps = Clips[("Walk",direction)].durationMs.Length == 4 ? WalkFour : Walk;
                        pose = steps[Mathf.Min(steps.Length - 1, (int)(stride * steps.Length))];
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
                    if (model.StateTime < model.Attack.startup)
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
