using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Darklight
{
    public sealed partial class DarklightTouchOverlay
    {
        public static bool EditingControls {get;private set;}
        public static bool TestingControls=>active!=null&&active.trainingTest;
        static DarklightTouchOverlay active;
        DarklightMobileControlProfiles controlProfiles;
        readonly Dictionary<string,RectTransform> editableControls=new();
        readonly Dictionary<string,Vector2> originalControlSizes=new();
        RectTransform controlEditor;
        Text selectedCaption,validationCaption,profileCaption;
        Slider sizeSlider,opacitySlider,deadzoneSlider;
        UnityEngine.UI.Button hiddenButton,floatingButton,handButton,aimButton;
        string selectedControl="Light",returnEditorPanel;
        bool refreshingEditor,trainingTest,startedEditorTraining,wasPausedBeforeEditor;
        float nextAssist;
        RectTransform trainingReturn;
        public DarklightMobileControlProfiles ControlProfiles=>controlProfiles;
        public static void OpenControlEditor()
        {
            if(active==null)
            {
                var lab=DarklightCombatLab.Instance;
                if(lab?.PixelHUD!=null)active=Install(lab.PixelHUD,true);
            }
            active?.ShowControlEditor();
        }
        void InitializeControlEditor()
        {
            active=this;controlProfiles=DarklightMobileControlProfiles.Load();
            void Register(string id,RectTransform rect)
            {
                editableControls.Add(id,rect);
                var drag=rect.gameObject.AddComponent<DarklightTouchControlDrag>();drag.Owner=this;drag.Id=id;
                if(rect.GetComponent<CanvasGroup>()==null)rect.gameObject.AddComponent<CanvasGroup>();
            }
            Register("MOVER",move);Register("MIRAR",aim);
            foreach(var b in gameplayButtons)Register(b.name,b.GetComponent<RectTransform>());
            foreach(string id in ExtraActions)Register(id,extras[id]);
            Register("Pausa",extras["pause"]);Register("Mapa",extras["map"]);
            controlEditor=Node(safeRoot,"ControlEditor");
            var bg=controlEditor.gameObject.AddComponent<Image>();bg.color=new Color(.025f,.08f,.075f,.98f);
            selectedCaption=Label(controlEditor,"Selected","",19);
            validationCaption=Label(controlEditor,"Validation","",14);
            profileCaption=Label(controlEditor,"Profile","",16);
            EditorButton("Anterior","◀",()=>SelectControl(-1));EditorButton("Seguinte","▶",()=>SelectControl(1));
            EditorButton("Salvar","SALVAR",SaveControls);EditorButton("Fechar","VOLTAR",CloseControlEditor);
            sizeSlider=EditorSlider("Tamanho",.7f,1.8f,v=>ChangeControl(c=>c.size=v));
            opacitySlider=EditorSlider("Opacidade",.2f,1,v=>ChangeControl(c=>c.opacity=v));
            deadzoneSlider=EditorSlider("ZonaMorta",.05f,.6f,v=>ChangeControl(c=>c.deadzone=v));
            hiddenButton=EditorButton("Ocultar","",()=>ChangeControl(c=>{if(Optional(c.id))c.hidden=!c.hidden;}));
            floatingButton=EditorButton("Flutuante","",()=>ChangeControl(c=>c.floating=!c.floating));
            handButton=EditorButton("Mao","",()=>{controlProfiles.Current.leftHanded=!controlProfiles.Current.leftHanded;RefreshEditorValues();});
            aimButton=EditorButton("Mira","",()=>{controlProfiles.Current.hideAim=!controlProfiles.Current.hideAim;RefreshEditorValues();});
            EditorButton("Perfil","PERFIL +",()=>{controlProfiles.selected=(controlProfiles.selected+1)%3;RefreshEditorValues();});
            EditorButton("Restaurar","PADRÃO",()=>{controlProfiles.ResetCurrent();RefreshEditorValues();});
            EditorButton("Treinar","TESTAR NA ARENA",BeginTrainingTest);
            controlEditor.gameObject.SetActive(false);
            var back=EditorButton("RetornarDoTreino","EDITAR CONTROLES",ReturnFromTrainingTest);
            trainingReturn=back.GetComponent<RectTransform>();trainingReturn.SetParent(safeRoot,false);trainingReturn.gameObject.SetActive(false);
        }
        UnityEngine.UI.Button EditorButton(string id,string text,UnityEngine.Events.UnityAction action)
        {
            var r=Node(controlEditor,id);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.08f,.25f,.2f,1);
            var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var caption=Label(r,"Text",text,16);caption.rectTransform.anchorMax=Vector2.one;caption.rectTransform.offsetMin=Vector2.one*3;caption.rectTransform.offsetMax=Vector2.one*-3;
            return button;
        }
        Slider EditorSlider(string id,float min,float max,UnityEngine.Events.UnityAction<float> action)
        {
            var r=Node(controlEditor,id);var bg=r.gameObject.AddComponent<Image>();bg.color=new Color(.12f,.22f,.2f,1);
            var label=Label(r,"Text",id,14);label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(0,27);label.rectTransform.offsetMax=Vector2.zero;
            var handle=Node(r,"Handle");handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=new Vector2(12,3);handle.offsetMax=new Vector2(-12,-27);
            var thumb=Node(handle,"Thumb");thumb.sizeDelta=new Vector2(24,24);var image=thumb.gameObject.AddComponent<Image>();image.color=new Color(.82f,.69f,.38f);
            var slider=r.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;slider.handleRect=thumb;slider.targetGraphic=image;slider.onValueChanged.AddListener(action);return slider;
        }
        void ShowControlEditor()
        {
            if(EditingControls)return;
            CancelPointers();EditingControls=true;wasPausedBeforeEditor=hud.lab.Paused;hud.lab.SetPaused(true);
            returnEditorPanel=DarklightCampaign.Instance?.TouchPanel??"";
            drawerOpen=true;drawer.gameObject.SetActive(true);controlEditor.gameObject.SetActive(true);controlEditor.SetAsLastSibling();
            RefreshEditorValues();
        }
        void CloseControlEditor()
        {
            CancelPointers();EditingControls=false;controlEditor.gameObject.SetActive(false);drawerOpen=false;drawer.gameObject.SetActive(false);
            if(startedEditorTraining)
            {
                DarklightCampaign.Instance?.ReturnTouchControlTraining();startedEditorTraining=false;
                if(!string.IsNullOrEmpty(returnEditorPanel))DarklightCampaign.Instance?.PreviewPanel(returnEditorPanel);
            }
            else hud.lab.SetPaused(wasPausedBeforeEditor);
        }
        void SaveControls()
        {
            var errors=ValidateControls();
            if(errors.Count>0){validationCaption.text=errors[0]+" · AJUSTE ANTES DE SALVAR";return;}
            controlProfiles.Save();validationCaption.text="PERFIL SALVO · independente da campanha";
        }
        public List<string> ValidateControls()
        {
            var errors=new List<string>();var visible=new List<(string id,Rect rect)>();
            foreach(var pair in editableControls)
            {
                var c=controlProfiles.Current.Find(pair.Key);if(c==null||c.hidden||(pair.Key=="MIRAR"&&controlProfiles.Current.hideAim))continue;
                // Drawer commands do not coexist with gameplay; validate their own group separately.
                var r=pair.Value;var box=DarklightMobileControlProfiles.Bounds(c,safeRoot.sizeDelta,originalControlSizes[pair.Key],controlProfiles.Current.leftHanded);
                if(box.width<48||box.height<48)errors.Add(pair.Key+": área menor que 48");
                if(box.xMin<-.1f||box.yMin<-.1f||box.xMax>safeRoot.sizeDelta.x+.1f||box.yMax>safeRoot.sizeDelta.y+.1f)errors.Add(pair.Key+": fora da Safe Area");
                foreach(var other in visible)
                    if(editableControls[other.id].parent==r.parent&&DarklightMobileControlProfiles.Overlap(box,other.rect))errors.Add(pair.Key+" sobrepõe "+other.id);
                visible.Add((pair.Key,box));
            }
            return errors;
        }
        static bool Optional(string id)=>id is not ("MOVER" or "Light" or "Heavy" or "Dodge" or "Parry" or "Pausa" or "Mais");
        public void SelectEditorControl(string id){if(!EditingControls||!editableControls.ContainsKey(id))return;selectedControl=id;RefreshEditorValues();}
        void SelectControl(int direction)
        {
            var keys=new List<string>(editableControls.Keys);int index=keys.IndexOf(selectedControl);
            selectedControl=keys[(index+direction+keys.Count)%keys.Count];RefreshEditorValues();
        }
        void ChangeControl(System.Action<DarklightMobileControl> change)
        {
            if(refreshingEditor)return;var c=controlProfiles.Current.Find(selectedControl);if(c==null)return;change(c);RefreshEditorValues();
        }
        void RefreshEditorValues()
        {
            var c=controlProfiles.Current.Find(selectedControl);if(c==null)return;
            refreshingEditor=true;sizeSlider.SetValueWithoutNotify(c.size);opacitySlider.SetValueWithoutNotify(c.opacity);deadzoneSlider.SetValueWithoutNotify(c.deadzone);
            bool stick=selectedControl is "MOVER" or "MIRAR";deadzoneSlider.interactable=stick;floatingButton.interactable=stick;
            hiddenButton.interactable=Optional(selectedControl);
            selectedCaption.text=selectedControl+" · "+Mathf.RoundToInt(c.size*100)+"% / "+Mathf.RoundToInt(c.opacity*100)+"%";
            profileCaption.text="PERFIL "+(controlProfiles.selected+1)+" / 3";
            hiddenButton.GetComponentInChildren<Text>().text=c.hidden?"MOSTRAR":"OCULTAR";
            floatingButton.GetComponentInChildren<Text>().text=c.floating?"FLUTUANTE":"FIXO";
            handButton.GetComponentInChildren<Text>().text=controlProfiles.Current.leftHanded?"CANHOTO":"DESTRO";
            aimButton.GetComponentInChildren<Text>().text=controlProfiles.Current.hideAim?"MOSTRAR MIRA":"OCULTAR MIRA";
            validationCaption.text="Arraste cada comando · use ◀ ▶ para selecionar inclusive ocultos";refreshingEditor=false;
        }
        public void DragEditorControl(string id,Vector2 screenPosition,Camera camera)
        {
            if(!EditingControls||!editableControls.TryGetValue(id,out var rect))return;
            SelectEditorControl(id);
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(safeRoot,screenPosition,camera,out var local))return;
            // RectTransform local origin is its pivot (bottom-left for safeRoot).
            Vector2 n=new(local.x/safeRoot.rect.width,local.y/safeRoot.rect.height);
            if(controlProfiles.Current.leftHanded)n.x=1-n.x;
            var c=controlProfiles.Current.Find(id);c.positioned=true;c.center=new Vector2(Mathf.Clamp01(n.x),Mathf.Clamp01(n.y));
        }
        void ApplyControlProfile(float w,float h,bool hammer)
        {
            if(controlProfiles==null)return;
            foreach(var pair in editableControls)
            {
                var r=pair.Value;
                if(!originalControlSizes.ContainsKey(pair.Key))originalControlSizes[pair.Key]=r.sizeDelta;
                var c=controlProfiles.Current.Find(pair.Key);
                if(c==null)
                {
                    c=new DarklightMobileControl{id=pair.Key,center=new Vector2((r.anchoredPosition.x+(r.parent==drawer?drawer.anchoredPosition.x:0)+r.sizeDelta.x*.5f)/w,(r.anchoredPosition.y+(r.parent==drawer?drawer.anchoredPosition.y:0)+r.sizeDelta.y*.5f)/h)};
                    controlProfiles.Current.controls.Add(c);
                }
                if(!c.positioned)c.center=new Vector2((r.anchoredPosition.x+(r.parent==drawer?drawer.anchoredPosition.x:0)+r.sizeDelta.x*.5f)/w,(r.anchoredPosition.y+(r.parent==drawer?drawer.anchoredPosition.y:0)+r.sizeDelta.y*.5f)/h);
                var bounds=DarklightMobileControlProfiles.Bounds(c,new Vector2(w,h),originalControlSizes[pair.Key],controlProfiles.Current.leftHanded);
                if(EditingControls&&r.parent==drawer)bounds.y=Mathf.Min(bounds.y,Mathf.Max(0,h-270-bounds.height));
                var parentOffset=r.parent==drawer?drawer.anchoredPosition:Vector2.zero;
                Place(r,bounds.x-parentOffset.x,bounds.y-parentOffset.y,bounds.width,bounds.height);
                var group=r.GetComponent<CanvasGroup>();group.alpha=c.hidden && EditingControls ? .25f : c.opacity;
                if(r.TryGetComponent<DarklightTouchStick>(out var stick)){stick.Deadzone=c.deadzone;stick.Floating=c.floating;}
                bool visible=!c.hidden;
                if(pair.Key=="MIRAR")visible&=!controlProfiles.Current.hideAim;
                if(hammer&&pair.Key is "Light" or "Skill" or "Transform")visible=false;
                if(hammer&&r.parent==drawer&&pair.Key is not ("Potion" or "LadyAssist" or "Journal"))visible=false;
                if(pair.Key=="Interact"&&!EditingControls)visible&=DarklightCampaign.Instance?.TryGetInteraction(out _)==true;
                if(pair.Key is "Pausa" or "Mapa")visible&=gameplay.gameObject.activeSelf;
                r.gameObject.SetActive(EditingControls?(r.parent!=drawer||pair.Key==selectedControl):visible);
            }
            drawer.GetComponent<Image>().enabled=!EditingControls;drawerTitle.enabled=!EditingControls;extras["close"].gameObject.SetActive(!EditingControls);
            if(EditingControls){gameplay.gameObject.SetActive(true);drawer.gameObject.SetActive(true);}
        }
        void LayoutControlEditor(float w,float h)
        {
            if(controlEditor==null)return;
            Place(controlEditor,8,h-258,w-16,250);float width=w-16;
            Place(selectedCaption.rectTransform,118,196,width-400,48);Place(profileCaption.rectTransform,8,92,145,48);
            void At(string id,float x,float y,float rw=108,float rh=48)=>Place((RectTransform)controlEditor.Find(id),x,y,rw,rh);
            At("Anterior",8,196,48);At("Seguinte",62,196,48);At("Salvar",width-226,196);At("Fechar",width-112,196);
            float third=(width-32)/3;At("Tamanho",8,144,third,48);At("Opacidade",16+third,144,third,48);At("ZonaMorta",24+third*2,144,third,48);
            float cell=(width-32)/6;string[] ids={"Perfil","Mao","Flutuante","Ocultar","Mira","Restaurar"};
            for(int i=0;i<ids.Length;i++)At(ids[i],8+i*(cell+4),46,cell,44);
            At("Treinar",width-230,94,222,44);Place(validationCaption.rectTransform,8,0,width-16,42);
            Place(trainingReturn,w*.5f-120,h-70,240,56);trainingReturn.gameObject.SetActive(trainingTest&&!EditingControls);
        }
        void BeginTrainingTest()
        {
            if(ValidateControls().Count>0){validationCaption.text="Corrija as sobreposições antes do teste";return;}
            controlProfiles.Save();CancelPointers();EditingControls=false;controlEditor.gameObject.SetActive(false);drawerOpen=false;drawer.gameObject.SetActive(false);
            var game=DarklightCampaign.Instance;if(game==null)return;
            if(!game.Training){game.StartTouchControlTraining();startedEditorTraining=true;}else game.SelectTouchControlTraining();
            trainingTest=true;
        }
        void ReturnFromTrainingTest()
        {
            CancelPointers();trainingTest=false;EditingControls=true;hud.lab.SetPaused(true);controlEditor.gameObject.SetActive(true);controlEditor.SetAsLastSibling();drawerOpen=true;RefreshEditorValues();
        }
        void HandleAndroidBack()
        {
            if(trainingTest&&(Keyboard.current?.escapeKey.wasPressedThisFrame==true||hud.lab.Input.Menu("Pause").WasPressedThisFrame())){ReturnFromTrainingTest();return;}
            if(Keyboard.current?.escapeKey.wasPressedThisFrame!=true)return;
            if(EditingControls){CloseControlEditor();return;}
            if(!Application.isMobilePlatform)return;
            // Escape is already bound to Cancel/Pause by Unity Input System. Do not emit a duplicate.
            // Android maps its system Back key to Escape; the existing campaign route owns navigation.
        }
        void UpdateControlStates()
        {
            var game=DarklightCampaign.Instance;var model=hud.lab.Player?.Model;
            foreach(var pair in editableControls)
            {
                if(!pair.Value.TryGetComponent<DarklightTouchButton>(out var b))continue;
                float remaining=pair.Key switch{"Skill"=>model?.SkillRemaining??0,"WeaponSpecial"=>model?.WeaponSpecialRemaining??0,"Aerial"=>model?.AerialRemaining??0,_=>0};
                bool form=pair.Key=="Transform";
                b.Available=remaining<=0&&(!form||game!=null&&!game.Transforming&&(game.Form>0||game.Progress.FormUnlocked>0&&game.Energy>=60));b.Cooldown=remaining;
                if(b.StateCaption==null)
                {
                    b.StateCaption=Label(pair.Value,"State","",16);b.StateCaption.rectTransform.anchorMax=Vector2.one;b.StateCaption.rectTransform.offsetMin=new Vector2(2,2);b.StateCaption.rectTransform.offsetMax=new Vector2(-2,-pair.Value.rect.height*.65f);
                    DarklightHUD4Bank.SharpenText(b.StateCaption,3);
                }
                b.StateCaption.text=remaining>0?remaining.ToString("0.0")+"s":form?(game?.Transforming==true?"TRANSIÇÃO":game?.Form>0?"ATIVA":b.Available?"PRONTA":"60 SANGUE"):"";
                if(pair.Key=="Interact"&&game!=null&&game.TryGetInteraction(out var target)){b.Caption.text="USAR";b.Caption.enabled=true;}
            }
            if(Time.unscaledTime>=nextAssist)
            {
                nextAssist=Time.unscaledTime+.15f;Vector2 assisted=Vector2.zero;
                if(!EditingControls&&!hud.lab.Paused&&controlProfiles.Current.hideAim&&DarklightSettings0662.Current.aimAssist&&hud.lab.Player!=null)
                {
                    Vector2 origin=hud.lab.Player.transform.position;float best=36;
                    foreach(var enemy in FindObjectsByType<DarklightEnemy>(FindObjectsSortMode.None))
                    {
                        if(!enemy.isActiveAndEnabled||enemy.Health==null||enemy.Health.IsDead)continue;
                        Vector2 delta=(Vector2)enemy.transform.position-origin;float distance=delta.sqrMagnitude;
                        if(distance<.01f||distance>=best||Vector2.Dot(delta.normalized,model.Facing)<.38f||!DarklightNavigation.Clear(origin,enemy.transform.position))continue;
                        best=distance;assisted=DarklightMobileInput.EightDirections(delta);
                    }
                }
                DarklightMobileInput.Current?.SetAssistedAim(assisted);
            }
        }
        void OnDestroy(){if(startedEditorTraining&&DarklightCampaign.Instance!=null&&DarklightCampaign.Instance.Training)DarklightCampaign.Instance.ReturnTouchControlTraining();if(active==this){active=null;EditingControls=false;}}
    }
    public sealed class DarklightTouchControlDrag : MonoBehaviour,IPointerDownHandler,IDragHandler
    {
        public DarklightTouchOverlay Owner;public string Id;
        public void OnPointerDown(PointerEventData data){if(DarklightTouchOverlay.EditingControls)Owner.SelectEditorControl(Id);}
        public void OnDrag(PointerEventData data){if(DarklightTouchOverlay.EditingControls)Owner.DragEditorControl(Id,data.position,data.pressEventCamera);}
    }
}
