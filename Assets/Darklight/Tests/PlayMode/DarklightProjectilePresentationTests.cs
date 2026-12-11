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
                DarklightProjectilePresentation.Configure(renderer, Vector2.up, true);
                Assert.That(projectile.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(4));
            }
            finally { Object.Destroy(projectile); }
            yield return null;
        }
    }
}
