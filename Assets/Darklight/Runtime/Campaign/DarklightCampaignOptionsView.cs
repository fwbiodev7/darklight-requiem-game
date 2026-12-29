using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        Text OptionLabel(Transform owner,string id,float x,float y,float w,float h,int size,TextAnchor align)
        {
            var t=TextAt(owner,id,x,y,w,h,size);
            OptionFont(t,size,align);return t;
        }
        void OptionFont(Text t,int size,TextAnchor align)
        {
            t.font=menuReadingFont!=null?menuReadingFont:font;t.alignment=align;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;
            DarklightHUD4Bank.SetLogicalFontSize(t,Mathf.RoundToInt(size*DarklightSettings0662.Current.text));DarklightHUD4Bank.SetLogicalBestFit(t,8,Mathf.RoundToInt(size*DarklightSettings0662.Current.text));
        }
        RectTransform Plate(Transform owner,string id,float x,float y,float w,float h,Color tint)
        {
            var image=ImageAt(owner,id,x,y,w,h,null);image.color=tint;return image.rectTransform;
        }
        void PlaceOption(int index,RectTransform parent,float x,float y,float w,float h,bool center)
        {
            var b=buttons[index];b.rect.SetParent(parent,false);
            b.rect.anchoredPosition=new Vector2(x,-y);b.rect.sizeDelta=new Vector2(w,h);
            b.image.sprite=null;b.image.type=Image.Type.Simple;b.image.material=null;b.image.raycastTarget=false;
            if(menuBorders.TryGetValue(b.image,out var cursor))cursor.gameObject.SetActive(false);
            var t=b.text;t.rectTransform.anchoredPosition=new Vector2(center?2:11,0);
            DarklightHUD4Bank.SetLogicalSizeDelta(t.rectTransform,new Vector2(center?w-4:b.rect.Find("Valor")!=null?201:w-22,h));
            OptionFont(t,center?12:13,center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft);
            if(settingsSliders.TryGetValue(index,out var slider)){
                LayoutAudioSlider(index,w);
                DarklightHUD4Bank.SetLogicalFontSize(t,11);DarklightHUD4Bank.SetLogicalBestFit(t,8,11);DarklightHUD4Bank.SetLogicalSizeDelta(t.rectTransform,new Vector2(w-75,16));
                slider.track.anchoredPosition=new Vector2(22,-17);
                OptionFont(slider.percent,11,TextAnchor.MiddleRight);
                DarklightHUD4Bank.SetLogicalSizeDelta(slider.percent.rectTransform,new Vector2(40,16));
                slider.slider.fillRect.GetComponent<Image>().color=OptionMint;
                slider.slider.handleRect.GetComponent<Image>().color=OptionBrass;
                slider.slider.interactable=false; // the same input owner handles drags and scrolling
            }
        }
        void BuildSettings()
        {
            menuRoot.gameObject.SetActive(false);heading.text="";bodyText.text="";
            menuBackdrop.color=new Color(.008f,.016f,.03f,.94f);
            draft??=DarklightSettings0662.Current.Copy();
            optionsView=RectAt(overlay,"Configuracoes",0,0,640,360);
            FitSettings();
            Plate(optionsView,"Painel",11,10,618,340,new Color32(13,23,31,252));
            Plate(optionsView,"Friso",11,10,618,1,OptionBrass);
            Plate(optionsView,"Friso inferior",11,349,618,1,OptionBrass);
            if(deadline>0){
                var t=OptionLabel(optionsView,"Confirmar",32,102,576,38,22,TextAnchor.MiddleCenter);
                t.color=OptionBrass;t.text="Manter a nova configuração de tela?";
                changedLabel=OptionLabel(optionsView,"Tempo",32,145,576,26,14,TextAnchor.MiddleCenter);
                Button("Manter",ApplySettings);
                Button("Reverter",()=>{RevertDisplay();selection=2;RefreshPanel();});
                PlaceOption(0,optionsView,134,196,180,40,true);
                PlaceOption(1,optionsView,326,196,180,40,true);StyleOptions();return;
            }
            var title=OptionLabel(optionsView,"Titulo",24,14,181,32,17,TextAnchor.MiddleLeft);
            title.text="CONFIGURAÇÕES";title.color=OptionBrass;
            if(gameLogo!=null&&gameLogo.sprite!=null){
                var wordmark=ImageAt(optionsView,"LogoSeverance",263,14,114,33,gameLogo.sprite);
                wordmark.material=null;wordmark.preserveAspect=true;PlaceSeveranceMark(wordmark,14,33);
            }
            changedLabel=OptionLabel(optionsView,"Alterações",381,17,157,28,11,TextAnchor.MiddleRight);
            rangeLabel=OptionLabel(optionsView,"Intervalo",541,17,72,28,11,TextAnchor.MiddleRight);
            rangeLabel.color=OptionMint;
            Plate(optionsView,"Divisor",189,51,1,ViewH,new Color32(95,104,91,255));
            clipArea=RectAt(optionsView,"Janela",200,51,402,ViewH);
            clipArea.gameObject.AddComponent<RectMask2D>();
            rowsArea=RectAt(clipArea,"Conteudo",0,0,402,ViewH);
            scrollRail=Plate(optionsView,"Trilho",607,51,12,ViewH,new Color32(30,48,51,255));
            thumb=Plate(scrollRail,"Posição",2,0,8,ViewH,OptionBrass);
            for(int i=0;i<6;i++){
                int tab=i;
                Button(SettingsCategories[i],()=>{optionsCategory=selection=tab;offset=0;RefreshPanel();});
                PlaceOption(i,optionsView,21,51+40*Array.IndexOf(TabOrder,i),157,37,true);
            }
            FillOptions();footer=buttons.Count;
            for(int i=6;i<footer;i++)PlaceOption(i,rowsArea,0,(i-6)*RowH,402,RowH-3,false);
            rowsArea.sizeDelta=new Vector2(402,(footer-6)*RowH);
            range=Mathf.Max(0,rowsArea.sizeDelta.y-ViewH);
            scrollRail.gameObject.SetActive(range>0);
            thumb.sizeDelta=new Vector2(8,Mathf.Max(25,ViewH*ViewH/rowsArea.sizeDelta.y));
            Button("Padrão da categoria",()=>RestoreOptions(false));
            Button("Restaurar tudo",()=>RestoreOptions(true));
            Button("Aplicar",ApplySettings);
            Button("Voltar",()=>Open(returnPanel));
            PlaceOption(footer,optionsView,21,303,157,36,true);
            PlaceOption(footer+1,optionsView,185,303,139,36,true);
            PlaceOption(footer+2,optionsView,331,303,139,36,true);
            PlaceOption(footer+3,optionsView,477,303,142,36,true);
            selection=Mathf.Clamp(selection,0,buttons.Count-1);
            ScrollOptions(offset);Changes();StyleOptions();
        }
        void FitSettings()
        {
            FitSettings(Screen.safeArea);
        }
        void FitSettings(Rect safe)
        {
            if(safe.width<1||safe.height<1)safe=new Rect(0,0,Screen.width,Screen.height);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,safe.min,null,out var lo);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,safe.max,null,out var hi);
            float z=Mathf.Min((hi.x-lo.x)/640,(hi.y-lo.y)/360);
            if(z<=0)return;
            optionsView.localScale=Vector3.one*z;
            optionsView.localPosition=(lo+hi)*.5f+new Vector2(-320,180)*z;
        }
        void StyleOptions()
        {
            for(int i=0;i<buttons.Count;i++){
                var b=buttons[i];bool focus=i==selection,tab=deadline==0&&i==optionsCategory;
                b.image.color=focus?new Color32(34,87,77,255):tab||deadline==0&&i==footer+2?
                    new Color32(20,64,58,255):new Color32(23,38,46,255);
                b.text.color=!b.enabled?Color.gray:focus?OptionBrass:tab?OptionMint:new Color32(228,226,211,255);
            }
        }
        void ScrollOptions(float value)
        {
            offset=Mathf.Clamp(value,0,range);rowsArea.anchoredPosition=new Vector2(0,Mathf.Round(offset));
            thumb.anchoredPosition=new Vector2(2,range>0?-(ViewH-thumb.sizeDelta.y)*offset/range:0);
            rangeLabel.text=(offset>0?"↑ ":"")+(Mathf.FloorToInt(offset/RowH)+1)+"–"+
                Mathf.Min(footer-6,Mathf.CeilToInt((offset+ViewH)/RowH))+(offset<range?" ↓":"");
        }
        void RevealSelection()
        {
            if(selection<6||selection>=footer)return;
            float y=(selection-6)*RowH;
            ScrollOptions(y<offset?y:y+RowH>offset+ViewH?y+RowH-ViewH:offset);
        }
        public bool TouchMenuScroll(Vector2 delta)
        {
            if(SettingsOpen0662&&deadline<=0&&rowsArea!=null){ScrollOptions(offset+delta.y);return true;}
            if(buttons.Count<=8||Mathf.Abs(delta.y)<.01f)return false;
            if(Time.unscaledTime>=nextNav){MoveSelection(delta.y>0?1:-1);nextNav=Time.unscaledTime+.09f;}
            return true;
        }
        void TickSettings()
        {
            if(optionsView==null||DarklightTouchOverlay.EditingControls)return;
            FitSettings();
            var input=lab.Input;var kb=Keyboard.current;var pad=Gamepad.current;
            bool back=input.Menu("Cancel").WasPressedThisFrame()||kb?.escapeKey.wasPressedThisFrame==true;
            if(deadline>0){
                if(back||Time.realtimeSinceStartup>=deadline){RevertDisplay();selection=2;RefreshPanel();return;}
                changedLabel.text="Reversão automática em "+Mathf.CeilToInt(deadline-Time.realtimeSinceStartup)+" s";
            } else {
                if(back){Open(returnPanel);return;}
                if(kb?.f10Key.wasPressedThisFrame==true||pad?.startButton.wasPressedThisFrame==true){ApplySettings();return;}
                bool prev=pad?.leftShoulder.wasPressedThisFrame==true;
                if(kb?.tabKey.wasPressedThisFrame==true||prev||pad?.rightShoulder.wasPressedThisFrame==true){
                    int at=Array.IndexOf(TabOrder,optionsCategory);Activate(TabOrder[(at+(prev?5:1))%6]);return;}
                if(kb?.endKey.wasPressedThisFrame==true||kb?.homeKey.wasPressedThisFrame==true){
                    selection=kb.endKey.wasPressedThisFrame?footer-1:6;RevealSelection();}
            }
            Vector2 nav=input.Menu("Navigate").ReadValue<Vector2>();
            if(nav.sqrMagnitude<.15f)nextNav=0;
            else if(Time.unscaledTime>=nextNav){
                nextNav=Time.unscaledTime+.18f;
                if(deadline>0)MoveSelection(1);
                else if(Mathf.Abs(nav.y)>.4f){
                    int sign=nav.y>0?-1:1;
                    if(selection<6){
                        int pos=Array.IndexOf(TabOrder,selection)+sign;
                        selection=pos<0?buttons.Count-1:pos>5?6:TabOrder[pos];
                    }else if(selection==6&&sign<0)selection=TabOrder[5];
                    else MoveSelection(sign);
                    RevealSelection();
                } else if(Mathf.Abs(nav.x)>.4f){
                    if(selection<6){optionsCategory=selection;selection=6;offset=0;RefreshPanel();return;}
                    if(selection>=footer)selection=footer+(selection-footer+(nav.x>0?1:3))%4;
                    else {settingsDirection=nav.x<0?-1:1;Activate(selection);settingsDirection=1;return;}
                }
            }
            if(input.Menu("Submit").WasPressedThisFrame()){Activate(selection);return;}
            var touch=Touchscreen.current?.primaryTouch;
            var mouse=Mouse.current;
            if(touch!=null&&(touch.press.isPressed||touch.press.wasReleasedThisFrame))
                OptionsPointer(touch.position.ReadValue(),touch.press.wasPressedThisFrame,touch.press.wasReleasedThisFrame,true);
            else if(mouse!=null){
                float wheel=mouse.scroll.y.ReadValue();
                if(deadline==0&&Mathf.Abs(wheel)>.01f)ScrollOptions(offset-Mathf.Sign(wheel)*RowH*2);
                OptionsPointer(mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.wasReleasedThisFrame,false);
            }
            if(optionsView!=null)StyleOptions();
        }
        void OptionsPointer(Vector2 point,bool down,bool up,bool touch)
        {
            bool Inside(RectTransform r)=>RectTransformUtility.RectangleContainsScreenPoint(r,point);
            if(!down&&!tracking)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(optionsView,point,null,out var local);
            if(down){
                tracking=true;pressPoint=local;moved=false;pressRow=-1;holdY=local.y;holdOffset=offset;
                railDrag=deadline==0&&range>0&&Inside(scrollRail);
                if(railDrag&&!Inside(thumb)){
                    ScrollOptions((-local.y-51-thumb.sizeDelta.y/2)*range/(ViewH-thumb.sizeDelta.y));holdOffset=offset;}
                for(int i=0;i<buttons.Count;i++){
                    if(deadline==0&&i>=6&&i<footer&&!Inside(clipArea))continue;
                    if(!buttons[i].enabled||!Inside(buttons[i].rect))continue;
                    pressRow=selection=i;
                    if(!touch&&settingsSliders.TryGetValue(i,out var row)&&Inside(row.track))draggedAudioSlider=i;
                    break;
                }
            }
            Vector2 dist=local-pressPoint;
            moved|=dist.sqrMagnitude>16;
            if(touch&&moved&&Mathf.Abs(dist.x)>Mathf.Abs(dist.y)&&settingsSliders.ContainsKey(pressRow))draggedAudioSlider=pressRow;
            if(draggedAudioSlider>=0)WriteAudioPointer(settingsSliders[draggedAudioSlider],point);
            else if(railDrag)ScrollOptions(holdOffset+(holdY-local.y)*range/(ViewH-thumb.sizeDelta.y));
            else if(moved&&deadline==0&&pressPoint.x>=200&&pressPoint.y<=-51&&pressPoint.y>=-289)ScrollOptions(holdOffset+dist.y);
            if(!up)return;
            tracking=railDrag=false;
            if(draggedAudioSlider>=0){draggedAudioSlider=-1;return;}
            if(moved||pressRow<0||!Inside(buttons[pressRow].rect))return;
            if(settingsSliders.TryGetValue(pressRow,out var volume)){WriteAudioPointer(volume,point);return;}
            settingsDirection=local.x>=398&&local.x<503?-1:1;
            Activate(pressRow);settingsDirection=1;
        }
    }
}
