# DARKLIGHT: REQUIEM — Handoff Codex (APENAS Geração de Imagens em ZIP)

> **Regra estrita:** Este handoff é **exclusivamente** para gerar/organizar as imagens faltantes e salvá-las em um único arquivo `.zip` (ex.: `Darklight_Artes_Pendentes_YYYYMMDD.zip`). **Não editar código, não alterar cenas, não rodar Unity, não sobrescrever assets existentes.**

## 1. Contrato técnico obrigatório (V3)

- **Tamanho do quadro individual:** `640 × 640 px` (ou `976 × 976 px`, mantendo a mesma escala em todo o lote), fundo **100% transparente** (`RGBA`, sem checkerboard nem branco incorporado).
- **Folha de conferência opcional:** grade `4 × 2` (`8 quadros`, esquerda → direita, cima → baixo).
- **Estilo:** pixel art nítida, sem anti-aliasing/blur, sem alterar o design aprovado das referências.
- **Direções:** `S`, `SW`, `W`, `NW`, `N`, `NE`, `E`, `SE`.
  - Se houver espelhamento horizontal (`E→W`, `NE→NW`, `SE→SW`), informar no `manifest.json` quais direções já foram espelhadas para não espelhar novamente.
- **Referência de apoio (pés):** consistente com `(320, 510)` a partir do topo em `640 × 640` (ou `y = 842` em `976 × 976`).
- **Entrega:** `sprite_01.png` até `sprite_08.png` por pasta de direção + `manifest.json` + **ZIP único** com estrutura limpa (`UltimateLoki/`, `Normal/`, `SkinsFuturas/`).

## 2. O que JÁ ESTÁ completo (NÃO regenerar)

- **Deus das Histórias Normal (Espada V3 — 8/8 direções, 8 quadros):** `Idle8`, `Walk8`, `Leve1`, `Pesado` (= `OndaDoVeu`), `Dodge`.
- **Deus das Histórias Normal (Arcano/Punhos — 8/8 direções):** `ArcaneWalk`, `ArcaneCast` (`Direto da Ruína`, `Juízo da Ruína`, `Charging`).
- **Ultimate Loki (Espada V3 — 8/8 direções, 8 quadros):** `Idle8`, `Walk8`, `SwordLight`, `TimeSeverance`.
- **Ultimate Loki (Arcano/Punhos — 8/8 direções):** `ArcaneWalk`, `ArcaneCast`.
- **Lady Arqueira (`LadySupportBow8`, 26 arquivos)** e **Ultimate Sylvie (`SylvieSupportBow8`, 25 arquivos)**.
- **Projéteis (`Projectiles`, 5 PNGs)** e **Gothic Eclipse 3.0 (`GraphicEvolution`: 11 LUTs, 11 Texturas, 136 Animações)**.
- **Mapas (`Maps`, 74 arquivos).**

## 3. Artes que FALTAM gerar (por prioridade)

### Prioridade 1 — Ultimate Loki (Espada)
Anexar referências: `Assets/Darklight/Resources/Darklight/FabiusStories/FabiusStoriesV3_UltimateLoki_Idle8.png`, `FabiusStoriesV3_UltimateLoki_SwordLight_S.png`, `FabiusStoriesV3_UltimateLoki_Hurt_S.png`, `FabiusStoriesV3_UltimateLoki_Dead_S.png`.

| Ação | Direções faltantes | Quadros por direção | Total de quadros |
|---|---|---:|---:|
| **`Dodge`** (Esquiva) | `S, SW, W, NW, N, NE, E, SE` *(hoje `S` tem só 4 e `E` só 3)* | 8 | **64** |
| **`Parry`** (Defesa) | `SW, W, NW, N, NE, E, SE` *(hoje só `S` existe)* | 8 | **56** |
| **`Hurt`** (Dano) | `SW, W, NW, N, NE, SE` *(hoje `S` e `E` existem)* | 8 | **48** |
| **`Dead`** (Morte) | `SW, W, N` *(hoje `S, SE, E, NE, NW` existem)* | 8 | **24** |

### Prioridade 2 — Deus das Histórias Normal (Espada)
Anexar referências: `Assets/Darklight/Resources/Darklight/FabiusStories/FabiusStoriesV3_Idle_S.png`, `FabiusStoriesV3_Walk_S.png`, `FabiusStoriesV3_Reactions_S.png`.

| Ação | Direções faltantes | Quadros por direção | Total de quadros |
|---|---|---:|---:|
| **`Parry`** (Defesa) | `S, SW, W, NW, N, NE, E, SE` *(hoje `S` tem só 2 quadros)* | 8 | **64** |
| **`Hurt`** (Dano) | `S, SW, W, NW, N, NE, E, SE` *(hoje `S` tem só 2 quadros)* | 8 | **64** |
| **`Dead`** (Morte) | `S, SW, W, NW, N, NE, E, SE` *(hoje `S` tem só 3 quadros)* | 8 | **64** |

### Prioridade 3 — Reações no modo Arcano/Punhos (opcional)
- **Normal (`FabiusStoriesV3_Arcane`) e Ultimate Loki (`FabiusStoriesV3_UltimateLoki_Arcane`):** faltam `Dodge`, `Hurt` e `Dead` (hoje não existem em nenhuma direção; `Parry` existe apenas em `E` e `S`). Podem reutilizar as reações de espada caso prefira economizar geração.

### Prioridade 4 — Skins bloqueadas no menu (opcional / futuro)
- `Soberano da Ruína` e `Fabius Trovão` aparecem como *"EM BREVE"* no menu de Skins e ainda não possuem sprites nem retratos de prévia.

## 4. Ações explicitamente fora do escopo (NÃO gerar)
- Não gerar **`Carregado`** (`StrikeKind.Charged` será removido da skin Deus das Histórias).
- Não gerar **`OndaDoVeu`** separado (continua unificado com `Pesado`).
- Não gerar **`Ruptura Arcana`** para a skin Deus das Histórias (Ultimate Loki é sua única transformação).
- Não gerar **`Ataque Aéreo`** nem **`Contra-Ataque`** separados para Deus das Histórias.
