using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// Regression tests proving that Deus das Historias Normal and Ultimate Loki resolve their own
    /// light-attack art: texture origin, source file identity and per-direction atlas ownership.
    /// </summary>
    public sealed class DarklightStoriesLightIdentityTests
    {
        const int NormalForm = 0;
        const int UltimateLokiForm = 2;
        const string AtlasPrefix = "FabiusStoriesV3_";
        const string NormalLightAtlas = AtlasPrefix + "NormalLight_";
        const string NormalHeavyAtlas = AtlasPrefix + "NormalHeavy_";
        const string LokiLightAtlas = AtlasPrefix + "UltimateLoki_SwordLight_";
        const string LokiHeavyAtlas = AtlasPrefix + "UltimateLoki_TimeSeverance_";
        const float WindupTime = .05f;
        const float ActiveTime = .15f;
        const float RecoveryTime = .32f;
        static readonly string[] DirectionSuffixes = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly float[] PhaseTimes = { WindupTime, ActiveTime, RecoveryTime };
        readonly List<UnityEngine.Object> owned = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in owned) if (asset != null) UnityEngine.Object.DestroyImmediate(asset);
            owned.Clear();
        }

        AttackDefinition MakeAttack(StrikeKind kind, string displayName)
        {
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            attack.kind = kind;
            attack.displayName = displayName;
            attack.startup = .1f;
            attack.active = .1f;
            attack.recovery = .2f;
            owned.Add(attack);
            return attack;
        }

        static CombatModel ModelAtPhase(AttackDefinition attack, float stateTime)
        {
            var model = new CombatModel(new CombatLoadout { lights = new[] { attack } });
            model.TriggerAttack(attack, Vector2.down);
            model.Tick(stateTime, default);
            return model;
        }

        [Test]
        public void LightClockKeepsFirstContactAndSlowsOnlyFollowThrough()
        {
            var light = MakeAttack(StrikeKind.Light, "Leve1");
            var model = ModelAtPhase(light, .1f);
            Assert.That(model.ActiveThisTick, Is.True);
            Assert.That(model.StateTime, Is.EqualTo(.1f).Within(.0001f));
            model.Tick(.05f, default);
            Assert.That(model.StateTime, Is.EqualTo(.147f).Within(.0001f));
            Assert.That(ModelAtPhase(light,.15f).StateTime, Is.EqualTo(model.StateTime).Within(.0001f));
            Assert.That(ModelAtPhase(MakeAttack(StrikeKind.Heavy,"Pesado"),.15f).StateTime,
                Is.EqualTo(.15f).Within(.0001f));
            for (int d=0;d<8;d++)
            {
                Assert.That(DarklightStoriesBank.TryResolve(d,model,false,0,out var sprite,out var tip), Is.True);
                Assert.That(sprite.vertices.Length,Is.EqualTo(625));
                Assert.That(tip.HasValue, Is.True);
            }
        }

        [Test]
        public void BladeAnchorsUseOnlyContactFramesAndReflectAboutTheCellCentre()
        {
            var light=MakeAttack(StrikeKind.Light,"Leve1");
            foreach (float t in new[]{.05f,.11f,.15f,.195f,.32f})
            {
                var model=ModelAtPhase(light,.01f);
                for (int step=1;step<Mathf.RoundToInt(t*200)-1;step++) model.Tick(.005f,default);
                var tips=new Vector2?[8];
                for(int d=0;d<8;d++)
                {
                    Assert.That(DarklightStoriesBank.TryResolve(d,model,false,0,out var sprite,out tips[d]),Is.True);
                    Assert.That(tips[d].HasValue,Is.EqualTo(model.ActiveThisTick));
                    if (!tips[d].HasValue) continue;
                    var pixel=tips[d].Value*sprite.pixelsPerUnit+sprite.pivot;
                    Assert.That(sprite.rect.size.x,Is.EqualTo(976));
                    Assert.That(pixel.x,Is.InRange(0f,975f));
                    Assert.That(pixel.y,Is.InRange(0f,975f));
                    if(d>4)
                    {
                        var opposite=tips[8-d].Value*sprite.pixelsPerUnit+sprite.pivot;
                        Assert.That(pixel.x+opposite.x,Is.EqualTo(975).Within(.01f));
                        Assert.That(pixel.y,Is.EqualTo(opposite.y).Within(.01f));
                    }
                }
            }
        }

        static string ExpectedNormalLightAtlas(int direction) => NormalLightAtlas + DirectionSuffixes[direction];
        static string TextureNameOf(Sprite sprite) => sprite != null && sprite.texture != null ? sprite.texture.name : "<null>";

        Sprite ResolveNormal(int direction, AttackDefinition attack, float stateTime)
        {
            var model = ModelAtPhase(attack, stateTime);
            Assert.That(DarklightStoriesBank.TryResolve(direction, model, false, 0, out var sprite, out _), Is.True,
                $"Normal did not resolve {attack.displayName} dir {DirectionSuffixes[direction]} t={stateTime}");
            return sprite;
        }

        Sprite ResolveLoki(int direction, AttackDefinition attack, float stateTime)
        {
            var model = ModelAtPhase(attack, stateTime);
            Assert.That(DarklightStoriesBank.TryResolveFormAction(UltimateLokiForm, direction, model, out var sprite, out _, 0), Is.True,
                $"Loki did not resolve {attack.displayName} dir {DirectionSuffixes[direction]} t={stateTime}");
            return sprite;
        }

        [Test]
        public void BankLoadsBothLibraries()
        {
            Assert.That(DarklightStoriesBank.Ready, Is.True);
            Assert.That(DarklightStoriesBank.HasFormPilot(UltimateLokiForm), Is.True);
        }

        [TestCase("Leve1")]
        [TestCase("Corte Reto")]
        public void NormalLightAttackUsesOnlyItsOwnAtlasInAllEightDirections(string displayName)
        {
            var attack = MakeAttack(StrikeKind.Light, displayName);
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
                foreach (float time in PhaseTimes)
                    Assert.That(TextureNameOf(ResolveNormal(direction, attack, time)),
                        Is.EqualTo(ExpectedNormalLightAtlas(direction)),
                        $"dir {DirectionSuffixes[direction]} t={time}");
        }

        [TestCase("Leve1")]
        [TestCase("Corte Reto")]
        public void UltimateLokiLightAttackUsesOnlyItsOwnSwordAtlasInAllEightDirections(string displayName)
        {
            var attack = MakeAttack(StrikeKind.Light, displayName);
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
                foreach (float time in PhaseTimes)
                    Assert.That(TextureNameOf(ResolveLoki(direction, attack, time)),
                        Is.EqualTo(LokiLightAtlas + DirectionSuffixes[direction]),
                        $"dir {DirectionSuffixes[direction]} t={time}");
        }

        [Test]
        public void NeitherFormEverResolvesTheOtherFormsLightSprite()
        {
            var attack = MakeAttack(StrikeKind.Light, "Leve1");
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
            {
                var normal = ResolveNormal(direction, attack, ActiveTime);
                var loki = ResolveLoki(direction, attack, ActiveTime);
                Assert.That(normal, Is.Not.SameAs(loki), "sprite instance shared across forms in dir " + DirectionSuffixes[direction]);
                Assert.That(normal.texture, Is.Not.SameAs(loki.texture));
                Assert.That(TextureNameOf(normal), Does.Not.Contain("UltimateLoki"));
                Assert.That(TextureNameOf(loki), Does.Not.Contain("Normal"));
            }
        }

        [Test]
        public void FormSwitchingBackAndForthKeepsEachFormOnItsOwnAtlas()
        {
            var attack = MakeAttack(StrikeKind.Light, "Leve1");
            for (int round = 0; round < 3; round++)
                for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
                {
                    Assert.That(TextureNameOf(ResolveNormal(direction, attack, ActiveTime)), Is.EqualTo(ExpectedNormalLightAtlas(direction)));
                    Assert.That(TextureNameOf(ResolveLoki(direction, attack, ActiveTime)), Is.EqualTo(LokiLightAtlas + DirectionSuffixes[direction]));
                }
        }

        [Test]
        public void LightAtlasSourceFilesAreDistinctAndLiveInTheExpectedAssets()
        {
            var attack = MakeAttack(StrikeKind.Light, "Leve1");
            using var sha = SHA256.Create();
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
            {
                string normalPath = AssetDatabase.GetAssetPath(ResolveNormal(direction, attack, ActiveTime).texture);
                string lokiPath = AssetDatabase.GetAssetPath(ResolveLoki(direction, attack, ActiveTime).texture);
                Assert.That(Path.GetFileNameWithoutExtension(normalPath), Is.EqualTo(ExpectedNormalLightAtlas(direction)));
                Assert.That(Path.GetFileNameWithoutExtension(lokiPath), Is.EqualTo(LokiLightAtlas + DirectionSuffixes[direction]));
                Assert.That(normalPath, Is.Not.EqualTo(lokiPath));
                string normalHash = System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(normalPath)));
                string lokiHash = System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(lokiPath)));
                Assert.That(normalHash, Is.Not.EqualTo(lokiHash), "identical file bytes in dir " + DirectionSuffixes[direction]);
            }
        }

        [Test]
        public void NormalChargedStaysOnNormalHeavyAndLokiHeavyStaysOnTimeSeverance()
        {
            var normalHeavy = MakeAttack(StrikeKind.Charged, "Carregado");
            var lokiHeavy = MakeAttack(StrikeKind.Heavy, "Pesado");
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
            {
                Assert.That(TextureNameOf(ResolveNormal(direction, normalHeavy, ActiveTime)), Is.EqualTo(NormalHeavyAtlas + DirectionSuffixes[direction]));
                Assert.That(TextureNameOf(ResolveLoki(direction, lokiHeavy, ActiveTime)), Is.EqualTo(LokiHeavyAtlas + DirectionSuffixes[direction]));
            }
        }

        [Test]
        public void NormalHeavyKindNamedPesadoResolvesTheHeavyAtlasNotTheLightClip()
        {
            var attack = MakeAttack(StrikeKind.Heavy, "Pesado");
            for (int direction = 0; direction < DirectionSuffixes.Length; direction++)
                Assert.That(TextureNameOf(ResolveNormal(direction, attack, ActiveTime)), Is.EqualTo(NormalHeavyAtlas + DirectionSuffixes[direction]));
        }

        const string FabiusStoriesFolder = "Darklight/Resources/Darklight/FabiusStories";
        const int AtlasCellSize = 976;
        const int SilhouetteGrid = 24;
        const byte OpaqueAlpha = 128;
        // Observed: authored-different light art scores about .52-.54; Loki-derived silhouettes score .987-.997.
        const float MaxAllowedSilhouetteCorrelation = .95f;

        [TestCase("S")] [TestCase("SW")] [TestCase("W")] [TestCase("NW")]
        [TestCase("N")] [TestCase("NE")] [TestCase("E")] [TestCase("SE")]
        public void NormalLightArtIsNotTheUltimateLokiSwordSilhouette(string suffix)
        {
            float average = AverageSilhouetteCorrelation(ExpectedNormalLightAtlas(Array.IndexOf(DirectionSuffixes, suffix)), LokiLightAtlas + suffix);
            TestContext.Out.WriteLine($"dir {suffix}: Normal light source vs SwordLight silhouette correlation = {average:F3}");
            Assert.That(average, Is.LessThan(MaxAllowedSilhouetteCorrelation),
                $"The Normal light source for {suffix} reproduces the {LokiLightAtlas}{suffix} poses (correlation {average:F3}).");
        }

        static float AverageSilhouetteCorrelation(string firstAtlas, string secondAtlas)
        {
            using var first = new AtlasPixels(firstAtlas);
            using var second = new AtlasPixels(secondAtlas);
            float total = 0;
            int cells = first.Columns * first.Rows;
            for (int cell = 0; cell < cells; cell++)
                total += Pearson(first.SilhouetteOf(cell), second.SilhouetteOf(cell));
            return total / cells;
        }

        static float Pearson(float[] left, float[] right)
        {
            float meanLeft = 0, meanRight = 0;
            for (int i = 0; i < left.Length; i++) { meanLeft += left[i]; meanRight += right[i]; }
            meanLeft /= left.Length; meanRight /= right.Length;
            float covariance = 0, varianceLeft = 0, varianceRight = 0;
            for (int i = 0; i < left.Length; i++)
            {
                covariance += (left[i] - meanLeft) * (right[i] - meanRight);
                varianceLeft += (left[i] - meanLeft) * (left[i] - meanLeft);
                varianceRight += (right[i] - meanRight) * (right[i] - meanRight);
            }
            return varianceLeft > 0 && varianceRight > 0 ? covariance / Mathf.Sqrt(varianceLeft * varianceRight) : 0;
        }

        /// <summary>Reads an atlas PNG straight from disk so the check is independent of import settings.</summary>
        sealed class AtlasPixels : IDisposable
        {
            readonly Texture2D texture;
            readonly Color32[] pixels;
            public int Columns { get; }
            public int Rows { get; }

            public AtlasPixels(string atlasName)
            {
                string path = Path.Combine(Application.dataPath, FabiusStoriesFolder, atlasName + ".png");
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(path)), Is.True, path);
                pixels = texture.GetPixels32();
                Columns = texture.width / AtlasCellSize;
                Rows = texture.height / AtlasCellSize;
            }

            /// <summary>Coverage grid of the opaque bounding box, so scale and offset do not hide a copied pose.</summary>
            public float[] SilhouetteOf(int cell)
            {
                int originX = cell % Columns * AtlasCellSize, originY = cell / Columns * AtlasCellSize;
                int minX = AtlasCellSize, minY = AtlasCellSize, maxX = -1, maxY = -1;
                for (int y = 0; y < AtlasCellSize; y++)
                    for (int x = 0; x < AtlasCellSize; x++)
                        if (pixels[(originY + y) * texture.width + originX + x].a > OpaqueAlpha)
                        { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
                var grid = new float[SilhouetteGrid * SilhouetteGrid];
                if (maxX < 0) return grid;
                int width = maxX - minX + 1, height = maxY - minY + 1;
                var samples = new int[grid.Length];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int slot = y * SilhouetteGrid / height * SilhouetteGrid + x * SilhouetteGrid / width;
                        samples[slot]++;
                        if (pixels[(originY + minY + y) * texture.width + originX + minX + x].a > OpaqueAlpha) grid[slot]++;
                    }
                for (int i = 0; i < grid.Length; i++) grid[i] = samples[i] > 0 ? grid[i] / samples[i] : 0;
                return grid;
            }

            public void Dispose() => UnityEngine.Object.DestroyImmediate(texture);
        }    }
}
