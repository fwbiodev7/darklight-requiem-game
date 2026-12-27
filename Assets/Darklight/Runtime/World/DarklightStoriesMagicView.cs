using UnityEngine;

namespace Darklight
{
    // Presentation only: deforms authored RGBA strips along sampled world paths.
    public sealed class DarklightStoriesMagicView : MonoBehaviour
    {
        internal const int ArcaneFlight = 11;
        internal const int ArcaneGather = 12;
        internal const int ArcaneTwist = 13;
        internal const int ArcaneTimeline = 14;
        internal const int UltimateCut = 15;
        internal const int UltimateBand = 16;
        internal const int ArcaneImpact = 21;
        internal const int Mantle = 22, Diadem = 23, WardTips = 24, Wake = 25, Focus = 26;

        internal void Cel(int layer, float phase, Vector3 center, Vector2 size, float alpha, bool behind = true)
        {
            int i = Mathf.Clamp((int)(phase * 12), 0, 11);
            Stamp(layer, center, size, alpha, behind: behind,
                region: new Rect(i % 4 * .25f, (2 - i / 4) / 3f, .25f, 1f / 3));
        }

        internal const int Orbit = 17, Bolt = 18, Ward = 19, Crown = 20;
        internal void Rune(int layer, float phase, Vector3 center, Vector2 size, float alpha, Vector2 axis = default, bool behind = false)
        {
            int frame = Mathf.Clamp((int)(phase * 12), 0, 11);
            Stamp(layer, center, size, alpha, axis: axis, behind: behind,
                region: new Rect(frame / 12f, (Crown-layer) * .25f, 1f/12, .25f));
        }

        static readonly string[] Names = { "StoriesCut", "StoriesWake", "StoriesGuard", "StoriesImpact",
            "StoriesArcaneCharge", "StoriesArcaneBurst", "StoriesArcaneFade",
            "StoriesRuptureAura", "StoriesUltimateAura", "StoriesFormCircle", "StoriesTransformBand",
            "Arcana065Flight", "StoriesArcaneGather", "StoriesArcaneTwist",
            "Arcana065Flight", "StoriesUltimateCut", "StoriesUltimateBand",
            "StoriesRunes065", "StoriesRunes065", "StoriesRunes065", "StoriesRunes065", "StoriesImpact",
            "loki065-mantle", "loki065-diadem", "loki065-ward", "loki065-wake", "arc065-focus" };
        sealed class Layer
        {
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public Material Material;
            public readonly Vector3[] Vertices = new Vector3[64];
            public readonly Vector2[] UV = new Vector2[64];
            public readonly Color[] Colors = new Color[64];
            public readonly int[] Indices = new int[96];
        }
        readonly Layer[] layers = new Layer[Names.Length];
        int sortingLayer, sortingOrder;
        float retryAt;

        public void Sort(int layer, int order)
        {
            sortingLayer = layer;
            sortingOrder = order;
            if (Time.unscaledTime < retryAt) return;
            retryAt = Time.unscaledTime + 1;
            var shader = Shader.Find("Darklight/PixelSprite");
            if (shader == null) return;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] != null) continue;
                var texture = DarklightDeliveryAssets.Load<Texture2D>((i >= Mantle ? "Darklight/PixelFX/" : "Darklight/StoriesMagic/") + Names[i]);
                if (texture == null && (i == ArcaneFlight || i == ArcaneTimeline))
                    texture = DarklightDeliveryAssets.Load<Texture2D>("Darklight/StoriesMagic/" +
                        (i == ArcaneFlight ? "StoriesArcaneFlight" : "StoriesArcaneTimeline"));
                if (texture == null) continue;
                var child = new GameObject(Names[i]);
                child.transform.SetParent(transform, false);
                var mesh = new Mesh { name = Names[i] + " sampled ribbon" };
                mesh.MarkDynamic();
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                var material = new Material(shader) { name = Names[i] + " presentation", mainTexture = texture };
                material.SetFloat("_AlphaClip", .005f);
                material.SetFloat("_WholeSprite", 1);
                renderer.sharedMaterial = material;
                renderer.enabled = false;
                layers[i] = new Layer { Mesh = mesh, Renderer = renderer, Material = material };
            }
        }

        internal bool HasLayer(int index) => layers[index] != null;

        internal void Hide(int index)
        {
            if (layers[index] != null) layers[index].Renderer.enabled = false;
        }

        public void Hide()
        {
            foreach (var layer in layers)
                if (layer != null) layer.Renderer.enabled = false;
        }

        public void Ribbon(int index, Vector3[] points, float[] alpha, int count, float halfWidth)
        {
            var layer = layers[index];
            if (layer == null) return;
            int quads = 0;
            float total = 0, distance = 0;
            for (int i = 1; i < count; i++) total += Vector3.Distance(points[i-1], points[i]);
            if (total > .001f)
                for (int i = 1; i < count; i++)
                {
                    float length = Vector3.Distance(points[i-1], points[i]);
                    float u = distance / total;
                    distance += length;
                    if (alpha[i-1] <= .015f || alpha[i] <= .015f || length < .001f) continue;
                    // Shared corner tangents join adjacent quads along the real
                    // path instead of rotating a flat decal towards facing.
                    Vector3 a = Tangent(points, count, i-1), b = Tangent(points, count, i);
                    Vector3 na = new Vector3(-a.y, a.x) * halfWidth * Mathf.Sqrt(alpha[i-1]);
                    Vector3 nb = new Vector3(-b.y, b.x) * halfWidth * Mathf.Sqrt(alpha[i]);
                    Quad(layer, quads++, points[i-1]-na, points[i-1]+na, points[i]+nb, points[i]-nb,
                        u, distance/total, alpha[i-1], alpha[i]);
                }
            Upload(layer, quads);
        }

        public void Stamp(int index, Vector3 center, Vector2 size, float alpha, bool flip = false,
            Vector2 axis = default, bool behind = false, Rect? region = null)
        {
            var layer = layers[index];
            if (layer == null) return;
            if (alpha <= .015f) { layer.Renderer.enabled = false; return; }
            if (axis == Vector2.zero) axis = Vector2.right;
            Vector2 dir = axis.normalized;
            // Avoid flipping horizontal left-facing stamps upside down: mirror X via UV while keeping Y upright.
            bool mirrorLeft = dir.x < -0.01f && Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            if (mirrorLeft) { dir = new Vector2(-dir.x, -dir.y); flip = !flip; }
            Vector3 x = (Vector3)dir * size.x * .5f;
            Vector3 y = new Vector3(-dir.y, dir.x) * size.y * .5f;
            Rect uv = region ?? new Rect(0, 0, 1, 1);
            Quad(layer, 0, center-x-y, center-x+y, center+x+y, center+x-y,
                flip ? uv.xMax : uv.xMin, flip ? uv.xMin : uv.xMax, alpha, alpha, uv.yMin, uv.yMax);
            Upload(layer, 1);
            if (behind) layer.Renderer.sortingOrder = sortingOrder - 2;
        }

        static Vector3 Tangent(Vector3[] points, int count, int i)
        {
            return (points[Mathf.Min(count-1, i+1)]-points[Mathf.Max(0, i-1)]).normalized;
        }

        void Quad(Layer layer, int quad, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            float u0, float u1, float alphaA, float alphaB, float v0 = 0, float v1 = 1)
        {
            int k = quad * 4, t = quad * 6;
            Vector3 origin = transform.position;
            layer.Vertices[k] = a-origin; layer.Vertices[k+1] = b-origin;
            layer.Vertices[k+2] = c-origin; layer.Vertices[k+3] = d-origin;
            layer.UV[k] = new Vector2(u0, v0); layer.UV[k+1] = new Vector2(u0, v1);
            layer.UV[k+2] = new Vector2(u1, v1); layer.UV[k+3] = new Vector2(u1, v0);
            layer.Colors[k] = layer.Colors[k+1] = new Color(1, 1, 1, alphaA);
            layer.Colors[k+2] = layer.Colors[k+3] = new Color(1, 1, 1, alphaB);
            layer.Indices[t] = k; layer.Indices[t+1] = k+1; layer.Indices[t+2] = k+2;
            layer.Indices[t+3] = k; layer.Indices[t+4] = k+2; layer.Indices[t+5] = k+3;
        }

        void Upload(Layer layer, int quads)
        {
            layer.Renderer.enabled = quads > 0;
            if (quads == 0) return;
            layer.Renderer.sortingLayerID = sortingLayer;
            layer.Renderer.sortingOrder = sortingOrder;
            layer.Mesh.Clear();
            layer.Mesh.SetVertices(layer.Vertices, 0, quads*4);
            layer.Mesh.SetUVs(0, layer.UV, 0, quads*4);
            layer.Mesh.SetColors(layer.Colors, 0, quads*4);
            layer.Mesh.SetTriangles(layer.Indices, 0, quads*6, 0, false);
            layer.Mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            foreach (var layer in layers)
            {
                if (layer == null) continue;
                if (Application.isPlaying)
                {
                    Destroy(layer.Mesh);
                    Destroy(layer.Material);
                }
                else
                {
                    DestroyImmediate(layer.Mesh);
                    DestroyImmediate(layer.Material);
                }
            }
        }
    }
}
