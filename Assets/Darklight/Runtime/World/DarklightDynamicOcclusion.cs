using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Darklight
{
    [DefaultExecutionOrder(2200)]
    public sealed class DarklightDynamicOcclusion : MonoBehaviour
    {
        public const float TransitionSeconds=.14f;
        public static DarklightDynamicOcclusion Instance { get; private set; }
        public int ActiveSilhouettes { get; private set; }
        public int MaximumMasksPerActor => DarklightMobileQuality.Active?2:4;
        sealed class Actor
        {
            public SpriteRenderer source,overlay;
            public DarklightEnemy enemy;
            public DarklightOcclusionActor state;
            public readonly DarklightOcclusionSurface[] masks=new DarklightOcclusionSurface[4];
            public readonly MaterialPropertyBlock block=new();
            public int maskCount;
            public float fade;
            public bool revealed;
        }
        readonly List<Actor> actors=new();
        readonly HashSet<SpriteRenderer> registered=new();
        readonly HashSet<DarklightOcclusionSurface> covered=new();
        readonly RaycastHit2D[] sight=new RaycastHit2D[24];
        static readonly int[] MaskTex=new int[4],MaskMatrix=new int[4],MaskBounds=new int[4],MaskRect=new int[4],MaskFlip=new int[4];
        static readonly int CountId=Shader.PropertyToID("_MaskCount"),FadeId=Shader.PropertyToID("_SilhouetteFade"),
            ColorId=Shader.PropertyToID("_SilhouetteColor");
        Material material;
        DarklightCombatLab lab;
        float scanAt;
        bool testOnly;
        public static DarklightDynamicOcclusion Install(DarklightCombatLab owner)
        {
            if(Instance==null){
                var go=new GameObject("DarklightDynamicOcclusion");
                Instance=go.AddComponent<DarklightDynamicOcclusion>();
            }
            if(owner!=null)Instance.lab=owner;
            return Instance;
        }
        void Awake()
        {
            Instance=this;
            for(int i=0;i<4;i++){
                string name="_Mask"+i;
                MaskTex[i]=Shader.PropertyToID(name);MaskMatrix[i]=Shader.PropertyToID(name+"WorldToLocal");
                MaskBounds[i]=Shader.PropertyToID(name+"Bounds");MaskRect[i]=Shader.PropertyToID(name+"Rect");
                MaskFlip[i]=Shader.PropertyToID(name+"Flip");
            }
            var shader=Resources.Load<Shader>("Darklight/Rendering/DynamicSilhouette");
            if(shader!=null)material=new Material(shader){name="Shared dynamic silhouette",hideFlags=HideFlags.DontSave};
        }
        // Deliberately hidden actors and separate rooms/elevations never enter the silhouette pass.
        public static bool CanReveal(int actorRoom,int actorElevation,bool revealed,int propRoom,int propElevation)
            =>revealed&&actorRoom==propRoom&&actorElevation==propElevation;
        public static bool OverlapsBehind(SpriteRenderer actor,DarklightOcclusionSurface prop,int room=0,int elevation=0,bool revealed=true)
        {
            if(actor==null||!prop.Usable||!CanReveal(room,elevation,revealed,prop.room,prop.elevation))return false;
            if(actor.sortingLayerID!=prop.Renderer.sortingLayerID)return false;
            var group=actor.GetComponentInParent<SortingGroup>();
            int order=group!=null?group.sortingOrder:actor.sortingOrder;
            if(order>=prop.Order)return false;
            return actor.bounds.Intersects(prop.Renderer.bounds);
        }
        public void Track(SpriteRenderer source,DarklightEnemy enemy=null)
        {
            if(source==null||registered.Contains(source)||source.name=="OccludedSilhouette")return;
            int max=DarklightMobileQuality.Active?8:20;
            if(actors.Count>=max)return;
            registered.Add(source);
            var node=new GameObject("OccludedSilhouette");
            node.transform.SetParent(transform,false);
            var overlay=node.AddComponent<SpriteRenderer>();
            overlay.sharedMaterial=material;overlay.enabled=false;overlay.maskInteraction=SpriteMaskInteraction.None;
            actors.Add(new Actor{source=source,overlay=overlay,enemy=enemy,revealed=true,state=source.GetComponentInParent<DarklightOcclusionActor>()});
        }
        void Scan()
        {
            for(int i=actors.Count-1;i>=0;i--)
                if(actors[i].source==null){
                    if(actors[i].overlay!=null)Destroy(actors[i].overlay.gameObject);
                    registered.Remove(actors[i].source);actors.RemoveAt(i);
                }
            if(lab==null)lab=DarklightCombatLab.Instance;
            if(lab?.Player!=null){
                var main=lab.Player.transform.Find("FabioVisual")?.GetComponent<SpriteRenderer>();
                if(main==null)main=lab.Player.GetComponentInChildren<SpriteRenderer>();
                Track(main);
            }
            foreach(var source in FindObjectsByType<DarklightOcclusionActor>(FindObjectsSortMode.None))
                Track(source.GetComponent<SpriteRenderer>(),source.GetComponentInParent<DarklightEnemy>());
            foreach(var enemy in FindObjectsByType<DarklightEnemy>(FindObjectsSortMode.None))
                if(enemy.ContactRenderer!=null)Track(enemy.ContactRenderer,enemy);
            foreach(var ally in FindObjectsByType<DarklightCampaignAlly>(FindObjectsSortMode.None))
                Track(ally.GetComponentInChildren<SpriteRenderer>());
            foreach(var actor in actors){
                actor.state=actor.source.GetComponentInParent<DarklightOcclusionActor>();
                actor.revealed=(lab?.Player!=null&&actor.source.transform.IsChildOf(lab.Player.transform))||VisibleToPlayer(actor);
            }
        }
        bool VisibleToPlayer(Actor actor)
        {
            if(lab?.Player==null||actor.enemy!=null&&(actor.enemy.Health==null||actor.enemy.Health.IsDead))return false;
            Vector2 origin=lab.Player.transform.position,target=actor.enemy!=null?actor.enemy.transform.position:actor.source.transform.position;
            var filter=new ContactFilter2D();filter.useTriggers=false;
            int count=Physics2D.Linecast(origin,target,filter,sight);
            // Full buffer is conservatively treated as a wall.
            if(count==sight.Length)return false;
            for(int i=0;i<count;i++){
                var collider=sight[i].collider;
                if(collider==null||collider.transform.IsChildOf(lab.Player.transform)||actor.enemy!=null&&collider.transform.IsChildOf(actor.enemy.transform))continue;
                if(collider.GetComponentInParent<DarklightEnemy>()!=null||collider.GetComponentInParent<DarklightCampaignAlly>()!=null)continue;
                return false;
            }
            return true;
        }
        void LateUpdate(){Tick(Time.unscaledDeltaTime);}
        public void Tick(float dt)
        {
            if(material==null)return;
            if(!testOnly&&Time.unscaledTime>=scanAt){scanAt=Time.unscaledTime+.25f;Scan();}
            int mode=Mathf.Clamp(DarklightSettings0662.Current.occlusion,0,2);
            ActiveSilhouettes=0;covered.Clear();
            int budget=MaximumMasksPerActor;
            foreach(var actor in actors){
                var source=actor.source;
                if(source==null||!source.enabled||!source.gameObject.activeInHierarchy||source.sprite==null||source.color.a<.1f||source.forceRenderingOff){
                    actor.overlay.enabled=false;actor.fade=0;continue;
                }
                if(lab?.WorldCamera!=null){
                    var position=lab.WorldCamera.WorldToViewportPoint(source.bounds.center);
                    if(position.x<-.2f||position.x>1.2f||position.y<-.4f||position.y>1.4f){actor.overlay.enabled=false;actor.fade=0;continue;}
                }
                int count=0,room=actor.state!=null?actor.state.room:0,elevation=actor.state!=null?actor.state.elevation:0;
                bool revealed=actor.revealed&&(actor.state==null||actor.state.revealed);
                if(revealed&&!testOnly&&lab?.Player!=null&&!source.transform.IsChildOf(lab.Player.transform))revealed=VisibleToPlayer(actor);
                int top=int.MinValue;
                foreach(var prop in DarklightOcclusionSurface.Active){
                    if(prop==null||!OverlapsBehind(source,prop,room,elevation,revealed))continue;
                    covered.Add(prop);
                    if(count>=budget)continue;
                    actor.masks[count++]=prop;top=Mathf.Max(top,prop.Order);
                }
                if(mode!=0){actor.overlay.enabled=false;actor.fade=0;continue;}
                bool hasMask=count>0;
                actor.fade=Mathf.MoveTowards(actor.fade,hasMask?1:0,Mathf.Max(0,dt)/TransitionSeconds);
                if(!hasMask){
                    if(actor.fade<=0){actor.overlay.enabled=false;actor.maskCount=0;continue;}
                    count=actor.maskCount;
                    for(int i=0;i<count;i++)if(actor.masks[i]!=null)top=Mathf.Max(top,actor.masks[i].Order);
                }
                else actor.maskCount=count;
                if(count==0){actor.overlay.enabled=false;continue;}
                var target=actor.overlay;
                target.enabled=true;target.sprite=source.sprite;target.flipX=source.flipX;target.flipY=source.flipY;
                target.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
                target.transform.localScale=source.transform.lossyScale;
                target.sortingLayerID=source.sortingLayerID;target.sortingOrder=Mathf.Min(32760,top+1);
                source.GetPropertyBlock(actor.block);
                actor.block.SetFloat(CountId,count);actor.block.SetFloat(FadeId,actor.fade);
                float illumination=Mathf.Clamp01(RenderSettings.ambientLight.grayscale);
                actor.block.SetColor(ColorId,Color.Lerp(new Color(.10f,.12f,.14f,.46f),new Color(.19f,.18f,.16f,.46f),illumination)*new Color(1,1,1,source.color.a));
                for(int i=0;i<count;i++)SetMask(actor.block,i,actor.masks[i]);
                target.SetPropertyBlock(actor.block);ActiveSilhouettes++;
            }
            foreach(var prop in DarklightOcclusionSurface.Active)
                if(prop!=null)prop.Fade(covered.Contains(prop),mode==1,Mathf.Max(0,dt));
        }
        static void SetMask(MaterialPropertyBlock block,int index,DarklightOcclusionSurface prop)
        {
            if(prop==null||prop.Renderer==null||prop.Renderer.sprite==null){
                block.SetTexture(MaskTex[index],Texture2D.blackTexture);
                block.SetVector(MaskBounds[index],new Vector4(0,0,1,1));
                block.SetMatrix(MaskMatrix[index],Matrix4x4.identity);
                block.SetVector(MaskFlip[index],Vector4.one);return;
            }
            var renderer=prop.Renderer;var sprite=renderer.sprite;
            float ppu=sprite.pixelsPerUnit;var rect=sprite.rect;var texture=sprite.texture;
            block.SetTexture(MaskTex[index],texture);
            block.SetMatrix(MaskMatrix[index],renderer.transform.worldToLocalMatrix);
            block.SetVector(MaskBounds[index],new Vector4(-sprite.pivot.x/ppu,-sprite.pivot.y/ppu,rect.width/ppu,rect.height/ppu));
            block.SetVector(MaskRect[index],new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
            block.SetVector(MaskFlip[index],new Vector4(renderer.flipX?-1:1,renderer.flipY?-1:1,0,0));
        }
        public void ConfigureForTests(){testOnly=true;scanAt=float.PositiveInfinity;}
        void OnDisable()
        {
            foreach(var actor in actors)if(actor.overlay!=null)actor.overlay.enabled=false;
            foreach(var prop in DarklightOcclusionSurface.Active)if(prop!=null)prop.Fade(false,false,1);
        }
        void OnDestroy()
        {
            if(material!=null)Destroy(material);
            if(Instance==this)Instance=null;
        }
    }
}
