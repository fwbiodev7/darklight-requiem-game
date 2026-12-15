using System;
using System.Collections.Generic;
using UnityEngine;
namespace Darklight
{
    public static class DarklightMovementConfig
    {
        /// <summary>Canonical walk speed (m/s) of Deus das Histórias Normal.</summary>
        public const float CanonicalWalkSpeed = 4.5f;
    }

    public enum DarklightDifficulty { Normal,Hard,Extreme }
    public readonly struct DarklightDifficultyProfile
    {
        public readonly float reaction,windup,cooldown,flank,speed;
        public readonly int meleeSlots,projectileSlots,comboLength;
        public DarklightDifficultyProfile(float reaction,float windup,float cooldown,float flank,float speed,int melee,int ranged,int combo)
        {this.reaction=reaction;this.windup=windup;this.cooldown=cooldown;this.flank=flank;this.speed=speed;meleeSlots=melee;projectileSlots=ranged;comboLength=combo;}
        public static DarklightDifficultyProfile For(int mode)=>mode==2?new(.16f,.84f,.65f,.75f,1.12f,3,2,3):mode==1?new(.23f,.92f,.8f,.55f,1.06f,2,1,2):new(.33f,1,1,.3f,1,1,1,1);
        public static bool ExtremeUnlocked(DarklightProgress p)=>p!=null&&(p.completed||p.legacyFinaleCompleted||p.extremeUnlocked);
    }
    // A bounded move history rewards meaningful variation, never raw button count.
    public sealed class DarklightStyleMeter
    {
        readonly int[] history=new int[12];int cursor,count,lastWeapon=-1;float idle;
        public float Points {get;private set;}
        static readonly string[] ranks={"D","C","B","A","S","SS","SSS"};
        public int RankIndex=>Mathf.Clamp((int)(Points/65),0,6);
        public string Rank=>RankName(RankIndex);
        public static string RankName(int index)=>ranks[Mathf.Clamp(index,0,6)];
        public float RankProgress=>RankIndex==6?1:Mathf.Clamp01((Points-RankIndex*65)/65);
        public const float ComboWindow=3.25f;
        float comboIdle;
        public int ComboHits{get;private set;}
        public int BestCombo{get;private set;}
        public int TotalHits{get;private set;}
        public int CompletedCombos{get;private set;}
        public int PeakRankIndex{get;private set;}
        public int UniqueRecent {get;private set;}
        public float SpeedBonus=>RankIndex>=5?.14f:RankIndex>=4?.10f:RankIndex>=3?.06f:0f;
        public float Hit(int move,int weapon,bool aerial=false,bool finisher=false)
        {
            ComboHits++;TotalHits++;comboIdle=0;BestCombo=Mathf.Max(BestCombo,ComboHits);
            if(ComboHits==3)CompletedCombos++;
            return Award(move,weapon,aerial,finisher);
        }
        float Award(int move,int weapon,bool aerial=false,bool finisher=false)
        {
            int repeated=0,unique=0;bool exists=false;
            for(int i=0;i<count;i++){if(history[i]==move){repeated++;exists=true;}bool first=true;for(int j=0;j<i;j++)if(history[j]==history[i])first=false;if(first)unique++;}
            float gain=repeated==0?23:repeated==1?11:repeated==2?4:0;
            if(lastWeapon>=0&&lastWeapon!=weapon&&repeated<2)gain+=10;
            if(aerial&&repeated<2)gain+=5;if(finisher&&repeated<2)gain+=12;
            history[cursor]=move;cursor=(cursor+1)%history.Length;count=Mathf.Min(count+1,history.Length);if(!exists)unique++;UniqueRecent=unique;
            // Two-move loops can build competence, but top ranks require a wider repertoire.
            float cap=unique<3?185:unique<5?320:450;
            Points=Mathf.Min(cap,Points+gain);lastWeapon=weapon;idle=0;PeakRankIndex=Mathf.Max(PeakRankIndex,RankIndex);return gain;
        }
        public void Defense(bool perfect){float gain=Award(perfect?-100:-101,lastWeapon);if(perfect&&gain>0)Points=Mathf.Min(uniqueCap(),Points+7f);idle=0;comboIdle=0;}
        public void SwitchStrike(){float gain=Award(-102,lastWeapon);if(gain>0)Points=Mathf.Min(uniqueCap(),Points+4f);idle=0;comboIdle=0;}
        public void MultiHit(int extraTargets){if(extraTargets<=0)return;Points=Mathf.Min(uniqueCap(),Points+Mathf.Min(3,extraTargets)*4f);idle=0;}
        public void PostureBreak(){float gain=Award(-103,lastWeapon);if(gain>0)Points=Mathf.Min(uniqueCap(),Points+6f);idle=0;comboIdle=0;}
        float uniqueCap()=>UniqueRecent<3?185f:UniqueRecent<5?320f:450f;
        public void Damage(){Points=Mathf.Max(0,Points-65);ComboHits=0;comboIdle=0;}
        public void Tick(float dt){dt=Mathf.Max(0,dt);idle+=dt;comboIdle+=dt;if(idle>2)Points=Mathf.Max(0,Points-dt*9);if(comboIdle>ComboWindow)ComboHits=0;}
        public void Reset(){Points=0;cursor=count=0;lastWeapon=-1;UniqueRecent=0;idle=comboIdle=0;ComboHits=BestCombo=TotalHits=CompletedCombos=PeakRankIndex=0;}
    }
    public static class DarklightHitGeometry
    {
        public static bool Contains(AttackDefinition attack,Vector2 origin,Vector2 facing,Vector2 target,float extra,float progress,float previousProgress=0)
        {
            var delta=target-origin;float distance=delta.magnitude;
            if(distance>attack.range+extra||distance<attack.innerRange)return false;
            if(attack.hitShape==HitShape.Thrust)
            {float forward=Vector2.Dot(delta,facing.normalized);float side=Mathf.Abs(delta.x*facing.normalized.y-delta.y*facing.normalized.x);return forward>=0&&side<=attack.width*.5f;}
            float angle=attack.angle;
            if(attack.hitShape==HitShape.Sweep)
            {
                float signed=Vector2.SignedAngle(facing,delta),padding=Mathf.Min(12f,Mathf.Atan2(attack.width*.35f,Mathf.Max(.15f,distance))*Mathf.Rad2Deg);
                float start=-angle*.5f+angle*previousProgress,end=-angle*.5f+angle*progress;
                float minArc=Mathf.Min(start,end)-padding,maxArc=Mathf.Max(start,end)+padding;
                return signed>=minArc&&signed<=maxArc;
            }
            // A sweep covers the traversed arc; animation and contact share this phase.
            return Vector2.Angle(facing,delta)<=angle*.5f;
        }
    }

    // Single source of truth for Stories Arcane Burst presentation and swept gameplay-plane collision.
    public static class DarklightArcaneBurstGeometry
    {
        public const float Lifetime = .216f;
        public const float VisualPalmHeight = 1.06f;

        public static Vector2 PalmFloorOffset(Vector2 heading) =>
            (heading.sqrMagnitude > .01f ? heading.normalized : Vector2.down) * .60f;

        public static float Scale(AttackDefinition attack, int form)
        {
            float strikeScale = attack == null ? 1f : attack.kind switch
            {
                StrikeKind.Light => attack.finisher ? 1.08f : 1f,
                StrikeKind.Charged or StrikeKind.Skill => 1.14f,
                _ => 1.06f
            };
            return strikeScale * (form == 2 ? 1.12f : form == 1 ? 1.06f : 1f);
        }

        public static void Sample(Vector2 origin, Vector2 heading, float sizeScale, bool twisted, float phase,
            out Vector2 center, out Vector2 size)
        {
            Vector2 dir = heading.sqrMagnitude > .01f ? heading.normalized : Vector2.down;
            float p = Mathf.Clamp01(phase);
            float advance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 1.65f));
            float compression = Mathf.Lerp(1f, .58f, Mathf.Abs(dir.y));
            center = origin + dir * (compression * Mathf.Lerp(.43f, 1.18f, advance));
            size = new Vector2(Mathf.Lerp(1.16f, 2.36f, advance) * compression,
                Mathf.Lerp(.55f, twisted ? .89f : .76f, advance)) * sizeScale;
        }

        public static bool SweptContains(Vector2 origin, Vector2 heading, float sizeScale, bool twisted,
            float prevPhase, float currPhase, Vector2 targetPoint, float extraRange)
        {
            Vector2 dir = heading.sqrMagnitude > .01f ? heading.normalized : Vector2.down;
            Vector2 perp = new(-dir.y, dir.x);
            float p0 = Mathf.Clamp01(Mathf.Min(prevPhase, currPhase));
            float p1 = Mathf.Clamp01(Mathf.Max(prevPhase, currPhase));
            Sample(origin, dir, sizeScale, twisted, p0, out Vector2 c0, out Vector2 s0);
            Sample(origin, dir, sizeScale, twisted, p1, out Vector2 c1, out Vector2 s1);

            float d0 = Vector2.Dot(c0 - origin, dir);
            float d1 = Vector2.Dot(c1 - origin, dir);
            float minForward = Mathf.Min(d0 - s0.x * .5f, d1 - s1.x * .5f);
            float maxForward = Mathf.Max(d0 + s0.x * .5f, d1 + s1.x * .5f) + Mathf.Max(0f, extraRange);
            float maxHalfWidth = Mathf.Max(s0.y, s1.y) * .5f;
            if (p1 - p0 > .25f)
            {
                Sample(origin, dir, sizeScale, twisted, (p0 + p1) * .5f, out Vector2 cm, out Vector2 sm);
                float dm = Vector2.Dot(cm - origin, dir);
                minForward = Mathf.Min(minForward, dm - sm.x * .5f);
                maxForward = Mathf.Max(maxForward, dm + sm.x * .5f + Mathf.Max(0f, extraRange));
                maxHalfWidth = Mathf.Max(maxHalfWidth, sm.y * .5f);
            }

            Vector2 delta = targetPoint - origin;
            float forward = Vector2.Dot(delta, dir);
            float lateral = Mathf.Abs(Vector2.Dot(delta, perp));
            return forward >= minForward && forward <= maxForward && lateral <= maxHalfWidth;
        }
    }

    // Swept material blade segment collision projected onto the 2D gameplay plane.
    public static class DarklightBladeGeometry
    {
        public static bool SweptSegmentContains(Vector2 prevBase, Vector2 prevTip, Vector2 currBase, Vector2 currTip,
            Vector2 targetPoint, float bladeRadius = .28f)
        {
            float rSq = bladeRadius * bladeRadius;
            if (DistanceSqToSegment(targetPoint, prevBase, prevTip) <= rSq ||
                DistanceSqToSegment(targetPoint, currBase, currTip) <= rSq)
                return true;
            // Sample intermediate blade poses to avoid tunneling on fast swings / frame drops.
            for (int step = 1; step <= 3; step++)
            {
                float t = step * .25f;
                Vector2 b = Vector2.Lerp(prevBase, currBase, t);
                Vector2 tip = Vector2.Lerp(prevTip, currTip, t);
                if (DistanceSqToSegment(targetPoint, b, tip) <= rSq) return true;
            }
            return false;
        }

        static float DistanceSqToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= 1e-6f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return (p - (a + ab * t)).sqrMagnitude;
        }
    }
    // Bound simultaneous commitments; defenders and flankers continue to move.
    public sealed class DarklightThreatDirector
    {
        struct Lease{public DarklightEnemy owner;public float until;public bool ranged;}
        readonly List<Lease> leases=new();
        public bool Request(DarklightEnemy enemy,float now,int mode,bool ranged,bool visible,bool followUp=false)
        {
            int current = -1, count = 0;
            for (int i = leases.Count - 1; i >= 0; i--)
            {
                var lease = leases[i];
                var owner = lease.owner;
                if (owner == null || !owner.isActiveAndEnabled || owner.Health.IsDead || owner.Resolved ||
                    (owner.Visitor == DarklightVisitor.None ? !owner.HoldsGroundAttack : lease.until <= now))
                {
                    leases.RemoveAt(i);
                    if (current > i) current--;
                }
                else if (owner == enemy) current = i;
                else if (lease.ranged == ranged) count++;
            }
            if (!visible || (current >= 0 && !followUp)) return false;

            var profile = DarklightDifficultyProfile.For(mode);
            int limit = ranged ? profile.projectileSlots : profile.meleeSlots;
            if (count >= limit) return false;
            var updated = new Lease
            {
                owner = enemy,
                until = now + 1.15f + (profile.comboLength - 1 + (enemy.elite ? 1 : 0) + (enemy.Boss ? 1 : 0)) * .8f,
                ranged = ranged
            };
            if (current >= 0) leases[current] = updated;
            else leases.Add(updated);
            return true;
        }
        public void Clear()=>leases.Clear();
    }
}
