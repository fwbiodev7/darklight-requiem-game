using UnityEngine;

namespace Darklight
{
    public enum DarklightMaterialClass
    {
        Stone = 0,
        Metal = 1,
        Cloth = 2,
        Wood = 3,
        Skin = 4,
        Foliage = 5,
        Magic = 6
    }

    /// <summary>
    /// Individual visual, atmospheric, wind, climate, water, and material identity
    /// for each of the 10 approved maps in Gothic Eclipse HD Rendering 2.0.
    /// Zero allocations after initialization.
    /// </summary>
    public sealed class DarklightGothicEclipseProfile
    {
        public readonly int Chapter;
        public readonly string RegionName;
        public readonly Color FarMist;
        public readonly Color MidMist;
        public readonly Color NearMist;
        public readonly Color UpperGlow;
        public readonly Color EdgeAO;
        public readonly Color ShaftColor;
        public readonly Color BounceColor;
        public readonly Color ReflectionTint;
        public readonly Color WaterTint;
        public readonly Color FoamTint;
        public readonly Vector2 WindDirection;
        public readonly float WindSpeed;
        public readonly float GustStrength;
        public readonly float ShaftAngle;
        public readonly float ShaftAlpha;
        public readonly float ReflectionIntensity;
        public readonly float Wetness;
        public readonly float RainAmount;
        public readonly float Roughness;
        public readonly float SpecularStrength;
        public readonly float RimStrength;
        public readonly float ShadowIntensity;
        public readonly float Parallax;
        public readonly float BandSteps;
        public readonly bool HasWater;
        public readonly float[] TierHeights;

        public DarklightGothicEclipseProfile(
            int chapter, string regionName,
            Color farMist, Color midMist, Color nearMist, Color upperGlow, Color edgeAO,
            Color shaftColor, Color bounceColor, Color reflectionTint, Color waterTint, Color foamTint,
            Vector2 windDirection, float windSpeed, float gustStrength,
            float shaftAngle, float shaftAlpha, float reflectionIntensity,
            float wetness, float rainAmount, float roughness, float specularStrength, float rimStrength,
            float shadowIntensity, float parallax, float bandSteps, bool hasWater, float[] tierHeights)
        {
            Chapter = chapter;
            RegionName = regionName;
            FarMist = farMist;
            MidMist = midMist;
            NearMist = nearMist;
            UpperGlow = upperGlow;
            EdgeAO = edgeAO;
            ShaftColor = shaftColor;
            BounceColor = bounceColor;
            ReflectionTint = reflectionTint;
            WaterTint = waterTint;
            FoamTint = foamTint;
            WindDirection = windDirection.sqrMagnitude > 0.001f ? windDirection.normalized : Vector2.right;
            WindSpeed = windSpeed;
            GustStrength = gustStrength;
            ShaftAngle = shaftAngle;
            ShaftAlpha = shaftAlpha;
            ReflectionIntensity = reflectionIntensity;
            Wetness = wetness;
            RainAmount = rainAmount;
            Roughness = roughness;
            SpecularStrength = specularStrength;
            RimStrength = rimStrength;
            ShadowIntensity = shadowIntensity;
            Parallax = parallax;
            BandSteps = bandSteps;
            HasWater = hasWater;
            TierHeights = tierHeights;
        }
    }

    public static class DarklightGothicEclipseProfiles
    {
        static readonly DarklightGothicEclipseProfile[] Profiles =
        {
            // 01 Rua das Cinzas — Noite chuvosa, asfalto/pedra molhada, luar frio e reflexos âmbar.
            new(0, "Rua das Cinzas",
                new(.14f,.18f,.26f,.16f), new(.12f,.15f,.23f,.14f), new(.10f,.13f,.20f,.20f),
                new(.46f,.35f,.24f,.105f), new(.02f,.02f,.05f,.18f),
                new(.64f,.78f,1.00f,.085f), new(.22f,.28f,.42f,.075f), new(.92f,.60f,.30f,.095f),
                new(.12f,.20f,.32f,.24f), new(.64f,.76f,.92f,.42f),
                new Vector2(0.95f, -0.20f), 1.35f, 0.55f, 0.34f, 0.085f, 0.90f,
                0.92f, 1.00f, 0.34f, 0.62f, 0.36f, 0.72f, 0.68f, 5f, true, new[] { .26f, .66f }),

            // 02 Distrito do Vinil — Neblina índigo urbana, reflexos de sinal ciano/aço no pavimento úmido.
            new(1, "Distrito do Vinil",
                new(.14f,.11f,.26f,.17f), new(.16f,.10f,.24f,.15f), new(.10f,.07f,.20f,.21f),
                new(.34f,.30f,.48f,.10f), new(.02f,.01f,.05f,.17f),
                new(.44f,.78f,.88f,.070f), new(.24f,.38f,.58f,.070f), new(.52f,.66f,.80f,.090f),
                new(.16f,.10f,.28f,.22f), new(.86f,.52f,.82f,.38f),
                new Vector2(0.85f, 0.10f), 0.75f, 0.35f, 0.22f, 0.075f, 0.85f,
                0.76f, 0.35f, 0.42f, 0.58f, 0.38f, 0.68f, 0.66f, 5f, true, new[] { .32f, .68f }),

            // 03 Catedral do Sangue — Incenso carmesim, vitrais quentes, mármore escuro polido.
            new(2, "Catedral do Sangue",
                new(.22f,.07f,.12f,.16f), new(.18f,.06f,.10f,.14f), new(.14f,.05f,.09f,.19f),
                new(.58f,.20f,.18f,.13f), new(.03f,.01f,.02f,.20f),
                new(.94f,.32f,.36f,.095f), new(.42f,.12f,.14f,.075f), new(.86f,.28f,.34f,.085f),
                new(.24f,.05f,.09f,.18f), new(.88f,.38f,.44f,.30f),
                new Vector2(0.30f, -0.15f), 0.32f, 0.18f, 0.42f, 0.095f, 0.55f,
                0.28f, 0.00f, 0.56f, 0.48f, 0.34f, 0.82f, 0.72f, 6f, false, new[] { .30f, .66f }),

            // 04 Laboratório Eclipse — Vapor metálico frio, luz verde-ciano artificial, piso técnico reflexivo.
            new(3, "Laboratório Eclipse",
                new(.09f,.16f,.24f,.15f), new(.08f,.14f,.21f,.13f), new(.07f,.11f,.17f,.18f),
                new(.16f,.56f,.58f,.105f), new(.02f,.03f,.05f,.18f),
                new(.32f,.90f,.84f,.075f), new(.14f,.38f,.48f,.080f), new(.40f,.88f,.98f,.090f),
                new(.08f,.24f,.30f,.20f), new(.56f,.94f,.98f,.36f),
                new Vector2(-0.60f, 0.05f), 0.45f, 0.22f, -0.26f, 0.080f, 0.75f,
                0.36f, 0.00f, 0.28f, 0.68f, 0.40f, 0.66f, 0.58f, 6f, false, new[] { .35f, .68f }),

            // 05 Jardim dos Ecos — Dia encoberto, neblina violeta-musgo, brisa viva e folhagem em movimento.
            new(4, "Jardim dos Ecos",
                new(.18f,.14f,.24f,.18f), new(.15f,.16f,.22f,.15f), new(.11f,.12f,.19f,.20f),
                new(.40f,.38f,.32f,.11f), new(.02f,.02f,.04f,.20f),
                new(.84f,.90f,.98f,.090f), new(.26f,.36f,.28f,.080f), new(.64f,.80f,.72f,.075f),
                new(.10f,.24f,.28f,.26f), new(.72f,.88f,.84f,.44f),
                new Vector2(1.00f, 0.18f), 1.45f, 0.68f, 0.28f, 0.090f, 0.62f,
                0.42f, 0.05f, 0.62f, 0.34f, 0.30f, 0.64f, 0.88f, 5f, true, new[] { .24f, .50f, .74f }),

            // 06 Observatório Véspera — Crepúsculo astral, azul-lavanda profundo, partículas estelares.
            new(5, "Observatório Véspera",
                new(.10f,.14f,.28f,.20f), new(.12f,.14f,.28f,.16f), new(.08f,.10f,.22f,.24f),
                new(.34f,.40f,.68f,.13f), new(.02f,.02f,.06f,.22f),
                new(.74f,.70f,.96f,.085f), new(.22f,.30f,.54f,.085f), new(.56f,.72f,1.00f,.095f),
                new(.08f,.14f,.34f,.22f), new(.68f,.82f,1.00f,.40f),
                new Vector2(-0.88f, 0.22f), 1.15f, 0.50f, -0.35f, 0.095f, 0.80f,
                0.48f, 0.18f, 0.40f, 0.54f, 0.38f, 0.74f, 0.96f, 5f, true, new[] { .22f, .48f, .76f }),

            // 07 Cripta dos Primeiros — Névoa úmida de ardósia, tochas âmbar, pedra antiga esculpida.
            new(6, "Cripta dos Primeiros",
                new(.12f,.14f,.18f,.17f), new(.10f,.12f,.16f,.15f), new(.08f,.10f,.14f,.21f),
                new(.46f,.34f,.20f,.11f), new(.02f,.01f,.03f,.22f),
                new(.82f,.56f,.30f,.075f), new(.18f,.32f,.28f,.070f), new(.74f,.58f,.38f,.080f),
                new(.08f,.18f,.18f,.24f), new(.52f,.72f,.68f,.34f),
                new Vector2(0.45f, -0.10f), 0.38f, 0.20f, 0.38f, 0.075f, 0.58f,
                0.56f, 0.00f, 0.68f, 0.40f, 0.32f, 0.84f, 0.76f, 6f, true, new[] { .28f, .58f }),

            // 08 Véspera sob Eclipse — Carro-chefe HD-2D: abismo violeta, eclipse carmesim, obsidiana reflexiva.
            new(7, "Véspera sob Eclipse",
                new(.24f,.11f,.34f,.24f), new(.20f,.09f,.30f,.18f), new(.14f,.06f,.22f,.28f),
                new(.68f,.16f,.14f,.145f), new(.03f,.01f,.06f,.23f),
                new(.86f,.34f,.50f,.105f), new(.36f,.16f,.44f,.090f), new(.72f,.54f,.92f,.095f),
                new(.18f,.08f,.30f,.24f), new(.78f,.58f,.92f,.40f),
                new Vector2(0.90f, 0.25f), 1.05f, 0.48f, 0.32f, 0.105f, 0.88f,
                0.64f, 0.00f, 0.36f, 0.64f, 0.42f, 0.78f, 1.02f, 5f, true, new[] { .18f, .44f, .72f }),

            // 09 Véu Profundo — Frio sobrenatural, abismo púrpura, cristais etéreos e ventos fortes.
            new(8, "Véu Profundo",
                new(.22f,.10f,.38f,.24f), new(.18f,.09f,.34f,.18f), new(.12f,.06f,.26f,.28f),
                new(.36f,.26f,.66f,.15f), new(.03f,.01f,.06f,.24f),
                new(.60f,.70f,1.00f,.095f), new(.28f,.18f,.58f,.090f), new(.62f,.72f,1.00f,.100f),
                new(.14f,.16f,.38f,.24f), new(.72f,.82f,1.00f,.44f),
                new Vector2(-0.95f, -0.18f), 1.65f, 0.72f, -0.30f, 0.095f, 0.78f,
                0.44f, 0.00f, 0.38f, 0.60f, 0.44f, 0.80f, 1.08f, 5f, false, new[] { .20f, .46f, .74f }),

            // 10 Coração do Eclipse — Abismo carmesim, corona ardente, energia ritual máxima.
            new(9, "Coração do Eclipse",
                new(.28f,.07f,.16f,.24f), new(.24f,.06f,.14f,.19f), new(.18f,.04f,.12f,.28f),
                new(.72f,.16f,.24f,.16f), new(.04f,.01f,.03f,.24f),
                new(1.00f,.28f,.44f,.110f), new(.46f,.12f,.22f,.095f), new(.96f,.32f,.52f,.105f),
                new(.28f,.06f,.14f,.24f), new(1.00f,.52f,.62f,.42f),
                new Vector2(0.75f, 0.35f), 1.25f, 0.60f, 0.25f, 0.110f, 0.86f,
                0.52f, 0.00f, 0.32f, 0.66f, 0.44f, 0.86f, 1.12f, 5f, true, new[] { .20f, .48f, .75f })
        };

        public static int Count => Profiles.Length;

        public static DarklightGothicEclipseProfile ForChapter(int chapter) =>
            Profiles[Mathf.Clamp(chapter, 0, Profiles.Length - 1)];

        /// <summary>
        /// Lightweight name-based material classification so props, foliage, weapons,
        /// and architecture receive tailored specular/roughness/wind properties without
        /// overwriting any existing art assets.
        /// </summary>
        public static DarklightMaterialClass ClassifyMaterial(string name)
        {
            if (string.IsNullOrEmpty(name)) return DarklightMaterialClass.Stone;
            if (name.Contains("Katana") || name.Contains("Espada") || name.Contains("Blade") ||
                name.Contains("Metal") || name.Contains("Iron") || name.Contains("Astrolabio") ||
                name.Contains("Telescopio") || name.Contains("Steel"))
                return DarklightMaterialClass.Metal;
            if (name.Contains("Cristal") || name.Contains("Portal") || name.Contains("Sigilo") ||
                name.Contains("Rune") || name.Contains("Runa") || name.Contains("Magic") ||
                name.Contains("Aura") || name.Contains("Eclipse"))
                return DarklightMaterialClass.Magic;
            if (name.Contains("Arvore") || name.Contains("Tree") || name.Contains("Leaf") ||
                name.Contains("Folha") || name.Contains("Grama") || name.Contains("Grass") ||
                name.Contains("Jardim") || name.Contains("Vinha") || name.Contains("Copa"))
                return DarklightMaterialClass.Foliage;
            if (name.Contains("Bandeira") || name.Contains("Banner") || name.Contains("Tenda") ||
                name.Contains("Cloth") || name.Contains("Capa") || name.Contains("Manto"))
                return DarklightMaterialClass.Cloth;
            if (name.Contains("Mesa") || name.Contains("Wood") || name.Contains("Madeira") ||
                name.Contains("Porta") || name.Contains("Banca"))
                return DarklightMaterialClass.Wood;
            if (name.Contains("Fabio") || name.Contains("Lyra") || name.Contains("Icaro") ||
                name.Contains("Kael") || name.Contains("Lady") || name.Contains("Enemy"))
                return DarklightMaterialClass.Skin;
            return DarklightMaterialClass.Stone;
        }
    }
}
