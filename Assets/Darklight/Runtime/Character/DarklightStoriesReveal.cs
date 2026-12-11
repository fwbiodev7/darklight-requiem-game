using UnityEngine;

namespace Darklight
{
    // Both complete figures use the same object space. Only one owns each pixel.
    internal sealed class DarklightStoriesReveal
    {
        MaterialPropertyBlock block;
        Material pixelMaterial, sourceMaterial;
        SpriteRenderer upper;
        Sprite source, destination;
        bool arcanePose;

        public bool Active { get; private set; }
        public int From { get; private set; }
        public int To { get; private set; }
        public float Progress { get; private set; }
        public float Elapsed { get; private set; }
        public float Boundary { get; private set; }

        public void Present(SpriteRenderer body, int from, int to, int direction, float seconds, float duration, bool arcane = false)
        {
            if (!Active || From != from || To != to || arcanePose != arcane)
            {
                Sprite nextSource, nextDestination;
                bool hasSource = arcane ? DarklightStoriesBank.TryArcaneIdle(direction, out nextSource, from)
                    : DarklightStoriesBank.TryRevealPose(from, direction, out nextSource);
                bool hasDestination = arcane ? DarklightStoriesBank.TryArcaneIdle(direction, out nextDestination, to)
                    : DarklightStoriesBank.TryRevealPose(to, direction, out nextDestination);
                if (!hasSource || !hasDestination)
                {
                    Hide(body);
                    return;
                }
                source = nextSource;
                destination = nextDestination;
                arcanePose = arcane;
                if (upper == null)
                {
                    var layer = new GameObject("Stories reveal destination");
                    layer.transform.SetParent(body.transform, false);
                    upper = layer.AddComponent<SpriteRenderer>();
                }
                if (!Active) sourceMaterial = body.sharedMaterial;
                if (pixelMaterial == null)
                    pixelMaterial = new Material(Shader.Find("Darklight/PixelSprite")) { name = "Stories reveal pixel material" };
                From = from;
                To = to;
                Active = true;
            }

            Elapsed = seconds;
            Progress = Mathf.Clamp01(seconds / duration);
            float phase = seconds * 7f;
            Boundary = Mathf.Lerp(2.25f, -.12f, Progress);
            bool crossing = Progress < 1;
            body.sprite = crossing ? source : destination;
            body.sharedMaterial = crossing ? pixelMaterial : sourceMaterial;
            DarklightWeaponRedesignBank.ApplyAuthoredOwnership(body, true);
            Apply(body, crossing ? new Vector4(Boundary, -1, .047f, phase) : Vector4.zero);

            upper.enabled = crossing;
            if (!crossing) return;
            upper.sprite = destination;
            upper.sharedMaterial = body.sharedMaterial;
            upper.sortingLayerID = body.sortingLayerID;
            upper.sortingOrder = body.sortingOrder + 1;
            upper.color = body.color;
            DarklightWeaponRedesignBank.ApplyAuthoredOwnership(upper, true);
            Apply(upper, new Vector4(Boundary, 1, .047f, phase));
        }

        public void Hide(SpriteRenderer body)
        {
            if (!Active) return;
            Active = false;
            if (body != null)
            {
                body.sharedMaterial = sourceMaterial;
                Apply(body, Vector4.zero);
            }
            if (upper != null) upper.enabled = false;
            source = destination = null;
        }

        public void Dispose()
        {
            if (pixelMaterial != null) Object.Destroy(pixelMaterial);
        }

        void Apply(SpriteRenderer renderer, Vector4 settings)
        {
            block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetVector("_StoriesReveal", settings);
            renderer.SetPropertyBlock(block);
        }
    }
}

