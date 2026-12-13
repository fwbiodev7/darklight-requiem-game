using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// One authored clip set, expressed as data: where it lives, what each frame is called and
    /// how many directions it must cover. Contracts used to exist only as the first assert that
    /// failed in a test; here they can be listed, counted and reported as a whole.
    /// </summary>
    public sealed class DarklightClipRequirement
    {
        public string label, root, prefix, action;
        public string[] directions = DarklightCastArtContract.AllDirections;
        public int frames = 5;

        public string NameOf(string direction, int frame) => $"{prefix}_{action}_{direction}_{frame}";
    }

    /// <summary>
    /// Art contract checker for the cast. Reports every missing frame, broken pivot, wrong filter
    /// and duplicated name at once, so a partially produced skin is described instead of failing
    /// on its first gap. It never mutates assets and never imports anything.
    /// </summary>
    public static class DarklightCastArtContract
    {
        public static readonly string[] AllDirections = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        public static readonly string[] AuthoredDirections = { "S", "E", "N" };

        public sealed class Report
        {
            public bool complete;
            public int checkedFrames;
            public readonly List<string> missing = new();
            public readonly List<string> defects = new();
            public string[] Requirements { get; internal set; } = System.Array.Empty<string>();

            public string Summary()
            {
                if (complete) return $"Contrato completo: {checkedFrames} quadros verificados.";
                return $"Contrato incompleto: {missing.Count} ausentes, {defects.Count} defeitos, " +
                       $"{checkedFrames} quadros verificados.";
            }
        }

        /// <summary>Approved cast already in the project. A gap here is a real regression.</summary>
        public static DarklightClipRequirement[] Cast() => new[]
        {
            Support("Lady", "Darklight/OfficialCast/LadySupport", "Walk"),
            Support("Lady", "Darklight/OfficialCast/LadySupport", "Shot"),
            Actions("Lady", "Defeat"),
            Actions("MatriarcaRubra", "Attack"),
            Actions("MatriarcaRubra", "Defeat"),
            Actions("Nero", "Attack"),
            Actions("Nero", "Defeat")
        };

        /// <summary>Secondary body for the archer. Absent art is a pending task, not a defect.</summary>
        public static DarklightClipRequirement[] Skins() => new[]
        {
            SylvieClip("Walk"), SylvieClip("Shot"), SylvieClip("Hurt"), SylvieClip("Defeat")
        };

        static DarklightClipRequirement SylvieClip(string action) => new()
        {
            label = $"Sylvie · {action} · 8 direções",
            root = action == "Defeat" ? "Darklight/OfficialCast/CastActions" :
                DarklightLadySkins.SupportRoot(DarklightLadySkins.Sylvie) + "Bow8",
            prefix = "Sylvie", action = action, directions = AllDirections,
            frames = action == "Defeat" ? 5 : 8
        };

        static DarklightClipRequirement Support(string prefix, string root, string action) => new()
        {
            label = $"{prefix} · {action} · 8 direções",
            root = root, prefix = prefix, action = action,
            directions = AllDirections, frames = 5
        };

        static DarklightClipRequirement Actions(string prefix, string action) => new()
        {
            label = $"{prefix} · {action} · S/E/N",
            root = "Darklight/OfficialCast/CastActions", prefix = prefix, action = action,
            directions = AuthoredDirections, frames = 5
        };

        public static Report Verify(IEnumerable<DarklightClipRequirement> requirements)
        {
            var report = new Report();
            var labels = new List<string>();
            var cache = new Dictionary<string, Dictionary<string, Sprite>>();
            foreach (var requirement in requirements)
            {
                labels.Add(requirement.label);
                if (!cache.TryGetValue(requirement.root, out var named))
                {
                    named = new Dictionary<string, Sprite>();
                    var sprites = requirement.root.EndsWith("Bow8", System.StringComparison.Ordinal)
                        ? DarklightDeliveryAssets.LoadSpriteFolder(requirement.root)
                        : Resources.LoadAll<Sprite>(requirement.root);
                    foreach (var sprite in sprites)
                    {
                        if (named.ContainsKey(sprite.name)) report.defects.Add($"{requirement.root}: nome duplicado {sprite.name}");
                        named[sprite.name] = sprite;
                    }
                    cache.Add(requirement.root, named);
                }
                foreach (var direction in requirement.directions)
                    for (int frame = 0; frame < requirement.frames; frame++)
                    {
                        string name = requirement.NameOf(direction, frame);
                        if (!named.TryGetValue(name, out var sprite) ||
                            (requirement.prefix == "Sylvie" && requirement.action == "Defeat" &&
                             DarklightCastActionFrames.Get(requirement.prefix, requirement.action,
                                 System.Array.IndexOf(AllDirections, direction), frame) != sprite))
                        {
                            report.missing.Add($"{requirement.root}/{name}");
                            continue;
                        }
                        report.checkedFrames++;
                        if (sprite.pivot.y <= 0f) report.defects.Add($"{name}: pivô sem apoio no chão");
                        if (sprite.texture != null && sprite.texture.filterMode != FilterMode.Point)
                            report.defects.Add($"{name}: filtro {sprite.texture.filterMode} em vez de Point");
                    }
            }
            report.Requirements = labels.ToArray();
            report.complete = report.missing.Count == 0 && report.defects.Count == 0;
            return report;
        }

        /// <summary>Full picture for one skin: approved body plus the candidate sheets.</summary>
        public static Report VerifyAll()
        {
            var list = new List<DarklightClipRequirement>(Cast());
            list.AddRange(Skins());
            return Verify(list);
        }
    }
}
