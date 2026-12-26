using UnityEngine;
using UnityEngine.Rendering;

namespace Darklight
{
    [DefaultExecutionOrder(1900)]
    public sealed class DarklightMapOcclusion : MonoBehaviour
    {
        public float width, height;
        SpriteRenderer[] art;
        int[] originalOrders;
        float[] currentAlpha;
        bool bakedForeground;
        SortingGroup rebuiltForeground;
        int originalGroupOrder;
        const float OccludedAlpha = 0.52f;
        const float FadeSpeed = 9f;

        public void UseBakedForeground() => bakedForeground = true;
        public void UseRebuiltForeground(SortingGroup group)
        {
            rebuiltForeground = group;
            originalGroupOrder = group.sortingOrder;
        }

        void Awake()
        {
            art = GetComponentsInChildren<SpriteRenderer>();
            originalOrders = System.Array.ConvertAll(art, piece => piece.sortingOrder);
            currentAlpha = new float[art.Length];
            for (int i = 0; i < currentAlpha.Length; i++) currentAlpha[i] = 1f;
        }

        void LateUpdate()
        {
            if (art == null || art.Length == 0) return;
            float dt = Time.unscaledDeltaTime;
            int baseOrder = rebuiltForeground != null ? originalGroupOrder : (originalOrders.Length > 0 ? originalOrders[0] : 0);

            for (int i = 0; i < art.Length; i++)
            {
                var piece = art[i];
                if (piece == null) continue;
                int referenceOrder = rebuiltForeground != null ? baseOrder : originalOrders[i];
                bool hidingActor = DarklightRemaster.HasOccludedActorBehind(piece.bounds, piece.sortingLayerID, referenceOrder);
                // Keep real Y-order occlusion intact: never disappear or flip behind actors who are behind the base.
                // Instead, smoothly lower alpha only when an actor is genuinely behind and covered by this structure.
                if (bakedForeground) piece.forceRenderingOff = false;
                float target = hidingActor ? OccludedAlpha : 1f;
                if (!Mathf.Approximately(currentAlpha[i], target))
                {
                    currentAlpha[i] = Mathf.MoveTowards(currentAlpha[i], target, FadeSpeed * dt);
                    var c = piece.color;
                    c.a = currentAlpha[i];
                    piece.color = c;
                }
            }
            if (rebuiltForeground != null && rebuiltForeground.sortingOrder != originalGroupOrder)
                rebuiltForeground.sortingOrder = originalGroupOrder;
        }
    }
}
