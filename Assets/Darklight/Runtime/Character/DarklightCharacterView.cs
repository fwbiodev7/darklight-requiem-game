using UnityEngine;
namespace Darklight
{
    public sealed class DarklightCharacterView:MonoBehaviour
    {
        public const float WorldVisualScale=1.325f;
        static Vector3 RenderScale=>Vector3.one*WorldVisualScale;
        public Sprite[] idle,walk,slash,actions,motion;
        Sprite[] baseIdle,baseWalk,baseSlash,baseActions,baseMotion;
        DarklightThunderEffects thunderEffects;
        bool rock,previewing;int previewForm;WeaponDefinition previewWeapon;
        SpriteRenderer display;CharacterAppearanceSystem appearance;DarklightOriginalVampireView originalForms;
        int trailSerial=-1;float nextTrail,airHeight;
        public int ConfirmedContactPresentations{get;private set;}
        public void ConfirmContactPose(Vector2 facing)
        {
            ConfirmedContactPresentations++;
            // Contact effects may react, but the whole figure stays on the
            // gameplay root. A hit must not push only the rendered character.
        }
        DarklightCombatTrail combatTrail;DarklightAbyssLocomotion abyssLocomotion;
        readonly DarklightLivingPresentation living=new();
        HealthSystem livingHealth;
        public bool UsesUserWholeSprite{get;private set;}
        public bool UsesWholeCharacterSprite{get;private set;}
        public bool UsesWeaponRedesignSprite{get;private set;}
        public bool UsesPoseFallback{get;private set;}
        public bool UsesMotorcyclePoseFallback{get;private set;}
        CombatModel pendingParticleModel;int pendingParticleWeapon, pendingParticleForm;
        Vector2? pendingBladeTip;
        readonly DarklightDeathReversion storiesDeath = new();
        DarklightAscensionParticles accents;
        readonly DarklightStoriesReveal storiesReveal = new();
        public static Bounds FallbackBodyBounds=>new Bounds(Vector3.up*1.315f,new Vector3(1.5f,2.63f,0));
        // Effects use normal frontal katana idle for this skin, independently
        // of the displayed attack, direction, weapon or transformation.
        public Bounds ReferenceBodyBounds
        {
            get
            {
                var neutral=rock?TodayCharacterBank.StablePose(1,0,0,0):DarklightWeaponRedesignBank.CurrentIdle(0,0);
                return neutral!=null&&neutral.bounds.size.y>0?neutral.bounds:FallbackBodyBounds;
            }
        }
        // Kept for existing diagnostics, with no age selection behind these aliases.
        public bool UsesCompleteAgeSprite=>UsesWholeCharacterSprite;
        public bool UsesAgePoseFallback=>UsesPoseFallback;
        void Awake(){display=GetComponentInChildren<SpriteRenderer>();appearance=GetComponent<CharacterAppearanceSystem>();}
        public void SetSkin(int index,Sprite[] skinIdle,Sprite[] skinMotion,Sprite[] skinActions,Sprite[] skinSlash)
        {
            baseIdle??=idle;baseWalk??=walk;baseSlash??=slash;baseActions??=actions;baseMotion??=motion;
            rock=index==1;idle=rock?skinIdle:baseIdle;motion=rock?skinMotion:baseMotion;actions=rock?skinActions:baseActions;slash=rock?skinSlash:baseSlash;walk=rock?null:baseWalk;
            if(display!=null){display.sprite=index==0?DarklightWeaponRedesignBank.CurrentIdle(0,0):TodayCharacterBank.StablePose(index,0,0,0)??(idle?.Length>0?idle[0]:display.sprite);display.transform.localScale=RenderScale;}
        }
        public void PresentPreview(CombatModel model,Vector2 movement,int skin,int ignoredAge,int form,WeaponDefinition weapon)
        {
            var source=DarklightCombatLab.Instance?.Player?.GetComponent<DarklightCharacterView>();
            if(baseIdle==null&&source!=null){idle=source.baseIdle??source.idle;walk=source.baseWalk??source.walk;slash=source.baseSlash??source.slash;actions=source.baseActions??source.actions;motion=source.baseMotion??source.motion;}
            var game=DarklightCampaign.Instance;SetSkin(skin,game?.rockIdle,game?.rockMotion,game?.rockActions,game?.rockSlash);
            if(game?.Appearance!=null)
            {
                appearance??=GetComponent<CharacterAppearanceSystem>()??gameObject.AddComponent<CharacterAppearanceSystem>();appearance.profile=game.Appearance.profile;
            }
            previewing=true;previewForm=form;previewWeapon=weapon;
            try { Present(model,movement); }
            finally { previewing=false; }
        }
        public static int DirectionIndex(Vector2 direction)=>Mathf.RoundToInt(Mathf.Atan2(-direction.x,-direction.y)*Mathf.Rad2Deg/45f+8f)%8;
        public static Vector3 SnapRenderPosition(Vector3 position)
        {
            var camera=DarklightCombatLab.Instance?.WorldCamera;
            float grid=camera==null||camera.orthographicSize<=0?48f:
                (camera.targetTexture!=null?camera.targetTexture.height:camera.pixelHeight>0?camera.pixelHeight:720f)/(camera.orthographicSize*2f);
            return new Vector3(Mathf.Round(position.x*grid)/grid,Mathf.Round(position.y*grid)/grid,position.z);
        }
        void OnDisable() => thunderEffects?.Clear();

        void LateUpdate()
        {
            if(display==null)return;
            if(display.transform!=transform)
            {
            display.transform.position=SnapRenderPosition(transform.position+Vector3.up*airHeight);
            }
            if(pendingParticleModel!=null)
            {
                if (temporalPresentation)
                    combatTrail.Present(display,pendingParticleWeapon,pendingParticleModel,pendingParticleForm,true,
                        pendingBladeTip.HasValue?display.transform.TransformPoint(pendingBladeTip.Value):(Vector3?)null);
                else DarklightActionParticles.Observe(this,pendingParticleModel,display,pendingParticleWeapon);
                pendingParticleModel=null;
            }
        }
        bool temporalPresentation;
        MaterialPropertyBlock idleBlock;
        bool animatedMantle;
        DarklightIdleMotion idleMotion;
        // A shared breathing cycle drives the rib cage. Hair follows the shoulders,
        // the cloth hem responds a little later. No movement on the root or the feet.
        // x = lateral shift, y = knee drop, z = torso angle in radians, w = direction.
        static Vector4 UnarmedReaction(CombatModel model, float deathTime)
        {
            float side = model.Facing.x < -.1f ? -1 : 1;
            if (model.State == CombatState.Dodge)
            {
                float t = Mathf.Clamp01(model.StateTime / CombatModel.DodgeDuration);
                float push = Mathf.Sin(t * Mathf.PI);
                return new Vector4(model.DodgeDirection.x * .23f * push, .18f * push, 0, side);
            }
            if (model.State == CombatState.Hurt)
            {
                float t = model.StateTime / Mathf.Max(.001f, model.HurtDuration);
                float recoil = t < .2f ? .5f + 2.5f * t : 1 - Mathf.SmoothStep(0, 1, (t-.2f)/.8f);
                return new Vector4(-model.Facing.x * recoil * .15f, .13f * recoil, -.095f * recoil, side);
            }
            if (model.State == CombatState.Dead)
            {
                float elapsed = Mathf.Max(model.StateTime, deathTime);
                float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .40f, elapsed));
                float tip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .64f, elapsed));
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, .78f, elapsed));
                return new Vector4(-side * .11f * drop, .47f * drop + .05f * settle, 1.36f * tip, side);
            }
            return Vector4.zero;
        }

        void PresentMantle(bool active, int direction, float clock, Vector4 response)
        {
            bool deform = active || response != Vector4.zero;
            if (!deform && !animatedMantle) return;
            animatedMantle = deform;
            idleBlock ??= new MaterialPropertyBlock();
            display.GetPropertyBlock(idleBlock);
            Vector4 motion = Vector4.zero;
            idleBlock.SetVector("_UnarmedResponse", response);
            if (deform)
            {
                var sprite = display.sprite;
                float phase = Mathf.Repeat(clock, 3f) * (Mathf.PI * 2 / 3f);
                var tex = sprite.texture;
                var origin = sprite.rect.position + sprite.pivot;
                idleBlock.SetVector("_MantleOrigin", new Vector4(origin.x / tex.width, origin.y / tex.height,
                    tex.width / sprite.pixelsPerUnit, tex.height / sprite.pixelsPerUnit));
                float back = direction == 4 ? 0 : direction >= 5 ? -1 : 1;
                if (active)
                {
                    float wind = DarklightIdleMotion.Weather;
                    motion = new Vector4(.014f * (1 - Mathf.Cos(phase)), .010f * Mathf.Sin(phase - .45f),
                        (.043f + .006f * wind) * Mathf.Sin(phase - .95f) +
                        .01f * Mathf.Sin(phase * 2 - .65f), back);
                }
            }
            idleBlock.SetVector("_MantleMotion", motion);
            display.SetPropertyBlock(idleBlock);
        }
        Vector2 storiesPreviousPosition;
        float storiesStride, storiesMotionGrace;
        float thunderStopUntil, thunderLastClock;
        bool thunderWalking;
        // Winter reads the same authored gait that was selected for the renderer.
        // -1 is a passing pose; unknown banks retain the winter distance fallback.
        bool winterGaitKnown;
        int winterFoot = -1;
        internal bool TryGetWinterFootContact(out int foot)
        { foot = winterFoot; return winterGaitKnown; }
        bool hadWalkIntent;
        int storiesWalkDirection;
        // Lady advances five poses per 1.4 world units. Keep that
        // distance per pose for the eight authored poses in Stories.
        const float StoriesStrideLength = 2.24f;

        void TrackStoriesWalk(CombatModel model, Vector2 movement, float delta, ref int direction)
        {
            Vector2 position = transform.position;
            Vector2 displacement = position - storiesPreviousPosition;
            storiesPreviousPosition = position;
            // Freeze the presented gait under pause, including its heading and grace.
            // Still sample the root so repositioning while paused cannot add a stride.
            if (delta <= 0)
            {
                if (hadWalkIntent) direction = storiesWalkDirection;
                return;
            }
            Vector2 intent = model.Motion;
            if (model.State == CombatState.Neutral && intent.sqrMagnitude > .01f)
            {
                // Follow accepted wall sliding; reject stale velocity from the old heading.
                var heading = movement.sqrMagnitude > .01f &&
                    Vector2.Dot(movement.normalized, intent.normalized) > .5f ? movement : intent;
                direction = storiesWalkDirection = DirectionIndex(heading);
            }

            // Input intent changes on Update, before physics supplies the next
            // velocity. Keep the stride phase tied to actual travel, but let the
            // accepted heading select the pose on this presentation frame.
            if (model.State != CombatState.Neutral ||
                intent.sqrMagnitude <= .01f)
            {
                storiesStride = storiesMotionGrace = 0;
                hadWalkIntent = false;
                return;
            }

            // Show the start pose on the input frame even before FixedUpdate.
            // A blocked actor settles instead of cycling in place. Never count
            // a teleport or the last step under the old heading as a new stride.
            if (storiesMotionGrace <= 0 && !hadWalkIntent) storiesMotionGrace = .055f;
            hadWalkIntent = true;
            if (displacement.sqrMagnitude > .000001f && displacement.sqrMagnitude < 1f &&
                Vector2.Dot(displacement,intent) > 0 && movement.sqrMagnitude > .01f)
            {
                storiesStride = Mathf.Repeat(storiesStride + displacement.magnitude, StoriesStrideLength);
                storiesMotionGrace = .12f;
            }
            else
                storiesMotionGrace = Mathf.Max(0, storiesMotionGrace - delta);

        }
        public void PresentTemporalContact(Vector2 normal, Vector2? contact)
        {
            if (!temporalPresentation || combatTrail==null || display==null) return;
            Vector2 point=contact??((Vector2)display.transform.position+normal*.78f);
            combatTrail.QueueTemporalParry(point+Vector2.up*.9f,normal);
        }



        public void InterruptIdle() => living.InterruptIdle();
        public void Present(CombatModel model,Vector2 movement,float? presentationDelta=null)
        {
            if(display==null)return;
            int direction=DirectionIndex(model.Facing),skin=rock?1:0;
            var game=DarklightCampaign.Instance;var equipped=previewing?previewWeapon:game?.Weapons?.Equipped;int weapon=equipped==null?0:(int)equipped.id;
            bool ruinFists=weapon==2&&DarklightRuinFistsBank.Ready;
            airHeight=0;
            if(!previewing&&game?.AbyssRider?.Active==true)airHeight+=game.AbyssRider.JumpHeight+game.AbyssRider.RunOverLift;
            if(!previewing&&GetComponent<DarklightFighter>()?.AirCombo is {Active:true} air)airHeight=air.Height;
            UsesMotorcyclePoseFallback=false;
            bool riding=!previewing&&game?.AbyssRider?.Active==true;
            bool currentOnly=skin==0&&(weapon==0||weapon==2||weapon==3);
            bool riderFallback=true;
            var selected=riding?DarklightMotorcycleRedesignBank.ResolveRequiem(game.AbyssRider,model,game.PresentedForm,out riderFallback,movement):
                weapon==3&&currentOnly?DarklightMotorcycleRedesignBank.DualSawsPose(direction,model)??DarklightMotorcycleRedesignBank.Riding(0,direction,0):currentOnly?null:TodayCharacterBank.Resolve(skin,0,weapon,direction,model,movement);
            if(riding)UsesMotorcyclePoseFallback=riderFallback;
            if(!previewing)
            {
                livingHealth??=GetComponent<HealthSystem>();
                living.Observe(model.Clock,model.State,movement,livingHealth!=null?livingHealth.HealthPercent:1,game?.Form??0,
                    game?.PresentationThreat??false,game?.Transforming==true);
                if (!riding) direction = living.IdleLookDirection(direction);
                if(!currentOnly&&model.State==CombatState.Neutral && game?.Transforming!=true && game?.AbyssRider?.Active!=true)
                    selected=TodayCharacterBank.LivingPose(skin,weapon,direction,living)??selected;
            }
            bool locomotionSelected=false;
            if(!previewing&&skin==1&&game?.AbyssRider?.Active==true)
            {
                abyssLocomotion??=GetComponent<DarklightAbyssLocomotion>()??gameObject.AddComponent<DarklightAbyssLocomotion>();
                var gait=abyssLocomotion.Present(model,movement,game.PresentedForm);
                if(gait!=null){selected=gait;locomotionSelected=true;}
            }
            UsesPoseFallback=false;UsesUserWholeSprite=false;
            if(selected==null&&!currentOnly){selected=TodayCharacterBank.StablePose(skin,0,weapon,direction);UsesPoseFallback=selected!=null;}
            if(selected==null&&!currentOnly){selected=DarklightUserSpriteBank.Resolve(skin,0,weapon,model,movement);UsesUserWholeSprite=selected!=null;}
            int activeForm = previewing ? previewForm : game?.PresentedForm ?? 0;
            int fallbackDirection = direction;
            pendingBladeTip=null;
            bool thunder=!previewing && !riding && game?.EquippedCosmetic==2 && DarklightCombatLab.Instance?.Player?.transform==transform;
            int thunderPose=0;
            Sprite stories=null;
            bool useStories = !previewing && !riding && skin == 0 && (weapon == 0 || weapon == 2) &&
                game?.EquippedCosmetic == 1 && DarklightCombatLab.Instance?.Player?.gameObject == gameObject;
            bool storiesTransition = useStories && game.Transforming && game.UsesStoriesFormPilot(game.TransformationForm);
            bool storiesBase = useStories && activeForm == 0 && (!game.Transforming || storiesTransition);
            bool dead = model.State == CombatState.Dead;
            storiesDeath.Observe(useStories ? activeForm : 0, useStories && dead, Time.unscaledTime);
            int storiesForm = dead ? storiesDeath.SourceForm : activeForm;
            bool formPilot = useStories && weapon == 0 && DarklightStoriesBank.HasFormPilot(storiesForm);
            bool arcanePresentation = useStories && weapon == DarklightRuinFistsProfile.WeaponIndex &&
                (!game.Transforming || storiesTransition);
            if (thunder || storiesBase || formPilot || arcanePresentation) TrackStoriesWalk(model, movement, presentationDelta ?? DarklightCombatLab.Instance?.CombatDelta ?? 0, ref direction);
            bool storiesActionTick = model.State != CombatState.Neutral || model.ActiveThisTick;
            bool formMotion = formPilot && !storiesActionTick &&
                DarklightStoriesBank.TryFormLocomotion(activeForm, direction, storiesMotionGrace > 0,
                    storiesStride / StoriesStrideLength, out stories);
            bool formAction = formPilot && storiesActionTick &&
                DarklightStoriesBank.TryResolveFormAction(storiesForm, direction, model, out stories, out pendingBladeTip,
                    storiesDeath.Progress * DarklightDeathReversion.Duration);
            bool arcaneMotion = arcanePresentation && !storiesActionTick &&
                DarklightStoriesBank.TryArcaneLocomotion(activeForm, direction, storiesMotionGrace > 0,
                    storiesStride / StoriesStrideLength, out stories, out pendingBladeTip);
            bool arcaneAction = arcanePresentation && storiesActionTick &&
                DarklightStoriesBank.TryResolveArcaneAttack(direction, model, out stories, out pendingBladeTip, storiesForm,
                    storiesDeath.Progress * DarklightDeathReversion.Duration);
            bool arcaneSafeHold = arcanePresentation && !arcaneMotion && !arcaneAction &&
                DarklightStoriesBank.TryArcaneIdle(direction, out stories, storiesForm);
            bool special = formMotion || formAction || arcaneMotion || arcaneAction || arcaneSafeHold ||
                (storiesBase && weapon == 0 &&
                  DarklightStoriesBank.TryResolve(direction, model, storiesMotionGrace > 0,
                    storiesStride / StoriesStrideLength, out stories, out pendingBladeTip));
            bool storiesEffects = useStories && (special || weapon == 2 || storiesTransition);
            if(special)
            {
                selected=stories;
                UsesWeaponRedesignSprite=true;
                UsesPoseFallback=UsesUserWholeSprite=false;
            }
            else
            {
                // These banks can synchronously load whole sheets. Only ask them
                // for poses when the equipped Stories bank has no pose to render.
                bool useGroundArt = !riding || game?.AbyssRider?.MountedPresentation != true;
                Sprite redesigned = null;
                UsesWeaponRedesignSprite = useGroundArt && DarklightWeaponRedesignBank.TryResolve(skin, weapon, activeForm,
                    fallbackDirection, model, movement, selected, out redesigned, previewing ? null : living.Clip,
                    previewing ? -1 : living.Clip == "Idle" ? living.BreathClock : living.ClipTime);
                if (UsesWeaponRedesignSprite)
                {
                    selected = redesigned;
                    UsesPoseFallback = UsesUserWholeSprite = false;
                }
                if (skin == 0 && activeForm > 0 && useGroundArt &&
                    DarklightFabiusFormsBank.TryResolveFormPose(activeForm, weapon, fallbackDirection, model, movement, out var formSprite))
                {
                    selected = formSprite;
                    UsesWeaponRedesignSprite = UsesPoseFallback = UsesUserWholeSprite = false;
                }
            }
            if(thunder)
            {
                bool walking=storiesMotionGrace>0;
                if(model.Clock<thunderLastClock || model.State!=CombatState.Neutral || walking)
                    thunderStopUntil=0;
                else if(thunderWalking) thunderStopUntil=model.Clock+.065f;
                thunderWalking=walking;
                thunderLastClock=model.Clock;
                selected=DarklightThunderBank.Resolve(direction,model,walking,storiesStride/StoriesStrideLength,
                    model.Clock<thunderStopUntil,out thunderPose);
                UsesWeaponRedesignSprite=UsesPoseFallback=UsesUserWholeSprite=false;
            }
            winterGaitKnown = !previewing && !riding && (thunder || special) &&
                model.State == CombatState.Neutral && storiesMotionGrace > 0;
            int winterFrame = Mathf.Clamp((int)(storiesStride / StoriesStrideLength * 8), 0, 7);
            winterFoot = !winterGaitKnown ? -1 : thunder ?
                (thunderPose == 1 ? 0 : thunderPose == 3 ? 1 : -1) :
                (winterFrame == 0 ? 0 : winterFrame == 4 ? 1 : -1);
            if(!previewing)temporalPresentation=storiesEffects;
            if(selected!=null||currentOnly)display.sprite=selected;
            display.transform.localScale=RenderScale;display.flipX=!thunder&&!UsesWeaponRedesignSprite&&!DarklightMotorcycleRedesignBank.IsAuthored(selected)&&(locomotionSelected?abyssLocomotion.Mirror:!previewing&&game?.AbyssRider?.Active==true?DarklightAbyssSpriteBank.Mirror(model):UsesUserWholeSprite&&model.Facing.x<-.1f);
            display.transform.localRotation=model.State==CombatState.Dead&&(UsesPoseFallback||UsesUserWholeSprite)?Quaternion.Euler(0,0,-75):Quaternion.Euler(0,0,!previewing&&game?.AbyssRider?.MountedPresentation==true?game.AbyssRider.LeanAngle+game.AbyssRider.RunOverPitch:0);
            UsesWholeCharacterSprite=selected!=null&&!UsesUserWholeSprite;
            bool authored=thunder||special||DarklightWeaponRedesignBank.IsAuthored(display.sprite)||DarklightMotorcycleRedesignBank.IsAuthored(display.sprite)||DarklightFabiusFormsBank.IsAuthored(display.sprite);
            display.color=authored?Color.white:model.State==CombatState.Hurt?new Color(1,.4f,.4f):model.State==CombatState.Parry?new Color(.7f,.8f,1):Color.white;
            display.sortingOrder=DarklightSorting.OrderForY(transform.position.y);appearance?.Present(display,direction,skin,game?.Form??0,model);
            originalForms??=GetComponent<DarklightOriginalVampireView>()??gameObject.AddComponent<DarklightOriginalVampireView>();
            originalForms.Present(display,skin,0,direction,previewing?previewForm:game?.PresentedForm??0,model.Clock,model.State==CombatState.Dead,UsesUserWholeSprite||UsesWholeCharacterSprite,model.State==CombatState.Dodge,!previewing,formMotion || formAction || storiesTransition || (storiesForm > 0 && (arcaneMotion || arcaneAction || arcaneSafeHold)));
            DarklightCanonicalComplexion.Apply(display,model.State!=CombatState.Dead);
            if(model.State!=CombatState.Dead)DarklightAbyssSpriteBank.ApplyWholeOwnership(display);
            if(!previewing){pendingParticleModel=thunder?null:model;pendingParticleWeapon=weapon;pendingParticleForm=activeForm;}
            DarklightWeaponRedesignBank.ApplyAuthoredOwnership(display,special);
            DarklightMotorcycleRedesignBank.ApplyOwnership(display);
            DarklightFabiusFormsBank.ApplyOwnership(display);
            DarklightOfficialTransitionBank.ApplyOwnership(display);
            if (storiesTransition && !dead)
            {
                int sourceForm = game.EnteringTransformation ? 0 : game.TransformationForm;
                int targetForm = game.EnteringTransformation ? game.TransformationForm : 0;
                storiesReveal.Present(display, sourceForm, targetForm, direction,
                    game.StoriesRevealElapsed, game.StoriesRevealDuration, arcane: weapon == DarklightRuinFistsProfile.WeaponIndex);
            }
            else storiesReveal.Hide();
            if (!previewing && !dead && game != null && game.Transforming && !game.ReducedFlashes &&
                DarklightCombatLab.Instance?.Player?.transform == transform)
            {
                if (accents == null)
                {
                    var layer = new GameObject("Transformation accents");
                    layer.transform.SetParent(display.transform, false);
                    accents = layer.AddComponent<DarklightAscensionParticles>();
                }
                accents.PresentAccents(display, game.TransformationForm, storiesTransition,
                    game.EnteringTransformation, game.TransformationProgress, game.StoriesRevealDuration);
            }
            else accents?.Hide();
            if(combatTrail==null){var obj=new GameObject("RastrosDeCombate");obj.transform.SetParent(transform,false);combatTrail=obj.AddComponent<DarklightCombatTrail>();}
            bool resting = !previewing && !riding && !storiesActionTick && !storiesTransition &&
                game?.Transforming != true && model.Motion.sqrMagnitude < .01f && movement.sqrMagnitude < .01f;
            bool mantleIdle = (formMotion || arcaneMotion) && storiesForm == 2 && resting &&
                storiesMotionGrace <= 0 && display.sprite != null;
            idleMotion.Present(display, resting && !mantleIdle, DarklightCombatLab.Instance?.CombatDelta ?? 0,
                activeForm switch
                {
                    1 => DarklightIdleMotion.Profile.Rupture,
                    2 => DarklightIdleMotion.Profile.Serafim,
                    _ => DarklightIdleMotion.Profile.Fighter
                });
            PresentMantle(mantleIdle, direction, model.Clock,
                storiesBase && special && weapon == 0 && !storiesTransition ? DarklightStoriesBank.CutStance(direction,model) :
                arcaneAction && !storiesTransition ? UnarmedReaction(model, storiesDeath.Progress * DarklightDeathReversion.Duration) : Vector4.zero);
            if(combatTrail.gameObject.activeSelf==thunder)combatTrail.gameObject.SetActive(!thunder);
            if(thunder)
            {
                thunderEffects??=new DarklightThunderEffects();
                thunderEffects.Present(display,model,direction,thunderPose);
                return;
            }
            thunderWalking=false;thunderStopUntil=0;
            thunderEffects?.Clear();
            combatTrail.Reveal = storiesReveal;
            if(!storiesEffects)combatTrail.Present(display,weapon,model,previewing?previewForm:game?.PresentedForm??0);
            if(model.ActiveThisTick&&trailSerial!=model.AttackSerial)
            {
                trailSerial=model.AttackSerial;
                DarklightCombatFX.Echo(display,.10f);
                if(!storiesEffects)DarklightCombatParticlesV2.TryEmitAttack(weapon,display.transform.position+(Vector3)model.Facing*.45f,model.Facing);
            }
            if(!storiesEffects&&model.State==CombatState.Dodge&&model.Clock>=nextTrail){nextTrail=model.Clock+.05f;DarklightCombatFX.Echo(display,.12f);}
        }
    }
}
