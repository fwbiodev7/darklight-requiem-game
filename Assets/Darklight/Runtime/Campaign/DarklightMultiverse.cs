using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public enum DarklightVisitor { None, MossDetonator, NeonRevenant, AshRonin }
    public readonly struct DarklightMultiverseEntry
    {
        public readonly int Chapter,Art;public readonly string Title,Text;public readonly DarklightVisitor Challenge;
        public DarklightMultiverseEntry(int chapter,int art,string title,string text,DarklightVisitor challenge=DarklightVisitor.None)
        {Chapter=chapter;Art=art;Title=title;Text=text;Challenge=challenge;}
    }
    public static class DarklightMultiverseCatalog
    {
        public static readonly DarklightMultiverseEntry[] Entries={
            new(0,0,"CARTAZ DO PEDREIRO","O mestre da oficina procura um viajante que mede tudo em blocos. Na margem do cartaz, a assinatura STEVE e uma conta de três paredes desmontadas."),
            new(0,1,"PORTA DO MINEIRO","A oficina lacrou esta passagem depois de ouvir passos entre as pedras. Marcas quadradas avançam para dentro. Leia e volte a tocar o selo para enfrentar o Detonador Musgoso.",DarklightVisitor.MossDetonator),
            new(2,2,"VIGIA SEM ROSTO","O sacristão desenhou uma figura alta nas páginas do inventário: um homem do Fim que levava pedras do altar. Dois riscos brancos assinalam onde seus olhos deveriam estar."),
            new(2,3,"FERRAMENTA EXTRAVIADA","A picareta azul foi guardada junto às ferramentas da cripta. Seu cabo traz um aviso: não cave sob os próprios pés. Quatro cubos permanecem intactos, apesar dos séculos."),
            new(1,4,"CLÍNICA DA ÚLTIMA NOITE","Um terminal ainda oferece reparos a um cliente chamado V. Entre os registros há a voz de um músico e o endereço de uma cidade que nunca amanhece. Leia e toque novamente para enfrentar o espectro do terminal.",DarklightVisitor.NeonRevenant),
            new(4,5,"SANTUÁRIO DA RAPOSA","Uma pequena raposa conduz ao abrigo entre as raízes. Na pedra, um viajante gravou a ilha de Tsushima e deixou um voto ao vento. Leia e toque novamente para aceitar o duelo do ronin.",DarklightVisitor.AshRonin),
            new(3,6,"A FAIXA CATALOGADA","A etiqueta do laboratório registra um tecido coberto por cinza, recolhido de uma fenda costeira. O técnico anotou que a fumaça conserva o cheiro de sal mesmo dentro de um frasco fechado."),
            new(5,7,"O ÚLTIMO PEREGRINO","O peregrino aquece as mãos junto à espada fincada. Veio por terras onde os mortos retornam às fogueiras e seguiu uma graça dourada até perdê-la sob o eclipse. Guarda este recuo para quem ainda precisa atravessar as pontes. A chama oferece descanso, mas somente os santuários do Véu guardam seu caminho."),
            new(6,8,"O ÚLTIMO CAVALO","Um cartaz preso à entrada da cripta promete recompensa por Arthur Morgan. Atrás, alguém desenhou um cavalo e escreveu: enterrem-me onde o sol ainda alcance a relva."),
            new(7,9,"CONTRATO DO LOBO BRANCO","O vigia encontrou o contrato preso à grade da ponte. Duas espadas aparecem sob um medalhão de lobo. O pagamento aguarda um caçador capaz de distinguir um monstro de uma maldição."),
            new(8,10,"PEDRA DA VOZ","As letras desta pedra parecem ter sido abertas pelo som. Um viajante do norte tentou chamar o céu através do Véu. A rocha guarda o eco; o vento não o devolve."),
            new(9,11,"A AGÊNCIA VAZIA","Uma guitarra repousa junto a uma conta de reparos. Três nomes assinam o papel: Dante, Vergil e Nero. A última linha pede que alguém mantenha a porta aberta para o irmão que voltar.")
        };
    }
    public sealed partial class DarklightProgress
    {
        public int multiverseRead,multiverseDefeated;
        public bool ReadMultiverse(int index)
        {if(index<0||index>=DarklightMultiverseCatalog.Entries.Length)return false;int bit=1<<index;if((multiverseRead&bit)!=0)return false;multiverseRead|=bit;return true;}
        public bool ClaimVisitor(DarklightVisitor visitor)
        {if(visitor<DarklightVisitor.MossDetonator||visitor>DarklightVisitor.AshRonin)return false;int bit=1<<(int)visitor;if((multiverseDefeated&bit)!=0)return false;multiverseDefeated|=bit;Award(80);shards++;return true;}
    }
    public sealed partial class DarklightCampaign
    {
        readonly Dictionary<int,Vector2> multiversePoints=new();
        readonly List<DarklightEnemy> visitors=new();
        readonly HashSet<int> visitorStarted=new();
        bool maelisPresent;Vector2 maelisPoint;
        public IReadOnlyList<DarklightEnemy> MultiverseEnemies=>visitors;
        internal static Sprite[] MultiverseFrames(string name)
        {
            var sprites=Resources.LoadAll<Sprite>("Darklight/Multiverse/"+name);
            System.Array.Sort(sprites,(a,b)=>string.CompareOrdinal(a.name,b.name));return sprites;
        }
        void BuildMultiverse(int chapter)
        {
            multiversePoints.Clear();visitors.Clear();visitorStarted.Clear();maelisPresent=false;if(Training)return;
            var props=MultiverseFrames("Relics");
            for(int i=0;i<DarklightMultiverseCatalog.Entries.Length;i++)
            {
                var e=DarklightMultiverseCatalog.Entries[i];if(e.Chapter!=chapter||e.Art>=props.Length)continue;
                // Use existing walkable anchors; props do not add collision across paths.
                Vector2 point=PlaceMultiverse(i);
                multiversePoints.Add(i,point);AddProp("VestígioMultiversal_"+i,props[e.Art],point,e.Art==1?2.5f:1.7f);
                if(i==7)BuildPeregrino(point);
            }
            if(chapter==0||chapter==1||chapter==3)
            {
                var frames=MultiverseFrames("Maelis");if(frames.Length!=8)return;
                maelisPoint=Map.SafeSpawn(Map.Ally+Vector2.left*3);maelisPresent=true;
                var npc=new GameObject("MaelisCartografaDasFendas");npc.transform.SetParent(levelRoot,false);npc.transform.position=maelisPoint;
                var r=npc.AddComponent<SpriteRenderer>();r.sharedMaterial=pixelMaterial;r.sprite=frames[0];r.sortingOrder=DarklightSorting.OrderForY(maelisPoint.y);
                npc.AddComponent<DarklightNPCView>().frames=frames;
            }
        }
        Vector2 PlaceMultiverse(int index)
        {
            // Keep the discovery off the checkpoint interaction radius and the arena centers.
            Vector2 origin=index==7?Map.Relic+Vector2.left*5:Map.Relic;
            Vector2 best=Map.SafeSpawn(Map.Relic);float bestScore=float.NegativeInfinity;
            for(int ring=1;ring<=5;ring++)for(int step=0;step<16;step++)
            {
                float angle=(step+index*.37f)*Mathf.PI/8;
                Vector2 point=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(ring*2);
                if(!Map.ClearPoint(point))continue;
                float clearance=Vector2.Distance(point,CheckpointPoint)-5.2f;
                foreach(var checkpoint in Map.Checkpoints)clearance=Mathf.Min(clearance,Vector2.Distance(point,checkpoint)-5.2f);
                clearance=Mathf.Min(clearance,Vector2.Distance(point,Map.Ally)-3.2f);
                clearance=Mathf.Min(clearance,Vector2.Distance(point,Map.Relic)-3.2f);
                clearance=Mathf.Min(clearance,Vector2.Distance(point,Map.Portal)-3.2f);
                foreach(var previous in multiversePoints.Values)clearance=Mathf.Min(clearance,Vector2.Distance(point,previous)-4f);
                float score=clearance<0?clearance*100:20-Vector2.Distance(point,origin);
                if(score>bestScore){bestScore=score;best=point;}
            }
            return best;
        }
        void BuildPeregrino(Vector2 hearth)
        {
            // Existing whole-figure visitor art, presented as a quiet local traveller.
            var frames=MultiverseFrames("AshRonin");if(frames.Length!=8)return;
            var npc=new GameObject("UltimoPeregrino");npc.transform.SetParent(levelRoot,false);
            npc.transform.position=Map.SafeSpawn(hearth+Vector2.up*.7f+Vector2.left*.65f);
            var renderer=npc.AddComponent<SpriteRenderer>();renderer.sharedMaterial=pixelMaterial;renderer.sprite=frames[0];
            renderer.transform.localScale=Vector3.one*(1.6f/Mathf.Max(.01f,frames[0].bounds.size.y));
            npc.AddComponent<DarklightNPCView>().frames=frames;
        }
        void ConsiderMultiverse(System.Action<string,string,Vector2,float> consider)
        {
            foreach(var p in multiversePoints)consider("multiverse_"+p.Key,DarklightMultiverseCatalog.Entries[p.Key].Title,p.Value,1.75f);
            if(maelisPresent)consider("maelis","FALAR: MAELIS, CARTÓGRAFA DAS FENDAS",maelisPoint,2.5f);
        }
        bool InteractMultiverse(string id)
        {
            if(id=="maelis")
            {
                Speak(new[]{"MAELIS|Sou cartógrafa. Marco os recuos seguros e registro o que as fendas deixam nas estradas.",
                    "MAELIS|Os cartazes e santuários guardam ecos de viajantes. Leia o vestígio e interaja outra vez para aceitar um desafio. Derrotá-los rende uma memória; a recompensa não se repete.",
                    "MAELIS|As oficinas guardam as ferramentas. Os jardins, os pequenos santuários. Quando um objeto parece fora de lugar, procuro primeiro quem o recolheu.",
                    "FABIUS|Marque o caminho de volta. Eu procuro os outros."});return true;
            }
            if(!id.StartsWith("multiverse_",System.StringComparison.Ordinal))return false;
            if(!int.TryParse(id.Substring(11),out int index)||!multiversePoints.TryGetValue(index,out var point))return true;
            if(CanRecordChallenges)Progress.UnlockChallenge(DarklightChallenge.PastEchoes);
            var e=DarklightMultiverseCatalog.Entries[index];
            if(Progress.ReadMultiverse(index))
            {AwardExperience(15);SaveCheckpoint();Speak(new[]{"VESTÍGIO DO VÉU|"+e.Text});return true;}
            if(e.Challenge==DarklightVisitor.None){Speak(new[]{"VESTÍGIO DO VÉU|"+e.Text});return true;}
            if((Progress.multiverseDefeated&(1<<(int)e.Challenge))!=0){Notice("ECO PACIFICADO · RECOMPENSA JÁ RECOLHIDA");return true;}
            if(visitorStarted.Contains(index)){Notice("O VIAJANTE AINDA ESTÁ POR PERTO");return true;}
            if(SpawnVisitor(e.Challenge,point+Vector2.down*1.6f))visitorStarted.Add(index);
            return true;
        }
        bool SpawnVisitor(DarklightVisitor visitor,Vector2 position)
        {
            var frames=MultiverseFrames(visitor.ToString());
            if(frames.Length!=8){Notice("ENCONTRO SEM ARTE COMPLETA");return false;}
            var obj=new GameObject(visitor.ToString());obj.transform.SetParent(levelRoot,false);obj.transform.position=Map.SafeSpawn(position);
            var art=new GameObject("Sprite").AddComponent<SpriteRenderer>();art.transform.SetParent(obj.transform,false);art.sharedMaterial=pixelMaterial;art.sprite=frames[0];
            var body=obj.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            obj.AddComponent<CircleCollider2D>().radius=.3f;
            var hp=obj.AddComponent<HealthSystem>();obj.AddComponent<DarklightCombatant>();
            var enemy=obj.AddComponent<DarklightEnemy>();enemy.kind=visitor==DarklightVisitor.MossDetonator?RequiemEnemyKind.Crawler:RequiemEnemyKind.Hunter;
            enemy.poses=new[]{frames[0],frames[1],frames[2],frames[3]};enemy.attackFrames=new[]{frames[4],frames[4],frames[5],frames[6]};
            enemy.ConfigureVisitor(visitor,frames[7]);hp.SetMaxHealth(130+Progress.chapter*12,false);visitors.Add(enemy);AddEnemyBar(enemy);
            Notice(visitor==DarklightVisitor.MossDetonator?"DETONADOR MUSGOSO":visitor==DarklightVisitor.NeonRevenant?"ESPECTRO NEON":"RONIN DAS CINZAS");return true;
        }
        bool RewardVisitor(DarklightEnemy enemy)
        {
            if(enemy.Visitor==DarklightVisitor.None)return false;
            int previousLevel=Progress.level;
            if(Progress.ClaimVisitor(enemy.Visitor))
            {
                health.SetMaxHealth(Progress.MaxHealth,false);
                if(Progress.level>previousLevel)
                    DarklightPixelFXBank.PlayLevelUp(lab.Player.transform.position+Vector3.up*.8f,PresentedForm,EquippedCosmetic==1);
                SaveCheckpoint();Notice("ECO PACIFICADO · +80 XP · +1 FRAGMENTO");
            }
            return true;
        }
    }
}
