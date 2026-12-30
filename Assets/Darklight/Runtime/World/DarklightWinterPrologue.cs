using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
 [DefaultExecutionOrder(180)]
 public sealed partial class DarklightWinterPrologue : MonoBehaviour
 {
  const int TrackMax=128,SnowMax=84,StreakMax=18,PuffMax=80;
  DarklightCombatLab lab;DarklightCampaign game;Rigidbody2D body;Material material;
  readonly List<UnityEngine.Object> owned=new();readonly List<SpriteRenderer> props=new();
  readonly List<Obstacle> obstacles=new();
  readonly SpriteRenderer[] snow=new SpriteRenderer[SnowMax],streaks=new SpriteRenderer[StreakMax],tracks=new SpriteRenderer[TrackMax],puffs=new SpriteRenderer[PuffMax];
  readonly Vector2[] snowP=new Vector2[SnowMax],streakP=new Vector2[StreakMax],puffVelocity=new Vector2[PuffMax];
  readonly float[] born=new float[TrackMax],puffBorn=new float[PuffMax];
  readonly bool[] trackOnSnow=new bool[TrackMax];
  readonly Sprite[] bootSprites=new Sprite[48];
  readonly Light2D[] lamps=new Light2D[6];
  Sprite farFlake,midFlake,nearFlake,streakSprite,shadowSprite;
  Vector2[] route,lift,winch;Vector2 valid,lastStep,lastPos;int cursor,puffCursor,stepIndex,lastAttack=-1;
  float clock,nextSnowfall,nextMetal,nextStepSound,prevSpeed,warmth=100f;bool dodging,halted,wasMoving;
  AudioSource gust,steps,metal;AudioClip[] stepClips;
  readonly List<AudioSource> pausedSources=new();TodayCampaignSoundDesign oldSound;bool oldSoundEnabled;
  readonly struct Obstacle{public readonly Vector2 center;public readonly float rx,ry;public Obstacle(Vector2 c,float rx,float ry){center=c;this.rx=rx;this.ry=ry;}}
  [Serializable]sealed class Memory{public int version=1;public bool winch,lift,rune,refuge;}
  Memory memory=new();string message="",hint="";float messageUntil;
  string Journal=>Path.Combine(Path.GetDirectoryName(DarklightProgress.VideoProfile),"winter-discoveries-v1.json");
  public int Discoveries=>(memory.winch?1:0)+(memory.lift?1:0)+(memory.rune?1:0);
  public bool GateUnlocked=>Discoveries>=3;
  public float Warmth=>warmth;
  public bool NearHeatSource{get{if(body==null)return true;Vector2 p=body.position;if(Vector2.Distance(p,Pixel(720,580))<2.0f)return true;for(int i=0;i<lamps.Length;i++)if(i!=4&&lamps[i]!=null&&Vector2.Distance(p,lamps[i].transform.position)<2.8f)return true;return false;}}
  public int Footprints{get{int n=0;foreach(var t in tracks)if(t!=null&&t.enabled)n++;return n;}}
  public Vector2[] MainRoute=>route;
  public Vector2[] LiftRoute=>lift;
  public Vector2[] WinchRoute=>winch;
  public Vector2 RecoveryPoint=>memory.refuge?Pixel(720,580):route[0];
  public bool RefugeReached=>memory.refuge;
  public int ActiveSnowPuffs{get{int n=0;foreach(var p in puffs)if(p!=null&&p.enabled)n++;return n;}}
  public IReadOnlyList<SpriteRenderer> Props=>props;
  public int ObstacleCount=>obstacles.Count;
  public string Objective=>Discoveries==3?"O MOSTEIRO · ENTRE PELO PORTÃO":"SIGA AS RUNAS · VESTÍGIOS "+Discoveries+" / 3";
  public string Hint=>Time.unscaledTime<messageUntil?message:hint;
  public static Vector2 Pixel(float x,float y)=>new((x-768)/48f,(512-y)/48f);

  public void Initialize(DarklightCombatLab owner,DarklightCampaign campaign)
  {
   lab=owner;game=campaign;body=lab.Player.GetComponent<Rigidbody2D>();
   route=Points(new[]{new Vector2(620,940),new(630,875),new(685,815),new(760,750),new(795,695),new(775,640),new(720,580),new(718,520),new(747,467),new(815,423),new(900,400),new(995,368),new(1065,320),new(1080,287)});
   lift=Points(new[]{new Vector2(720,580),new(840,578),new(930,620),new(1030,642),new(1140,628),new(1260,590)});
   winch=Points(new[]{new Vector2(720,580),new(620,584),new(530,604),new(442,594),new(400,565)});
   material=new Material(Resources.Load<Shader>("Darklight/Winter/WinterUnlit"));owned.Add(material);
   var terrain=Resources.Load<Texture2D>("Darklight/Winter/Terrain");
   if(terrain==null)throw new InvalidOperationException("Winter terrain asset is missing");
   var ground=Sprite.Create(terrain,new Rect(0,0,terrain.width,terrain.height),Vector2.one*.5f,48);owned.Add(ground);Create("WinterTerrain",ground,-30000);
   shadowSprite=CreateShadowSprite();

   // Core relics and architectural props with tight base-only colliders and contact shadows.
   AddModule("RuneShard",2,Pixel(760,535),1.12f,.34f,.16f,false);
   AddModule("RuinedRuneGear",3,Pixel(531,585),1.75f,.58f,.26f,false);
   AddModule("BrokenButtress",4,Pixel(952,342),1.85f,.56f,.26f,false);
   AddModule("WarmBrazier",5,Pixel(652,822),1.18f,.38f,.20f,false);

   // Repositioned, varied, grounded winter pines placed OFF stone roads & cliffs.
   // Each pine gets a base snowdrift and soft slate contact shadow + trunk-only collider.
   AddPine("PineA",Pixel(860,732),4.1f,false,.44f,.22f);
   AddPine("PineB",Pixel(628,488),4.5f,false,.48f,.24f);
   AddPine("PineA",Pixel(1126,654),3.6f,true,.40f,.20f);
   AddPine("PineB",Pixel(546,808),3.7f,true,.42f,.21f);
   AddPine("PineA",Pixel(964,520),3.3f,false,.38f,.19f);

   // Subtle snowdrifts tucked naturally along road shoulders and transitions.
   AddWhole("Drift",Pixel(676,868),.34f,false,false);
   AddWhole("Drift",Pixel(722,812),.27f,false,true);
   AddWhole("Drift",Pixel(804,766),.30f,false,false);
   AddWhole("Drift",Pixel(822,684),.23f,false,true);
   AddWhole("Drift",Pixel(712,622),.25f,false,false);
   AddWhole("Drift",Pixel(678,542),.28f,false,true);
   AddWhole("Drift",Pixel(876,442),.29f,false,false);
   AddWhole("Drift",Pixel(1002,390),.24f,false,true);
   AddWhole("Drift",Pixel(1068,648),.25f,false,false);
   AddWhole("Drift",Pixel(476,612),.24f,false,true);
   AddWhole("Drift",Pixel(906,506),.26f,false,false);

   // Winter PixelFX 3.0: pooled weather, authored contact prints, breath and pine snowfall.
   farFlake=CreateFlakeSprite(2,0);midFlake=CreateFlakeSprite(3,1);nearFlake=CreateFlakeSprite(5,2);
   streakSprite=CreateWindStreakSprite();
   InitializePixelFx();

   for(int i=0;i<SnowMax;i++)
   {
    int layer=i%3;
    Sprite sp=layer==0?farFlake:layer==1?midFlake:nearFlake;
    int order=layer==0?-20000:layer==1?1200+i:22000;
    snow[i]=Create("WinterSnow"+i,sp,order);
    snowP[i]=new Vector2(-16+Mathf.Repeat(i*7.137f,32),-10.6667f+Mathf.Repeat(i*3.731f,21.3334f));
   }
   for(int i=0;i<StreakMax;i++)
   {
    streaks[i]=Create("WinterWindStreak"+i,streakSprite,-9500+i);
    streakP[i]=new Vector2(-16+Mathf.Repeat(i*9.41f,32),-9.5f+Mathf.Repeat(i*4.27f,19f));
    streaks[i].color=new Color(.82f,.9f,1,0);
   }
   for(int i=0;i<TrackMax;i++)
   {
    tracks[i]=Create("WinterTrack"+i,bootSprites[0],-10000+i);
    tracks[i].enabled=false;born[i]=-100;
   }
   for(int i=0;i<PuffMax;i++)
   {
    puffs[i]=Create("WinterDisplacedSnow"+i,i%2==0?midFlake:farFlake,21900);
    puffs[i].enabled=false;puffBorn[i]=-100;
   }

   // Warm amber torch/brazier lights balanced against the cool emerald rune light.
   Vector2[] at={Pixel(562,912),Pixel(465,552),Pixel(1257,555),Pixel(1080,263),Pixel(755,569),Pixel(652,822)};
   var remaster=game.GetComponent<DarklightRemaster>();
   for(int i=0;i<lamps.Length;i++)
   {
    var o=new GameObject("WinterLight"+i);o.transform.SetParent(transform);o.transform.position=at[i];
    var l=o.AddComponent<Light2D>();lamps[i]=l;l.lightType=Light2D.LightType.Point;
    l.pointLightOuterRadius=i==4?1.75f:3.3f;l.pointLightInnerRadius=.2f;
    l.color=i==4?new Color(.22f,.86f,.58f):new Color(1,.60f,.24f);
    l.intensity=i==4?.42f:.62f;
    remaster?.RegisterReviewLight(l);
   }
   oldSound=game.GetComponent<TodayCampaignSoundDesign>();if(oldSound!=null){oldSoundEnabled=oldSound.enabled;oldSound.enabled=false;}
   foreach(var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))if(a.isPlaying){a.Pause();pausedSources.Add(a);}
   gust=Source("WinterWind",true);gust.clip=Resources.Load<AudioClip>("Darklight/Winter/FrozenWind");steps=Source("SnowCompression",false);metal=Source("FrozenMetal",false);metal.clip=Resources.Load<AudioClip>("Darklight/Winter/RuneMetal");
   stepClips=new[]{Resources.Load<AudioClip>("Darklight/Winter/SnowStep0"),Resources.Load<AudioClip>("Darklight/Winter/SnowStep1"),Resources.Load<AudioClip>("Darklight/Winter/SnowStep2")};
   if(!DarklightAutomation.Silent&&gust.clip!=null)gust.Play();
   try{if(File.Exists(Journal)){var m=JsonUtility.FromJson<Memory>(File.ReadAllText(Journal));if(m!=null&&m.version==1)memory=m;}}catch(Exception e){Debug.LogWarning("Winter journal: "+e.Message);}
   ReturnToEntry();
   lastPos=body.position;
  }

  AudioSource Source(string id,bool loop){var o=new GameObject(id);o.transform.SetParent(transform);var a=o.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;return a;}
  Vector2[] Points(Vector2[] p){for(int i=0;i<p.Length;i++)p[i]=Pixel(p[i].x,p[i].y);return p;}
  SpriteRenderer Create(string id,Sprite s,int order){var o=new GameObject(id);o.transform.SetParent(transform,false);var r=o.AddComponent<SpriteRenderer>();r.sprite=s;r.sharedMaterial=material;r.sortingOrder=order;return r;}

  void AddContactShadow(Vector2 at,float rx,float ry,float alpha)
  {
   var sh=Create("WinterContactShadow",shadowSprite,-28500);
   sh.transform.position=at+new Vector2(.08f,-.04f);
   sh.transform.localScale=new Vector3(rx*2f,ry*2f,1);
   sh.color=Color.white;
  }

  void AddPine(string name,Vector2 at,float height,bool flipX,float colRx,float colRy)
  {
   AddWhole("Drift",at+new Vector2(0,-.08f),height*.085f,false,flipX);
   AddContactShadow(at,height*.28f,height*.10f,.38f);
   var r=AddWhole(name,at,height,true,flipX);
   if(r!=null)obstacles.Add(new Obstacle(at,colRx,colRy));
  }

  SpriteRenderer AddWhole(string name,Vector2 at,float height,bool foreground,bool flipX=false)
  {
   var t=Resources.Load<Texture2D>("Darklight/Winter/"+name);if(t==null)return null;
   var s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.12f),t.height/height,0,SpriteMeshType.FullRect);owned.Add(s);
   var r=Create(foreground?"WinterOccluder_"+name:"WinterOrganicSnowDrift",s,foreground?DarklightSorting.OrderForY(at.y):-29000);
   r.transform.position=at;r.flipX=flipX;
   if(foreground){props.Add(r);DarklightOcclusionSurface.Register(r,0,0,true);}
   return r;
  }

  void AddModule(string name,int cell,Vector2 at,float height,float colRx,float colRy,bool flipX=false)
  {
   var t=Resources.Load<Texture2D>("Darklight/Winter/Modules");if(t==null)return;
   AddContactShadow(at,colRx*1.45f,colRy*1.3f,.34f);
   var s=Sprite.Create(t,new Rect(cell%3*512,(1-cell/3)*512,512,512),new Vector2(.5f,.15f),512/height,0,SpriteMeshType.FullRect);owned.Add(s);
   var r=Create("WinterOccluder_"+name,s,DarklightSorting.OrderForY(at.y));
   r.transform.position=at;r.flipX=flipX;
   props.Add(r);DarklightOcclusionSurface.Register(r,0,0,true);
   obstacles.Add(new Obstacle(at,colRx,colRy));
  }

  Sprite CreateShadowSprite()
  {
   int w=24,h=12;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var p=new Color[w*h];
   for(int y=0;y<h;y++)for(int x=0;x<w;x++)
   {
    float dx=(x+.5f-w*.5f)/(w*.5f),dy=(y+.5f-h*.5f)/(h*.5f),d=dx*dx+dy*dy;
    float a=d<1f?(d<.55f?.38f:d<.82f?.24f:.10f):0f;
    p[y*w+x]=new Color(.06f,.10f,.22f,a);
   }
   t.SetPixels(p);t.Apply();t.filterMode=FilterMode.Point;owned.Add(t);
   var s=Sprite.Create(t,new Rect(0,0,w,h),Vector2.one*.5f,24);owned.Add(s);return s;
  }

  Sprite CreateFlakeSprite(int size,int tier)
  {
   var t=new Texture2D(size,size,TextureFormat.RGBA32,false);var p=new Color[size*size];
   if(tier==0)
   {
    p[0]=new Color(1,1,1,.75f);p[3]=new Color(1,1,1,.45f);
   }
   else if(tier==1)
   {
    for(int y=0;y<3;y++)for(int x=0;x<3;x++)if(x==1||y==1)p[y*3+x]=x==1&&y==1?Color.white:new Color(1,1,1,.65f);
   }
   else
   {
    int c=2;
    for(int y=0;y<5;y++)for(int x=0;x<5;x++)
    {
     int d=Mathf.Abs(x-c)+Mathf.Abs(y-c);
     if(d==0)p[y*5+x]=Color.white;
     else if(d==1)p[y*5+x]=new Color(1,1,1,.88f);
     else if(d==2&&x!=c&&y!=c)p[y*5+x]=new Color(1,1,1,.40f);
    }
   }
   t.SetPixels(p);t.Apply();t.filterMode=FilterMode.Point;owned.Add(t);
   var s=Sprite.Create(t,new Rect(0,0,size,size),Vector2.one*.5f,48);owned.Add(s);return s;
  }

  Sprite CreateWindStreakSprite()
  {
   int w=18,h=2;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var p=new Color[w*h];
   for(int x=0;x<w;x++)
   {
    float fade=Mathf.Sin((x+.5f)/w*Mathf.PI);
    p[x]=new Color(1,1,1,fade*.75f);
    if(x>2&&x<w-3)p[w+x]=new Color(1,1,1,fade*.4f);
   }
   t.SetPixels(p);t.Apply();t.filterMode=FilterMode.Point;owned.Add(t);
   var s=Sprite.Create(t,new Rect(0,0,w,h),Vector2.one*.5f,36);owned.Add(s);return s;
  }

  static bool InEllipse(Vector2 p,float px,float py,float rx,float ry)
  {
   Vector2 c=Pixel(px,py);float wrx=rx/48f,wry=ry/48f;
   float dx=(p.x-c.x)/wrx,dy=(p.y-c.y)/wry;
   return dx*dx+dy*dy<=1f;
  }

  // Open walkable terrain: broad stone roads + flat snowfields + courtyards + optional side alcoves.
  bool InWalkableTerrain(Vector2 p)
  {
   if(Near(p,route,1.35f)||Near(p,lift,1.30f)||Near(p,winch,1.35f))return true;
   // South entry snowfields & stairs terrace
   if(InEllipse(p,640,880,145,70)||InEllipse(p,690,810,130,80))return true;
   // Lower-west optional rune clearing & lower-east snow shoulder
   if(InEllipse(p,570,745,95,58)||InEllipse(p,835,735,95,65))return true;
   // Central Rune Compass Plaza (broad open clearing) + walkable behind-pine ledge
   if(InEllipse(p,720,580,175,118)||InEllipse(p,628,468,82,60))return true;
   // West Winch Terrace, lower chain stairs, & ruins clearing
   if(InEllipse(p,455,580,135,90)||InEllipse(p,395,560,85,65)||InEllipse(p,505,635,85,60))return true;
   // East Lift Approach & Wooden Platform
   if(InEllipse(p,965,625,115,65)||InEllipse(p,1120,625,105,60)||InEllipse(p,1255,585,110,72))return true;
   // East optional rune alcove
   if(InEllipse(p,910,490,95,62))return true;
   // North Monastery Forecourt & Gate Plaza
   if(InEllipse(p,1055,345,185,85)||InEllipse(p,890,415,140,72))return true;
   return false;
  }

  bool InObstacle(Vector2 p)
  {
   for(int i=0;i<obstacles.Count;i++)
   {
    var o=obstacles[i];
    float dx=(p.x-o.center.x)/o.rx,dy=(p.y-o.center.y)/o.ry;
    if(dx*dx+dy*dy<1f)return true;
   }
   return false;
  }

  public bool IsSnowSurface(Vector2 p)
  {
   if(Near(p,route,.72f)||Near(p,lift,.65f)||Near(p,winch,.65f))return false;
   if(InEllipse(p,720,580,78,56))return false;
   return true;
  }

  public bool InRoute(Vector2 p)=>InWalkableTerrain(p)&&!InObstacle(p);
  static bool Near(Vector2 p,Vector2[] path,float radius){for(int i=1;i<path.Length;i++){Vector2 e=path[i]-path[i-1];float t=Mathf.Clamp01(Vector2.Dot(p-path[i-1],e)/e.sqrMagnitude);if((p-path[i-1]-t*e).sqrMagnitude<=radius*radius)return true;}return false;}

  // Generates a diagnostic collision PNG overlay (green = walkable snow, gold = stone road, red = prop/tree base collider).
  public void ExportCollisionDiagnostic(string path)
  {
   int w=384,h=256;
   var outTex=new Texture2D(w,h,TextureFormat.RGBA32,false);
   var pixels=new Color[w*h];
   var src=Resources.Load<Texture2D>("Darklight/Winter/Terrain");
   for(int y=0;y<h;y++)for(int x=0;x<w;x++)
   {
    float px=x*(1536f/w),py=(h-1-y)*(1024f/h);
    Vector2 wp=Pixel(px,py);
    Color baseCol=new Color(.12f,.14f,.20f,1f);
    if(src!=null&&src.isReadable)baseCol=src.GetPixelBilinear(x/(float)w,y/(float)h);
    bool walk=InWalkableTerrain(wp),obs=InObstacle(wp),snowS=IsSnowSurface(wp);
    Color tint=obs?new Color(.95f,.18f,.18f,.92f):walk?(snowS?new Color(.15f,.88f,.45f,.62f):new Color(.96f,.76f,.22f,.58f)):new Color(.05f,.06f,.10f,.72f);
    pixels[y*w+x]=Color.Lerp(baseCol,new Color(tint.r,tint.g,tint.b,1f),tint.a);
   }
   outTex.SetPixels(pixels);outTex.Apply();
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   File.WriteAllBytes(path,outTex.EncodeToPNG());
   Destroy(outTex);
  }

  public void ReturnToEntry(){Teleport(RecoveryPoint);lab.Player.ResetModel();lastStep=RecoveryPoint;lastPos=RecoveryPoint;}
  public void Teleport(Vector2 p){ResetWinterContact();lastStep=p;lastPos=p;body.position=p;body.linearVelocity=Vector2.zero;lab.Player.transform.position=p;valid=p;}
  public void Interact()
  {
   int before=Discoveries;Vector2 p=body.position;
   if(Vector2.Distance(p,Pixel(400,565))<1.7f){memory.winch=true;warmth=Mathf.Min(100f,warmth+25f);Say("GUINCHO ROMPIDO · As correntes cederam sob a carga do Projeto Eclipse. Sob o gelo, o tambor ainda guarda calor.");}
   else if(Vector2.Distance(p,Pixel(1260,590))<1.7f){memory.lift=true;warmth=Mathf.Min(100f,warmth+25f);Say("ELEVADOR DO ABISMO · A última carga era gente, levada para o Véu Profundo depois que os sinos do Vinil pararam.");}
   else if(Vector2.Distance(p,Pixel(720,580))<1.3f){memory.rune=true;memory.refuge=true;warmth=100f;lab.Player.GetComponent<HealthSystem>().FullHeal();Say("ABRIGO ATIVADO · RUNA PARTIDA · Os condutores ao norte levam a assinatura de Lucius. O alicerce não suportou a drenagem.");}
   else if(Vector2.Distance(p,route[^1])<1.7f)
   {
    if(!GateUnlocked){Say("PORTÃO SELADO · Ative os 3 vestígios do Vale ("+Discoveries+"/3) para abrir a passagem até Vespera.");return;}
    game.ExitWinterPrologue(true);return;
   }
   else if(Vector2.Distance(p,route[0])<1.2f){game.ExitWinterPrologue();return;}else return;
   if(Discoveries>before && Vector2.Distance(p,winch[^1])<1.7f)game.PlayStoryFilm(2);
   if(Discoveries>before && Vector2.Distance(p,lift[^1])<1.7f)game.PlayStoryFilm(3);
   if(before<3&&Discoveries==3)Say("MEMÓRIA RECUPERADA · O Juramento do Degelo foi reunido no registro do prólogo.");
   try{Directory.CreateDirectory(Path.GetDirectoryName(Journal));File.WriteAllText(Journal,JsonUtility.ToJson(memory));}catch(Exception e){Debug.LogWarning(e.Message);}
   if(!DarklightAutomation.Silent&&metal.clip!=null){metal.volume=game.EffectsVolume*.3f;metal.Play();}
  }
  void Say(string text){message=text;messageUntil=Time.unscaledTime+9;game.Notice(text);}

  void LateUpdate()
  {
   if(lab==null||halted)return;if(lab.Paused){gust.Pause();return;}
   float dt=Mathf.Min(.05f,lab.CombatDelta);if(dt<=0)return;clock+=dt;
   if(!DarklightAutomation.Silent&&gust.clip!=null&&!gust.isPlaying){gust.UnPause();if(!gust.isPlaying)gust.Play();}
   Vector2 p=body.position;
   if(!InRoute(p))
   {
    Vector2 x=new(p.x,valid.y),y=new(valid.x,p.y);
    p=InRoute(x)?x:InRoute(y)?y:valid;
    Teleport(p);
   }
   else valid=p;

   float speed=(p-lastPos).magnitude/dt;lastPos=p;
   bool moving=speed>.4f;
   float intensity=DarklightSettings0662.Current.fog;bool effects=DarklightSettings0662.Current.atmosphere;
   int snowLimit=effects?Mathf.Min(SnowMax,24+DarklightSettings0662.Current.particles*20):0;
   float gustWave=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*.54f)),3);
   float wind=.30f+gustWave*1.55f;
   gust.volume=DarklightAutomation.Silent?0:game.AmbientVolume*.48f;

   TickWinterContacts(p,speed,moving);
   TickWinterAir(p,dt,wind,effects);

   var model=lab.Player.Model;if(model.State==CombatState.Attack&&model.ActiveThisTick&&model.AttackSerial!=lastAttack){lastAttack=model.AttackSerial;Burst(p+model.Facing*.55f,model.Facing,18,1.05f);}
   if(clock>nextSnowfall){nextSnowfall=clock+4.6f;foreach(var prop in props)if(prop!=null&&prop.name.Contains("Pine")&&Vector2.Distance(p,prop.transform.position)<3.6f)PineSnowfall(prop.transform.position);}
   if(clock>nextMetal){nextMetal=clock+10.7f;if(!DarklightAutomation.Silent&&Vector2.Distance(p,Pixel(530,604))<4){metal.volume=game.AmbientVolume*.17f;metal.Play();}}

   for(int i=0;i<TrackMax;i++)
   {
    float a=Mathf.Clamp01((40f-(clock-born[i]))/9f);
    tracks[i].enabled=a>0;
    float surfaceMul=trackOnSnow[i]?.52f:.14f;
    tracks[i].color=new Color(1,1,1,a*surfaceMul);
   }
   for(int i=0;i<SnowMax;i++)
   {
    int layer=i%3;
    float sway=Mathf.Sin(clock*(.9f+layer*.35f)+i*1.7f)*.08f;
    snowP[i]+=new Vector2(-wind*(.22f+.18f*layer)+sway,-.20f-.21f*layer)*dt;
    snowP[i]=new Vector2(Mathf.Repeat(snowP[i].x+16,32)-16,Mathf.Repeat(snowP[i].y+10.6667f,21.3334f)-10.6667f);
    snow[i].transform.position=snowP[i];
    snow[i].transform.localScale=Vector3.one*(layer==0?.85f:layer==1?1.0f:1.15f);
    snow[i].enabled=i<snowLimit;
    snow[i].color=new Color(.80f,.89f,1f,(.26f+layer*.14f)*intensity);
   }
   for(int i=0;i<StreakMax;i++)
   {
    streakP[i]+=new Vector2(-wind*(1.8f+i%3*.45f),-.12f)*dt;
    streakP[i]=new Vector2(Mathf.Repeat(streakP[i].x+16,32)-16,Mathf.Repeat(streakP[i].y+10f,20f)-10f);
    streaks[i].transform.position=streakP[i];
    streaks[i].enabled=effects&&gustWave>.08f&&IsSnowSurface(streakP[i]);
    streaks[i].color=new Color(.84f,.92f,1f,Mathf.Clamp01(gustWave*.42f)*intensity);
   }
   for(int i=0;i<PuffMax;i++)
   {
    float age=clock-puffBorn[i];
    puffs[i].enabled=effects&&age<puffLife[i]&&(!pinePuff[i]||puffs[i].transform.position.y>puffFloor[i]);
    if(!puffs[i].enabled)continue;
    puffVelocity[i]+=Vector2.down*dt*.75f;
    puffs[i].transform.position+=(Vector3)(puffVelocity[i]*dt);
    puffs[i].color=new Color(.84f,.92f,1f,(1-age/puffLife[i])*.72f);
   }
   for(int i=0;i<lamps.Length;i++)
   {
    lamps[i].enabled=DarklightSettings0662.Current.lighting>0;
    lamps[i].intensity=(i==4?.42f:.62f)*(1+Mathf.Sin(clock*2.2f+i)*.04f);
   }
   if(NearHeatSource)warmth=Mathf.MoveTowards(warmth,100f,dt*35f);
   else
   {
    warmth=Mathf.MoveTowards(warmth,0f,dt*(3.0f+gustWave*2.2f));
    if(warmth<=0f)
    {
     var hp=lab.Player.GetComponent<HealthSystem>();
     if(hp!=null&&!hp.IsDead&&hp.CurrentHealth>1f)hp.TakeDamage(dt*1.5f);
    }
   }
   hint="";
   if(Vector2.Distance(p,Pixel(400,565))<1.7f)hint="INTERAGIR · Examinar o guincho do Projeto Eclipse";
   else if(Vector2.Distance(p,Pixel(1260,590))<1.7f)hint="INTERAGIR · Examinar o elevador do Véu Profundo";
   else if(Vector2.Distance(p,Pixel(720,580))<1.3f)hint="INTERAGIR · Aquecer, salvar abrigo e ler a assinatura de Lucius";
   else if(Vector2.Distance(p,route[^1])<1.7f)hint=GateUnlocked?"INTERAGIR · Entrar em Vespera (Capítulo 1)":"PORTÃO SELADO · Reúna os 3 vestígios ("+Discoveries+"/3)";
   else if(Vector2.Distance(p,route[0])<1.2f)hint="INTERAGIR · Retornar ao menu";
   else if(warmth<28f)hint="FRIO INTENSO · Aproxime-se de uma tocha ou do abrigo central";
  }

  public void Burst(Vector2 p,Vector2 direction,int count,float strength)
  {
   if(!DarklightSettings0662.Current.atmosphere)return;
   count=Math.Min(count,4+DarklightSettings0662.Current.particles*5);
   for(int j=0;j<count;j++)
   {
    int i=puffCursor++%PuffMax;
    float a=j*2.399963f+clock;
    puffs[i].transform.position=p;
    puffs[i].transform.localScale=Vector3.one*(.65f+j%3*.35f);
    puffVelocity[i]=(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.55f+direction*.85f)*strength;
    puffBorn[i]=clock;puffLife[i]=.85f;pinePuff[i]=false;puffs[i].sortingOrder=DarklightSorting.OrderForY(p.y)+2;
   }
  }
  public void Shutdown(){if(halted)return;halted=true;if(gust!=null)gust.Stop();if(steps!=null)steps.Stop();if(metal!=null)metal.Stop();foreach(var a in pausedSources)if(a!=null&&!DarklightAutomation.Silent)a.UnPause();pausedSources.Clear();if(oldSound!=null)oldSound.enabled=oldSoundEnabled;}
  void OnDestroy(){Shutdown();foreach(var o in owned)if(o!=null)Destroy(o);}
 }
}
