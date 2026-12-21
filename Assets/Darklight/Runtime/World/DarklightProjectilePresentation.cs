using UnityEngine;

namespace Darklight
{
    public enum DarklightProjectileStyle { Veil, Spectral, Bullet, Arrow, SylvieArrow }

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
        DarklightProjectileStyle style;
        public bool IsLadyBullet=>lady;
        public Color LightColor => TrailTint(style);

        public static Color Tint(DarklightProjectileStyle style) => Color.white;

        public static Color TrailTint(DarklightProjectileStyle style) => style switch
        {
            DarklightProjectileStyle.Arrow => new Color(1f, .86f, .62f),
            DarklightProjectileStyle.SylvieArrow => new Color(.35f, .95f, .58f),
            DarklightProjectileStyle.Bullet => new Color(1f, .58f, .24f),
            DarklightProjectileStyle.Spectral => new Color(.40f, .94f, .84f),
            _ => new Color(.79f, .55f, 1f)
        };

        public static void Configure(SpriteRenderer renderer, Vector2 direction, bool ladyBullet,
            DarklightProjectileStyle style = DarklightProjectileStyle.Veil)
        {
            if (!renderer.TryGetComponent<DarklightProjectilePresentation>(out var view))
                view = renderer.gameObject.AddComponent<DarklightProjectilePresentation>();
            view.selectors ??= new MaterialPropertyBlock();
            view.source = renderer;
            view.heading = direction.sqrMagnitude > 0 ? direction.normalized : Vector2.right;
            view.lady = ladyBullet;
            view.style = style;
            view.previous = renderer.transform.position;
            bool isArrow = style is DarklightProjectileStyle.Arrow or DarklightProjectileStyle.SylvieArrow;
            Sprite echoSprite = isArrow ? DarklightCombatFX.ArrowStreakSprite() : renderer.sprite;
            for (int i = 0; i < view.echoes.Length; i++)
            {
                if (view.echoes[i] == null)
                {
                    var obj = new GameObject("RastroDeProjetil");
                    obj.transform.SetParent(renderer.transform, false);
                    view.echoes[i] = obj.AddComponent<SpriteRenderer>();
                }
                var echo = view.echoes[i];
                echo.sprite = echoSprite;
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
                view.lady = false;
                view.style = DarklightProjectileStyle.Veil;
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
            if(source!=null)
            {
                if(Application.isPlaying && heading.sqrMagnitude>.01f)
                    DarklightAtmosphereController.Current?.ProjectileEnd(source.transform.position,heading,LightColor);
                DarklightRemaster.ReleaseProjectileLight(source);
            }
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
            bool isArrow = style is DarklightProjectileStyle.Arrow or DarklightProjectileStyle.SylvieArrow;
            Color baseTrail = TrailTint(style);
            for (int i = 0; i < echoes.Length; i++)
            {
                var echo = echoes[i];
                if (echo == null) continue;
                echo.sortingOrder=source.sortingOrder-1-i;
                echo.enabled = source.enabled && (!reduced || i == 0);
                float step = isArrow ? (.22f + .10f * i) : ((lady ? .07f : .09f) * (i + 1));
                echo.transform.position = source.transform.position - (Vector3)(heading * step);
                echo.transform.localRotation = Quaternion.identity;
                echo.transform.localScale = isArrow
                    ? new Vector3(1.1f - i * .22f, .85f, 1f)
                    : Vector3.one * (.56f - i * .15f);
                Color color = baseTrail;
                float alpha = isArrow
                    ? (style == DarklightProjectileStyle.SylvieArrow ? .26f : .18f) - i * .06f
                    : .22f - i * .06f;
                color.a = source.color.a * (reduced ? .10f : Mathf.Max(.04f, alpha));
                echo.color = color;
            }
        }
    }
}
