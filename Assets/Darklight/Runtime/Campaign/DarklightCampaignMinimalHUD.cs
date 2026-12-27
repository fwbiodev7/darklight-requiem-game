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
        UnityEngine.UI.Text bloodCount;
        int lastBloodCount=-1;
        bool ladyWasAvailable,ladyWasFollowing,lastThreat;
        float ladyHintUntil;
        DarklightHUDDiamond portraitBorder;
        void UpdateLadyHint()
        {
            bool available=CanCallLady;
            bool threat=PresentationThreat;
            if(available&&(!ladyWasAvailable||ladyWasFollowing!=ladyFollowing||(!lastThreat&&threat&&!ladyFollowing)))
                ladyHintUntil=Time.unscaledTime+3f;
            ladyWasAvailable=available;
            ladyWasFollowing=ladyFollowing;
            lastThreat=threat;
            bool visible=available&&!Transforming&&(Time.unscaledTime<ladyHintUntil||(!ladyFollowing&&health.HealthPercent<.4f));
            if(hudLadyHint.gameObject.activeSelf!=visible)hudLadyHint.gameObject.SetActive(visible);
        }
        void HUDPlace(Transform item,float x,float y,float w,float h,int size=0)
        {
            if(item is not RectTransform r)return;r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
            if(size>0&&r.TryGetComponent<UnityEngine.UI.Text>(out var text))text.fontSize=size;
        }
        UnityEngine.UI.Image healthEcho,healthShine,bloodShine;
        DarklightHUDDiamond portraitTrim;
        float lastLife=-1,echoLife,lifePulse,shownBlood=-1;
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
        GameObject ashTrim;
        void TickGauges()
        {
            bool showTrim=Progress!=null && !DarklightAtmosphereController.CompareLegacy;
            if(ashTrim!=null && ashTrim.activeSelf!=showTrim)ashTrim.SetActive(showTrim);
            if(hudAttackName!=null && AbyssRider?.Active!=true && Weapons?.Equipped!=null)
            {
                string caption=Weapons.Equipped.id==DarklightWeaponId.Chain?"Golpe":"Corte";
                if(hudAttackName.text!=caption)hudAttackName.text=caption;
            }
            float hp=health.HealthPercent;
            if(lastLife<0||!Active)echoLife=hp;
            else if(hp!=lastLife)lifePulse=hp>lastLife?.28f:-.28f;
            lastLife=hp;
            lifePulse=Mathf.MoveTowards(lifePulse,0,Time.unscaledDeltaTime);
            echoLife=Mathf.MoveTowards(Mathf.Max(hp,echoLife),hp,Time.unscaledDeltaTime*.72f);
            MeterWidth(healthEcho,echoLife,6);
            MeterWidth(lab.PixelHUD.healthFill,hp,6);
            MeterWidth(healthShine,hp,1);
            var lifeColor=hp<=.25f?new Color(.96f,.14f,.1f):new Color(.77f,.055f,.17f);
            lab.PixelHUD.healthFill.color=Color.Lerp(lifeColor,lifePulse>0?new Color(.48f,.96f,.61f):new Color(1,.53f,.35f),
                ReducedFlashes?0:Mathf.Abs(lifePulse)*2.5f);
            shownBlood=GaugeStep(shownBlood,Blood.Amount);
            MeterWidth(hudBloodFill,shownBlood,6);
            MeterWidth(bloodShine,shownBlood,1);
            Color accent=EquippedCosmetic==2?new Color(1f,.78f,.2f):EquippedCosmetic==1?new Color(.12f,.84f,.52f):
                Form==2?new Color(1,.31f,.18f):Form==1?new Color(.94f,.19f,.4f):new Color(.72f,.41f,1);
            var emerald=new Color(.035f,.81f,.51f);
            hudBloodFill.color=Blood.Amount>=60?emerald:Color.Lerp(Color.black,emerald,.72f);
            bloodShine.color=new Color(.77f,1,.83f,Blood.Amount>=60&&!ReducedFlashes?.57f+.18f*Mathf.Sin(Time.unscaledTime*3):.36f);
            portraitBorder.color=EquippedCosmetic==2?new Color(1f,.83f,.3f):EquippedCosmetic==1?new Color(.97f,.79f,.39f):new Color(.86f,.69f,.43f);
            var trim=EquippedCosmetic==2?new Color(.8f,.57f,.1f):EquippedCosmetic==1?new Color(.04f,.46f,.27f):new Color(.53f,.32f,.18f);
            portraitTrim.color=Color.Lerp(portraitTrim.color,Form>0||Transforming?accent:trim,Mathf.Min(1,Time.unscaledDeltaTime*10));
        }
        void GaugeLabel(string id,int y)
        {
            var label=TextAt(uiRoot,"Legenda"+id,58,y-1,60,8,4);
            label.alignment=TextAnchor.MiddleLeft;
            label.text=id;
            label.color=new Color(1,.97f,.9f);
        }
        void CreateMinimalHUD()
        {
            var life=uiRoot.Find("VidaMoldura") as RectTransform;
            HUDPlace(life,30,10,144,56);
            DarklightHUDTheme.Frame(life,Bronze);
            var trim=RectAt(life,"Lancetas de cinza",0,0,140,44);
            ashTrim=trim.gameObject;
            var lightGold=new Color(.97f,.77f,.43f,.86f);
            for(int side=0;side<2;side++)
            {
                int y=side==0?1:54;
                PixelLine(trim,"Bronze",27,y,102,1,new Color(.47f,.31f,.17f,.7f));
                PixelLine(trim,"Luz",105,y,21,1,lightGold);
                for(int j=0;j<5;j++)
                    PixelLine(trim,"Lanceta",128+j*2,y+(side==0?j:-j),2,1,lightGold);
            }
            var jewel=RectAt(trim,"Rubi",134,19,5,5).gameObject.AddComponent<DarklightHUDDiamond>();
            jewel.color=new Color(.9f,.17f,.16f);jewel.raycastTarget=false;
            life.GetComponent<UnityEngine.UI.Image>().color=new Color(.024f,.014f,.029f,.85f);
            HUDPlace(uiRoot.Find("Nome"),55,13,57,9,6);
            var name=uiRoot.Find("Nome").GetComponent<UnityEngine.UI.Text>();
            name.text="FABIUS";
            name.color=new Color(1,.85f,.61f);
            HUDPlace(lab.PixelHUD.healthText.transform,110,13,52,9,5);
            lab.PixelHUD.healthText.alignment=TextAnchor.MiddleRight;
            PixelLine(life,"Ouro",24,12,GaugeWidth+2,1,Bronze);
            PixelLine(life,"Base",24,27,GaugeWidth+2,1,Bronze);
            var back=PixelLine(life,"FundoVida",25,13,GaugeWidth,6,new Color(.21f,.045f,.09f));
            healthEcho=PixelLine(back.transform,"Impacto",0,0,0,7,new Color(.95f,.63f,.32f));
            var fill=lab.PixelHUD.healthFill;
            fill.type=UnityEngine.UI.Image.Type.Simple;
            HUDPlace(fill.transform,55,23,GaugeWidth,6);
            healthShine=PixelLine(fill.transform,"Fio",0,0,GaugeWidth,1,new Color(1,.62f,.44f,.72f));
            var bloodBack=PixelLine(life,"FundoSangue",25,21,GaugeWidth,6,new Color(.018f,.14f,.12f));
            hudBloodFill=ImageAt(bloodBack.transform,"SangueTransformacao",0,0,GaugeWidth,6,null);
            bloodShine=PixelLine(hudBloodFill.transform,"Fio",0,0,GaugeWidth,1,new Color(1,1,1,.4f));
            PixelLine(bloodBack.transform,"LimiarTransformacao",65,-1,1,8,new Color(1,.84f,.46f));
            GaugeLabel("VIDA",23);
            GaugeLabel("SANGUE",31);
            bloodCount=TextAt(uiRoot,"MedidorSangue",119,30,41,8,4);
            bloodCount.alignment=TextAnchor.MiddleRight;
            for(int i=0;i<2;i++)
            {
                var gem=RectAt(life,"Cravo",133,14+i*8,3,3).gameObject.AddComponent<DarklightHUDDiamond>();
                gem.color=Bronze;gem.raycastTarget=false;
            }
            HUDPlace(statusText.transform,55,54,116,9,4);
            hudResources=TextAt(uiRoot,"RecursosHUD",14,69,162,9,5);
            hudLadyHint=TextAt(uiRoot,"ApoioLady",16,78,162,9,5);
            var border=RectAt(uiRoot,"RetratoHUD",8,8,46,46).gameObject.AddComponent<DarklightHUDDiamond>();
            portraitBorder=border;border.color=Bronze;border.raycastTarget=false;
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
            HUDPlace(uiRoot.Find("HabilidadeMoldura"),54,39,110,13);uiRoot.Find("HabilidadeMoldura").GetComponent<UnityEngine.UI.Image>().enabled=false;
            ImageAt(uiRoot,"EmblemaOnda",53,38,14,14,Resources.Load<Sprite>("Darklight/HUD/Wave")).preserveAspect=true;
            HUDPlace(uiRoot.Find("HabilidadeNome"),68,41,53,8,4);hudSkillName=uiRoot.Find("HabilidadeNome").GetComponent<UnityEngine.UI.Text>();hudSkillName.text="ONDA DO VÉU";
            var waveBack=ImageAt(uiRoot,"FundoOnda",68,49,74,1,null);waveBack.color=new Color(.14f,.02f,.035f);waveBack.transform.SetSiblingIndex(uiRoot.Find("HabilidadeMoldura").GetSiblingIndex()+1);
            HUDPlace(lab.PixelHUD.skillFill.transform,68,49,74,1);HUDPlace(lab.PixelHUD.skillText.transform,119,41,28,8,4);lab.PixelHUD.skillText.alignment=TextAnchor.MiddleCenter;
            hudSkillKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaOnda",148,39,15,12);
            var weaponCard=RectAt(uiRoot,"ArmaHUD",8,308,119,44);DarklightHUDTheme.Frame(weaponCard,Bronze);weaponCard.GetComponent<UnityEngine.UI.Image>().color=new Color(.03f,.015f,.025f,.79f);
            HUDPlace(weaponIcon.transform,13,313,22,22);HUDPlace(weaponText.transform,38,314,86,9,5);
            weaponIcon.transform.SetAsLastSibling();weaponText.transform.SetAsLastSibling();
            hudWeaponHint=TextAt(uiRoot,"ArmaDescricao",38,325,86,8,4);hudWeaponHint.horizontalOverflow=UnityEngine.HorizontalWrapMode.Wrap;hudWeaponHint.verticalOverflow=UnityEngine.VerticalWrapMode.Truncate;
            hudCycleKey=TextAt(uiRoot,"TrocaArma",15,339,108,9,4);
            PixelLine(weaponCard,"Filete",6,336-308,106,1,Bronze);
            var shortcuts=RectAt(uiRoot,"Comandos31",126,308,77,44);
            DarklightHUDTheme.Frame(shortcuts,Bronze);
            hudAttackKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaAtaque",131,311,23,11);hudAttackName=TextAt(uiRoot,"RotuloAtaque",157,313,43,9,4);hudAttackName.text="Corte";
            hudParryKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaParry",131,324,23,11);TextAt(uiRoot,"RotuloParry",157,326,43,9,4).text="Defesa";
            hudDodgeKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaEsquiva",131,337,23,11);TextAt(uiRoot,"RotuloEsquiva",157,339,43,9,4).text="Esquiva";
            var pack=RectAt(uiRoot,"Consumiveis31",525,308,107,26);
            DarklightHUDTheme.Frame(pack,Bronze);
            hudPotionKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaElixir",531,313,25,14);
            hudPotionCount=TextAt(uiRoot,"ElixiresHUD",562,316,67,10,5);
            var pause=RectAt(uiRoot,"MenuHUD",525,333,107,19);DarklightHUDTheme.Frame(pause,Bronze);hudPauseKey=DarklightHUDTheme.Key(pause,font,"Tecla",6,3,25,13);TextAt(pause,"Texto",37,6,61,9,5).text="Menu";
            // Current destination is displayed in the atlas card, with its real tracking data.
            objectiveText.gameObject.SetActive(false);chapterText.gameObject.SetActive(false);
            HUDPlace(messageText.transform,203,282,232,21,5);messageText.horizontalOverflow=HorizontalWrapMode.Wrap;
            lab.PixelHUD.help.gameObject.SetActive(false);CreateStyleHUD();
        }
        void TickMinimalHUD()
        {
            TickStyleHUD();
            if(hudPortrait==null)return;
            hudPortrait.preserveAspect=EquippedCosmetic==2;
            var portraitSprite=FabiusPortraitSprite();
            if(portraitSprite!=null&&hudPortrait.sprite!=portraitSprite)hudPortrait.sprite=portraitSprite;
            TickGauges();
            int points=Mathf.FloorToInt(Blood.Amount);
            if(lastBloodCount!=points){lastBloodCount=points;bloodCount.text=points+(points<60?"/60":"/100");}
            bool critical=health.HealthPercent<=.25f&&!health.IsDead;
            hudResources.text=critical?"VIDA BAIXA":"";
            hudResources.color=new Color(1,.53f,.44f);
            UpdateLadyHint();
            if(hudLadyHint.gameObject.activeSelf)
            {
                hudLadyHint.rectTransform.anchoredPosition=new Vector2(14,string.IsNullOrEmpty(hudResources.text)?-69:-80);
                hudLadyHint.text=lab.Input.BindingLabel("LadyAssist")+(ladyFollowing?"  DISPENSAR LADY":"  CHAMAR LADY");
            }
            statusText.resizeTextForBestFit=true;statusText.resizeTextMinSize=4;statusText.resizeTextMaxSize=5;
            statusText.text="NV "+Progress.level+" | XP "+Progress.xp+"/"+Progress.NeededXP+" | R "+Progress.potions;
            bool hammer=EquippedCosmetic==2;bool abyss=AbyssRider?.Active==true;hudSkillName.text=hammer?"TROVOADA":abyss?"ESMAGAMENTO":"ONDA DO VÉU";hudAttackName.text=hammer?"Pesado":abyss?"Serras":Weapons?.Equipped?.id==DarklightWeaponId.Chain?"Golpe":"Corte";
            hudSkillKey.text=lab.Input.BindingLabel(hammer?"Heavy":"Skill");hudAttackKey.text=lab.Input.BindingLabel(hammer?"Heavy":AbyssRider?.Active==true?"AbyssSaw":"Light");hudParryKey.text=lab.Input.BindingLabel("Parry");
            var dodge=lab.Input.BindingLabel("Dodge");hudDodgeKey.text=dodge=="SPACE"||dodge=="ESPAÇO"?"ESP":dodge;
            hudPauseKey.text=lab.Input.BindingLabel("Pause");hudPotionKey.text=lab.Input.BindingLabel("Potion");hudPotionCount.text="ELIXIR "+Progress.potions;
            hudCycleKey.text=hammer?"GOLPE PESADO":lab.Input.BindingLabel("WeaponNext")+": TROCAR ARMA";
            if (Weapons?.Equipped != null)
            {
                var weapon = Weapons.Equipped.id;
                bool arcane = EquippedCosmetic == 1 && weapon == DarklightWeaponId.Chain && DarklightRuinFistsBank.Ready;
                weaponText.text = hammer ? "TROVOADA" : arcane ? "PUNHOS ARCANOS" :
                    weapon == DarklightWeaponId.AbyssRider ? "CAVALEIRO" : Weapons.Equipped.displayName.ToUpperInvariant();
                hudWeaponHint.text = hammer ? "Martelo rúnico" : weapon switch
                {
                    DarklightWeaponId.Daggers => "Golpes rápidos",
                    DarklightWeaponId.Chain => arcane ? "Rajada arcana" : DarklightRuinFistsBank.Ready ? "Socos e chutes" : "Longo alcance",
                    DarklightWeaponId.AbyssRider => "Serra e moto",
                    _ => "Corte preciso"
                };
            }
        }
        /// <summary>
        /// Portrait identity comes from the body the player is actually wearing: the equipped skin's
        /// own approved idle art, exactly like the skin chooser preview. The legacy PortraitN faces
        /// belong to an older design and must never stand in for the character on screen.
        /// </summary>
        public Sprite FabiusPortraitSprite()
        {
            if (EquippedCosmetic == 2 && DarklightThunderBank.Portrait != null)
                return DarklightThunderBank.Portrait;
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
