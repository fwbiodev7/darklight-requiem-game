using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Darklight
{
    public readonly struct DarklightInteractionTarget
    {
        public readonly string Id,Label;public readonly Vector2 Point;
        public DarklightInteractionTarget(string id,string label,Vector2 point){Id=id;Label=label;Point=point;}
    }
    public sealed partial class DarklightCampaign
    {
        RectTransform interactionButton;Image interactionBackground;Text interactionText,interactionKey;
        readonly System.Collections.Generic.Dictionary<Vector2,Vector2> interactionAnchors=new();
        DarklightMapDefinition interactionMap;
        Vector2 InteractionAnchor(Vector2 authored){if(interactionMap!=Map){interactionAnchors.Clear();interactionMap=Map;}if(!interactionAnchors.TryGetValue(authored,out var point)){point=Map.SafeSpawn(authored);interactionAnchors[authored]=point;}return point;}
        public Vector2 CheckpointPoint=>InteractionAnchor(Map.Spawn+Vector2.up*1.8f);
        int interactionClickFrame=-1;
        public bool InteractionClickConsumed=>interactionClickFrame==Time.frameCount;
        public bool TryGetInteraction(out DarklightInteractionTarget target)
        {
            if(WinterPrologueActive)return TryWinterInteraction(out target);
            target=default;if(Training||!Active||Map==null||lab.Player.Model.State!=CombatState.Neutral||WearingHeadphones)return false;
            Vector2 player=lab.Player.transform.position;float best=float.MaxValue;DarklightInteractionTarget nearest=default;
            void Consider(string id,string label,Vector2 authored,float range) =>
                ConsiderPoint(id,label,InteractionAnchor(authored),range);
            void ConsiderPoint(string id,string label,Vector2 point,float range)
            {
                float distance=(point-player).sqrMagnitude;
                if(distance>range*range||distance>=best||!DarklightNavigation.Clear(player,point))return;
                best=distance;nearest=new DarklightInteractionTarget(id,label,point);
            }
            if(AbyssSecretAvailable)Consider("abyss_motor","DESPERTAR MOTOR SELADO",AbyssSecretPoint,2.1f);
            if(ExploringNewRegion)
            {
                Consider("region_exit","SAIR DA REGIÃO",Map.Portal,2.5f);
                for(int i=0;i<Map.Art.areas.Length;i++)Consider("memory_"+i,"LER: "+Map.Art.areas[i].name,Map.Art.World(Map.Art.areas[i].point),2.3f);
            }
            else
            {
                if(finalDuelOpponent!=null && !finalDuelOpponent.Resolved && !finalDuelOpponent.Health.IsDead)return false;
                if(FinalRitualReady)
                {
                    Consider(RitualClue,"LER A INSCRIÇÃO",RitualCluePoint,1.55f);
                    for(int i=0;i<RitualSeals.Length;i++)
                        Consider(RitualSealPrefix+i,"ATIVAR SELO: "+RitualSeals[i],RitualSealPoint(i),1.55f);
                }
                if(CampaignPortalVisible && campaignPortal.IsReady)ConsiderPoint("portal","ATRAVESSAR PORTAL",CampaignPortalPoint,2.5f);
                if(AwaitingLucius)Consider("lucius_duel","CONFRONTAR LUCIUS",Map.Arenas[3],2.75f);
                if(!Progress.relics[Progress.chapter])Consider("relic","RECOLHER MEMÓRIA",Map.Relic,2.3f);
                if(NarrativeTarget(out var narrative))Consider(narrative.Id,narrative.Label,narrative.Point,2.7f);
                if(RegionAtmosphereTarget(out var environmental))Consider(environmental.Id,environmental.Label,environmental.Point,2.2f);
                if(!encounterStarted)
                {
                    if(levelRoot.Find("IcaroNox")!=null)Consider("ally","FALAR: "+AllyName,Map.Ally,2.7f);
                    else if(ladyAlly!=null)ConsiderPoint("ally","FALAR: LADY",ladyAlly.transform.position,2.7f);
                    else if(levelRoot.Find("LyraMoreau")!=null)Consider("ally","FALAR: "+AllyName,Map.Ally,2.7f);
                }
                if(!encounterStarted)Consider("checkpoint","SALVAR E RECUPERAR VIDA",CheckpointPoint,2.3f);
            }
            ConsiderMultiverse(Consider);
            ConsiderDivineLegacy(ConsiderPoint);
            target=nearest;return nearest.Id!=null;
        }
        public bool TryInteract()
        {
            if(!TryGetInteraction(out var target))return false;
            PerformInteraction(target);return true;
        }
        void TickInteractionInput()
        {
            if(interactionButton==null&&uiRoot!=null)
            {
                interactionButton=RectAt(uiRoot,"BotaoInteragir",234,244,176,22);
                interactionBackground=interactionButton.gameObject.AddComponent<Image>();interactionBackground.raycastTarget=false;
                DarklightHUD4Bank.ApplyPanel(interactionBackground);
                interactionKey=DarklightHUDTheme.Key(interactionButton,font,"TeclaInteragir",5,4,19,14);
                var keyBg=interactionKey.transform.parent!=null?interactionKey.transform.parent.GetComponent<Image>():null;if(keyBg!=null)DarklightHUD4Bank.ApplyKey(keyBg);
                interactionText=TextAt(interactionButton,"Acao",26,4,128,14,6);interactionText.alignment=TextAnchor.MiddleCenter;interactionText.horizontalOverflow=HorizontalWrapMode.Wrap;interactionText.verticalOverflow=VerticalWrapMode.Truncate;
                var goldKey=ImageAt(interactionButton,"ChaveHUD4",158,5,11,11,DarklightHUD4Bank.KeyGold);goldKey.preserveAspect=true;goldKey.material=null;
                DarklightHUD4Bank.SharpenAllTexts(interactionButton,3);
            }
            if(interactionButton==null)return;
            bool available=TryGetInteraction(out var target);interactionButton.gameObject.SetActive(available);if(!available)return;
            var actionPosition=new Vector2(239,WinterPrologueActive?-246:-250);
            if(interactionButton.anchoredPosition!=actionPosition)interactionButton.anchoredPosition=actionPosition;
            SetKeyHint(interactionKey,ref interactTouchIcon,"Interact",11);interactionText.text=target.Label;
            bool hover=Mouse.current!=null&&RectTransformUtility.RectangleContainsScreenPoint(interactionButton,Mouse.current.position.ReadValue());
            interactionBackground.color=hover?new Color(1.15f,1.06f,.92f,1f):Color.white;
            if(hover&&Mouse.current.leftButton.wasPressedThisFrame){interactionClickFrame=Time.frameCount;PerformInteraction(target);interactionButton.gameObject.SetActive(false);}
        }
        DarklightEnemy finalDuelOpponent;
        void BeginFinalDuel()
        {
            if(TryStartNeroTruce(BeginFinalDuel))return;
            StopNeroAlly();
            var lines=new System.Collections.Generic.List<string>();
            if(NeroTruceActive)lines.Add("NERO|Eu seguro a passagem. Você veio até aqui para encarar Lucius.");
            lines.Add("LUCIUS|Você ainda aperta o punho antes de erguer a espada. Eu dizia para respirar primeiro.");
            lines.Add("FABIUS|E eu sempre esperava você contar até três.");
            lines.Add("LUCIUS|Um.");
            lines.Add("FABIUS|Dois.");
            lines.Add("LUCIUS|A gente prometeu que nunca ia chegar ao três de lados opostos.");
            lines.Add("FABIUS|Ainda dá tempo de baixar a espada, Lucius.");
            lines.Add("LUCIUS|Olha pra mim, irmão. Três.");
            PlayStoryFilm(6,()=>SpeakLuciusCinematic(lines.ToArray(), Map.SafeSpawn(Map.Arenas[3], .32f), true, ()=>
            {
                Vector2 origin=Map.Arenas[3];
                Vector2 stand=Map.SafeSpawn(origin+Vector2.down*1.8f);
                lab.Player.transform.position=stand;
                lab.Player.GetComponent<Rigidbody2D>().position=stand;
                finalDuelOpponent=SpawnLucius(origin);
                Objective="CONFRONTE LUCIUS";
            }));
        }
        void ChooseLuciusStance(int stance)
        {
            Progress.luciusStance=stance;
            SaveCheckpoint();
            Close();
            if(Progress.chapter==DarklightStory.Chapters.Length-1 && chapterCleared)BeginFinalDuel();
        }
        void PerformInteraction(DarklightInteractionTarget target)
        {
            if(WinterPrologueActive){winter.Interact();return;}
            if(InteractDivineLegacy(target.Id))return;
            if(InteractMultiverse(target.Id))return;
            if(InteractAbyssSecret(target.Id))return;
            if(ExploringNewRegion)
            {
                if(target.Id=="region_exit"){Open("Regions");return;}
                int area=int.Parse(target.Id.Substring(7));Speak(new[]{"MEMÓRIA DO VÉU|"+Map.Art.areas[area].description});return;
            }
            if(InteractFinalRitual(target.Id))return;
            if(InteractRegionAtmosphere(target.Id))return;
            if(InteractNarrative(target.Id))return;
            if(target.Id=="portal")
            {
                if (Active && !phaseLoading && CampaignPortalVisible && campaignPortal.IsReady)
                    StartCoroutine(EnterCampaignExit());
                return;
            }
            if(target.Id=="lucius_duel")
            {
                if (!AwaitingLucius) return;
                if (Progress.luciusStance==0) Open("LuciusStance");
                else BeginFinalDuel();
                return;
            }

            if(target.Id=="relic")
            {
                Progress.relics[Progress.chapter]=true;Progress.shards++;AwardExperience(45);health.SetMaxHealth(Progress.MaxHealth);Progress.potions=Mathf.Min(9,Progress.potions+1);
                var fragment=levelRoot.Find("Fragmento");if(fragment!=null){fragment.gameObject.SetActive(false);Destroy(fragment.gameObject);}
                Notice("MEMÓRIA RECUPERADA: +45 XP, +1 ELIXIR");SaveCheckpoint();return;
            }
            if(target.Id=="checkpoint")
            {
                health.FullHeal();Progress.RecordReturnPoint(Progress.chapter,Progress.checkpoint,Map.SafeSpawn(target.Point),Map.LayoutRevision);
                if(SaveCheckpoint()){PulseCheckpoint();Notice("CHECKPOINT SALVO - VIDA RESTAURADA");}return;
            }
            if(Progress.chapter>=2 && Progress.luciusStance==0)
            {
                Open("LuciusStance");
                return;
            }
            if(Progress.chapter==1)
            {
                Speak(new[]{"ÍCARO NOX|Este distrito guarda memórias que o Véu ainda não conseguiu apagar. Para abrir passagem, siga os selos. " + Objective});
                return;
            }
            if(Progress.chapter==0)Speak(new[]{"LADY|Fabius, derrote os guardas no fim da rua. O portal abre quando o último cair.","LADY|O mapa revela o que você explorou. Procure as memórias e volte ao checkpoint para recuperar vida.","LADY|Golpes dourados aceitam parry. O anel vermelho exige esquiva. "+Objective});
            else Speak(new[]{AllyName+"|"+(ExpandedChapter?MissionDescription+" "+Objective:"Siga os selos. "+Objective)});
        }
    }
}


