using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Darklight
{
    // Two non-interactive meshes reuse the existing illustration and the UI's white texture.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DarklightTitleFracture : MaskableGraphic
    {
        static readonly Vector2[] Rim =
        {
            new(0,0), new(140,0), new(370,0), new(640,0), new(640,76), new(640,238),
            new(640,360), new(466,360), new(239,360), new(0,360), new(0,273), new(0,104)
        };

        static readonly Vector2[] Origins =
        {
            new(4,98), new(636,244), new(97,356), new(555,3), new(636,101),
            new(4,257), new(475,357), new(192,3), new(635,317), new(3,185)
        };

        readonly Vector2 center = new(331,143);
        Sprite scene;
        Vector4 sceneUV;
        bool fragments, reduced;
        int stage, particleDensity;
        internal float elapsed { get; private set; } = -1f;

        public override Texture mainTexture => scene != null ? scene.texture : base.mainTexture;

        internal void UseScene(Sprite sprite)
        {
            fragments = true;
            scene = sprite;
            elapsed = -1f;
            if (sprite != null) sceneUV = DataUtility.GetOuterUV(sprite);
            SetMaterialDirty();
        }

        internal void Draw(int chapter, float time, bool gentle, int density = 0)
        {
            if (reduced && gentle && elapsed < 0 && time < 0 && stage == chapter) return;
            stage = chapter;
            elapsed = time;
            reduced = gentle;
            particleDensity = density;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (fragments)
            {
                if (scene != null) PopulateFragments(mesh);
                return;
            }

            bool revealing = elapsed >= 0;
            float growth = revealing ? Mathf.SmoothStep(0, 1, elapsed / .48f) : 0;
            float diminish = revealing ? 1 - Mathf.SmoothStep(0, 1, (elapsed - .52f) / .49f) : 1;
            float shimmer = reduced ? .64f : .63f + .1f * Mathf.Sin(Time.unscaledTime * 2.1f);
            for (int i = 0; i < stage; i++)
            {
                Vector2 p = Origins[i];
                Vector2 target = Vector2.Lerp(p, center, revealing ? .16f + .84f * growth : Mathf.Lerp(.1f,.35f,stage/10f));
                Vector2 normal = Vector2.Perpendicular((target-p).normalized);
                float alpha = shimmer * diminish * (revealing && !reduced ? 1.3f : .8f);
                for (int segment = 0; segment < 6; segment++)
                {
                    float t = (segment + 1) / 6f;
                    Vector2 q = Vector2.Lerp(Origins[i], target, t);
                    q += segment < 5 ? normal * (Hash(i * 19 + segment) - .5f) * 15 : Vector2.zero;
                    q = new Vector2(Mathf.Round(q.x), Mathf.Round(q.y));
                    Line(mesh, p, q, reduced ? 2 : 3, new Color(.93f,.065f,.04f,alpha*.24f));
                    Line(mesh, p, q, 1, new Color(1f,revealing?.66f:.31f,.18f,alpha));
                    if (segment == 2 || segment == 4)
                        Line(mesh, q, q + 12 * (i % 2 == 0 ? normal : -normal), 1,
                            new Color(.84f,.18f,.06f,alpha*.6f));
                    p = q;
                }
            }

            if (!revealing || elapsed < .48f) return;
            float j = Mathf.Clamp01((elapsed-.48f)/1.15f);
            int sparkCount = reduced ? 4*particleDensity : Mathf.RoundToInt(32*particleDensity/3f);
            float sparkOpacity = (1-j)*(reduced?.38f*Mathf.SmoothStep(0,1,j*8):.84f);
            for (int i = 0; i < sparkCount; i++)
            {
                var point = Vector2.Lerp(center, Rim[i % Rim.Length], Hash(i+17)*.64f) +
                    (Rim[i % Rim.Length]-center).normalized * (25 + 95*Hash(i+53)) * j;
                point.y += 45*j*j;
                point = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
                float size = i % 5 == 0 ? 3 : 1;
                Line(mesh, point, point + Vector2.right*size,size,
                    new Color(1f,.39f+Hash(i+1)*.45f,.16f,sparkOpacity));
            }
        }

        void PopulateFragments(VertexHelper mesh)
        {
            float motion = Mathf.SmoothStep(0, 1, (elapsed-.48f)/1.15f);
            float opacity = 1 - Mathf.SmoothStep(0, 1, (elapsed-.60f)/1.02f);
            Color tint = new Color(1, .94f + .06f * (1-motion), .91f + .09f * (1-motion), opacity);
            for (int i = 0; i < Rim.Length; i++)
            {
                Vector2 a = Rim[i], b = Rim[(i+1)%Rim.Length];
                Vector2 pivot = (a+b+center)/3f;
                Vector2 shift = (pivot-center).normalized * (42f + 93f * Hash(i+7)) * motion;
                shift.y += 94 * motion * motion;
                float angle = (Hash(i+71)-.5f) * motion * (reduced ? .16f : .59f);
                int start = mesh.currentVertCount;
                FragmentVertex(mesh, center, pivot, shift, angle, tint);
                FragmentVertex(mesh, a, pivot, shift, angle, tint);
                FragmentVertex(mesh, b, pivot, shift, angle, tint);
                mesh.AddTriangle(start,start+1,start+2);
            }
        }

        void FragmentVertex(VertexHelper mesh, Vector2 point, Vector2 pivot, Vector2 shift, float angle, Color tint)
        {
            Vector2 p = point - pivot;
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            var pos = pivot + shift + new Vector2(cos*p.x-sin*p.y, sin*p.x+cos*p.y);
            var uv = new Vector2(Mathf.Lerp(sceneUV.x,sceneUV.z,point.x/640),
                Mathf.Lerp(sceneUV.w,sceneUV.y,point.y/360));
            mesh.AddVert(new Vector3(pos.x,-pos.y), tint, uv);
        }

        static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 perpendicular = Vector2.Perpendicular((b-a).normalized) * width * .5f;
            int start = mesh.currentVertCount;
            Add(a-perpendicular);
            Add(a+perpendicular);
            Add(b+perpendicular);
            Add(b-perpendicular);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
            void Add(Vector2 p) => mesh.AddVert(new Vector3(p.x,-p.y), tint, Vector2.zero);
        }

        static float Hash(int i) => ((i*149+57)%113)/113f;
    }
}
