using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Darklight
{
    [DisallowMultipleComponent]
    public sealed class DarklightOcclusionSurface : MonoBehaviour
    {
        internal static readonly List<DarklightOcclusionSurface> Active = new();
        public SpriteRenderer Renderer { get; private set; }
        public int elevation,room;
        public bool allowSilhouette=true;
        Color original;
        float alpha=1;
        public int Order
        {
            get {
                var group=Renderer==null?null:Renderer.GetComponentInParent<SortingGroup>();
                return group!=null?group.sortingOrder:Renderer==null?0:Renderer.sortingOrder;
            }
        }
        public static DarklightOcclusionSurface Register(SpriteRenderer renderer,int elevation=0,int room=0,bool allowSilhouette=true)
        {
            if(renderer==null)return null;
            var surface=renderer.GetComponent<DarklightOcclusionSurface>();
            if(surface==null)surface=renderer.gameObject.AddComponent<DarklightOcclusionSurface>();
            surface.Renderer=renderer;surface.elevation=elevation;surface.room=room;
            surface.allowSilhouette=allowSilhouette;
            surface.original=renderer.color;
            DarklightDynamicOcclusion.Install(DarklightCombatLab.Instance);
            return surface;
        }
        void Awake(){Renderer=GetComponent<SpriteRenderer>();if(Renderer!=null)original=Renderer.color;}
        void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
        void OnDisable()
        {
            Active.Remove(this);
            if(Renderer!=null&&alpha!=1){var c=Renderer.color;c.a=original.a;Renderer.color=c;}
            alpha=1;
        }
        internal bool Usable => allowSilhouette&&Renderer!=null&&Renderer.enabled&&
            Renderer.gameObject.activeInHierarchy&&Renderer.sprite!=null&&Renderer.drawMode==SpriteDrawMode.Simple&&
            !Renderer.forceRenderingOff&&Renderer.sprite.packingRotation==SpritePackingRotation.None;
        internal void Fade(bool covered,bool accessible,float dt)
        {
            if(Renderer==null)return;
            float next=accessible&&covered?.52f:1f;
            alpha=Mathf.MoveTowards(alpha,next,dt/.14f*.48f);
            if(Mathf.Approximately(Renderer.color.a,original.a*alpha))return;
            var c=Renderer.color;c.a=original.a*alpha;Renderer.color=c;
        }
    }

    [DisallowMultipleComponent]
    public sealed class DarklightOcclusionActor : MonoBehaviour
    {
        public int elevation,room;
        public bool revealed=true;
        public static DarklightOcclusionActor Register(SpriteRenderer renderer,int elevation=0,int room=0,bool revealed=true)
        {
            var state=renderer.GetComponent<DarklightOcclusionActor>();
            if(state==null)state=renderer.gameObject.AddComponent<DarklightOcclusionActor>();
            state.elevation=elevation;state.room=room;state.revealed=revealed;
            DarklightDynamicOcclusion.Install(DarklightCombatLab.Instance);
            return state;
        }
    }
}
