using UnityEngine;
using UnityEngine.Rendering;

namespace Darklight
{
    [DefaultExecutionOrder(1900)]
    public sealed class DarklightMapOcclusion : MonoBehaviour
    {
        public float width,height;
        SpriteRenderer[] art;
        bool bakedForeground;
        SortingGroup rebuiltForeground;
        int originalGroupOrder;
        public void UseBakedForeground()=>bakedForeground=true;
        public void UseRebuiltForeground(SortingGroup group)
        {
            rebuiltForeground=group;originalGroupOrder=group.sortingOrder;
        }
        void Awake()
        {
            art=GetComponentsInChildren<SpriteRenderer>();
            foreach(var piece in art){
                // Secret rooms and solid enclosing walls are deliberately excluded.
                string id=(name+" "+piece.name).ToLowerInvariant();
                bool safe=!id.Contains("parede")&&!id.Contains("muralha")&&!id.Contains("wall")&&
                    !id.Contains("secret")&&!id.Contains("segred")&&!id.Contains("penhasco")&&!id.Contains("cliff");
                DarklightOcclusionSurface.Register(piece,0,0,safe);
            }
        }
        void LateUpdate()
        {
            if(bakedForeground&&art!=null)foreach(var piece in art)if(piece!=null)piece.forceRenderingOff=false;
            if(rebuiltForeground!=null&&rebuiltForeground.sortingOrder!=originalGroupOrder)
                rebuiltForeground.sortingOrder=originalGroupOrder;
        }
    }
}
