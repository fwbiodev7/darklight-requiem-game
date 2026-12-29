using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    /// <summary>Bounded, pose-clock presentation only. Never changes combat, contacts, movement or authored pixels.</summary>
    public sealed class DarklightThunderPresentation
    {
        public static bool LightsEnabled = true;
        public static bool SecondaryMotionEnabled = true;
        public static bool AudioEnabled = true;
        public const int LightCapacity = 2, SparkCapacity = 8;
        readonly Light2D[] lights = new Light2D[LightCapacity];
        readonly SpriteRenderer[] sparks = new SpriteRenderer[SparkCapacity];
        int attackSerial = -1, contactSerial = -1, registeredChapter = -1;
        float contactClock = -100, dodgeStartClock = -100, dodgeEndClock = -100;
        Vector3 impact, dodgeStart, dodgeEnd;
        Vector2 dodgeDirection;
        bool wasDodging;
        public int ActiveLightCount { get { int n=0; foreach(var lamp in lights) if(lamp!=null&&lamp.enabled)n++; return n; } }
        public int ActiveSparkCount { get { int n=0; foreach(var spark in sparks) if(spark!=null&&spark.enabled)n++; return n; } }

        internal static int Detail => DarklightMobileQuality.Active
            ? (DarklightMobileQuality.Economy?0:Mathf.Clamp(DarklightMobileQuality.Profile-1,0,2))
            : Mathf.Clamp(DarklightRemaster.QualityLevel,0,2);

        // Sample the three painted hammer positions, without rotating or warping the body.
        public static Vector3 HammerHead(Vector3 feet,int direction,float height,float phase)
        {
            float x=DarklightThunderEffects.HeadAxis(direction);
            if(phase<.33f) return feet+new Vector3(-x,.36f,0)*height;
            if(phase<.74f) return feet+new Vector3(-x*.48f,.98f,0)*height;
            if(phase<1) return feet+new Vector3(x*1.13f,.58f,0)*height;
            return feet+new Vector3(x,.06f,0)*height;
        }

        readonly SpriteRenderer[] echoes=new SpriteRenderer[3];
        readonly Vector3[] footprints=new Vector3[3];
        readonly float[] stamp={-100,-100,-100};
        float lastStamp=-100;
        int cursor;
        void Echoes(SpriteRenderer actor, float now,bool dodging,int limit)
        {
            Vector3 position=actor.transform.position;
            if(limit>0 && dodging && now-lastStamp>=.035f &&
                (lastStamp<0 || (position-footprints[(cursor+2)%3]).sqrMagnitude>.01f))
            {
                var echo=echoes[cursor];
                if(echo==null)
                {
                    echo=echoes[cursor]=new GameObject("Thunder echo "+cursor).AddComponent<SpriteRenderer>();
                    echo.transform.SetParent(actor.transform.parent,false);
                }
                footprints[cursor]=position;
                stamp[cursor]=lastStamp=now;
                echo.sprite=actor.sprite;
                echo.transform.localScale=actor.transform.localScale;
                echo.sortingLayerID=actor.sortingLayerID;
                echo.sortingOrder=actor.sortingOrder-2;
                cursor=(cursor+1)%3;
            }
            for(int i=0;i<3;i++)
            {
                var echo=echoes[i];
                if(echo==null) continue;
                float age=now-stamp[i];
                echo.enabled=age>=0 && age<.15f && ((cursor+2-i)%3)<limit;
                if(!echo.enabled){echo.sprite=null;stamp[i]=-100;continue;}
                echo.transform.position=footprints[i];
                echo.color=new Color(1,.74f,.26f,.35f*(1-age/.15f));
            }
        }
        public void Present(SpriteRenderer actor,CombatModel model,int direction,int pose)
        {
            int quality=Detail;
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            float clock=model.Clock, t=model.StateTime;
            float height=DarklightThunderBank.Portrait.bounds.size.y*actor.transform.lossyScale.y;
            Vector3 feet=actor.transform.position;
            bool attacking=model.State==CombatState.Attack&&model.Attack!=null;
            float swing=attacking?t/model.Attack.startup:0;
            // Hammer bypasses the generic ActiveThisTick swing. Trigger the wind-up once
            // on its own pose clock so it precedes, rather than masks, the impact.
            if(attacking&&attackSerial!=model.AttackSerial)
            {
                attackSerial=model.AttackSerial;
                if(AudioEnabled && t<model.Attack.startup)
                    DarklightCampaign.Instance?.AudioDirector?.ThunderCue(DarklightSoundDirector.ThunderSwingPrefix,feet);
            }
            if(attacking&&pose==6&&contactSerial!=model.AttackSerial)
            {
                contactSerial=model.AttackSerial; contactClock=clock;
                impact=feet+Vector3.right*(DarklightThunderEffects.HeadAxis(direction)*height);
                if(!reduced&&quality>0&&model.ActiveThisTick)
                    DarklightCombatLab.Instance?.WorldCamera?.GetComponent<DarklightLabCamera>()?.Impulse(1);
                // Authored pose6 landing and vertical bolt share one bounded, layered electrical cue.
                if(AudioEnabled&&model.ActiveThisTick)
                    DarklightCampaign.Instance?.AudioDirector?.ThunderCue(DarklightSoundDirector.ThunderImpactPrefix,impact);
            }
            bool dodging=model.State==CombatState.Dodge;
            if(dodging&&!wasDodging)
            {
                dodgeStart=feet; dodgeStartClock=clock;
                dodgeDirection=model.Motion.sqrMagnitude>.01f?model.Motion.normalized:model.Facing;
            }
            if(!dodging&&wasDodging){dodgeEnd=feet;dodgeEndClock=clock;}
            wasDodging=dodging;
            bool trailAllowed=dodging || model.State==CombatState.Neutral && clock-dodgeEndClock<.15f;
            Echoes(actor,clock,dodging,trailAllowed&&SecondaryMotionEnabled&&!reduced?quality==0?1:quality==1?2:3:0);
            if(!dodging)lastStamp=-100;
            // A new model can reuse serial 1 after death, loading or an isolated reset.
            if(!attacking){contactSerial=-1;contactClock=-100;}
            else if(contactSerial!=model.AttackSerial)contactClock=-100;
            float age=clock-contactClock;
            float impactEnvelope=age>=0&&age<.22f?Mathf.Pow(1-age/.22f,2):0;
            float charge=attacking&&t<model.Attack.startup?Mathf.SmoothStep(0,1,t/model.Attack.startup):0;
            int lightLimit=reduced||!LightsEnabled?0:quality==0?0:quality==1?1:2;
            Vector3 head=HammerHead(feet,direction,height,swing);
            Light(actor,0,head,lightLimit>0 ? charge*.28f+impactEnvelope*.34f:0,1.65f+impactEnvelope*.5f);
            Light(actor,1,impact+Vector3.up*.2f,lightLimit>1?impactEnvelope*.48f:0,2.25f);
            int count=reduced?0:quality==0?2:quality==1?4:8;
            for(int i=0;i<SparkCapacity;i++)
            {
                if(i>=count){HideSpark(i);continue;}
                if(age>=0&&age<.24f)
                {
                    float phase=age/.24f;
                    float angle=(i*137.508f+direction*45f+contactSerial*19f)*Mathf.Deg2Rad;
                    Vector3 ray=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.5f,0);
                    Sprite(actor,i,i%3==0?"thunder-dodge":"thunder-trail",phase,
                        impact+ray*(.1f+phase*(.35f+i*.055f)),.22f+(i%3)*.065f,
                        angle*Mathf.Rad2Deg-90,actor.sortingOrder+2,1-phase);
                }
                else
                {
                    float startAge=clock-dodgeStartClock,endAge=clock-dodgeEndClock;
                    bool ending=endAge>=0&&endAge<.14f;
                    float da=ending?endAge:startAge;
                    if(da<0||da>=.14f||i>=Mathf.Min(count,4)){HideSpark(i);continue;}
                    Vector3 origin=ending?dodgeEnd:dodgeStart;
                    float phase=da/.14f;
                    Vector3 side=new Vector3(-dodgeDirection.y,dodgeDirection.x,0)*(i%2==0?1:-1);
                    float angle=Mathf.Atan2(dodgeDirection.y,dodgeDirection.x)*Mathf.Rad2Deg;
                    Sprite(actor,i,"thunder-dodge",phase,origin+(Vector3)dodgeDirection*(ending?.1f:-.15f)+side*(.07f+phase*.18f),
                        .28f+(i%2)*.09f,angle,actor.sortingOrder+1,(1-phase)*.7f);
                }
            }
        }
        void Light(SpriteRenderer actor,int index,Vector3 position,float intensity,float radius)
        {
            var lamp=lights[index];
            if(intensity<=.001f){if(lamp!=null){lamp.intensity=0;lamp.enabled=false;}return;}
            if(lamp==null)
            {
                var host=new GameObject("Thunder light "+index);host.transform.SetParent(actor.transform.parent,false);
                lamp=lights[index]=host.AddComponent<Light2D>();lamp.lightType=Light2D.LightType.Point;
                lamp.targetSortingLayers=new[]{actor.sortingLayerID};lamp.blendStyleIndex=1;
                lamp.shadowsEnabled=false;lamp.pointLightInnerRadius=.08f;lamp.falloffIntensity=.7f;
                // This pinned URP exposes normal settings as getters only; apply its serialized runtime configuration once.
                JsonUtility.FromJsonOverwrite("{\"m_NormalMapQuality\":1,\"m_NormalMapDistance\":0.7,\"m_UseNormalMap\":true}",lamp);
                // The remaster's actor/ground lighting samples these pooled sources and existing BC5 normals.
                Object.FindFirstObjectByType<DarklightRemaster>()?.RegisterReviewLight(lamp);
                registeredChapter=DarklightCampaign.Instance?.Progress?.chapter??-1;
            }
            int chapter=DarklightCampaign.Instance?.Progress?.chapter??-1;
            if(registeredChapter!=chapter)
            {
                var remaster=Object.FindFirstObjectByType<DarklightRemaster>();
                foreach(var source in lights)if(source!=null)remaster?.RegisterReviewLight(source);
                registeredChapter=chapter;
            }
            lamp.transform.position=position;lamp.color=new Color(1f,.72f,.2f);
            lamp.intensity=intensity;lamp.pointLightOuterRadius=radius;lamp.enabled=true;
        }
        void Sprite(SpriteRenderer actor,int index,string key,float phase,Vector3 position,float size,float angle,int order,float alpha)
        {
            var sprite=sparks[index];
            if(sprite==null)
            {
                sprite=sparks[index]=new GameObject("Thunder spark "+index).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(actor.transform.parent,false);
            }
            sprite.sprite=DarklightPixelFXBank.Frame065(key,Mathf.Clamp((int)(phase*12),0,11));
            sprite.transform.SetPositionAndRotation(position,Quaternion.Euler(0,0,angle));
            sprite.transform.localScale=Vector3.one*size;sprite.sortingLayerID=actor.sortingLayerID;sprite.sortingOrder=order;
            sprite.color=new Color(1,1,1,alpha);sprite.enabled=sprite.sprite!=null;
        }
        void HideSpark(int index){if(sparks[index]!=null){sparks[index].enabled=false;sparks[index].sprite=null;}}
        public void Clear()
        {
            for(int i=0;i<3;i++){stamp[i]=-100;if(echoes[i]!=null){echoes[i].enabled=false;echoes[i].sprite=null;}}
            cursor=0;lastStamp=-100;
            foreach(var lamp in lights)if(lamp!=null){lamp.intensity=0;lamp.enabled=false;}
            for(int i=0;i<SparkCapacity;i++)HideSpark(i);
            contactClock=dodgeStartClock=dodgeEndClock=-100;attackSerial=contactSerial=-1;wasDodging=false;
        }
    }
}
