using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    [Serializable] public sealed class DarklightWeaponRedesignPage
    {
        public string id,action,attackKey,resourcePath,imageSha256,sourcePath,sourceSha256,status;
        public int skin,weapon,form,direction;
        public int startupFrames,activeFrames;
        public int[] sourceSize,nativeSize,durationMs;
        public float pixelsPerUnit;
        public float[] framePixelsPerUnit;
        public float[] guardContact;
        public string guardContactVisibility;
        public string presentation;
        public bool wholeFigures,loop,fusedEclipse;
        public string[] spriteNames,sourceSpriteNames;
        [NonSerialized] internal Sprite[] frames;
        [NonSerialized] internal bool attempted;
    }
    [Serializable] public sealed class DarklightWeaponRedesignCatalog
    {
        public int schemaVersion;
        public bool complete;
        public string fallbackPolicy;
        public DarklightWeaponRedesignPage[] pages;
    }

    // Attack presentation never returns to the retired character design. Missing
    // techniques share a reviewed whole attack from the same weapon/direction.
    public static class DarklightWeaponRedesignBank
    {
        [Serializable] sealed class IconSheet{public string status;public bool wholeFigures;}
        public const string Root="Darklight/WeaponRedesign20261023/";
        public const string FallbackPolicy="redesign-only-whole-figure-same-direction";
        static readonly Dictionary<int,List<DarklightWeaponRedesignPage>> contexts=new();
        static readonly Dictionary<string,Dictionary<string,Sprite>> sheets=new(StringComparer.Ordinal);
        static readonly HashSet<Sprite> authored=new();
        static readonly Dictionary<string,Sprite> icons=new(StringComparer.Ordinal);
        static readonly Dictionary<(DarklightWeaponRedesignPage,AttackDefinition),bool> wholeMappings=new();
        static readonly Dictionary<(Sprite,float),Sprite> densitySprites=new();
        static readonly MaterialPropertyBlock block=new();
        static bool attempted,iconsAttempted;
        static int Context(int skin,int weapon,int form,int direction)=>((skin*4+weapon)*4+form)*8+direction;
        public static bool Sha256(string value)
        {
            if(value==null||value.Length!=64)return false;
            foreach(char c in value)if(!Uri.IsHexDigit(c))return false;
            return true;
        }
        static bool Size(int[] value)=>value?.Length==2&&value[0]>0&&value[1]>0;
        static bool TimedAction(string action)=>action=="Idle"||action=="Walk"||action=="Run"||
            action=="IdleAlert"||action=="IdleImpatient"||action=="IdleInspect"||
            action=="IdleFatigued"||action=="IdleWounded"||action=="StartMove"||action=="Brake"||action=="Turn";
        static bool TimedStateAction(string action)=>action=="Charging"||action=="Dodge"||action=="Parry"||
            action=="Hurt"||action=="Dead"||action=="Transformation";
        static bool KnownAction(string action)=>TimedAction(action)||TimedStateAction(action)||action=="Attack";
        public static bool ValidPage(DarklightWeaponRedesignPage page)
        {
            if(page==null||string.IsNullOrEmpty(page.id)||page.skin<0||page.skin>1||page.weapon<0||page.weapon>3||
                page.form<0||page.form>3||page.direction<0||page.direction>7||!KnownAction(page.action)||!page.wholeFigures||
                page.status!="visual-reviewed"&&page.status!="imported"&&page.status!="runtime-verified"||
                string.IsNullOrEmpty(page.resourcePath)||!page.resourcePath.StartsWith(Root,StringComparison.Ordinal)||
                page.resourcePath.Contains("..")||page.resourcePath.EndsWith(".png",StringComparison.OrdinalIgnoreCase)||
                !Sha256(page.imageSha256)||!Sha256(page.sourceSha256)||string.IsNullOrEmpty(page.sourcePath)||
                !page.sourcePath.StartsWith("ArtSources/",StringComparison.Ordinal)||page.sourcePath.Contains("..")||
                !Size(page.nativeSize)||!Size(page.sourceSize)||page.pixelsPerUnit<=0||float.IsNaN(page.pixelsPerUnit)||float.IsInfinity(page.pixelsPerUnit)||
                page.spriteNames==null||page.spriteNames.Length==0)return false;
            if(page.framePixelsPerUnit?.Length>0)
            {
                if(page.framePixelsPerUnit.Length!=page.spriteNames.Length)return false;
                foreach(float density in page.framePixelsPerUnit)
                    if(density<=0||float.IsNaN(density)||float.IsInfinity(density))return false;
            }
            if(page.guardContact!=null)
            {
                if(page.guardContact.Length!=2||page.guardContactVisibility!="visible-tooth-junction"&&
                    page.guardContactVisibility!="occluded-projected-in-front-of-torso")return false;
                foreach(float coordinate in page.guardContact)
                    if(float.IsNaN(coordinate)||float.IsInfinity(coordinate)||coordinate<0||coordinate>1)return false;
            }
            foreach(string name in page.spriteNames)if(string.IsNullOrEmpty(name)||!name.StartsWith("Redesign_",StringComparison.Ordinal))return false;
            if(!string.IsNullOrEmpty(page.attackKey)&&page.action!="Attack")return false;
            if(page.sourceSpriteNames?.Length>0)
            {
                if(page.sourceSpriteNames.Length!=page.spriteNames.Length)return false;
                var names=new HashSet<string>(StringComparer.Ordinal);
                foreach(string name in page.sourceSpriteNames)if(string.IsNullOrEmpty(name)||!names.Add(name))return false;
                return true;
            }
            bool authoredAttack=page.action=="Attack"&&page.startupFrames>0&&page.activeFrames>0&&
                page.startupFrames<page.spriteNames.Length&&page.activeFrames<page.spriteNames.Length-page.startupFrames;
            // New state clips follow the existing combat clock directly; they
            // do not need names from a retired character animation to activate.
            if(TimedStateAction(page.action)&&page.action!="Charging"&&page.loop)return false;
            if((!TimedAction(page.action)&&!TimedStateAction(page.action)&&!authoredAttack)||
                page.durationMs?.Length!=page.spriteNames.Length)return false;
            foreach(int duration in page.durationMs)if(duration<=0)return false;
            return true;
        }
        public static bool ValidCatalog(DarklightWeaponRedesignCatalog data)
        {
            if(data==null||data.schemaVersion!=1||data.fallbackPolicy!=FallbackPolicy||data.pages==null)return false;
            var keys=new HashSet<string>(StringComparer.Ordinal);var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var page in data.pages)
                if(!ValidPage(page)||!ids.Add(page.id)||!keys.Add(Context(page.skin,page.weapon,page.form,page.direction)+":"+page.action+":"+(page.attackKey??"")))return false;
            // Completeness is a separate coverage audit, never inferred from a nonempty bank.
            return true;
        }
        static void LoadCatalog()
        {
            if(attempted)return;attempted=true;
            var text=Resources.Load<TextAsset>(Root+"catalog");if(text==null)return;
            var data=JsonUtility.FromJson<DarklightWeaponRedesignCatalog>(text.text);
            if(!ValidCatalog(data)){Debug.LogError("Weapon redesign catalog rejected: invalid descriptor or duplicate context");return;}
            foreach(var page in data.pages)
            {
                if(page.presentation=="Mounted")continue;
                // Archived form 2 is the former Eclipse, not the fused violet/silver form.
                // Its descriptors remain readable, but only explicitly authored fusion
                // pages may enter the active resolver; gaps retain the new Normal art.
                if(page.skin==0&&page.form==2&&(page.weapon==0||page.weapon==2||page.weapon==3)&&!page.fusedEclipse)continue;
                int key=Context(page.skin,page.weapon,page.form,page.direction);
                if(!contexts.TryGetValue(key,out var entries))contexts[key]=entries=new();
                entries.Add(page);
            }
        }
        static bool Load(DarklightWeaponRedesignPage page)
        {
            if(page.attempted)return page.frames!=null;page.attempted=true;
            if(!sheets.TryGetValue(page.resourcePath,out var named))
            {
                named=new(StringComparer.Ordinal);
                foreach(var sprite in Resources.LoadAll<Sprite>(page.resourcePath))
                    if(sprite!=null&&!named.TryAdd(sprite.name,sprite))return false;
                sheets[page.resourcePath]=named;
            }
            var result=new Sprite[page.spriteNames.Length];
            for(int i=0;i<result.Length;i++)
            {
                if(!named.TryGetValue(page.spriteNames[i],out result[i]))return false;
                var sprite=result[i];
                if(sprite.texture.width!=page.nativeSize[0]||sprite.texture.height!=page.nativeSize[1]||
                    Mathf.Abs(sprite.pixelsPerUnit-page.pixelsPerUnit)>.001f)return false;
                // A repaired complete figure can have a different native raster
                // density. Keep its RGBA pixels and the renderer's canonical
                // scale; only express the measured pixels per world unit.
                if(page.framePixelsPerUnit?.Length==result.Length&&
                    Mathf.Abs(page.framePixelsPerUnit[i]-sprite.pixelsPerUnit)>.001f)
                {
                    float density=page.framePixelsPerUnit[i];
                    if(!densitySprites.TryGetValue((sprite,density),out var adjusted))
                    {
                        var pivot=new Vector2(sprite.pivot.x/sprite.rect.width,sprite.pivot.y/sprite.rect.height);
                        adjusted=Sprite.Create(sprite.texture,sprite.rect,pivot,density,0,SpriteMeshType.FullRect);
                        adjusted.name=sprite.name;densitySprites[(sprite,density)]=adjusted;
                    }
                    result[i]=adjusted;
                }
            }
            page.frames=result;foreach(var sprite in result)authored.Add(sprite);return true;
        }
        public static string Action(CombatModel model,Vector2 movement,string livingClip=null)
        {
            if(model.State==CombatState.Attack||model.ActiveThisTick)return "Attack";
            if(model.State!=CombatState.Neutral)return model.State.ToString();
            return !string.IsNullOrEmpty(livingClip)?livingClip:movement.sqrMagnitude>.01f?"Walk":"Idle";
        }
        public static int Frame(DarklightWeaponRedesignPage page,float seconds,string sourceSpriteName=null)
        {
            if(page?.spriteNames==null||page.spriteNames.Length==0)return -1;
            if(page.sourceSpriteNames?.Length>0)return Array.IndexOf(page.sourceSpriteNames,sourceSpriteName);
            if(page.durationMs?.Length!=page.spriteNames.Length)return -1;
            long duration=0;foreach(int ms in page.durationMs)duration+=ms;
            if(duration<=0)return -1;
            double position=Math.Max(0,double.IsNaN(seconds)||double.IsInfinity(seconds)?0:seconds)*1000d;
            position=page.loop?position%duration:Math.Min(position,duration-1);
            for(int i=0;i<page.durationMs.Length;i++){if(position<page.durationMs[i])return i;position-=page.durationMs[i];}
            return page.spriteNames.Length-1;
        }
        public static bool TryResolve(int skin,int weapon,int form,int direction,CombatModel model,Vector2 movement,
            Sprite existing,out Sprite sprite,string livingClip=null,float livingTime=-1)
        {
            sprite=null;if(model==null||skin<0||skin>1||weapon<0||weapon>3||form<0||form>3||direction<0||direction>7)return false;
            LoadCatalog();
            if(skin==0&&(weapon==0||weapon==2||weapon==3)&&form<3)
            {
                if((model.State==CombatState.Attack||model.ActiveThisTick)&&model.Attack!=null)
                    return TryResolveAttack(weapon,form,direction,model,out sprite);
                string requested=Action(model,movement,livingClip);
                float time=model.State==CombatState.Neutral?(livingTime>=0?livingTime:model.Clock):model.StateTime;
                return TryCurrentPose(weapon,form,direction,requested,time,out sprite);
            }
            if(!contexts.TryGetValue(Context(skin,weapon,form,direction),out var entries))return false;
            string action=Action(model,movement,livingClip),attack=model.Attack==null?"":DarklightCombatProfiles.AttackAnimationKey(model.Attack);
            // Named contacts first, then an explicit mapping of an existing phase.
            for(int pass=0;pass<2;pass++)foreach(var page in entries)
            {
                if(page.action!=action||(pass==0?string.IsNullOrEmpty(page.attackKey)||page.attackKey!=attack:!string.IsNullOrEmpty(page.attackKey)))continue;
                float time=model.State==CombatState.Neutral?(livingTime>=0?livingTime:model.Clock):model.StateTime;
                if(!MapsWholeSequence(page,model))continue;
                int index=Frame(page,time,existing?.name);
                if(index<0||!Load(page))continue;
                sprite=page.frames[index];return true;
            }
            return false;
        }
        public static Sprite CurrentIdle(int weapon,int direction,int form=0)
        {
            LoadCatalog();return TryCurrentPose(weapon,form,direction,"Idle",0,out var sprite)?sprite:null;
        }
        // Contact coordinates are authored in the complete sprite's normalized
        // bottom-left space, not in texture/atlas space. Occluded guards retain
        // their projected point for diagnostics, but never emit through the body.
        public static bool TryMotorcycleGuardContact(int form,int direction,Sprite sprite,out Vector2 local,out bool visible)
        {
            local=default;visible=false;
            if(sprite==null||form<0||form>3||direction<0||direction>7)return false;
            LoadCatalog();
            for(int pass=0;pass<(form==0?1:2);pass++)
            {
                int sourceForm=pass==0?form:0;
                if(!contexts.TryGetValue(Context(0,3,sourceForm,direction),out var entries))continue;
                foreach(var page in entries)
                {
                    if(page.action!="Parry"||page.guardContact?.Length!=2||!Load(page)||
                        Array.IndexOf(page.frames,sprite)<0)continue;
                    local=new Vector2((page.guardContact[0]*sprite.rect.width-sprite.pivot.x)/sprite.pixelsPerUnit,
                        (page.guardContact[1]*sprite.rect.height-sprite.pivot.y)/sprite.pixelsPerUnit);
                    visible=page.guardContactVisibility=="visible-tooth-junction";
                    return true;
                }
            }
            return false;
        }
        static bool TryCurrentPose(int weapon,int form,int direction,string requested,float time,out Sprite sprite)
        {
            sprite=null;
            if(weapon==2&&form==0&&DarklightFistsCombatStanceBank.TryPose(requested,direction,time,out sprite))return true;
            for(int sourceFormPass=0;sourceFormPass<(form==0?1:2);sourceFormPass++)
            {
                int sourceForm=sourceFormPass==0?form:0;
                if(!contexts.TryGetValue(Context(0,weapon,sourceForm,direction),out var entries))continue;
                // Missing locomotion/transitions use new Walk or new Idle. Other
                // missing actions hold new Idle rather than revive retired frames.
                string motion=requested=="Run"||requested=="StartMove"||requested=="Brake"||requested=="Turn"?"Walk":"Idle";
                for(int pass=0;pass<3;pass++)
                {
                    if(pass==1&&requested=="Charging"&&TryChargingPose(entries,weapon,time,out sprite))return true;
                    foreach(var page in entries)
                    {
                        string action=pass==0?requested:pass==1?motion:"Idle";
                        if(page.action!=action||!Load(page))continue;
                        int index=page.durationMs?.Length==page.frames.Length?Frame(page,time):
                            Mathf.FloorToInt(Mathf.Max(0,time)*10)%page.frames.Length;
                        if(index<0)continue;sprite=page.frames[index];return true;
                    }
                }
            }
            return false;
        }
        // Reuse the complete authored anticipation, then hold its last windup
        // pose until release/cancel. Active strike frames never loop as charging.
        static bool TryChargingPose(List<DarklightWeaponRedesignPage> entries,int weapon,float time,out Sprite sprite)
        {
            sprite=null;
            string key=weapon==0?"Carregado":weapon==2?"Juízo da Ruína":"Serra de Entrada";
            string fallback=weapon==0?"Leve3":weapon==2?"Ascensão da Ruína":"Dentes Cruzados";
            for(int pass=0;pass<2;pass++)foreach(var page in entries)
            {
                if(page.action!="Attack"||page.attackKey!=(pass==0?key:fallback)||!Load(page))continue;
                int windup=page.startupFrames>0?page.startupFrames:Mathf.Max(1,page.frames.Length-2);
                int index=0;float elapsed=Mathf.Max(0,time)*1000;
                while(index<windup-1)
                {
                    int duration=page.durationMs?.Length==page.frames.Length?page.durationMs[index]:80;
                    if(elapsed<duration)break;
                    elapsed-=duration;index++;
                }
                sprite=page.frames[index];return true;
            }
            return false;
        }
        static bool TryResolveAttack(int weapon,int form,int direction,CombatModel model,out Sprite sprite)
        {
            sprite=null;string key=DarklightCombatProfiles.AttackAnimationKey(model.Attack);
            // Prefer this technique, then the reviewed primary strike of this form.
            // Until all transformed directions are drawn, the new Normal figure
            // keeps the current identity; it is never recolored into a fake form.
            for(int sourceFormPass=0;sourceFormPass<(form==0?1:2);sourceFormPass++)
            {
                int sourceForm=sourceFormPass==0?form:0;
                if(!contexts.TryGetValue(Context(0,weapon,sourceForm,direction),out var entries))continue;
                for(int pass=0;pass<2;pass++)foreach(var page in entries)
                {
                    if(page.action!="Attack"||page.attackKey!=(pass==0?key:weapon==0?"Leve1":weapon==3?"Serra de Entrada":"Direto da Ruína")||!Load(page))continue;
                    int count=page.frames.Length,index;
                    var attack=model.Attack;float time=Mathf.Max(0,DarklightAttackFrameTiming.PresentationTime(model));
                    if(page.startupFrames>0&&page.activeFrames>0)
                    {
                        int start,countInPhase;float progress;
                        if(time<attack.startup){start=0;countInPhase=page.startupFrames;progress=time/Mathf.Max(.0001f,attack.startup);}
                        else if(time<attack.startup+attack.active){start=page.startupFrames;countInPhase=page.activeFrames;progress=(time-attack.startup)/Mathf.Max(.0001f,attack.active);}
                        else {start=page.startupFrames+page.activeFrames;countInPhase=count-start;progress=(time-attack.startup-attack.active)/Mathf.Max(.0001f,attack.recovery);}
                        index=start+Mathf.Min(countInPhase-1,Mathf.FloorToInt(Mathf.Clamp01(progress)*countInPhase));
                    }
                    else if(count==1)index=0;
                    else if(count==2)index=time<attack.startup?0:1;
                    else if(time<attack.startup)
                        index=Mathf.Min(count-3,Mathf.FloorToInt(time/Mathf.Max(.0001f,attack.startup)*(count-2)));
                    else index=time<attack.startup+attack.active?count-2:count-1;
                    sprite=page.frames[index];return true;
                }
            }
            return false;
        }
        static bool MapsWholeSequence(DarklightWeaponRedesignPage page,CombatModel model)
        {
            if(!(page.sourceSpriteNames?.Length>0))return true;
            var attack=page.action=="Attack"?model.Attack:null;
            if(wholeMappings.TryGetValue((page,attack),out bool valid))return valid;
            // Validate the original consumer for every phase before replacing the
            // first frame. An incomplete map keeps the whole original sequence.
            var probe=new CombatModel(model.Loadout);float angle=page.direction*Mathf.PI/4;
            var facing=new Vector2(-Mathf.Sin(angle),-Mathf.Cos(angle));
            var input=new CombatInput{aim=facing,move=page.action=="Walk"?facing:Vector2.zero};
            valid=page.action=="Walk"||attack!=null&&probe.TryAirFollowup(attack,input);
            float duration=attack!=null?attack.Duration:1;
            if(duration<=0||duration>10)valid=false;
            for(int tick=0;valid&&tick<=Mathf.CeilToInt(duration*1000);tick++)
            {
                if(attack!=null&&probe.State!=CombatState.Attack)break;
                var original=TodayCharacterBank.Resolve(page.skin,0,page.weapon,page.direction,probe,input.move);
                if(original==null||Array.IndexOf(page.sourceSpriteNames,original.name)<0){valid=false;break;}
                probe.Tick(.001f,input);
            }
            wholeMappings[(page,attack)]=valid;return valid;
        }
        public static bool IsAuthored(Sprite sprite)=>sprite!=null&&(authored.Contains(sprite)||DarklightFistsCombatStanceBank.IsAuthored(sprite));
        public static Sprite Icon(int weapon,int form,Sprite fallback)
        {
            if(weapon<0||weapon>2||form<0||form>3)return fallback;
            if(!iconsAttempted)
            {
                iconsAttempted=true;
                var text=Resources.Load<TextAsset>(Root+"EquipmentIcons");
                var descriptor=text==null?null:JsonUtility.FromJson<IconSheet>(text.text);
                if(descriptor?.wholeFigures==true&&(descriptor.status=="visual-reviewed"||descriptor.status=="imported"||descriptor.status=="runtime-verified"))
                    foreach(var sprite in Resources.LoadAll<Sprite>(Root+"EquipmentIcons"))if(sprite!=null)icons[sprite.name]=sprite;
            }
            return icons.TryGetValue("Redesign_Icon_Weapon"+weapon+"_Form"+form,out var selected)?selected:fallback;
        }
        public static void ApplyAuthoredOwnership(SpriteRenderer renderer,bool forceWhole=false)
        {
            if(renderer==null||!forceWhole&&!IsAuthored(renderer.sprite))return;
            renderer.GetPropertyBlock(block);
            // This PNG already contains the selected form, skin, eyes and weapons.
            // Old owner IDs/palette selectors can otherwise erase the new blade.
            block.SetFloat("_WholeSprite",1);block.SetFloat("_WholeFrameId",0);block.SetFloat("_VampireForm",0);
            block.SetFloat("_DarkForm",0);block.SetFloat("_Physique",0);block.SetFloat("_LayerOcclusion",0);
            block.SetFloat("_EraseHead",0);block.SetFloat("_RuinFists",0);block.SetFloat("_AlphaClip",.1f);
            block.SetTexture("_VampireMask",Texture2D.blackTexture);block.SetVector("_CanonicalSkinShift",Vector4.zero);
            renderer.SetPropertyBlock(block);
        }
        public static void ClearCache()
        {
            DarklightFistsCombatStanceBank.ClearCache();
            foreach(var sprite in densitySprites.Values)if(sprite!=null)
            {
                if(Application.isPlaying)UnityEngine.Object.Destroy(sprite);
                else UnityEngine.Object.DestroyImmediate(sprite);
            }
            densitySprites.Clear();attempted=iconsAttempted=false;contexts.Clear();sheets.Clear();authored.Clear();icons.Clear();wholeMappings.Clear();
        }
    }
}
