using UnityEngine;

namespace Darklight
{
    /// <summary>Presentation of existing laboratory data; introduces no new combat systems.</summary>
    public sealed class DarklightPixelHUD : MonoBehaviour
    {
        public DarklightCombatLab lab;
        public Canvas canvas;
        public Font pixelFont;
        public UnityEngine.UI.RawImage worldImage;
        public UnityEngine.UI.CanvasScaler scaler;
        public UnityEngine.UI.Image healthFill,skillFill;
        public UnityEngine.UI.Text healthText,skillText,lightKey,parryKey,dodgeKey,help,death;
        public RectTransform[] targetFrames;
        public UnityEngine.UI.Image[] targetFills;
        public UnityEngine.UI.Text[] targetTexts;

        int shownLife=-1,shownMaxLife=-1,shownSkillTenths=-1;
        float lastScale=-1f;
        int lastBindingRevision;
        bool lastPad,lastSuppressed,lastHasCampaign,keysInitialized;
        int[] shownTargetHp;
        Texture lastWorldTex;
        void OnEnable()
        {
            if(Application.isMobilePlatform)DarklightTouchOverlay.Install(this);
            if(death!=null && death.gameObject.activeSelf)death.gameObject.SetActive(false);
        }
        void LateUpdate()
        {
            if (lab == null || !lab.Ready || lab.Player.Model == null) return;
            float scale=lab.Viewport.width/640f;
            float snapped=Mathf.Round(scale);
            if(Mathf.Abs(scale-snapped)<.02f)scale=snapped;
            if(!Mathf.Approximately(scale,lastScale))
            {
                lastScale=scale;
                // Font atlases retain their text sampling filter; only world sprites use Point.
                scaler.scaleFactor=scale;canvas.scaleFactor=scale;
            }
            DarklightVideo0662.ConfigureWorldImage(worldImage);
            var curWorldTex=lab.WorldCamera.targetTexture;
            if(curWorldTex!=lastWorldTex){lastWorldTex=curWorldTex;worldImage.texture=curWorldTex;}
            var health=lab.Player.GetComponent<HealthSystem>();
            healthFill.fillAmount=Mathf.Clamp01(health.CurrentHealth/health.MaxHealth);
            int life=Mathf.CeilToInt(health.CurrentHealth),maxLife=Mathf.CeilToInt(health.MaxHealth);
            if(life!=shownLife||maxLife!=shownMaxLife)
            {
                shownLife=life;shownMaxLife=maxLife;
                healthText.text=life+" / "+maxLife;
            }
            float remaining=lab.Player.Model.SkillRemaining;
            skillFill.fillAmount=1-Mathf.Clamp01(remaining/3f);
            skillFill.color=remaining>0 ? new Color(.35f,.22f,.29f) : new Color(.7f,.07f,.18f);
            int skillTenths=remaining>0 ? Mathf.CeilToInt(remaining*10f) : 0;
            if(skillTenths!=shownSkillTenths)
            {
                shownSkillTenths=skillTenths;
                skillText.text=skillTenths>0 ? (skillTenths*0.1f).ToString("0.0")+" s" : "PRONTA";
            }
            bool pad=lab.Input.UsingGamepad;
            bool suppressed=lab.Player.Model.LightChainSuppressed;
            bool hasCampaign=DarklightCampaign.Instance!=null;
            if(!keysInitialized||lastBindingRevision!=lab.Input.BindingRevision||pad!=lastPad||suppressed!=lastSuppressed||hasCampaign!=lastHasCampaign)
            {
                lastBindingRevision=lab.Input.BindingRevision;
                keysInitialized=true;lastPad=pad;lastSuppressed=suppressed;lastHasCampaign=hasCampaign;
                lightKey.text=suppressed?"":(pad?"X":"M1");parryKey.text=pad?"LB":"Q";dodgeKey.text=pad?"B":"ESPACO";
                help.text=hasCampaign ? (pad?"X: CORTE  LB: PARRY  B: ESQUIVA  START: MENU":"M1: CORTE  Q: PARRY  ESPACO: ESQUIVA  ESC: MENU") : pad?"LS: MOVER  A: REINICIAR  START: PAUSA":"WASD: MOVER  E: REINICIAR  ESC: PAUSA";
                if (hasCampaign && suppressed)
                    help.text = lab.Input.BindingLabel("Heavy") + ": PESADO  " + lab.Input.BindingLabel("WeaponSpecial") + ": ESPECIAL  " +
                        lab.Input.BindingLabel("Parry") + ": PARRY  " + lab.Input.BindingLabel("Dodge") + ": ESQUIVA";
                death.text="O VEU TE ALCANCOU\n"+(pad?"A":"E")+": RECOMECAR";
            }
            bool showDeath=health.IsDead && !hasCampaign;
            if(death.gameObject.activeSelf!=showDeath)death.gameObject.SetActive(showDeath);
            if(shownTargetHp==null||shownTargetHp.Length!=targetFrames.Length)
            {
                shownTargetHp=new int[targetFrames.Length];
                for(int i=0;i<shownTargetHp.Length;i++)shownTargetHp[i]=-999;
            }
            for(int i=0;i<targetFrames.Length;i++)
            {
                var target=lab.Targets[i];if(target==null) { if(targetFrames[i].gameObject.activeSelf)targetFrames[i].gameObject.SetActive(false);continue; }
                Vector3 point=lab.WorldCamera.WorldToScreenPoint(target.transform.position+Vector3.up*1.9f);point.x*=640f/lab.WorldCamera.pixelWidth;point.y*=360f/lab.WorldCamera.pixelHeight;
                bool visible=point.z>0 && point.x>=32 && point.x<=608 && point.y>=38 && point.y<=320;
                if(targetFrames[i].gameObject.activeSelf!=visible)targetFrames[i].gameObject.SetActive(visible);
                if(!visible)continue;
                targetFrames[i].anchoredPosition=new Vector2(Mathf.Round(point.x)-32,-Mathf.Round(360-point.y));
                targetFills[i].fillAmount=Mathf.Clamp01(target.Health.CurrentHealth/150f);
                int thp=target.Health.IsDead?-1:Mathf.CeilToInt(target.Health.CurrentHealth);
                if(thp!=shownTargetHp[i])
                {
                    shownTargetHp[i]=thp;
                    targetTexts[i].text=thp<0?"VAZIO":thp+"/150";
                }
            }
        }
    }
}
