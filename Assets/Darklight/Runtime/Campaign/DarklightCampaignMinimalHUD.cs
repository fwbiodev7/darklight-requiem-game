using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        UnityEngine.UI.Image hudPortrait;
        UnityEngine.UI.Image hudBloodFill;
        UnityEngine.UI.Text hudLadyHint;
        UnityEngine.UI.Text hudResources;
        UnityEngine.UI.Text hudSkillName,hudAttackName,hudSkillKey,hudPauseKey,hudAttackKey,hudDodgeKey,hudParryKey,hudCycleKey,hudPotionKey,hudPotionCount,hudWeaponHint;
        readonly Sprite[] hudPortraits=new Sprite[2];
        int hudPortraitSkin=-1;
        void HUDPlace(Transform item,float x,float y,float w,float h,int size=0)
        {
            if(item is not RectTransform r)return;r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
            if(size>0&&r.TryGetComponent<UnityEngine.UI.Text>(out var text))text.fontSize=size;
        }
        UnityEngine.UI.Image healthEcho,healthShine,energyShine,bloodShine;
        DarklightHUDDiamond portraitTrim;
        float lastLife=-1,echoLife,lifePulse,shownBlood=-1,shownEnergy=-1;
        const int GaugeWidth=108;
        static readonly Color Bronze=new(.72f,.55f,.32f);
        UnityEngine.UI.Image PixelLine(Transform parent,string name,int x,int y,int width,int height,Color tint)
        {
            var line=ImageAt(parent,name,x,y,width,height,null);
            line.color=tint;
            return line;
        }
        static void MeterWidth(UnityEngine.UI.Image image,float ratio,int height)
        {
            image.rectTransform.sizeDelta=new Vector2(Mathf.Round(GaugeWidth*Mathf.Clamp01(ratio)),height);
        }
        static float GaugeStep(float shown,float amount)
        {
            float target=Mathf.Clamp01(amount/100f);
            return shown<0?target:Mathf.MoveTowards(shown,target,Time.unscaledDeltaTime*5);
        }
        void TickGauges()
        {
            float hp=health.HealthPercent;
            if(lastLife<0||!Active)echoLife=hp;
            else if(hp!=lastLife)lifePulse=hp>lastLife?.28f:-.28f;
            lastLife=hp;
            lifePulse=Mathf.MoveTowards(lifePulse,0,Time.unscaledDeltaTime);
            echoLife=Mathf.MoveTowards(Mathf.Max(hp,echoLife),hp,Time.unscaledDeltaTime*.72f);
            MeterWidth(healthEcho,echoLife,7);
            MeterWidth(lab.PixelHUD.healthFill,hp,7);
            MeterWidth(healthShine,hp,1);
            var lifeColor=hp<=.25f?new Color(.96f,.14f,.1f):new Color(.77f,.055f,.17f);
            lab.PixelHUD.healthFill.color=Color.Lerp(lifeColor,lifePulse>0?new Color(.48f,.96f,.61f):new Color(1,.53f,.35f),
                ReducedFlashes?0:Mathf.Abs(lifePulse)*2.5f);
            shownEnergy=GaugeStep(shownEnergy,Resonance.Energy);
            shownBlood=GaugeStep(shownBlood,Blood.Amount);
            MeterWidth(energyFill,shownEnergy,4);
            MeterWidth(energyShine,shownEnergy,1);
            MeterWidth(hudBloodFill,shownBlood,4);
            MeterWidth(bloodShine,shownBlood,1);
            Color accent=EquippedCosmetic==1?new Color(.12f,.84f,.52f):
                Form==2?new Color(1,.31f,.18f):Form==1?new Color(.94f,.19f,.4f):new Color(.72f,.41f,1);
            hudBloodFill.color=Blood.Amount>=60?accent:Color.Lerp(Color.black,accent,.72f);
            portraitTrim.color=Form>0||Transforming?accent:new Color(.43f,.07f,.12f);
        }
        void CreateMinimalHUD()
        {
            var life=uiRoot.Find("VidaMoldura") as RectTransform;
            HUDPlace(life,30,10,140,40);
            DarklightHUDTheme.Frame(life);
            HUDPlace(uiRoot.Find("Nome"),55,13,57,9,6);
            var name=uiRoot.Find("Nome").GetComponent<UnityEngine.UI.Text>();
            name.text="FABIUS";
            name.color=new Color(1,.85f,.61f);
            HUDPlace(lab.PixelHUD.healthText.transform,110,13,52,9,5);
            lab.PixelHUD.healthText.alignment=TextAnchor.MiddleRight;
            var back=PixelLine(life,"FundoVida",25,13,GaugeWidth,7,new Color(.21f,.045f,.09f));
            healthEcho=PixelLine(back.transform,"Impacto",0,0,0,7,new Color(.95f,.63f,.32f));
            var fill=lab.PixelHUD.healthFill;
            fill.type=UnityEngine.UI.Image.Type.Simple;
            HUDPlace(fill.transform,55,23,GaugeWidth,7);
            healthShine=PixelLine(fill.transform,"Fio",0,0,GaugeWidth,1,new Color(1,.62f,.44f,.72f));
            PixelLine(life,"FundoEnergia",25,22,GaugeWidth,4,new Color(.045f,.13f,.18f));
            HUDPlace(energyFill.transform,55,32,GaugeWidth,4);
            energyFill.color=new Color(.055f,.59f,.78f);
            energyShine=PixelLine(energyFill.transform,"Fio",0,0,GaugeWidth,1,new Color(.4f,.92f,1));
            var bloodBack=PixelLine(life,"FundoSangue",25,28,GaugeWidth,4,new Color(.17f,.095f,.24f));
            hudBloodFill=ImageAt(bloodBack.transform,"SangueTransformacao",0,0,GaugeWidth,4,null);
            bloodShine=PixelLine(hudBloodFill.transform,"Fio",0,0,GaugeWidth,1,new Color(1,1,1,.4f));
            PixelLine(bloodBack.transform,"LimiarTransformacao",65,-1,1,6,new Color(1,.84f,.46f));
            PixelLine(life,"Filete",25,35,106,1,new Color(.36f,.26f,.19f));
            for(int i=0;i<3;i++)
            {
                var gem=RectAt(life,"Cravo",134,15+i*6,3,3).gameObject.AddComponent<DarklightHUDDiamond>();
                gem.color=Bronze;gem.raycastTarget=false;
            }
            HUDPlace(statusText.transform,16,56,162,9,5);
            energyText.gameObject.SetActive(false);
            hudResources=TextAt(uiRoot,"RecursosHUD",16,67,162,9,5);
            hudLadyHint=TextAt(uiRoot,"ApoioLady",16,78,162,9,5);
            var border=RectAt(uiRoot,"RetratoHUD",8,8,46,46).gameObject.AddComponent<DarklightHUDDiamond>();
            border.color=Bronze;border.raycastTarget=false;
            portraitTrim=RectAt(border.transform,"Sangue",1,1,44,44).gameObject.AddComponent<DarklightHUDDiamond>();
            portraitTrim.raycastTarget=false;
            var mask=RectAt(portraitTrim.transform,"Recorte",1,1,42,42).gameObject.AddComponent<DarklightHUDDiamond>();
            mask.color=new Color(.035f,.025f,.06f);mask.raycastTarget=false;
            mask.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=true;
            hudPortrait=ImageAt(mask.transform,"Fábio",0,0,42,42,null);hudPortrait.material=null;
            hudPortrait.gameObject.AddComponent<DarklightPortraitFocus>();
            for(int i=0;i<2;i++)
            {
                string path="Darklight/HUD/Portrait"+i;hudPortraits[i]=Resources.Load<Sprite>(path);
                if(hudPortraits[i]==null){var frames=Resources.LoadAll<Sprite>(path);if(frames.Length>0)hudPortraits[i]=frames[0];}
            }
            HUDPlace(uiRoot.Find("HabilidadeMoldura"),8,94,124,34);DarklightHUDTheme.Frame(uiRoot.Find("HabilidadeMoldura") as RectTransform);
            ImageAt(uiRoot,"EmblemaOnda",9,92,34,38,Resources.Load<Sprite>("Darklight/HUD/Wave")).preserveAspect=true;
            HUDPlace(uiRoot.Find("HabilidadeNome"),44,97,83,9,5);hudSkillName=uiRoot.Find("HabilidadeNome").GetComponent<UnityEngine.UI.Text>();hudSkillName.text="ONDA DO VÉU";
            var waveBack=ImageAt(uiRoot,"FundoOnda",44,109,62,10,null);waveBack.color=new Color(.14f,.02f,.035f);waveBack.transform.SetSiblingIndex(uiRoot.Find("HabilidadeMoldura").GetSiblingIndex()+1);
            HUDPlace(lab.PixelHUD.skillFill.transform,45,110,60,8);HUDPlace(lab.PixelHUD.skillText.transform,45,110,60,9,5);lab.PixelHUD.skillText.alignment=TextAnchor.MiddleCenter;
            hudSkillKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaOnda",111,107,18,18);
            var weaponCard=RectAt(uiRoot,"ArmaHUD",8,310,114,42);DarklightHUDTheme.Frame(weaponCard);
            HUDPlace(weaponIcon.transform,13,315,22,23);HUDPlace(weaponText.transform,40,316,78,10,5);
            weaponIcon.transform.SetAsLastSibling();weaponText.transform.SetAsLastSibling();
            hudWeaponHint=TextAt(uiRoot,"ArmaDescricao",40,327,76,9,5);hudWeaponHint.horizontalOverflow=UnityEngine.HorizontalWrapMode.Wrap;hudWeaponHint.verticalOverflow=UnityEngine.VerticalWrapMode.Truncate;
            hudCycleKey=TextAt(uiRoot,"TrocaArma",13,342,104,7,3);
            hudAttackKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaAtaque",129,309,26,13);hudAttackName=TextAt(uiRoot,"RotuloAtaque",160,311,57,10,5);hudAttackName.text="Corte";
            hudParryKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaParry",129,324,26,13);TextAt(uiRoot,"RotuloParry",160,326,57,10,5).text="Parry";
            hudDodgeKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaEsquiva",129,339,26,13);TextAt(uiRoot,"RotuloEsquiva",160,341,57,10,5).text="Esquiva";
            hudPotionKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaElixir",226,323,21,16);
            hudPotionCount=TextAt(uiRoot,"ElixiresHUD",252,327,56,10,5);
            var pause=RectAt(uiRoot,"MenuHUD",566,337,66,15);DarklightHUDTheme.Frame(pause);hudPauseKey=DarklightHUDTheme.Key(pause,font,"Tecla",2,1,29,13);TextAt(pause,"Texto",35,4,27,9,4).text="Menu";
            // Current destination is displayed in the atlas card, with its real tracking data.
            objectiveText.gameObject.SetActive(false);chapterText.gameObject.SetActive(false);
            HUDPlace(messageText.transform,203,282,232,21,5);messageText.horizontalOverflow=HorizontalWrapMode.Wrap;
            HUDPlace(powerFrame.transform,456,236,176,44);HUDPlace(powerText.transform,35,6,135,30,5);powerText.lineSpacing=1.7f;
            HUDPlace(powerFill.transform,35,37,134,2);DarklightHUDTheme.Frame(powerFrame.rectTransform);
            lab.PixelHUD.help.gameObject.SetActive(false);CreateStyleHUD();
        }
        void TickMinimalHUD()
        {
            TickStyleHUD();
            if(hudPortrait==null)return;
            var portraitSprite=FabiusPortraitSprite();
            if(portraitSprite!=null&&hudPortrait.sprite!=portraitSprite)hudPortrait.sprite=portraitSprite;
            TickGauges();
            bool critical=health.HealthPercent<=.25f&&!health.IsDead;
            hudResources.text=critical?"VIDA BAIXA":Resonance.Energy<100||Training?"ENERGIA "+Mathf.FloorToInt(Mathf.Max(0,Resonance.Energy))+"%":"";
            hudResources.color=critical?new Color(1,.53f,.44f):new Color(.55f,.9f,1);
            hudLadyHint.gameObject.SetActive(CanCallLady);
            if(hudLadyHint.gameObject.activeSelf)
            {
                hudLadyHint.rectTransform.anchoredPosition=new Vector2(16,string.IsNullOrEmpty(hudResources.text)?-67:-78);
                hudLadyHint.text=lab.Input.BindingLabel("LadyAssist")+(ladyFollowing?"  DISPENSAR LADY":"  CHAMAR LADY");
            }
            statusText.resizeTextForBestFit=true;statusText.resizeTextMinSize=4;statusText.resizeTextMaxSize=5;
            statusText.text="NV "+Progress.level+" | XP "+Progress.xp+"/"+Progress.NeededXP+" | R "+Progress.potions;
            bool abyss=AbyssRider?.Active==true;hudSkillName.text=abyss?"ESMAGAMENTO":"ONDA DO VÉU";hudAttackName.text=abyss?"Serras":"Corte";
            hudSkillKey.text=lab.Input.BindingLabel("Skill");hudAttackKey.text=lab.Input.BindingLabel(AbyssRider?.Active==true?"AbyssSaw":"Light");hudParryKey.text=lab.Input.BindingLabel("Parry");
            var dodge=lab.Input.BindingLabel("Dodge");hudDodgeKey.text=dodge=="SPACE"||dodge=="ESPAÇO"?"ESP":dodge;
            hudPauseKey.text=lab.Input.BindingLabel("Pause");hudPotionKey.text=lab.Input.BindingLabel("Potion");hudPotionCount.text="ELIXIR "+Progress.potions;
            hudCycleKey.text=lab.Input.BindingLabel("WeaponNext")+": TROCAR ARMA";
            if (Weapons?.Equipped != null)
            {
                var weapon = Weapons.Equipped.id;
                bool arcane = EquippedCosmetic == 1 && weapon == DarklightWeaponId.Chain && DarklightRuinFistsBank.Ready;
                weaponText.text = arcane ? "PUNHOS ARCANOS" :
                    weapon == DarklightWeaponId.AbyssRider ? "CAVALEIRO" : Weapons.Equipped.displayName.ToUpperInvariant();
                hudWeaponHint.text = weapon switch
                {
                    DarklightWeaponId.Daggers => "Golpes rápidos",
                    DarklightWeaponId.Chain => arcane ? "Rajada arcana" : DarklightRuinFistsBank.Ready ? "Socos e chutes" : "Longo alcance",
                    DarklightWeaponId.AbyssRider => "Serra e moto",
                    _ => "Corte preciso"
                };
            }
            powerFill.rectTransform.sizeDelta=new Vector2(134*Mathf.Clamp01(Resonance.Energy/100),2);
        }
        /// <summary>
        /// Portrait identity comes from the body the player is actually wearing: the equipped skin's
        /// own approved idle art, exactly like the skin chooser preview. The legacy PortraitN faces
        /// belong to an older design and must never stand in for the character on screen.
        /// </summary>
        public Sprite FabiusPortraitSprite()
        {
            if (EquippedCosmetic == 1)
            {
                var stories = DarklightStoriesBank.Preview;
                if (stories != null) return stories;
            }
            return DarklightWeaponRedesignBank.CurrentIdle(0, 0) ?? hudPortraits[0];
        }
        void RestoreMinimalHUDVisibility()        {
            foreach(string name in new[]{"Ajuda","Energia","Objetivo","Capitulo","Katana","Leve","LeveBotao","Parry","Defesa","ParryBotao","Esquiva","EsquivaNome","EsquivaBotao","HabilidadeBotao","Modo"}){var item=uiRoot.Find(name);if(item!=null)item.gameObject.SetActive(false);}
        }
    }

    // Zoom the UI sampling window only. Keep the canonical sprite and its pivot intact.
    public sealed class DarklightPortraitFocus : UnityEngine.UI.BaseMeshEffect
    {
        public override void ModifyMesh(UnityEngine.UI.VertexHelper mesh)
        {
            if(!IsActive() || graphic is not UnityEngine.UI.Image image || image.sprite==null)return;
            var sprite=image.sprite;
            bool stories=sprite.name=="FabiusStoriesV3_Idle_S";
            if(!stories&&!sprite.name.StartsWith("Redesign_ReqKatanaNormalNeutralIdleS",System.StringComparison.Ordinal))return;
            var rect=sprite.rect;
            float side=rect.height*(stories?.235f:.44f);
            Vector2 center=new Vector2(rect.width*(stories?.507f:.588f),rect.height*(stories?.595f:.722f));
            var v=UIVertex.simpleVert;
            for(int i=0;i<mesh.currentVertCount;i++)
            {
                mesh.PopulateUIVertex(ref v,i);
                var uv=v.uv0;
                uv.x=(rect.x+center.x+side*((uv.x*sprite.texture.width-rect.x)/rect.width-.5f))/sprite.texture.width;
                uv.y=(rect.y+center.y+side*((uv.y*sprite.texture.height-rect.y)/rect.height-.5f))/sprite.texture.height;
                v.uv0=uv;
                mesh.SetUIVertex(v,i);
            }
        }
    }
}
