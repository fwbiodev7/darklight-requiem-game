using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    internal static class DarklightApprovedMaps
    {
        internal const string Scenery = "MapaIlustradoAprovado";
        internal static string Folder(int chapter) => $"Darklight/ApprovedMaps/{chapter + 1:00}/";
        internal static TextAsset Data(int chapter)
        {
            if (!DarklightModularMaps.UseApproved) return null;
            var data = DarklightDeliveryAssets.Load<TextAsset>(Folder(chapter) + "MapData");
            return data != null && DarklightDeliveryAssets.Load<Sprite>(Folder(chapter) + "Map") != null ? data : null;
        }

        internal static bool Build(Transform root, int chapter, DarklightMapDefinition map)
        {
            if (!map.Approved) return false;
            var path = Folder(chapter);
            var image = DarklightDeliveryAssets.Load<Sprite>(path+"Map");
            var container = new GameObject(Scenery).transform;
            container.SetParent(root,false);
            var material = DarklightDeliveryAssets.Load<Material>("Darklight/ApprovedMaps/MapLit");
            if(material==null) throw new InvalidOperationException("O material URP dos mapas aprovados não está disponível.");
            var visual = container.gameObject.AddComponent<DarklightApprovedMapLifetime>();

            var ground = Sprite(container,"Composição aprovada",image,Vector2.zero,material,image.pixelsPerUnit/map.Art.pixelsPerUnit);
            ground.sortingOrder = -200;
            DarklightMap08DepthPilot.Attach(container, chapter, map);

            foreach(var detail in map.Art.floorDetails ?? Array.Empty<DarklightFloorDetail>())
            {
                if(string.IsNullOrEmpty(detail.asset)||detail.width<=0||detail.height<=0)continue;
                var art=DarklightDeliveryAssets.Load<Sprite>(path+"GroundDetail/"+detail.asset);
                if(art==null)continue;
                var center=map.Art.World(new Vector2(detail.x+detail.width*.5f,detail.y+detail.height*.5f));
                var renderer=Sprite(container,detail.asset,art,center,material,1);
                FitToMapPixels(renderer, detail.width, detail.height, map.Art.pixelsPerUnit);
                renderer.sortingOrder = detail.baseLayer ? -199 : -198;
            }

            foreach (var region in map.Art.foreground ?? Array.Empty<DarklightMapForeground>())
            {
                if (string.IsNullOrEmpty(region.asset)) continue;
                var cutout=DarklightDeliveryAssets.Load<Sprite>(path+"Foregrounds/"+region.asset);
                if (cutout == null) continue;
                Vector2 foot=map.Art.World(region.foot);
                var holder=new GameObject(region.name).transform;
                holder.SetParent(container,false);
                holder.localPosition=foot;
                int order = DarklightSorting.OrderForY(foot.y);
                var sorting = holder.gameObject.AddComponent<SortingGroup>();
                sorting.sortingOrder = order;
                var midpoint=map.Art.World(new Vector2(region.x+region.width*.5f,region.y+region.height*.5f));
                var renderer=Sprite(holder,"Plano elevado",cutout,midpoint-foot,material,1);
                FitToMapPixels(renderer, region.width, region.height, map.Art.pixelsPerUnit);
                renderer.sortingOrder = order;
                var occlusion = holder.gameObject.AddComponent<DarklightMapOcclusion>();
                if (cutout.rect.width > region.width || cutout.rect.height > region.height)
                    occlusion.UseRebuiltForeground(sorting);
                else
                    occlusion.UseBakedForeground();
            }

            var lighting=DarklightDeliveryAssets.Load<GameObject>(path+"Lighting");
            if(lighting!=null)
            {
                var lights=UnityEngine.Object.Instantiate(lighting,container,false);
                lights.name="LuzesModulares";
                visual.Configure(lights.transform,map.Art);
            }
            else
            {
                var lamps = new GameObject("LuzesModulares").transform;
                lamps.SetParent(container,false);
                foreach(var source in map.Art.lights ?? Array.Empty<DarklightMapLight>())
                {
                    var light = new GameObject(source.name).AddComponent<Light2D>();
                    light.transform.SetParent(lamps,false);
                    light.transform.localPosition=map.Art.World(source.point);
                    light.lightType=Light2D.LightType.Point;
                    light.targetSortingLayers=new[]{SortingLayer.NameToID("Default")};
                    light.blendStyleIndex=1;
                    light.color=ColorUtility.TryParseHtmlString(source.color,out var tint)?tint:Color.white;
                    light.intensity=Mathf.Clamp(source.intensity,0,.42f);
                    light.pointLightOuterRadius=source.radiusPixels/map.Art.pixelsPerUnit;
                    light.pointLightInnerRadius=light.pointLightOuterRadius*.13f;
                    light.falloffIntensity=.78f;
                }
                visual.Configure(lamps,map.Art);
            }
            BuildCollision(root,map);
            return true;
        }

        static SpriteRenderer Sprite(Transform parent,string name,Sprite sprite,Vector2 position,Material material,float scale)
        {
            var renderer=new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent,false);
            renderer.transform.localPosition=position;
            renderer.transform.localScale=Vector3.one*scale;
            renderer.sprite=sprite;
            renderer.sharedMaterial=material;
            return renderer;
        }

        static void FitToMapPixels(SpriteRenderer renderer, float width, float height, float pixelsPerUnit)
        {
            Vector2 targetSize = new Vector2(width, height) / pixelsPerUnit;
            Vector2 spriteSize = renderer.sprite.rect.size / renderer.sprite.pixelsPerUnit;
            renderer.transform.localScale = new Vector3(targetSize.x / spriteSize.x, targetSize.y / spriteSize.y, 1);
        }

        static void BuildCollision(Transform root,DarklightMapDefinition map)
        {
            var geometry=new GameObject("Colisão vetorial aprovada");
            geometry.transform.SetParent(root,false);
            geometry.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            var composite=geometry.AddComponent<CompositeCollider2D>();
            composite.geometryType=CompositeCollider2D.GeometryType.Polygons;
            composite.generationType=CompositeCollider2D.GenerationType.Manual;
            composite.sharedMaterial=DarklightNavigation.Frictionless;
            composite.vertexDistance=.005f;
            var outer=geometry.AddComponent<BoxCollider2D>();
            outer.offset=map.Bounds.center;
            outer.size=map.Bounds.size+Vector2.one*4;
            outer.compositeOperation=Collider2D.CompositeOperation.Merge;
            int sort=1;
            foreach (var outline in map.Art.walk) Add(outline,Collider2D.CompositeOperation.Difference);
            foreach (var obstacle in map.Art.blocked) Add(obstacle,Collider2D.CompositeOperation.Merge);
            Physics2D.SyncTransforms();
            composite.GenerateGeometry();
            root.gameObject.AddComponent<DarklightNavigation>().Initialize(map);

            void Add(DarklightMapShape ring,Collider2D.CompositeOperation op)
            {
                var collider=geometry.AddComponent<PolygonCollider2D>();
                collider.pathCount=1;
                collider.SetPath(0,Array.ConvertAll(ring.points,map.Art.World));
                collider.compositeOrder=sort++;
                collider.compositeOperation=op;
            }
        }
    }

    internal sealed class DarklightApprovedMapLifetime : MonoBehaviour
    {

        readonly System.Collections.Generic.List<(Light2D light,float intensity,float offset,bool crystal)> pulse=new();
        internal void Configure(Transform lights, DarklightMapArt art)
        {
            foreach(var source in art.lights??Array.Empty<DarklightMapLight>())
            {
                bool crystal=source.kind=="crystal";
                if(!crystal&&source.kind is not ("lantern" or "torch" or "candle" or "forge" or "flame" or "fire" or "brazier"))continue;
                var emitter=lights.Find(source.name)?.GetComponent<Light2D>();
                // The authored data is the authority on where a map is lit. A source the room prefab
                // does not carry yet (a lamp added to light a dark entrance) must still exist, or the
                // chapter loads with the player standing in the dark.
                if(emitter==null)emitter=Emitter(lights,art,source);
                if(emitter!=null)pulse.Add((emitter,emitter.intensity,pulse.Count*.43f,crystal));
            }
        }
        static Light2D Emitter(Transform parent,DarklightMapArt art,DarklightMapLight source)
        {
            if(parent==null||art==null)return null;
            var light=new GameObject(source.name).AddComponent<Light2D>();
            light.transform.SetParent(parent,false);
            light.transform.localPosition=art.World(source.point);
            light.lightType=Light2D.LightType.Point;
            light.targetSortingLayers=new[]{SortingLayer.NameToID("Default")};
            light.blendStyleIndex=1;
            light.color=ColorUtility.TryParseHtmlString(source.color,out var tint)?tint:Color.white;
            light.intensity=Mathf.Clamp(source.intensity,0,.42f);
            light.pointLightOuterRadius=Mathf.Max(.5f,source.radiusPixels/art.pixelsPerUnit);
            light.pointLightInnerRadius=light.pointLightOuterRadius*.13f;
            light.falloffIntensity=.78f;
            return light;
        }
        void LateUpdate()
        {
            float time=Time.time;
            bool steady=DarklightCampaign.Instance?.ReducedFlashes==true;
            var wind=DarklightWindController.Active;
            float impact=steady||wind==null?0f:wind.ActiveImpactStrength;
            foreach(var (light,initial,offset,crystal) in pulse)
            {
                if(light==null)continue;
                if(steady){light.intensity=initial;continue;}
                float variation=crystal ? Mathf.Sin(time*1.12f+offset)*.065f :
                    (Mathf.PerlinNoise(time*3.7f,offset)-.5f)*.14f;
                float flare=impact>0.01f ? Mathf.Sin(time*28f+offset)*impact*.12f : 0f;
                light.intensity=initial*(1+variation+flare);
            }
        }

    }
}
