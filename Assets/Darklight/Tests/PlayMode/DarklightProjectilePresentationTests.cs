using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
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

        [UnityTest]
        public IEnumerator CaptureAllFiveProjectileFamiliesInGame()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { 0 });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
            yield return null;

            Vector2 basePos = game.Map.Spawn + Vector2.up * 1.2f;
            lab.WorldCamera.transform.position = new Vector3(basePos.x, basePos.y, -10f);
            var styles = new[]
            {
                DarklightProjectileStyle.Arrow,
                DarklightProjectileStyle.SylvieArrow,
                DarklightProjectileStyle.Bullet,
                DarklightProjectileStyle.Veil,
                DarklightProjectileStyle.Spectral
            };
            for (int i = 0; i < styles.Length; i++)
            {
                Vector3 pos = basePos + new Vector2(-1.4f, (2 - i) * .65f);
                DarklightProjectile.Spawn(game, pos, Vector2.right, 1f, 0.01f, styles[i], fromAlly: i < 2);
            }
            yield return null;
            var cam = lab.WorldCamera;
            var rt = new RenderTexture(1280, 720, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            shot.Apply();
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            string outDir = Path.Combine(Application.dataPath, "..", "outputs", "projectiles-preview");
            Directory.CreateDirectory(outDir);
            File.WriteAllBytes(Path.Combine(outDir, "projectiles-ingame.png"), shot.EncodeToPNG());
            Object.Destroy(shot);
            rt.Release();
            Object.Destroy(rt);
            DarklightProjectile.ClearPool();
            DarklightTestCleanup.ResetCampaignAndStorage();
        }
    }
}
