# DARKLIGHT Knowledge Core — Engineering (`ENGINEERING_KNOWLEDGE.md`)

> **Última atualização:** 2026-12-06 | **Arquivos de referência:** `DarklightStoriesBank.cs`, `DarklightCharacterView.cs`, `repack_skin_2x.py`.

## 1. Contrato Unity V3 (`DarklightStoriesBank.cs`)
- **Nomenclatura:** `FabiusStoriesV3_<Form>_<Action>_<Dir>` (ex.: `FabiusStoriesV3_UltimateLoki_ArcaneWalk_E`).
- **Grade:** `4 colunas × 2 linhas = 8 quadros`.
- **Resoluções aceitas pelo `V3AtlasCell`:**
  - `1x`: célula `488×488` → atlas `1952×976` (`ppu = 136`, pé a `68 px` da base → `y = 420`).
  - `2x`: célula `976×976` → atlas `3904×1952` (`ppu = 272`, pé a `136 px` da base → `y = 840`).
- **Pivô:** `[0.5, 0.139344]`.
- **Importação:** `FilterMode.Point`, `mipmapCount = 1`, `WorldVisualScale = 1.325f`, `StoriesStrideLength = 1.4f`.

## 2. Pipeline Modular (`ArtStudio/pipeline/` & `ArtStudio/engine/`)
- `art_engine.py`: Detecção automática de VRAM (`nvidia-smi`), espaço livre em disco, estado real dos provedores e fallback.
- `gradio_infer.py`: Cliente HTTP/SSE puro (sem dependências externas) para upload e inferência em Spaces Gradio públicos.
- `fix_benchmark01_v2.py`: Limpeza de fundo + bolsões internos + halos de borda + magia orgânica + escala uniforme por folha preservando *bob* natural.
- `art_studio_audit.py`: Auditoria determinística em `np.int32` (altura vs `Idle8`, *bob* natural, tremor de pés, desvio pélvico, transparência, aderência à paleta e `IoU` de alternância).
