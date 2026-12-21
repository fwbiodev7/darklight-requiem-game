using System.Collections.Generic;
using UnityEngine;
namespace Darklight
{
    public static class DarklightStrikeResolver
    {
        static readonly RaycastHit2D[] blockers=new RaycastHit2D[32];
        static readonly Dictionary<Collider2D,DarklightCombatant> combatantCache=new();
        static DarklightCombatant ResolveCombatant(Collider2D col)
        {
            if(col==null)return null;
            if(combatantCache.TryGetValue(col,out var cached)&&cached!=null)return cached;
            var found=col.GetComponentInParent<DarklightCombatant>();
            if(combatantCache.Count>512)combatantCache.Clear();
            if(found!=null)combatantCache[col]=found;
            return found;
        }
        public static void Resolve(DarklightFighter fighter,Rigidbody2D body,Collider2D[] contacts,
            bool hasBladeSegment=false,Vector2 prevBase=default,Vector2 prevTip=default,Vector2 currBase=default,Vector2 currTip=default)
        {
            var model=fighter.Model;var attack=model.Attack;var game=DarklightCampaign.Instance;
            if(attack==null)return;
            // Stories Arcane Bursts use their own swept burst geometry and simulation lifetime.
            if(game?.EquippedCosmetic==1&&model.Loadout.weapon==DarklightRuinFistsProfile.WeaponIndex)return;
            float extra=game?.StrikeRangeBonus??0;
            Vector2 queryCenter=body.position;
            float queryRadius=attack.range+extra;
            if(hasBladeSegment)
            {
                Vector2 bladeCenter=(prevBase+prevTip+currBase+currTip)*.25f;
                float r=Mathf.Max(Vector2.Distance(bladeCenter,prevBase),Vector2.Distance(bladeCenter,prevTip),
                    Vector2.Distance(bladeCenter,currBase),Vector2.Distance(bladeCenter,currTip))+.5f;
                queryCenter=bladeCenter;
                queryRadius=Mathf.Max(queryRadius,r);
            }
            int count=Physics2D.OverlapCircle(queryCenter,queryRadius,new ContactFilter2D{useTriggers=true,useLayerMask=false},contacts);
            float hitstop=0;
            int hitTargets=0;
            for(int i=0;i<count;i++)
            {
                var target=ResolveCombatant(contacts[i]);
                if(!AcceptTarget(fighter,game,target,out var enemy))continue;
                Vector2 point=contacts[i].ClosestPoint(body.position);
                Vector2 targetPos=(Vector2)target.transform.position;
                Vector2 samplePoint=Vector2.Lerp(point,targetPos,0.35f);
                if(hasBladeSegment)
                {
                    if(!DarklightBladeGeometry.SweptSegmentContains(prevBase,prevTip,currBase,currTip,samplePoint))continue;
                }
                else if(!DarklightHitGeometry.Contains(attack,body.position,model.Facing,samplePoint,extra,model.ContactProgress,model.ContactStartProgress))continue;
                if(IsWallBlocked(fighter,body.position,point))continue;
                Vector2 delta=point-body.position;
                for(int pulse=0;pulse<Mathf.Clamp(attack.hitPulses,1,6);pulse++)
                {
                    if(!model.RegisterPulseHit(target,pulse))continue;
                    float h=ApplyConfirmedHit(fighter,body,model,attack,game,target,enemy,point,delta,pulse,false,contacts[i],hasBladeSegment,prevBase,prevTip,currBase,currTip);
                    if(h>0){hitTargets++;hitstop=Mathf.Max(hitstop,h);}
                }
            }
            if(hitTargets>1)game?.Style?.MultiHit(hitTargets-1);
            if(hitstop>0)DarklightCombatLab.Instance.Hitstop(Mathf.Min(.11f,hitstop));
        }

        public static void ResolveArcaneBurst(DarklightFighter fighter,Rigidbody2D body,Collider2D[] contacts,
            AttackDefinition attack,Vector2 origin,Vector2 heading,float prevPhase,float currPhase,int form,int serial,
            uint releasedPulses,HashSet<(int serial,int pulse,DarklightCombatant target)> hitRegistry)
        {
            if(fighter==null||body==null||attack==null||hitRegistry==null)return;
            var model=fighter.Model;var game=DarklightCampaign.Instance;
            float extra=game?.StrikeRangeBonus??0;
            float sizeScale=DarklightArcaneBurstGeometry.Scale(attack,form);
            bool twisted=DarklightStoriesBank.UsesBraidedArcanePulse(attack);
            DarklightArcaneBurstGeometry.Sample(origin,heading,sizeScale,twisted,currPhase,out Vector2 center,out Vector2 size);
            float queryRadius=size.magnitude*.5f+extra+1f;
            int count=Physics2D.OverlapCircle(center,queryRadius,new ContactFilter2D{useTriggers=true,useLayerMask=false},contacts);
            float hitstop=0;
            int maxPulses=Mathf.Clamp(attack.hitPulses,1,6);
            for(int i=0;i<count;i++)
            {
                var target=contacts[i].GetComponentInParent<DarklightCombatant>();
                if(!AcceptTarget(fighter,game,target,out var enemy))continue;
                Vector2 point=contacts[i].ClosestPoint(origin);
                Vector2 targetPos=(Vector2)target.transform.position;
                Vector2 samplePoint=Vector2.Lerp(point,targetPos,0.35f);
                if(!DarklightArcaneBurstGeometry.SweptContains(origin,heading,sizeScale,twisted,prevPhase,currPhase,samplePoint,extra))continue;
                if(IsWallBlocked(fighter,origin,point))continue;
                Vector2 delta=point-origin;
                for(int pulse=0;pulse<maxPulses;pulse++)
                {
                    if((releasedPulses&(1u<<pulse))==0||!hitRegistry.Add((serial,pulse,target)))continue;
                    hitstop=Mathf.Max(hitstop,ApplyConfirmedHit(fighter,body,model,attack,game,target,enemy,point,delta,pulse,true,contacts[i]));
                }
            }
            if(hitstop>0)DarklightCombatLab.Instance.Hitstop(Mathf.Min(.085f,hitstop));
        }

        static bool AcceptTarget(DarklightFighter fighter,DarklightCampaign game,DarklightCombatant target,out DarklightEnemy enemy)
        {
            enemy=null;
            if(target==null||target.player||target.IsCampaignAlly||target.Health.IsDead||game?.AbyssRider?.AcceptStrikeTarget(target)==false)return false;
            enemy=target.GetComponent<DarklightEnemy>();
            return fighter.AirCombo?.AcceptTarget(enemy)!=false;
        }

        static bool IsWallBlocked(DarklightFighter fighter,Vector2 origin,Vector2 point)
        {
            Vector2 delta=point-origin;
            if(delta.sqrMagnitude<=1e-6f)return false;
            int walls=Physics2D.Raycast(origin,delta.normalized,new ContactFilter2D{useTriggers=false,useLayerMask=false},blockers,delta.magnitude);
            if(walls>=blockers.Length)return true;
            for(int b=0;b<walls;b++)if(blockers[b].collider.GetComponentInParent<DarklightCombatant>()==null&&blockers[b].collider.gameObject!=fighter.gameObject)return true;
            return false;
        }

        // Damage has already passed the gameplay geometry. When the art stops
        // short, use the nearest pair on the projected hurtbox and swept segment.
        public static Vector2 SweepContact(Rect box,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            Vector2 best=default;
            float distance=float.PositiveInfinity;
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((c-a).magnitude,(d-b).magnitude)/
                Mathf.Max(.025f,Mathf.Min(box.width,box.height)*.25f)),1,48);
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                Vector2 p=Vector2.Lerp(a,c,t),v=Vector2.Lerp(b,d,t)-p;
                float lo=0,hi=1;
                bool Clip(float x,float dx,float min,float max)
                {
                    if(Mathf.Abs(dx)<.000001f)return x>=min && x<=max;
                    float u=(min-x)/dx,w=(max-x)/dx;
                    lo=Mathf.Max(lo,Mathf.Min(u,w));hi=Mathf.Min(hi,Mathf.Max(u,w));
                    return lo<=hi;
                }
                if(Clip(p.x,v.x,box.xMin,box.xMax)&&Clip(p.y,v.y,box.yMin,box.yMax))return p+v*lo;
                for(int k=0;k<6;k++)
                {
                    Vector2 corner=new((k&1)==0?box.xMin:box.xMax,(k&2)==0?box.yMin:box.yMax);
                    float u=k<2?k:Mathf.Clamp01(Vector2.Dot(corner-p,v)/Mathf.Max(.000001f,v.sqrMagnitude));
                    Vector2 q=p+v*u,hit=new(Mathf.Clamp(q.x,box.xMin,box.xMax),Mathf.Clamp(q.y,box.yMin,box.yMax));
                    float ds=(hit-q).sqrMagnitude;
                    if(ds<distance){best=hit;distance=ds;}
                }
            }
            return best;
        }

        static float ApplyConfirmedHit(DarklightFighter fighter,Rigidbody2D body,CombatModel model,AttackDefinition attack,
            DarklightCampaign game,DarklightCombatant target,DarklightEnemy enemy,Vector2 point,Vector2 delta,int pulse,bool storiesArcane,
            Collider2D hurt,bool blade=false,Vector2 a=default,Vector2 b=default,Vector2 c=default,Vector2 d=default)
        {
            bool finalPulse=pulse==Mathf.Clamp(attack.hitPulses,1,6)-1;
            bool ultimateLokiStrike = game?.OnlyUltimateLokiForm == true && game.Form == 2 &&
                (model.Loadout.weapon == 0 || model.Loadout.weapon == DarklightRuinFistsProfile.WeaponIndex);
            bool ultimateLokiHeavy = ultimateLokiStrike && attack.kind is StrikeKind.Heavy or StrikeKind.Charged;
            float force = (finalPulse && attack.finalKnockback > 0 ? attack.finalKnockback : attack.knockback) *
                (ultimateLokiHeavy ? 1.25f : 1f);
            float baseDamage=model.Attack==attack?model.AttackDamage:attack.damage;
            float damage=baseDamage*(game?.AbyssRider?.Damage??1)*(game?.DamageMultiplier??1)*(game?.VampireDamage(attack.kind)??1);
            Vector2 dir=delta.sqrMagnitude>1e-6f?delta.normalized:model.Facing;
            var bounds=hurt.bounds;
            var art=enemy!=null?enemy.ContactRenderer:target.GetComponentInChildren<SpriteRenderer>();
            float floor=target.transform.position.y+(enemy?.AirHeight??0);
            float height=art && art.sprite?art.bounds.max.y-floor:bounds.size.y;
            height=Mathf.Max(height,bounds.extents.y);
            var box=new Rect(bounds.min.x,floor+height*.09f,bounds.size.x,height*.82f);
            var attackerArt=fighter.GetComponentInChildren<SpriteRenderer>();
            float attackerFloor=fighter.transform.position.y;
            float attackerHeight=attackerArt && attackerArt.sprite?Mathf.Max(.8f,attackerArt.bounds.max.y-attackerFloor):height;
            Vector2 origin=body.position;
            if(blade)
            {
                // The Stories combat plane halves sprite-local Y. Undo only for presentation.
                a.y+=a.y-origin.y;b.y+=b.y-origin.y;c.y+=c.y-origin.y;d.y+=d.y-origin.y;
            }
            else
            {
                Vector2 axis=storiesArcane?dir:model.Facing.normalized;
                if(axis.sqrMagnitude<.001f)axis=Vector2.right;
                float reach=attack.range+(game?.StrikeRangeBonus??0);
                // Side-facing attacks sweep across the depth plane; using an unscaled 2D
                // perpendicular drops the start of a horizontal slash below the floor.
                Vector2 sweepPerp=new Vector2(-axis.y,axis.x);
                if(Mathf.Abs(axis.x)>=Mathf.Abs(axis.y))sweepPerp*=Mathf.Sign(axis.x)*.2f;
                Vector2 Pose(float t,float radius)
                {
                    bool thrust=storiesArcane || attack.hitShape==HitShape.Thrust || attack.ruinStrike==DarklightRuinStrike.Punch;
                    float turn=thrust?0:(t-.5f)*attack.angle*Mathf.Deg2Rad;
                    float h=attack.ruinStrike switch
                    {
                        DarklightRuinStrike.Punch=>.62f,
                        DarklightRuinStrike.SideKick=>.40f+.20f*Mathf.Sin(t*Mathf.PI),
                        DarklightRuinStrike.SpinKick or DarklightRuinStrike.Cyclone=>.38f+.12f*t,
                        DarklightRuinStrike.Uppercut=>Mathf.Lerp(.30f,.86f,t),
                        DarklightRuinStrike.GroundSlam or DarklightRuinStrike.AerialSlam=>Mathf.Lerp(.82f,.14f,t),
                        _=>thrust?.56f:attack.kind==StrikeKind.Heavy?Mathf.Lerp(.78f,.32f,t):Mathf.Lerp(.60f,.46f,t)
                    };
                    Vector2 lateral=axis*Mathf.Cos(turn)+sweepPerp*Mathf.Sin(turn);
                    return new Vector2(origin.x,attackerFloor)+lateral*radius+
                        Vector2.up*(attackerHeight*h);
                }
                float start=storiesArcane?0:model.ContactStartProgress,end=storiesArcane?1:model.ContactProgress;
                a=Pose(start,0);b=Pose(start,reach);c=Pose(end,0);d=Pose(end,reach);
            }
            var contact=SweepContact(box,a,b,c,d);
            Vector2 velocity=d-b;
            var effectDir=velocity.sqrMagnitude>.00001f?velocity.normalized:dir;
            if(!target.Receive(damage,dir*force))return 0;
#if UNITY_EDITOR
            Debug.DrawLine(a,b,Color.cyan,.25f);
            Debug.DrawLine(c,d,Color.yellow,.25f);
            Debug.DrawLine(b,d,Color.white,.25f);
            for(int i=0;i<4;i++)
            {
                Vector2 Corner(int j)=>new((j&2)==0?box.xMin:box.xMax,((j+1)&2)==0?box.yMin:box.yMax);
                Debug.DrawLine(Corner(i),Corner((i+1)%4),Color.green,.25f);
            }
            Debug.DrawLine(contact-Vector2.up*.12f,contact+Vector2.up*.12f,Color.red,.25f);
#endif
            model.ConfirmHit();
            fighter.GetComponent<DarklightCharacterView>()?.ConfirmContactPose(model.Facing);
            DarklightCombatLab.Instance?.WorldCamera.GetComponent<DarklightLabCamera>()?.ConfirmContact(point);
            DarklightCombatLab.Instance?.Coach?.Record(DarklightLesson.Strike);
            float hitstop = ultimateLokiStrike
                ? (attack.kind == StrikeKind.Light ? .035f : ultimateLokiHeavy ? .095f : attack.hitstop)
                : (attack.hitPulses > 1 ? .014f : (attack.finisher || attack.kind == StrikeKind.Charged ? Mathf.Max(.075f, attack.hitstop) : attack.hitstop) + (game?.Form == 1 ? .010f : 0));
            if (!ultimateLokiStrike && attack.hitPulses<=1 && hitstop>0 && !attack.finisher)
            {
                if (attack.kind==StrikeKind.Light) hitstop=Mathf.Min(hitstop,.034f);
                if (attack.kind==StrikeKind.Heavy) hitstop=Mathf.Max(hitstop,.062f);
            }
            game?.WeaponHit(target,attack,model.AttackSerial);
            enemy?.Struck(force,attack.kind!=StrikeKind.Light);
            enemy?.TechnicalImpact(attack,game?.Form??0);
            var reaction=attack.airReaction!=DarklightAirReaction.None?attack.airReaction:attack.launch?DarklightAirReaction.Launch:enemy?.Airborne==true?DarklightAirReaction.Suspend:DarklightAirReaction.None;
            if(!finalPulse&&(reaction==DarklightAirReaction.Slam||reaction==DarklightAirReaction.Throw||reaction==DarklightAirReaction.Launch))reaction=DarklightAirReaction.Suspend;
            if(reaction!=DarklightAirReaction.Throw&&reaction!=DarklightAirReaction.Slam||finalPulse)
            {enemy?.ReactAir(attack,reaction);fighter.AirCombo?.ConfirmContact(enemy,attack);}
            game?.AbyssRider?.ConfirmRunOverHit(enemy,attack);
            if(attack.pullTarget)enemy?.PullToward(body.position,game?.Form==2?2.1f:1.6f);
            Color? contactTint=model.Loadout.weapon switch
            {
                0 when ultimateLokiStrike => new Color(.38f,.98f,.52f),
                0 => new Color(.66f,.84f,1f),
                DarklightRuinFistsProfile.WeaponIndex when ultimateLokiStrike || storiesArcane => new Color(.47f,1f,.31f),
                DarklightRuinFistsProfile.WeaponIndex => new Color(1f,.34f,.16f),
                _ => null
            };
            Vector3 impactPos = contact;
            DarklightAtmosphereController.Current?.Strike(impactPos,effectDir,attack.kind!=StrikeKind.Light,
                model.Loadout.weapon==DarklightRuinFistsProfile.WeaponIndex,model.StoriesSkin || game?.EquippedCosmetic==1,game?.Form??0);
            DarklightCombatFX.Impact(impactPos,
                attack.kind!=StrikeKind.Light, contactTint, storiesArcane
                    ? DarklightCombatFX.ImpactStyle.Normal
                    : DarklightCombatFX.StyleForForm(game?.PresentedForm ?? 0),true,false);
            if (ultimateLokiHeavy)
            {
                DarklightRemaster.ContactLight(impactPos,
                    new Color(.38f, .98f, .52f), 1.15f, 3.2f, .22f);
            }
            return hitstop;
        }
    }
}
