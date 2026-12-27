using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Darklight
{
    internal sealed class DarklightRegionalOrnaments : IDisposable
    {
        const int Width = 32;
        const int Height = 40;

        readonly struct Mount
        {
            public readonly int X, Y, Foot;
            public readonly float Scale;

            public Mount(int x, int y, int foot, float scale = 1f)
            {
                X = x;
                Y = y;
                Foot = foot;
                Scale = scale;
            }
        }

        sealed class Design
        {
            public readonly string Name;
            public readonly uint[] Palette;
            public readonly Mount[] Mounts;

            public Design(string name, uint[] palette, params Mount[] mounts)
            {
                Name = name;
                Palette = palette;
                Mounts = mounts;
            }
        }

        // Centers and base sorting points in MapData pixels. Mounts on a rebuilt
        // foreground use the supporting structure's foot before adding one layer.
        static readonly Design[] Regions =
        {
            null,
            new("Rosetas de vinil", new uint[] { 0x141622, 0x302835, 0x65545e, 0x988185, 0x346573, 0x75b2af },
                new Mount(670, 908, 928), new Mount(865, 907, 927)),
            new("Relicários da nave", new uint[] { 0x241419, 0x4b2b30, 0x88604f, 0xc29971, 0x753344, 0xcc5a56 },
                new Mount(655, 918, 938), new Mount(883, 918, 938)),
            new("Coletores da grade", new uint[] { 0x141b23, 0x303941, 0x645851, 0xa48465, 0x3c6c74, 0x7eb5a8 },
                new Mount(752, 876, 896), new Mount(846, 876, 896)),
            new("Mísulas florais", new uint[] { 0x182019, 0x323c31, 0x675e57, 0x9a8c73, 0x744857, 0xb57988 },
                new Mount(449, 892, 929), new Mount(619, 891, 931)),
            new("Astrolábios de Vespera", new uint[] { 0x191e27, 0x383037, 0x7c604c, 0xcaa371, 0x656d83, 0xacb5be },
                new Mount(735, 932, 952), new Mount(803, 932, 952)),
            new("Epitáfios dos Primeiros", new uint[] { 0x181922, 0x32363e, 0x5b626a, 0x868a85, 0x716956, 0xada582 },
                new Mount(644, 965, 985), new Mount(811, 965, 985)),
            new("Escudos da muralha partida", new uint[] { 0x211820, 0x412830, 0x80504f, 0xb77963, 0x87394b, 0xd16758 },
                new Mount(728, 949, 969), new Mount(868, 949, 969)),
            new("Contrafortes de ametista", new uint[] { 0x18152a, 0x34294f, 0x655180, 0x9d81b5, 0x7650a5, 0xb88fdf },
                new Mount(464, 836, 875), new Mount(239, 841, 878, .75f), new Mount(301, 841, 878, .75f)),
            new("Engastes do Coração", new uint[] { 0x231421, 0x452637, 0x845263, 0xc0848a, 0x93294d, 0xd95a77 },
                new Mount(708, 913, 933), new Mount(855, 913, 933)),
        };

        readonly Transform parent;
        readonly Shader shader;
        GameObject root;
        Material material;
        Texture2D texture;
        Sprite sprite;
        DarklightMapArt currentArt;
        Transform currentScenery;
        int currentIndex = -1;
        readonly SpriteRenderer[] micro = new SpriteRenderer[2];
        float microClock;
        int microFrame = -1;
        string microKey;

        public DarklightRegionalOrnaments(Transform parent, Shader shader)
        {
            this.parent = parent;
            this.shader = shader;
        }

        public void Configure(int index, DarklightMapArt art, Transform scenery)
        {
            if (root != null && currentIndex == index && currentArt == art && currentScenery == scenery)
                return;

            Dispose();
            if (index < 0 || index >= Regions.Length || art == null || art.pixelsPerUnit <= 0
                || scenery == null || parent == null || shader == null)
                return;

            currentIndex = index;
            currentArt = art;
            currentScenery = scenery;
            Design design = Regions[index];
            microKey = "region065-" + (index + 1).ToString("00");
            if (index == 0)
            {
                root = new GameObject("CinzasLocalizadas065");
                root.transform.SetParent(scenery, false);
                BuildMicro(art, scenery, null);
                return;
            }
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = design.Name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(Paint(index, design.Palette));
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height),
                new Vector2(.5f, .5f), art.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            material = new Material(shader) { name = design.Name, mainTexture = texture, hideFlags = HideFlags.DontSave };

            root = new GameObject(design.Name);
            root.transform.SetParent(scenery, false);
            foreach (Mount mount in design.Mounts)
            {
                var renderer = new GameObject(design.Name).AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(root.transform, false);
                renderer.transform.localPosition = art.World(new Vector2(mount.X, mount.Y));
                renderer.transform.localScale = Vector3.one * mount.Scale;
                renderer.sprite = sprite;
                renderer.sharedMaterial = material;
                float footY = scenery.TransformPoint(art.World(new Vector2(mount.X, mount.Foot))).y;
                renderer.sortingOrder = DarklightSorting.OrderForY(footY) + 1;
            }
            BuildMicro(art, scenery, design);
        }

        void BuildMicro(DarklightMapArt art, Transform scenery, Design design)
        {
            for (int i = 0; i < micro.Length; i++)
            {
                var r = new GameObject("MicroAmbiente065_" + i).AddComponent<SpriteRenderer>();
                r.transform.SetParent(root.transform, false);
                // Reuse the ornament's support; the pilot uses its existing entry area (fallback to spawn if areas absent).
                Vector2 anchor = art.areas != null && art.areas.Length > 0 && art.areas[0] != null
                    ? art.areas[0].point
                    : art.spawn;
                Vector2 point = design != null && design.Mounts != null && i < design.Mounts.Length
                    ? new Vector2(design.Mounts[i].X, design.Mounts[i].Y - 16)
                    : anchor + new Vector2(i == 0 ? -76 : 76, -24);
                r.transform.localPosition = art.World(point);
                r.transform.localScale = Vector3.one * .85f;
                r.sortingOrder = DarklightSorting.OrderForY(scenery.TransformPoint(r.transform.localPosition).y) + 2;
                r.enabled = false;
                micro[i] = r;
            }
        }

        public void AnimateMicro(float dt, bool enabled, float strength, bool reduced)
        {
            if (root == null) return;
            if (enabled) microClock += Mathf.Clamp(dt, 0, .05f);
            int frame = reduced ? 0 : Mathf.FloorToInt(microClock * 6f) % 12;
            bool changed = frame != microFrame;
            microFrame = frame;
            for (int i = 0; i < micro.Length; i++)
            {
                var r = micro[i];
                if (r == null) continue;
                if (changed) r.sprite = DarklightPixelFXBank.Frame065(microKey, (frame + i * 5) % 12);
                r.enabled = enabled && r.sprite != null && strength > 0;
                r.color = new Color(1, 1, 1, .48f * Mathf.Clamp01(strength));
            }
        }

        public void Dispose()
        {
            if (root != null)
            {
                root.SetActive(false);
                Release(root);
            }
            Release(sprite);
            Release(texture);
            Release(material);
            root = null;
            sprite = null;
            texture = null;
            material = null;
            currentArt = null;
            currentScenery = null;
            currentIndex = -1;
            microFrame = -1;
            microClock = 0;
            for (int i = 0; i < micro.Length; i++) micro[i] = null;
        }

        static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }

        // Semantic tones: crevice, body, bevel, edge light, inlay, inlay highlight.
        static Color32[] Paint(int index, uint[] palette)
        {
            var p = new PixelPanel(palette);
            switch (index)
            {
                case 1:
                    // Iron grille, lathed disk and asymmetric copper signal trails.
                    p.Plate(6, 2, 20, 35);
                    p.Oval(16, 15, 9, 9, 0);
                    p.Oval(16, 15, 7, 7, 2);
                    p.Oval(16, 15, 5, 5, 1);
                    p.Oval(16, 15, 3, 3, 4);
                    p.Dot(15, 14, 5);
                    p.Line(9, 11, 13, 7, 3);
                    p.Line(12, 22, 12, 28, 2);
                    p.Line(12, 28, 19, 28, 4);
                    p.Line(19, 28, 19, 33, 4);
                    p.Line(16, 23, 16, 26, 4);
                    p.Line(16, 26, 21, 26, 4);
                    p.Dot(19, 33, 5);
                    p.Dot(21, 26, 5);
                    // Staggered equalizer marks distinguish urban vinyl from heraldry.
                    for (int bar = 0; bar < 4; bar++)
                        p.Box(8 + bar * 4, 35 - bar % 3, 2, 1 + bar % 3, 4);
                    break;
                case 2:
                    // Pointed shrine with a red glass lancet and gold tracery.
                    p.Plate(6, 13, 20, 25);
                    p.Arch(16, 1, 10, 34, 2);
                    p.Arch(16, 5, 7, 30, 0);
                    p.Arch(16, 8, 5, 27, 4);
                    p.Line(16, 8, 16, 28, 3);
                    p.Line(12, 16, 20, 16, 2);
                    p.Line(12, 18, 15, 25, 5);
                    p.Line(17, 24, 20, 18, 5);
                    p.Lip(5, 34, 22);
                    p.Dot(10, 29, 3);
                    p.Dot(22, 29, 3);
                    p.Line(13, 10, 11, 14, 5);
                    break;
                case 3:
                    // Gauge flange with crimped conduit and green ceramic insulator.
                    p.Box(13, 1, 6, 38, 0);
                    p.Box(14, 2, 2, 36, 2);
                    p.Plate(5, 7, 22, 25);
                    p.Oval(16, 17, 8, 8, 0);
                    p.Oval(16, 16, 6, 6, 2);
                    p.Oval(16, 16, 4, 4, 4);
                    p.Line(16, 16, 19, 12, 5);
                    for (int y = 24; y <= 28; y += 2)
                        p.Box(10, y, 12, 1, 0);
                    p.Lip(11, 3, 10);
                    p.Lip(11, 34, 10);
                    // Instrument ticks and paired status lamps, never a celestial ring.
                    p.Line(12, 12, 13, 13, 3);
                    p.Line(20, 12, 19, 13, 3);
                    p.Box(7, 29, 2, 2, 5);
                    p.Box(23, 29, 2, 2, 4);
                    break;
                case 4:
                    // Floral stone corbel, with a root frieze and trailing copper leaves.
                    p.Plate(5, 9, 22, 23);
                    p.Lip(3, 8, 26);
                    p.Lip(5, 30, 22);
                    p.Line(16, 30, 16, 14, 3);
                    p.Line(16, 24, 9, 18, 2);
                    p.Line(16, 24, 23, 18, 2);
                    p.Oval(10, 18, 3, 2, 4);
                    p.Oval(22, 18, 3, 2, 4);
                    p.Oval(16, 14, 2, 3, 5);
                    p.Oval(16, 16, 2, 2, 4);
                    p.Line(9, 32, 7, 38, 1);
                    p.Line(23, 32, 25, 37, 2);
                    p.Dot(7, 37, 4);
                    p.Dot(25, 37, 5);
                    p.Line(10, 11, 13, 15, 2);
                    p.Line(22, 11, 19, 15, 2);
                    p.Dot(12, 12, 5);
                    break;
                case 5:
                    // Brass celestial ring, engraved crossbar and counterweight.
                    p.Plate(12, 2, 8, 36);
                    p.Oval(16, 17, 13, 12, 0);
                    p.Oval(16, 16, 11, 10, 2);
                    p.Oval(16, 16, 9, 8, 1);
                    p.Line(8, 10, 14, 7, 3);
                    p.Line(6, 20, 26, 12, 2);
                    p.Line(7, 19, 25, 12, 3);
                    p.Oval(16, 16, 4, 4, 4);
                    p.Dot(15, 14, 5);
                    p.Line(16, 26, 16, 34, 3);
                    p.Box(13, 32, 7, 4, 2);
                    // Off-axis stellar meridian and brass calibration ticks.
                    p.Line(11, 7, 22, 26, 3);
                    p.Dot(11, 7, 5);
                    p.Dot(23, 9, 5);
                    p.Dot(7, 26, 3);
                    p.Box(15, 35, 3, 2, 0);
                    break;
                case 6:
                    // Weathered ossuary tablet with recessed joints and eroded script.
                    p.Arch(16, 2, 12, 36, 0);
                    p.Arch(16, 3, 10, 34, 2);
                    p.Arch(16, 7, 8, 32, 1);
                    p.Line(9, 13, 15, 8, 3);
                    p.Oval(16, 15, 3, 3, 4);
                    p.Box(13, 18, 6, 1, 0);
                    p.Box(18, 14, 2, 2, 0);
                    p.Dot(15, 14, 5);
                    p.Box(11, 22, 10, 1, 4);
                    p.Box(11, 25, 6, 1, 4);
                    p.Box(15, 28, 6, 1, 4);
                    p.Line(21, 23, 18, 31, 0);
                    p.Lip(4, 33, 24);
                    p.Line(8, 28, 9, 31, 0);
                    p.Dot(22, 10, 3);
                    p.Dot(10, 30, 4);
                    break;
                case 7:
                    // A split heraldic boss, visibly chipped below the diagonal blow.
                    p.Plate(7, 5, 18, 27);
                    p.Box(5, 9, 22, 8, 0);
                    p.Box(7, 9, 18, 7, 2);
                    p.Arch(16, 9, 9, 29, 1);
                    for (int y = 16; y < 33; y++)
                    {
                        int r = Math.Min(9, (34 - y) / 2 + 1);
                        p.Box(16 - r, y, r * 2 + 1, 1, 2);
                        if (r > 2) p.Box(18 - r, y, r * 2 - 3, 1, 4);
                    }
                    p.Line(10, 13, 21, 24, 0);
                    p.Line(20, 24, 15, 31, 0);
                    p.Line(8, 11, 14, 11, 3);
                    p.Line(14, 20, 13, 25, 5);
                    p.Dot(16, 4, 3);
                    // Broken bronze rivets and an eclipsed seal on the battlement.
                    p.Dot(8, 8, 3);
                    p.Dot(24, 8, 3);
                    p.Oval(17, 15, 3, 3, 0);
                    p.Line(15, 13, 17, 12, 5);
                    break;
                case 8:
                    // Violet stone brace with fractured facets set in a dark chisel channel.
                    p.Arch(16, 1, 10, 38, 0);
                    p.Arch(16, 3, 8, 36, 1);
                    p.Line(8, 14, 8, 31, 2);
                    p.Line(24, 14, 24, 30, 2);
                    p.Crystal(16, 3, 18, 6);
                    p.Crystal(13, 18, 33, 4);
                    p.Crystal(20, 22, 31, 3);
                    p.Lip(6, 34, 20);
                    p.Line(9, 28, 11, 25, 5);
                    p.Line(23, 17, 25, 14, 2);
                    p.Dot(7, 32, 4);
                    break;
                case 9:
                    // Twin eclipse crescents flanking a ruby lens in a black iron socket.
                    p.Plate(5, 12, 22, 19);
                    p.Oval(16, 18, 12, 12, 0);
                    p.Oval(16, 17, 11, 10, 2);
                    p.Oval(16, 17, 9, 8, 4);
                    p.Oval(16, 16, 6, 7, 0);
                    p.Crystal(16, 3, 31, 4);
                    p.Line(9, 12, 12, 9, 3);
                    p.Line(21, 24, 24, 21, 3);
                    p.Lip(8, 32, 16);
                    p.Lip(11, 36, 10);
                    p.Line(7, 23, 10, 26, 3);
                    p.Line(22, 7, 25, 10, 5);
                    p.Dot(16, 33, 5);
                    break;
            }
            return p.Finish();
        }

        sealed class PixelPanel
        {
            readonly Color32[] tones = new Color32[6];
            readonly Color32[] pixels = new Color32[Width * Height];

            public PixelPanel(uint[] palette)
            {
                for (int i = 0; i < tones.Length; i++)
                {
                    uint rgb = palette[i];
                    tones[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                }
            }

            public Color32[] Finish()
            {
                // Shift the lower/east bevel into shadow and break up broad faces
                // with small pigment clusters anchored to the sprite grid.
                for (int row = 0; row < Height; row++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        int i = row * Width + x;
                        Color32 paint = pixels[i];
                        if (paint.a == 0)
                            continue;

                        int grain = ((x / 2 * 19 + row / 2 * 13) ^ (x / 3 * row / 3)) % 11 - 5;
                        int relief = grain - (Height - row) / 5 - x / 8;
                        pixels[i] = new Color32(Shade(paint.r, relief), Shade(paint.g, relief),
                            Shade(paint.b, relief), 246);
                    }
                }
                return pixels;
            }

            static byte Shade(byte value, int relief) => (byte)Mathf.Clamp(value + relief, 0, 255);
            public void Dot(int x, int y, int tone)
            {
                if (x >= 0 && x < Width && y >= 0 && y < Height)
                    pixels[(Height - y - 1) * Width + x] = tones[tone];
            }

            public void Box(int x, int y, int width, int height, int tone)
            {
                for (int iy = y; iy < y + height; iy++)
                    for (int ix = x; ix < x + width; ix++)
                        Dot(ix, iy, tone);
            }

            public void Line(int x, int y, int endX, int endY, int tone)
            {
                int steps = Math.Max(Math.Abs(endX - x), Math.Abs(endY - y));
                for (int step = 0; step <= steps; step++)
                {
                    float t = step / (float)Math.Max(1, steps);
                    Dot(Mathf.RoundToInt(Mathf.Lerp(x, endX, t)),
                        Mathf.RoundToInt(Mathf.Lerp(y, endY, t)), tone);
                }
            }

            public void Oval(int x, int y, int radiusX, int radiusY, int tone)
            {
                for (int row = -radiusY; row <= radiusY; row++)
                {
                    float t = row / (float)radiusY;
                    int half = Mathf.FloorToInt(radiusX * Mathf.Sqrt(1f - t * t));
                    Box(x - half, y + row, 2 * half + 1, 1, tone);
                }
            }

            public void Arch(int x, int top, int halfWidth, int bottom, int tone)
            {
                for (int y = top; y <= bottom; y++)
                {
                    int half = Math.Min(halfWidth, (y - top + 2) / 2);
                    Box(x - half, y, 2 * half + 1, 1, tone);
                }
            }

            public void Lip(int x, int y, int width)
            {
                Box(x + 1, y, width - 2, 4, 0);
                Box(x, y, width, 2, 2);
                Box(x + 2, y, width - 5, 1, 3);
            }

            public void Plate(int x, int y, int width, int height)
            {
                Box(x + 1, y + 1, width, height, 0);
                Box(x, y, width, height - 1, 2);
                Box(x + 2, y + 2, width - 4, height - 5, 1);
                Box(x + 1, y, width - 3, 1, 3);
                Box(x + 1, y + height - 3, width - 2, 1, 0);
                Dot(x + 2, y + 2, 3);
                Dot(x + width - 3, y + height - 5, 3);
            }

            public void Crystal(int x, int top, int bottom, int halfWidth)
            {
                int shoulder = top + (bottom - top) / 3;
                for (int y = top; y <= bottom; y++)
                {
                    int half = Math.Min(halfWidth, Math.Min(y - top, bottom - y));
                    Box(x - half, y, 2 * half + 1, 1, 4);
                    Box(x - half, y, half + 1, 1, y <= shoulder ? 5 : 2);
                }
                Line(x, top + 1, x - 1, shoulder, 5);
                Dot(x + 1, bottom - 3, 5);
            }
        }
    }
}
