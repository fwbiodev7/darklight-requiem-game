using System;
using UnityEngine;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        public Sprite[] rockIdle,rockMotion,rockActions,rockSlash,rockFormFrames;
        public Sprite[] CurrentFormFrames=>SelectedSkin==1?rockFormFrames:formFrames;
        public int SelectedSkin {get;private set;}
        int cosmeticSkin;
        public int EquippedCosmetic => cosmeticSkin;
        public bool TryEquipCosmetic(int index)
        {
            if (!CosmeticAvailable(index)) return false;
            if (cosmeticSkin==index) return true;
            try { DarklightProgress.SaveCosmetic(index); }
            catch (System.IO.IOException) { Notice(SkinText("Não foi possível salvar a skin.","Unable to save the skin.")); return false; }
            catch (UnauthorizedAccessException) { Notice(SkinText("Não foi possível salvar a skin.","Unable to save the skin.")); return false; }
            cosmeticSkin=index;
            if(cosmeticSkin==1)
            {
                if(Progress!=null&&Progress.preferredForm==1)Progress.preferredForm=DarklightPlayableScope.FinalForm;
                if(Form==1){Form=DarklightPlayableScope.FinalForm;if(Transforming)BeginFormPresentation(Form,true);}
            }
            Weapons?.RefreshCosmeticCombat();
            RefreshLadyBody();
            return true;
        }

        internal static bool CosmeticAvailable(int index) => index == 0 ||
            index == 1 && DarklightStoriesBank.Ready || index == 2 && DarklightThunderBank.Ready;

        void LoadEquippedCosmetic()
        {
            int saved=DarklightProgress.ReadCosmetic();
            cosmeticSkin=CosmeticAvailable(saved)?saved:0;
            RefreshLadyBody();
        }

        /// <summary>Authored body the archer ally wears. Cosmetic: it never changes her combat numbers.</summary>
        public int LadySkin { get; private set; }

        public bool TryEquipLadySkin(int index)
        {
            if (index < 0 || index >= DarklightLadySkins.Count) return false;
            // An unfinished body is not offered: refuse before touching the stored preference.
            if (!DarklightLadySkins.Ready(index)) return false;
            DarklightLadySkins.Persist(index);
            if (DarklightLadySkins.ReadPreference() != index) return false;
            RefreshLadyBody();
            return true;
        }

        void RefreshLadyBody()
        {
            int next = DarklightLadySkins.ForCosmetic(cosmeticSkin, DarklightLadySkins.ReadPreference());
            if (LadySkin == next) return;
            LadySkin = next;
            if (ladyAlly != null)
                ladyAlly.GetComponent<DarklightCampaignAlly>()?.ChangeLadyBody(next, LadyMasterSprite());
        }
        public void SelectSkin(int index,bool persist=true)
        {
            if(index<0||index>1)throw new ArgumentOutOfRangeException(nameof(index));
            // Rock arrays remain serialized for legacy preservation. Active saves/preferences migrate to Réquiem.
            index=0;
            if(requiemPreviewIdle==null&&SelectedSkin==0)requiemPreviewIdle=lab.Player.GetComponent<DarklightCharacterView>().idle;
            SelectedSkin=index;Weapons?.EnforceSkin();
            lab.Player.GetComponent<DarklightCharacterView>().SetSkin(index,rockIdle,rockMotion,rockActions,rockSlash);
            if(persist&&!DarklightAutomation.Silent){PlayerPrefs.SetInt("Darklight.Skin",index);PlayerPrefs.Save();}
        }
    }
}
