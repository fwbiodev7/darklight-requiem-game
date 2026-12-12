using Darklight;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// Fabius review by evidence: every transformed form and weapon the bank owns must resolve a
    /// whole figure with its ground pivot intact, and the katana keeps the full turnaround.
    /// </summary>
    public sealed class DarklightFormWireTests
    {
        [SetUp]
        public void ClearBank() => DarklightFabiusFormsBank.ClearCache();

        [Test]
        public void EveryAuthoredFormKeepsItsGroundPivot()
        {
            Assert.That(DarklightFabiusFormsBank.Ready, Is.True, "The approved form bank must load.");
            var rows = DarklightFormAudit.Walk();
            var report = string.Join("\n", rows.ConvertAll(row => row.ToString()));
            foreach (var row in rows)
            {
                if (row.resolved == 0) continue; // combinations the bank never authored are reported, not failed
                Assert.That(row.groundPivots, Is.EqualTo(row.resolved),
                    $"{row.scope} has frames without a ground pivot.\n{report}");
                Assert.That(row.tallest / row.shortest, Is.LessThan(1.6f),
                    $"{row.scope} changes figure height far beyond the approved band.\n{report}");
            }
        }

        [Test]
        public void KatanaKeepsAllEightBearingsInEveryTransformedForm()
        {
            var rows = DarklightFormAudit.Walk();
            foreach (var form in DarklightFormAudit.Forms)
            {
                string scope = $"{form.Name} · KATANA";
                var row = rows.Find(candidate => candidate.scope == scope);
                Assert.That(row, Is.Not.Null, scope);
                Assert.That(row.resolved, Is.EqualTo(8), $"{scope} must cover the full turnaround: {row}");
            }
        }

        [Test]
        public void TheAuditCoversEveryTransformedFormAndWeaponOnce()
        {
            var rows = DarklightFormAudit.Walk();
            Assert.That(rows.Count, Is.EqualTo(DarklightFormAudit.Forms.Length * DarklightFormAudit.Weapons.Length));
            var scopes = new System.Collections.Generic.HashSet<string>();
            foreach (var row in rows) Assert.That(scopes.Add(row.scope), Is.True, "Duplicate scope: " + row.scope);
            foreach (var form in DarklightFormAudit.Forms)
                foreach (var weapon in DarklightFormAudit.Weapons)
                    Assert.That(scopes.Contains($"{form.Name} · {weapon.Name}"), Is.True,
                        $"{form.Name} · {weapon.Name} was never measured.");
        }
    }
}
