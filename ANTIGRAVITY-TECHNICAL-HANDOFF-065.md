# ANTIGRAVITY-TECHNICAL-HANDOFF-065

**Checkpoint de referência:** `be8ed93a` (`codex/veil065`)  
**Branch técnica isolada:** `antigravity/tech-065`  
**Worktree isolada:** `C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/antigravity-tech-065`  
**Engine:** Unity `6000.6.0f1` / URP 2D `17.6.0`  
**Hardware observado nos benchmarks:** RTX 3050 (6002 MB) / AMD Ryzen 5 5500 / 16 GB RAM  
**Espaço livre em disco (C:):** `17.19 GB` (eram `19.6 GB` antes do checkout esparso de ~2,49 GB)  
**Builds preservadas:** `work/build-0.6.3-pre` e `work/build-0.6.4-pre`  
**Worktree do Codex (`work/veil065`):** intacta em `be8ed93a`, não modificada.  
**Restrições respeitadas:** nenhuma imagem gerada, nenhum spritesheet alterado, nenhum personagem redesenhado, nenhum dos 294 normal maps modificado, nenhum merge na `main`.

---

## Status por Keyword

| Keyword | Status | Commit | Escopo |
|---|---|---|---|
| **KW01 — Performance Optimization & Recovery** | Concluída (código) / Benchmark pós-fix pendente de Unity | `b11ee297` | CPU frame churn, alocações GC, upload completo de mesh, leak de VRAM entre mapas |
| **KW02 — Enemy Intelligence** | Concluída (código) | `2abd234c` | Throttle de linecast de visão por inimigo com cache escalonado + guarda de nulo |
| **KW03 — Spatial Depth Engineering** | Concluída (código) | `dbaf412d` | Cache de `SetActive` nas camadas de profundidade, restauração de tint reativo, guarda de `sortingOrder` |
| **KW04 — Rendering & Lighting Engineering** | Concluída (código) | `8744f07c` | Deduplicação de sample `_VampireMask` em `RemasterSpriteLit.shader`; 294 normal maps intactos |
| **KW05 — Architecture & Code Quality** | Auditada | — | Zero APIs obsoletas (`FindObjectOfType`/`velocity=`); eventos desinscritos em `DarklightCampaign.OnDestroy` |
| **KW06 — Save System & Achievement Integrity** | Auditada | — | Migração V3 idempotente, `obsidianUnlocked` preservado, gravação atômica `.tmp`/`.bak`/`.unreadable` |
| **KW07 — Technical Quality Assurance** | Pendente de execução Unity (EditMode/PlayMode/E2E/build) | — | Não executada para não alterar a `Library` compartilhada com o Codex |

---

## Diagnóstico de referência (benchmarks existentes: `basebench4` vs `bench065c`)

Dados extraídos diretamente dos JSONs gerados em 26/12/2026 (`1920x1080`, D3D11, RTX 3050, Editor PlayMode, `vSync=0`, `sampleSeconds=10`, `warmupSeconds=2`, `silent=true`, `isolatedSave=true`):

- **CPU-bound no Editor:** `cpuMeanMs ≈ frameMeanMs` em todos os 20 cenários (`10.7–13.6 ms` de média, ~`73–93 FPS`).
- **Stutters graves (1% low / p95):**
  - `basebench4` (0.6.4 `a6a9beab`): p95 `21.0–25.2 ms`, 1% low `16.8–24.4 FPS`.
  - `bench065c` (0.6.5 `6c14833c`): p95 `20.7–23.0 ms`, 1% low `17.8–22.5 FPS` (~1,5–2,5 FPS abaixo da 0.6.4 na maioria dos mapas).
- **Vazamento monotônico de VRAM (estimativa de driver Unity):**
  - Mapa 01: `597 MB`
  - Mapa 02: `710 MB` (+113 MB)
  - Mapa 03: `755 MB` (+45 MB)
  - Mapa 04: `804 MB` (+49 MB)
  - Mapa 05: `853 MB` (+49 MB)
  - Mapa 06: `897 MB` (0.6.4) / `912 MB` (0.6.5)
  - Mapa 07: `943 MB` (0.6.4) / `959 MB` (0.6.5)
  - Mapa 08: `992 MB` (0.6.4) / `1007 MB` (0.6.5)
  - Mapa 09: `1036 MB` (0.6.4) / `1052 MB` (0.6.5)
  - Mapa 10: `1082 MB` (0.6.4) / `1098 MB` (0.6.5)
  - `unityReservedPeakBytes` subiu em degraus: `1.95 GB → 2.22 GB → 2.49 GB`.
- **Timers de GPU:** `gpuSamples=0` (`gpuMeanMs=-1.0`) nos dois arquivos — pendente de coleta em build Windows/RTX 3050 com Frame Debugger / RenderDoc / PIX.

---

## Correções implementadas (9 arquivos, `+160 / -35`)

### KW01 (`b11ee297`)
1. **`Assets/Darklight/Runtime/World/DarklightRemaster.cs`**
   - Cache de `hasOtherGlobalLight` (eliminou `FindObjectsByType<Light2D>()` a cada `0.12s`).
   - Intervalo de `SyncScene()` ampliado de `0.35s` → `2.0s` (atores e projéteis já se registram via `TrackVisibleActor` / `RegisterProjectileLight`).
   - Cache `boundTextureCache` por `SpriteRenderer`: evita `GetPropertyBlock` / `SetPropertyBlock` / lookup de normal map todo frame para sprites estáticos inalterados.
   - Invalidação limpa somente quando `NormalMapsEnabled`, `NormalStrengthPercent` ou `activeChapter` mudam.
2. **`Assets/Darklight/Runtime/World/DarklightNormalMapRegistry.cs`**
   - Substituída a chave de string interpolada `$"{chapter:00}:{sourceName}"` por `readonly struct MapKey : IEquatable<MapKey>`, eliminando alocações de heap por consulta.
   - Separados `knownMissingMap` e `knownMissingStory` (sem concatenação `"st:" + sourceName`).
3. **`Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs`**
   - Corrigida regressão da 0.6.5: `SetVertices` / `SetUVs` / `SetColors` agora enviam somente `drawn * 4` vértices em vez de subir os 384 vértices completos 3 vezes por frame.
4. **`Assets/Darklight/Runtime/World/DarklightWindController.cs`**
   - Dirty-tracking para `_DLGlobalWind`, `_DLImpactPulse`, `_DLLokiEmerald` e `_DLWaterRipple`: elimina 4 chamadas `Shader.SetGlobalVector` redundantes por frame em estado estável/reduzido.
5. **`Assets/Darklight/Runtime/Campaign/DarklightCampaign.cs`**
   - Ao destruir `levelRoot` em uma troca de mapa (`hadPreviousLevel`), chama `DarklightNormalMapRegistry.UnloadUnused(true)` e dispara `Resources.UnloadUnusedAssets()` (com `yield` quando `phaseLoading` está ativo).

### KW02 (`2abd234c`)
6. **`Assets/Darklight/Runtime/Campaign/DarklightEnemy.cs`**
   - Cache escalonado de `DarklightNavigation.Clear(...)` por inimigo (intervalo `0.10s` menos offset por `GetEntityId()`), invalidado se inimigo ou jogador mover > `0.35u` (`sqrMagnitude > 0.1225f`).
   - Guarda `art != null` em `ResetEnemyStride()`.
   - Confirmado: `TechnicalAttackPermit` / `threats.Request(...)` já controla ataques simultâneos e visibilidade na câmera.

### KW03 (`dbaf412d`)
7. **`Assets/Darklight/Runtime/World/DarklightMap08DepthPilot.cs`**
   - Cache de `(lastQuality, lastHdState)` para evitar 5 chamadas `SetActive` incondicionais por `LateUpdate()`.
   - Flag `hadReactiveTint` para restaurar `WaterTint` / `ReflectionTint` / `BounceColor` quando Ultimate Loki / impacto voltam a zero (corrige tint residual permanente).
8. **`Assets/Darklight/Runtime/World/DarklightMapOcclusion.cs`**
   - Guarda `rebuiltForeground.sortingOrder != originalGroupOrder` antes de gravar `sortingOrder` todo frame.

### KW04 (`8744f07c`)
9. **`Assets/Darklight/Art/Remaster/RemasterSpriteLit.shader`**
   - Deduplicado `SAMPLE_TEXTURE2D(_VampireMask, ...)` (era amostrado duas vezes no mesmo UV quando `_CanonicalSkinShift.w > .5` e `_RuinFists >= .5`).
   - Verificados **294/294** normal maps em `Assets/Darklight/Resources/Darklight/NormalMaps/`.

---

## Auditoria KW05 e KW06 (sem alterações necessárias)

- **KW05:** Zero ocorrências de `FindObjectOfType`, `FindObjectsOfType` ou `.velocity =` em `Assets/Darklight/Runtime/`. `DarklightCampaign.OnDestroy` remove inscrição de `health.OnHealthChanged` e descarta `combatProfiles` e `rebinding`.
- **KW06:** `DarklightChallenges.MigrateChallenges()` preserva `obsidianUnlocked` antes de limpar `awardDates[0..9]`, arquiva datas antigas em `legacyChapterAwardDates`, limpa `lastAwardIndex` se apontava para capítulo (`0..9`), mantém `challengeMask` mascarado em `0x3FF` e é idempotente em `version >= 3`. `DarklightProgress.Save()` mantém escrita atômica `.tmp` → `ReplaceWithTransientRetry` → `.bak` e preserva arquivos ilegíveis em `.unreadable`.

---

## Possíveis conflitos com o Codex

Os arquivos abaixo podem receber edições simultâneas do Codex:
- `Assets/Darklight/Runtime/Campaign/DarklightCampaign.cs` (alta probabilidade — integração de gameplay/arte)
- `Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs` (média — partículas ambientais)
- `Assets/Darklight/Art/Remaster/RemasterSpriteLit.shader` (baixa/média — acabamento visual)
- `Assets/Darklight/Runtime/World/DarklightRemaster.cs` (baixa/média — iluminação)

Os demais commits são pequenos e isolados. Recomendado fazer `cherry-pick` seletivo ou rebase após o Codex finalizar suas alterações ativas.

---

## Próxima ação exata

1. Coordenar janela exclusiva da `Library` (nenhum Editor Unity do Codex aberto).
2. Executar testes EditMode focados e o benchmark comparativo 10-mapas (`Veil065-RunBenchmark.ps1`) em `antigravity/tech-065` vs `be8ed93a`.
3. Validar especificamente:
   - Queda do crescimento de `graphicsDriverEstimatePeakBytes` entre mapas (de +45–50 MB/mapa para próximo de zero após unload).
   - Ganho de FPS médio, p95 e 1% low com as correções de `DarklightRemaster`, `DarklightNormalMapRegistry`, `DarklightLivingParticles` e `DarklightEnemy`.
4. Gerar build Windows isolada (fora de `build-0.6.3-pre` e `build-0.6.4-pre`) para medir FPS real fora do Editor, VRAM dedicada e timers de GPU rumo à meta **1080p / 120 FPS / 8,33 ms**.
5. Executar testes PlayMode e campanha E2E dos dez capítulos quando não houver conflito com o Codex.
