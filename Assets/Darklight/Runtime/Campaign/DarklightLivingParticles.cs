using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    // One world-space mesh per atmosphere controller. All short-lived particles are value types.
    internal sealed class DarklightLivingParticles
    {
        enum Shape { Ember, Smoke, Leaf, Petal, Dust, Drop, Splash, Ring, Shard, Spark, Rune, Star, Flake, Coal, Thread, Moth, Pollen, Sprout, Stone, Guard, Edge, Wave, Burst, Rift, Ribbon, Sigil, Gem, Cinder, Wisp, Feather, Arc, Glimmer,
            EnvLeaf, EnvFirefly, EnvButterfly, EnvPetal, EnvSeed, EnvDust, EnvStone, EnvAsh,
            EnvCloth, EnvWebVine, EnvFlame, EnvEmber, EnvSmoke, EnvSpark, EnvShimmer,
            EnvDropSplash, EnvRipple, EnvStream, EnvRain, EnvMoisture, EnvRune, EnvVeil,
            EnvEmerald, EnvTrail }
        struct Source
        {
            public Vector2 point;
            public Light2D light;
            public Shape shape;
            public float next, rate;
            public Color color;
        }
        struct Grain
        {
            public Shape shape;
            public Vector2 origin, velocity;
            public float age, life, size, seed, gravity;
            public Color tint;
        }
        const int Capacity = 96;
        static readonly Shape[] Air = { Shape.Dust, Shape.Thread, Shape.Dust, Shape.Spark, Shape.Moth,
            Shape.Star, Shape.Coal, Shape.Ember, Shape.Flake, Shape.Rune };
        static readonly Color32[] Tints = {
            new(177,205,255,175), new(95,222,255,138), new(255,203,139,185), new(121,244,236,195),
            new(224,255,119,215), new(255,228,154,202), new(112,157,142,172), new(243,115,66,186),
            new(174,214,255,199), new(228,98,161,172) };
        readonly Grain[] pool = new Grain[Capacity];
        readonly List<Source> sources = new(64);
        readonly Vector3[] vertices = new Vector3[Capacity*4];
        readonly Vector2[] uv = new Vector2[Capacity*4];
        readonly Color32[] colors = new Color32[Capacity*4];
        readonly Mesh mesh;
        readonly Material ink;
        readonly Texture2D atlas;
        readonly MeshRenderer renderer;
        readonly Mesh[] depthMeshes = new Mesh[3];
        readonly MeshRenderer[] depthRenderers = new MeshRenderer[3];
        readonly int[][] depthIndices = { new int[Capacity*6], new int[Capacity*6], new int[Capacity*6] };
        readonly int[] depthCounts = new int[3];
        readonly bool animatedEnvironment;
        readonly TodayStepContacts steps = new();
        readonly Transform root;
        readonly int[] indices = new int[Capacity*6];
        uint seed=17839;
        int region,limit,count,serial=-1,form=-1;
        float nextAir,nextRain,time,nextScan,nextAura;
        Vector2 camera,extent,lastPlayer;
        CombatState lastState;
        bool moving,tracked;
        bool reducedMotion;
        DarklightGothicEclipseProfile climate;
        public int Count => count;
        public int Sources => sources.Count;
        public DarklightLivingParticles(Transform parent, Shader shader)
        {
            root=new GameObject("Partículas vivas").transform;
            root.SetParent(parent,false);
            atlas=DarklightDeliveryAssets.Load<Texture2D>("Darklight/PixelFX/veil-environment");
            animatedEnvironment=atlas!=null && atlas.width==128 && atlas.height==448;
            if(!animatedEnvironment)atlas=Paint();
            PrepareMetal();
            ink=new Material(shader){name="Gothic Pixel Fantasy • partículas",mainTexture=atlas};
            mesh=new Mesh{name="Partículas agrupadas"};
            mesh.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.enabled=false;
            depthMeshes[2]=mesh;depthRenderers[2]=renderer;
            for(int layer=0;layer<2;layer++)
            {
                var plane=new GameObject(layer==0?"Partículas de superfície":"Partículas intermediárias");
                plane.transform.SetParent(root,false);
                var surface=new Mesh{name="Partículas agrupadas plano "+layer};surface.MarkDynamic();
                plane.AddComponent<MeshFilter>().sharedMesh=surface;
                var draw=plane.AddComponent<MeshRenderer>();draw.sharedMaterial=ink;
                draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;draw.receiveShadows=false;draw.enabled=false;
                depthMeshes[layer]=surface;depthRenderers[layer]=draw;
            }
            for(int i=0;i<Capacity;i++)
            {
                int j=i*6,v=i*4;
                indices[j]=v;indices[j+1]=v+2;indices[j+2]=v+1;
                indices[j+3]=v;indices[j+4]=v+3;indices[j+5]=v+2;
            }
        }
        // 32 hand-authored eight-pixel stamps. Dots are transparent, + is a half-tone.
        static Texture2D Paint()
        {
            string[] stamps={
                ".....+../....#.../...##.../..###.../..##+.../...+..../......../........",
                "......../...+++../..+###+./.+####+./.+####+./..+##+../...++.../........",
                "......#./....###./..####../.##.##../.####.../..##..../.#....../........",
                "......../....##../..####../.####.../..##..../...+..../......../........",
                "......../......../...+..../..##+.../..+##.../...+..../......../........",
                ".....+../....#+../....#.../...##.../...#..../..##..../..+...../........",
                "......../......../.#....#./..#...../....##../...##.../.+....+./........",
                "......../......../..+##+../##....##/..+##+../......../......../........",
                "......../...##.../..####../..###.../..##..../..+...../......../........",
                ".......+/......#./.....#../....##../...##.../..#...../.+....../........",
                "...#..../..#.#.../.#.#.#../..#.#.../...#..../..##..../...#..../........",
                "......../...+..../...#..../.+###+../...#..../...+..../......../........",
                "......../.#.#.#../..###.../.#####../..###.../.#.#.#../......../........",
                "......../......../..+##.../.#####../..###.../....+.../......../........",
                ".....+../....#.../....#.../...#..../..#...../..#...../.+....../........",
                "......../......../.+...+../.##.##../..###.../...#..../......../........",
                "......../...#..../...##.../..####../...##.../....#.../......../........",
                "......../......../...#..../..#.#.../.#.#.#../..###.../...#..../........",
                "......../...##.../..####../.######./..#####./...##.../......../........",
                "......../...##.../..#..#../.#.##.#./..#..#../...##.../......../........",
                ".......#/......#./.....#../....#.../...#..../..#...../.#....../#.......",
                "......../......../...##.../..#..#../.##..##./.#....#./..#..#../........",
                "...#..../..#.#.../.#...#../#.###.#./.#...#../..#.#.../...#..../........",
                "......../#......#/.#....#./..#..#../...##.../.#....#./#......#/........",
                "......../.....##./....##../...##.../..##..../.##...../.#....../........",
                "....#.../...#..../..#..#../.#.##.#./..#..#../...#..../....#.../........",
                "......../...##.../..####../..#..#../...##.../....#.../......../........",
                "......../......../.....#../....#.../...##.../..####../...#..../........",
                "....#.../...#..../..#..#../.#..#..#/#..#..#./..#..#../...#..../........",
                ".....#../....#.../...##.../..####../.######./..##.#../...#..../........",
                "......../......../..####../.#....#./#......#/#......#/......../........",
                "......../....#.../...###../..#.#.#./....#.../...#..../......../........"
            };
            var pixels=new Color32[32*64];
            for(int i=0;i<stamps.Length;i++)
                for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                {
                    char c=stamps[i][9*y+x];
                    pixels[(i/4*8+7-y)*32+i%4*8+x]=new Color32(255,255,255,(byte)(c=='#'?255:c=='+'?122:0));
                }
            var tex=new Texture2D(32,64,TextureFormat.RGBA32,false){name="Atlas de partículas 06",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
        float Rand(){seed=seed*1664525u+1013904223u;return (seed>>8)*(1f/16777216f);}
        float Signed()=>2*Rand()-1;
        readonly Sprite[] metal=new Sprite[16];
        readonly SpriteRenderer[] sparks=new SpriteRenderer[6];
        readonly float[] born=new float[6];
        int slot;
        void PrepareMetal()
        {
            var tex=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Metal06");
            if(!tex||tex.width!=544||tex.height!=320)return;
            tex.filterMode=FilterMode.Point;
            for(int i=0;i<16;i++)
                metal[i]=Sprite.Create(tex,new Rect(i%4*136,240-i/4*80,136,80),new Vector2(44/136f,.5f),105,0,SpriteMeshType.FullRect);
            for(int i=0;i<sparks.Length;i++)
            {
                var s=new GameObject("Centelha").AddComponent<SpriteRenderer>();
                s.transform.SetParent(root,false);
                sparks[i]=s;s.enabled=false;
            }
        }
        public void Clear()
        {
            foreach(var s in sparks)if(s)s.enabled=false;
            foreach(var draw in depthRenderers)if(draw)draw.enabled=false;
            map=null;limit=0;count=0;steps.Reset();tracked=moving=false;
            serial=form=-1;nextRain=nextAir=nextScan=nextAura=time=0;
        }
        public void Configure(int index,DarklightMapArt art,Transform scenery)
        {
            Clear();sources.Clear();region=Mathf.Clamp(index,0,9);
            climate=DarklightGothicEclipseProfiles.ForChapter(region);
            if(art==null || scenery==null)return;
            Transform lights=scenery.Find("LuzesModulares");
            if(art.lights!=null)foreach(var point in art.lights)
            {
                var lamp=lights?.Find(point.name)?.GetComponent<Light2D>();
                var at=lamp!=null?(Vector2)lamp.transform.position:(Vector2)scenery.TransformPoint(art.World(point.point));
                switch(point.kind)
                {
                    case "flame": case "torch": case "fire": case "brazier": case "forge":
                    case "candle": case "lantern":
                        Add(at,Shape.EnvFlame,new Color(1,.77f,.35f),1.05f,lamp);
                        if(point.kind is "brazier" or "forge")Add(at,Shape.EnvAsh,new Color(.6f,.57f,.6f,.65f),1.4f,lamp);
                        break;
                    case "window":
                        Add(at+Vector2.down*.45f,Shape.EnvDust,new Color(1,.88f,.68f,.55f),.8f,lamp);break;
                    case "crystal": case "ritual": case "relic": case "neon":
                        Add(at,point.kind=="ritual"?Shape.EnvRune:Shape.EnvVeil,Tints[region],1.05f,lamp);
                        if(point.kind is "ritual" or "relic")Add(at,Shape.EnvEmerald,new Color(.24f,1,.59f,.72f),1.2f,lamp);
                        break;
                }
            }
            if(art.foreground!=null)foreach(var item in art.foreground)
            {
                var at=(Vector2)scenery.TransformPoint(art.World(new Vector2(item.x+item.width*.5f,item.y+item.height*.3f)));
                var foot=(Vector2)scenery.TransformPoint(art.World(item.foot));
                string label=item.name.ToLowerInvariant();
                if(label.Contains("arvore")||label.Contains("árvore"))
                {
                    Add(at,Shape.EnvLeaf,label.Contains("carmes")||region==0?new Color(1,.23f,.29f):new Color(.66f,.84f,.28f),.72f);
                    if(region==4)
                    {
                        Add(foot+Vector2.up*.4f,Shape.EnvFirefly,new Color(.81f,1,.34f),1.8f);
                        Add(at,Shape.EnvButterfly,new Color(.77f,.7f,1),2.4f);
                        Add(at,Shape.EnvPetal,new Color(1,.48f,.63f),1.7f);
                        Add(foot+Vector2.up*.5f,Shape.EnvSeed,new Color(.66f,.85f,.61f),2.2f);
                    }
                }
                else if(region==0 && (label.Contains("casa")||label.Contains("barraca")))
                    Add(at,Shape.EnvDropSplash,new Color(.62f,.8f,1,.68f),.85f);
                if(label.Contains("ruina")||label.Contains("ruína")||label.Contains("arco"))
                {
                    Add(foot,Shape.EnvWebVine,new Color(.51f,.68f,.56f,.6f),1.3f);
                    Add(foot,Shape.EnvStone,new Color(.57f,.59f,.67f,.6f),3.4f);
                }
                if(label.Contains("bandeira")||label.Contains("estandarte")||label.Contains("tecido"))
                    Add(at,Shape.EnvCloth,new Color(.65f,.14f,.25f),1.1f);
            }
            // Authored flag anchors on the approved images, normalized to their full size.
            // They supplement baked cloth whose MapData has no separate foreground name.
            Vector2 cloth=region switch {
                0=>new(.392f,.11f),1=>new(.43f,.28f),2=>new(.435f,.43f),
                3=>new(.36f,.35f),4=>new(.37f,.62f),5=>new(.435f,.295f),
                6=>new(.365f,.23f),7=>new(.395f,.305f),8=>new(.36f,.48f),_=>new(.42f,.60f)};
            Add((Vector2)scenery.TransformPoint(art.World(Vector2.Scale(cloth,new Vector2(art.width,art.height)))),
                Shape.EnvCloth,new Color(.61f,.13f,.23f,.65f),1.1f);
            if(region==4)
                Add((Vector2)scenery.TransformPoint(art.World(new Vector2(244,466))),Shape.EnvStream,new Color(.4f,.68f,.83f,.6f),1.2f);
        }
        void Add(Vector2 p,Shape s,Color color,float delay,Light2D light=null)
            =>sources.Add(new Source{point=p,shape=s,color=color,rate=delay,light=light,next=Rand()*delay});
        bool Near(Vector2 p,float pad=0)=>Mathf.Abs(p.x-camera.x)<extent.x+pad && Mathf.Abs(p.y-camera.y)<extent.y+pad;
        void Emit(Shape shape,Vector2 p,Vector2 v,float size,float life,Color tint,float gravity=0)
        {
            if(count>=limit || !Near(p,1.4f))return;
            pool[count++]=new Grain{shape=shape,origin=p,velocity=v,life=life*(.84f+Rand()*.32f),size=size*(.78f+Rand()*.44f),seed=Signed(),gravity=gravity,tint=tint};
        }
        static bool Anchored(Shape shape)=>shape is Shape.EnvCloth or Shape.EnvWebVine or Shape.EnvFlame or Shape.EnvShimmer or Shape.EnvRune or Shape.EnvStream;
        bool WetSurface(Vector2 point,bool wet)
        {
            if(map?.Art==null || !map.Art.Contains(point))return false;
            var surface=TodaySurfaces.Resolve(region,point,map.Spawn,map);
            return surface==TodayFootstepSurface.Water || (wet && climate.Wetness>.35f && surface==TodayFootstepSurface.Stone);
        }
        void Environment(float scale,bool wet)
        {
            if(time>=nextScan)
            {
                nextScan=time+.045f;
                for(int i=0;i<sources.Count;i++)
                {
                    var s=sources[i];
                    if(time<s.next || !Near(s.point,1.2f) || (s.light!=null&&!s.light.isActiveAndEnabled))continue;
                    float rate=s.light!=null?Mathf.Clamp(s.light.intensity*2.5f,.55f,1.25f):1;
                    s.next=time+s.rate*(.8f+.4f*Rand())/(rate*scale);sources[i]=s;
                    var p=s.point;
                    switch(s.shape)
                    {
                        case Shape.EnvFlame:
                            Emit(Shape.EnvFlame,p,Vector2.zero,.26f,1.25f,s.color);
                            Emit(Shape.EnvEmber,p,Vector2.up*.5f,.14f,1.05f,new Color(1,.48f,.13f,.82f));
                            if(Rand()<.35f)Emit(Shape.EnvSmoke,p+Vector2.up*.17f,Vector2.up*.24f,.35f,1.5f,new Color(.56f,.58f,.65f,.43f));
                            if(Rand()<.2f)Emit(Shape.EnvSpark,p,Vector2.up*.55f,.17f,.7f,new Color(1,.83f,.33f));
                            if(!reducedMotion)Emit(Shape.EnvShimmer,p,Vector2.zero,.4f,1.25f,new Color(1,.72f,.33f,.26f));
                            break;
                        case Shape.EnvLeaf:case Shape.EnvPetal:case Shape.EnvSeed:
                            p+=new Vector2(Signed()*.7f,Signed()*.2f);
                            Emit(s.shape,p,new Vector2(Signed()*.12f,-.28f),s.shape==Shape.EnvLeaf?.23f:.18f,3.4f,s.color,.035f);break;
                        case Shape.EnvFirefly:case Shape.EnvButterfly:
                            Emit(s.shape,p,new Vector2(Signed()*.09f,.04f),s.shape==Shape.EnvButterfly?.23f:.17f,3.2f,s.color);break;
                        case Shape.EnvDropSplash:
                            if(wet)Emit(s.shape,p,Vector2.down*.7f,.23f,.85f,s.color);break;
                        case Shape.EnvCloth:case Shape.EnvWebVine:
                            Emit(s.shape,p,Vector2.zero,s.shape==Shape.EnvCloth?.55f:.35f,1.4f,s.color);break;
                        case Shape.EnvStream:
                            if(WetSurface(p,true))Emit(s.shape,p,Vector2.zero,.5f,1.5f,s.color);break;
                        case Shape.EnvRune:
                            Emit(s.shape,p,Vector2.zero,.31f,1.5f,s.color);
                            Emit(Shape.EnvTrail,p,Vector2.up*.15f,.29f,1.5f,s.color);break;
                        default:
                            Emit(s.shape,p+Vector2.right*Signed()*.18f,Vector2.up*.16f,.2f,1.7f,s.color);
                            if(s.shape==Shape.EnvVeil && Rand()<.3f)Emit(Shape.EnvTrail,p,Vector2.up*.17f,.28f,1.5f,s.color);
                            break;
                    }
                }
            }
            if(time>=nextRain)
            {
                nextRain=time+.22f/scale;
                var p=camera+Vector2.Scale(extent,new Vector2(Signed(),Signed()));
                if(WetSurface(p,wet))
                {
                    Emit(Shape.EnvDropSplash,p,Vector2.zero,.24f,.7f,new Color(.58f,.77f,1,.7f));
                    Emit(Shape.EnvRipple,p,Vector2.zero,.42f,.85f,new Color(.55f,.75f,.92f,.58f));
                    if(Rand()<.3f)Emit(Shape.EnvMoisture,p,Vector2.up*.1f,.21f,1.4f,new Color(.62f,.77f,.84f,.44f));
                    if(climate.RainAmount>.05f)Emit(Shape.EnvRain,p+Vector2.up*1.8f,Vector2.down*2.4f,.28f,.6f,new Color(.56f,.72f,.95f,.55f));
                }
            }
        }
        DarklightMapDefinition map;
        void Foot(Vector2 p,bool wet,int force)
        {
            var surface=TodaySurfaces.Resolve(region,p,map.Spawn,map);
            bool water=surface==TodayFootstepSurface.Water || (wet&&surface==TodayFootstepSurface.Stone);
            bool grass=surface==TodayFootstepSurface.Grass;
            Color color=water?new Color(.62f,.81f,1,.86f):grass?new Color(.6f,.83f,.21f):
                surface==TodayFootstepSurface.Wood?new Color(.74f,.53f,.31f):
                surface is TodayFootstepSurface.Mud or TodayFootstepSurface.Dirt?new Color(.56f,.4f,.3f):
                region==8?new Color(.62f,.81f,1):new Color(.67f,.63f,.6f,.7f);
            if(water)Emit(Shape.EnvRipple,p,Vector2.zero,.28f*force,.32f,color);
            for(int k=0;k<force+1;k++)
                Emit(water?Shape.EnvDropSplash:grass?Shape.EnvLeaf:region==8?Shape.EnvVeil:Shape.EnvStone,p,
                    new Vector2(Signed()*.67f*force,.42f+Rand()*.65f),.134f,.32f,color,4);
        }
        public void EnemyFoot(Vector2 p,bool wet)
        {
            if(map!=null && time>0 && Near(p) && count<limit*.72f)Foot(p,wet,1);
        }
        public void LuciusStrike(Vector2 p,Vector2 dir,bool arconte,bool parry)
        {
            if(time<=0 || !Near(p))return;
            // Exclusively PixelFX for Lucius strike/parry when loaded; legacy fallback otherwise.
            if(DarklightPixelFXBank.PlayLuciusStrike(p+Vector2.up*.67f,dir,arconte,parry))return;
            Color hue=parry?new Color(1,.82f,.36f):arconte?DarklightRemaster.ArconteLight:new Color(.65f,.78f,1);
            Vector2 side=new Vector2(-dir.y,dir.x);
            if(sparks[slot])
            {
                var s=sparks[slot];born[slot]=time;slot=(slot+1)%sparks.Length;
                s.transform.position=p+Vector2.up*.67f;
                s.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                s.transform.localScale=Vector3.one*(parry?.92f:arconte?1.1f:.78f);
                s.color=hue;
                s.sprite=metal[0];s.sortingOrder=renderer.sortingOrder;s.enabled=true;
            }
            for(int i=0;i<(arconte?6:3);i++)
                Emit(arconte&&!parry?Shape.Shard:Shape.Spark,p+Vector2.up*.67f,
                    dir*(Rand()+.5f)*(parry?-1:1)+side*Signed()*1.5f,.165f,.34f,hue,2);
        }
        public void Strike(Vector2 point,Vector2 direction,bool heavy,bool fists,bool stories,int form,bool block=false)
        {
            if(time<=0 || !Near(point,.4f))return;
            Vector2 dir=direction.sqrMagnitude>.001f?direction.normalized:Vector2.up;
            // Exclusively PixelFX for combat impact, slash, and sparks when loaded; zero overlap with legacy emitters.
            if(DarklightPixelFXBank.PlayStrike(point,dir,heavy,fists,stories,form,block))return;
            Vector2 side=new Vector2(-dir.y,dir.x);
            bool ultimate=stories&&form==2;
            Color core=block?new Color(1,.9f,.55f):stories?new Color(.28f,1,.61f):
                form==1?new Color(.77f,.25f,1):form==2?new Color(1,.14f,.22f):
                fists?new Color(.98f,.39f,.12f):new Color(.82f,.91f,1);
            Color accent=ultimate?new Color(1,.81f,.28f):stories?new Color(.06f,.79f,.47f):
                form==1?new Color(.36f,.47f,1):new Color(1,.55f,.21f);
            if(sparks[slot])
            {
                var s=sparks[slot];born[slot]=time;slot=(slot+1)%sparks.Length;
                s.transform.position=point;
                s.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                float scale=block?.82f:fists?(heavy?1.08f:.80f):(heavy?1.12f:.80f);
                if(ultimate)scale*=1.12f;
                s.transform.localScale=Vector3.one*scale;
                s.color=!stories && !fists && form==0 && !block ? Color.white : Color.Lerp(core,Color.white,.22f);
                s.sprite=metal[0];s.sortingOrder=renderer.sortingOrder;s.enabled=true;
            }
            float power=heavy?1.35f:1;
            Emit(block?Shape.Guard:fists?Shape.Burst:Shape.Edge,point,dir*.24f,.32f*power,.135f,core);
            if(stories || heavy)Emit(stories?Shape.Wave:Shape.Ring,point,dir*.54f,.36f*power,.27f,accent);
            int pieces=block?4:(heavy?7:4)+(ultimate?3:0);
            for(int i=0;i<pieces;i++)
            {
                float fan=Signed();
                Vector2 velocity=fists ? (dir*Mathf.Cos(i*2.4f)+side*Mathf.Sin(i*2.4f))*1.35f+dir*.65f :
                    dir*(.7f+Rand()*1.7f)+side*fan*1.7f;
                Shape shape=block?Shape.Spark:stories?(ultimate&&i%3==0?Shape.Sigil:i%2==0?Shape.Gem:Shape.Ribbon):
                    form==1?Shape.Rift:form==2?Shape.Cinder:fists?Shape.Stone:Shape.Spark;
                Emit(shape,point,velocity*power,shape==Shape.Sigil?.185f:.132f,(heavy?.32f:.21f)+Rand()*.14f,
                    i%3==0?accent:core,stories?1:4);
            }
        }
        public void Dissipate(Vector2 p,Vector2 heading,Color tint)
        {
            if(time<=0||!Near(p))return;
            for(int i=0;i<3;i++)Emit(Shape.Wisp,p,heading.normalized*.42f+new Vector2(Signed(),Signed()),.12f,.25f,tint);
        }
        void Observe(DarklightCampaign game,Vector2 p,bool wet)
        {
            var player=DarklightCombatLab.Instance?.Player;
            if(player==null || !game.Active)return;
            var m=player.Model;
            if(m==null)return;
            bool walk=m.State==CombatState.Neutral && !m.ActiveThisTick && m.Motion.sqrMagnitude>.01f &&
                !game.Transforming && !game.VampireCasting && !game.Weapons.Swapping;
            bool grounded=!(player.AirCombo?.Height>.025f) && game.AbyssRider?.Active!=true;
            bool step=steps.Tick(m.Clock,walk&&grounded,p);
            float displacement=(p-lastPlayer).sqrMagnitude;
            bool moved=tracked && displacement>.000025f && displacement<2.25f;
            bool dodge=m.State==CombatState.Dodge && lastState!=CombatState.Dodge;
            if(grounded && (step || (moved&&walk&&!moving) || dodge || (moving&&!walk&&m.State==CombatState.Neutral&&displacement<1)))
                Foot(p,wet,dodge?2:1);
            if(dodge)Emit(Shape.Arc,p,(-m.DodgeDirection+Vector2.up)*.55f,.33f,.21f,Tints[region]);
            moving=walk && moved;
            lastPlayer=p;tracked=true;
            bool stories=m.StoriesSkin;
            Color accent=stories?new Color(.19f,1,.65f):game.Form==1?new Color(.72f,.34f,1):
                game.Form==2?new Color(1,.16f,.24f):new Color(1,.78f,.48f);
            Shape motif=stories?(game.Form==2?Shape.Rune:Shape.Shard):game.Form==2?Shape.Ember:game.Form==1?Shape.Thread:Shape.Spark;
            if(form!=game.Form && form>=0)
                for(int i=0;i<9;i++)Emit(form==2&&!stories?Shape.Feather:motif,p+Vector2.up*.6f,new Vector2(Signed()*1.6f,.5f+Rand()*2),.185f,.74f,accent,1);
            form=game.Form;
            if((form==2||game.Transforming) && time>=nextAura)
            {
                nextAura=time+.27f;
                Emit(motif,p+new Vector2(Signed()*.53f,.35f),new Vector2(Signed()*.16f,.82f),.139f,.93f,stories&&Rand()>.5f?new Color(1,.79f,.27f):accent);
            }
            if(m.ActiveThisTick && serial!=m.AttackSerial)
            {
                serial=m.AttackSerial;
                bool heavy=m.Attack.kind==StrikeKind.Heavy;
                var dir=m.Facing.normalized;
                var side=new Vector2(-dir.y,dir.x);
                if(heavy && grounded)Foot(p,wet,2);
                for(int i=0;i<(heavy?6:3);i++)
                    Emit(motif,p+dir*.74f+Vector2.up*.81f,dir*(1.3f+Rand()*2)+side*Signed()*1.5f,.15f,.24f,accent,2);
            }
            lastState=m.State;
        }
        public void Tick(DarklightCampaign game,Vector2 center,Vector2 halfSize,int order,int level,float dt,float opacity,bool wet,Vector2 player)
        {
            if(level<=0 || game==null || (!game.Training && game.Map?.Art==null))
            {
                if(tracked||count>0)Clear();
                return;
            }
            if(dt<=0)return;
            map=game.Map;camera=center;extent=halfSize;
            reducedMotion=game.ReducedFlashes;
            if(DarklightMobileQuality.Active)level=Mathf.Min(level,DarklightMobileQuality.Economy?1:2);
            limit=level==1?24:level==2?54:Capacity;
            count=Mathf.Min(count,limit);
            time+=dt;
            for(int n=0;n<sparks.Length;n++)
            {
                var s=sparks[n];
                if(!s||!s.enabled)continue;
                int frame=(int)((time-born[n])/.033f);
                if(frame<0||frame>=16){s.enabled=false;continue;}
                s.sprite=metal[frame];s.sortingOrder=order;
            }
            if(!game.Training)
            {
                Observe(game,player,wet);
                Environment(level==1?.35f:level==2?.67f:1,wet);
            }
            System.Array.Clear(depthCounts,0,3);
            int drawn=0;
            for(int i=0;i<count;)
            {
                ref Grain g=ref pool[i];
                g.age+=dt;
                if(g.age>=g.life){pool[i]=pool[--count];continue;}
                i++;
                float t=g.age/g.life;
                float angle=g.seed*5+time*3.9f;
                Vector2 p=g.origin+g.velocity*g.age+Vector2.down*(g.gravity*.5f*g.age*g.age);
                if(animatedEnvironment && (int)g.shape>=32 && !Anchored(g.shape))
                {
                    var wind=DarklightWindController.Active;
                    p+=(wind!=null?wind.CurrentWind:Vector2.zero)*(g.age*.12f);
                    if(g.shape is Shape.EnvFirefly or Shape.EnvButterfly)
                        p+=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle*1.4f))*.1f;
                }
                float x=g.size,y=x;
                Color tint=g.tint;
                switch(g.shape)
                {
                    case Shape.Ember:
                        tint=Color.Lerp(tint,new Color(.96f,.21f,.07f),t*1.6f);
                        tint=Color.Lerp(tint,new Color(.42f,.38f,.36f),Mathf.Max(0,t-.7f)*3);
                        p.x+=Mathf.Sin(angle)*.14f*t;break;
                    case Shape.Smoke:
                        x=y=x*(.45f+t);p.x+=.27f*t*Mathf.Sin(angle*.51f);break;
                    case Shape.Petal:case Shape.Leaf:
                        p.x+=.35f*Mathf.Sin(angle)+.2f*g.age*Mathf.Sin(time*.82f);
                        x*=Mathf.Cos(angle);p.y+=Mathf.Sin(angle*2)*.075f;break;
                    case Shape.Wave:case Shape.Arc:case Shape.Ring:x*=1+1.45f*t;y*=.63f+.65f*t;break;
                    case Shape.Moth:p.x+=Mathf.Sin(angle)*.24f;p.y+=Mathf.Cos(angle*1.4f)*.13f;break;
                    case Shape.Ribbon:case Shape.Wisp:case Shape.Edge:case Shape.Spark:x*=g.velocity.x<0?-1:1;break;
                    case Shape.Rune:case Shape.Star:tint.a*=.78f+.22f*Mathf.Sin(angle);break;
                }
                if(!Near(p,.5f))continue;
                if(g.life>1 && (player+Vector2.up-p).sqrMagnitude<.69f)tint.a*=.18f;
                tint.a*=opacity*Mathf.Clamp01((1-t)*2.25f)*Mathf.Min(1,t*15);
                float orientation=0;
                if(g.shape is Shape.Edge or Shape.Ribbon or Shape.Spark or Shape.Wisp)
                    orientation=Mathf.Atan2(g.velocity.y,g.velocity.x)-Mathf.PI*.25f;
                if(g.shape is Shape.Gem or Shape.Stone or Shape.Rift)orientation=t*g.seed*4;
                int layer=g.shape is Shape.EnvRipple or Shape.EnvStream or Shape.EnvDropSplash?0:
                    g.shape is Shape.EnvCloth or Shape.EnvWebVine or Shape.EnvFlame or Shape.EnvRune?1:2;
                int frame=Mathf.Clamp((int)(t*8),0,7);
                Quad(drawn,p,Mathf.Abs(orientation)>.001f?Mathf.Abs(x):x,y,(int)g.shape,tint,orientation,frame);
                int offset=depthCounts[layer];
                for(int index=0;index<6;index++)depthIndices[layer][offset+index]=indices[drawn*6+index];
                depthCounts[layer]+=6;drawn++;
            }
            // Keep simulation testable without submitting geometry to Unity's null graphics device.
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            int vertexCount=drawn*4;
            for(int layer=0;layer<3;layer++)
            {
                var draw=depthRenderers[layer];var surface=depthMeshes[layer];
                draw.enabled=depthCounts[layer]>0;
                if(!draw.enabled)continue;
                draw.sortingOrder=layer==0?-197:layer==1?order-2:order;
                surface.Clear(false);
                surface.SetVertices(vertices,0,vertexCount);surface.SetUVs(0,uv,0,vertexCount);surface.SetColors(colors,0,vertexCount);
                surface.SetTriangles(depthIndices[layer],0,depthCounts[layer],0,false);
                surface.bounds=new Bounds(root.InverseTransformPoint(center),halfSize*2+Vector2.one*3);
            }
        }
        void Quad(int n,Vector2 p,float w,float h,int k,Color32 c,float rotation,int frame)
        {
            int j=n*4;
            Vector3 q=root.InverseTransformPoint(new Vector3(Mathf.Round(p.x*96)/96,Mathf.Round(p.y*96)/96));
            float x=Mathf.Abs(w)*.5f,y=h*.5f;
            vertices[j]=q+new Vector3(-x,-y);vertices[j+1]=q+new Vector3(x,-y);
            vertices[j+2]=q+new Vector3(x,y);vertices[j+3]=q+new Vector3(-x,y);
            if(rotation!=0)
            {
                float co=Mathf.Cos(rotation),si=Mathf.Sin(rotation);
                for(int m=j;m<j+4;m++){
                    Vector3 delta=vertices[m]-q;
                    vertices[m]=q+new Vector3(delta.x*co-delta.y*si,delta.x*si+delta.y*co);
                }
            }
            float a,b,r,hUv;
            if(animatedEnvironment && k>=32)
            {
                a=(frame*16+.1f)/128; b=(448-(k-32+1)*16+.1f)/448;
                r=15.8f/128; hUv=15.8f/448;
            }
            else
            {
                k%=32;
                a=(k%4*8+.1f)/(animatedEnvironment?128:32);
                b=(k/4*8+.1f)/(animatedEnvironment?448:64);
                r=7.8f/(animatedEnvironment?128:32);hUv=7.8f/(animatedEnvironment?448:64);
            }
            if(w<0){a+=r;r=-r;}
            uv[j]=new Vector2(a,b);uv[j+1]=new Vector2(a+r,b);
            uv[j+2]=new Vector2(a+r,b+hUv);uv[j+3]=new Vector2(a,b+hUv);
            colors[j]=colors[j+1]=colors[j+2]=colors[j+3]=c;
        }
        public void Dispose()
        {
            foreach(var frame in metal)if(frame)Object.Destroy(frame);
            foreach(var surface in depthMeshes)if(surface)Object.Destroy(surface);
            Object.Destroy(ink);
            if(!animatedEnvironment)Object.Destroy(atlas);
        }
    }
}
