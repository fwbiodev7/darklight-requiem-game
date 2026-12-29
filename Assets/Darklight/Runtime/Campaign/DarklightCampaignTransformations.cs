using UnityEngine;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        float formPresentationTime,formPresentationDuration;
        public const float TransformationEnterDuration=4.6f,TransformationExitDuration=.55f;
        public const float RupturaEnterDuration=1.25f;
        public static float TransformationEntryDuration(int form)=>form==1?RupturaEnterDuration:TransformationEnterDuration;
        public const float MinimumTransformationDuration=180f;
        public static float TransformationDuration(int mastery)=>MinimumTransformationDuration+Mathf.Max(0,mastery)*2;
        int presentationForm;bool enteringForm,formReleased,officialFormPresentation;
        public bool OfficialTransformationPresentation=>Transforming&&officialFormPresentation;
        public bool Transforming=>formPresentationTime>0;
        public float TransformationProgress=>Transforming?1-formPresentationTime/formPresentationDuration:1;
        public int TransformationForm=>presentationForm;
        public bool EnteringTransformation=>enteringForm;
        internal float StoriesRevealElapsed => formPresentationDuration - formPresentationTime;
        internal float StoriesRevealDuration => formPresentationDuration;
        // Gameplay stats use Form; presentation changes at the energy release, never by scaling the body.
        public int PresentedForm=>!Transforming?Form:enteringForm?(formReleased?Form:0):(formReleased?0:presentationForm);
        internal bool UsesStoriesFormPilot(int form) =>
            EquippedCosmetic == 1 && (Weapons?.Equipped?.id is DarklightWeaponId.Katana or DarklightWeaponId.Chain) &&
            DarklightStoriesBank.HasFormPilot(form);

        internal bool OnlyUltimateLokiForm => EquippedCosmetic == 1;

        /// <summary>
        /// All forms, including God of Timelines (SwordLight / ArcaneCast), allow the light attack chain.
        /// </summary>
        internal bool FormHasLightChain(int form, DarklightWeaponId? weapon = null) => true;

        string PresentedFormName(int form) => UsesStoriesFormPilot(form)
            ? (form == 1 ? "RUPTURA ARCANA" : CosmeticName(1, Application.systemLanguage == SystemLanguage.English))
            : DarklightPlayableScope.FormName(form);

        internal void EnforceCosmeticForm()
        {
            if (EquippedCosmetic == 2 && (Form > 0 || Transforming)) EndForm(false);
        }

        public bool TryTransformPlayer()
        {
            if(EquippedCosmetic == 2) return false;
            if(!isActiveAndEnabled||!Active||MenuDismissedThisFrame||health.IsDead||Transforming||VampireCasting||WearingHeadphones||Weapons.Swapping||lab.Player.Model.State!=CombatState.Neutral)return false;
            if(Form>0){EndForm();return true;}
            int unlocked=Progress.FormUnlocked;
            if(unlocked==0){Notice(OnlyUltimateLokiForm?CosmeticName(1, Application.systemLanguage == SystemLanguage.English) + " DESPERTA NA CAMPANHA":"RUPTURA DESPERTA NA CAMPANHA");return false;}
            if(Energy<60){Notice("TRANSFORMACAO: PRECISA 60 DE SANGUE");return false;}
            Form=OnlyUltimateLokiForm
                ? DarklightPlayableScope.FinalForm
                : (Progress.preferredForm>0?Mathf.Min(unlocked,DarklightPlayableScope.Form(Progress.preferredForm)):unlocked);
            Energy-=60;FormTime=TransformationDuration(Progress.mastery);BeginFormPresentation(Form,true);
            Notice(PresentedFormName(Form));Sound(3);
            if(Form==DarklightPlayableScope.FinalForm && (EquippedCosmetic==0 || OnlyUltimateLokiForm))
                PlayStoryFilm(OnlyUltimateLokiForm?7:4);
            return true;
        }
        void BeginFormPresentation(int form,bool entering)
        {
            presentationForm=form;enteringForm=entering;formReleased=false;
            // The wipe is the entire Stories sequence. Only Serafim uses the long awakening.
            formPresentationDuration = !entering ? TransformationExitDuration :
                UsesStoriesFormPilot(form) ? (form == 1 ? .85f : 1.35f) : TransformationEntryDuration(form);
            formPresentationTime = formPresentationDuration;
            officialFormPresentation=entering&&!UsesStoriesFormPilot(form)&&Weapons?.Equipped!=null&&(int)Weapons.Equipped.id==0&&DarklightOfficialTransitionBank.TryPose(form,0,out _);
            lab.Player.Model.SuspendInput();
        }
        void TickFormPresentation(float dt)
        {
            if(!Transforming||dt<=0)return;
            formPresentationTime=Mathf.Max(0,formPresentationTime-dt);
            if(!Transforming){ClearFormPresentation();return;}
            if(!formReleased&&TransformationProgress>=.52f)
            {
                formReleased=true;
            }
        }
        void TickFormState(float dt)
        {
            if (EquippedCosmetic == 2 && (Form > 0 || Transforming)) { EndForm(false); return; }
            // Training can revive Fabius without running the campaign game-over path.
            if(health.IsDead&&(Form>0||Transforming)){EndForm(false);return;}
            if(dt<=0)return;
            // The entry cinematic does not consume the player's three minutes of control.
            float activeDelta=Transforming&&enteringForm?Mathf.Max(0,dt-formPresentationTime):dt;
            TickFormPresentation(dt);
            if(Form>0){FormTime=Mathf.Max(0,FormTime-activeDelta);if(FormTime<=0)EndForm();}
        }
        void ClearFormPresentation()
        {
            formPresentationTime=0;formPresentationDuration=0;presentationForm=0;
            enteringForm=false;formReleased=false;officialFormPresentation=false;
            if(lab!=null&&lab.Player!=null)
                lab.Player.GetComponent<DarklightTransformationPresentation>()?.ResetPresentation();
        }
        void OnDisable()
        {
            EndForm(false);
            if(lab!=null&&lab.Player!=null)
            {
                lab.Player.Model.SuspendInput();
                lab.Player.GetComponent<DarklightOriginalVampireView>()?.ClearEffects();
            }
        }
    }
}

