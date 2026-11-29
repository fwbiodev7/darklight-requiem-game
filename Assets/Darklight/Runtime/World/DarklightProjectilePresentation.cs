using UnityEngine;

namespace Darklight
{
    public enum DarklightProjectileStyle { Veil, Spectral, Bullet }

    // Presentation only: no colliders, damage, timing, trajectory or target selection.
    // Three sprite echoes are retained with each pooled projectile instead of emitted objects.
    [DisallowMultipleComponent]
    public sealed class DarklightProjectilePresentation : MonoBehaviour
    {
        readonly SpriteRenderer[] echoes = new SpriteRenderer[3];
        MaterialPropertyBlock selectors;
        SpriteRenderer source;
        Vector2 heading;
        Vector3 previous;
        bool lady;
        internal bool IsLadyBullet=>lady;

        internal static Color Tint(DarklightProjectileStyle style) => style switch
        {
            DarklightProjectileStyle.Bullet => new Color(1f,.76f,.42f),
            DarklightProjectileStyle.Spectral => new Color(.40f,.94f,.84f),
            _ => new Color(.79f,.55f,1f)
        };

        public static void Configure(SpriteRenderer renderer, Vector2 direction, bool ladyBullet)
        {
            if (!renderer.TryGetComponent<DarklightProjectilePresentation>(out var view))
                view = renderer.gameObject.AddComponent<DarklightProjectilePresentation>();
            view.selectors ??= new MaterialPropertyBlock();
            view.source = renderer;
            view.heading = direction.sqrMagnitude > 0 ? direction.normalized : Vector2.right;
            view.lady = ladyBullet;
            view.previous = renderer.transform.position;
            for (int i = 0; i < view.echoes.Length; i++)
            {
                if (view.echoes[i] == null)
                {
                    var obj = new GameObject("RastroDeProjetil");
                    obj.transform.SetParent(renderer.transform, false);
                    view.echoes[i] = obj.AddComponent<SpriteRenderer>();
                }
                var echo = view.echoes[i];
                echo.sprite = renderer.sprite;
                echo.sharedMaterial = renderer.sharedMaterial;
                echo.sortingLayerID = renderer.sortingLayerID;
                echo.sortingOrder = renderer.sortingOrder - 1 - i;
                echo.flipX = echo.flipY = false;
                renderer.GetPropertyBlock(view.selectors);
                echo.SetPropertyBlock(view.selectors);
            }
            DarklightRemaster.RegisterProjectileLight(renderer);
            view.enabled = true;
            view.Present();
        }

        // Required whenever the shared combat FX pool lends a former bullet to another effect.
        public static void Clear(SpriteRenderer renderer)
        {
            DarklightRemaster.ReleaseProjectileLight(renderer);
            if (renderer.TryGetComponent<DarklightProjectilePresentation>(out var view))
            {
                view.enabled = false;
                view.Hide();
                view.source = null;
                view.heading = Vector2.zero;
                view.previous = Vector3.zero;
                view.selectors?.Clear();
            }
        }

        void Hide()
        {
            foreach (var echo in echoes) if (echo != null) echo.enabled = false;
        }

        void OnDisable()
        {
            Hide();
            if(source!=null)DarklightRemaster.ReleaseProjectileLight(source);
        }

        void LateUpdate()
        {
            if (source == null) return;
            var delta = source.transform.position - previous;
            if (delta.sqrMagnitude > .000001f) heading = ((Vector2)delta).normalized;
            previous = source.transform.position;
            Present();
        }

        void Present()
        {
            bool reduced = DarklightCampaign.Instance?.ReducedFlashes == true;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
            if(!lady)source.sortingOrder=DarklightSorting.OrderForY(source.transform.position.y)+1;
            for (int i = 0; i < echoes.Length; i++)
            {
                var echo = echoes[i];
                echo.sortingOrder=source.sortingOrder-1-i;
                echo.enabled = source.enabled && (!reduced || i == 0);
                echo.transform.position = source.transform.position - (Vector3)(heading * ((lady ? .07f : .09f) * (i + 1)));
                echo.transform.localRotation = Quaternion.identity;
                echo.transform.localScale = Vector3.one * (.68f - i * .16f);
                Color color = lady ? new Color(1f, .67f, .27f) : source.color;
                color.a = source.color.a * (reduced ? .13f : .28f - i * .07f);
                echo.color = color;
            }
        }
    }
}
