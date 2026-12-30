using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        DarklightWinterPrologue winter;
        DarklightProgress winterReturnProgress;
        Vector3 winterReturnPosition;
        Vector2 winterCameraOffset;
        Rect winterCameraBounds;
        float winterCameraSize;
        bool winterAtmosphere,winterPreview,winterMandatoryNewGame,winterExtremeUnlocked;
        int winterNewGameDifficulty;
        readonly List<(GameObject obj,bool active)> winterHidden=new();
        readonly List<Collider2D> winterHiddenColliders=new();
        public bool WinterPrologueActive => winter!=null;
        public bool WinterPrologueMandatory => winterMandatoryNewGame;
        public DarklightWinterPrologue WinterPrologue => winter;
        public void StartWinterPrologue()=>StartWinterPrologue(true,false,newGameDifficulty,false);
        public void StartWinterPrologue(bool playIntroFilm,bool mandatoryNewGame,int difficulty=0,bool extremeUnlocked=false)
        {
            if(winter!=null||phaseLoading||levelRoot==null)return;
            winterMandatoryNewGame=mandatoryNewGame;
            winterNewGameDifficulty=difficulty;
            winterExtremeUnlocked=extremeUnlocked;
            StopPower();StopCampaignAlly();StopMenuMusic();AudioDirector?.StopCombat();
            winterReturnProgress=Progress;Progress=JsonUtility.FromJson<DarklightProgress>(JsonUtility.ToJson(Progress));
            winterReturnPosition=lab.Player.transform.position;winterPreview=previewMode;previewMode=true;
            winterHidden.Clear();
            void Hide(GameObject obj){if(obj==null)return;winterHidden.Add((obj,obj.activeSelf));obj.SetActive(false);}
            Hide(levelRoot.gameObject);
            // Some bootstrap walls are outside the chapter root. The prologue has
            // its own navigation, so keep those old colliders out of its routes.
            winterHiddenColliders.Clear();
            foreach(var collider in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
                if(collider.enabled&&!collider.transform.IsChildOf(lab.Player.transform))
                {winterHiddenColliders.Add(collider);collider.enabled=false;}
            // Legacy decorative map roots live outside levelRoot in some campaigns.
            foreach(var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if(!renderer.transform.IsChildOf(lab.Player.transform)&&renderer.gameObject.activeInHierarchy)
                    Hide(renderer.gameObject);
            var atmosphere=DarklightAtmosphereController.Current;
            if(atmosphere!=null){winterAtmosphere=atmosphere.EffectsEnabled;atmosphere.SetEffectsEnabled(false);}
            var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();
            winterCameraBounds=follow.bounds;winterCameraOffset=follow.followOffset;winterCameraSize=lab.WorldCamera.orthographicSize;
            follow.bounds=new Rect(-16,-10.6667f,32,21.3334f);follow.followOffset=new Vector2(0,.7f);
            var root=new GameObject("WinterPrologue");winter=root.AddComponent<DarklightWinterPrologue>();
            winter.Initialize(lab,this);Close();
            if(playIntroFilm)PlayStoryFilm(1);
            Notice(mandatoryNewGame
                ?"PRÓLOGO OBRIGATÓRIO · Reúna os 3 selos do Vale para destrancar o portão de Vespera."
                :"O gelo apagou as estradas. As runas ainda lembram o caminho.");
        }
        bool TickWinterPrologue()
        {
            if(winter==null)return false;
            // Never let legacy Main/NewGame routes keep the frozen region alive.
            if(panel=="Main"){ExitWinterPrologue();return true;}
            if(health!=null&&health.IsDead){health.SetMaxHealth(health.MaxHealth,false);winter.ReturnToEntry();Close();Notice("O frio devolve Fabius ao último abrigo. O registro do prólogo está preservado.");}
            TickUI();
            if(winter==null)return true;
            if(Active){
                float dt=lab.CombatDelta;
                if(dt>0){TickFormState(dt);TickVampire(dt);noticeTime=Mathf.Max(0,noticeTime-dt);}
                if(lab.Input.Action("Transform").WasPressedThisFrame())TransformPlayer();

                if(lab.Input.Action("Interact").WasPressedThisFrame())winter.Interact();

            }
            return true;
        }
        public void OpenWinterJournal()
        {
            if(winter==null)return;
            Speak(new[]{"FABIUS|As correntes do guincho cederam de dentro para fora. Sob o gelo, o tambor ainda guarda calor.",
                "FABIUS|A última carga do elevador era gente. O contrapeso desceu depois que os sinos pararam.",
                "FABIUS|Não foi o inverno que apagou o fogo. A cidade extraiu mais energia do que o alicerce suportava."},Close);
        }
        UnityEngine.UI.Image[] winterVestigeGems;
        void UpdateWinterHUD()
        {
            if(winter==null)return;
            objectiveText.text=winter.Objective;
            chapterText.text=winterMandatoryNewGame?"PRÓLOGO · VALE":"PRÓLOGO DE INVERNO";
            messageText.text=noticeTime>0?notice:winter.Hint;
            statusText.text="CALOR "+Mathf.RoundToInt(winter.Warmth)+"% · "+winter.Discoveries+"/3";
            if(winterVestigeGems!=null)
                for(int i=0;i<winterVestigeGems.Length;i++)
                    if(winterVestigeGems[i]!=null)
                    {
                        winterVestigeGems[i].gameObject.SetActive(true);
                        winterVestigeGems[i].sprite=i<winter.Discoveries?DarklightHUD4Bank.VestigeGemOn:DarklightHUD4Bank.VestigeGemOff;
                    }
        }
        bool TryWinterInteraction(out DarklightInteractionTarget target)
        {
            target=default;
            if(winter==null||!Active||lab.Player.Model.State!=CombatState.Neutral)return false;
            Vector2 p=lab.Player.transform.position,at=default;string label=null;
            void Check(Vector2 point,float range,string text){if(label==null&&Vector2.Distance(p,point)<range){at=point;label=text;}}
            Check(DarklightWinterPrologue.Pixel(400,565),1.7f,"EXAMINAR GUINCHO");
            Check(DarklightWinterPrologue.Pixel(1260,590),1.7f,"EXAMINAR ELEVADOR");
            Check(DarklightWinterPrologue.Pixel(720,580),1.3f,"SALVAR ABRIGO E RECUPERAR VIDA");
            Check(winter.MainRoute[^1],1.7f,winter.GateUnlocked?"ENTRAR EM VESPERA (CAP. 1)":"PORTÃO SELADO ("+winter.Discoveries+"/3)");
            Check(winter.MainRoute[0],1.2f,"VOLTAR AO MENU");
            if(label==null)return false;
            target=new DarklightInteractionTarget("winter",label,at);return true;
        }
        public void ExitWinterPrologue(bool enterCampaign=false)
        {
            if(winter==null)return;
            winter.Shutdown();Destroy(winter.gameObject);winter=null;
            foreach(var entry in winterHidden)if(entry.obj!=null)entry.obj.SetActive(entry.active);winterHidden.Clear();
            foreach(var collider in winterHiddenColliders)if(collider!=null)collider.enabled=true;
            winterHiddenColliders.Clear();
            var atmosphere=DarklightAtmosphereController.Current;if(atmosphere!=null)atmosphere.SetEffectsEnabled(winterAtmosphere);
            var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();follow.bounds=winterCameraBounds;follow.followOffset=winterCameraOffset;
            lab.WorldCamera.orthographicSize=winterCameraSize;
            lab.Player.transform.position=winterReturnPosition;lab.Player.GetComponent<Rigidbody2D>().position=winterReturnPosition;
            lab.Player.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
            previewMode=winterPreview;StopPower();
            Progress=winterReturnProgress;RestoreVampire();
            bool runChapterOne=winterMandatoryNewGame;
            winterMandatoryNewGame=false;
            if(enterCampaign&&runChapterOne)BeginChapterOneAfterPrologue(winterNewGameDifficulty,winterExtremeUnlocked);
            else if(enterCampaign&&DarklightProgress.Load()==null)BeginChapterOneAfterPrologue(winterNewGameDifficulty,winterExtremeUnlocked);
            else {Open("Main");if(enterCampaign)Notice("A trilha alcança a campanha. Continue seu save pelo menu.");}
            if(winterVestigeGems!=null)foreach(var g in winterVestigeGems)if(g!=null)g.gameObject.SetActive(false);
        }
    }
}
