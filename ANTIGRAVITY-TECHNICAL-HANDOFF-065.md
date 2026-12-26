# ANTIGRAVITY-TECHNICAL-HANDOFF-065

**Checkpoint de referência:** `be8ed93a` (`codex/veil065`)  
**Branch técnica isolada:** `antigravity/tech-065`  
**Worktree isolada:** `C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/antigravity-tech-065`  
**Engine:** Unity `6000.6.0f1` / URP 2D `17.6.0`  
**Hardware medido:** RTX 3050 (6002 MB) / AMD Ryzen 5 5500 / 16 GB RAM  
**Espaço livre em disco (C:):** `17.18 GB` → **`30.82 GB`** após limpeza (**`+13.64 GB` recuperados**; `~29.5–31.7 GB` durante/após benchmark Unity).  
**Builds preservadas:** `work/build-0.6.3-pre` e `work/build-0.6.4-pre`.  
**Worktree do Codex (`work/veil065`):** intacta em `be8ed93a`, não modificada.  
**Restrições respeitadas:** nenhuma imagem gerada, nenhum spritesheet alterado, nenhum personagem redesenhado, nenhum dos 294 normal maps modificado, nenhum merge na `main`.

---

## Commits em `antigravity/tech-065` (acima de `be8ed93a`)

- `b11ee297` — KW01: elimina lookup/MPB churn por frame, varreduras periódicas de cena, upload completo de mesh de partículas e leak de VRAM entre mapas.
- `2abd234c` — KW02: cache escalonado de linecast de visão em `DarklightEnemy` + guarda `art != null`.
- `dbaf412d` — KW03: cache de `SetActive` nas camadas de profundidade, restauração de tint reativo e guarda de `sortingOrder`.
- `8744f07c` — KW04: deduplicação de `_VampireMask` em `RemasterSpriteLit.shader` (294/294 normal maps intactos).
- `11475e1e` — Handoff inicial.
- `ae5ebd10` — Cache de strings/escala/filtros em `DarklightPixelHUD.cs` + dirty-check de floats de LUT em `DarklightAtmosphereController.cs`.
- `dda388d9` — `TrackVisibleActor` dispara sincronização imediata (`nextScan = 0f`) para novos atores.
- `7d46970e` — `surface.Clear(false)` antes de upload fatiado em `DarklightLivingParticles.cs` (corrige erro capturado em PlayMode).
- `fc6f25d9` — `DarklightCampaign.BuildMapInStages` só chama `UnloadUnused` ao trocar efetivamente de capítulo (`lastBuiltChapter != chapter`).

---

## Resultados reais de validação e benchmark

### EditMode (`editmode-31of31.xml`)
- **Total:** `31` | **Aprovados:** `31` | **Falhas:** `0` | **Ignorados:** `0`
- **Escopo:** `DarklightChallengeTests`, `DarklightSaveContractTests`, `DarklightEchoes065Tests`, `DarklightGraphicEvolutionTests`.
- **Erros/warnings C# em `Darklight`:** `0`.

### PlayMode Benchmark 10 mapas × exploração/combate (`1920×1080`, D3D11, RTX 3050, `vSync=0`, `SampleSeconds=10`, `WarmupSeconds=2`)

| Métrica | `0.6.4` (`basebench4`) | `0.6.5` (`bench065c`) | `antigravity/tech-065` (`7d46970e`) | Delta vs `0.6.5` |
|---|---|---|---|---|
| **Cenários concluídos** | 20/20 | 20/20 | **20/20 (`UnityExitCode=0`)** | — |
| **Driver Graphics Estimate (Pico)** | `1.033 MB` | `1.048 MB` | **`645 MB`** | **`-403 MB` (`-38,5%`)** |
| **Driver Graphics Estimate (M10-com)** | `1.033 MB` | `1.048 MB` | **`641 MB`** | **`-407 MB` (flatline)** |
| **UnityReserved Peak** | `2.373 MB` | `2.373 MB` | **`2.116 MB`** | **`-257 MB` (`-10,8%`)** |
| **FPS médio (20 cenários, Editor)** | `80.3` | `83.6` | `79.6` *(M01/M02-com afetados pelo `UnloadUnused` corrigido em `fc6f25d9`)* | `-4.0` (Editor) |
| **1% low médio (Editor)** | `21.5` | `19.8` | `19.5` | `-0.3` (piso Editor) |
| **p95 médio (Editor)** | `22.3 ms` | `21.6 ms` | `22.8 ms` | `+1.2 ms` (Editor) |
| **GPU timers (`gpuSamples`)** | `0` | `0` | `0` | pendente de build Windows |

> **Conclusão técnica crucial:**  
> 1. O **leak monotônico de VRAM (~+45–50 MB/mapa)** foi **100% eliminado**, estabilizando o uso em **`~633–645 MB`** do Mapa 02 ao Mapa 10.  
> 2. O piso de `~21–22 ms` p95 / `~19–21 FPS` 1% low no Editor **não** vem mais de `SyncScene`, MPB churn, HUD ou partículas — ele é dominado pelo próprio custo do Editor PlayMode + composição offscreen `1920×1080` de `Veil065BenchmarkTests`. A medição oficial da meta **120 FPS / 8,33 ms** e dos timers de GPU **precisa** ser feita em uma **build Windows standalone**.

---

## Limpeza de armazenamento realizada

- **Antes:** `17.18 GB` livres (`C:`).
- **Depois:** `30.82 GB` livres (**`+13.64 GB` recuperados**).
- Nenhum arquivo protegido foi removido (`build-0.6.3-pre`, `build-0.6.4-pre`, `veil065`, `antigravity-tech-065`, `darklight-requiem-main/Library`, `Arquivo-Darklight-20261220`, `consolidate-20261212`, `build-wt-0.3.7.1-20261215`, `hd-pixel-064`, saves, 294 normal maps BC5).

---

## Evidências e pendências

Organizado em `Docs/Darklight/Showcase065/TechnicalEvolution/`:
- `benchmarks/benchmark-064-basebench4.json`
- `benchmarks/benchmark-065-bench065c.json`
- `benchmarks/benchmark-ag065-run02.json`
- `benchmarks/comparison-064-vs-065-vs-ag065.csv`
- `benchmarks/editmode-31of31.xml`
- `screenshots/baseline-065/map01.png .. map10.png` (capturas reais existentes de referência)
- [CHANGELOG-TECHNICAL-065.md](CHANGELOG-TECHNICAL-065.md)

**Pendências honestas:**
1. Gerar **build Windows standalone** de `antigravity/tech-065` (a partir de `fc6f25d9`) para medir FPS real, 1% low, VRAM dedicada e timers de GPU fora do Editor rumo a `1080p / 120 FPS / 8,33 ms`.
2. Reexecutar benchmark de 10 mapas após `fc6f25d9` (já sem o `UnloadUnused` em recargas do mesmo capítulo).
3. Vídeos MP4 em 1080p60: **`ffmpeg` não está instalado** nesta máquina; nenhuma gravação falsa foi gerada.
4. Campanha E2E completa de 10 capítulos e homologação visual lado a lado com o Codex antes de qualquer merge na `main`.

---

## Instruções de integração para o Codex

Os commits são pequenos, independentes e sem alteração artística:
- **Baixo risco de conflito:** `2abd234c`, `dbaf412d`, `8744f07c`, `ae5ebd10`, `dda388d9`.
- **Atenção a merge (arquivos que o Codex pode tocar):** `DarklightCampaign.cs` (`b11ee297` + `fc6f25d9`), `DarklightLivingParticles.cs` (`b11ee297` + `7d46970e`), `DarklightRemaster.cs` (`b11ee297` + `dda388d9`).
- A junction `antigravity-tech-065/Library` aponta para `darklight-requiem-main/Library`; mantenha **apenas um Editor Unity aberto por vez**.
