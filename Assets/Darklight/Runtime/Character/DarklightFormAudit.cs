using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Measures what the game can actually draw for each transformed form and weapon instead of
    /// trusting the folder listing: how many bearings resolve, how tall the whole figure renders and
    /// whether the ground pivot survived import. Report-only by design; the tests assert the
    /// approved contract. The Normal body is served by DarklightCharacterView, not by this bank,
    /// so it is deliberately out of scope here.
    /// </summary>
    public static class DarklightFormAudit
    {
        public static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        public static readonly Vector2[] Bearings =
        {
            Vector2.down, new Vector2(-1f, -1f), Vector2.left, new Vector2(-1f, 1f),
            Vector2.up, new Vector2(1f, 1f), Vector2.right, new Vector2(1f, -1f)
        };

        /// <summary>Only the forms the bank owns, with the real loadout indices.</summary>
        public static readonly (int Index, string Name)[] Forms = { (1, "RUPTURA"), (2, "ECLIPSE") };

        public static readonly (int Index, string Name)[] Weapons =
        {
            (0, "KATANA"), (DarklightRuinFistsProfile.WeaponIndex, "PUNHOS"), (3, "MOTO")
        };

        public sealed class Row
        {
            public string scope;
            public int resolved, missing, groundPivots;
            public float shortest, tallest;
            public readonly List<string> gaps = new();

            public override string ToString() =>
                $"{scope}: {resolved}/8 direções · altura {shortest:0.00}–{tallest:0.00} u · " +
                (missing == 0 ? "completo" : $"faltam {missing} ({string.Join(", ", gaps)})");
        }

        /// <summary>Walk set for every transformed form and weapon, resolved through the game's bank.</summary>
        public static List<Row> Walk()
        {
            var rows = new List<Row>();
            foreach (var form in Forms)
                foreach (var weapon in Weapons)
                {
                    var row = new Row { scope = $"{form.Name} · {weapon.Name}" };
                    var model = new CombatModel(new CombatLoadout { weapon = weapon.Index });
                    for (int direction = 0; direction < Directions.Length; direction++)
                    {
                        if (!DarklightFabiusFormsBank.TryResolveFormPose(form.Index, weapon.Index, direction,
                                model, Bearings[direction], out var sprite) || sprite == null)
                        {
                            row.missing++;
                            row.gaps.Add(Directions[direction]);
                            continue;
                        }
                        row.resolved++;
                        float height = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
                        if (row.tallest <= 0f) { row.shortest = row.tallest = height; }
                        else { row.shortest = Mathf.Min(row.shortest, height); row.tallest = Mathf.Max(row.tallest, height); }
                        if (sprite.pivot.y > 0f) row.groundPivots++;
                    }
                    rows.Add(row);
                }
            return rows;
        }
    }
}
