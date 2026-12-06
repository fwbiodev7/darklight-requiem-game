# Handoff Técnico para o Codex — DARKLIGHT Art Studio (Antigravity)

> **Branch isolada:** `antigravity/art-studio-benchmark` (base `codex/checkpoint-deus-das-historias-v2-20261202`, commit `60bcb6bc`)  
> **Diretório isolado:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\art-studio-benchmark\ArtStudio\`  
> **Espelho de trabalho:** `C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\`

---

## 1. Inventário de Artefatos, Scripts e Conhecimento Produzido

| Categoria | Arquivo / Caminho | Propósito |
|---|---|---|
| **Art Bible** | `ArtStudio/docs/DARKLIGHT_ART_BIBLE.md` | Cânone atual (Fabius: Normal/Ruptura/Serafim Carmesim/Ultimate Loki; Lucius: Normal/Arconte; Katana & Punhos/Grevas Abissais; diferenciação Cosplay Base vs Ultimate Loki) |
| **Estudo Biomecânico** | `ArtStudio/docs/ANIMATION_STUDY.md` | Centro de gravidade, contra-rotação quadril/ombro, arcos, contato dos pés e coreografias |
| **Pesquisa de Ferramentas** | `ArtStudio/docs/TOOL_RESEARCH_AND_FEASIBILITY.md` | Viabilidade real na **RTX 3050 (6144 MiB VRAM)** e **15 GB livres em `C:\`**, incluindo alternativas gratuitas (PixelLab free tier + API, Hugging Face Serverless, LibreSprite, Pixelorama CLI) |
| **Pipeline Python** | `ArtStudio/pipeline/` | `extract_references.py`, `pose_guide_generator.py`, `postprocess_and_normalize.py`, `approach_c_hybrid.py`, `fix_benchmark01_v2.py`, `build_benchmark02.py` |
| **Auditoria Técnica** | `ArtStudio/pipeline/art_studio_audit.py` | Mede altura vs `Idle8`, oscilação natural (`natural_bob_range_px`), tremor de pés (`foot_vertical_jitter_px`), desvio pélvico, transparência, aderência à paleta e `IoU` de alternância de pernas |
| **Prévias e Comparativos** | `ArtStudio/pipeline/preview_generator.py` | Gera spritesheets 1x/2x, GIFs em escala real/ampliada, sobreposição em `ApprovedMaps/01/Map.png`, teste de deslocamento horizontal e lado a lado com Codex |
| **Relatórios** | `ArtStudio/docs/BENCHMARK_01_REPORT.md` e `BENCHMARK_02_REPORT.md` | Resultados objetivos, avaliação do ChatGPT (78/100 no B01) e status de bloqueios |

---

## 2. Contrato Técnico de Integração Unity (`DarklightStoriesBank.cs`)

- **Nomenclatura esperada para caminhada arcana do Ultimate Loki Leste:**  
  `FabiusStoriesV3_UltimateLoki_ArcaneWalk_E` (em `Assets/Darklight/Resources/Darklight/FabiusStories/`).
- **Grade V3:** `4 colunas × 2 linhas = 8 quadros`.
- **Dimensões válidas:**
  - `1x`: `1952×976` (`cell = 488`, `ppu = 136`, pé a `68 px` da base -> `y = 420`).
  - `2x`: `3904×1952` (`cell = 976`, `ppu = 272`, pé a `136 px` da base -> `y = 840`).
- **Pivô padrão:** `[0.5, 0.139344]`.
- **Importação obrigatória:** `FilterMode.Point`, `mipmapCount = 1`, `WorldVisualScale = 1.325f`, `StoriesStrideLength = 1.4f`.

---

## 3. Erros Encontrados e Soluções Aplicadas

1. **Tingimento pela folha-guia colorida (Abordagem B):** Cores vivas (vermelho/azul) no esqueleto tingiram as calças na geração. *Solução:* usar esqueleto monocromático/contorno em gerações futuras; na Abordagem C, remapeamento restrito à região inferior (`approach_c_hybrid.py`).
2. **Manchas brancas internas entre capa e pernas (F1, F2, F6):** *Flood-fill* externo não alcança furos fechados. *Solução:* limpeza de bolsões brancos internos abaixo da gola (`clean_background_and_interior_pockets`).
3. **Halos de borda por compressão JPEG:** *Solução:* remoção seletiva de pixels de borda claros e dessaturados em 2 passagens sem corroer o contorno escuro.
4. **Overflow `int16` na auditoria de paleta:** Distância RGB ao quadrado excedia `32767`. *Solução:* cálculo em `np.int32`.
5. **Congelamento artificial de altura:** Escalar cada quadro individualmente destrói o *bob* natural. *Solução:* usar **uma única escala uniforme por folha** calibrada pela `Idle8` e ancorar apenas o plano do pé (`y = 840`) e o `pelvis_x`.

---

## 4. Próximos Passos para o Codex (após aprovação humana / renovação de cota)

1. **Benchmark 01 (Caminhada Leste):** Regenerar apenas os quadros com baixa alternância de pernas (`F0/F4`) e melhorar fidelidade facial + movimento secundário da capa usando guia de esqueleto monocromático (via API PixelLab / Hugging Face / gerador nativo após reset de cota).
2. **Benchmark 02 (Rajada Arcana):** Gerar os 8 quadros corporais finais do Componente A seguindo `b02_storyboard_body_8frames.png` e `b02_metadata.json` (`handEmitXY_1x`), mantendo Componentes B e C separados para configuração de hitbox e velocidade no Unity.
3. Somente após aprovação humana da direção Leste, expandir para as outras 7 direções (`S, SW, W, NW, N, NE, SE`).
