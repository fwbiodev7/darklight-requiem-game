# DARKLIGHT: REQUIEM — Art Bible Digital & Relatório Técnico de Mecânicas

> **Gerado a partir do estudo direto (somente leitura) dos assets em `Assets/Darklight/Resources/Darklight/`, dos scripts C# em `Assets/Darklight/Runtime/` e das 4 skills oficiais em `Tools/Skills/`.**

---

## 1. Catálogo Real dos Assets Estudados (`220` PNGs em `Resources/Darklight/`)

| Pasta Canônica | Quantidade | Dimensões / Grade Observada | Cores Amostradas | Classificação |
|---|---:|---|---|---|
| `FabiusStories/` | 1 | `3904×2928` (`8×6` de `488×488`, PPU `68`) | ~2.938 | Canônico Aprovado (`DarklightStoriesBank.cs`) |
| `FabiusForms20261111/` | 61 | `1774×887` (`4×2`) e variantes | ~6.771 | Canônico Aprovado |
| `OfficialTransitions20261114/` | 3 | `1774×887` (`4×2`) | ~7.516 | Canônico Aprovado (Ruptura, Serafim, Lucius Arconte) |
| `LuciusNormal20261109/` | 24 | `1536×1024` (`384×512`) / `1774×887` | ~5.477–5.653 | Canônico Aprovado (Boss Fase 1) |
| `LuciusHooded20261110/` | 2 | `1536×1024` (`4×2`) | ~5.477 | Canônico Aprovado |
| `LuciusArconte20261111/` | 37 | `1536×1024` / `1099×1431` | ~5.869 | Canônico Aprovado (Boss Fase 2) |
| `CombatParticlesV2/` | 64 | `813×354` e famílias | ~2.969 | Canônico Aprovado (7 famílias VFX) |
| `FistsCombatStance20261118/` | 3 | `1920×1024` | ~6.386 | Canônico Aprovado |
| `OfficialCast/` | 19 | `548×1057` (`Lady`, `Nero`, `MatriarcaRubra`) | ~10.166 | Canônico Aprovado |
| `Maps/`, `Loading/`, `SecondaryCharacters/` | 6 | `1536×1024`, `1672×941`, `329×402` | ~6.019–12.287 | Canônico Aprovado |

---

## 2. Verdadeiro Estilo Artístico do DARKLIGHT
- **Não é pixel art 16 cores:** Os sprites canônicos utilizam **~2.900 a 7.500+ cores** com sombreamento multi-stop, contornos escuros definidos, brilho especular em fivelas metálicas/botas de couro e gradientes coloridos nas pontas dos casacos (carmesim em Fabius Ruptura, azul abissal em Lucius Normal, esmeralda rúnico em Lucius Arconte e dourado rúnico em Ultimate Loki).
- **Proporção Chibi-Gótica (~1:3,3 cabeças):** Cabeça expressiva, ombros compactos, casaco longo com barra rasgada em cauda, botas pesadas com múltiplas fivelas.
- **8 Direções sem Espelhamento Assimétrico:** Ordem padrão `4×2`: linha 0 = `S, SW, W, NW`; linha 1 = `N, NE, E, SE`. Espadas nas costas (Lucius) ou katana na mão direita (Fabius) nunca devem ser espelhadas horizontalmente de forma cega.
- **Efeitos Mágicos Independentes:** Auras, círculos no chão e projéteis (`Linhas Temporais`, `CombatParticlesV2`) são emitidos por sistemas independentes na camada VFX e **não** devem fundir-se à anatomia das mãos ou rosto.

---

## 3. Perfis Detalhados (Skin vs Transformação)
- **Skin ≠ Transformação:** Uma **skin** (como `Ultimate Loki`) altera vestimenta, chifres, capa e VFX autorizados **preservando integralmente a identidade facial e anatômica do Fabius** (pele clara/pêssego, **nunca** pele verde!). Uma **transformação** (como `Ruptura`, `Serafim Carmesim`, `Deus das Histórias`, `Lucius Arconte`) altera estado de combate, cor dos olhos/pontas do cabelo, aura e parâmetros mecânicos.
- **Perfis implementados em `darklight_visual_dna.py`:** `fabius_normal`, `fabius_ruptura`, `fabius_serafim_carmesim`, `fabius_deus_historias`, `fabius_ruptura_arcana`, `ultimate_loki`, `lucius_normal`, `lucius_arconte`.

---

## 4. Mecânicas Reais Estudadas no Unity (Contratos de Gameplay)
- **Escala & Renderização (`DarklightCharacterView.cs`, `darklight-pixel-perfect-qa`):** `WorldVisualScale = 1.325f`, `FilterMode.Point`, `RGBA32`, sem mipmaps, `SnapRenderPosition` no grid da câmera ortográfica (`GameplayHalfHeight = 4.96875f`).
- **Combate (`CombatModel.cs`, `AttackDefinition.cs`, `DarklightCombatRules.cs`):**
  - `LightAttack`: `startup = 0.12s`, `active = 0.10s`, `recovery = 0.22s`, `range = 1.6f`, `HitShape.Sector (110°)`.
  - `Dodge`: `0.23s`, cooldown `0.38s`, i-frames `0.02s..0.19s`, eco a cada `0.05s` (`y = 0.12f`).
  - `Parry`: `0.26s`, Perfect Parry `< 0.14s`, ângulo `<= 70°`, janela de contra-ataque `0.80s` (`y = 0.85f`).
  - `Combo`: janela `0.55s`, ramificação por pausa `0.18s..0.55s`.
- **Boss Lucius (`DarklightEnemyLucius*.cs`, `DarklightLuciusCombatProfile.cs`):**
  - 3 coreografias: `SwordHorizontal` (`Sweep 85°`), `SwordVertical` (`Sector 60°`), `SwordThrust` (`Thrust 35°`).
  - Fase 2 (`HP <= 60%`): `LuciusTransformationDuration = 4.2s`, libera `Arconte` em `progress >= 0.52f`, velocidade `2.30 -> 2.85`, energia `Color(0.24, 1, 0.38, 1)`.
  - Fase 3 (`HP <= 25%`): `LuciusFinalExchange`.
- **Contratos de Exportação DARKLIGHT:** Grade `4×2`, 8 quadros, células `488×488` ou `976×976`, `PPU 136` ou `272`, pivô `[0.5, 0.139344]`, `FilterMode.Point`, `RGBA` transparente, escala uniforme por folha.
