using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>One combat clock, independent of rendering, UI, coroutines and global timeScale.</summary>
    public sealed class CombatModel
    {
        internal const float DodgeDuration = .23f;
        public CombatState State { get; private set; }
        public AttackDefinition Attack { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Vector2 Motion { get; private set; }
        public float Clock { get; private set; }
        public float StateTime { get; private set; }
        internal float HurtDuration => hurtDuration;
        internal Vector2 DodgeDirection => dodgeDirection;
        public int AttackSerial { get; private set; }
        public int ComboCount { get; private set; }
        public bool ActiveThisTick { get; private set; }
        public bool AttackConnected { get; private set; }
        public uint ContactPulses { get;private set; }
        public float ContactProgress { get;private set; }
        public float ContactStartProgress {get;private set;}
        public int Branch { get;private set; }
        public int FormStyle {get;set;}
        public bool StoriesSkin {get;set;}
        public bool HammerSkin => loadout?.weapon == DarklightDivineHammerProfile.WeaponIndex;
        /// <summary>
        /// A form that answers only with the heavy sweep and the weapon special. God of Timelines
        /// has no light chain; the flag is set by the owner and never changes reach or cadence.
        /// </summary>
        bool lightChainSuppressed;
        public bool LightChainSuppressed
        {
            get => lightChainSuppressed;
            set
            {
                if (lightChainSuppressed == value) return;
                lightChainSuppressed = value;
                if (!value) return;
                if (hasQueue && queued == StrikeKind.Light) ClearQueue();
                if (State == CombatState.Attack && Attack?.kind == StrikeKind.Light)
                {
                    EnterNeutral();
                    Attack = null;
                    ActiveThisTick = false;
                    ContactPulses = 0;
                }
            }
        }
        public bool Invulnerable => State == CombatState.Dodge && StateTime >= .02f && StateTime < (FormStyle==2?.21f:FormStyle==1?.18f:.19f);
        public bool PerfectParry => State == CombatState.Parry && (HammerSkin || StateTime < .14f);
        public float SkillRemaining => Mathf.Max(0, skillReady - Clock);
        public float AttackDamage => Attack == null ? 0 : Attack.damage * (Attack.kind == StrikeKind.Heavy ? 1 + ComboCount * .15f : 1);
        CombatLoadout loadout;
        public CombatLoadout Loadout=>loadout;
        int hitPulse=-1;float aerialReady,weaponSpecialReady;bool contactFinished;
        bool pendingAerial,pendingWeaponSpecial;
        public bool CanEquip=>State==CombatState.Neutral||(State==CombatState.Attack&&!ActiveThisTick&&StateTime>=Attack.startup+Attack.active+(AttackConnected?0:Attack.recovery*Attack.recoveryChainFraction));
        public float WeaponSpecialRemaining=>Mathf.Max(0,weaponSpecialReady-Clock);
        public float AerialRemaining=>Mathf.Max(0,aerialReady-Clock);
        public bool Equip(CombatLoadout next){if(!CanEquip||next?.lights==null||next.lights.Length==0)return false;loadout=next;return true;}
        readonly HashSet<object> struck = new();
        readonly HashSet<object>[] pulseTargets={new(),new(),new(),new(),new(),new()};
        float lastRecovery=-10;
        StrikeKind queued;
        bool hasQueue;
        float queueUntil, comboUntil, dodgeReady, skillReady, counterUntil;
        Vector2 dodgeDirection; float hurtDuration=.18f;
        bool pendingDodge,pendingParry,pendingSkill;
        public const float DefenseBuffer=.22f, AttackBuffer=.32f;
        float dodgeUntil,parryUntil,skillUntil,aerialUntil,specialUntil;

        public CombatModel(CombatLoadout loadout) { this.loadout = loadout; }

        public void Tick(float delta, CombatInput input, float attackSpeed = 1)
        {
            ActiveThisTick = false;ContactPulses=0;
            if (HammerSkin)
            {
                FormStyle = 0;
                attackSpeed = 1f;
                // A press starts one committed strike. Holding and recovery presses never queue a combo.
                input.heavyPressed = State == CombatState.Neutral && (input.lightPressed || input.heavyPressed);
                input.lightPressed = input.lightHeld = input.lightReleased = false;
                input.heavyHeld = false;
                input.heavyReleased = true;
                input.skillPressed = input.aerialPressed = input.weaponSpecialPressed = false;
                ClearQueue();
                pendingSkill = pendingAerial = pendingWeaponSpecial = false;
                ComboCount = 0;
            }
            if (State != CombatState.Dead)
            {
                if(input.lightPressed && !LightChainSuppressed)Queue(StrikeKind.Light,delta);
                if(input.heavyPressed && State==CombatState.Attack)Queue(StrikeKind.Heavy,delta);
                Buffer(ref pendingDodge,ref dodgeUntil,input.dodgePressed,delta);
                Buffer(ref pendingParry,ref parryUntil,input.parryPressed,delta);
                Buffer(ref pendingSkill,ref skillUntil,input.skillPressed,delta);
                Buffer(ref pendingAerial,ref aerialUntil,input.aerialPressed,delta);
                Buffer(ref pendingWeaponSpecial,ref specialUntil,input.weaponSpecialPressed,delta);
            }
            if (delta <= 0) { Motion = Vector2.zero; return; }
            // Death keeps its authored presentation clock without advancing
            // combat cooldowns, accepting inputs or moving the actor.
            if (State == CombatState.Dead) { StateTime += delta; Motion = Vector2.zero; return; }
            Clock += delta;
            Expire(ref pendingDodge,dodgeUntil);Expire(ref pendingParry,parryUntil);Expire(ref pendingSkill,skillUntil);Expire(ref pendingAerial,aerialUntil);Expire(ref pendingWeaponSpecial,specialUntil);
            if (State == CombatState.Neutral && Clock > comboUntil) ComboCount = 0;
            if (State == CombatState.Attack)
            {
                float previous = StateTime;
                // Keep the press and first contact intact. Only the cut and follow-through
                // take longer. Split a tick straddling contact so frame rate cannot shift it.
                float advance = delta * attackSpeed;
                if (Attack.kind == StrikeKind.Light)
                    advance -= .06f * Mathf.Max(0, advance - Mathf.Max(0, Attack.startup - previous));
                StateTime += advance;
                ActiveThisTick = !contactFinished && previous < Attack.startup + Attack.active && StateTime >= Attack.startup;
                if(ActiveThisTick)
                {
                    int total=Mathf.Clamp(Attack.hitPulses,1,6);
                    for(int p=0;p<total;p++)
                        if(previous<Attack.startup+Attack.active*(p+1)/total&&StateTime>=Attack.startup+Attack.active*p/total)ContactPulses|=1u<<p;
                    ContactProgress=Mathf.Clamp01((StateTime-Attack.startup)/Mathf.Max(.001f,Attack.active));
                    ContactStartProgress=Mathf.Clamp01((previous-Attack.startup)/Mathf.Max(.001f,Attack.active));
                    int pulse=Mathf.Clamp(Mathf.FloorToInt((StateTime-Attack.startup)/Mathf.Max(.001f,Attack.active)*Mathf.Clamp(Attack.hitPulses,1,6)),0,Mathf.Clamp(Attack.hitPulses,1,6)-1);
                    if(pulse!=hitPulse){struck.Clear();hitPulse=pulse;}
                }
                Motion = Vector2.ClampMagnitude(input.move, 1) * (StateTime<Attack.startup?Attack.windupMove:StateTime>=Attack.startup+Attack.active?Attack.recoveryMove:.42f);
                if(StateTime<Attack.startup*.5f)Face(input);
                if(ActiveThisTick&&Attack.lungeSpeed>0)Motion=Facing*Attack.lungeSpeed*Mathf.Lerp(1,Mathf.Max(1,Attack.endLungeMultiplier),ContactProgress*ContactProgress*ContactProgress)+Vector2.ClampMagnitude(input.move,1)*.15f;
                // Recovery cancellation only: wind-up and contact remain committed.
                float cancelAt=Attack.startup+Attack.active+Attack.recovery*Mathf.Max(0,(AttackConnected?Attack.hitCancelFraction:Attack.whiffCancelFraction)-1);
                if(FormStyle==1&&Attack.kind!=StrikeKind.Light)cancelAt+=Attack.recovery*.2f;
                if (!ActiveThisTick && StateTime >= cancelAt && pendingDodge && Clock >= dodgeReady)
                { BeginDodge(input); return; }
                if (!ActiveThisTick && StateTime >= Attack.startup + Attack.active && pendingParry) { Face(input); BeginParry(); return; }
                if(AttackConnected&&!ActiveThisTick&&StateTime>=Attack.startup+Attack.active+Attack.recovery*.12f)
                {
                    if(FormStyle>=2&&pendingSkill&&loadout.skill!=null&&Clock>=skillReady){BeginAttack(loadout.skill);skillReady=Clock+(loadout.weapon==3?Mathf.Max(3,loadout.skill.cooldown):3);return;}
                    if(pendingAerial&&loadout.aerial!=null&&Clock>=aerialReady){BeginAttack(loadout.aerial);aerialReady=Clock+Mathf.Max(.5f,loadout.aerial.cooldown);return;}
                    if(pendingWeaponSpecial&&loadout.weaponSpecial!=null&&Clock>=weaponSpecialReady){BeginAttack(loadout.weaponSpecial);weaponSpecialReady=Clock+Mathf.Max(1,loadout.weaponSpecial.cooldown);return;}
                }
                if(!ActiveThisTick && StateTime >= Attack.startup + Attack.active + Attack.recovery*Attack.recoveryChainFraction && hasQueue && Clock<=queueUntil)
                { Face(input); ConsumeQueue(); return; }
                if (StateTime >= Attack.Duration) { State = CombatState.Neutral; StateTime = 0;lastRecovery=Clock; comboUntil = Clock + .55f; }
                return;
            }
            StateTime += delta;
            if (State == CombatState.Dodge)
            { Motion = dodgeDirection * 2.8f; if (StateTime >= DodgeDuration) EnterNeutral(); return; }
            if (State == CombatState.Parry)
            {
                Motion = Vector2.zero;
                if (StateTime >= .26f)
                {
                    if (!input.parryHeld) { EnterNeutral(); return; }
                    if (pendingDodge && Clock >= dodgeReady) { BeginDodge(input); return; }
                    Face(input);
                }
                return;
            }
            if (State == CombatState.Hurt)
            { Motion = Vector2.zero; if (StateTime >= hurtDuration) EnterNeutral(); return; }
            if (State == CombatState.Charging)
            {
                Motion = Vector2.ClampMagnitude(input.move, 1) * .55f;
                if(pendingDodge && Clock>=dodgeReady){BeginDodge(input);return;}
                if (input.heavyReleased || !input.heavyHeld) BeginAttack(StateTime >= (loadout.charged?.chargeSeconds??.45f) ? loadout.charged : loadout.heavy);
                return;
            }
            Motion = Vector2.ClampMagnitude(input.move, 1);
            Face(input);
            if (pendingDodge && Clock >= dodgeReady) { BeginDodge(input); return; }
            if (pendingParry) { BeginParry(); return; }
            if (pendingSkill && loadout.skill!=null && Clock >= skillReady) { BeginAttack(loadout.skill); skillReady = Clock + (loadout.weapon==3?Mathf.Max(3,loadout.skill.cooldown):3); ClearPending();ClearQueue(); return; }
            if(pendingWeaponSpecial&&loadout.weaponSpecial!=null&&Clock>=weaponSpecialReady){BeginAttack(loadout.weaponSpecial);weaponSpecialReady=Clock+Mathf.Max(1,loadout.weaponSpecial.cooldown);ClearPending();ClearQueue();return;}
            if(pendingAerial&&loadout.aerial!=null&&Clock>=aerialReady){BeginAttack(loadout.aerial);aerialReady=Clock+Mathf.Max(.5f,loadout.aerial.cooldown);ClearPending();ClearQueue();return;}
            if (input.heavyPressed)
            {
                if (input.heavyReleased || !input.heavyHeld) { BeginAttack(loadout.heavy); ClearQueue(); return; }
                State = CombatState.Charging; StateTime = 0; ClearQueue(); return;
            }
            if (hasQueue && Clock <= queueUntil)
            {
                ConsumeQueue();
            }
            else if (Clock > queueUntil) ClearQueue();
        }

        void Face(CombatInput input) { if(input.aim.sqrMagnitude>.04f)Facing=input.aim.normalized;else if(input.move.sqrMagnitude>.01f)Facing=input.move.normalized; }
        void ConsumeQueue()
        {
            StrikeKind kind=queued;ClearQueue();
            if (kind == StrikeKind.Light && LightChainSuppressed) return;
            if(kind==StrikeKind.Heavy){Branch=2;BeginAttack(ComboCount>=2&&loadout.heavyBranch!=null?loadout.heavyBranch:loadout.heavy);}
            else if(!StoriesSkin && Clock<counterUntil && loadout.counter!=null){BeginAttack(loadout.counter);counterUntil=0;}
            else if(ComboCount>0&&Clock-lastRecovery>=.18f&&Clock-lastRecovery<.55f&&loadout.pauseBranch!=null){Branch=1;ComboCount++;BeginAttack(loadout.pauseBranch);lastRecovery=-10;}
            else {Branch=0;ComboCount=ComboCount%loadout.lights.Length+1;BeginAttack(loadout.lights[ComboCount-1]);}
        }
        void Queue(StrikeKind kind,float delta) { queued = kind; hasQueue = true; queueUntil = Clock + Mathf.Max(0,delta) + (loadout.attackBuffer>0?loadout.attackBuffer:AttackBuffer); }
        void Buffer(ref bool flag,ref float expiry,bool pressed,float delta){if(pressed){flag=true;expiry=Clock+Mathf.Max(0,delta)+(loadout.defenseBuffer>0?loadout.defenseBuffer:DefenseBuffer);}}
        void Expire(ref bool flag,float expiry){if(Clock>expiry)flag=false;}
        void BeginParry(){State=CombatState.Parry;StateTime=0;Motion=Vector2.zero;ClearQueue();ClearPending();}
        void ClearPending() { pendingDodge=pendingParry=pendingSkill=pendingAerial=pendingWeaponSpecial=false; }
        void ClearQueue() { hasQueue = false; }
        void EnterNeutral() { State = CombatState.Neutral; StateTime = 0; Motion = Vector2.zero; }
        void BeginDodge(CombatInput input)
        {
            dodgeDirection = input.move.sqrMagnitude > .01f ? input.move.normalized : Facing;
            State = CombatState.Dodge; StateTime = 0; dodgeReady = Clock + .38f; Motion = dodgeDirection * 2.8f; ClearPending();
            ActiveThisTick = false; ClearQueue();if(FormStyle==2){comboUntil=Clock+.7f;lastRecovery=Clock;}else ComboCount = 0;
        }
        void BeginAttack(AttackDefinition attack)
        {
            if (HammerSkin && attack != loadout.heavy) return;
            if (attack == null || (LightChainSuppressed && attack.kind == StrikeKind.Light)) return;
            Attack = attack; State = CombatState.Attack; StateTime = 0;contactFinished=false;
            // Starting the selected move consumes competing earlier commands.
            // Only inputs received after this startup may extend the sequence.
            ClearQueue();ClearPending();AttackSerial++; struck.Clear();foreach(var targets in pulseTargets)targets.Clear();hitPulse=-1; ActiveThisTick = false;AttackConnected=false;
        }
        // Restricted to the fourth weapon's committed follow-up transitions.
        public bool TryMountedFollowup(AttackDefinition expected,AttackDefinition next)=>TryWeaponFollowup(expected,next);
        public bool TryWeaponFollowup(AttackDefinition expected,AttackDefinition next)
        {
            if(HammerSkin||loadout.weapon!=3||State!=CombatState.Attack||Attack!=expected||expected==null||next==null||ActiveThisTick||StateTime<expected.startup+expected.active)return false;
            if(next.kind==StrikeKind.Skill){if(Clock<skillReady)return false;skillReady=Clock+Mathf.Max(3,next.cooldown);}
            ClearQueue();BeginAttack(next);Motion=Vector2.zero;return true;
        }
        public bool RegisterHit(object target){bool hit=target != null && ActiveThisTick && struck.Add(target);if(hit)AttackConnected=true;return hit;}
        public bool RegisterPulseHit(object target,int pulse)=>target!=null&&ActiveThisTick&&(ContactPulses&(1u<<pulse))!=0&&pulseTargets[pulse].Add(target);
        public void ConfirmHit()=>AttackConnected=true;
        public void TriggerAttack(AttackDefinition attack, Vector2 aim = default)
        {
            if (aim.sqrMagnitude > .04f) Facing = aim.normalized;
            BeginAttack(attack);
        }
        public bool TriggerSwitchStrike(AttackDefinition strike, Vector2 aim = default)
        {
            if (HammerSkin) return false;
            if (strike == null || (LightChainSuppressed && strike.kind == StrikeKind.Light)) return false;
            if (aim.sqrMagnitude > .04f) Facing = aim.normalized;
            BeginAttack(strike);
            Motion = Facing * 1.4f;
            return true;
        }
        // Contextual air moves obey the same committed contact and recovery windows.
        public bool TryAirFollowup(AttackDefinition next, CombatInput input)
        {
            if(HammerSkin||next==null||(LightChainSuppressed && next.kind==StrikeKind.Light)||State!=CombatState.Neutral&&
                !(State==CombatState.Attack&&AttackConnected&&!ActiveThisTick&&StateTime>=Attack.startup+Attack.active+Attack.recovery*.12f))return false;
            Face(input);ClearQueue();BeginAttack(next);Motion=Vector2.zero;return true;
        }
        public void FinishAttackContact(){if(State!=CombatState.Attack||Attack==null)return;contactFinished=true;StateTime=Mathf.Max(StateTime,Attack.startup+Attack.active);ActiveThisTick=false;ContactPulses=0;Motion=Vector2.zero;}
        public bool Defend()
        {
            if (Invulnerable) { if (!StoriesSkin && !HammerSkin && StateTime <= .14f) counterUntil = Mathf.Max(counterUntil, Clock + .65f); return true; }
            if (!PerfectParry) return false;
            if (!StoriesSkin && !HammerSkin) counterUntil = Clock + .8f;
            return true;
        }
        public bool Defend(Vector2 towardAttacker)
            => Defend(towardAttacker, false);
        public bool Defend(Vector2 towardAttacker, bool unblockable)
        {
            if (Invulnerable) return Defend();
            return !unblockable && Vector2.Angle(Facing, towardAttacker) <= 70f && Defend();
        }
        public void Hurt(bool dead = false, float duration = .18f)
        {
            hurtDuration=duration; State = dead ? CombatState.Dead : CombatState.Hurt;
            StateTime = 0; Motion = Vector2.zero; ClearQueue(); ClearPending(); ActiveThisTick = false; ComboCount = 0;
        }
        public void SuspendInput() { ClearQueue(); ClearPending(); if (State == CombatState.Charging) EnterNeutral(); }
    }
}

