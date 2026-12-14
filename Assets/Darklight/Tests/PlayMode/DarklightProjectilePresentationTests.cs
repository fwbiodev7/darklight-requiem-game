using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightProjectilePresentationTests
    {
        [UnityTest]
        public IEnumerator FirstPooledProjectileCanBeConfiguredAndReused()
        {
            var projectile = new GameObject("ProjectilePresentationFixture");
            try
            {
                projectile.SetActive(false);
                var renderer = projectile.AddComponent<SpriteRenderer>();
                DarklightProjectilePresentation.Configure(renderer, Vector2.right, false);
                projectile.SetActive(true);
                yield return null;
                Assert.That(projectile.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(4));
                DarklightProjectilePresentation.Clear(renderer);
                foreach (Transform echo in projectile.transform)
                    Assert.That(echo.GetComponent<SpriteRenderer>().enabled, Is.False);
                DarklightProjectilePresentation.Configure(renderer, Vector2.up, true, DarklightProjectileStyle.Arrow);
                Assert.That(projectile.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(4));
                var view = projectile.GetComponent<DarklightProjectilePresentation>();
                Assert.That(view.LightColor, Is.EqualTo(DarklightProjectilePresentation.TrailTint(DarklightProjectileStyle.Arrow)));
                DarklightProjectilePresentation.Clear(renderer);
                DarklightProjectilePresentation.Configure(renderer, Vector2.left, false, DarklightProjectileStyle.Veil);
                Assert.That(view.IsLadyBullet, Is.False);
                Assert.That(view.LightColor, Is.EqualTo(DarklightProjectilePresentation.TrailTint(DarklightProjectileStyle.Veil)));
            }
            finally { Object.Destroy(projectile); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DistinctPixelArtSpritesAreAssignedPerProjectileFamily()
        {
            var arrow = DarklightCombatFX.LadyArrowSprite();
            var sylvie = DarklightCombatFX.SylvieArrowSprite();
            var bullet = DarklightCombatFX.LadyBulletSprite();
            var veil = DarklightCombatFX.VeilBoltSprite();
            var spectral = DarklightCombatFX.SpectralShardSprite();

            Assert.That(arrow, Is.Not.Null);
            Assert.That(sylvie, Is.Not.Null);
            Assert.That(bullet, Is.Not.Null);
            Assert.That(veil, Is.Not.Null);
            Assert.That(spectral, Is.Not.Null);

            Assert.That(arrow, Is.Not.EqualTo(bullet));
            Assert.That(arrow, Is.Not.EqualTo(sylvie));
            Assert.That(veil, Is.Not.EqualTo(spectral));
            Assert.That(veil, Is.Not.EqualTo(bullet));
            Assert.That(arrow.rect.width, Is.GreaterThan(bullet.rect.width));
            yield return null;
        }
    }
}
