using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    // Scenery only. No asset edits, global grading, lights, audio or actor scans.
    [DefaultExecutionOrder(2100)]
    public sealed class DarklightAtmosphereController : MonoBehaviour
    {
        public static DarklightAtmosphereController Current { get; private set; }
        public bool EffectsEnabled { get; private set; } = true;
        public bool AllRegionsEnabled { get; private set; } = true;
        public int PresetIndex { get; private set; }
        public string ActivePresetName => Presets[PresetIndex].Name;
        public int ActiveParticleCount { get; private set; }
        public int MaxParticles => 88;
        DarklightRegionalOrnaments ornaments;
        DarklightLivingParticles living;
        int density;
        public int LivingCount => living?.Count ?? 0;
        public int LivingSources => living?.Sources ?? 0;
        bool AcceptParticles => visible && density>0 && game!=null && game.Active && !CompareLegacy;
        internal void Strike(Vector2 p,Vector2 direction,bool heavy,bool fists,bool stories,int form,bool block=false)
        {
            if(AcceptParticles)living?.Strike(p,direction,heavy,fists,stories,form,block);
        }
        internal void ProjectileEnd(Vector2 p,Vector2 dir,Color tint)
        {
            if(AcceptParticles)living?.Dissipate(p,dir,tint);
        }
        internal void EnemyFoot(Vector2 p)
        {
            if(visible && density>0 && game!=null && game.Active && !game.Training && !CompareLegacy)
                living?.EnemyFoot(p,HasSurfaceRain);
        }
        internal void LuciusStrike(Vector2 p,Vector2 dir,bool arconte,bool parry)
        {
            if(visible && density>0 && !CompareLegacy)living?.LuciusStrike(p,dir,arconte,parry);
        }
        public const string IntensityPreferenceKey = "Darklight.AtmosphereIntensity";
        public const float DefaultIntensity = .85f;
        public float Intensity { get => intensity; set => SetIntensity(value, false); }
        public int ActiveFogLayerCount { get; private set; }
        public int ActiveRainPlaneCount { get; private set; }
        public int ActiveBoundaryFogCount { get; private set; }
        public static float SavedIntensity => SanitizeIntensity(PlayerPrefs.GetFloat(IntensityPreferenceKey, DefaultIntensity));
        static float SanitizeIntensity(float value) => float.IsNaN(value) || float.IsInfinity(value) ? DefaultIntensity : Mathf.Clamp01(value);
        // Preview is nonpersistent; settings explicitly opt in when accepting a value.
        public void SetIntensity(float value, bool persist = true)
        {
            intensity = SanitizeIntensity(value);
            if(persist) { PlayerPrefs.SetFloat(IntensityPreferenceKey, intensity); PlayerPrefs.Save(); }
            Refresh();
        }

        enum MoteStyle
        {
            AshEmber, NeonHaze, IncenseDust, LabSparks, Fireflies,
            AstralDust, CryptWisps, EclipseCinders, VoidCrystals, RitualSparks
        }

        readonly struct Preset
        {
            public readonly string Name;
            public readonly Color Fog, Ground, Light, MoteA, MoteB, Boundary;
            public readonly int Rain, Motes;
            public readonly float Wind, FogStrength, LightStrength, Wetness, FilterStrength;
            public readonly bool Daylight;
            public readonly MoteStyle Style;
            public Preset(string name, Color fog, Color ground, int rain, float wind,
                float fogStrength, Color light, float lightStrength, float wetness, float filterStrength,
                MoteStyle style, int motes, Color moteA, Color moteB, Color boundary, bool daylight=false)
            { Name=name; Fog=fog; Ground=ground; Rain=rain; Wind=wind; FogStrength=fogStrength; Light=light;
              LightStrength=lightStrength; Wetness=wetness; FilterStrength=filterStrength;
              Style=style; Motes=motes; MoteA=moteA; MoteB=moteB; Boundary=boundary; Daylight=daylight; }
        }
        // Visual treatments of the existing Places, not new events or a day/night gameplay clock.
        static readonly Preset[] Presets = {
            new Preset("Rua das Cinzas / noite chuvosa",
                new Color(.38f,.52f,.73f), new Color(.66f,.79f,.99f), 72, .56f, .99f, new Color(.65f,.81f,1f), .115f, 1f, .62f,
                MoteStyle.AshEmber, 16, new Color(1f,.54f,.24f), new Color(.78f,.82f,.90f), new Color(.06f,.08f,.14f)),
            new Preset("Distrito do Vinil / noite urbana",
                new Color(.48f,.44f,.64f), new Color(.83f,.85f,.94f), 18, .28f, .76f, new Color(.94f,.46f,.82f), .085f, .75f, .38f,
                MoteStyle.NeonHaze, 22, new Color(1f,.34f,.72f), new Color(.30f,.92f,1f), new Color(.11f,.04f,.13f)),
            new Preset("Catedral do Sangue / interior",
                new Color(.56f,.42f,.44f), new Color(.89f,.86f,.86f), 0, .08f, .44f, new Color(.95f,.52f,.44f), .085f, .18f, .28f,
                MoteStyle.IncenseDust, 18, new Color(1f,.74f,.44f), new Color(.90f,.32f,.38f), new Color(.12f,.04f,.06f)),
            new Preset("Laboratorio Eclipse / luz artificial",
                new Color(.44f,.62f,.66f), new Color(.88f,.96f,.97f), 0, .05f, .22f, new Color(.48f,.92f,.98f), .075f, 0f, .20f,
                MoteStyle.LabSparks, 18, new Color(.36f,.95f,1f), new Color(.74f,.44f,1f), new Color(.04f,.09f,.11f)),
            new Preset("Jardim dos Ecos / dia encoberto",
                new Color(.62f,.71f,.77f), new Color(.87f,.93f,.99f), 0, .19f, .62f, new Color(.87f,.93f,1f), .17f, .12f, .64f,
                MoteStyle.Fireflies, 22, new Color(.80f,1f,.48f), new Color(.46f,.96f,.68f), new Color(.06f,.10f,.09f), true),
            new Preset("Observatorio Vespera / crepusculo",
                new Color(.52f,.52f,.72f), new Color(.86f,.87f,.98f), 10, .38f, .64f, new Color(.84f,.86f,1f), .105f, .40f, .28f,
                MoteStyle.AstralDust, 24, new Color(1f,.88f,.54f), new Color(.56f,.72f,1f), new Color(.07f,.06f,.14f)),
            new Preset("Cripta dos Primeiros / subterraneo",
                new Color(.42f,.54f,.52f), new Color(.82f,.89f,.87f), 0, .05f, .60f, new Color(.54f,.76f,.72f), .06f, .24f, .34f,
                MoteStyle.CryptWisps, 18, new Color(.48f,.84f,.78f), new Color(.72f,.86f,.92f), new Color(.05f,.08f,.08f)),
            new Preset("Catedral do Crepusculo / interior",
                new Color(.64f,.48f,.44f), new Color(.95f,.86f,.82f), 0, .09f, .42f, new Color(1f,.62f,.42f), .095f, .08f, .26f,
                MoteStyle.EclipseCinders, 20, new Color(1f,.42f,.28f), new Color(1f,.72f,.36f), new Color(.13f,.05f,.06f)),
            new Preset("Veu Profundo / frio sobrenatural",
                new Color(.31f,.46f,.82f), new Color(.74f,.86f,1f), 0, .26f, 1.28f, new Color(.60f,.77f,1f), .13f, 0f, .68f,
                MoteStyle.VoidCrystals, 22, new Color(.68f,.83f,1f), new Color(.76f,.58f,1f), new Color(.06f,.06f,.15f)),
            new Preset("Coracao do Eclipse / interior ritual",
                new Color(.62f,.38f,.54f), new Color(.92f,.83f,.90f), 0, .06f, .40f, new Color(.96f,.42f,.68f), .105f, 0f, .28f,
                MoteStyle.RitualSparks, 24, new Color(.96f,.34f,.64f), new Color(1f,.32f,.42f), new Color(.14f,.04f,.09f))
        };
        struct Mote
        {
            public SpriteRenderer View;
            public Vector2 Position, SplashPoint;
            public bool Rain, Splash, SplashOnGround, Front;
            public float Speed, Depth, SplashAge;
            public int SplashCycle;
        }
        float ClimatePalette => PresetIndex switch { 0 => 1, 4 => 2, 8 => 3, _ => 0 };
        bool HasSurfaceRain => PresetIndex == 0 && game?.Map?.Art != null;
        readonly Dictionary<SpriteRenderer,Color> originals = new Dictionary<SpriteRenderer,Color>();
        readonly SpriteRenderer[] fog = new SpriteRenderer[3];
        // Low foreground wisps, intermediate haze, then the broad distant veil.
        static readonly (float Height, float Width, float Band, float Parallax, float Alpha)[] DepthPlanes =
        {
            (.19f, .89f, -.44f, .05f, .14f),
            (.31f, .94f, -.15f, .22f, .17f),
            (.43f, 1.14f, .17f, .48f, .175f)
        };
        // Scene-specific scale, vertical bias and motion. The palette still comes from the climate preset.
        static readonly (float Width, float Height, float Rise, float Parallax, float Density)[] RegionDepth =
        {
            (1.00f, 1.00f,  .00f, 1.00f, 1.00f), // Rain across the square.
            (1.06f,  .72f,  .07f,  .82f,  .83f), // Street haze below the storefronts.
            ( .77f,  .81f,  .02f,  .55f,  .67f), // Incense between nave and altar.
            ( .91f,  .48f, -.08f,  .38f,  .57f), // Thin low vapour in the laboratory.
            (1.15f, 1.14f,  .07f, 1.08f,  .81f), // Open garden and canopy.
            (1.19f,  .95f,  .11f,  .94f,  .79f), // Air around the observatory and mezzanine.
            ( .73f,  .75f, -.04f,  .48f,  .66f), // Ground mist along the crypt chamber.
            ( .93f,  .80f,  .02f,  .66f,  .74f), // Far arches and floor haze in Vespera.
            (1.12f,  .93f,  .06f, 1.08f,  .87f), // Spectral veil and dark crystal silhouettes.
            ( .84f,  .69f, -.02f,  .52f,  .70f)  // Low ritual haze around the final chamber.
        };
        bool useSceneryDepth;
        Vector2 depthOrigin;
        readonly SpriteRenderer[] boundaryFog = new SpriteRenderer[12];
        readonly SpriteRenderer[] moon = new SpriteRenderer[3];
        readonly SpriteRenderer[] lampReflections = new SpriteRenderer[4];
        readonly Vector2[] reflectionPoints = new Vector2[4];
        int reflectionCount;
        readonly List<(Light2D Light, Vector2 Foot)> modularReflectionSources = new();
        readonly Light2D[] reflectionLights = new Light2D[4];
        readonly float[] reflectionScores = new float[4];
        static readonly int Wetness = Shader.PropertyToID("_Wetness");
        static readonly int Palette = Shader.PropertyToID("_ClimatePalette");
        static readonly int SurfaceClock = Shader.PropertyToID("_SurfaceClock");
        static readonly int LutTexAId = Shader.PropertyToID("_LutTexA");
        static readonly int LutTexBId = Shader.PropertyToID("_LutTexB");
        static readonly int LutContribAId = Shader.PropertyToID("_LutContribA");
        static readonly int LutContribBId = Shader.PropertyToID("_LutContribB");
        static readonly int LutTransitionId = Shader.PropertyToID("_LutTransition");
        static readonly int LutSatId = Shader.PropertyToID("_LutSaturation");
        static readonly int LutConId = Shader.PropertyToID("_LutContrast");
        static readonly int LutExpId = Shader.PropertyToID("_LutExposureEV");
        DarklightGraphicEvolution.RegionProfile activeGe3Profile;
        DarklightGraphicEvolution.ClipData activeMoteClip, activeRainFarClip, activeRainNearClip, activeSplashClip;
        Texture2D lutPrev, lutCurr;
        float lutContribPrev, lutContribCurr, lutTransition = 1f, lutStateMultiplier = 1f, ambientStateMultiplier = 1f;
        float lastLutA = -1f, lastLutB = -1f, lastLutT = -1f;
        SpriteRenderer portalHalo;
        readonly Sprite[] mistArt = new Sprite[3], rainArt = new Sprite[3], splashArt = new Sprite[3], moonArt = new Sprite[3];
        readonly List<Sprite> atlasSlices = new List<Sprite>();
        readonly Dictionary<SpriteRenderer,SpriteRenderer> filters = new Dictionary<SpriteRenderer,SpriteRenderer>();
        readonly Mote[] particles = new Mote[88];
        DarklightCampaign game;
        Transform mapRoot, effectsRoot;
        Camera view;
        Material material, filterMaterial, reflectionMaterial;
        Texture2D texture, weatherTexture;
        Sprite soft, sunArt, coldMote;
        bool built, visible;
        int quality=-1, weatherOpacityStep=-1;
        bool reduced;
        float intensity=.85f, clock, dynamicTension, portalShimmer;
        Rect boundaryBounds;
        bool hasBoundary;
        [System.Serializable] sealed class Atlas { public string origin; public Frame[] frames; }
        [System.Serializable] sealed class Frame { public string name; public int x,y,width,height; }

        public static DarklightAtmosphereController Attach(DarklightCampaign owner, Transform root, Camera camera, int region)
        {
            var controller=owner.GetComponent<DarklightAtmosphereController>() ?? owner.gameObject.AddComponent<DarklightAtmosphereController>();
            controller.Initialize(owner,root,camera,region);
            return controller;
        }
        void Awake() { Current=this; EffectsEnabled=PlayerPrefs.GetInt("Darklight.Atmosphere",1)==1; intensity=SavedIntensity; }
        public void Initialize(DarklightCampaign owner, Transform root, Camera camera, int region)
        {
            RestoreGround();
            game=owner; mapRoot=root; view=camera;
            var boundaryMap=root!=null&&root.name=="ArenaDeTreinamento"
                ? DarklightMapDefinition.TrainingArena() : owner?.Map;
            hasBoundary=boundaryMap!=null&&!DarklightModularMaps.IsActive(root);
            if(hasBoundary)
            {
                boundaryBounds=boundaryMap.Bounds;
                if(root!=null)boundaryBounds.position+=(Vector2)root.position;
            }
            if(!built) Build();
            useSceneryDepth = false;
            // Capture only explicit ground renderers, never NPCs, props, actors or UI.
            if(mapRoot!=null)
            {
                var approved=mapRoot.Find(DarklightApprovedMaps.Scenery);
                useSceneryDepth = approved != null && boundaryMap?.Art != null;
                if (useSceneryDepth)
                    depthOrigin = (Vector2)approved.position + ElevatedSceneryCenter(boundaryMap.Art);
                if(approved!=null)
                    foreach(Transform child in approved)
                    {
                        var ground=child.GetComponent<SpriteRenderer>();
                        if(ground!=null && ground.sortingOrder is -199 or -198) Capture(ground);
                    }
                var painted=mapRoot.Find("MapaIlustrado");
                if(painted!=null) Capture(painted.GetComponent<SpriteRenderer>());
                foreach(Transform child in mapRoot)
                    if(child.name.StartsWith("TrechoDetalhado_"))Capture(child.GetComponent<SpriteRenderer>());
                var floors=mapRoot.Find("Pisos_64px");
                if(floors!=null) foreach(var renderer in floors.GetComponentsInChildren<SpriteRenderer>(true)) Capture(renderer);
            }
            reflectionCount=0;
            modularReflectionSources.Clear();
            var approvedLamps=mapRoot!=null ? mapRoot.Find(DarklightApprovedMaps.Scenery+"/LuzesModulares") : null;
            if(approvedLamps!=null && game?.Map?.Art?.lights!=null)
                foreach(var source in game.Map.Art.lights)
                {
                    if(source.kind is not ("lantern" or "torch" or "candle" or "forge" or "flame" or "brazier")) continue;
                    var light=approvedLamps.Find(source.name)?.GetComponent<Light2D>();
                    if(light!=null) modularReflectionSources.Add((light,light.transform.position));
                }
            if(DarklightModularMaps.IsActive(mapRoot))
            {
                var structures=mapRoot.Find("MapaModular3/Estruturas e objetos");
                foreach(var light in DarklightModularMaps.ReadLamps(mapRoot))
                {
                    int delimiter=light.name.IndexOf(" · ",System.StringComparison.Ordinal);
                    if(delimiter<0||structures==null)continue;
                    var source=structures.Find(light.name.Substring(delimiter+3));
                    if(source==null)continue;
                    modularReflectionSources.Add((light,source.position));
                }
            }
            if(mapRoot!=null && mapRoot.name=="ArenaDeTreinamento")
            {
                // Reuse actual arena braziers; never invent lamps at campaign coordinates.
                foreach(Transform child in mapRoot)
                    if(child.name=="BrasasDaArena" && reflectionCount<reflectionPoints.Length)
                        reflectionPoints[reflectionCount++]=child.position;
            }
            else if(approvedLamps==null&&!DarklightModularMaps.IsActive(mapRoot)&&game?.Map?.Checkpoints!=null)
                foreach(var checkpoint in game.Map.Checkpoints)
                    if(reflectionCount<reflectionPoints.Length)
                        reflectionPoints[reflectionCount++]=DarklightRemaster.LampPosition(checkpoint);
            ApplyRegion(region);
        }

        static Vector2 ElevatedSceneryCenter(DarklightMapArt map)
        {
            // The image and ground chunks contain painted silhouettes, so keep their pixel
            // registration. Use the elevated cutouts' authored feet and heights to anchor the veil.
            var props = map.foreground;
            if (props == null) return Vector2.zero;
            Vector2 weightedCenter = Vector2.zero;
            float totalWeight = 0f;
            foreach (var prop in props)
            {
                if (prop == null || prop.height <= 0f || string.IsNullOrEmpty(prop.asset)) continue;
                float weight = prop.height / map.height;
                Vector2 center = map.World(prop.foot) + Vector2.up * (prop.height * .32f / map.pixelsPerUnit);
                weightedCenter += center * weight;
                totalWeight += weight;
            }
            return totalWeight > 0f ? weightedCenter / totalWeight : Vector2.zero;
        }

        void UpdateSourceReflections(Preset preset,float lightStrength)
        {
            if(modularReflectionSources.Count==0)return;
            System.Array.Clear(reflectionLights,0,reflectionLights.Length);
            System.Array.Clear(reflectionScores,0,reflectionScores.Length);
            foreach(var source in modularReflectionSources)
            {
                if(source.Light==null||!source.Light.isActiveAndEnabled)continue;
                float score=1/(1+((Vector2)view.transform.position-source.Foot).sqrMagnitude);
                int slot=reflectionLights.Length-1;
                if(reflectionLights[slot]!=null&&score<=reflectionScores[slot])continue;
                while(slot>0&&(reflectionLights[slot-1]==null||score>reflectionScores[slot-1]))
                {
                    reflectionLights[slot]=reflectionLights[slot-1];
                    reflectionScores[slot]=reflectionScores[slot-1];
                    reflectionPoints[slot]=reflectionPoints[slot-1];
                    slot--;
                }
                reflectionLights[slot]=source.Light;
                reflectionScores[slot]=score;
                reflectionPoints[slot]=source.Foot;
            }
            for(int i=0;i<lampReflections.Length;i++)
            {
                var reflection=lampReflections[i];
                var light=reflectionLights[i];
                bool wetSurface = preset.Rain>0 || preset.Wetness>=.20f;
                reflection.enabled=DarklightSettings0662.Current.reflections&&visible&&quality>0&&wetSurface&&light!=null;
                if(!reflection.enabled)continue;
                reflection.transform.position=reflectionPoints[i]+Vector2.down*.40f;
                Fit(reflection,.98f,1.66f);
                Color color=light.color;
                float wetFactor=Mathf.Max(Mathf.Clamp01(preset.Rain/28f), preset.Wetness*.85f);
                float neonPulse=(preset.Style==MoteStyle.NeonHaze&&!reduced)?(.86f+.14f*Mathf.Sin(clock*2.4f+i*1.9f)):(.93f+.07f*Mathf.Sin(clock*3.4f+i*1.3f));
                color.a=.54f*intensity*lightStrength*wetFactor*neonPulse*Mathf.Clamp01(light.intensity*2.4f);
                reflection.color=color;
            }
        }

        void Capture(SpriteRenderer renderer)
        {
            if(renderer==null) return;
            originals[renderer]=renderer.color;
            if(!built || renderer.sprite==null) return;
            var filter=Create("DarkFantasyFilter_"+renderer.name,renderer.sprite,renderer.sortingOrder+1);
            filter.sharedMaterial=filterMaterial;
            var textureBinding=new MaterialPropertyBlock();
            textureBinding.SetTexture("_MainTex",renderer.sprite.texture);filter.SetPropertyBlock(textureBinding);
            filter.sortingLayerID=renderer.sortingLayerID;
            filter.flipX=renderer.flipX; filter.flipY=renderer.flipY;
            filter.drawMode=renderer.drawMode; filter.size=renderer.size;
            filter.tileMode=renderer.tileMode;
            filter.spriteSortPoint=renderer.spriteSortPoint;
            filter.transform.SetPositionAndRotation(renderer.transform.position,renderer.transform.rotation);
            var sourceScale=renderer.transform.lossyScale;
            var parentScale=effectsRoot.lossyScale;
            filter.transform.localScale=new Vector3(sourceScale.x/parentScale.x,sourceScale.y/parentScale.y,sourceScale.z/parentScale.z);
            filters[renderer]=filter;
        }
        public void ApplyRegion(int region)
        {
            PresetIndex=Mathf.Clamp(region,0,Presets.Length-1);
            ornaments?.Configure(PresetIndex,game?.Map?.Art,mapRoot!=null?mapRoot.Find(DarklightApprovedMaps.Scenery):null);
            living?.Configure(PresetIndex,game?.Map?.Art,mapRoot!=null?mapRoot.Find(DarklightApprovedMaps.Scenery):null);
            clock=0;
            lutPrev = lutCurr ?? DarklightGraphicEvolution.IdentityLut;
            lutContribPrev = lutContribCurr;
            activeGe3Profile = DarklightGraphicEvolution.ProfileForRegion(PresetIndex);
            lutCurr = DarklightGraphicEvolution.GetLut(activeGe3Profile?.lut);
            lutContribCurr = activeGe3Profile != null ? activeGe3Profile.lutContribution : 0f;
            lutTransition = (lutPrev == lutCurr || lutPrev == null) ? 1f : 0f;
            activeRainFarClip = DarklightGraphicEvolution.GetClip("rain_far");
            activeRainNearClip = DarklightGraphicEvolution.GetClip("rain_near");
            activeSplashClip = DarklightGraphicEvolution.GetClip("splash");
            activeMoteClip = DarklightGraphicEvolution.GetClip(PresetIndex switch
            {
                0 => "ash",
                1 => "urban_steam",
                2 => "dust",
                3 => "spark",
                4 => "pollen",
                5 => "cosmic_mote",
                6 => "drip",
                7 => "ember",
                8 => "spectral_shard",
                _ => "abyss_pulse"
            });
            for(int i=0;i<particles.Length;i++)
            {
                var p=particles[i];
                p.Position=new Vector2(Fraction(i*37+13)*2-1,Fraction(i*59+7)*2-1);
                p.SplashAge=Fraction(i*29+8)*.54f;
                p.SplashCycle=0;
                p.SplashOnGround=false;
                particles[i]=p;
            }
            Refresh();
        }
        static float Fraction(int seed) => (seed%101)/101f;
        public void SetEffectsEnabled(bool enabled) { EffectsEnabled=enabled; Refresh(); }
        public void SetAllRegionsEnabled(bool enabled) { AllRegionsEnabled=enabled; Refresh(); }
        bool Allowed => DarklightSettings0662.Current.atmosphere && EffectsEnabled && isActiveAndEnabled && (PresetIndex==0 || AllRegionsEnabled) && intensity>0 && DarklightRemaster.QualityLevel>0 && built && mapRoot!=null && view!=null;

        void Build()
        {
            // Resources shader is deliberately retained in standalone builds; no Shader.Find stripping risk.
            var shader=DarklightDeliveryAssets.Load<Shader>("Darklight/Rendering/AtmosphereOverlay");
            if(shader==null) return;
            material=new Material(shader) { name="RuntimeAtmosphereOnly" };
            filterMaterial=new Material(shader) { name="DarkFantasyFilter_MapGroundOnly" };
            filterMaterial.SetFloat("_GroundFilter",1);
            reflectionMaterial=new Material(shader) { name="GothicEclipseLampReflection" };
            reflectionMaterial.SetFloat("_LampReflection",1);
            texture=new Texture2D(64,64,TextureFormat.RGBA32,false) { name="RuntimePixelAtmosphere", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            var colors=new Color[64*64];
            for(int y=0;y<64;y++) for(int x=0;x<64;x++)
            {
                float radius=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;
                float alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(1-radius));
                colors[y*64+x]=new Color(1,1,1,Mathf.Round(alpha*alpha*8)/8);
            }
            texture.SetPixels(colors); texture.Apply(false,true);
            soft=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,64);
            BuildWeatherSprites();
            effectsRoot=new GameObject("AtmosferaFriaSemColisao").transform;
            effectsRoot.SetParent(transform,false);
            ornaments=new DarklightRegionalOrnaments(effectsRoot,shader);
            living=new DarklightLivingParticles(effectsRoot,shader);
            LoadAtlas();
            for(int i=0;i<fog.Length;i++) fog[i]=Create("NevoaBaixa"+i,soft,-195+i);
            for(int i=0;i<boundaryFog.Length;i++) boundaryFog[i]=Create("NevoaSombriaDaBorda"+i,soft,-180);
            for(int i=0;i<moon.Length;i++) moon[i]=Create("LuarFrioIndependente"+i,moonArt[i]!=null?moonArt[i]:soft,-192+i);
            for(int i=0;i<lampReflections.Length;i++)
            {
                var reflection=Create("ReflexoLamparina"+i,soft,-196);
                reflection.sharedMaterial=reflectionMaterial;
                lampReflections[i]=reflection;
            }
            for(int i=0;i<particles.Length;i++) particles[i].View=Create("ChuvaOuVento"+i,soft,-190);
            portalHalo = Create("PortalHaloGE3", DarklightGraphicEvolution.GetTexture("portal_halo") ?? soft, -185);
            built=true;
        }
        void BuildWeatherSprites()
        {
            const int stride=224;
            var pixels=new Color32[stride*128];
            weatherTexture=new Texture2D(stride,128,TextureFormat.RGBA32,false)
                { name="ClimaPixel",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            for(int plane=0;plane<3;plane++)
            {
                int depth=plane;
                rainArt[plane]=Draw(plane*10,0,8,24,(x,y)=>
                {
                    int start=6-depth*2;
                    if(y<start || y>22)return 0;
                    int diagonal=1+(y-start)/4;
                    if(x!=diagonal)return x==diagonal-1 && y<start+7+depth ? .49f : 0;
                    if(y<start+4)return .95f;
                    return y<19 ? .72f : .40f;
                },"Chuva em degraus "+plane);
                splashArt[plane]=Draw(3+plane*32,109,28,13,(x,y)=>
                {
                    float radius=Vector2.Distance(new Vector2((x-13.5f)/12f,(y-6f)/4f),Vector2.zero);
                    float ring=1-Mathf.Abs(radius-(.34f+depth*.30f))*4.7f;
                    if((x+2*y+depth*3)%11==0) ring*=.48f;
                    float splash=depth==0 && (x==13 || x==14) && y is >=7 and <=11 ? (y-6)*.17f : 0;
                    return Mathf.Max(splash,ring*(.87f-depth*.13f));
                },"Impacto da chuva "+plane);
                mistArt[plane]=Draw(0,28+plane*26,104,24,(x,y)=>
                {
                    float u=x/103f,v=y/23f;
                    float sides=Mathf.Clamp01(Mathf.Min(u,1-u)*6);
                    float bank=.34f+Mathf.Sin(u*10+depth*1.7f)*.11f+Mathf.Sin(u*25+depth)*.06f;
                    float silhouette=1-Mathf.Abs(v-bank)/(.34f+depth*.045f);
                    float wisps=.74f+.26f*Mathf.Sin(u*16+v*5+depth*2.1f);
                    return Mathf.Clamp01(silhouette)*sides*wisps;
                },"Véu rasteiro "+plane);
            }
            coldMote=Draw(108,111,5,5,(x,y)=>x==2&&y==2 ? 1f : Mathf.Abs(x-2)+Mathf.Abs(y-2)==1 ? .40f : 0,"Cristal de frio");
            sunArt=Draw(108,0,112,92,(x,y)=>
            {
                float u=x/111f,v=y/91f;
                float beam=u+v*.59f;
                float center=Mathf.Clamp01(1-Mathf.Abs(beam-.80f)*15);
                float side=Mathf.Clamp01(1-Mathf.Abs(beam-1.01f)*19)*.66f;
                float fringe=Mathf.Clamp01(1-Mathf.Abs(beam-.65f)*29)*.42f;
                float ends=Mathf.Clamp01(Mathf.Min(v,1-v)*6)*Mathf.Clamp01(Mathf.Min(u,1-u)*9);
                float canopy=.60f+.40f*Mathf.Clamp01((Mathf.Sin(beam*146)+Mathf.Cos(beam*81))/2+.55f);
                return Mathf.Max(center,Mathf.Max(side,fringe))*ends*canopy;
            },"Sol filtrado pela copa");
            weatherTexture.SetPixels32(pixels);
            weatherTexture.Apply(false,true);

            Sprite Draw(int left,int bottom,int width,int height,System.Func<int,int,float> opacity,string title)
            {
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    byte alpha=(byte)Mathf.RoundToInt(Mathf.Round(Mathf.Clamp01(opacity(x,y))*8)*255/8);
                    pixels[(bottom+y)*stride+left+x]=new Color32(255,255,255,alpha);
                }
                var sprite=Sprite.Create(weatherTexture,new Rect(left,bottom,width,height),Vector2.one*.5f,48,0,SpriteMeshType.FullRect);
                sprite.name=title;
                return sprite;
            }
        }
        void LoadAtlas()
        {
            const string path="Darklight/AtmosphereTextures20261101/AtmosphereTextures";
            var sprites=Resources.LoadAll<Sprite>(path);
            foreach(var sprite in sprites)
                for(int i=0;i<3;i++)
                {
                    if(sprite.name=="moon_"+i || sprite.name.EndsWith("_moon_"+i)) moonArt[i]=sprite;
                }
            var image=Resources.Load<Texture2D>(path);
            var json=Resources.Load<TextAsset>(path);
            if(image==null || json==null) return;
            Atlas atlas;
            try { atlas=JsonUtility.FromJson<Atlas>(json.text); }
            catch(System.ArgumentException) { return; }
            if(atlas?.frames==null) return;
            foreach(var frame in atlas.frames)
            {
                if(frame==null || frame.width<=0 || frame.height<=0) continue;
                int y=atlas.origin=="top-left" ? image.height-frame.y-frame.height : frame.y;
                if(frame.x<0 || y<0 || frame.x+frame.width>image.width || y+frame.height>image.height) continue;
                for(int i=0;i<3;i++)
                {
                    if(frame.name!="moon_"+i || moonArt[i]!=null) continue;
                    var sprite=Sprite.Create(image,new Rect(frame.x,y,frame.width,frame.height),Vector2.one*.5f,256,0,SpriteMeshType.FullRect);
                    sprite.name=frame.name; atlasSlices.Add(sprite);
                    moonArt[i]=sprite;
                }
            }
        }
        SpriteRenderer Create(string name, Sprite sprite, int order)
        {
            var obj=new GameObject(name); obj.transform.SetParent(effectsRoot,false);
            var renderer=obj.AddComponent<SpriteRenderer>(); renderer.sprite=sprite;
            renderer.sharedMaterial=material; renderer.sortingOrder=order; renderer.enabled=false;
            return renderer;
        }
        public void RefreshVideo() { EffectsEnabled=DarklightSettings0662.Current.atmosphere; Refresh(); }
        float FogScale => Mathf.Clamp01(DarklightSettings0662.Current.fog);
        void Refresh()
        {
            Shader.SetGlobalFloat("_DLVideoFogOff",1-FogScale);
            Shader.SetGlobalFloat("_DLVideoShaftsOff",DarklightSettings0662.Current.shafts?0:1);
            Shader.SetGlobalFloat("_DLVideoReflectionsOff",DarklightSettings0662.Current.reflections?0:1);
            quality=DarklightRemaster.QualityLevel;
            reduced=game!=null && game.ReducedFlashes;
            // Pausing freezes the world clock, but must preserve its lighting and fog.
            visible=Allowed;
            density=DarklightVideo0662.Particles;
            if(!visible || density==0) living?.Clear();
            UpdateSurfaces();
            weatherOpacityStep=-1;
            var preset=Presets[PresetIndex];
            foreach(var item in originals)
                if(item.Key!=null) item.Key.color=item.Value;
            if(filterMaterial!=null)
            {
                filterMaterial.SetColor("_FilterColor",preset.Ground);
                filterMaterial.SetFloat("_Strength",preset.FilterStrength*intensity*.85f);
                filterMaterial.SetFloat(Wetness,quality>0 && DarklightSettings0662.Current.reflections ? Mathf.Clamp01(preset.Wetness*1.12f) : 0);
                filterMaterial.SetFloat(Palette,ClimatePalette);
                // Chromatic response of existing floor modules. No new light objects.
                var hue=preset.MoteB;
                filterMaterial.SetVector("_Relief",quality<2 || CompareLegacy || game==null || game.Training
                    ?Vector4.zero:new Vector4(hue.r,hue.g,hue.b,PresetIndex switch
                    {
                        0=>.95f,1=>.72f,2=>.65f,3=>.86f,4=>.48f,5=>.68f,6=>.74f,
                        7=>.81f,8=>.57f,_=>.87f
                    }));
                var ct = activeGe3Profile?.colorTransform;
                filterMaterial.SetTexture(LutTexAId, lutPrev != null ? lutPrev : DarklightGraphicEvolution.IdentityLut);
                filterMaterial.SetTexture(LutTexBId, lutCurr != null ? lutCurr : DarklightGraphicEvolution.IdentityLut);
                filterMaterial.SetFloat(LutContribAId, visible ? lutContribPrev * intensity * lutStateMultiplier : 0f);
                filterMaterial.SetFloat(LutContribBId, visible ? lutContribCurr * intensity * lutStateMultiplier : 0f);
                filterMaterial.SetFloat(LutTransitionId, lutTransition);
                filterMaterial.SetFloat(LutSatId, visible && ct != null ? ct.saturation : 1f);
                filterMaterial.SetFloat(LutConId, visible && ct != null ? ct.contrast : 1f);
                filterMaterial.SetFloat(LutExpId, visible && ct != null ? ct.exposureEV : 0f);
            }
            if (portalHalo != null) portalHalo.enabled = visible && game != null && game.CampaignPortalVisible;
            for(int i=0;i<lampReflections.Length;i++)
            {
                var reflection=lampReflections[i];
                if(reflection==null) continue;
                reflection.enabled=DarklightSettings0662.Current.reflections&&visible && quality>0 && preset.Rain>0 && i<reflectionCount;
                if(!reflection.enabled) continue;
                reflection.transform.position=reflectionPoints[i]+Vector2.down*.72f;
                Fit(reflection,1.05f,1.85f);
                reflection.color=new Color(1f,.55f,.19f,.32f*intensity*Mathf.Clamp01(preset.Rain/28f));
            }
            foreach(var item in filters) if(item.Value!=null)
            {
                item.Value.enabled=visible && item.Key!=null && item.Key.enabled;
                if(item.Key!=null) item.Value.color=originals[item.Key];
            }
            int rain=quality==0 ? 0 : quality==1 ? preset.Rain/2 : preset.Rain;
            int motes=quality==0 ? 0 : quality==1 ? Mathf.Max(6,preset.Motes/2) : preset.Motes;
            float ratio=density==0?0:density==1?.35f:density==2?.68f:1;
            rain=Mathf.RoundToInt(rain*ratio);
            motes=Mathf.RoundToInt(motes*ratio);
            int ge3Budget = quality == 1 ? (activeGe3Profile?.quality?.economic?.particleBudget ?? 24)
                : quality == 2 ? (activeGe3Profile?.quality?.balanced?.particleBudget ?? 64)
                : (activeGe3Profile?.quality?.ultra?.particleBudget ?? 88);
            ActiveParticleCount=visible ? Mathf.Min(MaxParticles, Mathf.Min(ge3Budget, Mathf.RoundToInt((rain+motes)*intensity))) : 0;
            ActiveRainPlaneCount=visible && rain>0 ? (quality==1?2:3) : 0;
            for(int i=0;i<particles.Length;i++)
            {
                var p=particles[i];
                int plane=quality==1 ? (i%2)*2 : i%3;
                p.Depth=.36f+plane*.32f;
                p.Rain=i<Mathf.RoundToInt(rain*intensity);
                p.Splash=HasSurfaceRain && !p.Rain && i<Mathf.RoundToInt((rain+6)*intensity);
                // A sparse near field gives depth with a low opacity budget across actors.
                p.Front=quality>=2 && plane==2 && i%9==2 && !p.Splash && (PresetIndex==8 || PresetIndex==0 && p.Rain);
                p.Speed=(.72f+Fraction(i*11+5)*.38f)*(.7f+p.Depth*.65f);
                if(p.View!=null)
                {
                    p.View.enabled=i<ActiveParticleCount && !p.Splash;
                    bool useColdCrystal = preset.Style is MoteStyle.VoidCrystals or MoteStyle.AstralDust or MoteStyle.LabSparks;
                    p.View.sprite=p.Rain?rainArt[plane]:p.Splash?splashArt[0]:useColdCrystal?coldMote:soft;
                    Color moteTint = (i % 2 == 0) ? preset.MoteA : preset.MoteB;
                    float moteAlpha = preset.Style switch
                    {
                        MoteStyle.NeonHaze => .22f,
                        MoteStyle.Fireflies => .44f,
                        MoteStyle.AstralDust or MoteStyle.RitualSparks => .36f,
                        MoteStyle.VoidCrystals => .34f,
                        _ => .28f
                    };
                    p.View.color=p.Rain
                        ? new Color(.74f,.87f,1f,(.23f+.48f*p.Depth)*intensity)
                        : new Color(moteTint.r,moteTint.g,moteTint.b,moteAlpha*intensity);
                    if(p.Rain) Fit(p.View,.12f+.07f*p.Depth,.28f+.42f*p.Depth);
                    else if(p.Splash) Fit(p.View,.33f+.16f*p.Depth,.14f+.06f*p.Depth);
                    else if(preset.Style==MoteStyle.NeonHaze) Fit(p.View,.18f+.10f*p.Depth,.08f+.05f*p.Depth);
                    else if(useColdCrystal) Fit(p.View,.034f+.025f*p.Depth,.034f+.025f*p.Depth);
                    else Fit(p.View,.042f+.022f*p.Depth,.042f+.022f*p.Depth);
                    p.View.sortingOrder=-190+plane;
                }
                particles[i]=p;
            }
            ActiveFogLayerCount=visible && FogScale>0 ? (quality==1?2:3) : 0;
            bool sceneryDepth = useSceneryDepth;
            for(int i=0;i<fog.Length;i++) if(fog[i]!=null)
            {
                // Broad veils stay below actors. Near rain and ice particles supply foreground depth.
                bool budgetAllows = sceneryDepth && quality == 1 ? i != 1 : i < ActiveFogLayerCount;
                fog[i].enabled = visible && FogScale>0 && budgetAllows;
                fog[i].sortingOrder = sceneryDepth ? -193 - i : -195 + i;
                string ge3FogName = PresetIndex == 1 ? "urban_haze" : PresetIndex == 8 ? "fog_spectral" : (i == 0 ? "fog_ground" : "fog_veil");
                fog[i].sprite = DarklightGraphicEvolution.GetTexture(ge3FogName) ?? mistArt[i];
                var color=preset.Fog;
                color.a=(sceneryDepth ? DepthPlanes[i].Alpha * RegionDepth[PresetIndex].Density : i==0?.24f:i==1?.155f:.10f)*preset.FogStrength*intensity*FogScale;
                fog[i].color=color;
            }
            ActiveBoundaryFogCount=visible&&FogScale>0&&hasBoundary ? boundaryFog.Length : 0;
            foreach(var edge in boundaryFog) if(edge!=null)
            {
                edge.enabled=visible&&FogScale>0&&hasBoundary;
                edge.color=new Color(preset.Boundary.r,preset.Boundary.g,preset.Boundary.b,.78f*intensity*FogScale);
            }
            for(int i=0;i<moon.Length;i++) if(moon[i]!=null)
            {
                moon[i].enabled=DarklightSettings0662.Current.shafts && visible && preset.LightStrength>0 && i<(quality==1?1:2);
                string rayName = preset.Daylight ? "sun_rays" : (PresetIndex is 2 or 7 or 9 ? "stained_rays" : "moon_rays");
                moon[i].sprite=DarklightGraphicEvolution.GetTexture(rayName) ?? (preset.Daylight ? sunArt : (moonArt[i]!=null?moonArt[i]:soft));
                var light=preset.Light; light.a=preset.LightStrength*(i==0?1f:.5f)*intensity;
                moon[i].color=light;
            }
        }
        static readonly int SurfaceLevel = Shader.PropertyToID("_DLSurfaceLevel");
        static readonly int WetLamp = Shader.PropertyToID("_DLWetLamp");
        static readonly int WetTint = Shader.PropertyToID("_DLWetTint");
        static readonly int WetLamp2 = Shader.PropertyToID("_DLWetLamp2");
        static readonly int WetTint2 = Shader.PropertyToID("_DLWetTint2");
        static DarklightAtmosphereController surfaceOwner;
        internal static bool CompareLegacy;
        SpriteRenderer mirror, reflected;
        Material mirrorInk;
        void ReflectPlayer()
        {
            if(reflected==null && DarklightCombatLab.Instance?.Player!=null)
                reflected=DarklightCombatLab.Instance.Player.GetComponentInChildren<SpriteRenderer>();
            if(reflected==null || filterMaterial==null)return;
            if(mirror==null)
            {
                mirrorInk=new Material(filterMaterial.shader);
                mirrorInk.SetFloat("_Mirror",1);
                mirror=new GameObject("ReflexoChuva").AddComponent<SpriteRenderer>();
                mirror.transform.SetParent(transform,false);
                mirror.sharedMaterial=mirrorInk;
            }
            mirror.enabled=reflected.isVisible && reflected.enabled;
            mirror.sprite=reflected.sprite;
            mirror.flipX=reflected.flipX;mirror.flipY=!reflected.flipY;
            mirror.sortingLayerID=reflected.sortingLayerID;
            mirror.sortingOrder=reflected.sortingOrder-2;
            Vector3 size=reflected.transform.lossyScale;
            size.y*=.82f;
            mirror.transform.localScale=size;
            var feet=reflected.bounds.min.y;
            var at=reflected.transform.position;
            at.y=feet-(at.y-feet)*.82f;
            mirror.transform.position=at;
            mirrorInk.SetFloat("_SurfaceClock",reduced?0:clock);
            mirrorInk.SetFloat("_FootY",feet);
        }
        // Painted architecture on the original footprint. No colliders or scene edits.
        Transform reliquaries;
        readonly SpriteRenderer[] ashProps=new SpriteRenderer[4];
        bool ShowReliquaries => visible && PresetIndex==0 && game!=null && !game.Training && mapRoot!=null && built && !CompareLegacy;
        readonly Sprite[] ashSprites=new Sprite[4];
        Material ashStone,ashLeaves;
        void DressAshStreet()
        {
            bool show=ShowReliquaries;
            if (reliquaries!=null) { foreach(var item in ashProps) if(item!=null)item.enabled=show; return; }
            if(!show || filterMaterial==null)return;
            var atlas=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Cinzas06");
            if(atlas==null)return;
            reliquaries=new GameObject("Cinzas 06 | relicários").transform;
            reliquaries.SetParent(effectsRoot,false);
            ashStone=new Material(filterMaterial.shader){name="Bronze sobre basalto"};
            ashLeaves=new Material(filterMaterial.shader){name="Folhas e jade"};
            ashStone.SetFloat("_AshProp",1);
            ashLeaves.SetFloat("_AshProp",2);
            int cell=atlas.width/2;
            // Coordinates use the upper-left origin of the supplied square sheet.
            void Place(int id,string label,float x,float y,float height,int order)
            {
                int row=id/2;
                var rect=new Rect((id%2)*cell,atlas.height-(row+1)*cell,cell,cell);
                var sprite=Sprite.Create(atlas,rect,new Vector2(.5f,.5f),cell,0,SpriteMeshType.FullRect);
                ashSprites[id]=sprite;
                var prop=ashProps[id]=Create(label,sprite,order);
                prop.transform.SetParent(reliquaries,false);
                prop.sharedMaterial=id<2?ashStone:ashLeaves;
                prop.transform.position=new Vector3(x,y,0);
                prop.transform.localScale=Vector3.one*height;
                prop.enabled=true;
            }
            Place(0,"Vigília de hera",-4.86f,-21.99f,5.25f,DarklightSorting.OrderForY(-24.55f)+5);
            Place(1,"Vigília rubra",5.94f,-21.99f,5.25f,DarklightSorting.OrderForY(-24.55f)+5);
            Place(2,"Ácer das cinzas",-8.70f,-22.70f,5.15f,-159);
            Place(3,"Relicário quebrado",8.04f,-22.74f,4.65f,-159);
        }
        Material rainVeil;
        SpriteRenderer air;
        Sprite airQuad;
        void UpdateRainVeil()
        {
            if(air==null)
            {
                airQuad=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
                rainVeil=new Material(filterMaterial.shader){name="Rua das Cinzas - luar e chuva"};
                rainVeil.SetFloat("_RainVeil",1);
                air=Create("Luar e chuva",airQuad,31000);
                air.sharedMaterial=rainVeil;
            }
            float height=2*view.orthographicSize;
            float width=height*view.aspect;
            var center=view.transform.position;
            air.enabled=true;
            air.transform.position=new Vector3(center.x,center.y,0);
            Fit(air,width*1.005f,height*1.005f);
            rainVeil.SetFloat(SurfaceClock,reduced?0:clock);
            rainVeil.SetFloat("_DropDensity",density/3f);
            filterMaterial.SetFloat("_DropDensity",density/3f);
            rainVeil.SetVector("_SkyView",new Vector4(center.x,center.y,1/width,1/height));
        }
        void UpdateSurfaces()
        {
            if(reliquaries==null || ashProps[0].enabled!=ShowReliquaries) DressAshStreet();
            if (!DarklightSettings0662.Current.reflections || !visible || PresetIndex!=0 || quality<2 || CompareLegacy || game==null || game.Training)
            {
                if(air!=null)air.enabled=false;
                if(mirror!=null)mirror.enabled=false;
                if(surfaceOwner==this){ Shader.SetGlobalFloat(SurfaceLevel,0); surfaceOwner=null; }
                return;
            }
            surfaceOwner=this;
            ReflectPlayer();
            UpdateRainVeil();
            if(ashLeaves!=null)ashLeaves.SetFloat(SurfaceClock,reduced?0:clock);
            Shader.SetGlobalFloat(SurfaceLevel,intensity*(quality>=3?1f:.60f));
            SetWetLamp(0,WetLamp,WetTint);
            SetWetLamp(1,WetLamp2,WetTint2);
        }
        void SetWetLamp(int index,int positionId,int colorId)
        {
            var light=reflectionLights[index];
            var foot=reflectionPoints[index];
            Shader.SetGlobalVector(positionId,new Vector4(foot.x,foot.y,light!=null?Mathf.Clamp01(light.intensity*2):0,0));
            if(light!=null)Shader.SetGlobalColor(colorId,light.color);
        }
        void LateUpdate()
        {
            bool active=Allowed;
            if(active!=visible || density!=DarklightVideo0662.Particles || quality!=DarklightRemaster.QualityLevel || reduced!=(game!=null && game.ReducedFlashes)) Refresh();
            float dt=DarklightCombatLab.Instance!=null ? DarklightCombatLab.Instance.CombatDelta : Time.deltaTime;
            bool microActive = visible && density > 0 && game != null && game.Active && !CompareLegacy;
            ornaments?.AnimateMicro(dt, microActive, intensity, reduced);
            if(!visible) return;
            AdvanceAtmosphere(dt);
        }
        // One bounded simulation step shared by runtime and deterministic motion checks.
        void AdvanceAtmosphere(float dt)
        {
            if(!visible) return;
            dt=Mathf.Clamp(dt,0,.05f);
            clock+=dt;
            if(quality>0 && dt>0 && !reduced)
            {
                filterMaterial.SetFloat(SurfaceClock,clock);
                reflectionMaterial.SetFloat(SurfaceClock,clock);
            }
            float height=view.orthographicSize*2, width=height*view.aspect;
            float pixelStep=2*height/Mathf.Max(1,view.pixelHeight);
            Vector3 center=view.transform.position; center.z=0;
            var preset=Presets[PresetIndex];
            bool deepCold=PresetIndex==8;
            // Dynamic atmosphere: smooth transition between exploration, combat, boss and open portal.
            // Do not carry the combat grade through a corpse, a resolved duel or a disabled actor.
            bool hasEnemies=false, bossActive=false;
            var enemies=game?.MapEnemies;
            if(enemies!=null)
            {
                for(int i=0;i<enemies.Count;i++)
                {
                    var enemy=enemies[i];
                    if(!enemy || !enemy.isActiveAndEnabled || enemy.Resolved || enemy.Health==null || enemy.Health.IsDead)continue;
                    hasEnemies=true;
                    if(enemy.Boss || enemy.IsLucius){bossActive=true;break;}
                }
            }
            float targetTension = bossActive ? 1f : hasEnemies ? .55f : 0f;
            float targetPortal = game != null && game.CampaignPortalVisible ? 1f : 0f;
            dynamicTension = reduced ? targetTension : Mathf.MoveTowards(dynamicTension, targetTension, dt * .45f);
            portalShimmer = reduced ? targetPortal : Mathf.MoveTowards(portalShimmer, targetPortal, dt * .45f);
            float transDur = Mathf.Max(.2f, activeGe3Profile?.transitionSeconds ?? 1.25f);
            lutTransition = reduced ? 1f : Mathf.MoveTowards(lutTransition, 1f, dt / transDur);

            var states = activeGe3Profile?.states;
            var activeState = bossActive ? states?.boss
                : game != null && game.Form > 0 ? states?.transformation
                : hasEnemies ? states?.combat
                : targetPortal > .5f ? states?.portal
                : states?.exploration;
            float targetLutMult = activeState != null ? activeState.lutMultiplier : 1f;
            float targetAmbMult = activeState != null ? activeState.ambientMultiplier : 1f;
            lutStateMultiplier = reduced ? targetLutMult : Mathf.MoveTowards(lutStateMultiplier, targetLutMult, dt * 1.2f);
            ambientStateMultiplier = reduced ? targetAmbMult : Mathf.MoveTowards(ambientStateMultiplier, targetAmbMult, dt * 1.2f);
            if (filterMaterial != null)
            {
                float lutA = visible ? lutContribPrev * intensity * lutStateMultiplier : 0f;
                float lutB = visible ? lutContribCurr * intensity * lutStateMultiplier : 0f;
                if (!Mathf.Approximately(lutA, lastLutA)) { lastLutA = lutA; filterMaterial.SetFloat(LutContribAId, lutA); }
                if (!Mathf.Approximately(lutB, lastLutB)) { lastLutB = lutB; filterMaterial.SetFloat(LutContribBId, lutB); }
                if (!Mathf.Approximately(lutTransition, lastLutT)) { lastLutT = lutTransition; filterMaterial.SetFloat(LutTransitionId, lutTransition); }
            }
            if (portalHalo != null)
            {
                portalHalo.enabled = visible && targetPortal > .5f && game != null;
                if (portalHalo.enabled)
                {
                    portalHalo.transform.position = game.CampaignPortalPoint + Vector2.up * .4f;
                    float pulseScale = 1.85f + (reduced ? 0f : Mathf.Sin(clock * 2.2f) * .12f);
                    Fit(portalHalo, pulseScale, pulseScale);
                    portalHalo.color = new Color(.52f, 1f, .76f, (.42f + (reduced ? 0f : Mathf.Sin(clock * 2.2f) * .08f)) * intensity);
                }
            }

            // Weather variation is slow and uses the same frozen clock as the rest of the scene.
            float rainStrength=reduced ? 1 : 1+.11f*Mathf.Sin(clock*.25f);
            float neonFlicker = preset.Style == MoteStyle.NeonHaze && !reduced
                ? (.92f + .08f * Mathf.Sin(clock * 3.1f) * Mathf.Cos(clock * 1.3f)) : 1f;
            float lightStrength=(reduced ? 1 : 1+.07f*Mathf.Sin(clock*.19f+.65f)) * neonFlicker * (1f + dynamicTension * .12f + portalShimmer * .18f);
            int opacityStep=Mathf.RoundToInt(rainStrength*96);
            bool refreshRain=opacityStep!=weatherOpacityStep;
            weatherOpacityStep=opacityStep;
            float windPulse=deepCold && !reduced ? Mathf.Max(0,Mathf.Sin(clock*.66f)) : 0;
            float gust=windPulse*windPulse*windPulse;
            int nearOrder=DarklightSorting.OrderForY(center.y-height*.5f-1);
            Vector2 player=DarklightCombatLab.Instance?.Player != null
                ? (Vector2)DarklightCombatLab.Instance.Player.transform.position : (Vector2)center;
            UpdateBoundaryFog();
            UpdateSourceReflections(preset,lightStrength);
            if(!CompareLegacy) living?.Tick(game,center,new Vector2(width,height)*.5f,nearOrder+1,
                Mathf.Min(quality,density),dt,intensity*ambientStateMultiplier,HasSurfaceRain,player);
            else if(LivingCount>0)living.Clear();
            UpdateSurfaces();
            bool sceneryDepth = useSceneryDepth;
            var regionDepth = RegionDepth[PresetIndex];
            Vector2 fromMapCenter = (Vector2)center - depthOrigin;
            // Bound the anchor contribution so the veil remains visible at map edges.
            float offsetX = fromMapCenter.x / (1f + Mathf.Abs(fromMapCenter.x) / width);
            float offsetY = fromMapCenter.y / (1f + Mathf.Abs(fromMapCenter.y) / height);
            for(int i=0;i<fog.Length;i++)
            {
                if(!fog[i].enabled) continue;
                if (sceneryDepth)
                {
                    var layer = DepthPlanes[i];
                    // Give the distant silhouettes a cooler veil and clear the ground during fights.
                    // The three existing planes stay below actors. No additional texture or renderer.
                    float depth=i*.5f;
                    float dispersion=Mathf.Lerp(1f,.64f,dynamicTension*(1f-depth));
                    Color mist=Color.Lerp(preset.Fog,preset.Light,.12f*depth);
                    mist.a=layer.Alpha*regionDepth.Density*preset.FogStrength*intensity*FogScale
                        *Mathf.Lerp(.76f,1.18f,depth)*dispersion;
                    fog[i].color=mist;
                    float sway = reduced ? 0f : Mathf.Sin(clock * (.245f - i * .055f) + i * 1.8f)
                        * (.033f - i * .009f) * regionDepth.Parallax;
                    float parallax = layer.Parallax * regionDepth.Parallax;
                    float coldDrift = deepCold ? gust * (.052f - i * .013f) : 0f;
                    fog[i].transform.position = center + Snap(
                        width * (sway - coldDrift) - offsetX * parallax,
                        height * (layer.Band + regionDepth.Rise) - offsetY * parallax * .35f,
                        pixelStep * .5f);
                    Fit(fog[i], width * layer.Width * regionDepth.Width, height * layer.Height * regionDepth.Height);
                    continue;
                }
                // Fog stays behind every actor and prop. Slow drift has no flashes or opacity pulse.
                float drift=reduced ? 0 : Mathf.Sin(clock*(.18f+i*.035f)+i*2)*(.27f-i*.035f);
                if(deepCold) drift-=gust*(.11f+i*.03f);
                float band=preset.Daylight ? -.47f+i*.29f : PresetIndex==8 ? -.57f+i*.25f : -.39f+i*.20f;
                fog[i].transform.position=center+Snap(width*(drift*.24f+(i-1)*.18f),height*band,pixelStep*.5f);
                float coverage=preset.Daylight || PresetIndex==8 ? 1.07f : .91f;
                Fit(fog[i],width*(coverage-i*.12f),height*(.28f+i*.045f));
            }
            for(int i=0;i<moon.Length;i++)
            {
                if(!moon[i].enabled) continue;
                var light=preset.Light;
                light.a=preset.LightStrength*(i==0?1f:.5f)*intensity*lightStrength;
                moon[i].color=light;
                if(preset.Daylight && game?.Map!=null)
                {
                    var map=game.Map;
                    Vector2 anchor=i==0 || map.Arenas.Length==0 ? map.Spawn : map.Arenas[0];
                    moon[i].transform.position=mapRoot.position+(Vector3)(anchor+new Vector2(2.1f,2.8f));
                    moon[i].transform.rotation=Quaternion.identity;
                    Fit(moon[i],i==0?12f:14f,i==0?13f:15f);
                    continue;
                }
                moon[i].transform.position=center+new Vector3(width*(i==0?-.31f:.24f),height*(i==0?.25f:.36f),0);
                moon[i].transform.rotation=Quaternion.Euler(0,0,moonArt[i]!=null?0:-24);
                Fit(moon[i],width*(moonArt[i]!=null?(i==0?.53f:.32f):.16f),height*1.15f);
            }
            // Shared low-frequency gust across the field. Keep the reduced
            // effects path and the existing cold-region storm unmodified.
            float breeze = !DarklightSettings0662.Current.wind ? 0f : reduced || deepCold ? 1f : 1f + .12f*Mathf.Sin(clock*.71f)*Mathf.Sin(clock*.29f);
            for(int i=0;i<ActiveParticleCount;i++)
            {
                var p=particles[i];
                if(p.Splash)
                {
                    AdvanceSplash(ref p,i,dt,center,width,height,pixelStep);
                    particles[i]=p;
                    continue;
                }
                if(deepCold)
                {
                    p.Position.x-=dt*p.Speed*(.037f+gust*.21f)*(1f+dynamicTension*.22f);
                    p.Position.y+=dt*(.035f+Mathf.Sin(clock*1.09f+i*.71f)*.027f);
                }
                else if(p.Rain)
                {
                    p.Position.x-=dt*breeze*preset.Wind*p.Speed*.29f;
                    p.Position.y-=dt*1.1f*p.Speed;
                }
                else
                {
                    float pace = 1f + dynamicTension * .25f;
                    switch(preset.Style)
                    {
                        case MoteStyle.Fireflies:
                            p.Position.x += dt * Mathf.Sin(clock * .8f + i * 1.3f) * .028f * pace;
                            p.Position.y += dt * Mathf.Cos(clock * 1.1f + i * .9f) * .022f * pace;
                            break;
                        case MoteStyle.IncenseDust:
                        case MoteStyle.EclipseCinders:
                        case MoteStyle.RitualSparks:
                        case MoteStyle.NeonHaze:
                            p.Position.x += dt * (-breeze * preset.Wind * .035f + Mathf.Sin(clock * .9f + i * 1.1f) * .016f) * pace;
                            p.Position.y += dt * (.032f * p.Speed) * pace;
                            break;
                        case MoteStyle.CryptWisps:
                            p.Position.x += dt * Mathf.Sin(clock * .6f + i * 1.5f) * .018f * pace;
                            p.Position.y -= dt * (.024f * p.Speed) * pace;
                            break;
                        default:
                            p.Position.x-=dt*breeze*preset.Wind*p.Speed*.045f*pace;
                            p.Position.y+=dt*.018f*pace;
                            break;
                    }
                    if (!reduced && preset.Style is MoteStyle.Fireflies or MoteStyle.AstralDust or MoteStyle.RitualSparks)
                    {
                        var tint = p.View.color;
                        float baseA = preset.Style == MoteStyle.Fireflies ? .44f : .36f;
                        tint.a = baseA * (.45f + .55f * Mathf.Sin(clock * 1.8f + i * 1.7f)) * intensity;
                        p.View.color = tint;
                    }
                }
                if(p.Position.y < -1.1f) p.Position.y+=2.2f;
                if(p.Position.y > 1.1f) p.Position.y-=2.2f;
                if(p.Position.x < -1.1f) p.Position.x+=2.2f;
                Vector3 position=center+Snap(p.Position.x*width*.5f,p.Position.y*height*.5f,pixelStep);
                p.View.transform.position=position;
                if(p.Front)
                {
                    p.View.sortingOrder=nearOrder;
                    float distance=((Vector2)position-player).sqrMagnitude;
                    float clearance=Mathf.SmoothStep(0,1,Mathf.Clamp01((distance-.96f)/2.28f));
                    var tint=p.View.color;
                    tint.a=(p.Rain?.34f*rainStrength:.26f)*intensity*clearance*ambientStateMultiplier;
                    p.View.color=tint;
                }
                else if(p.Rain && refreshRain)
                {
                    var tint=p.View.color;
                    tint.a=(.23f+.48f*p.Depth)*intensity*rainStrength*ambientStateMultiplier;
                    p.View.color=tint;
                }
                if (!p.Rain && !p.Splash && activeMoteClip != null && activeMoteClip.Frames.Length > 0)
                {
                    int fIdx = Mathf.FloorToInt(clock / activeMoteClip.FrameSeconds + i) % activeMoteClip.Frames.Length;
                    p.View.sprite = activeMoteClip.Frames[Mathf.Abs(fIdx)];
                }
                else if (p.Rain)
                {
                    var rClip = p.Depth > .65f ? activeRainNearClip : activeRainFarClip;
                    if (rClip != null && rClip.Frames.Length > 0)
                    {
                        int fIdx = Mathf.FloorToInt(clock / rClip.FrameSeconds + i) % rClip.Frames.Length;
                        p.View.sprite = rClip.Frames[Mathf.Abs(fIdx)];
                    }
                }
                particles[i]=p;
            }
        }
        void AdvanceSplash(ref Mote mote,int index,float dt,Vector2 center,float width,float height,float pixelStep)
        {
            float cycleLength=.62f+Fraction(index*61+5)*.33f;
            mote.SplashAge+=dt;
            if(mote.SplashCycle==0 || mote.SplashAge>=cycleLength)
            {
                if(mote.SplashAge>=cycleLength) mote.SplashAge-=cycleLength;
                mote.SplashCycle++;
                mote.SplashOnGround=false;
                int seed=index*31+mote.SplashCycle*73;
                for(int attempt=0;attempt<5;attempt++)
                {
                    float x=(Fraction(seed+attempt*17)*.94f-.47f)*width;
                    float y=(Fraction(seed*3+attempt*29)*.82f-.46f)*height;
                    Vector2 point=center+(Vector2)Snap(x,y,pixelStep);
                    if(!game.Map.Art.Contains(point-(Vector2)mapRoot.position)) continue;
                    mote.SplashPoint=point;
                    mote.SplashOnGround=true;
                    break;
                }
            }
            float progress=mote.SplashAge/.44f;
            mote.View.enabled=mote.SplashOnGround && progress<1 && visible;
            if(!mote.View.enabled) return;
            mote.View.transform.position=mote.SplashPoint;
            mote.View.sprite=splashArt[Mathf.Clamp(Mathf.FloorToInt(progress*3),0,2)];
            mote.View.color=new Color(.64f,.80f,1f,.55f*(1-progress)*intensity);
            mote.View.sortingOrder=-188;
        }

        static Vector3 Snap(float x,float y,float step) =>
            new Vector3(Mathf.Round(x/step)*step,Mathf.Round(y/step)*step,0);

        void UpdateBoundaryFog()
        {
            if(!hasBoundary||ActiveBoundaryFogCount==0)return;
            // World-space perimeter, not a camera vignette. The dense portion
            // stays outside the map; only its soft inner fringe meets the floor.
            float depth=Mathf.Clamp(Mathf.Min(boundaryBounds.width,boundaryBounds.height)*.10f,2.5f,5f);
            for(int i=0;i<boundaryFog.Length;i++)
            {
                var edge=boundaryFog[i];if(edge==null||!edge.enabled)continue;
                int side=i/3,segment=i%3;
                bool vertical=side<2;
                float drift=reduced?0:Mathf.Sin(clock*.035f+i*1.7f)*.022f;
                float t=(segment+.5f)/3f+drift;
                Vector2 point=vertical
                    ? new Vector2(side==0?boundaryBounds.xMin:boundaryBounds.xMax,Mathf.LerpUnclamped(boundaryBounds.yMin,boundaryBounds.yMax,t))
                    : new Vector2(Mathf.LerpUnclamped(boundaryBounds.xMin,boundaryBounds.xMax,t),side==2?boundaryBounds.yMin:boundaryBounds.yMax);
                Vector2 outward=side==0?Vector2.left:side==1?Vector2.right:side==2?Vector2.down:Vector2.up;
                edge.transform.position=point+outward*depth*.5f;
                float length=(vertical?boundaryBounds.height:boundaryBounds.width)/3f*2.25f;
                Fit(edge,vertical?depth*1.6f:length,vertical?length:depth*1.6f);
            }
        }
        void RestoreGround()
        {
            foreach(var item in originals) if(item.Key!=null) item.Key.color=item.Value;
            originals.Clear();
            foreach(var filter in filters.Values) if(filter!=null) { filter.enabled=false; Destroy(filter.gameObject); }
            filters.Clear();
        }
        static void Fit(SpriteRenderer renderer,float width,float height)
        {
            var size=renderer.sprite.bounds.size;
            renderer.transform.localScale=new Vector3(width/Mathf.Max(.001f,size.x),height/Mathf.Max(.001f,size.y),1);
        }
        void OnEnable() { if(built) Refresh(); }
        void OnDisable() { Refresh(); }
        void OnDestroy()
        {
            RestoreGround();
            ornaments?.Dispose();
            living?.Dispose();
            if(Current==this) Current=null;
            if(effectsRoot!=null) Destroy(effectsRoot.gameObject);
            if(soft!=null) Destroy(soft);
            if(sunArt!=null) Destroy(sunArt);
            if(coldMote!=null) Destroy(coldMote);
            foreach(var sprite in rainArt) if(sprite!=null) Destroy(sprite);
            foreach(var sprite in splashArt) if(sprite!=null) Destroy(sprite);
            foreach(var sprite in mistArt) if(sprite!=null) Destroy(sprite);
            if(weatherTexture!=null) Destroy(weatherTexture);
            if(texture!=null) Destroy(texture); if(material!=null) Destroy(material);
            foreach(var sprite in ashSprites)if(sprite!=null) Destroy(sprite);
            if(ashLeaves!=null)Destroy(ashLeaves);
            if(ashStone!=null)Destroy(ashStone);
            if(airQuad!=null)Destroy(airQuad);
            if(rainVeil!=null)Destroy(rainVeil);
            if(mirrorInk!=null)Destroy(mirrorInk);
            if(filterMaterial!=null) Destroy(filterMaterial);
            if(reflectionMaterial!=null) Destroy(reflectionMaterial);
            foreach(var sprite in atlasSlices) if(sprite!=null) Destroy(sprite);
        }
    }
}
