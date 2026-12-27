using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    [RequireComponent(typeof(Rigidbody2D), typeof(DarklightCharacterView))]
    public sealed class DarklightFighter : MonoBehaviour
    {
        public CombatLoadout loadout;
        CombatModel _model;
        public CombatModel Model { get => _model ??= new CombatModel(loadout); private set => _model = value; }
        public DarklightAirCombo AirCombo { get; private set; }
        Rigidbody2D _body;
        Rigidbody2D body => _body != null ? _body : (_body = GetComponent<Rigidbody2D>());
        DarklightCharacterView _view;
        DarklightCharacterView view => _view != null ? _view : (_view = GetComponent<DarklightCharacterView>());
        DarklightWeaponController weapons;
        readonly Collider2D[] contacts = new Collider2D[128];
        readonly HashSet<(int serial, int pulse, DarklightCombatant target)> burstHits = new();
        int burstSerial = -1, burstForm;
        uint burstReleasedPulses, burstActivePulses;
        float burstAge = float.PositiveInfinity;
        Vector2 burstOrigin, burstHeading;
        AttackDefinition burstAttack;
        int bladeSerial = -1;
        bool hasPrevBlade;
        Vector2 prevBladeBase, prevBladeTip;
        public static float UltimateLokiSpeedMultiplier(CombatModel model)
        {
            if (model == null || !model.StoriesSkin || model.FormStyle != 2 || model.State != CombatState.Attack || model.Attack == null)
                return 1f;
            int weapon = model.Loadout.weapon;
            if (weapon != 0 && weapon != DarklightRuinFistsProfile.WeaponIndex)
                return 1f;
            return model.Attack.kind switch
            {
                StrikeKind.Light => 1.35f,
                StrikeKind.Heavy or StrikeKind.Charged => .80f,
                _ => 1f
            };
        }

        void Awake() { _model = new CombatModel(loadout); _body = GetComponent<Rigidbody2D>(); _view = GetComponent<DarklightCharacterView>();weapons=GetComponent<DarklightWeaponController>();gameObject.AddComponent<DarklightCombatDebug>(); var col=GetComponent<Collider2D>(); if(col!=null&&col.sharedMaterial==null) col.sharedMaterial=DarklightNavigation.Frictionless; }
        int preparedSet = -1;
        Coroutine preparing;
        void PrepareEquippedAttacks(DarklightCampaign game)
        {
            int form = game?.Form ?? 0;
            int weapon = Model.Loadout.weapon;
            int key = game?.OnlyUltimateLokiForm == true ? form*4+weapon : -1;
            if (preparedSet == key) return;
            if (preparing != null) StopCoroutine(preparing);
            preparedSet = key;
            preparing = key < 0 ? null : StartCoroutine(DarklightStoriesBank.PrepareAttacks(
                form, weapon, DarklightCharacterView.DirectionIndex(Model.Facing)));
        }

        // The portal advances only the pose clock. Combat and inputs stay paused.
        CombatModel portalPose;
        internal void PresentPortalStep(Vector2 heading, Vector2 velocity, float elapsed)
        {
            portalPose ??= new CombatModel(Model.Loadout);
            portalPose.FormStyle = Model.FormStyle;
            portalPose.StoriesSkin = Model.StoriesSkin;
            portalPose.Tick(Mathf.Max(0f, elapsed), new CombatInput { move = heading, aim = heading });
            view.Present(portalPose, velocity, Mathf.Max(0f, elapsed));
        }
        internal void FinishPortalStep() => portalPose = null;
        void OnDisable() => portalPose = null;

        void Update()
        {
            var lab = DarklightCombatLab.Instance;
            if (lab == null || !lab.Ready || portalPose != null) return;
            float delta = lab.CombatDelta;
            var game = DarklightCampaign.Instance;
            var input = !lab.Paused && game?.MenuDismissedThisFrame!=true ? lab.Input.Read(body.position, lab.WorldCamera, lab.Viewport) : default;
            if(game?.AbyssRider?.Active==true&&!lab.Paused&&game.MenuDismissedThisFrame!=true)input=lab.Input.ReadAbyss(input,game.AbyssRider);
            if (lab.Input.GameplayCommandThisFrame || input.move.sqrMagnitude > .01f || input.lightHeld || input.heavyHeld || lab.Paused || game?.MenuDismissedThisFrame == true)
                view.InterruptIdle();
            bool mapPointer=game?.Atlas?.CapturesPointer==true;
            if(mapPointer){input.lightPressed=input.lightHeld=input.lightReleased=input.heavyPressed=input.heavyHeld=input.weaponSpecialPressed=false;}
            if(game?.InteractionClickConsumed==true){input.lightPressed=false;if(game.AbyssRider?.Active==true)input.weaponSpecialPressed=false;}
            if(game != null && game.WearingHeadphones) { input.lightHeld=false;input.lightPressed=input.heavyPressed=input.skillPressed=input.aerialPressed=input.weaponSpecialPressed=false; }
            if(game?.VampireCasting==true){input.lightHeld=false;input.lightPressed=input.heavyPressed=input.heavyHeld=input.skillPressed=input.aerialPressed=input.weaponSpecialPressed=input.parryPressed=input.dodgePressed=false;input.move*=.25f;}
            if(game?.Transforming==true)input=default;
            weapons?.BeforeTick(delta,!mapPointer&&!lab.Paused&&game?.WearingHeadphones!=true&&game?.VampireCasting!=true&&game?.Transforming!=true);
            if(lab.Paused){delta=0;input=default;}
            Model.FormStyle = Model.HammerSkin ? 0 : game?.Form ?? 0;
            Model.StoriesSkin = game?.OnlyUltimateLokiForm == true;
            if (lab.Player == this && Model.Loadout != null) PrepareEquippedAttacks(game);
            Model.LightChainSuppressed = !Model.HammerSkin && game != null && !game.FormHasLightChain(game.Form);
            if (Model.LightChainSuppressed)
                input.lightPressed = input.lightHeld = input.lightReleased = false;
            AirCombo??=GetComponent<DarklightAirCombo>()??gameObject.AddComponent<DarklightAirCombo>();
            if (Model.HammerSkin) AirCombo.ResetMotion();
            else AirCombo.BeforeCombat(delta,ref input);
            if (!Model.HammerSkin) game?.AbyssRider?.BeforeCombat(delta,ref input);
            float baseSpeed = game?.AbyssRider?.AttackClockSpeed(game.AttackSpeed) ?? game?.AttackSpeed ?? 1f;
            float styleSpeed = 1f + (game?.Style?.SpeedBonus ?? 0f);
            Model.Tick(delta, input, Model.HammerSkin ? 1f : baseSpeed * styleSpeed * UltimateLokiSpeedMultiplier(Model));
            if(delta>0)game?.AbyssRider?.AfterCombat();
            if(delta>0)weapons?.AfterTick();
            if (delta > 0 && Model.ActiveThisTick){if (!Model.HammerSkin) game?.WeaponSwing(Model.Attack,Model.AttackSerial);ResolveStrike(game);}
            TickStoriesArcaneBurst(delta, game);
            // Animate the motion accepted by physics, including wall sliding,
            // rather than walking in place against an obstacle from input alone.
            view.Present(Model, body.linearVelocity, delta);
            if (game == null && input.move.sqrMagnitude < .01f && lab.Input.Action("Interact").WasPressedThisFrame()) lab.ResetEncounter();
        }
        public void ResetModel()
        {
            Model = new CombatModel(loadout);
            body.linearVelocity = Vector2.zero;
            AirCombo?.ResetMotion();
            GetComponent<DarklightAbyssRider>()?.ResetMotion();
            burstSerial = -1; burstAge = float.PositiveInfinity; burstAttack = null; burstHits.Clear();
            burstReleasedPulses = burstActivePulses = 0;
            bladeSerial = -1; hasPrevBlade = false;
        }
        void FixedUpdate()
        {
            DarklightNavigation.ResolvePenetration(body);
            float moveScale = Model.State == CombatState.Neutral
                ? (DarklightCampaign.Instance?.WalkMovementSpeed ?? 1f)
                : (DarklightCampaign.Instance?.MovementSpeed ?? 1f);
            var requested=DarklightCombatLab.Instance?.CombatDelta > 0 && DarklightCampaign.Instance?.Transforming!=true ? Model.Motion * DarklightMovementConfig.CanonicalWalkSpeed * moveScale : Vector2.zero;
            var rider=DarklightCampaign.Instance?.AbyssRider;
            body.linearVelocity=rider?.Dashing==true&&Model.ActiveThisTick?rider.DashVelocity(body,requested,Time.fixedDeltaTime):DarklightNavigation.SlidingVelocity(body,requested,Time.fixedDeltaTime);
        }
        void ResolveStrike(DarklightCampaign game)
        {
            if (game?.EquippedCosmetic == 1 && Model.Loadout?.weapon == DarklightRuinFistsProfile.WeaponIndex && Model.Attack != null)
            {
                if (burstSerial != Model.AttackSerial)
                {
                    burstHits.Clear();
                    burstSerial = Model.AttackSerial;
                    burstReleasedPulses = 0;
                }

                // ContactPulses contains every window crossed by this tick. Only newly opened
                // windows release a burst, even if the combat model remains active next tick.
                uint newPulses = Model.ContactPulses & ~burstReleasedPulses;
                if (newPulses == 0) return;
                burstReleasedPulses |= newPulses;
                burstActivePulses = newPulses;
                burstAttack = Model.Attack;
                burstHeading = Model.Facing.sqrMagnitude > .01f ? Model.Facing.normalized : Vector2.down;
                burstOrigin = body.position + DarklightArcaneBurstGeometry.PalmFloorOffset(burstHeading);
                burstForm = game.PresentedForm;
                burstAge = 0;
                return;
            }
            if (bladeSerial != Model.AttackSerial) { bladeSerial = Model.AttackSerial; hasPrevBlade = false; }
            if (game?.EquippedCosmetic == 1 && Model.Loadout?.weapon == 0 &&
                DarklightStoriesBank.TryGetActiveBladeSegment(game.PresentedForm, DarklightCharacterView.DirectionIndex(Model.Facing), Model, out Vector2 baseLocal, out Vector2 tipLocal))
            {
                Vector2 currBase = body.position + baseLocal;
                Vector2 currTip = body.position + tipLocal;
                if (!hasPrevBlade) { prevBladeBase = currBase; prevBladeTip = currTip; hasPrevBlade = true; }
                DarklightStrikeResolver.Resolve(this, body, contacts, true, prevBladeBase, prevBladeTip, currBase, currTip);
                prevBladeBase = currBase; prevBladeTip = currTip;
                return;
            }
            DarklightStrikeResolver.Resolve(this, body, contacts);
        }

        void TickStoriesArcaneBurst(float delta, DarklightCampaign game)
        {
            if (delta <= 0 || burstAttack == null || burstAge >= DarklightArcaneBurstGeometry.Lifetime) return;
            if (game?.EquippedCosmetic != 1 || Model.Loadout?.weapon != DarklightRuinFistsProfile.WeaponIndex)
            {
                burstAttack = null; burstAge = float.PositiveInfinity; return;
            }
            float nextAge = Mathf.Min(DarklightArcaneBurstGeometry.Lifetime, burstAge + delta);
            DarklightStrikeResolver.ResolveArcaneBurst(this, body, contacts, burstAttack, burstOrigin, burstHeading,
                burstAge / DarklightArcaneBurstGeometry.Lifetime, nextAge / DarklightArcaneBurstGeometry.Lifetime,
                burstForm, burstSerial, burstActivePulses, burstHits);
            burstAge = nextAge;
        }
    }
}
