using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// Data-level collision contract for every region: the authored walkable rings must be usable
    /// polygons and every landmark the campaign teleports to must sit inside the map bounds.
    /// Runs without a scene, so a broken chapter is caught before it is ever loaded.
    /// </summary>
    public sealed class DarklightMapCollisionDataTests
    {
        const int Chapters = 10;

        [Test]
        public void EveryRegionDefinesUsableCollisionRings([NUnit.Framework.Range(0, Chapters - 1)] int chapter)
        {
            var map = DarklightMapDefinition.ForChapter(chapter);
            Assert.That(map, Is.Not.Null, $"Chapter {chapter} has no map.");
            Assert.That(map.Art, Is.Not.Null, $"Chapter {chapter} has no art.");
            Assert.That(map.Art.pixelsPerUnit, Is.GreaterThan(0f), $"Chapter {chapter} has no pixels per unit.");
            Assert.That(map.Bounds.width, Is.GreaterThan(0f), $"Chapter {chapter} has empty bounds.");
            Assert.That(map.Bounds.height, Is.GreaterThan(0f), $"Chapter {chapter} has empty bounds.");

            Assert.That(map.Art.walk, Is.Not.Null.And.Not.Empty,
                $"Chapter {chapter} has no walkable ring: nothing can be crossed.");
            for (int ring = 0; ring < map.Art.walk.Length; ring++)
            {
                var points = map.Art.walk[ring].points;
                Assert.That(points, Is.Not.Null, $"Chapter {chapter}, walk ring {ring} has no points.");
                Assert.That(points.Length, Is.GreaterThanOrEqualTo(3),
                    $"Chapter {chapter}, walk ring {ring} is not a polygon.");
                foreach (var point in points)
                    Assert.That(float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.x) || float.IsInfinity(point.y),
                        Is.False, $"Chapter {chapter}, walk ring {ring} has a non-finite point.");
            }
            foreach (var obstacle in map.Art.blocked ?? System.Array.Empty<DarklightMapShape>())
            {
                Assert.That(obstacle.points, Is.Not.Null, $"Chapter {chapter} has an obstacle without points.");
                Assert.That(obstacle.points.Length, Is.GreaterThanOrEqualTo(3),
                    $"Chapter {chapter} has an obstacle that is not a closed polygon.");
            }
        }

        [Test]
        public void EveryLandmarkSitsInsideItsOwnRegion([NUnit.Framework.Range(0, Chapters - 1)] int chapter)
        {
            var map = DarklightMapDefinition.ForChapter(chapter);
            var bounds = map.Bounds;
            Vector2[] landmarks =
            {
                map.Spawn, map.Ally, map.Relic, map.Portal
            };
            string[] names = { "spawn", "ally", "relic", "portal" };
            for (int index = 0; index < landmarks.Length; index++)
            {
                var point = landmarks[index];
                Assert.That(bounds.Contains(point), Is.True,
                    $"Chapter {chapter}: {names[index]} {point} is outside bounds {bounds}.");
            }
            Assert.That(map.Checkpoints, Is.Not.Null.And.Not.Empty, $"Chapter {chapter} has no checkpoints.");
            foreach (var checkpoint in map.Checkpoints)
                Assert.That(bounds.Contains(checkpoint), Is.True,
                    $"Chapter {chapter}: checkpoint {checkpoint} is outside bounds {bounds}.");
            Assert.That(map.Arenas, Is.Not.Null.And.Not.Empty, $"Chapter {chapter} has no arenas.");
            for (int arena = 0; arena < map.Arenas.Length; arena++)
            {
                Assert.That(bounds.Contains(map.Arenas[arena]), Is.True,
                    $"Chapter {chapter}: arena {arena} is outside bounds {bounds}.");
                Assert.That(map.InArena(arena, map.Arenas[arena]), Is.True,
                    $"Chapter {chapter}: arena {arena} does not contain its own centre.");
            }
        }

        [Test]
        public void SpawnIsNeverAuthoredOverAnObstacle([NUnit.Framework.Range(0, Chapters - 1)] int chapter)
        {
            var map = DarklightMapDefinition.ForChapter(chapter);
            // One cell of tolerance: SafeSpawn nudges to the nearest free cell. A covered spawn
            // would have to be pushed much further than that, and the PlayMode audit checks
            // the real colliders on top of this authored-data check.
            float shift = Vector2.Distance(map.SafeSpawn(map.Spawn, .28f), map.Spawn);
            Assert.That(shift, Is.LessThanOrEqualTo(map.CellSize),
                $"Chapter {chapter}: the spawn had to move {shift:0.00} m, so an obstacle covers it.");
        }
    }
}
