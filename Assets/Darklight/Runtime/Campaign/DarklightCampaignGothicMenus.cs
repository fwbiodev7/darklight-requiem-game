using UnityEngine;
using UnityEngine.UI;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        RectTransform gothicOuter,gothicList,gothicDetails,gothicHeader,gothicFooter;
        DarklightHUDDiamond gothicGem;
        Image gothicDivider, gothicFormArt;
        Sprite gothicKatana, gothicRuptura;
        int gothicFormSelection=-1;
        string creditsReturnPanel="Main";
        bool showLicenses;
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
            gothicFormArt=ImageAt(menuRoot,"FormaEmExibicao",220,104,168,201,null);gothicFormArt.preserveAspect=true;gothicFormArt.material=null;
            gothicKatana=DarklightCrimsonMenu.Artwork("Katana");gothicRuptura=DarklightCrimsonMenu.Artwork("Ruptura");
            gothicWeaponTitle=TextAt(menuRoot,"NomeDoEquipamento",332,104,272,18,8);gothicWeaponTitle.alignment=TextAnchor.MiddleCenter;
            gothicWeaponArt=ImageAt(menuRoot,"EquipamentoDoArsenal",388,126,160,86,null);gothicWeaponArt.preserveAspect=true;
        }
        static void PlaceGothic(RectTransform r,float x,float y,float w,float h)
        {r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        void LayoutGothicMenuChrome()
        {
            bool visible=panel!="Death"&&panel!="Dialogue"&&panel!=""&&panel!="Loading",main=panel=="Main",pause=panel=="Pause";
            gothicOuter.gameObject.SetActive(visible&&!main);gothicFooter.gameObject.SetActive(visible&&!main&&!pause);
            gothicFormArt.gameObject.SetActive(visible&&panel=="Transformations");
            if(panel!="Transformations")gothicFormSelection=-1;
            gothicDivider.gameObject.SetActive(visible);
            gothicHeader.gameObject.SetActive(visible&&!main&&!pause);gothicList.gameObject.SetActive(visible&&!main&&!pause);
            gothicDetails.gameObject.SetActive(visible&&!main&&!pause);gothicGem.gameObject.SetActive(visible&&!main);
            gothicWeaponArt.gameObject.SetActive(visible&&panel=="Weapons");gothicWeaponTitle.gameObject.SetActive(visible&&panel=="Weapons");if(!visible)return;
            if(panel!="Weapons")gothicWeaponSelection=-1;
            menuRoot.Find("Moldura").gameObject.SetActive(false);menuRoot.anchoredPosition=Vector2.zero;menuRoot.sizeDelta=new Vector2(640,360);
            PlaceGothic(gothicOuter,pause?190:8,pause?21:8,pause?260:624,pause?299:344);
            gothicOuter.GetComponent<Image>().fillCenter=pause;
            PlaceGothic(gothicDivider.rectTransform,main?264:244,main?106:pause?90:61,main?112:152,10);
            bool options=panel=="Options";PlaceGothic(gothicList,20,90,options?190:286,240);PlaceGothic(gothicDetails,options?224:318,90,options?396:302,240);
            PlaceGothic(gothicGem.rectTransform,316,pause?28:14,8,12);
            heading.alignment=TextAnchor.MiddleCenter;heading.horizontalOverflow=HorizontalWrapMode.Wrap;heading.verticalOverflow=VerticalWrapMode.Truncate;heading.fontSize=pause?10:11;
            PlaceGothic(heading.rectTransform,pause?190:40,pause?65:29,pause?260:560,28);
            menuFooter.horizontalOverflow=HorizontalWrapMode.Wrap;menuFooter.verticalOverflow=VerticalWrapMode.Truncate;PlaceGothic(menuFooter.rectTransform,32,338,504,10);menuFooter.fontSize=4;
            gameLogo.gameObject.SetActive((main||pause)&&gameLogo.sprite!=null);PlaceGothic(gameLogo.rectTransform,pause?259:211,pause?26:18,pause?122:218,pause?40:73);
            menuTagline.alignment=TextAnchor.MiddleCenter;PlaceGothic(menuTagline.rectTransform,190,92,260,12);
            if(main&&menuSave!=null)PlaceGothic(menuSave.rectTransform,22,17,176,9);
            else if(!pause&&panel!="Skins")
            {
                PlaceGothic(bodyText.rectTransform,options?244:332,110,options?350:272,204);bodyText.fontSize=6;bodyText.lineSpacing=1.3f;
                bodyText.horizontalOverflow=HorizontalWrapMode.Wrap;bodyText.verticalOverflow=VerticalWrapMode.Truncate;
            }
            if(pause){PlaceGothic(menuRoot.Find("ContextoDaFase") as RectTransform,190,297,260,18);PlaceGothic(pauseLocation.rectTransform,198,299,244,14);pauseLocation.fontSize=4;pauseLocation.lineSpacing=1;}
            if(panel=="Skins")
            {
                PlaceGothic(skinPreview.rectTransform,332,108,112,182);PlaceGothic(skinDescription.rectTransform,456,116,148,154);
                skinDescription.fontSize=5;skinDescription.lineSpacing=1.3f;skinDescription.verticalOverflow=VerticalWrapMode.Truncate;
                PlaceGothic(skinEquipped.rectTransform,332,296,272,16);skinEquipped.fontSize=5;
            }
            if(panel=="Weapons"){PlaceGothic(bodyText.rectTransform,336,220,264,98);bodyText.fontSize=5;UpdateGothicArsenal();}
            if(panel=="Transformations")
            {
                PlaceGothic(gothicList,24,133,198,129);PlaceGothic(gothicDetails,393,122,222,160);
                PlaceGothic(bodyText.rectTransform,406,140,195,128);UpdateGothicForm();
            }
            if(panel=="Credits")
            {
                PlaceGothic(gothicList,24,87,178,102);PlaceGothic(gothicDetails,228,87,363,231);
                PlaceGothic(bodyText.rectTransform,244,104,331,202);bodyText.alignment=TextAnchor.UpperCenter;bodyText.fontSize=6;
            }
            if(panel=="LoadGames")
            {
                gothicList.gameObject.SetActive(false);PlaceGothic(gothicDetails,313,121,202,123);
                PlaceGothic(bodyText.rectTransform,325,132,177,103);bodyText.fontSize=5;
            }
            if(font.material.mainTexture!=null)font.material.mainTexture.filterMode=FilterMode.Point;
        }
        void UpdateGothicArsenal()
        {
            if(panel!="Weapons"||gothicWeaponSelection==selection)return;
            gothicWeaponSelection=selection;
            if(selection>1)
            {
                gothicWeaponTitle.text=selection==2?"COMBOS E ESPECIAIS":"ARSENAL";
                gothicWeaponArt.enabled=false;
                bodyText.text=selection==2?"Consulte as sequências e os comandos da arma equipada.":"Volte à pausa para retomar sua campanha.";return;
            }
            gothicWeaponArt.enabled=true;int index=selection==1?2:0;
            gothicWeaponTitle.text=index==0?"KATANA":"PUNHOS / GREVAS";gothicWeaponArt.sprite=index==0?gothicKatana:WeaponIcon(weaponDefinitions[index]);gothicWeaponArt.material=null;
            bodyText.text=(index==0?"Precisao, alcance e cortes encadeados.":"Pressao corpo a corpo com socos e chutes.")+"\n\nNIVEL DE FABIUS: "+Progress.level+"\nATAQUE: "+Progress.attack+"  MAESTRIA: "+Progress.mastery+"\nDANO DA CAMPANHA: "+Progress.Damage.ToString("0.00")+"x\n\n"+lab.Input.BindingLabel("Light")+": LEVE   "+lab.Input.BindingLabel("Heavy")+": PESADO\nConsulte COMBOS E ESPECIAIS para os comandos.";
        }
        void UpdateGothicForm()
        {
            if(panel!="Transformations"||selection==gothicFormSelection)return;
            gothicFormSelection=selection;
            int form=selection;
            bool selectable=form>0&&form<=DarklightPlayableScope.FinalForm;
            Sprite art=null;
            if(form==1)art=gothicRuptura;
            else if(selectable)DarklightOfficialTransitionBank.TryPose(form,1f,out art);
            gothicFormArt.sprite=art;gothicFormArt.enabled=art!=null;
            bodyText.text=selectable?DarklightPlayableScope.FormName(form)+"\n\n"+
                (Progress.preferredForm==form?"FORMA EQUIPADA":"DISPONÍVEL")+"\n\n"+
                lab.Input.BindingLabel("Transform")+" para transformar ou voltar ao normal.\n\nCusto: 60 de sangue.\nDuração: "+TransformationDuration(Progress.mastery).ToString("0")+" s."
                :form==0?"NORMAL\n\nRetorne à forma base de Fabius.":"Voltar ao registro de Fabius.";
        }
        void BuildCredits()
        {
            heading.text=showLicenses?"LICENÇAS":"CRÉDITOS";
            bodyText.text=showLicenses?"FONTE\nPress Start 2P · CodeMan38\nSIL Open Font License\n\nEFEITOS SONOROS\nKenney, JaggedStone e Thimras\nCreative Commons CC0\n\nManifesto: AUDIO-LICENSES.json":
                "CRIAÇÃO E DIREÇÃO\nFábio\n\nDESENVOLVIMENTO\nAssistido por Codex\n\nARTE EM PIXEL\nSegredo-Varginha-Pixelart + geração assistida\n\nFONTE\nPress Start 2P · CodeMan38\n\nMÚSICA PESSOAL\nHIM e Metallica\n\ndevfabio.vercel.app";
            Button("CRÉDITOS",()=>{showLicenses=false;RefreshPanel();});
            Button("LICENÇAS",()=>{showLicenses=true;RefreshPanel();});
            Button("VOLTAR",()=>Open(creditsReturnPanel));
        }
        void BuildCharacterMenu()
        {
            heading.text="PERSONAGEM E REGISTRO";bodyText.text="Acompanhe Fabius, suas memorias e os recursos da campanha.\n\nSuas escolhas e os dados existentes sao preservados.";
            Button("ESTATISTICAS DA FASE",()=>Open("StageResults"));Button("TRANSFORMACOES",()=>Open("Transformations"));Button("HABILIDADES",()=>Open("Skills"));
            Button("INVENTARIO",()=>Open("Inventory"));Button("DIARIO",()=>Open("Journal"));Button("DARK RESONANCE",()=>Open("MP3"));Button("VISUAL",()=>Open("Skins"));Button("VOLTAR",()=>Open("Pause"));
        }
    }
}
