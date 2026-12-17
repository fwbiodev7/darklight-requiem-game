using UnityEngine;
namespace Darklight
{
    public sealed class DarklightOriginalVampireView:MonoBehaviour
    {
        DarklightOriginalVampireCatalog catalog;

        MaterialPropertyBlock bodyBlock;
        bool legacyCleaned;
        DarklightSmallTransformationAura smallAura;
        DarklightTransformationBurst burst;
        DarklightTransformationPresentation transition;
        SpriteRenderer officialBody;Sprite beforeOfficial;
        readonly DarklightDeathReversion deathReversion=new();
        public bool HasAgeHead=>false;
        public Sprite PresentedHead=>null;
        public Sprite PresentedAura=>smallAura!=null?smallAura.PresentedFrame:null;
        public void Present(SpriteRenderer body,int skin,int age,int direction,int form,float clock,bool dead,bool wholeCharacter=false,bool crouched=false,bool allowDeathTransition=true,bool storiesForm=false)
        {
            if (storiesForm)
            {
                ClearEffects();
                return;
            }
            var game=DarklightCampaign.Instance;
            Sprite approved=null;
            bool official=allowDeathTransition&&!dead&&game!=null&&game.enabled&&game.OfficialTransformationPresentation&&
                DarklightOfficialTransitionBank.TryPose(game.TransformationForm,game.TransformationProgress,out approved);
            if(official)
            {
                // This sheet already contains the floating figure, ground ring and energy.
                if(officialBody!=body){officialBody=body;beforeOfficial=body.sprite;}
                body.sprite=approved;DarklightOfficialTransitionBank.ApplyOwnership(body);
                transition?.ResetPresentation();smallAura?.Hide();burst?.Hide();
                return;
            }
            officialBody=null;beforeOfficial=null;
            if(form>0&&!dead&&DarklightOfficialTransitionBank.IsAuthored(body.sprite))
            {
                DarklightOfficialTransitionBank.ApplyOwnership(body);
                transition?.ResetPresentation();smallAura?.Hide();burst?.Hide();
                return;
            }
            int visualForm=allowDeathTransition?deathReversion.Observe(form,dead,Time.unscaledTime):dead?0:form;
            bodyBlock??=new MaterialPropertyBlock();
            if(!legacyCleaned){var legacy=body.transform.Find("IdadeOriginal");if(legacy!=null)legacy.gameObject.SetActive(false);legacyCleaned=true;}
            bool reviewedWhole=DarklightWeaponRedesignBank.IsAuthored(body.sprite)||DarklightMotorcycleRedesignBank.IsAuthored(body.sprite)||DarklightFabiusFormsBank.IsAuthored(body.sprite)||DarklightOfficialTransitionBank.IsAuthored(body.sprite);
            if(reviewedWhole)
            {
                // Reviewed whole figures own their pixels. Do not load the old
                // palette catalog (and all referenced textures) just to clear it.
                catalog=null;
                DarklightWeaponRedesignBank.ApplyAuthoredOwnership(body);
                DarklightMotorcycleRedesignBank.ApplyOwnership(body);
                DarklightFabiusFormsBank.ApplyOwnership(body);
                DarklightOfficialTransitionBank.ApplyOwnership(body);
            }
            else
            {
            catalog??=Resources.Load<DarklightOriginalVampireCatalog>("Darklight/OriginalVampireCatalog");
            var normal=body.sprite;
            body.GetPropertyBlock(bodyBlock);bodyBlock.SetFloat("_RuinFists",DarklightRuinFistsBank.IsRuin(normal)?1:0);body.SetPropertyBlock(bodyBlock);
            bool authored=DarklightTransformedBank.TryResolve(normal,visualForm,out var transformed,out var transformedMask,out int transformedOwner);
            var frame=catalog?.Find(normal);
            var completeMask=TodayCharacterBank.Mask(body.sprite)??DarklightWholeCharacterBank.Mask(body.sprite);wholeCharacter|=completeMask!=null||frame!=null;
            var mask=completeMask??(wholeCharacter?DarklightUserSpriteBank.Mask(body.sprite):frame?.mask)??Texture2D.blackTexture;
            body.GetPropertyBlock(bodyBlock);bodyBlock.SetFloat("_DarkForm",0);bodyBlock.SetFloat("_Physique",0);bodyBlock.SetFloat("_LayerOcclusion",0);bodyBlock.SetFloat("_VampireForm",wholeCharacter||frame!=null?visualForm:0);bodyBlock.SetFloat("_WholeSprite",wholeCharacter?1:0);bodyBlock.SetFloat("_AlphaClip",DarklightUserSpriteBank.Mask(body.sprite)!=null?.1f:.65f);bodyBlock.SetFloat("_EraseHead",0);bodyBlock.SetTexture("_VampireMask",mask);bodyBlock.SetFloat("_WholeFrameId",TodayCharacterBank.WholeFrameId(body.sprite));body.SetPropertyBlock(bodyBlock);
            if(authored){body.sprite=transformed;bodyBlock.SetFloat("_VampireForm",DarklightRuinFistsBank.UsesMaterialPalette(normal,visualForm)?visualForm:0);bodyBlock.SetFloat("_WholeSprite",1);bodyBlock.SetFloat("_WholeFrameId",transformedOwner);bodyBlock.SetTexture("_VampireMask",transformedMask);body.SetPropertyBlock(bodyBlock);}
            }
            if(smallAura==null){var old=body.transform.Find("AuraVampiraOriginal");if(old!=null)old.gameObject.SetActive(false);var obj=new GameObject("AuraPequenaContinua");obj.transform.SetParent(body.transform,false);smallAura=obj.AddComponent<DarklightSmallTransformationAura>();}
            if (allowDeathTransition && game?.Transforming == true) smallAura.Hide();
            else smallAura.Present(body,visualForm,clock,dead);
            if(dead && burst==null){var obj=new GameObject("TransicaoDoDespertar");obj.transform.SetParent(body.transform,false);burst=obj.AddComponent<DarklightTransformationBurst>();}
            bool deathExit=allowDeathTransition&&dead&&deathReversion.Active;
            if(allowDeathTransition&&!dead&&game?.enabled==true&&game.Transforming&&game.EnteringTransformation&&form==2&&
                DarklightFabiusFormsBank.TryTransformationPose(form,(int)game.Weapons.Equipped.id,direction,
                    Mathf.InverseLerp(.52f,1,game.TransformationProgress),out var awakening))
            {
                body.sprite=awakening;
                DarklightFabiusFormsBank.ApplyOwnership(body);
            }
            transition??=GetComponent<DarklightTransformationPresentation>()??gameObject.AddComponent<DarklightTransformationPresentation>();
            transition.Present(body,game?.TransformationProgress??1,
                allowDeathTransition&&!dead&&game?.enabled==true&&game.Transforming&&game.EnteringTransformation&&game.TransformationForm==2);
            // Normal form changes use the sprite effects only. Preserve the death reversion.
            if (deathExit) burst.Present(body, deathReversion.SourceForm, deathReversion.Progress, false, true);
            else burst?.Hide();
        }
        public void ClearEffects()
        {
            if(officialBody!=null&&DarklightOfficialTransitionBank.IsAuthored(officialBody.sprite)&&beforeOfficial!=null)
                officialBody.sprite=beforeOfficial;
            officialBody=null;beforeOfficial=null;
            transition?.ResetPresentation();
            smallAura?.Hide();burst?.Hide();
        }
        void OnDisable()=>ClearEffects();
    }
}

