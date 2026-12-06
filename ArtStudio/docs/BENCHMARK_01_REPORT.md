# Benchmark 01 — Ultimate Loki (Punhos Arcanos, Leste, 8 Quadros) — Revisão v2

> **Status:** Pipeline aprovado experimentalmente; animação **aguardando nova avaliação** após correções v2 (ainda não aprovada para integração).  
> **Avaliação Independente (ChatGPT — v1):** **78/100**  
> **Isolamento:** Branch `antigravity/art-studio-benchmark` em `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\art-studio-benchmark\ArtStudio\`.

---

## 1. Avaliação Independente do ChatGPT (78/100) e Ações Tomadas

| Critério / Apontamento | Status na v2 | Ação Executada / Motivo |
|---|---|---|
| **Manchas brancas entre capa e pernas (F1, F2, F6)** | **CORRIGIDO** | Adicionada detecção/remoção de bolsões brancos internos abaixo da gola (`clean_background_and_interior_pockets`) |
| **Halos residuais nas bordas sem destruir contorno** | **CORRIGIDO** | Remoção seletiva de 2 passagens apenas em pixels de borda claros e dessaturados (`mean_lum > 140`), preservando contorno escuro e dourado |
| **Magia geométrica -> filamentos orgânicos ramificados** | **CORRIGIDO** | Substituídas as linhas retas por tentáculos curvos orgânicos ramificados com núcleo branco-esverdeado e partículas discretas |
| **Deslizamento horizontal em velocidade real** | **VERIFICADO** | Referência de runtime confirmada em `DarklightCharacterView.cs` (`StoriesStrideLength = 1.4f`, `WorldVisualScale = 1.325f`, `ppu 136/272`) + novo GIF de teste horizontal |
| **Fidelidade facial em relação à `Idle8` Leste** | **PENDENTE (REGENERAÇÃO)** | Requer regeneração do rosto/quadro completo; cota do `image-generator` esgotada (`429`) e sem deformação artificial |
| **Alternância real das pernas (`F0..F3` vs `F4..F7`)** | **PENDENTE (REGENERAÇÃO)** | `IoU` inferior entre `F0` e `F4` ainda é `0.81`; corrigir exige novas poses geradas, não distorção em Python |
| **Movimento secundário da capa e variação de ombro/cotovelo/mão** | **PENDENTE (REGENERAÇÃO)** | Na geração base da Abordagem B, capa e braço superior variaram pouco; exige nova geração após renovação de cota/API alternativa |

---

## 2. Auditoria Técnica v2 (`976×976` 2x)

| Métrica | Codex (`Walk_E` Espada) | Abordagem C v1 | Abordagem C v2 (Sem Magia) | Abordagem C v2 (Com Magia) |
|---|---|---|---|---|
| **Altura Mín–Máx (px)** (`Idle8 E = 581`) | `535 – 553` (`-6.09%`) | `575 – 587` | `574 – 586` | `574 – 586` |
| **Oscilação Natural Quadril/Cabeça** | `8 px` | `12 px` | `12 px` | `12 px` |
| **Tremor Vertical nos Pés** | `10 px` | `0 px` | **`0 px`** | **`0 px`** |
| **Desvio Horizontal Pélvis** | `12.0 px` | `1.0 px` | `2.0 px` | `2.0 px` |
| **Pixels Semitransparentes** | `99.95%` | `0.61%` (magia) | **`0.00%`** | `0.87%` (brilho mágico) |
| **Aderência à Paleta (`Idle8 E`)** | `99.83%` | `99.53%` | **`99.98%`** | **`99.75%`** |

---

## 3. Prévias Atualizadas (v2)

- Spritesheet v2 Com Magia (1x): [approach_c_v2_magic_spritesheet_1x.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/approach_c_v2_magic_spritesheet_1x.png)
- Spritesheet v2 Sem Magia (1x): [approach_c_v2_nomagic_spritesheet_1x.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/approach_c_v2_nomagic_spritesheet_1x.png)
- GIF Ampliado (Inspeção Anatômica v2): [approach_c_v2_zoom_anatomy.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/approach_c_v2_zoom_anatomy.gif)
- GIF Deslocamento Horizontal (v2): [approach_c_v2_scroll_test.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/approach_c_v2_scroll_test.gif)
- GIF Sobre Mapa Real (`ApprovedMaps/01`): [approach_c_v2_on_map.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/approach_c_v2_on_map.gif)
