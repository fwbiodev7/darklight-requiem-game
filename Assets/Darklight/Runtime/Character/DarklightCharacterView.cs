using UnityEngine;
namespace Darklight
{
    public sealed class DarklightCharacterView:MonoBehaviour
    {
        public const float WorldVisualScale=1.325f;
        static Vector3 RenderScale=>Vector3.one*WorldVisualScale;
        public Sprite[] idle,walk,slash,actions,motion;
        Sprite[] baseIdle,baseWalk,baseSlash,baseActions,baseMotion;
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
        Vector2 storiesPreviousPosition;
        float storiesStride, storiesMotionGrace;
        // Lady advances five poses per 1.4 world units. Keep that
        // distance per pose for the eight authored poses in Stories.
        const float StoriesStrideLength = 2.24f;

        void TrackStoriesWalk(CombatModel model, Vector2 movement, ref int direction)
        {
            Vector2 position = transform.position;
            Vector2 displacement = position - storiesPreviousPosition;
            storiesPreviousPosition = position;
            Vector2 intent = model.Motion;
            if (model.State == CombatState.Neutral && intent.sqrMagnitude > .01f)
            {
                direction = DirectionIndex(intent);
            }

            // Input intent changes on Update, before physics supplies the next
            // velocity. Keep the stride phase tied to actual travel, but let the
            // accepted heading select the pose on this presentation frame.
            if (!temporalPresentation || model.State != CombatState.Neutral ||
                intent.sqrMagnitude <= .01f || movement.sqrMagnitude <= .01f)
            {
                storiesStride = storiesMotionGrace = 0;
                return;
            }

            if (displacement.sqrMagnitude > .000001f)
            {
                storiesStride = Mathf.Repeat(storiesStride + displacement.magnitude, StoriesStrideLength);
                storiesMotionGrace = .12f;
            }
            else
                storiesMotionGrace = Mathf.Max(0, storiesMotionGrace - Time.deltaTime);

        }
        public void PresentTemporalContact(Vector2 normal, Vector2? contact)
        {
            if (!temporalPresentation || combatTrail==null || display==null) return;
            Vector2 point=contact??((Vector2)display.transform.position+normal*.78f);
            combatTrail.QueueTemporalParry(point+Vector2.up*.9f,normal);
        }



        public void InterruptIdle() => living.InterruptIdle();
        public void Present(CombatModel model,Vector2 movement)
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
            Sprite redesigned=null;
            UsesWeaponRedesignSprite=(!riding||game?.AbyssRider?.MountedPresentation!=true)&&DarklightWeaponRedesignBank.TryResolve(skin,weapon,previewing?previewForm:game?.PresentedForm??0,
                direction,model,movement,selected,out redesigned,previewing?null:living.Clip,
                previewing?-1:living.Clip=="Idle"?living.BreathClock:living.ClipTime);
            if(UsesWeaponRedesignSprite){selected=redesigned;UsesPoseFallback=UsesUserWholeSprite=false;}
            // Resolve reviewed form art last, retaining the existing directional
            // pose when this form has no authored clip. Mounted art owns riding.
            if(skin == 0 && activeForm > 0 && (!riding || game?.AbyssRider?.MountedPresentation != true) && DarklightFabiusFormsBank.TryResolveFormPose(activeForm, weapon, direction, model, movement, out var formSprite))
            {
                selected = formSprite;
                UsesWeaponRedesignSprite = UsesPoseFallback = UsesUserWholeSprite = false;
            }
            pendingBladeTip=null;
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
            if (storiesBase || formPilot || arcanePresentation) TrackStoriesWalk(model, movement, ref direction);
            bool formMotion = formPilot && model.State == CombatState.Neutral &&
                DarklightStoriesBank.TryFormLocomotion(activeForm, direction, storiesMotionGrace > 0,
                    storiesStride / StoriesStrideLength, out stories);
            bool formAction = formPilot && model.State != CombatState.Neutral &&
                DarklightStoriesBank.TryResolveFormAction(storiesForm, direction, model, out stories, out pendingBladeTip,
                    storiesDeath.Progress * DarklightDeathReversion.Duration);
            bool arcaneMotion = arcanePresentation && model.State == CombatState.Neutral &&
                DarklightStoriesBank.TryArcaneLocomotion(activeForm, direction, storiesMotionGrace > 0,
                    storiesStride / StoriesStrideLength, out stories, out pendingBladeTip);
            bool arcaneAction = arcanePresentation && model.State != CombatState.Neutral &&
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
            }
            if(!previewing)temporalPresentation=storiesEffects;
            if(selected!=null||currentOnly)display.sprite=selected;
            display.transform.localScale=RenderScale;display.flipX=!UsesWeaponRedesignSprite&&!DarklightMotorcycleRedesignBank.IsAuthored(selected)&&(locomotionSelected?abyssLocomotion.Mirror:!previewing&&game?.AbyssRider?.Active==true?DarklightAbyssSpriteBank.Mirror(model):UsesUserWholeSprite&&model.Facing.x<-.1f);
            display.transform.localRotation=model.State==CombatState.Dead&&(UsesPoseFallback||UsesUserWholeSprite)?Quaternion.Euler(0,0,-75):Quaternion.Euler(0,0,!previewing&&game?.AbyssRider?.MountedPresentation==true?game.AbyssRider.LeanAngle+game.AbyssRider.RunOverPitch:0);
            UsesWholeCharacterSprite=selected!=null&&!UsesUserWholeSprite;
            bool authored=special||DarklightWeaponRedesignBank.IsAuthored(display.sprite)||DarklightMotorcycleRedesignBank.IsAuthored(display.sprite)||DarklightFabiusFormsBank.IsAuthored(display.sprite);
            display.color=authored?Color.white:model.State==CombatState.Hurt?new Color(1,.4f,.4f):model.State==CombatState.Parry?new Color(.7f,.8f,1):Color.white;
            display.sortingOrder=DarklightSorting.OrderForY(transform.position.y);appearance?.Present(display,direction,skin,game?.Form??0,model);
            originalForms??=GetComponent<DarklightOriginalVampireView>()??gameObject.AddComponent<DarklightOriginalVampireView>();
            originalForms.Present(display,skin,0,direction,previewing?previewForm:game?.PresentedForm??0,model.Clock,model.State==CombatState.Dead,UsesUserWholeSprite||UsesWholeCharacterSprite,model.State==CombatState.Dodge,!previewing,formMotion || formAction || storiesTransition || (storiesForm > 0 && (arcaneMotion || arcaneAction || arcaneSafeHold)));
            DarklightCanonicalComplexion.Apply(display,model.State!=CombatState.Dead);
            if(model.State!=CombatState.Dead)DarklightAbyssSpriteBank.ApplyWholeOwnership(display);
            if(!previewing){pendingParticleModel=model;pendingParticleWeapon=weapon;pendingParticleForm=activeForm;}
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
            combatTrail.Reveal = storiesReveal;
            if(!storiesEffects)combatTrail.Present(display,weapon,model,previewing?previewForm:game?.PresentedForm??0);
            if(model.State==CombatState.Attack&&model.ActiveThisTick&&trailSerial!=model.AttackSerial)
            {
                trailSerial=model.AttackSerial;
                DarklightCombatFX.Echo(display,.10f);
                if(!storiesEffects)DarklightCombatParticlesV2.TryEmitAttack(weapon,display.transform.position+(Vector3)model.Facing*.45f,model.Facing);
            }
            if(!storiesEffects&&model.State==CombatState.Dodge&&model.Clock>=nextTrail){nextTrail=model.Clock+.05f;DarklightCombatFX.Echo(display,.12f);}
        }
    }
}
