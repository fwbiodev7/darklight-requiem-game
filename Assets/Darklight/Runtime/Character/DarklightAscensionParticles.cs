using UnityEngine;

namespace Darklight
{
    // Shared 4 x 3 point-filtered atlas. Each row has four hand-off frames.
    public sealed class DarklightAscensionParticles : MonoBehaviour
    {
        const int Pairs = 3;
        readonly SpriteRenderer[] particles = new SpriteRenderer[Pairs * 2];
        readonly Sprite[] frames = new Sprite[20];
        readonly SpriteRenderer[] dust = new SpriteRenderer[16];
        Material branches, normal;
        int lastFrame = -1;

        void Awake()
        {
            var atlas = DarklightDeliveryAssets.Load<Texture2D>("Darklight/StoriesMagic/Ascension");
            if (atlas == null || atlas.width != 256 || atlas.height != 192 || atlas.filterMode != FilterMode.Point)
            {
                Debug.LogError("Invalid ascension particle atlas");
                return;
            }
            for (int i = 0; i < 12; i++)
                frames[i] = Sprite.Create(atlas, new Rect(i % 4 * 64, (2 - i / 4) * 64, 64, 64),
                    Vector2.one * .5f, 64, 0, SpriteMeshType.FullRect);
            var tree = DarklightDeliveryAssets.Load<Texture2D>("Darklight/StoriesMagic/TimeBranches");
            if (tree != null && tree.width == 288 && tree.height == 288 && tree.filterMode == FilterMode.Point)
                for (int i = 0; i < 4; i++)
                    frames[12 + i] = Sprite.Create(tree, new Rect(i % 2 * 144, (1 - i / 2) * 144, 144, 144),
                        new Vector2(.5f, .055f), 144, 0, SpriteMeshType.FullRect);
            else Debug.LogError("Invalid timeline atlas");
            var glints = DarklightDeliveryAssets.Load<Texture2D>("Darklight/StoriesMagic/TimeDust");
            var shader = DarklightDeliveryAssets.Load<Shader>("Darklight/StoriesMagic/TimeScatter");
            if (glints != null && shader != null && shader.isSupported)
            {
                branches = new Material(shader);
                for (int i = 0; i < 4; i++)
                    frames[16+i] = Sprite.Create(glints, new Rect(i%2 * 24, (1-i/2)*24, 24, 24),
                        Vector2.one * .5f, 24, 0, SpriteMeshType.FullRect);
            }
            else Debug.LogError("Missing timeline scatter resources");
            for (int i = 0; i < particles.Length; i++)
            {
                var node = new GameObject("Ascension particle");
                node.transform.SetParent(transform, false);
                particles[i] = node.AddComponent<SpriteRenderer>();
                particles[i].flipX = i % 2 == 0;
                if (i == 0) normal = particles[i].sharedMaterial;
            }
        }

        void Scatter(SpriteRenderer body, float t)
        {
            if (branches == null) return;
            float flash = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(t - .52f) / .135f);
            branches.SetFloat("_Release", flash);
            branches.SetFloat("_Scatter", Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, .84f, t)));
            for (int i = 0; i < dust.Length; i++)
            {
                float branch = (i / 2) / 7f;
                float age = (t - .63f - .12f * branch) / .24f;
                if (age <= 0 || age >= 1)
                {
                    if (dust[i] != null) dust[i].enabled = false;
                    continue;
                }
                if (dust[i] == null)
                {
                    var star = new GameObject("Timeline dust");
                    star.transform.SetParent(transform, false);
                    dust[i] = star.AddComponent<SpriteRenderer>();
                }
                var mote = dust[i];
                mote.enabled = true;
                float side = i % 2 == 0 ? -1 : 1;
                float radius = .5f + 1.76f * branch;
                float x = side * (radius + .24f * age + .12f * Mathf.Sin(7 * i + age * 3));
                float y = 2.2f + .84f * Mathf.Sin(i * 2.4f) + .58f * age;
                mote.transform.localPosition = new Vector3(x,y);
                mote.transform.localScale = Vector3.one * (.11f + .08f * Mathf.Repeat(i * .618f, 1));
                mote.sprite = frames[16 + Mathf.Min(3, (int)(age * 4))];
                mote.sortingLayerID = body.sortingLayerID;
                mote.sortingOrder = body.sortingOrder - 1;
                mote.color = new Color(1,1,1,Mathf.Sin(age * Mathf.PI));
            }
        }

        // Cubic weights overlap adjacent drawings without a hard change of velocity at each knot.
        static float BranchWeight(float phase, int index)
        {
            float distance = Mathf.Abs(phase - index);
            if (distance >= 2) return 0;
            float tail = 2 - distance;
            return distance < 1 ? (4 - 6 * distance * distance + 3 * distance * distance * distance) / 6
                                : tail * tail * tail / 6;
        }

        // Two loose strands converge, branch into a crown, then dissipate. On return
        // the crown folds back into the loose strands on the reversed presentation clock.
        void Weave(SpriteRenderer body, float t, float strength, int frame)
        {
            Scatter(body, t);
            float gather = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .54f, t));
            float age = Mathf.InverseLerp(.025f, .69f, t);
            float growth = Mathf.SmoothStep(0, 1, age);
            float phase = 3 * age;
            var extent = new Vector3(2.48f + 3.17f * growth, 2.38f + 1.84f * growth, 1);
            for (int i = 0; i < particles.Length; i++)
            {
                var part = particles[i];
                part.sortingLayerID = body.sortingLayerID;
                part.sortingOrder = body.sortingOrder - 1;
                part.flipX = i == 0;
                if (i < 2)
                {
                    float side = i == 0 ? -1 : 1;
                    float sway = .13f * Mathf.Sin(9 * t + side);
                    part.transform.localPosition = new Vector3(side * ( .86f - gather * .65f + sway), .88f + gather * .63f);
                    part.transform.localRotation = Quaternion.Euler(0, 0, side * (58 - 94 * gather));
                    part.transform.localScale = new Vector3(.84f, 1.74f, 1);
                    part.sprite = frames[8 + ((frame / 3 + i) % 4)];
                    part.color = new Color(1, 1, 1, strength * (1 - gather) * 1.45f);
                }
                else
                {
                    float mix = BranchWeight(phase, i - 2);
                    if (i == 2) mix += BranchWeight(phase, -1);
                    if (i == 5) mix += BranchWeight(phase, 4);
                    part.transform.localPosition = Vector3.up * .035f;
                    part.transform.localRotation = Quaternion.identity;
                    part.transform.localScale = extent;
                    part.sharedMaterial = branches != null ? branches : normal;
                    part.sprite = frames[12 + i - 2];
                    part.color = new Color(1, 1, 1, t >= .84f ? 0 : Mathf.Min(1, strength * 1.23f) * mix);
                }
            }
        }

        public void PresentAccents(SpriteRenderer body, int form, bool stories, bool entering, float progress, float duration)
        {
            if (frames[0] == null || progress <= 0 || progress >= 1) { Hide(); return; }
            int steps = Mathf.CeilToInt(duration * 24);
            int frame = Mathf.Min(steps - 1, Mathf.FloorToInt(progress * steps));
            if (!stories && lastFrame == frame) return;
            lastFrame = frame;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            float t = stories ? progress : (frame + .5f) / steps;
            if (!entering) t = 1 - t;
            float strength = Mathf.Sin(Mathf.PI * t) * (entering ? .86f : .54f);
            if (stories) { Weave(body, t, strength, frame); return; }
            strength *= .68f;
            float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, .68f, t));
            int row = form - 1;
            for (int i = 0; i < particles.Length; i++)
            {
                var particle = particles[i];
                int side = i % 2 == 0 ? -1 : 1;
                int pair = i / 2;
                float lane = pair / (Pairs - 1f);
                float phase = Mathf.Repeat(t * (form == 1 ? 1.5f : 2.1f)
                    + pair * .382f + side * .04f, 1);
                float fade = Mathf.Sin(Mathf.PI * phase);
                float x, y, size;
                if (form == 2)
                {
                    float spread = .22f + open + phase * .6f;
                    x = .52f + (1.3f - .4f * lane) * spread;
                    y = 1.58f + (.87f - 1.62f * lane) * spread - .3f * phase * phase;
                    size = .31f + (.18f + .16f * lane) * fade;
                }
                else
                {
                    x = .49f + lane * .64f + .32f * phase;
                    y = .14f + 2.52f * phase;
                    size = .29f + (.28f + .18f * lane) * fade;
                }
                particle.sharedMaterial = normal;
                particle.flipX = side < 0;
                particle.transform.localRotation = form == 2 ? Quaternion.Euler(0, 0, side * (26 - 65 * phase)) : Quaternion.identity;
                particle.transform.localPosition = new Vector3(side * Mathf.Round(x * 64) / 64, Mathf.Round(y * 64) / 64);
                particle.transform.localScale = Vector3.one * size;
                particle.sprite = frames[row * 4 + ((frame / 2 + pair) % 4)];
                particle.color = new Color(1, 1, 1, strength * fade);
                particle.sortingLayerID = body.sortingLayerID;
                particle.sortingOrder = body.sortingOrder - 1;
            }
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            foreach (var star in dust) if (star != null) star.enabled = false;
            gameObject.SetActive(false);
            lastFrame = -1;
        }

        void OnDestroy()
        {
            if (branches != null) Destroy(branches);
            foreach (var sprite in frames) if (sprite != null) Destroy(sprite);
        }
    }
}
