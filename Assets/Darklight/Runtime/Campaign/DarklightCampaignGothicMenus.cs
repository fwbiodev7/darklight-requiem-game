using UnityEngine;
using UnityEngine.UI;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        RectTransform gothicOuter,gothicList,gothicDetails,gothicHeader,gothicFooter;
        DarklightHUDDiamond gothicGem;
        Image gothicDivider, gothicLowerRule, gothicColumnRule, gothicFormArt;
        Sprite gothicKatana, gothicRuptura;
        int gothicFormSelection=-1;
        string creditsReturnPanel="Main";
        bool showLicenses;
        Text gothicFormTitle,gothicFormCosts;
        readonly Text[] creditHeadings=new Text[6],creditNames=new Text[6];
        readonly Image[] creditRules=new Image[6];
        Image gothicWeaponArt;Text gothicWeaponTitle;int gothicWeaponSelection=-1;
        RectTransform GothicCard(string name,float x,float y,float w,float h,bool clear=false)
        {
            var rect=RectAt(menuRoot,name,x,y,w,h);
            DarklightCrimsonMenu.Frame(rect.gameObject.AddComponent<Image>(),!clear);
            return rect;
        }
        void CreateGothicMenuChrome()
        {
            // Approved sliced art and live controls, rather than a flattened menu screenshot.
            gothicOuter=GothicCard("MolduraGotica",8,8,624,344,true);
            gothicHeader=GothicCard("CabecalhoGotico",22,20,596,56);
            gothicList=GothicCard("ListaGotica",20,90,286,240);
            gothicDetails=GothicCard("DetalhesGoticos",318,90,302,240);
            gothicFooter=GothicCard("RodapeGotico",20,333,600,18);
            foreach(var rect in new[]{gothicOuter,gothicHeader,gothicList,gothicDetails,gothicFooter})rect.SetSiblingIndex(0);
            gothicGem=RectAt(menuRoot,"GemaDoMenu",316,14,8,12).gameObject.AddComponent<DarklightHUDDiamond>();
            gothicGem.color=new Color(.91f,.095f,.18f);gothicGem.raycastTarget=false;
            gothicDivider=ImageAt(menuRoot,"FrisoRubro",244,94,152,10,DarklightCrimsonMenu.Artwork("Divider"));gothicDivider.material=null;
            gothicLowerRule=ImageAt(menuRoot,"FrisoInferior",0,0,1,1,DarklightCrimsonMenu.Artwork("Divider"));
            gothicLowerRule.material=null;
            gothicColumnRule=ImageAt(menuRoot,"Divisoria",0,0,1,1,null);
            gothicColumnRule.color=new Color(.54f,.13f,.19f,.7f);
            gothicFormArt=ImageAt(menuRoot,"FormaEmExibicao",220,104,168,201,null);gothicFormArt.preserveAspect=true;gothicFormArt.material=null;
            gothicKatana=DarklightCrimsonMenu.Artwork("Katana");gothicRuptura=DarklightCrimsonMenu.Artwork("Ruptura");
            gothicWeaponTitle=TextAt(menuRoot,"NomeDoEquipamento",332,104,272,18,8);gothicWeaponTitle.alignment=TextAnchor.MiddleCenter;gothicWeaponTitle.font=menuHeadingFont;DarklightHUD4Bank.SetLogicalFontSize(gothicWeaponTitle,16);
            gothicFormTitle=TextAt(menuRoot,"NomeDaForma",420,128,185,28,19);
            gothicFormTitle.font=menuHeadingFont;gothicFormTitle.alignment=TextAnchor.MiddleCenter;
            DarklightHUD4Bank.SetLogicalSizeDelta(gothicFormTitle.rectTransform,new Vector2(185,48));
            gothicFormTitle.horizontalOverflow=HorizontalWrapMode.Wrap;
            gothicFormTitle.resizeTextForBestFit=true;DarklightHUD4Bank.SetLogicalBestFit(gothicFormTitle,9,14);
            gothicFormCosts=TextAt(menuRoot,"CustoDaForma",429,210,168,31,11);
            gothicFormCosts.font=menuReadingFont;
            for(int i=0;i<creditHeadings.Length;i++)
            {
                float y=91+i*33;
                var title=TextAt(menuRoot,"Seção de créditos "+i,240,y,255,15,11);
                title.font=menuHeadingFont;title.alignment=TextAnchor.MiddleCenter;creditHeadings[i]=title;
                var line=ImageAt(menuRoot,"Linha dos créditos "+i,289,y+13,157,6,DarklightCrimsonMenu.Artwork("Divider"));
                line.material=null;line.enabled=line.sprite!=null;creditRules[i]=line;
                var name=TextAt(menuRoot,"Autoria "+i,245,y+20,245,13,9);
                name.font=menuReadingFont;name.alignment=TextAnchor.MiddleCenter;creditNames[i]=name;
            }
            gothicWeaponArt=ImageAt(menuRoot,"EquipamentoDoArsenal",388,126,160,86,null);gothicWeaponArt.preserveAspect=true;
        }
        static void PlaceGothic(RectTransform r,float x,float y,float w,float h)
        {r.anchoredPosition=new Vector2(x,-y);DarklightHUD4Bank.SetLogicalSizeDelta(r,new Vector2(w,h));}
        // Unity preserves aspect relative to the top-left pivot of this HUD.
        // Fit the actual sprite before centering instead of centering its empty box.
        static void PlaceSeveranceMark(UnityEngine.UI.Image mark,float top,float height)
        {
            if(mark==null||mark.sprite==null)return;
            Rect source=mark.sprite.rect;
            float width=height*source.width/source.height;
            PlaceGothic(mark.rectTransform,(640-width)*.5f,top,width,height);
        }
        void LayoutGothicMenuChrome()
        {
            bool visible=CinematicFront||CinematicPause;
            bool main=panel=="Main",pause=panel=="Pause";
            bool arsenal=panel=="Weapons",forms=panel=="Transformations",credits=panel=="Credits";
            bool load=panel=="LoadGames",options=panel=="Options",arena=panel=="Training";
            bool reference=main||pause||arsenal||forms||credits||load||options||arena;
            gothicOuter.gameObject.SetActive(visible&&(pause||!reference));
            gothicOuter.GetComponent<Image>().fillCenter=pause;
            gothicList.gameObject.SetActive(visible&&!main&&!pause&&!load);
            gothicDetails.gameObject.SetActive(visible&&!main&&!pause&&!arsenal);
            gothicHeader.gameObject.SetActive(visible&&!main&&!pause&&(!reference||load||options||arena));
            gothicFooter.gameObject.SetActive(visible&&!main&&!pause&&!reference);
            gothicGem.gameObject.SetActive(visible&&!main&&!reference);
            gothicDivider.gameObject.SetActive(visible);
            gothicLowerRule.gameObject.SetActive(visible&&(main||pause||load||credits||arsenal||forms||arena||options));
            gothicColumnRule.gameObject.SetActive(visible&&(arsenal||load||arena));
            gothicFormArt.gameObject.SetActive(visible&&forms);
            gothicWeaponArt.gameObject.SetActive(visible&&arsenal);
            gothicWeaponTitle.gameObject.SetActive(visible&&arsenal);
            gothicFormTitle.gameObject.SetActive(visible&&forms);
            gothicFormCosts.gameObject.SetActive(visible&&forms);
            for(int i=0;i<creditHeadings.Length;i++)
            {
                bool show=visible&&credits&&!showLicenses;
                creditHeadings[i].gameObject.SetActive(show);creditNames[i].gameObject.SetActive(show);creditRules[i].gameObject.SetActive(show);
            }
            if(!forms)gothicFormSelection=-1;
            if(!arsenal)gothicWeaponSelection=-1;
            if(!visible)return;
            menuRoot.Find("Moldura").gameObject.SetActive(false);
            PlaceGothic(gothicOuter,pause?189:8,pause?26:8,pause?262:624,pause?304:344);
            PlaceGothic(gothicList,20,90,286,240);
            PlaceGothic(gothicDetails,318,90,302,240);
            PlaceGothic(gothicHeader,22,20,596,56);
            PlaceGothic(gothicDivider.rectTransform,244,55,152,12);
            PlaceGothic(gothicLowerRule.rectTransform,155,329,330,10);
            PlaceGothic(gothicColumnRule.rectTransform,294,93,2,203);
            menuFooter.gameObject.SetActive(!main&&!pause);
            menuFooter.alignment=TextAnchor.MiddleCenter;
            menuFooter.font=menuReadingFont;
            DarklightHUD4Bank.SetLogicalFontSize(menuFooter,7);
            menuFooter.horizontalOverflow=HorizontalWrapMode.Wrap;
            menuFooter.verticalOverflow=VerticalWrapMode.Truncate;
            PlaceGothic(menuFooter.rectTransform,140,330,360,17);
            heading.font=reference&&!pause?menuHeadingFont:font;
            DarklightHUD4Bank.SetLogicalFontSize(heading,pause?13:reference?23:11);
            heading.alignment=TextAnchor.MiddleCenter;
            heading.horizontalOverflow=HorizontalWrapMode.Wrap;
            heading.verticalOverflow=VerticalWrapMode.Truncate;
            PlaceGothic(heading.rectTransform,40,22,560,37);
            bodyText.font=reference?menuReadingFont:font;
            DarklightHUD4Bank.SetLogicalFontSize(bodyText,reference?10:6);
            bodyText.lineSpacing=1.25f;
            bodyText.horizontalOverflow=HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow=VerticalWrapMode.Truncate;
            PlaceGothic(bodyText.rectTransform,332,110,272,204);
            gameLogo.gameObject.SetActive((main||pause||load||credits||arsenal||forms)&&gameLogo.sprite!=null);
            PlaceSeveranceMark(gameLogo,2,34);
            // Secondary headings occupy their own line below the centered brand.
            if(credits||arsenal||forms)
            {
                PlaceGothic(heading.rectTransform,40,37,560,29);
                PlaceGothic(gothicDivider.rectTransform,244,66,152,10);
            }
            menuTagline.font=menuReadingFont;
            DarklightHUD4Bank.SetLogicalFontSize(menuTagline,12);
            menuTagline.alignment=TextAnchor.MiddleCenter;
            PlaceGothic(menuTagline.rectTransform,200,73,240,18);
            if(main)
            {
                PlaceSeveranceMark(gameLogo,5,69);
                PlaceGothic(gothicDivider.rectTransform,254,91,132,13);
                PlaceGothic(gothicLowerRule.rectTransform,299,306,42,10);
            }
            if(pause)
            {
                PlaceSeveranceMark(gameLogo,28,42);
                PlaceGothic(heading.rectTransform,190,74,260,22);
                PlaceGothic(gothicDivider.rectTransform,224,99,192,13);
                PlaceGothic(gothicLowerRule.rectTransform,224,298,192,13);
            }
            if(load)
            {
                PlaceSeveranceMark(gameLogo,8,34);
                PlaceGothic(gothicHeader,182,56,276,37);
                PlaceGothic(heading.rectTransform,182,55,276,37);
                PlaceGothic(gothicDivider.rectTransform,130,47,380,13);
                PlaceGothic(gothicDetails,323,119,194,90);
                PlaceGothic(bodyText.rectTransform,335,129,171,75);
                DarklightHUD4Bank.SetLogicalFontSize(bodyText,9);bodyText.lineSpacing=1.0f;
                PlaceGothic(gothicColumnRule.rectTransform,310,110,2,140);
            }
            if(credits)
            {
                PlaceGothic(gothicList,61,82,158,100);
                PlaceGothic(gothicDetails,233,82,269,229);
                PlaceGothic(bodyText.rectTransform,247,92,241,202);
                bodyText.alignment=TextAnchor.UpperCenter;DarklightHUD4Bank.SetLogicalFontSize(bodyText,10);
                bodyText.gameObject.SetActive(showLicenses);
            }
            if(arsenal)
            {
                PlaceGothic(gothicList,53,94,222,154);
                PlaceGothic(gothicWeaponArt.rectTransform,364,81,150,96);
                PlaceGothic(gothicWeaponTitle.rectTransform,341,177,198,24);
                PlaceGothic(bodyText.rectTransform,342,202,242,105);
                DarklightHUD4Bank.SetLogicalFontSize(bodyText,9);bodyText.lineSpacing=1.04f;
                bodyText.verticalOverflow=VerticalWrapMode.Overflow;
                UpdateGothicArsenal();
            }
            if(forms)
            {
                PlaceGothic(gothicList,26,117,203,137);
                PlaceGothic(gothicDetails,410,117,205,137);
                PlaceGothic(gothicFormArt.rectTransform,230,66,164,214);
                PlaceGothic(bodyText.rectTransform,434,163,157,40);
                DarklightHUD4Bank.SetLogicalFontSize(bodyText,10);bodyText.lineSpacing=1.05f;
                UpdateGothicForm();
            }
            if(arena)
            {
                PlaceGothic(gothicHeader,192,18,256,36);
                PlaceGothic(heading.rectTransform,196,17,248,38);
                DarklightHUD4Bank.SetLogicalFontSize(heading,15);
                PlaceGothic(gothicList,64,62,512,260);
                gothicDetails.gameObject.SetActive(false);
                PlaceGothic(gothicColumnRule.rectTransform,344,74,2,236);
                PlaceGothic(bodyText.rectTransform,358,76,206,234);DarklightHUD4Bank.SetLogicalFontSize(bodyText,8);bodyText.lineSpacing=1.1f;
            }
            if(options)
            {
                PlaceGothic(gothicHeader,202,20,236,42);
                PlaceGothic(heading.rectTransform,206,20,228,40);
                PlaceGothic(gothicList,24,78,156,244);
                PlaceGothic(gothicDetails,192,78,424,244);
                bodyText.gameObject.SetActive(false);
            }
            if(panel=="Skins")
            {
                PlaceGothic(gothicHeader,22,20,596,43);
                PlaceGothic(heading.rectTransform,40,21,560,28);
                PlaceGothic(gothicDivider.rectTransform,244,46,152,10);
                PlaceGothic(gothicList,22,72,218,250);
                PlaceGothic(gothicDetails,249,72,369,250);
                skinTitle.font=menuReadingFont;
                skinDescription.font=menuReadingFont;
                skinEquipped.font=menuReadingFont;
            }

        }

        void LayoutSkinDetails(bool lockedSkin)
        {
            gothicLowerRule.gameObject.SetActive(lockedSkin);
            gothicColumnRule.gameObject.SetActive(!lockedSkin);
            PlaceGothic(gothicColumnRule.rectTransform,451,97,1,200);
            if(lockedSkin)PlaceGothic(gothicLowerRule.rectTransform,353,165,160,12);
            float center=lockedSkin?433:535;
            PlaceGothic(skinTitle.rectTransform,center-73,lockedSkin?130:105,146,26);
            PlaceGothic(skinDescription.rectTransform,center-70,lockedSkin?143:137,140,117);
            PlaceGothic(skinEquipped.rectTransform,center-73,lockedSkin?228:264,146,24);
        }

        void UpdateGothicArsenal()
        {
            if(panel!="Weapons"||gothicWeaponSelection==selection)return;
            gothicWeaponSelection=selection;
            if(EquippedCosmetic==2){
                gothicWeaponTitle.text="MARTELO RÚNICO";
                gothicWeaponArt.enabled=true;gothicWeaponArt.sprite=HammerIcon;gothicWeaponArt.material=null;
                bodyText.text="DEUS DA TROVOADA\n\nO martelo libera a descarga dourada ao tocar o chão.\n\n"+
                    lab.Input.BindingLabel("Heavy")+": GOLPE PESADO\n"+lab.Input.BindingLabel("Dodge")+": ESQUIVA ELÉTRICA";
                return;
            }
            if(selection>1)
            {
                gothicWeaponTitle.text=selection==2?"COMBOS E ESPECIAIS":"ARSENAL";
                gothicWeaponArt.enabled=false;
                bodyText.text=selection==2?"Consulte as sequências e os comandos da arma equipada.":"Volte à pausa para retomar sua campanha.";return;
            }
            gothicWeaponArt.enabled=true;int index=selection==1?2:0;
            gothicWeaponTitle.text=index==0?"KATANA":"PUNHOS / GREVAS";gothicWeaponArt.sprite=index==0?gothicKatana:WeaponIcon(weaponDefinitions[index]);gothicWeaponArt.material=null;
            bodyText.text=(index==0?"Precisão, alcance e cortes encadeados.":"Pressão corpo a corpo com socos e chutes.")+"\n\nNÍVEL DE FABIUS: "+Progress.level+"\nATAQUE: "+Progress.attack+"\nMAESTRIA: "+Progress.mastery+"\nDANO DA CAMPANHA: "+Progress.Damage.ToString("0.00")+"x\n\n"+lab.Input.BindingLabel("Light")+": LEVE   "+lab.Input.BindingLabel("Heavy")+": PESADO\nConsulte COMBOS E ESPECIAIS para os comandos.";
            if (!FormHasLightChain(Form, (DarklightWeaponId)index))
            {
                gothicWeaponTitle.text = "ESPADA MÍSTICA";
                bodyText.text = "DEUS DAS LINHAS TEMPORAIS\n\n" + lab.Input.BindingLabel("Heavy") + ": TIME SEVERANCE\n" +
                    lab.Input.BindingLabel("WeaponSpecial") + ": ESPECIAL DA ARMA\n\nConsulte COMBOS E ESPECIAIS para os comandos.";
            }
        }
        void UpdateGothicForm()
        {
            if(panel!="Transformations"||selection==gothicFormSelection)return;
            gothicFormSelection=selection;
            int form=OnlyUltimateLokiForm?(selection==1?DarklightPlayableScope.FinalForm:selection==0?0:-1):selection;
            bool selectable=form>0&&form<=DarklightPlayableScope.FinalForm;
            Sprite art=null;
            if(form==0)art=OnlyUltimateLokiForm?DarklightStoriesBank.Preview:TodayCharacterBank.StablePose(0,0,0,0);
            else if(form==1)art=gothicRuptura;
            else if(selectable)art=OnlyUltimateLokiForm?DarklightStoriesBank.Preview:null;
            if(art==null&&selectable)DarklightOfficialTransitionBank.TryPose(form,1f,out art);
            gothicFormArt.sprite=art;gothicFormArt.enabled=art!=null;
            gothicFormTitle.text=OnlyUltimateLokiForm&&selectable?"DEUS DAS LINHAS TEMPORAIS":selectable?DarklightPlayableScope.FormName(form):form==0?"NORMAL":"VOLTAR";
            gothicFormCosts.text=selectable?
                "◈  Duração mínima   "+(TransformationDuration(Progress.mastery)/60f).ToString("0.#")+" min\n◈  Custo   60 de sangue":"";
            bodyText.text=OnlyUltimateLokiForm&&selectable?"Desperta a forma definitiva do Deus das Linhas Temporais: Espada Mística e magia temporal.":
                form==1?"Libera o instinto de Fabius e aumenta o poder de combate.":
                form>1&&selectable?"Desperta o estágio final da transformação de Fabius.":
                form==0?"Retorne à forma base de Fabius.":"Voltar ao registro de Fabius.";
        }
        void BuildCredits()
        {
            heading.text=showLicenses?"LICENÇAS":"CRÉDITOS";
            bodyText.text=showLicenses?"FONTE\nPress Start 2P · CodeMan38\nSIL Open Font License\n\nEFEITOS SONOROS\nKenney, JaggedStone e Thimras\nCreative Commons CC0\n\nAUDIO-LICENSES.json":"";
            string[] sections={"CRIAÇÃO E DIREÇÃO","DESENVOLVIMENTO","ARTE EM PIXEL","FONTE","SFX (CC0)","LICENÇAS"};
            string[] credits={"Fabio","Assistido por Codex","Segredo-Varginha-Pixelart + geração assistida",
                "Press Start 2P · CodeMan38 (OFL)","Kenney, JaggedStone e Thimras","AUDIO-LICENSES.json"};
            for(int i=0;i<sections.Length;i++){creditHeadings[i].text=sections[i];creditNames[i].text=credits[i];}
            Button("CRÉDITOS",()=>{showLicenses=false;RefreshPanel();});
            Button("LICENÇAS",()=>{showLicenses=true;RefreshPanel();});
            Button("VOLTAR",()=>Open(creditsReturnPanel));
        }
        void BuildCharacterMenu()
        {
            heading.text="PERSONAGEM E REGISTRO";bodyText.text="Acompanhe Fabius, suas memorias e os recursos da campanha.\n\nSuas escolhas e os dados existentes sao preservados.";
            Button("ESTATISTICAS DA FASE",()=>Open("StageResults"));Button("TRANSFORMACOES",()=>Open("Transformations"));Button("HABILIDADES",()=>Open("Skills"));
            Button("INVENTARIO",()=>Open("Inventory"));Button("DIARIO",()=>Open("Journal"));Button("VISUAL",()=>Open("Skins"));Button("VOLTAR",()=>Open("Pause"));
        }
    }
}
