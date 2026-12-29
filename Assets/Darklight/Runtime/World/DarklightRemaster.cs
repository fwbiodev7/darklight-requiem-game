using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Darklight
{
    [DefaultExecutionOrder(1800)]
    public sealed class DarklightRemaster:MonoBehaviour
    {
        public static readonly string[] QualityNames={"BAIXA","MEDIA","ALTA","ULTRA"};
        static int previewQuality=-1;
        public static int QualityLevel=>previewQuality>=0?previewQuality:Mathf.Max(1,Mathf.Clamp(DarklightSettings0662.Current.pixelFX,0,3));
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetPreviewQuality()=>previewQuality=-1;
        Camera camera;Transform player,mapRoot;Volume volume;ParticleSystem embers;
        readonly List<Light2D> lamps=new();readonly List<DarklightWholeShadow> shadows=new();
        readonly Dictionary<Material,Material> clones=new();Material spriteTemplate,shadowMaterial;
        readonly List<SpriteRenderer> boundSprites=new();
        readonly List<SpriteRenderer> litActors=new();
        readonly List<(Bounds Bounds, int Layer, int Order)> actorOcclusion=new();
        MaterialPropertyBlock textureBinding;
        static readonly int MainTexture=Shader.PropertyToID("_MainTex");
        static readonly int MatSpecId=Shader.PropertyToID("_MaterialSpecular");
        static readonly int MatRoughId=Shader.PropertyToID("_MaterialRoughness");
        static readonly int MatWetId=Shader.PropertyToID("_MaterialWetness");
        static readonly int MatEmissiveId=Shader.PropertyToID("_MaterialEmissive");
        static readonly int MatRimId=Shader.PropertyToID("_MaterialRim");
        static readonly int WindSwayId=Shader.PropertyToID("_WindSway");
        readonly Dictionary<SpriteRenderer, DarklightMaterialClass> materialClassCache=new();
        readonly HashSet<SpriteRenderer> materialAppliedSet=new();
        readonly Dictionary<SpriteRenderer, Texture> boundTextureCache=new();
        bool hasOtherGlobalLight;
        bool lastNormalsEnabled;
        int lastNormalStrength=-1;
        int lastBoundChapter=-1;
        static readonly (string Name, Color Color, float Intensity)[] Presets = {
            ("Night Rain", new Color(.43f,.54f,.76f), .82f),
            ("Overcast Day", new Color(1f,.93f,.81f), .88f),
            ("Dusk", new Color(1f,.72f,.49f), .81f),
            ("Gothic Interior", new Color(.62f,.49f,.57f), .82f),
            ("Veil Supernatural", new Color(.42f,.49f,.73f), .76f)
        };
        // Rua, Distrito, Catedral, Laboratório, Jardim, Observatório, Cripta, Véspera, Véu, Coração.
        static readonly int[] RegionPresets = { 0, 0, 3, 3, 1, 2, 3, 2, 4, 4 };
        public static string AmbientPresetName(int chapter) => Presets[RegionPresets[Mathf.Clamp(chapter,0,9)]].Name;
        internal static readonly Color ArconteLight = new Color(.24f,1f,.38f);
        internal static readonly Color ArconteViolet = new Color(.64f,.24f,1f);
        public static readonly Color UltimateLokiEmerald = new Color(.14f,.96f,.56f);
        internal static bool IsStoriesUltimate(DarklightCampaign game, int form) =>
            game != null && game.EquippedCosmetic == 1 && form == 2;
        int activeChapter = -1;
        const int ContactCapacity = 4;
        readonly Light2D[] contacts = new Light2D[ContactCapacity];
        readonly float[] contactStarts = new float[ContactCapacity];
        readonly float[] contactDurations = new float[ContactCapacity];
        readonly float[] contactStrengths = new float[ContactCapacity];
        readonly List<Light2D> flames = new();
        readonly List<Light2D> localSources = new();
        readonly Light2D[] selectedSources = new Light2D[15];
        readonly float[] selectedScores = new float[15];
        const int ProjectileLightCapacity = 3;
        readonly Light2D[] projectileLights = new Light2D[ProjectileLightCapacity];
        readonly List<SpriteRenderer> luminousProjectiles = new();
        readonly SpriteRenderer[] selectedProjectiles = new SpriteRenderer[ProjectileLightCapacity];
        readonly float[] projectileScores = new float[ProjectileLightCapacity];
        float nextLightSelection;
        readonly List<float> flameStrengths = new();
        static DarklightRemaster activeLighting;
        float nextScan;
        Light2D moon, weaponLight, arconteLight;
        Light2D[] modularLamps = System.Array.Empty<Light2D>();
        Color ambientFrom, ambientTarget;
        float intensityFrom, intensityTarget, ambientBlend;
        public void Initialize(Camera camera,Transform player,Transform mapRoot,int chapter)
        {
            textureBinding??=new MaterialPropertyBlock();
            activeChapter=chapter;
            this.camera=camera;this.player=player;this.mapRoot=mapRoot;
            spriteTemplate??=DarklightDeliveryAssets.Load<Material>("Darklight/Rendering/SpriteLit");shadowMaterial??=DarklightDeliveryAssets.Load<Material>("Darklight/Rendering/WholeShadow");
            if(spriteTemplate==null||shadowMaterial==null)return;
            if(volume==null)
            {
                volume=gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=Resources.Load<VolumeProfile>("Darklight/Rendering/Volume");
                var data=camera.GetComponent<UniversalAdditionalCameraData>()??camera.gameObject.AddComponent<UniversalAdditionalCameraData>();data.SetRenderer(0);data.renderPostProcessing=QualityLevel>0;data.antialiasing=AntialiasingMode.None;data.volumeLayerMask=1;
                camera.allowHDR=true;camera.allowMSAA=false;camera.allowDynamicResolution=false;
                CreateEmbers();
            }
            activeLighting=this;
            foreach(var light in lamps)
                if(light!=null&&light!=moon){light.enabled=false;Destroy(light.gameObject);}
            lamps.Clear();
            modularLamps=DarklightModularMaps.ReadLamps(mapRoot);
            luminousProjectiles.Clear();
            localSources.Clear();
            flames.Clear();
            flameStrengths.Clear();
            var preset=Presets[RegionPresets[Mathf.Clamp(chapter,0,9)]];
            ambientTarget=preset.Color;
            intensityTarget=preset.Intensity;
            if (mapRoot!=null && mapRoot.Find(DarklightApprovedMaps.Scenery)!=null)
            { ambientTarget=new Color(.96f,.97f,1f); intensityTarget=.96f; }
            if(moon==null)
                moon=Point("LuaAmbiente",player.position,ambientTarget,intensityTarget,0,true);
            else
                lamps.Add(moon);
            ambientFrom=moon.color;
            intensityFrom=moon.intensity;
            ambientBlend=0;
            if(mapRoot!=null&&mapRoot.name=="ArenaDeTreinamento")
            {
                foreach(Transform child in mapRoot)if(child.name=="BrasasDaArena")
                    Flame("Braseiro",child.position+Vector3.up*.45f,new Color(1,.55f,.23f),1.1f,4.5f);
            }
            else if(DarklightCampaign.Instance?.Map!=null)
            {
                var map=DarklightCampaign.Instance.Map;
                if(!DarklightModularMaps.IsActive(mapRoot))
                {
                    foreach(var p in map.Checkpoints)Flame("Lamparina",LampPosition(p),new Color(1,.62f,.28f),1.25f,5);
                    Point("Memoria",map.Ally+Vector2.up,new Color(.1f,.85f,.72f),.7f,4.5f);
                }
                if(mapRoot!=null)foreach(Transform child in mapRoot)
                    if(child.name.StartsWith("Tocha",System.StringComparison.OrdinalIgnoreCase)||
                       child.name.StartsWith("Braseiro",System.StringComparison.OrdinalIgnoreCase))
                        Flame("Tocha",child.position+Vector3.up*.45f,new Color(1,.46f,.19f),1.05f,4);
            }
            // Dedicated transient lights are excluded from the static-light quality budget.
            if(weaponLight==null)
                weaponLight=Point("AuraFabius",player.position,DarklightFormController.ColorRuptura,0,2.8f,tracked:false);
            if(arconteLight==null)
                arconteLight=Point("AuraArconte",player.position,ArconteLight,0,3.4f,tracked:false);
            weaponLight.enabled=arconteLight.enabled=false;
            for(int i=0;i<contacts.Length;i++)
            {
                if(contacts[i]==null)
                    contacts[i]=Point("LuzDeContato",player.position,Color.white,0,2,tracked:false);
                contacts[i].enabled=false;
            }
            foreach(var light in lamps)
                if(light!=null&&light.lightType!=Light2D.LightType.Global)localSources.Add(light);
            foreach(var light in modularLamps)
                if(light!=null&&light.lightType!=Light2D.LightType.Global)localSources.Add(light);
            for(int i=0;i<projectileLights.Length;i++)
            {
                if(projectileLights[i]==null)
                    projectileLights[i]=Point("LuzDeProjetil",player.position,Color.white,0,1,tracked:false);
                projectileLights[i].shadowIntensity=0;
                projectileLights[i].enabled=false;
            }
            boundSprites.Clear();litActors.Clear();
            materialAppliedSet.Clear();
            boundTextureCache.Clear();
            materialClassCache.Clear();
            lastNormalStrength=-1;
            hasOtherGlobalLight=CheckOtherGlobalLight();
            ApplyQuality();SyncScene();nextScan=Time.unscaledTime+2.0f;
        }
        void Flame(string name, Vector3 position, Color tint, float strength, float radius)
        {
            flames.Add(Point(name,position,tint,strength,radius));
            flameStrengths.Add(strength);
        }
        Light2D Point(string name,Vector3 point,Color color,float intensity,float radius,bool global=false,bool tracked=true)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.position=point;
            var light=go.AddComponent<Light2D>();light.lightType=global?Light2D.LightType.Global:Light2D.LightType.Point;light.color=color;light.intensity=intensity;
            if(!global)
            {
                light.pointLightOuterRadius=radius;light.pointLightInnerRadius=.07f;
                light.falloffIntensity=.72f;light.shadowIntensity=.6f;
            }
            if(tracked)lamps.Add(light);
            return light;
        }
        internal static void ContactLight(Vector3 position, Color tint, float intensity, float radius, float duration)
        {
            var lighting=activeLighting;
            if(lighting==null||!lighting.isActiveAndEnabled||QualityLevel==0||
               DarklightCampaign.Instance?.ReducedFlashes==true)return;
            int slot=0;
            for(int i=0;i<ContactCapacity;i++)
            {
                if(!lighting.contacts[i].enabled){slot=i;break;}
                if(lighting.contactStarts[i]<lighting.contactStarts[slot])slot=i;
            }
            var light=lighting.contacts[slot];
            light.transform.position=position;
            light.color=tint;
            light.pointLightOuterRadius=radius;
            light.intensity=intensity;
            light.enabled=true;
            lighting.contactStarts[slot]=Time.unscaledTime;
            lighting.contactDurations[slot]=duration;
            lighting.contactStrengths[slot]=intensity;
            DarklightWindController.PulseImpact(position, Mathf.Clamp01(intensity));
        }
        internal static Vector2 LampPosition(Vector2 checkpoint) => checkpoint + new Vector2(.6f,-1.6f);

        void CreateEmbers()
        {
            var go=new GameObject("ParticulasDoEclipse");go.transform.SetParent(transform,false);embers=go.AddComponent<ParticleSystem>();embers.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=embers.main;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(3,5);main.startSpeed=new ParticleSystem.MinMaxCurve(.08f,.22f);main.startSize=new ParticleSystem.MinMaxCurve(.018f,.035f);main.startColor=new Color(1,.45f,.13f,.3f);main.maxParticles=70;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=embers.emission;emission.rateOverTime=12;var shape=embers.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(16,9,1);
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=Resources.Load<Material>("Darklight/SmallTransformationAura");renderer.sortingOrder=500;embers.Play();
        }
        const string ShadowModeKey="Darklight.ShadowQuality", ShadowPowerKey="Darklight.ShadowStrength",
            ActorLightKey="Darklight.ActorLighting", NormalMapsKey="Darklight.NormalMaps",
            HdPixelKey="Darklight.HdPixel", NormalStrengthKey="Darklight.NormalStrength",
            Hd25EffectsKey="Darklight.Hd25Effects";
        static readonly int Hd25IntensityId=Shader.PropertyToID("_DLHd25Intensity");
        float lastHd25Sent=-1f;
        static int ReadGraphics(string key,int fallback,int max) =>
            previewQuality>=0 ? fallback : Mathf.Clamp(PlayerPrefs.GetInt(key,fallback),0,max);
        public static int ShadowQuality => previewQuality>=0 ? QualityLevel : Mathf.Clamp(DarklightSettings0662.Current.shadows,0,3);
        public static int ShadowStrength => previewQuality>=0?100:Mathf.Clamp(DarklightSettings0662.Current.shadowStrength,0,180);
        public static int ActorLighting => previewQuality>=0 ? 100 : DarklightSettings0662.Current.lighting==0 ? 0 : Mathf.Clamp(DarklightSettings0662.Current.actorLight,0,200);
        public static bool NormalMapsEnabled => previewQuality>=0 ? QualityLevel>=2 : DarklightSettings0662.Current.normals;
        public static bool HdPixelEnabled => previewQuality>=0 ? QualityLevel>=1 : DarklightSettings0662.Current.hdPixel;
        public static int NormalStrengthPercent => previewQuality>=0?100:Mathf.Clamp(DarklightSettings0662.Current.relief,0,200);
        public static int Hd25EffectsPercent => previewQuality>=0 ? 100 : Mathf.Clamp(DarklightSettings0662.Current.hd25,0,200);
        public static bool CustomGraphics => ShadowQuality!=QualityLevel || ShadowStrength!=100 ||
            ActorLighting!=100 || NormalMapsEnabled!=(QualityLevel>=2) ||
            HdPixelEnabled!=(QualityLevel>=1) || NormalStrengthPercent!=100 ||
            Hd25EffectsPercent!=100 ||
            PlayerPrefs.GetInt("Darklight.Atmosphere",1)!=1;

        public void ApplyGraphicsPreset(int level)
        {
            PlayerPrefs.DeleteKey(ShadowModeKey);
            PlayerPrefs.DeleteKey(ShadowPowerKey);
            PlayerPrefs.DeleteKey(ActorLightKey);
            PlayerPrefs.DeleteKey(NormalMapsKey);
            PlayerPrefs.DeleteKey(HdPixelKey);
            PlayerPrefs.DeleteKey(NormalStrengthKey);
            PlayerPrefs.DeleteKey(Hd25EffectsKey);
            PlayerPrefs.SetInt("Darklight.Atmosphere",1);
            DarklightAtmosphereController.Current?.SetEffectsEnabled(true);
            SetQuality(level);
            PushHd25Global(true);
            if (!NormalMapsEnabled)
                DarklightNormalMapRegistry.UnloadUnused();
        }
        void PushHd25Global(bool force=false)
        {
            float v=Hd25EffectsPercent*.01f;
            if(!force && Mathf.Abs(v-lastHd25Sent)<.001f)return;
            lastHd25Sent=v;
            Shader.SetGlobalFloat(Hd25IntensityId,v);
        }
        void SetGraphicsValue(string key,int value,int maximum)
        {
            previewQuality=-1;
            var settings=DarklightSettings0662.Current;
            switch(key)
            {
                case ShadowModeKey:settings.shadows=Mathf.Clamp(value,0,3);break;
                case ShadowPowerKey:settings.shadowStrength=Mathf.Clamp(value,0,180);break;
                case ActorLightKey:settings.actorLight=Mathf.Clamp(value,0,200);break;
                case NormalMapsKey:settings.normals=value!=0;break;
                case HdPixelKey:settings.hdPixel=value!=0;break;
                case NormalStrengthKey:settings.relief=Mathf.Clamp(value,0,200);break;
                case Hd25EffectsKey:settings.hd25=Mathf.Clamp(value,0,200);break;
            }
            PlayerPrefs.SetInt(key,Mathf.Clamp(value,0,maximum));
            PlayerPrefs.Save();
            nextLightSelection=0;
        }
        public void SetShadowQuality(int mode)=>SetGraphicsValue(ShadowModeKey,mode,3);
        public void SetShadowStrength(int value)=>SetGraphicsValue(ShadowPowerKey,value,180);
        public void SetActorLighting(int value)=>SetGraphicsValue(ActorLightKey,value,200);
        public void SetNormalMaps(bool enabled)
        {
            SetGraphicsValue(NormalMapsKey, enabled ? 1 : 0, 1);
            if (!enabled)
            {
                DarklightNormalMapRegistry.UnloadUnused();
                Resources.UnloadUnusedAssets();
            }
        }
        public void SetHdPixel(bool enabled)=>SetGraphicsValue(HdPixelKey,enabled?1:0,1);
        public void SetNormalStrength(int value)=>SetGraphicsValue(NormalStrengthKey,value,200);
        public void SetHd25Effects(int value){SetGraphicsValue(Hd25EffectsKey,value,200);PushHd25Global(true);}
        internal int ProjectionMode { get; private set; }
        internal float ProjectionPower { get; private set; }

        public void SetQuality(int quality,bool persist=true)
        {
            quality=Mathf.Clamp(quality,0,3);previewQuality=persist?-1:quality;
            if(persist){PlayerPrefs.SetInt("Darklight.VisualQuality",quality);PlayerPrefs.Save();}ApplyQuality();
        }
        public void RefreshVideo() { ApplyQuality(); SyncScene(); PushHd25Global(true); }
        void ApplyQuality()
        {
            int q=QualityLevel;
            SelectLocalLights();
            nextLightSelection=0;
            if(volume!=null){volume.enabled=q>0 && DarklightSettings0662.Current.postFX;volume.weight=q==1?.65f:1;}
            if(camera!=null){var data=camera.GetComponent<UniversalAdditionalCameraData>();if(data!=null)data.renderPostProcessing=q>0 && DarklightSettings0662.Current.postFX;}
            if(embers!=null){var main=embers.main;main.maxParticles=new[]{0,40,70,96}[DarklightVideo0662.Particles];var emission=embers.emission;emission.rateOverTime=new[]{0,7,12,16}[DarklightVideo0662.Particles];}
        }
        public void SyncScene()
        {
            boundSprites.Clear();litActors.Clear();
            bool normals=NormalMapsEnabled;
            int nStrength=NormalStrengthPercent;
            bool globalNormalsChanged=normals!=lastNormalsEnabled || nStrength!=lastNormalStrength || activeChapter!=lastBoundChapter;
            if(globalNormalsChanged)
            {
                materialAppliedSet.Clear();
                boundTextureCache.Clear();
                lastNormalsEnabled=normals;
                lastNormalStrength=nStrength;
                lastBoundChapter=activeChapter;
            }
            hasOtherGlobalLight=CheckOtherGlobalLight();
            foreach(var r in FindObjectsByType<SpriteRenderer>())
            {
                if(r.sharedMaterial==null)continue;
                bool actor=r.name=="FabioVisual"||r.GetComponentInParent<DarklightEnemy>()!=null||
                    r.name=="IcaroNox"||r.name=="LyraMoreau"||r.name=="KaelAliado"||
                    r.name=="KaelPurificado"||r.name=="MatriarcaApresentacao"||
                    r.GetComponentInParent<DarklightCampaignAlly>()!=null;
                if(actor)
                {
                    litActors.Add(r);
                    if((r.sharedMaterial.shader.name=="Darklight/PixelSprite" || r.sharedMaterial.shader.name=="Darklight/Remaster/SpriteLit")
                        && r.GetComponent<DarklightWholeShadow>()==null)
                    {
                        var shadow=r.gameObject.AddComponent<DarklightWholeShadow>();
                        shadow.Initialize(r,shadowMaterial,this);
                        shadows.Add(shadow);
                    }
                }
                if(r.sharedMaterial.shader.name=="Darklight/Remaster/SpriteLit") { boundSprites.Add(r);BindSpriteTexture(r);continue; }
                if(r.sharedMaterial.shader.name!="Darklight/PixelSprite")continue;
                var source=r.sharedMaterial;
                if(!clones.TryGetValue(source,out var lit))
                {
                    lit=new Material(spriteTemplate){name="Remaster_"+source.name};
                    if(source.HasProperty("_MainTex")){lit.SetTexture("_MainTex",source.GetTexture("_MainTex"));lit.SetTextureScale("_MainTex",source.GetTextureScale("_MainTex"));lit.SetTextureOffset("_MainTex",source.GetTextureOffset("_MainTex"));}
                    if(source.HasProperty("_Color"))lit.SetColor("_Color",source.GetColor("_Color"));if(source.HasProperty("_AlphaClip"))lit.SetFloat("_AlphaClip",source.GetFloat("_AlphaClip"));clones.Add(source,lit);
                }
                r.sharedMaterial=lit;
                boundSprites.Add(r);BindSpriteTexture(r);
            }
            if(mapRoot!=null&&!DarklightModularMaps.IsActive(mapRoot))
            foreach(var collider in mapRoot.GetComponentsInChildren<Collider2D>())
            {
                if(collider.isTrigger||collider.GetComponent<ShadowCaster2D>()!=null)continue;
                collider.gameObject.AddComponent<ShadowCaster2D>();
            }
        }
        // Custom URP sprite materials can otherwise retain the preceding draw's texture.
        // Bind the complete current sheet per renderer, preserving every other property.
        void ApplyMaterialProfile(SpriteRenderer renderer, DarklightMaterialClass cls)
        {
            if(renderer==null)return;
            var prof=DarklightGothicEclipseProfiles.ForChapter(activeChapter>=0?activeChapter:7);
            float spec,rough,wet,emissive,rim,sway;
            switch(cls)
            {
                case DarklightMaterialClass.Metal:
                    spec=0.82f;rough=0.20f;wet=prof.Wetness*0.35f;emissive=0.0f;rim=0.45f;sway=0.0f;break;
                case DarklightMaterialClass.Foliage:
                    spec=0.14f;rough=0.72f;wet=prof.Wetness*0.25f;emissive=0.0f;rim=0.28f;sway=0.85f;break;
                case DarklightMaterialClass.Cloth:
                    spec=0.10f;rough=0.86f;wet=prof.Wetness*0.20f;emissive=0.0f;rim=0.22f;sway=0.65f;break;
                case DarklightMaterialClass.Magic:
                    spec=0.55f;rough=0.25f;wet=0.0f;emissive=0.85f;rim=0.65f;sway=0.12f;break;
                case DarklightMaterialClass.Wood:
                    spec=0.16f;rough=0.78f;wet=prof.Wetness*0.30f;emissive=0.0f;rim=0.18f;sway=0.0f;break;
                case DarklightMaterialClass.Skin:
                    spec=0.22f;rough=0.62f;wet=0.0f;emissive=0.0f;rim=0.32f;sway=0.0f;break;
                default: // Stone / rigid architecture
                    spec=prof.SpecularStrength*0.55f;rough=prof.Roughness;wet=prof.Wetness;emissive=0.0f;rim=prof.RimStrength;sway=0.0f;break;
            }
            textureBinding.SetFloat(MatSpecId,spec);
            textureBinding.SetFloat(MatRoughId,rough);
            textureBinding.SetFloat(MatWetId,wet);
            textureBinding.SetFloat(MatEmissiveId,emissive);
            textureBinding.SetFloat(MatRimId,rim);
            textureBinding.SetFloat(WindSwayId,sway);
        }

        void BindSpriteTexture(SpriteRenderer renderer)
        {
            if(renderer==null||renderer.sprite==null)return;
            var currentTex=renderer.sprite.texture;
            bool normals=NormalMapsEnabled;
            int nStrengthPct=NormalStrengthPercent;
            if(materialAppliedSet.Contains(renderer) &&
               boundTextureCache.TryGetValue(renderer,out var cachedTex) && cachedTex==currentTex)
                return;
            renderer.GetPropertyBlock(textureBinding);
            bool texChanged=textureBinding.GetTexture(MainTexture)!=currentTex;
            if(texChanged) textureBinding.SetTexture(MainTexture,currentTex);
            bool matChanged=!materialAppliedSet.Contains(renderer);
            if(matChanged)
            {
                if(!materialClassCache.TryGetValue(renderer,out var cls))
                {
                    cls=DarklightGothicEclipseProfiles.ClassifyMaterial(renderer.name);
                    if(cls==DarklightMaterialClass.Stone && renderer.sprite!=null)
                        cls=DarklightGothicEclipseProfiles.ClassifyMaterial(renderer.sprite.name);
                    materialClassCache[renderer]=cls;
                }
                ApplyMaterialProfile(renderer,cls);
                materialAppliedSet.Add(renderer);
            }
            float nStrength=nStrengthPct*.01f;
            bool bound=DarklightNormalMapRegistry.Apply(renderer,textureBinding,normals,nStrength,activeChapter);
            if(texChanged || matChanged || bound || !normals) renderer.SetPropertyBlock(textureBinding);
            boundTextureCache[renderer]=currentTex;
        }
        void UpdateActorLighting()
        {
            var atmosphere=DarklightAtmosphereController.Current;
            float strength=QualityLevel>0&&atmosphere!=null&&atmosphere.isActiveAndEnabled&&atmosphere.EffectsEnabled?atmosphere.Intensity:0;
            float lightingScale=ActorLighting*.01f;
            foreach(var actor in litActors)
            {
                if(actor==null||actor.sprite==null)continue;
                var center=actor.bounds.center;
                var light=SampleLight(center);
                float best=light.peak;
                best*=strength;
                actor.GetPropertyBlock(textureBinding);
                textureBinding.SetVector("_ActorTexel",new Vector4(1f/actor.sprite.texture.width,1f/actor.sprite.texture.height,0,0));
                textureBinding.SetFloat("_ActorLightStrength",Mathf.Min(.95f,best*1.55f)*lightingScale);
                if(light.sum > .0001f)
                {
                    Vector2 direction = light.toward / light.sum;
                    textureBinding.SetVector("_ActorLightDirection",new Vector4(direction.x,direction.y,actor.flipX?-direction.x:direction.x,actor.flipY?-direction.y:direction.y));
                    textureBinding.SetColor("_ActorLightColor",light.color / light.sum);
                    textureBinding.SetVector("_ActorLightBounds",new Vector4(center.x,center.y,Mathf.Max(.01f,actor.bounds.extents.x),Mathf.Max(.01f,actor.bounds.extents.y)));
                }
                actor.SetPropertyBlock(textureBinding);
            }
        }
        public Vector2 ShadowDirection(Vector2 foot,out float length) => ShadowDirection(foot,out length,out _);
        public Vector2 ShadowDirection(Vector2 foot,out float length,out float strength)
        {
            // Fade smoothly into ambient projection at a light's edge; scale length & contrast by strongest local light.
            var light = SampleLight(foot);
            float focus = Mathf.Clamp01(light.peak * 3.6f);
            Vector2 ambient = new Vector2(.42f,-.32f);
            Vector2 directional = light.sum > .0001f ? -light.toward / light.sum * Mathf.Lerp(.76f,1.16f,focus) : ambient;
            var vector = light.sum > .0001f ? Vector2.Lerp(ambient, directional, focus) : ambient;
            length = Mathf.Clamp(vector.magnitude, .42f, 1.18f);
            strength = Mathf.Lerp(.85f, 1.45f, focus);
            return vector.normalized;
        }
        // Pool reuse can clear the property block without changing the texture.
        internal static void InvalidateSpriteBinding(SpriteRenderer actor)
        {
            if (activeLighting == null || actor == null) return;
            activeLighting.materialAppliedSet.Remove(actor);
            activeLighting.materialClassCache.Remove(actor);
            activeLighting.boundTextureCache.Remove(actor);
        }

        internal static void TrackVisibleActor(SpriteRenderer actor)
        {
            var lighting=activeLighting;
            if(lighting==null||actor==null)return;
            if(!lighting.litActors.Contains(actor))
            {
                lighting.litActors.Add(actor);
                lighting.nextScan=0f;
            }
        }
        internal static int OrderBehindActors(Bounds bounds,int layer,int original)
        {
            var lighting=activeLighting;
            if(lighting==null)return original;
            int order=original;
            foreach(var actor in lighting.actorOcclusion)
                if(actor.Layer==layer&&actor.Order<=order&&
                   bounds.min.x<actor.Bounds.max.x&&bounds.max.x>actor.Bounds.min.x&&
                   bounds.min.y<actor.Bounds.max.y&&bounds.max.y>actor.Bounds.min.y)
                    order=actor.Order-1;
            return order;
        }
        // Returns true only when an actor whose feet are behind the structure (higher Y)
        // is visually overlapped by the structure's sprite bounds. Keeps real occlusion intact.
        internal static bool HasOccludedActorBehind(Bounds bounds,int layer,int structureOrder)
        {
            var lighting=activeLighting;
            if(lighting==null)return false;
            foreach(var actor in lighting.actorOcclusion)
                if(actor.Layer==layer&&actor.Order<structureOrder&&
                   bounds.min.x<actor.Bounds.max.x&&bounds.max.x>actor.Bounds.min.x&&
                   bounds.min.y<actor.Bounds.max.y&&bounds.max.y>actor.Bounds.min.y)
                    return true;
            return false;
        }
        void LateUpdate()
        {
            if(spriteTemplate==null||player==null)return;
            ProjectionMode=ShadowQuality;
            ProjectionPower=ShadowStrength*.01f;
            PushHd25Global();
            bool curNormals=NormalMapsEnabled;
            int curStrength=NormalStrengthPercent;
            if(curNormals!=lastNormalsEnabled || curStrength!=lastNormalStrength || activeChapter!=lastBoundChapter)
            {
                materialAppliedSet.Clear();
                boundTextureCache.Clear();
                lastNormalsEnabled=curNormals;
                lastNormalStrength=curStrength;
                lastBoundChapter=activeChapter;
            }
            foreach(var renderer in boundSprites)BindSpriteTexture(renderer);
            float time=DarklightCombatLab.Instance?.Player.Model.Clock??Time.time;
            var game=DarklightCampaign.Instance;
            bool reduced=game?.ReducedFlashes==true || DarklightSettings0662.Current.flashes<=0;
            if(moon!=null&&ambientBlend<1)
            {
                ambientBlend=Mathf.Min(1,ambientBlend+Time.unscaledDeltaTime/.8f);
                float blend=Mathf.SmoothStep(0,1,ambientBlend);
                moon.color=Color.Lerp(ambientFrom,ambientTarget,blend);
                moon.intensity=Mathf.Lerp(intensityFrom,intensityTarget,blend);
            }
            int form=game?.PresentedForm??0;
            bool showAuras=QualityLevel>0&&game?.Active==true;
            bool isLokiUlt=showAuras&&IsStoriesUltimate(game,form);
            // Disable global green wash/filter around Ultimate Loki so his sprite keeps true obsidian/gold contrast.
            DarklightWindController.SetLokiResonance(player.position, 0f);
            DarklightWindController.NotifyPlayerMove(player.position);
            weaponLight.enabled=showAuras&&form>0;
            if(weaponLight.enabled)
            {
                bool lokiUltimate=IsStoriesUltimate(game,form);
                float pulse=reduced?0f:Mathf.Sin(time*3.8f)*.04f;
                weaponLight.transform.position=player.position+Vector3.up*(form==2?1.2f:.85f);
                weaponLight.color=lokiUltimate?new Color(.96f,.97f,.95f):(form==2?new Color(1f,.32f,.43f):DarklightFormController.ColorRuptura);
                weaponLight.pointLightOuterRadius=lokiUltimate?2.6f:(form==2?4f:2.8f);
                weaponLight.intensity=reduced?(lokiUltimate?.18f:.33f):(lokiUltimate?.22f+pulse:form==2?.63f:.54f);
            }
            var boss=showAuras?game.CurrentBoss:null;
            arconteLight.enabled=boss!=null&&boss.IsLucius&&boss.LuciusView?.appearance==DarklightLuciusAppearance.Arconte;
            if(arconteLight.enabled)
            {
                arconteLight.transform.position=boss.transform.position+Vector3.up*.95f;
                arconteLight.color=boss.Phase>=3?Color.Lerp(ArconteLight,ArconteViolet,.55f):ArconteLight;
                arconteLight.intensity=reduced?.38f:.69f;
            }
            for(int i=0;i<contacts.Length;i++)
            {
                var contact=contacts[i];
                if(!contact.enabled)continue;
                float elapsed=(Time.unscaledTime-contactStarts[i])/contactDurations[i];
                if(reduced||QualityLevel==0||elapsed>=1)contact.enabled=false;
                else contact.intensity=contactStrengths[i]*(1-elapsed)*(1-elapsed);
            }
            for(int i=0;i<flames.Count;i++)
                if(flames[i]!=null&&flames[i].enabled)
                    flames[i].intensity=flameStrengths[i]+(reduced?0:Mathf.Sin(time*2.1f+i)*.045f);
            if(embers!=null){embers.transform.position=camera.transform.position+Vector3.forward*10;var main=embers.main;main.simulationSpeed=DarklightCampaign.Instance?.Active==true?1:0;}
            if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+2.0f;SyncScene();}
            if(Time.unscaledTime>=nextLightSelection)
            {
                SelectLocalLights();
                nextLightSelection=Time.unscaledTime+.12f;
            }
            UpdateProjectileLights(reduced);
            UpdateActorLighting();
            actorOcclusion.Clear();
            foreach(var actor in litActors)
                if(actor!=null&&actor.sprite!=null&&actor.enabled&&actor.gameObject.activeInHierarchy&&actor.color.a>.01f)
                    actorOcclusion.Add((actor.bounds,actor.sortingLayerID,actor.sortingOrder));
        }

        // Keep the same hard light budget while selecting sources around the player's actual view.
        // Source order in a prefab must not decide which streets receive dynamic lighting.
        bool CheckOtherGlobalLight()
        {
            foreach(var l in Object.FindObjectsByType<Light2D>())
                if(l!=null&&l!=moon&&l.enabled&&l.lightType==Light2D.LightType.Global)return true;
            return false;
        }
        bool HasOtherGlobalLight() => hasOtherGlobalLight;
        void SelectLocalLights()
        {
            if(moon!=null&&!HasOtherGlobalLight())moon.enabled=true;
            System.Array.Clear(selectedSources,0,selectedSources.Length);
            System.Array.Clear(selectedScores,0,selectedScores.Length);
            int lightQuality=Mathf.Clamp(DarklightSettings0662.Current.lighting,0,3);
            int count=lightQuality==0 ? 0 : 3+lightQuality*4;
            Vector2 focus=camera!=null?(Vector2)camera.transform.position:(Vector2)player.position;
            foreach(var light in localSources)
            {
                if(light==null)continue;
                if(count==0||!light.gameObject.activeInHierarchy||light.intensity<=0){light.enabled=false;continue;}
                float radius=Mathf.Max(.1f,light.pointLightOuterRadius);
                float distance=Vector2.Distance(focus,light.transform.position);
                float halfHeight=camera!=null?camera.orthographicSize:5;
                float halfWidth=camera!=null?halfHeight*camera.aspect:9;
                Vector2 offset=(Vector2)light.transform.position-focus;
                if(Mathf.Abs(offset.x)>halfWidth+radius||Mathf.Abs(offset.y)>halfHeight+radius){light.enabled=false;continue;}
                float score=light.intensity/(1+Mathf.Max(0,distance-radius)*Mathf.Max(0,distance-radius));
                int slot=count-1;
                if(selectedSources[slot]!=null)
                {
                    // Only toggle a light when it falls out of the selected set. Disabling and
                    // enabling the winners on every scan re-registers every Light2D with URP.
                    if(score<=selectedScores[slot]){light.enabled=false;continue;}
                    selectedSources[slot].enabled=false;
                }
                while(slot>0&&(selectedSources[slot-1]==null||score>selectedScores[slot-1]))
                {
                    selectedSources[slot]=selectedSources[slot-1];
                    selectedScores[slot]=selectedScores[slot-1];
                    slot--;
                }
                selectedSources[slot]=light;
                selectedScores[slot]=score;
            }
            int mode=ShadowQuality, strength=ShadowStrength;
            for(int i=0;i<count;i++)
            {
                var light=selectedSources[i];
                if(light==null)continue;
                light.enabled=true;
                light.shadowsEnabled=mode>=2&&strength>0&&i<(mode==3?5:3);
                light.shadowIntensity=.006f*strength;
            }
        }

        struct LocalLight
        {
            public float peak, sum;
            public Vector2 toward;
            public Color color;
            public void Add(Light2D source, Vector2 point)
            {
                if (source == null || !source.isActiveAndEnabled || source.intensity <= 0) return;
                Vector2 offset = (Vector2)source.transform.position - point;
                float radius = Mathf.Max(.1f, source.pointLightOuterRadius);
                if (offset.sqrMagnitude >= radius*radius) return;
                float distance = offset.magnitude;
                float reach = 1 - distance / radius;
                float energy = reach * reach * source.intensity;
                peak = Mathf.Max(peak, energy);
                sum += energy;
                toward += offset * (energy / Mathf.Max(.25f, distance));
                color += source.color.linear * energy;
            }
        }
        internal void RegisterReviewLight(Light2D lamp) => localSources.Add(lamp);

        LocalLight SampleLight(Vector2 point)
        {
            LocalLight sample = default;
            foreach(var light in localSources) sample.Add(light,point);
            sample.Add(DarklightCampaign.Instance?.CampaignPortalLight,point);
            sample.Add(weaponLight,point);
            sample.Add(arconteLight,point);
            foreach(var light in contacts) sample.Add(light,point);
            foreach(var light in projectileLights) sample.Add(light,point);
            return sample;
        }

        internal static void RegisterProjectileLight(SpriteRenderer source)
        {
            var lighting=activeLighting;
            if(lighting!=null&&!lighting.luminousProjectiles.Contains(source))
                lighting.luminousProjectiles.Add(source);
        }

        internal static void ReleaseProjectileLight(SpriteRenderer source)
        {
            var lighting=activeLighting;
            if(lighting!=null)lighting.luminousProjectiles.Remove(source);
        }

        void UpdateProjectileLights(bool reduced)
        {
            System.Array.Clear(selectedProjectiles,0,selectedProjectiles.Length);
            System.Array.Clear(projectileScores,0,projectileScores.Length);
            int capacity=reduced?0:Mathf.Clamp(DarklightSettings0662.Current.lighting,0,3);
            Vector2 focus=camera!=null?(Vector2)camera.transform.position:(Vector2)player.position;
            for(int index=luminousProjectiles.Count-1;index>=0;index--)
            {
                var source=luminousProjectiles[index];
                if(source==null){luminousProjectiles.RemoveAt(index);continue;}
                if(capacity==0||!source.enabled||!source.gameObject.activeInHierarchy||source.sprite==null)continue;
                float score=1/(1+((Vector2)source.transform.position-focus).sqrMagnitude);
                int slot=capacity-1;
                if(selectedProjectiles[slot]!=null&&score<=projectileScores[slot])continue;
                while(slot>0&&(selectedProjectiles[slot-1]==null||score>projectileScores[slot-1]))
                {
                    selectedProjectiles[slot]=selectedProjectiles[slot-1];
                    projectileScores[slot]=projectileScores[slot-1];
                    slot--;
                }
                selectedProjectiles[slot]=source;
                projectileScores[slot]=score;
            }
            for(int i=0;i<projectileLights.Length;i++)
            {
                var light=projectileLights[i];
                var source=selectedProjectiles[i];
                light.enabled=source!=null;
                if(source==null)continue;
                light.transform.position=source.bounds.center;
                var presentation=source.GetComponent<DarklightProjectilePresentation>();
                light.color=presentation!=null?presentation.LightColor:source.color;
                light.pointLightOuterRadius=presentation!=null&&presentation.IsLadyBullet?.65f:1.12f;
                light.intensity=.22f*Mathf.Clamp01(source.color.a);
            }
        }

        void OnDisable()
        {
            foreach(var source in localSources)if(source!=null)source.enabled=false;
            foreach(var light in contacts)if(light!=null)light.enabled=false;
            foreach(var light in projectileLights)if(light!=null)light.enabled=false;
            if(weaponLight!=null)weaponLight.enabled=false;
            if(arconteLight!=null)arconteLight.enabled=false;
            if(moon!=null)moon.enabled=false;
            nextLightSelection=0;
        }

        void OnDestroy(){if(activeLighting==this)activeLighting=null;foreach(var material in clones.Values)Destroy(material);}
    }
    [DefaultExecutionOrder(2000)] public sealed class DarklightWholeShadow:MonoBehaviour
    {
        SpriteRenderer source;DarklightRemaster lights;Mesh mesh;MeshRenderer display;Sprite previous;
        Vector2[] points;Vector3[] vertices;int[] triangles;MaterialPropertyBlock block;
        bool hadStance;
        void OnDisable(){if(display!=null)display.enabled=false;}
        public void Initialize(SpriteRenderer source,Material material,DarklightRemaster lights)
        {
            this.source=source;this.lights=lights;var go=new GameObject("SombraDaFiguraInteira");go.transform.SetParent(source.transform.parent,false);
            mesh=new Mesh{name="Whole moving silhouette"};mesh.MarkDynamic();go.AddComponent<MeshFilter>().sharedMesh=mesh;display=go.AddComponent<MeshRenderer>();display.sharedMaterial=material;block=new MaterialPropertyBlock();
        }
        void LateUpdate()
        {
            if(source==null||display==null)return;
            display.enabled=source.enabled&&source.sprite!=null&&lights.ProjectionMode>0&&lights.ProjectionPower>0&&source.gameObject.activeInHierarchy;
            if(!display.enabled)return;
            source.GetPropertyBlock(block);
            Vector4 stance = block.GetVector("_UnarmedResponse");
            bool articulated = stance.w != 0;
            if(previous!=source.sprite || articulated!=hadStance)
            {
                hadStance=articulated;
                previous=source.sprite;
                points=previous.vertices;
                var uv=previous.uv;
                var input=previous.triangles;
                // The animated idle lattice is a full rectangular sheet. Only its corners
                // are needed for the ground projection.
                if(!articulated && points.Length==625 && previous.name.StartsWith("FabiusStoriesV3_",System.StringComparison.Ordinal))
                {
                    points=new[]{points[0],points[24],points[600],points[624]};
                    uv=new[]{uv[0],uv[24],uv[600],uv[624]};
                    input=new ushort[]{0,2,3,0,3,1};
                }
                int n=points.Length;
                if(vertices==null || vertices.Length!=n+4) vertices=new Vector3[n+4];
                if(triangles==null || triangles.Length!=input.Length+6) triangles=new int[input.Length+6];
                for(int i=0;i<input.Length;i++) triangles[i]=input[i];
                int j=input.Length;
                triangles[j]=n;triangles[j+1]=n+2;triangles[j+2]=n+3;
                triangles[j+3]=n;triangles[j+4]=n+3;triangles[j+5]=n+1;
                System.Array.Resize(ref uv,n+4);
                for(int k=0;k<4;k++) uv[n+k]=new Vector2(-3+(k%2)*2,k/2*2-1);
                mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            }
            Vector2 foot=source.transform.position;
            if(source.name=="FabioVisual" && source.transform.parent!=null)
                foot=source.transform.parent.position;
            Vector2 away=lights.ShadowDirection(foot,out float length,out float shadowStrength);
            bool winterGround=DarklightCampaign.Instance?.WinterPrologueActive==true;
            if(winterGround)
            {
                // Keep winter snow shadows compact and grounded on the terrain plane so they never spill vertically off cliffs or stairs.
                away=new Vector2(away.x,away.y*.36f).normalized;
                length=Mathf.Clamp(length,.38f,.54f);
            }
            float sine=Mathf.Sin(stance.z * stance.w), cosine=Mathf.Cos(stance.z * stance.w);
            for(int i=0;i<points.Length;i++)
            {
                var local=points[i];
                if (articulated)
                {
                    float hips = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.85f,local.y));
                    float hinge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,1.06f,local.y));
                    Vector2 axis=local-Vector2.up*.86f;
                    var turned=new Vector2(axis.x*cosine+axis.y*sine,axis.y*cosine-axis.x*sine);
                    local+=(turned-axis)*hinge+new Vector2(stance.x,-stance.y)*hips;
                }
                if(source.flipX) local.x=-local.x;
                if(source.flipY) local.y=-local.y;
                Vector3 point=source.transform.TransformPoint(local);
                // Keep the projection affine: clipping lower vertices shifts a padded sprite's feet.
                float h=point.y-foot.y;
                Vector3 world=foot+new Vector2((point.x-foot.x)*.83f,0)+away*h*length;
                vertices[i]=display.transform.InverseTransformPoint(world);
            }
            float radius=Mathf.Clamp(source.bounds.size.x*.145f,.25f,.64f);
            for(int k=0;k<4;k++)
            {
                Vector2 corner=foot+new Vector2((k%2*2-1)*radius,(k/2*2-1)*radius*.29f);
                vertices[points.Length+k]=display.transform.InverseTransformPoint(corner);
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();display.sortingLayerID=source.sortingLayerID;display.sortingOrder=source.sortingOrder-2;
            block.SetTexture("_MainTex",previous.texture);
            block.SetFloat("_ProjectionMode",lights.ProjectionMode);
            var shadowTint=winterGround
                ?new Color(.07f,.11f,.22f,Mathf.Clamp(.36f*lights.ProjectionPower*shadowStrength,0f,.44f))
                :new Color(.01f,.014f,.028f,Mathf.Clamp(.62f*lights.ProjectionPower*shadowStrength,0f,.86f));
            block.SetColor("_ShadowColor",shadowTint);
            display.SetPropertyBlock(block);
        }
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(display!=null)Destroy(display.gameObject);}
    }
}
