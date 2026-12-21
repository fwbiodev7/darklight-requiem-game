# Handoff Intermediário — Darklight: Requiem 0.6.3-pre (Depth Pilot Map 08 + Prewarm + Leira Audit)

- **Data:** 21/12/2026
- **Branch isolada:** `codex/depth-063-pilot-map08-20261221` (a partir de `df5e76a7`)
- **Executável 0.6.3-pre:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.3-pre\Windows\DarklightRequiem.exe`
- **Build 0.6.2-pre preservada (backup):** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.2-pre\Windows\DarklightRequiem.exe`
- **Espaço livre em C:** ~26,2 GB

## 1. Correções Implementadas (0.6.3-pre / `a8`)
- **Recuperação do `1% low` em combate (`81,09 → 103,07 FPS`):** causa raiz era `Sprite.Create` sob demanda no primeiro golpe (`ground-slam` 39f, `dark-explosion` 47f, `rune-circle` 48f). Adicionado `DarklightPixelFXBank.PrewarmCombat()` no carregamento do mapa (`DarklightCampaign.cs`).
- **Oclusão real e Y-sorting (`DarklightRemaster.cs`, `DarklightMapOcclusion.cs`):** removido `piece.forceRenderingOff = true` e o rebaixamento de `SortingGroup` por AABB simples. Agora usa `HasOccludedActorBehind(...)` — estruturas ocultam Fabius quando ele está atrás da base (`actor.Order < structureOrder`) e aplicam apenas *alpha fade* suave (`0.52f`) quando necessário.
- **Ordenação unificada e PixelFX com profundidade:** unificado `DarklightSorting.OrderForY(...)` em `DarklightCampaign.cs`, `DarklightMultiverse.cs` e `DarklightChainView.cs`. `DarklightPixelFXBank.Play(...)` agora calcula `DarklightSorting.OrderForY(position.y) + 2` em vez de `902` fixo.
- **Mapa Piloto 08 — Véspera sob Eclipse (`DarklightMap08DepthPilot.cs`):** ativado apenas para `chapter == 7` (flag de rollback `Enabled = true`). Adiciona 2 planos de névoa abissal com parallax suave, elevação luminosa carmesim no patamar superior e 3 faixas de oclusão ambiental (`AO`) nas bordas dos patamares (`sortingOrder -199..-197`).

## 2. QA e Benchmark (`fps7` vs `fps6`, RTX 3050, 1080p, `Focused = 1.0`)
- `a8`: `UnityExitCode: 0` (pico ~652 MB)
- `contact7`: `0` · `hud7`: `0` · `fps7`: `0`
- `exploration-dark`: **120,09 FPS** · 1% low **99,75** · P95 **9,14 ms** (0.6.2: 120,14 / 100,22)
- `exploration-bright` (Mapa 08 com DepthPilot): **120,14 FPS** · 1% low **105,19** · P95 **8,93 ms** (0.6.2: 120,12 / 100,58)
- `motorcycle-combat-three-AI`: **120,13 FPS** · 1% low **103,07** · P95 **9,06 ms** (0.6.2: 119,73 / **81,09** — **+21,98 FPS**)

## 3. Auditoria Oficial Leira PixelFX (`beta-1.7.78` via GitHub)
- **Repositório oficial:** `https://github.com/Leira-Studio/leira-pixelfx/releases/tag/beta-1.7.78`
- **Catálogo confirmado (`effects.json`):** **1.046 efeitos** (**645 © 2026 Leira Studio**, **310 MIT**, **90 CC0 1.0**, 1 sem tag).
- **Licença (`LICENSE.md`):** sprites e animações exportados com Leira PixelFX são **gratuitos para uso comercial**, modificáveis, crédito opcional.
- **8 efeitos prioritários confirmados:** `Sword lightning slash`, `Sword flame blade`, `Sword whirlwind`, `Sword leap slam`, `Bow black hole`, `Mage chain lightning`, `Mage holy beam`, `Wind gust`.
- **Entrega atual da release:** `leira-web-1.7.78.html` (16,65 MB — app web local, sem instalador `.exe`).

## 4. Próximos Passos (após aprovação visual do Mapa 08)
1. Expandir `DepthPilot` para os mapas **09, 10, 06, 05** e demais.
2. Exportar o primeiro lote **P0** do `leira-web-1.7.78.html` substituindo equivalentes inferiores (sem reintroduzir sobreposição).
3. Revisar os 2 estandartes chapados da balaustrada inferior no Mapa 08.
