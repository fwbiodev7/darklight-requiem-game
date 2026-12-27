using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        readonly List<DarklightEnemy> divineEnemies = new();
        readonly List<Vector2> divinePoints = new();
        int divineRegion = -1, divinePuzzle; bool divineTrial, divineWon, divineScene;
        float divineTime, divineStorm, divineAmbient; Vector2 divineWarning;
        bool divineWarningActive; GameObject divineStormMarker;
        const float DivineStormDuration = 18f, DivineStormInterval = 2.2f, DivineStormRadius = 1.25f;
        public bool DivineTrialActive => divineTrial;
        public int DivineSanctuary => divineRegion;
        public Vector2 DivineSanctuaryPoint => divinePoints.Count > 0 ? divinePoints[0] : Vector2.zero;
        void BuildDivineLegacy(int chapter)
        {
            divineRegion = chapter == 4 ? 0 : chapter == 6 ? 1 : -1;
            ClearDivineStormWarning();
            divineEnemies.Clear(); divinePoints.Clear(); divineTrial = divineWon = divineScene = false; divineAmbient = 0;
            if (divineRegion < 0 || Training || ExploringNewRegion) return;
            // Fit the whole sanctuary, including its approach, around existing encounters.
            Vector2[] offsets = { Vector2.zero, new(-3.1f,.5f), new(3.3f,1.5f), new(3.1f,-1.2f), new(-2.8f,-2.2f) };
            Vector2 center=Map.Relic+Vector2.left*6;
            float best=float.NegativeInfinity;
            Physics2D.SyncTransforms();
            for(int ring=0;ring<5;ring++)
            for(int step=0;step<16;step++)
            {
                float angle=step*Mathf.PI/8;
                Vector2 candidate=Map.Relic+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(6+ring*1.5f);
                if(!Map.ClearPoint(candidate)||!Map.ClearPoint(candidate+Vector2.down))continue;
                float space=Vector2.Distance(candidate,Map.Relic)-5;
                foreach(var point in multiversePoints.Values)space=Mathf.Min(space,Vector2.Distance(candidate,point)-6);
                foreach(var cp in Map.Checkpoints)space=Mathf.Min(space,Vector2.Distance(candidate,cp)-5);
                foreach(var arena in Map.Arenas)space=Mathf.Min(space,Vector2.Distance(candidate,arena)-5);
                space=Mathf.Min(space,Vector2.Distance(candidate,Map.Ally)-5);
                foreach(var offset in offsets)
                    if(!Map.ClearPoint(candidate+offset)||!DarklightNavigation.Clear(candidate,candidate+offset))space-=8;
                float score=Mathf.Min(space,1.5f)-ring*.13f;
                if(score>best){best=score;center=candidate;}
            }
            for (int i = 0; i < offsets.Length; i++) divinePoints.Add(InteractionAnchor(center + offsets[i]));
            PlaceDivineProp("Santuário", divineRegion, 0, 3.5f);
            PlaceDivineProp("Estátua", divineRegion == 0 ? 2 : 3, 2, 2.5f);
            for (int i = 1; i <= 3; i++) if (i != 2) PlaceDivineProp("Inscrição", 6, i, .9f);
            PlaceDivineProp("Relíquia", divineRegion == 0 ? 4 : 5, 0, .8f);
            PlaceDivineProp("Selo dos irmãos", 7, 4, 1.1f);
        }
        void PlaceDivineProp(string title, int art, int point, float height)
        {
            var sprite = DarklightThunderBank.Legacy(art); if (sprite == null) return;
            AddProp("Legados Divinos — " + title, sprite, divinePoints[point], height);
        }
        void ConsiderDivineLegacy(Action<string,string,Vector2,float> consider)
        {
            if (divineRegion < 0 || divinePoints.Count != 5 || encounterStarted || divineScene) return;

            for (int i = 0; i < 3; i++) consider("divine_memory_" + i, divineTrial && divineRegion == 0 && divineEnemies.Count == 0 ? "ESCOLHER POSSIBILIDADE: " + new[] { "ABRIGO", "PONTE", "AMANHÃ" }[i] : "LER: " + DarklightDivineLore.MemoryTitles[divineRegion * 3 + i], divinePoints[i + 1], 1.5f);
            bool owned = divineRegion == 0 ? Progress.EternityLegacy : Progress.ThunderLegacy;
            consider("divine_relic", owned ? "CONTEMPLAR LEGADO CONSAGRADO" : divineWon ? "RECEBER LEGADO DIVINO" : divineTrial ? "CONSULTAR PROVAÇÃO" : "INICIAR PROVAÇÃO DIVINA", divinePoints[0], 1.6f);
            consider("divine_oath", "O JURAMENTO DOS DOIS IRMÃOS", divinePoints[4], 1.5f);
        }
        bool InteractDivineLegacy(string id)
        {
            if (!id.StartsWith("divine_", StringComparison.Ordinal) || divineRegion < 0) return false;
            if (id.StartsWith("divine_memory_", StringComparison.Ordinal))
            {
                if (!int.TryParse(id.Substring(14), out int choice) || choice < 0 || choice > 2) return true;
                if (divineTrial && divineRegion == 0 && divineEnemies.Count == 0)
                {
                    if (DarklightDivineLore.AcceptPossibility(divinePuzzle, choice)) divinePuzzle++;
                    else divinePuzzle = 0;
                    divineWon = divinePuzzle == 3;
                    if (divineWon) { divineTrial = false; Notice("A MEMÓRIA FINAL DESPERTOU. RECUPERE O FRAGMENTO."); }
                    else Notice(divinePuzzle == 0 ? "A MEMÓRIA SE DESFEZ. PRIMEIRO, ABRA UM CAMINHO PARA QUEM FOGE." : "UMA POSSIBILIDADE PERMANECE ACESA. " + divinePuzzle + "/3");
                }
                else { Progress.divineMemoryMask |= 1 << (divineRegion * 3 + choice); SaveCheckpoint(); Speak(new[] { "INSCRIÇÃO SEM NOME|" + DarklightDivineLore.Memories[divineRegion * 3 + choice] }); }
                return true;
            }
            if (id == "divine_oath")
            {
                if (divineTrial) { Notice("TERMINE A PROVAÇÃO ANTES DE REUNIR O JURAMENTO."); return true; }
                if (!Progress.EternityLegacy || !Progress.ThunderLegacy) Speak(new[] { "SELO PARTIDO|Duas mãos. Uma casa acesa. Falta a outra metade desta memória." });
                else if (Progress.BrothersOath) Speak(new[] { "FABIUS|O martelo permanece quente. Dentro do fragmento, ouvi uma segunda batida." });
                else StartCoroutine(DivineManifestation(2));
                return true;
            }
            if (id != "divine_relic") return true;
            bool owned = divineRegion == 0 ? Progress.EternityLegacy : Progress.ThunderLegacy;
            if (owned) { Speak(new[] { "FABIUS|Seu nome foi apagado. Seu legado continua aqui." }); return true; }
            if (divineWon) { StartCoroutine(DivineManifestation(divineRegion)); return true; }
            if (divineTrial) { Notice(divineRegion == 0 ? "VENÇA OS ECOS. AS INSCRIÇÕES GUARDAM A ORDEM DAS POSSIBILIDADES." : "SOBREVIVA À TEMPESTADE E VENÇA O GUARDIÃO. " + Mathf.CeilToInt(Mathf.Max(0,DivineStormDuration-divineTime)) + "s"); return true; }
            int mask = 7 << (divineRegion * 3);
            if ((Progress.divineMemoryMask & mask) != mask) { Speak(new[] { "SANTUÁRIO|Ouça as três memórias antes de tocar a relíquia." }); return true; }
            Speak(new[] { divineRegion == 0 ? "ECO|Não procure o futuro em que você governa. Procure aquele em que alguém chega em casa." : "GUARDIÃO|Não quero sua força. Quero saber quem permanece de pé quando o céu cai." }, BeginDivineTrial);
            return true;
        }
        void BeginDivineTrial()
        {
            if (divineTrial || divineScene || divineRegion < 0 || divinePoints.Count != 5) return;
            ClearDivineStormWarning();
            divineTrial = true; divineWon = false; divinePuzzle = 0; divineTime = 0; divineStorm = 1;
            int count = divineRegion == 0 ? 3 : 1;
            for (int i = 0; i < count; i++)
            {
                Spawn(divineRegion == 0 ? RequiemEnemyKind.Spectral : RequiemEnemyKind.Armored, divinePoints[0] + new Vector2((i - 1) * 1.6f, 3.5f), divineRegion == 1);
                var enemy = enemies[enemies.Count - 1]; divineEnemies.Add(enemy);
                enemy.name = divineRegion == 0 ? "Eco de um futuro perdido" : "Guardião do Último Abrigo";
            }
            Notice(divineRegion == 0 ? "VENÇA OS TRÊS ECOS TEMPORAIS" : "18 SEGUNDOS SOB A ÚLTIMA TEMPESTADE. EVITE AS RUNAS DOURADAS.");
        }
        bool DivineEnemyDefeated(DarklightEnemy enemy)
        {
            if (!divineEnemies.Remove(enemy)) return false;
            enemies.Remove(enemy);
            // Reward only the completed legacy: abandoning echoes cannot farm XP.
            if (divineRegion == 0 && divineEnemies.Count == 0) Notice("OS ECOS CEDERAM. RECONSTRUA A ESCOLHA NAS TRÊS INSCRIÇÕES.");
            return true;
        }
        void TickDivineLegacy(float dt)
        {
            if (divineRegion < 0 || divinePoints.Count != 5 || divineScene) return;
            float distance = Vector2.Distance(lab.Player.transform.position, divinePoints[0]);
            if (!divineTrial)
            {
                if (distance > 12) return;
                divineAmbient -= dt;
                if (divineAmbient <= 0)
                {
                    divineAmbient = ReducedFlashes ? 6f : 3.5f;
                    Color tint = divineRegion == 0 ? new Color(.2f,.85f,.55f,.55f) : new Color(.8f,.65f,.3f,.45f);
                    DarklightPixelFXBank.Play("magic-circle-cast", divinePoints[4], tint, .45f);
                }
                return;
            }
            // Leaving the chamber resets the attempt; campaign progression stays independent.
            if (distance > 11 || health.IsDead) { CancelDivineTrial(); return; }
            if (divineRegion == 0) return;
            divineTime += dt; divineStorm -= dt;
            if (divineStorm <= 0)
            {
                if (divineWarningActive)
                {
                    DarklightPixelFXBank.Play("chain-lightning", divineWarning, new Color(1,.8f,.3f), ReducedFlashes ? .4f : .7f);
                    if (Vector2.Distance(lab.Player.transform.position, divineWarning) < DivineStormRadius)
                        lab.Player.GetComponent<DarklightCombatant>().Receive(12, Vector2.zero, true);
                    ClearDivineStormWarning();
                }
                if (divineTime < DivineStormDuration) WarnDivineStorm(lab.Player.transform.position);
                divineStorm = DivineStormInterval;
            }
            // Finish the last telegraphed strike before the hammer can be claimed.
            if (divineTime >= DivineStormDuration && divineEnemies.Count == 0 && !divineWarningActive && !health.IsDead)
            {
                divineWon = true; divineTrial = false;
                Notice("O GUARDIÃO CEDEU. RETIRE O MARTELO DO PEDESTAL.");
            }
        }
        void WarnDivineStorm(Vector2 point)
        {
            divineWarning = point; divineWarningActive = true;
            DarklightPixelFXBank.Play("magic-circle-cast", point, new Color(1,.8f,.3f), .6f);
            // An intact approved seal remains visible for the full warning interval.
            divineStormMarker = new GameObject("Selo de impacto da tempestade");
            divineStormMarker.transform.SetParent(levelRoot,false);
            divineStormMarker.transform.position = point + Vector2.down * DivineStormRadius;
            var renderer = divineStormMarker.AddComponent<SpriteRenderer>();
            renderer.sprite = DarklightThunderBank.Legacy(7); renderer.color = new Color(1,.8f,.3f,.6f);
            renderer.sortingOrder = DarklightSorting.OrderForY(point.y) - 1;
            if (renderer.sprite != null) divineStormMarker.transform.localScale = Vector3.one * (DivineStormRadius * 2 / renderer.sprite.bounds.size.y);
        }
        void ClearDivineStormWarning()
        {
            if (divineStormMarker != null) { divineStormMarker.SetActive(false); Destroy(divineStormMarker); }
            divineStormMarker = null; divineWarningActive = false; divineWarning = Vector2.zero;
        }
        void CancelDivineTrial()
        {
            foreach (var enemy in divineEnemies) if (enemy != null) { enemies.Remove(enemy); Destroy(enemy.gameObject); }
            divineEnemies.Clear(); divineTrial = divineWon = false; divinePuzzle = 0;
            ClearDivineStormWarning();
        }
        IEnumerator DivineManifestation(int legacy)
        {
            if (divineScene || legacy < 0 || legacy > 2 || divineTrial) yield break;
            if (legacy == 2 && (!Progress.EternityLegacy || !Progress.ThunderLegacy)) yield break;
            divineScene = true;
            Vector3 origin = lab.Player.transform.position; var root = levelRoot;
            var camera = lab.WorldCamera; var follow = camera.GetComponent<DarklightLabCamera>();
            float originalZoom = camera.orthographicSize; Vector3 originalCamera = camera.transform.position;
            bool originalFollow = follow != null && follow.enabled;
            var manifestation = new GameObject("Manifestação do legado"); manifestation.transform.SetParent(root,false);
            Color tint = legacy == 0 ? new Color(.2f,1,.65f) : new Color(1,.8f,.35f);
            var figures = new List<SpriteRenderer>();
            SpriteRenderer Figure(int art)
            {
                var renderer = new GameObject("Memória inteira").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(manifestation.transform,false);
                renderer.sprite = DarklightThunderBank.Legacy(art); renderer.sortingOrder = 920;
                figures.Add(renderer); return renderer;
            }
            Figure(legacy == 0 ? 4 : legacy == 1 ? 5 : 7);
            if (legacy == 2) { Figure(2); Figure(3); }
            float elapsed = 0, next = 0;
            bool complete = false;
            try
            {
                Open("DivineLegacy"); overlay.gameObject.SetActive(false); SetHUDVisible(false);
                if (follow != null) follow.enabled = false;
                while (elapsed < 3.6f && root != null && levelRoot == root && !health.IsDead && panel == "DivineLegacy")
                {
                    elapsed += Time.unscaledDeltaTime;
                    float phase = Mathf.Clamp01(elapsed / 3.6f), focus = Mathf.Sin(phase * Mathf.PI);
                    camera.orthographicSize = Mathf.Lerp(originalZoom,originalZoom * .84f,focus);
                    Vector3 framed = origin + new Vector3(0,1.1f,originalCamera.z-origin.z);
                    camera.transform.position = Vector3.Lerp(originalCamera,framed,focus * .55f);
                    for (int i = 0; i < figures.Count; i++)
                    {
                        bool brother = i > 0;
                        float side = i == 1 ? -1 : 1;
                        figures[i].transform.position = origin + new Vector3(brother ? side * Mathf.Lerp(2.5f,1.5f,phase) : 0,brother ? .2f : 1.4f + Mathf.Sin(elapsed * 1.4f) * .25f,0);
                        Color color = i == 1 ? new Color(.2f,1,.65f) : tint;
                        figures[i].color = new Color(color.r,color.g,color.b,Mathf.Min(phase * 3,1) * (brother ? .5f : 1));
                    }
                    if (elapsed >= next)
                    {
                        next += ReducedFlashes ? 1.5f : .6f;
                        DarklightPixelFXBank.Play(legacy == 0 ? "time-stop" : legacy == 1 ? "chain-lightning" : "magic-circle-cast",origin + Vector3.up,tint,ReducedFlashes ? .55f : 1f);
                    }
                    yield return null;
                }
                complete = elapsed >= 3.6f && root != null && levelRoot == root && !health.IsDead && panel == "DivineLegacy";
            }
            finally
            {
                if (manifestation != null) { manifestation.SetActive(false); Destroy(manifestation); }
                if (camera != null && levelRoot == root) { camera.orthographicSize = originalZoom; camera.transform.position = originalCamera; }
                if (follow != null) follow.enabled = originalFollow;
                divineScene = false;
                if (!complete && panel == "DivineLegacy") Close();
            }
            if (!complete) yield break;
            if (Progress.ConsecrateDivineLegacy(legacy) && legacy < 2) AwardExperience(legacy == 0 ? 90 : 60);
            SaveCheckpoint(); Close();
            Speak(legacy == 2 ? new[] {
                "MEMÓRIA|Na Guerra do Silêncio Branco, a fenda procurava a última casa iluminada. Um irmão segurou o céu. O outro segurou a porta.",
                "FABIUS|Não defendiam tronos. Havia alguém esperando por eles.",
                "ECO DISTANTE|Enquanto houver uma casa acesa...",
                "FABIUS|O relógio voltou a andar. Uma única batida. Do outro lado." }
                : new[] { legacy == 0 ? "MEMÓRIA FINAL|Ele viu todos os mundos onde escapava. Em nenhum a casa permanecia acesa. Então ficou.": "ÚLTIMO JURAMENTO|O guerreiro caiu antes do amanhecer. Sob seu escudo, a última criança ainda respirava.", "FABIUS|Eu recebo o legado. Não vou esquecer quem ele protegia." });
            Notice(DarklightDivineLore.Awards[legacy].ToUpperInvariant());
        }
    }
}
