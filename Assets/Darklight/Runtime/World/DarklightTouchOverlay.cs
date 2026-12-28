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
        public void ConfigureTouchMenuTargets()
        {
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
    public sealed class DarklightTouchOverlay : MonoBehaviour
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
            string[] labels={"ELIXIR","FORMA","TROCAR ARMA","ALIADA","AÉREO","ESPECIAL","VAMPÍRICO","PRÓX. PODER","DIÁRIO"};
            for(int i=0;i<actions.Length;i++)extras[actions[i]]=Button(drawer,actions[i],labels[i],actions[i]).GetComponent<RectTransform>();
            var close=Button(drawer,"Fechar","FECHAR",null);close.LocalAction=ToggleDrawer;extras["close"]=close.GetComponent<RectTransform>();
            drawer.gameObject.SetActive(false);Layout();
        }
        void Add(RectTransform parent,string action,string label)=>gameplayButtons.Add(Button(parent,action,label,action));
        static RectTransform Node(Transform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.gameObject.layer=5;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;return r;
        }
        static void Place(RectTransform r,float x,float y,float width,float height)
        {r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,height);}
        Text Label(Transform parent,string name,string text,int size)
        {
            var label=Node(parent,name).gameObject.AddComponent<Text>();label.font=font;label.text=text;label.fontSize=size;
            label.color=new Color(.97f,.89f,.73f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Truncate;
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
            image.sprite=TouchArt(0);
            if(image.sprite!=null){image.type=Image.Type.Sliced;image.color=new Color(1,1,1,.74f);}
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
            image.sprite=TouchArt(axis==1||axis==4?5:3);
            if(image.sprite!=null)image.color=new Color(1,1,1,.62f);
            var knob=Node(rect,"Thumb");knob.anchorMin=knob.anchorMax=knob.pivot=Vector2.one*.5f;knob.sizeDelta=new Vector2(48,48);
            var thumb=knob.gameObject.AddComponent<DarklightTouchPlate>();thumb.Round=true;thumb.color=new Color(.1f,.54f,.45f,.76f);thumb.raycastTarget=false;
            thumb.sprite=TouchArt(4);
            if(thumb.sprite!=null)thumb.color=Color.white;
            var text=Label(rect,"Label",label,11);text.enabled=axis>=2||image.sprite==null;Place(text.rectTransform,0,axis==1?20:29,axis==1?140:180,18);
            var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=Color.black;
            var stick=rect.gameObject.AddComponent<DarklightTouchStick>();stick.Axis=axis;stick.Knob=knob;return rect;
        }
        void ToggleDrawer(){DarklightMobileInput.Current?.ReleaseAll();drawerOpen=!drawerOpen;drawer.gameObject.SetActive(drawerOpen);}
        void LateUpdate()
        {
            if(hud==null){Destroy(gameObject);return;}
            string panel=DarklightCampaign.Instance?.TouchPanel??(hud.lab.Paused?"Pause":"");
            bool playing=panel==""&&!hud.lab.Paused;
            if(lastPanel!=panel){DarklightMobileInput.Current?.ReleaseAll();drawerOpen=false;drawer.gameObject.SetActive(false);lastPanel=panel;}
            DarklightCampaign.Instance?.ConfigureTouchMenuTargets();
            gameplay.gameObject.SetActive(playing);menu.gameObject.SetActive(!playing);
            bool map=panel=="Map";navigate.gameObject.SetActive(!map);mapPan.gameObject.SetActive(map);mapCursor.gameObject.SetActive(map);
            foreach(string key in MapButtons)extras[key].gameObject.SetActive(map);
            submit.Action=panel=="Dialogue"?"UI/DialogueAdvance":"UI/Submit";
            bool rider=DarklightCampaign.Instance?.AbyssRider?.Active==true;
            if(rider!=lastRider){DarklightMobileInput.Current?.ReleaseAll();lastRider=rider;}
            string[] routes=rider?BikeRoutes:FootRoutes;
            string[] captions=rider?BikeCaptions:FootCaptions;
            for(int i=0;i<routes.Length;i++)
            {
                var button=gameplayButtons[i];
                button.Action=routes[i];
                bool contextual=rider && routes[i]!=FootRoutes[i];
                if(button.Icon!=null) button.Icon.enabled=!contextual&&button.Icon.sprite!=null;
                button.Caption.enabled=contextual||button.Icon==null||!button.Icon.enabled;
                if(button.Caption.text!=captions[i])button.Caption.text=captions[i];
            }
            Layout();
        }
        void Layout()
        {
            Vector2 screen=simulatedScreen??new Vector2(Screen.width,Screen.height);Rect safe=ClampSafeArea(simulatedSafe??Screen.safeArea,screen);
            float scale=TouchScale(screen);canvas.scaleFactor=scale;
            Place(safeRoot,safe.x/scale,safe.y/scale,safe.width/scale,safe.height/scale);
            float w=safeRoot.sizeDelta.x,h=safeRoot.sizeDelta.y;bool portrait=h>w;
            Place(gameplay,0,0,w,h);Place(menu,0,0,w,h);
            Place(move,24,24,180,180);
            Place(navigate,24,24,180,180);Place(mapPan,24,24,180,180);Place(mapCursor,w-204,220,180,180);
            const float side=88,gap=4;float right=w-24;
            bool hammer=DarklightCampaign.Instance?.EquippedCosmetic==2 && DarklightCampaign.Instance?.AbyssRider?.Active!=true;
            Place(aim,portrait ? 24 : w-(hammer ? 396 : 488),portrait ? 228 : 24,140,140);
            gameplayButtons[0].gameObject.SetActive(!hammer);
            gameplayButtons[4].gameObject.SetActive(!hammer);
            for(int i=0;i<gameplayButtons.Count;i++)
            {
                int column=i%3,row=i/3;
                if(hammer)column=i==2||i==5?2:1;
                Place(gameplayButtons[i].GetComponent<RectTransform>(),right-(3-column)*(side+gap)+gap,24+row*(side+gap),side,side);
            }
            Place(extras["back"],w-218,24,88,88);Place(extras["submit"],w-112,24,88,88);
            // The minimap is inside the centered 16:9 HUD even on ultrawide phones.
            // Convert that right edge back to safe-root units before placing buttons.
            float hudRight = (FitHUD(safe).xMax - safe.xMin) / scale;
            float panelEdge = portrait ? w - 16 : hudRight - 228;
            Place(extras["pause"],panelEdge-80,h-80,80,64);Place(extras["map"],panelEdge-172,h-80,80,64);
            extras["pause"].gameObject.SetActive(gameplay.gameObject.activeSelf);extras["map"].gameObject.SetActive(gameplay.gameObject.activeSelf);
            Place(extras["zoomOut"],w-218,130,88,68);Place(extras["zoomIn"],w-112,130,88,68);
            Place(extras["objectivePrevious"],w*.5f-94,24,88,68);Place(extras["objectiveNext"],w*.5f+6,24,88,68);
            float dw=Mathf.Min(600,w-32),dh=hammer?250:440;Place(drawer,(w-dw)*.5f,Mathf.Max(16,(h-dh)*.5f),dw,dh);
            Place(drawerTitle.rectTransform,16,dh-52,dw-32,32);
            string[] actions=ExtraActions;
            float cell=(dw-48)/3;
            int slot=0;
            for(int i=0;i<actions.Length;i++)
            {
                var control=extras[actions[i]];
                bool visible=!hammer || actions[i]=="Potion" || actions[i]=="LadyAssist" || actions[i]=="Journal";
                control.gameObject.SetActive(visible);
                if(!visible)continue;
                Place(control,16+(slot%3)*(cell+8),dh-156-(slot/3)*92,cell,80);
                slot++;
            }
            Place(extras["close"],dw-128,12,112,54);
            if(hudRoot!=null)
            {
                Rect hudSafe=safe;
                if(lastPanel!=""){float reserve=Mathf.Min(safe.height*.3f,180*scale);hudSafe.yMin+=reserve;}
                Rect fitted=FitHUD(hudSafe);float hudScale=Mathf.Max(.001f,hud.canvas.scaleFactor);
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
        // One mesh, a clipped silhouette and two narrow rims. Keep the world visible
        // through the centre instead of stacking several full opaque UI shadows.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(sprite!=null){base.OnPopulateMesh(mesh);return;}
            mesh.Clear();
            Rect r=GetPixelAdjustedRect();
            if(r.width<10||r.height<10)return;
            Ring(mesh,r,0,2,new Color(.015f,.024f,.04f,.9f));
            Ring(mesh,r,2,4,new Color(.87f,.69f,.37f,.88f));
            Ring(mesh,r,4,5,new Color(.16f,.48f,.39f,.87f));
            Vector2 centre=r.center;
            int start=mesh.currentVertCount;
            mesh.AddVert(centre,color,Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddVert(Corner(r,5,i),color,Vector2.zero);
            for(int i=0;i<8;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%8);
            if(Round||r.height<80||Command==null)return;
            Vector2 p=centre+Vector2.up*(r.height*.29f);
            Color accent=Command=="Heavy"?new Color(1,.74f,.26f):new Color(.39f,.9f,.75f);
            int j=mesh.currentVertCount;
            mesh.AddVert(p+Vector2.up*5,accent,Vector2.zero);
            mesh.AddVert(p+Vector2.right*4,accent,Vector2.zero);
            mesh.AddVert(p+Vector2.down*5,accent,Vector2.zero);
            mesh.AddVert(p+Vector2.left*4,accent,Vector2.zero);
            mesh.AddTriangle(j,j+1,j+2);mesh.AddTriangle(j,j+2,j+3);
        }

        Vector2 Corner(Rect r,float margin,int i)
        {
            float x=r.width*.5f-margin,y=r.height*.5f-margin;
            float cut=Round?.58f*Mathf.Min(x,y):Mathf.Min(12,Mathf.Min(x,y)*.35f);
            return r.center+(i switch {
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
        readonly HashSet<int> pointers=new();
        public void OnPointerDown(PointerEventData data)
        {
            if(!pointers.Add(data.pointerId))return;
            SetPressed(true);
            if(LocalAction!=null)LocalAction();else DarklightMobileInput.Current?.Press(Action,data.pointerId);
        }
        public void OnPointerUp(PointerEventData data)=>Release(data.pointerId);
        public void OnPointerExit(PointerEventData data)=>Release(data.pointerId);
        void SetPressed(bool down)
        {
            if(Face.sprite!=null)
            {
                Face.color=down?new Color(.58f,1f,.78f,1f):new Color(1,1,1,.74f);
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
        public void OnPointerDown(PointerEventData data){if(pointer!=int.MinValue)return;pointer=data.pointerId;OnDrag(data);}
        public void OnDrag(PointerEventData data)
        {
            if(data.pointerId!=pointer)return;
            var rect=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,data.position,data.pressEventCamera,out var local))return;
            Vector2 value=Vector2.ClampMagnitude((local-rect.rect.center)/(Mathf.Min(rect.rect.width,rect.rect.height)*.36f),1);
            if(value.magnitude<.16f)value=Vector2.zero;
            Knob.anchoredPosition=value*(Mathf.Min(rect.rect.width,rect.rect.height)*.3f);
            var input=DarklightMobileInput.Current;if(input==null)return;
            if(Axis==0)input.SetMove(pointer,value);else if(Axis==1)input.SetAim(pointer,value);
            else if(Axis==2)input.SetNavigate(pointer,value);else if(Axis==3)input.SetMapPan(pointer,value);else input.SetMapCursor(pointer,value);
        }
        public void OnPointerUp(PointerEventData data){if(data.pointerId==pointer)Clear();}
        void Clear(){if(pointer!=int.MinValue)DarklightMobileInput.Current?.Release(pointer);pointer=int.MinValue;if(Knob!=null)Knob.anchoredPosition=Vector2.zero;}
        public void Cancel()=>Clear();
        void OnDisable()=>Clear();
    }
    public sealed class DarklightTouchMenuItem : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public DarklightCampaign Game;public int Index;int pointer=int.MinValue;bool slider;
        public void OnPointerDown(PointerEventData data)
        {if(pointer!=int.MinValue)return;pointer=data.pointerId;slider=Game.TouchMenuPress(Index,data.position);}
        public void OnDrag(PointerEventData data){if(data.pointerId==pointer&&slider)Game.TouchMenuDrag(Index,data.position);}
        public void OnPointerUp(PointerEventData data)
        {
            if(data.pointerId!=pointer)return;pointer=int.MinValue;
            if(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,data.position,data.pressEventCamera)||slider)Game.TouchMenuRelease(Index,slider);
        }
        void OnDisable(){pointer=int.MinValue;slider=false;}
    }
}
