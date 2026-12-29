using UnityEngine;

namespace Darklight
{
 public sealed partial class DarklightWinterPrologue
 {
  const int BreathMax=24;
  readonly SpriteRenderer[] breath=new SpriteRenderer[BreathMax];
  readonly Vector2[] breathVelocity=new Vector2[BreathMax];
  readonly float[] breathBorn=new float[BreathMax];
  readonly float[] puffLife=new float[PuffMax],puffFloor=new float[PuffMax];
  readonly bool[] pinePuff=new bool[PuffMax];
  DarklightCharacterView winterView;
  int contactPose=-1,breathCursor;
  float nextBreath,lastContactTime;
  Vector2 lastDirection=Vector2.up;

  void InitializePixelFx()
  {
   winterView=lab.Player.GetComponent<DarklightCharacterView>();
   var atlas=Resources.Load<Texture2D>("Darklight/Winter/SnowFootprints");
   if(atlas==null || atlas.width%8!=0 || atlas.height%6!=0)
    throw new System.InvalidOperationException("Winter SnowFootprints must contain 8 directions by 6 mark rows");
   int w=atlas.width/8,h=atlas.height/6;
   for(int row=0;row<6;row++)for(int d=0;d<8;d++)
   {
    int i=row*8+d;
    var s=Sprite.Create(atlas,new Rect(d*w,atlas.height-(row+1)*h,w,h),Vector2.one*.5f,48,0,SpriteMeshType.FullRect);
    s.name="WinterFoot_"+row+"_"+d;owned.Add(s);bootSprites[i]=s;
   }
   for(int i=0;i<BreathMax;i++)
   {
    breath[i]=Create("WinterCondensedBreath"+i,midFlake,22010);
    breath[i].enabled=false;breathBorn[i]=-100;
   }
  }

  void ResetWinterContact()
  {
   contactPose=-1;lastContactTime=clock;wasMoving=false;prevSpeed=0;
  }

  void TickWinterContacts(Vector2 p,float speed,bool moving)
  {
   Vector2 travel=p-lastStep;
   var state=lab.Player.Model.State;
   bool walking=moving&&state==CombatState.Neutral;
   bool known=false;int foot=-1;
   if(winterView!=null)known=winterView.TryGetWinterFootContact(out foot);
   bool contact=walking&&known&&foot>=0&&foot!=contactPose&&travel.sqrMagnitude>.0016f;
   // A missing/held presentation pose still leaves believable tracks. Never count
   // lunges, knockback, teleports, or input pushing against a tree as a step.
   bool fallback=walking&&travel.magnitude>(known?.65f:.30f)&&(!known||clock-lastContactTime>.45f);
   if(contact||fallback)
   {
    Vector2 direction=travel.normalized;
    lastDirection=direction;
    int side=contact?foot:stepIndex%2;
    int variation=(stepIndex/2)%2;
    Vector2 offset=new Vector2(direction.y,-direction.x)*(side==0?-.065f:.065f);
    PlaceWinterMark(p+offset,direction,(variation*2+side));
    bool onSnow=IsSnowSurface(p);
    if(onSnow)Burst(p+offset,-direction,3,.36f);
    stepIndex++;lastStep=p;lastContactTime=clock;
    if(clock>=nextStepSound)
    {
     nextStepSound=clock+.20f;
     if(!DarklightAutomation.Silent&&stepClips!=null&&stepClips.Length>0)
     {
      var clip=stepClips[stepIndex%stepClips.Length];
      if(clip!=null){steps.volume=game.EffectsVolume*game.PlayerVolume*(onSnow?.28f:.14f);steps.pitch=.92f+stepIndex%3*.05f;steps.PlayOneShot(clip);}
     }
    }
   }
   contactPose=walking&&known?foot:-1;
   if(!walking)lastStep=p;
   if(wasMoving&&!moving&&prevSpeed>1.6f&&IsSnowSurface(p))
   {PlaceWinterMark(p,lastDirection,5);Burst(p,-lastDirection,5,.42f);}
   bool dodge=state==CombatState.Dodge;
   if(dodge&&!dodging)
   {
    lastStep=p;
    PlaceWinterMark(p,lab.Player.Model.Facing,4);
    Burst(p,-lab.Player.Model.Facing,14,.68f);
   }
   if(dodge)lastStep=p;
   dodging=dodge;wasMoving=moving;prevSpeed=speed;
  }

  void PlaceWinterMark(Vector2 p,Vector2 direction,int row)
  {
   int d=(Mathf.RoundToInt(Mathf.Atan2(direction.x,direction.y)/(Mathf.PI/4f))%8+8)%8;
   var t=tracks[cursor];t.sprite=bootSprites[row*8+d];
   // World pixel contact keeps the little lit lip crisp while the actor interpolates.
   t.transform.position=new Vector3(Mathf.Round(p.x*48)/48,Mathf.Round(p.y*48)/48,0);
   t.transform.rotation=Quaternion.identity;
   t.sortingOrder=-10000+cursor;
   trackOnSnow[cursor]=IsSnowSurface(p);born[cursor]=clock;
   t.enabled=true;cursor=(cursor+1)%TrackMax;
  }

  void TickWinterAir(Vector2 p,float dt,float wind,bool effects)
  {
   if(effects&&clock>=nextBreath&&lab.Player.Model.State!=CombatState.Dead)
   {
    nextBreath=clock+(wasMoving?1.6f:2.8f);
    Vector2 facing=lab.Player.Model.Facing;
    // Root-relative mouth placement follows the complete rendered figure height.
    var renderer=lab.Player.GetComponentInChildren<SpriteRenderer>();
    float height=renderer!=null?renderer.bounds.size.y:1.5f;
    Vector2 mouth=p+Vector2.up*(height*.79f)+facing*.055f;
    int count=Mathf.Min(5,2+DarklightSettings0662.Current.particles);
    for(int j=0;j<count;j++)
    {
     int i=breathCursor++%BreathMax;
     breath[i].transform.position=mouth+new Vector2((j%3-1)*.022f,j*.012f);
     breathVelocity[i]=facing*.10f+new Vector2(-.06f-wind*.035f,.10f+j*.012f);
     breathBorn[i]=clock;
     breath[i].sortingOrder=DarklightSorting.OrderForY(p.y)+2;
    }
   }
   for(int i=0;i<BreathMax;i++)
   {
    float age=clock-breathBorn[i];
    breath[i].enabled=effects&&age>=0&&age<1.25f;
    if(!breath[i].enabled)continue;
    breath[i].transform.position+=(Vector3)(breathVelocity[i]*dt);
    breath[i].transform.localScale=Vector3.one*(.65f+age*1.1f);
    float alpha=Mathf.Min(age/.12f,1)*(1-age/1.25f)*.24f;
    breath[i].color=new Color(.82f,.9f,1,alpha);
   }
  }

  void PineSnowfall(Vector2 at)
  {
   if(!DarklightSettings0662.Current.atmosphere)return;
   int count=Mathf.Min(12,4+DarklightSettings0662.Current.particles*3);
   for(int j=0;j<count;j++)
   {
    int i=puffCursor++%PuffMax;
    puffs[i].transform.position=at+new Vector2((j%5-2)*.14f,1.15f+(j%3)*.33f);
    puffs[i].transform.localScale=Vector3.one*(.7f+j%3*.3f);
    puffs[i].sortingOrder=DarklightSorting.OrderForY(at.y)+2;
    puffVelocity[i]=new Vector2(-.12f-j%3*.025f,-.6f);
    puffBorn[i]=clock;puffLife[i]=2.2f;pinePuff[i]=true;puffFloor[i]=at.y;
   }
  }
 }
}
