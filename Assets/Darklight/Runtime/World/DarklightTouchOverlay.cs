using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        // The touch view follows existing menu routes; it introduces no parallel menu state.
        public string TouchPanel => panel;
        public void StartTouchControlTraining(){EnterTraining();Close();}
        public void ReturnTouchControlTraining(){ExitTraining();}
        public void SelectTouchControlTraining(){Close();}
        public void ConfigureTouchMenuTargets()
        {
            if(dialogueBox!=null)
            {
                var hit=dialogueBox.GetComponent<Image>();if(hit==null)hit=dialogueBox.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
                var direct=dialogueBox.GetComponent<DarklightTouchDialogue>();if(direct==null)direct=dialogueBox.gameObject.AddComponent<DarklightTouchDialogue>();direct.Game=this;
            }
            for(int i=0;i<buttons.Count;i++)
            {
                var target=buttons[i].image.GetComponent<DarklightTouchMenuItem>();
                if(target==null)target=buttons[i].image.gameObject.AddComponent<DarklightTouchMenuItem>();
                target.Game=this;target.Index=i;buttons[i].image.raycastTarget=true;
            }
        }
        public bool TouchMenuPress(int index,Vector2 point)
        {
            if(index<0||index>=buttons.Count||!buttons[index].enabled)return false;
            selection=index;
            if(panel=="Options"&&settingsSliders.TryGetValue(index,out var row))
            {WriteAudioPointer(row,point);return true;}
            return false;
        }
        public void TouchMenuDrag(int index,Vector2 point)
        {if(panel=="Options"&&settingsSliders.TryGetValue(index,out var row))WriteAudioPointer(row,point);}
        public void TouchMenuRelease(int index,bool slider)
        {
            if(slider){FlushAudioPreferences();return;}
            if(index>=0&&index<buttons.Count&&buttons[index].enabled)Activate(index);
        }
    }

    [DefaultExecutionOrder(10000)]
    public sealed partial class DarklightTouchOverlay : MonoBehaviour
    {
        static readonly Color Ink=new(.025f,.12f,.125f,.84f);
        static readonly string[] ExtraActions={"Potion","Transform","WeaponNext","LadyAssist","Aerial","WeaponSpecial","Vampire","VampireNext","Journal"};
        static readonly string[] MapButtons={"zoomIn","zoomOut","objectiveNext","objectivePrevious"};
        static readonly string[] FootRoutes={"Light","Heavy","Dodge","Parry","Skill","Interact"},BikeRoutes={"AbyssSaw","AbyssHeavy","Dodge","AbyssDrift","AbyssBike","Interact"};
        static readonly string[] FootCaptions={"CORTE","PESADO","ESQUIVA","DEFESA","PODER","USAR"},BikeCaptions={"SERRAS","PESADO","ESQUIVA","DERRAPAR","MOTO","USAR"};
        static readonly string[] HiddenHints={"ArmaHUD","ArmaEquipada","Arma","ArmaDescricao","TrocaArma","Comandos31","TeclaAtaque","RotuloAtaque","TeclaParry","RotuloParry","TeclaEsquiva","RotuloEsquiva","MenuHUD","Consumiveis31","TeclaElixir","ElixiresHUD"};
        DarklightPixelHUD hud;Canvas canvas;RectTransform safeRoot,hudRoot,gameplay,menu,drawer;
        RectTransform move,aim,navigate,mapPan,mapCursor;DarklightTouchButton submit;
        Text drawerTitle;Font font;string lastPanel;bool drawerOpen,lastRider;
        Vector2? simulatedScreen;Rect? simulatedSafe;
        readonly Dictionary<GameObject,bool> originalHints=new();
        Vector2 oldHUDPosition;Vector3 oldHUDScale;readonly List<DarklightTouchButton> gameplayButtons=new();
        readonly Dictionary<string,RectTransform> extras=new();GameObject ownedEvents;

        public static DarklightTouchOverlay Install(DarklightPixelHUD owner,bool forceForTests=false)
        {
            if(owner==null||(!Application.isMobilePlatform&&!forceForTests))return null;
            foreach(var existing in FindObjectsByType<DarklightTouchOverlay>(FindObjectsSortMode.None))
                if(existing.hud==owner)return existing;
            var go=new GameObject("DarklightTouchOverlay",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            go.layer=5;var result=go.AddComponent<DarklightTouchOverlay>();result.Initialize(owner);return result;
        }

        public static Rect ClampSafeArea(Rect safe,Vector2 screen)
        {
            float width=Mathf.Max(1,screen.x),height=Mathf.Max(1,screen.y);
            if(safe.width<=0||safe.height<=0)return new Rect(0,0,width,height);
            float x=Mathf.Clamp(safe.xMin,0,width-1),y=Mathf.Clamp(safe.yMin,0,height-1);
            return Rect.MinMaxRect(x,y,Mathf.Clamp(safe.xMax,x+1,width),Mathf.Clamp(safe.yMax,y+1,height));
        }
        public static float TouchScale(Vector2 screen)=>Mathf.Max(.5f,Mathf.Min(screen.x,screen.y)/720f);
        public static Rect FitHUD(Rect safe)
        {
            float scale=Mathf.Min(safe.width/640f,safe.height/360f);
            Vector2 size=new(640*scale,360*scale);
            return new Rect(safe.center-size*.5f,size);
        }

        void Initialize(DarklightPixelHUD owner)
        {
            hud=owner;font=owner.pixelFont;canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=350;canvas.pixelPerfect=true;
            safeRoot=Node(transform,"SafeArea");hudRoot=owner.transform.Find("HUD640x360") as RectTransform;
            if(hudRoot!=null){oldHUDPosition=hudRoot.anchoredPosition;oldHUDScale=hudRoot.localScale;}
            if(owner.canvas.GetComponent<GraphicRaycaster>()==null)owner.canvas.gameObject.AddComponent<GraphicRaycaster>();
            if(EventSystem.current==null)
            {
                ownedEvents=new GameObject("DarklightTouchEvents",typeof(EventSystem),typeof(InputSystemUIInputModule));
                ownedEvents.transform.SetParent(transform,false);
                ownedEvents.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            gameplay=Node(safeRoot,"Gameplay");menu=Node(safeRoot,"Menu");drawer=Node(safeRoot,"ExtraActions");
            move=Stick(gameplay,"MOVER",0);aim=Stick(gameplay,"MIRAR",1);
            navigate=Stick(menu,"NAVEGAR",2);mapPan=Stick(menu,"MOVER MAPA",3);mapCursor=Stick(menu,"CURSOR",4);
            Add(gameplay,"Light","CORTE");Add(gameplay,"Heavy","PESADO");Add(gameplay,"Dodge","ESQUIVA");
            Add(gameplay,"Parry","DEFESA");Add(gameplay,"Skill","PODER");Add(gameplay,"Interact","USAR");
            var more=Button(gameplay,"Mais","MAIS",null);more.LocalAction=ToggleDrawer;gameplayButtons.Add(more);
            var back=Button(menu,"Voltar","VOLTAR","UI/Cancel");extras["back"]=back.GetComponent<RectTransform>();
            submit=Button(menu,"Confirmar","OK","UI/Submit");extras["submit"]=submit.GetComponent<RectTransform>();
            extras["zoomIn"]=Button(menu,"ZoomMais","ZOOM +","UI/MapZoomIn").GetComponent<RectTransform>();
            extras["zoomOut"]=Button(menu,"ZoomMenos","ZOOM −","UI/MapZoomOut").GetComponent<RectTransform>();
            extras["objectiveNext"]=Button(menu,"ObjetivoSeguinte","OBJ. +","UI/MapObjectiveNext").GetComponent<RectTransform>();
            extras["objectivePrevious"]=Button(menu,"ObjetivoAnterior","OBJ. −","UI/MapObjectivePrevious").GetComponent<RectTransform>();
            extras["pause"]=Button(safeRoot,"Pausa","MENU","UI/Pause").GetComponent<RectTransform>();
            extras["map"]=Button(safeRoot,"Mapa","MAPA","UI/Map").GetComponent<RectTransform>();
            var background=drawer.gameObject.AddComponent<Image>();background.color=new Color(.035f,.025f,.045f,.97f);background.raycastTarget=true;
            drawerTitle=Label(drawer,"Titulo","OUTRAS AÇÕES",16);
            string[] actions=ExtraActions;
            string[] labels={"ELIXIR","FORMA","ARMA","ALIADA","AÉREO","ESPECIAL","VAMPÍRICO","PRÓX. PODER","DIÁRIO"};
            for(int i=0;i<actions.Length;i++)extras[actions[i]]=Button(drawer,actions[i],labels[i],actions[i]).GetComponent<RectTransform>();
            var close=Button(drawer,"Fechar","FECHAR",null);close.LocalAction=ToggleDrawer;extras["close"]=close.GetComponent<RectTransform>();
            drawer.gameObject.SetActive(false);
            extras["Transform"].SetParent(gameplay,false);extras["WeaponNext"].SetParent(gameplay,false);
            InitializeControlEditor();Layout();DarklightHUD4Bank.SharpenAllTexts(transform,3);
        }
        void Add(RectTransform parent,string action,string label)=>gameplayButtons.Add(Button(parent,action,label,action));
        static RectTransform Node(Transform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.gameObject.layer=5;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;return r;
        }
        void Place(RectTransform r,float x,float y,float width,float height)
        {
            r.anchoredPosition=new Vector2(x,y);
            DarklightHUD4Bank.SetLogicalSizeDelta(r,new Vector2(width,height));
        }
        Text Label(Transform parent,string name,string text,int size)
        {
            var label=Node(parent,name).gameObject.AddComponent<Text>();label.font=font;label.text=text;label.fontSize=size;
            label.color=new Color(.97f,.89f,.73f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=9;label.resizeTextMaxSize=size;return label;
        }
        static readonly Sprite[] TouchSprites=new Sprite[18];
        // Whole painted glyphs in the compact atlas, specified from the top left.
        // The plate includes a transparent inset so the pointer target stays large.
        static readonly RectInt[] Glyphs = {
            new(55,70,266,266), new(340,76,264,264), new(635,65,264,264), new(930,70,264,264),
            new(60,355,264,264), new(346,357,264,264), new(630,366,264,264), new(930,359,264,264),
            new(58,646,264,264), new(347,639,264,264), new(635,647,264,264), new(930,648,264,264)
        };
        internal static Sprite TouchArt(int id)
        {
            if(id is 1 or 2 || id<0 || id>=TouchSprites.Length)return null;
            if(TouchSprites[id]!=null)return TouchSprites[id];
            var sheet=DarklightDeliveryAssets.Load<Texture2D>("Darklight/HUD/TouchIcons");
            if(sheet==null||sheet.width!=1254||sheet.height!=1254)return null;
            RectInt box = id switch {
                0 => new RectInt(922,918,276,276),
                3 => new RectInt(40,918,300,300),
                4 => new RectInt(654,945,228,228),
                5 => new RectInt(339,918,282,282),
                _ => Glyphs[id-6]
            };
            var rect=new Rect(box.x,sheet.height-box.yMax,box.width,box.height);
            var sprite=Sprite.Create(sheet,rect,Vector2.one*.5f,id==0?280:100,0,SpriteMeshType.FullRect,
                id==0?new Vector4(82,82,82,82):Vector4.zero);
            sprite.name=sheet.name+"-"+id;
            return TouchSprites[id]=sprite;
        }

        DarklightTouchButton Button(Transform parent,string name,string label,string action)
        {
            var rect=Node(parent,name);var image=rect.gameObject.AddComponent<DarklightTouchPlate>();image.color=Ink;
            image.Command=action??name;
            image.sprite=null;
            if(image.sprite!=null){image.type=Image.Type.Sliced;image.color=new Color(.73f,.76f,.76f,.72f);}
            int slot=name switch{
                "Light"=>0,"Heavy"=>1,"Dodge"=>2,"Parry"=>3,"Skill"=>4,"Interact"=>5,
                "Mais"=>6,"Mapa"=>7,"Pausa"=>8,"Potion"=>9,"Journal"=>10,"Voltar"=>11,_=>-1
            };
            Image controlIcon=null;
            bool compact=parent==gameplay||parent==safeRoot;
            if(slot>=0)
            {
                var icon=Node(rect,"Icon");
                icon.anchorMin=icon.anchorMax=new Vector2(.5f,compact ? .5f : .60f);
                icon.pivot=Vector2.one*.5f;
                icon.sizeDelta=Vector2.one*(compact?(slot==7||slot==8?32:48):32);
                var glyph=icon.gameObject.AddComponent<Image>();
                glyph.sprite=TouchArt(slot+6);glyph.raycastTarget=false;
                glyph.enabled=glyph.sprite!=null;
                controlIcon=glyph;
            }
            var control=rect.gameObject.AddComponent<DarklightTouchButton>();control.Action=action;control.Face=image;control.Icon=controlIcon;
            var text=Label(rect,"Label",label,12);text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=new Vector2(3,5);text.rectTransform.offsetMax=new Vector2(-3,-5);
            if(slot>=0&&!compact)
            {
                text.rectTransform.anchorMax=Vector2.right;
                text.rectTransform.offsetMin=new Vector2(3,slot==7||slot==8?7:10);
                text.rectTransform.offsetMax=new Vector2(-3,slot==7||slot==8?21:28);
                text.resizeTextMaxSize=slot==7||slot==8?10:11;
            }
            control.Caption=text;
            text.enabled=!compact||controlIcon==null||!controlIcon.enabled;
            return control;
        }
        RectTransform Stick(Transform parent,string label,int axis)
        {
            var rect=Node(parent,label);var image=rect.gameObject.AddComponent<DarklightTouchPlate>();image.color=new Color(.025f,.10f,.11f,.53f);
            image.Round=true;
            image.sprite=null;
            if(image.sprite!=null)image.color=new Color(1,1,1,.62f);
            var knob=Node(rect,"Thumb");knob.anchorMin=knob.anchorMax=knob.pivot=Vector2.one*.5f;knob.sizeDelta=new Vector2(48,48);
            var thumb=knob.gameObject.AddComponent<DarklightTouchPlate>();thumb.Round=true;thumb.color=new Color(.1f,.54f,.45f,.76f);thumb.raycastTarget=false;
            thumb.sprite=null;thumb.Command="Gem";
            if(thumb.sprite!=null)thumb.color=Color.white;
            var text=Label(rect,"Label",label,11);text.enabled=axis>=2;Place(text.rectTransform,0,axis==1?20:29,axis==1?140:180,18);
            var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=Color.black;
            var stick=rect.gameObject.AddComponent<DarklightTouchStick>();stick.Axis=axis;stick.Knob=knob;return rect;
        }
        void ToggleDrawer(){DarklightMobileInput.Current?.ReleaseAll();drawerOpen=!drawerOpen;drawer.gameObject.SetActive(drawerOpen);}
        void LateUpdate()
        {
            if(hud==null){Destroy(gameObject);return;}
            string panel=DarklightCampaign.Instance?.TouchPanel??(hud.lab.Paused?"Pause":"");
            if(DarklightCampaign.Instance?.CinemaPlaying==true)return;
            HandleAndroidBack();
            bool playing=panel==""&&!hud.lab.Paused&&!EditingControls;
            if(trainingTest&&hud.lab.Paused&&!EditingControls)ReturnFromTrainingTest();
            if(lastPanel!=panel){DarklightMobileInput.Current?.ReleaseAll();drawerOpen=false;drawer.gameObject.SetActive(false);lastPanel=panel;}
            DarklightCampaign.Instance?.ConfigureTouchMenuTargets();
            gameplay.gameObject.SetActive(playing);menu.gameObject.SetActive(!playing);
            bool map=panel=="Map"&&!DarklightCampaign.Instance.SettingsOpen0662&&!EditingControls;
            navigate.gameObject.SetActive(false);extras["submit"].gameObject.SetActive(false);extras["back"].gameObject.SetActive(false);mapPan.gameObject.SetActive(map);mapCursor.gameObject.SetActive(map);
            foreach(string key in MapButtons)extras[key].gameObject.SetActive(map);
            submit.Action=panel=="Dialogue"?"UI/DialogueAdvance":"UI/Submit";
            bool rider=DarklightCampaign.Instance?.AbyssRider?.Active==true;
            if(rider!=lastRider){DarklightMobileInput.Current?.ReleaseAll();lastRider=rider;}
            string[] routes=rider?BikeRoutes:FootRoutes;
            bool hammer=DarklightCampaign.Instance?.EquippedCosmetic==2&&!rider;
            string[] captions=rider?BikeCaptions:FootCaptions;
            for(int i=0;i<routes.Length;i++)
            {
                var button=gameplayButtons[i];
                button.Action=routes[i];
                bool contextual=rider && routes[i]!=FootRoutes[i];
                if(button.Icon!=null){
                    var icon=hammer&&i==1?DarklightCampaign.HammerIcon:TouchArt(i+6);
                    if(button.Icon.sprite!=icon)button.Icon.sprite=icon;
                    button.Icon.enabled=!contextual&&button.Icon.sprite!=null;
                    button.Icon.preserveAspect=true;
                }
                button.Caption.enabled=contextual||button.Icon==null||!button.Icon.enabled;
                if(button.Caption.text!=captions[i])button.Caption.text=captions[i];
            }
            UpdateControlStates();
            Layout();
        }
        Vector2 informationalSafeExtension;
        public static Vector2 InformationalSafeExtension => active!=null&&active.isActiveAndEnabled?active.informationalSafeExtension:Vector2.zero;
        void Layout()
        {
            Vector2 screen=simulatedScreen??new Vector2(Screen.width,Screen.height);Rect safe=ClampSafeArea(simulatedSafe??Screen.safeArea,screen);
            float scale=TouchScale(screen);canvas.scaleFactor=scale;
            Place(safeRoot,safe.x/scale,safe.y/scale,safe.width/scale,safe.height/scale);
            float w=safeRoot.sizeDelta.x,h=safeRoot.sizeDelta.y;bool portrait=h>w;
            Place(gameplay,0,0,w,h);Place(menu,0,0,w,h);
            Place(move,24,24,180,180);
            Place(navigate,24,24,180,180);Place(mapPan,24,24,180,180);Place(mapCursor,w-204,220,180,180);
            bool hammer=DarklightCampaign.Instance?.EquippedCosmetic==2 && DarklightCampaign.Instance?.AbyssRider?.Active!=true;
            Place(aim,portrait?24:w-590,portrait?230:24,140,140);
            // Semicircle: primary under the thumb, defense/dodge immediately inside it.
            Vector2[] centers={new(w-100,132),new(w-100,275),new(w-235,76),new(w-235,210),new(w-370,86),new(w-370,215),new(w-370,340)};
            float[] sizes={128,108,112,104,104,96,80};
            for(int i=0;i<gameplayButtons.Count;i++)
                Place(gameplayButtons[i].GetComponent<RectTransform>(),centers[i].x-sizes[i]*.5f,centers[i].y-sizes[i]*.5f,sizes[i],sizes[i]);
            Place(extras["Transform"],w-274,299,80,80);Place(extras["WeaponNext"],w-172,354,76,76);
            gameplayButtons[0].gameObject.SetActive(!hammer);gameplayButtons[4].gameObject.SetActive(!hammer);
            Place(extras["back"],w-218,24,88,88);Place(extras["submit"],w-112,24,88,88);
            // The minimap is inside the centered 16:9 HUD even on ultrawide phones.
            // Convert that right edge back to safe-root units before placing buttons.
            float hudRight = safe.width / scale;
            float mapReservation=(120f*.8f*Mathf.Clamp(DarklightSettings0662.Current.map,.75f,1.25f)+8)*FitHUD(safe).width/640f/scale;
            float panelEdge = portrait ? w - 16 : hudRight - mapReservation - 4;
            Place(extras["pause"],panelEdge-80,h-80,80,64);Place(extras["map"],panelEdge-172,h-80,80,64);
            extras["pause"].gameObject.SetActive(gameplay.gameObject.activeSelf);extras["map"].gameObject.SetActive(gameplay.gameObject.activeSelf);
            Place(extras["zoomOut"],w-218,130,88,68);Place(extras["zoomIn"],w-112,130,88,68);
            Place(extras["objectivePrevious"],w*.5f-94,24,88,68);Place(extras["objectiveNext"],w*.5f+6,24,88,68);
            float dw=Mathf.Min(600,w-32),dh=440;Place(drawer,(w-dw)*.5f,Mathf.Max(16,(h-dh)*.5f),dw,dh);
            Place(drawerTitle.rectTransform,16,dh-52,dw-32,32);
            string[] actions=ExtraActions;
            float cell=(dw-48)/3;
            int slot=0;
            for(int i=0;i<actions.Length;i++)
            {
                if(actions[i]=="Transform"||actions[i]=="WeaponNext")continue;
                var control=extras[actions[i]];
                bool visible=!hammer || actions[i]=="Potion" || actions[i]=="LadyAssist" || actions[i]=="Journal";
                control.gameObject.SetActive(visible);
                Place(control,16+(slot%3)*(cell+8),dh-156-(slot/3)*92,cell,80);
                slot++;
            }
            Place(extras["close"],dw-128,12,112,54);
            ApplyControlProfile(w,h,hammer);
            LayoutControlEditor(w,h);
            // Stretched labels need fresh anchor compensation after their parent resizes.
            DarklightHUD4Bank.RefreshTextLayouts(transform);
            if(hudRoot!=null)
            {
                Rect hudSafe=safe;

                Rect fitted=FitHUD(hudSafe);
                informationalSafeExtension=new Vector2((safe.width/fitted.width-1)*320,(safe.height/fitted.height-1)*180);
                DarklightCampaign.Instance?.ApplyInformationalHUDScale();
                float hudScale=Mathf.Max(.001f,hud.canvas.scaleFactor);
                hudRoot.localScale=Vector3.one*(fitted.width/(640*hudScale));
                hudRoot.anchoredPosition=(fitted.center-screen*.5f)/hudScale;
                foreach(string name in HiddenHints)
                {
                    var item=hudRoot.Find(name);if(item==null)continue;
                    if(!originalHints.ContainsKey(item.gameObject))originalHints.Add(item.gameObject,item.gameObject.activeSelf);
                    item.gameObject.SetActive(false);
                }
            }
        }
        void CancelPointers()
        {
            DarklightMobileInput.Current?.ReleaseAll();
            foreach(var button in GetComponentsInChildren<DarklightTouchButton>(true))button.Cancel();
            foreach(var stick in GetComponentsInChildren<DarklightTouchStick>(true))stick.Cancel();
        }
        void OnApplicationFocus(bool focused){if(!focused)CancelPointers();}
        void OnApplicationPause(bool paused){if(paused)CancelPointers();}
        void OnDisable()
        {
            CancelPointers();
            if(hudRoot!=null){hudRoot.anchoredPosition=oldHUDPosition;hudRoot.localScale=oldHUDScale;}
            foreach(var pair in originalHints)if(pair.Key!=null)pair.Key.SetActive(pair.Value);
        }
        public void SimulateLayoutForTests(Vector2 screen,Rect safe){simulatedScreen=screen;simulatedSafe=safe;Layout();}
    }

    internal sealed class DarklightTouchPlate : Image
    {
        public bool Round;
        public string Command;
        public bool Pressed;
        // Pixel-aligned metal, a narrow bevel and small inset emeralds share one mesh.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(sprite!=null){base.OnPopulateMesh(mesh);return;}
            mesh.Clear();Rect r=GetPixelAdjustedRect();if(r.width<10||r.height<10)return;
            if(Command=="Gem"){Gem(mesh,r.center,Mathf.Min(r.width,r.height)*.43f);return;}
            Color shade=new(.035f,.045f,.06f,.94f);
            Color gold=new(.63f,.47f,.23f,.91f);
            Ring(mesh,r,0,2,shade);
            Ring(mesh,r,2,4,gold);
            Ring(mesh,r,4,5,new Color(.95f,.77f,.42f,.94f));
            Ring(mesh,r,5,7,new Color(.08f,.14f,.17f,.88f));
            Ring(mesh,r,7,8,Pressed?new Color(.1f,.8f,.57f,.95f):new Color(.18f,.3f,.31f,.7f));
            int start=mesh.currentVertCount;
            Color fill=Round?new Color(.015f,.075f,.08f,.18f):Pressed?new Color(.025f,.25f,.20f,.66f):color;
            mesh.AddVert(r.center,fill,Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddVert(Corner(r,8,i),fill,Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%8);
            if(Round)
            {
                float x=r.width*.5f-4,y=r.height*.5f-4;
                for(int i=0;i<4;i++){
                    var at=r.center+(i switch{0=>Vector2.up*y,1=>Vector2.right*x,2=>Vector2.down*y,_=>Vector2.left*x});
                    Diamond(mesh,at,8,new Color(.53f,.37f,.15f,.96f));
                    Diamond(mesh,at,4,new Color(.14f,.66f,.43f,.94f));
                }
            }
            else if(r.width>=64&&r.height>=64)
            {
                float x=r.width*.5f-10,y=r.height*.5f-10;
                foreach(var side in new[]{new Vector2(-x,y),new Vector2(x,y),new Vector2(-x,-y),new Vector2(x,-y)}){
                    Diamond(mesh,r.center+side,4,shade);
                    Diamond(mesh,r.center+side,2,new Color(.08f,.64f,.44f,.96f));
                }
            }
            // A short highlight along the upper bevel retains a hand-worked metal edge.
            float hw=r.width*.32f;
            Quad(mesh,new Rect(Mathf.Round(r.center.x-hw),Mathf.Round(r.yMax-4),Mathf.Round(hw*2),1),new Color(1,.86f,.55f,.7f));
        }
        static void Quad(VertexHelper m,Rect r,Color c)
        {
            int i=m.currentVertCount;
            m.AddVert(new Vector2(r.xMin,r.yMin),c,Vector2.zero);m.AddVert(new Vector2(r.xMax,r.yMin),c,Vector2.zero);
            m.AddVert(new Vector2(r.xMax,r.yMax),c,Vector2.zero);m.AddVert(new Vector2(r.xMin,r.yMax),c,Vector2.zero);
            m.AddTriangle(i,i+1,i+2);m.AddTriangle(i,i+2,i+3);
        }
        static void Diamond(VertexHelper m,Vector2 p,float radius,Color c)
        {
            int k=m.currentVertCount;
            m.AddVert(p+Vector2.up*radius,c,Vector2.zero);m.AddVert(p+Vector2.right*radius,c,Vector2.zero);
            m.AddVert(p+Vector2.down*radius,c,Vector2.zero);m.AddVert(p+Vector2.left*radius,c,Vector2.zero);
            m.AddTriangle(k,k+1,k+2);m.AddTriangle(k,k+2,k+3);
        }
        static void Gem(VertexHelper m,Vector2 p,float radius)
        {
            Diamond(m,p,radius,new Color(.04f,.1f,.1f,.96f));
            Diamond(m,p,radius-3,new Color(.65f,.48f,.24f,.95f));
            Diamond(m,p,radius-5,new Color(.01f,.40f,.29f,.93f));
            Diamond(m,p+new Vector2(-radius*.15f,radius*.15f),radius*.48f,new Color(.08f,.72f,.48f,.94f));
            Quad(m,new Rect(p.x-radius*.3f,p.y+radius*.1f,Mathf.Max(2,radius*.2f),2),new Color(.65f,1f,.83f,.96f));
        }

        Vector2 Corner(Rect r,float margin,int i)
        {
            float x=Mathf.Round(r.width*.5f-margin),y=Mathf.Round(r.height*.5f-margin);
            float cut=Round?.58f*Mathf.Min(x,y):Mathf.Min(12,Mathf.Min(x,y)*.35f);
            return new Vector2(Mathf.Round(r.center.x),Mathf.Round(r.center.y))+(i switch {
                0=>new Vector2(-x+cut,y),1=>new Vector2(x-cut,y),
                2=>new Vector2(x,y-cut),3=>new Vector2(x,-y+cut),
                4=>new Vector2(x-cut,-y),5=>new Vector2(-x+cut,-y),
                6=>new Vector2(-x,-y+cut),_=>new Vector2(-x,y-cut)
            });
        }
        void Ring(VertexHelper m,Rect r,float outer,float inner,Color tint)
        {
            int first=m.currentVertCount;
            for(int i=0;i<8;i++)
            {
                m.AddVert(Corner(r,outer,i),tint,Vector2.zero);
                m.AddVert(Corner(r,inner,i),tint,Vector2.zero);
            }
            for(int i=0;i<8;i++)
            {
                int a=first+2*i,b=first+2*((i+1)%8);
                m.AddTriangle(a,b,b+1);m.AddTriangle(a,b+1,a+1);
            }
        }
    }

    public sealed class DarklightTouchButton : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        internal Image Icon;
        internal Text Caption;
        public string Action;public Image Face;public System.Action LocalAction;
        public bool Available=true;
        public float Cooldown;
        internal Text StateCaption;
        static float lastVibration;
        internal static void Vibrate()
        {
            if(!Application.isMobilePlatform||!DarklightSettings0662.Current.vibration||Time.unscaledTime-lastVibration<.065f)return;
            lastVibration=Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator=activity.Call<AndroidJavaObject>("getSystemService","vibrator");
                if(vibrator==null||!vibrator.Call<bool>("hasVibrator"))return;
                using var build=new AndroidJavaClass("android.os.Build$VERSION");
                if(build.GetStatic<int>("SDK_INT")>=26)
                {
                    using var effects=new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect=effects.CallStatic<AndroidJavaObject>("createOneShot",12L,-1);
                    vibrator.Call("vibrate",effect);
                }
                else vibrator.Call("vibrate",12L);
            }
            catch(AndroidJavaException) { }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
        readonly HashSet<int> pointers=new();
        public void OnPointerDown(PointerEventData data)
        {
            if(DarklightTouchOverlay.EditingControls||!Available||!pointers.Add(data.pointerId))return;
            Vibrate();
            SetPressed(true);
            if(LocalAction!=null)LocalAction();else DarklightMobileInput.Current?.Press(Action,data.pointerId);
        }
        public void OnPointerUp(PointerEventData data)=>Release(data.pointerId);
        public void OnPointerExit(PointerEventData data)=>Release(data.pointerId);
        void SetPressed(bool down)
        {
            if(Face is DarklightTouchPlate plate){plate.Pressed=down;plate.SetVerticesDirty();}
            if(Face.sprite!=null)
            {
                Face.color=down?new Color(.62f,.86f,.76f,.96f):new Color(.73f,.76f,.76f,.72f);
                if(Icon!=null)Icon.rectTransform.anchoredPosition=down?Vector2.down*3:Vector2.zero;
            }
            else Face.color=down?new Color(.08f,.4f,.32f,.96f):new Color(.025f,.12f,.125f,.84f);
        }
        void Release(int pointer){if(!pointers.Remove(pointer))return;DarklightMobileInput.Current?.Release(pointer);if(pointers.Count==0)SetPressed(false);}
        public void Cancel(){foreach(int pointer in pointers)DarklightMobileInput.Current?.Release(pointer);pointers.Clear();if(Face!=null)SetPressed(false);}
        void OnDisable()=>Cancel();
    }
    public sealed class DarklightTouchStick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public int Axis;public RectTransform Knob;int pointer=int.MinValue;
        public float Deadzone=.16f;public bool Floating;
        Vector2 origin;
        public static Vector2 ApplyDeadzone(Vector2 value,float deadzone)=>value.magnitude<Mathf.Clamp(deadzone,.05f,.6f)?Vector2.zero:Vector2.ClampMagnitude(value,1);
        public void OnPointerDown(PointerEventData data)
        {
            if(DarklightTouchOverlay.EditingControls||pointer!=int.MinValue)return;
            pointer=data.pointerId;var rect=(RectTransform)transform;origin=rect.rect.center;
            if(Floating&&RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,data.position,data.pressEventCamera,out var local))origin=local;
            OnDrag(data);
        }
        public void OnDrag(PointerEventData data)
        {
            if(data.pointerId!=pointer)return;
            var rect=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,data.position,data.pressEventCamera,out var local))return;
            Vector2 value=Vector2.ClampMagnitude((local-origin)/(Mathf.Min(rect.rect.width,rect.rect.height)*.36f),1);
            value=ApplyDeadzone(value,Deadzone);
            Knob.anchoredPosition=origin-rect.rect.center+value*(Mathf.Min(rect.rect.width,rect.rect.height)*.3f);
            var input=DarklightMobileInput.Current;if(input==null)return;
            if(Axis==0)input.SetMove(pointer,value);else if(Axis==1)input.SetAim(pointer,value);
            else if(Axis==2)input.SetNavigate(pointer,value);else if(Axis==3)input.SetMapPan(pointer,value);else input.SetMapCursor(pointer,value);
        }
        public void OnPointerUp(PointerEventData data){if(data.pointerId==pointer)Clear();}
        void Clear(){if(pointer!=int.MinValue)DarklightMobileInput.Current?.Release(pointer);pointer=int.MinValue;if(Knob!=null)Knob.anchoredPosition=Vector2.zero;}
        public void Cancel()=>Clear();
        void OnDisable()=>Clear();
    }
    public sealed class DarklightTouchDialogue : MonoBehaviour,IPointerClickHandler
    {
        public DarklightCampaign Game;
        public void OnPointerClick(PointerEventData data)
        {
            if(!DarklightTouchOverlay.EditingControls&&Game.TouchPanel=="Dialogue")Game.AdvanceDialogue();
        }
    }
    public sealed class DarklightTouchMenuItem : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler,IScrollHandler
    {
        public DarklightCampaign Game;public int Index;int pointer=int.MinValue;bool slider,scrolled;Vector2 start;
        public void OnPointerDown(PointerEventData data)
        {if(DarklightTouchOverlay.EditingControls||Game.SettingsOpen0662||pointer!=int.MinValue)return;pointer=data.pointerId;start=data.position;scrolled=false;slider=Game.TouchMenuPress(Index,data.position);}
        public void OnDrag(PointerEventData data)
        {
            if(data.pointerId!=pointer)return;
            if(slider)Game.TouchMenuDrag(Index,data.position);
            else if(Vector2.Distance(start,data.position)>12){scrolled=true;Game.TouchMenuScroll(data.delta);}
        }
        public void OnScroll(PointerEventData data){if(!Game.SettingsOpen0662&&!DarklightTouchOverlay.EditingControls)Game.TouchMenuScroll(data.scrollDelta*32);}
        public void OnPointerUp(PointerEventData data)
        {
            if(data.pointerId!=pointer)return;pointer=int.MinValue;
            if(!scrolled&&(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,data.position,data.pressEventCamera)||slider))Game.TouchMenuRelease(Index,slider);
        }
        void OnDisable(){pointer=int.MinValue;slider=false;}
    }
}
