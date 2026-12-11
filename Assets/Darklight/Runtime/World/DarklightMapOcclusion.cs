using UnityEngine;
using UnityEngine.Rendering;
namespace Darklight
{
    [DefaultExecutionOrder(1900)]
    public sealed class DarklightMapOcclusion : MonoBehaviour
    {
        public float width,height;
        SpriteRenderer[] art;
        int[] originalOrders;
        bool bakedForeground;
        SortingGroup rebuiltForeground;
        int originalGroupOrder;
        public void UseBakedForeground() => bakedForeground=true;
        public void UseRebuiltForeground(SortingGroup group)
        {
            rebuiltForeground = group;
            originalGroupOrder = group.sortingOrder;
        }
        void Awake()
        {
            art=GetComponentsInChildren<SpriteRenderer>();
            originalOrders=System.Array.ConvertAll(art,piece=>piece.sortingOrder);
        }
        void LateUpdate()
        {
            int groupOrder = originalGroupOrder;
            for(int i=0;i<art.Length;i++)
            {
                var piece=art[i];
                if(piece==null)continue;
                int order=DarklightRemaster.OrderBehindActors(piece.bounds,piece.sortingLayerID,originalOrders[i]);
                // Painted crops repeat the ground, so hiding the overlap reveals the intact map.
                if(bakedForeground)piece.forceRenderingOff=order!=originalOrders[i];
                else if (rebuiltForeground != null) groupOrder = Mathf.Min(groupOrder, order);
                else piece.sortingOrder=order;
            }
            if (rebuiltForeground != null)
                rebuiltForeground.sortingOrder = groupOrder;
        }
    }
}
