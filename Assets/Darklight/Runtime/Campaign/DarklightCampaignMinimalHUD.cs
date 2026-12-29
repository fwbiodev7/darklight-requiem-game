using UnityEngine;
using System.Collections.Generic;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        // The simulated overlay creates the same mobile device as Android. A physical
        // controller keeps its existing binding labels when it is the active input.
        bool CampaignTouchHints => !lab.Input.UsingGamepad &&
            (DarklightMobileQuality.Active || lab.Input.Mobile.HasDevice);
        string CampaignHint(string action) => !CampaignTouchHints ? lab.Input.BindingLabel(action) : action switch
        {
            "Heavy" => "PES", "Light" => "CORTE", "Parry" => "DEF",
            "Dodge" => "ESQ", "Skill" => "PODER", "Pause" => "MENU",
            "Potion" => "ELIXIR", "Interact" => "USAR", "Transform" => "MAIS",
            "LadyAssist" => "MAIS", "WeaponNext" => "MAIS", "AbyssSaw" => "SERRA",
            _ => "TOQUE"
        };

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
            if(item is not RectTransform r)return;r.anchoredPosition=new Vector2(x,-y);DarklightHUD4Bank.SetLogicalSizeDelta(r,new Vector2(w,h));
            if(size>0&&r.TryGetComponent<UnityEngine.UI.Text>(out var text))DarklightHUD4Bank.SetLogicalFontSize(text,size);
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
            DarklightHUD4Bank.SetLogicalSizeDelta(image.rectTransform,new Vector2(Mathf.Round(GaugeWidth*Mathf.Clamp01(ratio)),height));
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
            var hpFillImg=lab.PixelHUD.healthFill;
            if(hpFillImg.sprite!=null&&hpFillImg.type==UnityEngine.UI.Image.Type.Filled)
            {
                hpFillImg.fillAmount=Mathf.Clamp01(hp);
                healthEcho.fillAmount=Mathf.Clamp01(echoLife);
            }
            else
            {
                MeterWidth(healthEcho,echoLife,6);
                MeterWidth(hpFillImg,hp,6);
                MeterWidth(healthShine,hp,1);
            }
            var lifeColor=hp<=.25f?new Color(1f,.35f,.32f):Color.white;
            hpFillImg.color=Color.Lerp(lifeColor,lifePulse>0?new Color(.55f,1f,.70f):new Color(1,.62f,.42f),
                ReducedFlashes?0:Mathf.Abs(lifePulse)*2.5f);
            shownBlood=GaugeStep(shownBlood,Blood.Amount);
            if(hudBloodFill.sprite!=null&&hudBloodFill.type==UnityEngine.UI.Image.Type.Filled)
            {
                hudBloodFill.fillAmount=Mathf.Clamp01(shownBlood);
                hudBloodFill.color=Blood.Amount>=60?Color.white:new Color(.75f,.88f,.84f);
            }
            else
            {
                MeterWidth(hudBloodFill,shownBlood,6);
                MeterWidth(bloodShine,shownBlood,1);
                var emerald=new Color(.035f,.81f,.51f);
                hudBloodFill.color=Blood.Amount>=60?emerald:Color.Lerp(Color.black,emerald,.72f);
            }
            Color accent=EquippedCosmetic==2?new Color(1f,.78f,.2f):EquippedCosmetic==1?new Color(.12f,.84f,.52f):
                Form==2?new Color(1,.31f,.18f):Form==1?new Color(.94f,.19f,.4f):new Color(.72f,.41f,1);
            if(bloodShine!=null)bloodShine.color=new Color(.77f,1,.83f,Blood.Amount>=60&&!ReducedFlashes?.57f+.18f*Mathf.Sin(Time.unscaledTime*3):.36f);
            portraitBorder.color=EquippedCosmetic==2?new Color(1f,.83f,.3f):EquippedCosmetic==1?new Color(.97f,.79f,.39f):new Color(.86f,.69f,.43f);
            var trim=EquippedCosmetic==2?new Color(.8f,.57f,.1f):EquippedCosmetic==1?new Color(.04f,.46f,.27f):new Color(.53f,.32f,.18f);
            portraitTrim.color=Color.Lerp(portraitTrim.color,Form>0||Transforming?accent:trim,Mathf.Min(1,Time.unscaledDeltaTime*10));
        }
        void GaugeLabel(string id,int y)
        {
            var label=TextAt(uiRoot,"Legenda"+id,58,y-1,60,9,6);
            label.alignment=TextAnchor.MiddleLeft;
            label.text=id;
            label.color=new Color(1,.97f,.92f);
        }
        UnityEngine.UI.Image messageBackdrop;
        void CreateMinimalHUD()
        {
            var life=uiRoot.Find("VidaMoldura") as RectTransform;
            HUDPlace(life,30,10,178,56);
            DarklightHUD4Bank.ApplyPanel(life.GetComponent<UnityEngine.UI.Image>());
            var crown=ImageAt(life,"CoroaRubiHUD4",76,-5,25,9,DarklightHUD4Bank.CrownRuby);crown.material=null;crown.preserveAspect=true;
            var trim=RectAt(life,"Lancetas de cinza",0,0,140,44);
            ashTrim=trim.gameObject;
            trim.gameObject.SetActive(false);
            HUDPlace(uiRoot.Find("Nome"),55,12,64,10,9);
            var name=uiRoot.Find("Nome").GetComponent<UnityEngine.UI.Text>();
            name.font=font;name.text="FABIUS";
            name.color=new Color(1,.86f,.60f);
            HUDPlace(lab.PixelHUD.healthText.transform,124,13,68,9,7);
            lab.PixelHUD.healthText.font=font;
            lab.PixelHUD.healthText.alignment=TextAnchor.MiddleRight;
            var hpBezel=ImageAt(life,"MolduraVidaHUD4",24,12,120,10,DarklightHUD4Bank.BarFrameHealth);hpBezel.material=null;
            healthEcho=ImageAt(life,"Impacto",24,12,120,10,DarklightHUD4Bank.BarFillHealth);healthEcho.material=null;
            healthEcho.type=UnityEngine.UI.Image.Type.Filled;healthEcho.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;healthEcho.color=new Color(.95f,.68f,.35f,.75f);
            var fill=lab.PixelHUD.healthFill;
            fill.sprite=DarklightHUD4Bank.BarFillHealth;fill.material=null;
            fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillAmount=1f;
            HUDPlace(fill.transform,54,22,120,10);
            healthShine=PixelLine(fill.transform,"Fio",0,0,0,0,Color.clear);
            var bloodBezel=ImageAt(life,"MolduraSangueHUD4",24,23,104,9,DarklightHUD4Bank.BarFrameBlood);bloodBezel.material=null;
            hudBloodFill=ImageAt(life,"SangueTransformacao",24,23,104,9,DarklightHUD4Bank.BarFillBlood);hudBloodFill.material=null;
            hudBloodFill.type=UnityEngine.UI.Image.Type.Filled;hudBloodFill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;hudBloodFill.fillAmount=0f;
            bloodShine=PixelLine(hudBloodFill.transform,"Fio",0,0,0,0,Color.clear);
            PixelLine(bloodBezel.transform,"LimiarTransformacao",62,2,1,5,new Color(1,.84f,.46f,.72f));
            GaugeLabel("VIDA",23);
            GaugeLabel("SANGUE",33);
            bloodCount=TextAt(uiRoot,"MedidorSangue",112,32,42,9,6);
            bloodCount.alignment=TextAnchor.MiddleRight;
            HUDPlace(statusText.transform,55,53,108,10,6);
            statusText.resizeTextForBestFit=true;DarklightHUD4Bank.SetLogicalBestFit(statusText,5,6);
            winterVestigeGems=new UnityEngine.UI.Image[3];
            for(int i=0;i<3;i++)
            {
                var g=ImageAt(life,"GemaVestigio"+i,143+i*10,43,9,9,DarklightHUD4Bank.VestigeGemOff);
                g.material=null;g.preserveAspect=true;g.gameObject.SetActive(false);
                winterVestigeGems[i]=g;
            }
            hudResources=TextAt(uiRoot,"RecursosHUD",14,71,162,9,6);
            var ladyChip=RectAt(uiRoot,"ApoioLadyFundo",12,69,98,12);
            var ladyChipImg=ladyChip.gameObject.AddComponent<UnityEngine.UI.Image>();
            DarklightHUD4Bank.ApplyPanel(ladyChipImg);
            hudLadyHint=TextAt(ladyChip,"ApoioLady",6,1,86,10,6);
            hudLadyHint.alignment=TextAnchor.MiddleLeft;
            hudLadyHint.color=new Color(1f,.90f,.68f);
            ladyChip.gameObject.SetActive(false);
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
            var waveIcon=ImageAt(uiRoot,"EmblemaOnda",53,42,14,14,DarklightHUD4Bank.WaveVortex ?? Resources.Load<Sprite>("Darklight/HUD/Wave"));waveIcon.preserveAspect=true;waveIcon.material=null;
            HUDPlace(uiRoot.Find("HabilidadeNome"),68,43,56,9,6);hudSkillName=uiRoot.Find("HabilidadeNome").GetComponent<UnityEngine.UI.Text>();hudSkillName.font=font;hudSkillName.text="ONDA DO VÉU";
            var waveBack=ImageAt(uiRoot,"FundoOnda",68,52,74,1,null);waveBack.color=new Color(.14f,.02f,.035f);waveBack.transform.SetSiblingIndex(uiRoot.Find("HabilidadeMoldura").GetSiblingIndex()+1);
            HUDPlace(lab.PixelHUD.skillFill.transform,68,52,74,1);HUDPlace(lab.PixelHUD.skillText.transform,119,43,30,9,6);lab.PixelHUD.skillText.font=font;lab.PixelHUD.skillText.alignment=TextAnchor.MiddleCenter;
            hudSkillKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaOnda",148,41,15,12);
            var weaponCard=RectAt(uiRoot,"ArmaHUD",8,308,119,44);DarklightHUD4Bank.ApplyPanel(weaponCard.gameObject.AddComponent<UnityEngine.UI.Image>());
            HUDPlace(weaponIcon.transform,13,313,22,22);weaponIcon.material=null;weaponIcon.preserveAspect=true;
            if(weaponIcon.sprite!=null&&weaponIcon.sprite.texture!=null)weaponIcon.sprite.texture.filterMode=FilterMode.Point;
            HUDPlace(weaponText.transform,38,313,86,10,7);
            weaponIcon.transform.SetAsLastSibling();weaponText.transform.SetAsLastSibling();
            hudWeaponHint=TextAt(uiRoot,"ArmaDescricao",38,324,86,9,6);hudWeaponHint.horizontalOverflow=UnityEngine.HorizontalWrapMode.Wrap;hudWeaponHint.verticalOverflow=UnityEngine.VerticalWrapMode.Truncate;
            hudCycleKey=TextAt(uiRoot,"TrocaArma",15,338,108,10,6);
            PixelLine(weaponCard,"Filete",6,336-308,106,1,Bronze);
            var shortcuts=RectAt(uiRoot,"Comandos31",126,308,82,44);
            DarklightHUD4Bank.ApplyPanel(shortcuts.gameObject.AddComponent<UnityEngine.UI.Image>());
            hudAttackKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaAtaque",131,311,24,11);hudAttackName=TextAt(uiRoot,"RotuloAtaque",158,312,46,10,6);hudAttackName.text="Corte";
            hudParryKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaParry",131,324,24,11);TextAt(uiRoot,"RotuloParry",158,325,46,10,6).text="Defesa";
            hudDodgeKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaEsquiva",131,337,24,11);TextAt(uiRoot,"RotuloEsquiva",158,338,46,10,6).text="Esquiva";
            var pack=RectAt(uiRoot,"Consumiveis31",525,308,107,26);
            DarklightHUD4Bank.ApplyPanel(pack.gameObject.AddComponent<UnityEngine.UI.Image>());
            hudPotionKey=DarklightHUDTheme.Key(uiRoot,font,"TeclaElixir",531,313,25,14);
            hudPotionCount=TextAt(uiRoot,"ElixiresHUD",562,315,67,11,7);
            var pause=RectAt(uiRoot,"MenuHUD",525,333,107,19);DarklightHUD4Bank.ApplyPanel(pause.gameObject.AddComponent<UnityEngine.UI.Image>());hudPauseKey=DarklightHUDTheme.Key(pause,font,"Tecla",6,3,25,13);TextAt(pause,"Texto",37,5,61,10,7).text="Menu";
            // Current destination is displayed in the atlas card, with its real tracking data.
            objectiveText.gameObject.SetActive(false);chapterText.gameObject.SetActive(false);
            HUDPlace(messageText.transform,166,278,308,28,6);messageText.color=new Color(.98f,.96f,.92f);messageText.horizontalOverflow=HorizontalWrapMode.Wrap;messageText.verticalOverflow=VerticalWrapMode.Overflow;messageText.lineSpacing=1.22f;
            var msgRect=RectAt(uiRoot,"AvisoFundo",158,274,324,34);
            messageBackdrop=msgRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            DarklightHUD4Bank.ApplyPanel(messageBackdrop);
            msgRect.SetSiblingIndex(messageText.transform.GetSiblingIndex());
            msgRect.gameObject.SetActive(false);
            lab.PixelHUD.help.gameObject.SetActive(false);CreateStyleHUD();
            DarklightHUD4Bank.SharpenAllTexts(uiRoot,3);
        }
        sealed class InformationalHUDLayout
        {
            public RectTransform rect;
            public Vector2 position,anchor;
            public Vector3 scale;
        }
        sealed class InformationalHUDText
        {
            public UnityEngine.UI.Text label;
            public int size,min,max;
        }
        readonly List<InformationalHUDLayout> informationalLayout=new();
        readonly List<InformationalHUDText> informationalText=new();
        float shownHUDScale=-1,shownTextScale=-1;
        Vector2 shownHUDSafeExtension=new(float.NaN,float.NaN);
        bool informationalLayoutReady;
        internal void ApplyInformationalHUDScale()
        {
            if(uiRoot==null||hudPortrait==null)return;
            if(!informationalLayoutReady)
            {
                informationalLayoutReady=true;
                void Add(Transform item)
                {
                    if(item is not RectTransform rect||rect.parent!=uiRoot)return;
                    foreach(var record in informationalLayout)if(record.rect==rect)return;
                    var position=rect.anchoredPosition;
                    var anchor=new Vector2(position.x>480?632:8,position.y< -200?-352:-8);
                    informationalLayout.Add(new InformationalHUDLayout{rect=rect,position=position,anchor=anchor,scale=rect.localScale});
                    foreach(var label in rect.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                        informationalText.Add(new InformationalHUDText{label=label,size=label.fontSize/DarklightHUD4Bank.SamplingFactor(label),min=label.resizeTextMinSize/DarklightHUD4Bank.SamplingFactor(label),max=label.resizeTextMaxSize/DarklightHUD4Bank.SamplingFactor(label)});
                }
                foreach(string name in new[]{"VidaMoldura","Nome","Progresso","MedidorSangue","RecursosHUD","ApoioLady","RetratoHUD",
                    "LegendaVIDA","LegendaSANGUE","HabilidadeMoldura","HabilidadeNome","EmblemaOnda","FundoOnda","TeclaOnda",
                    "ArmaHUD","ArmaEquipada","Arma","ArmaDescricao","TrocaArma","Comandos31","TeclaAtaque","RotuloAtaque",
                    "TeclaParry","RotuloParry","TeclaEsquiva","RotuloEsquiva","Consumiveis31","TeclaElixir","ElixiresHUD","MenuHUD","EstiloDoCombate"})Add(uiRoot.Find(name));
                Add(lab.PixelHUD.healthFill.transform);Add(lab.PixelHUD.healthText.transform);
                Add(lab.PixelHUD.skillFill.transform);Add(lab.PixelHUD.skillText.transform);
            }
            var settings=DarklightSettings0662.Current;
            float hudScale=Mathf.Clamp(settings.hud,.8f,1.2f),textScale=Mathf.Clamp(settings.text,.9f,1.3f);
            var extension=DarklightTouchOverlay.InformationalSafeExtension;
            if(!Mathf.Approximately(hudScale,shownHUDScale)||extension!=shownHUDSafeExtension)
            {
                shownHUDScale=hudScale;shownHUDSafeExtension=extension;
                foreach(var item in informationalLayout)
                {
                    if(item.rect==null)continue;
                    var edge=new Vector2(item.anchor.x>320?extension.x:-extension.x,item.anchor.y< -180?-extension.y:extension.y);
                    item.rect.anchoredPosition=item.anchor+(item.position-item.anchor)*hudScale+edge;
                    item.rect.localScale=item.scale*hudScale;
                }
            }
            if(!Mathf.Approximately(textScale,shownTextScale))
            {
                shownTextScale=textScale;
                foreach(var item in informationalText)
                {
                    if(item.label==null)continue;
                    item.label.fontSize=Mathf.Max(1,Mathf.RoundToInt(item.size*DarklightHUD4Bank.SamplingFactor(item.label)*textScale));
                    DarklightHUD4Bank.SetLogicalBestFit(item.label,Mathf.RoundToInt(item.min*textScale),Mathf.RoundToInt(item.max*textScale));
                }
            }
        }
        static readonly Sprite[] skinFaces = new Sprite[6];
        UnityEngine.UI.Image skillTouchIcon, interactTouchIcon;

        // Top row follows the skin menu. Bottom row follows the visible form,
        // including the release frame of the transformation cinematic.
        public static Sprite SkinFace(int skin, int form)
        {
            int index = skin switch { 2 => 2, 1 => form == 2 ? 5 : 1, _ => form == 2 ? 4 : form == 1 ? 3 : 0 };
            if (skinFaces[index] != null) return skinFaces[index];
            var atlas = DarklightDeliveryAssets.Load<Texture2D>("Darklight/HUD/SkinFaces");
            if (atlas == null) return null;
            int w = atlas.width / 3, h = atlas.height / 2;
            var rect = new Rect(index % 3 * w, (1 - index / 3) * h, w, h);
            var face = Sprite.Create(atlas, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            face.name = "SkinFace-" + index;
            return skinFaces[index] = face;
        }

        void SetKeyHint(UnityEngine.UI.Text key, ref UnityEngine.UI.Image icon, string action, int art)
        {
            var glyph = CampaignTouchHints ? DarklightTouchOverlay.TouchArt(art) : null;
            if (glyph != null && icon == null)
            {
                var parent = (RectTransform)key.transform.parent;
                icon = ImageAt(parent, "Toque", 1, 1, parent.sizeDelta.x - 2, parent.sizeDelta.y - 2, glyph);
                icon.material = null;
                icon.preserveAspect = true;
            }
            if (icon != null)
            {
                if (glyph != null && icon.sprite != glyph) icon.sprite = glyph;
                icon.enabled = glyph != null;
            }
            key.text = glyph != null ? "" : CampaignHint(action);
        }

        void TickMinimalHUD()
        {
            TickStyleHUD();
            ApplyInformationalHUDScale();
            if(hudPortrait==null)return;
            hudPortrait.preserveAspect=true;
            var portraitSprite=SkinFace(EquippedCosmetic,PresentedForm) ?? FabiusPortraitSprite();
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
                var ladyBox=hudLadyHint.transform.parent as RectTransform;
                if(ladyBox!=null&&ladyBox.name=="ApoioLadyFundo")
                {
                    ladyBox.gameObject.SetActive(true);
                    ladyBox.anchoredPosition=new Vector2(12,string.IsNullOrEmpty(hudResources.text)?-69:-80);
                }
                hudLadyHint.text=CampaignHint("LadyAssist")+(ladyFollowing?" · DISPENSAR LADY":" · CHAMAR LADY");
            }
            else if(hudLadyHint.transform.parent!=null&&hudLadyHint.transform.parent.name=="ApoioLadyFundo")
                hudLadyHint.transform.parent.gameObject.SetActive(false);
            statusText.text="NV "+Progress.level+" | XP "+Progress.xp+"/"+Progress.NeededXP+" | R "+Progress.potions;
            if(messageBackdrop!=null)
            {
                bool showNotice=Active&&!string.IsNullOrEmpty(messageText.text);
                if(messageBackdrop.gameObject.activeSelf!=showNotice)messageBackdrop.gameObject.SetActive(showNotice);
            }
            bool hammer=EquippedCosmetic==2;bool abyss=AbyssRider?.Active==true;hudSkillName.text=hammer?"TROVOADA":abyss?"ESMAGAMENTO":"ONDA DO VÉU";hudAttackName.text=hammer?"Pesado":abyss?"Serras":Weapons?.Equipped?.id==DarklightWeaponId.Chain?"Golpe":"Corte";
            SetKeyHint(hudSkillKey,ref skillTouchIcon,hammer?"Heavy":"Skill",hammer?7:10);
            hudAttackKey.text=CampaignHint(hammer?"Heavy":AbyssRider?.Active==true?"AbyssSaw":"Light");hudParryKey.text=CampaignHint("Parry");
            var dodge=CampaignHint("Dodge");hudDodgeKey.text=dodge=="SPACE"||dodge=="ESPAÇO"?"ESP":dodge;
            hudPauseKey.text=CampaignHint("Pause");hudPotionKey.text=CampaignHint("Potion");hudPotionCount.text="ELIXIR "+Progress.potions;
            hudCycleKey.text=hammer?"GOLPE PESADO":CampaignHint("WeaponNext")+": TROCAR ARMA";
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
