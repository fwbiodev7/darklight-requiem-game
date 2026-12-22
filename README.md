<div align="center">

<img src="Website/dist/assets/darklight-logo-pixel.png" alt="Darklight: Requiem" width="420" />

# DARKLIGHT: REQUIEM

**Hack and Slash 2D em Pixel Art · Fantasia Sombria · Gothic Eclipse**

*Atravesse o Véu e enfrente seu irmão nas ruínas de Vespera.*

[![Status](https://img.shields.io/badge/Vers%C3%A3o-Pr%C3%A9--Oficial%200.6.3-c9973e?style=flat-square)](https://github.com/fwbiodev7/darklight-requiem-game/releases)
[![Engine](https://img.shields.io/badge/Unity-6000.6%20URP%202D-1f2937?style=flat-square&logo=unity)](https://unity.com/)
[![Performance](https://img.shields.io/badge/1080p%20RTX%203050-120%20FPS%20%7C%201%25%20Low%20105-2bb89c?style=flat-square)](#desempenho-real-rtx-3050-1080p)
[![PixelFX](https://img.shields.io/badge/PixelFX-48%20efeitos%20MIT-7c3aed?style=flat-square)](Docs/Darklight/ThirdParty/PixelFX-MIT.txt)
[![Site](https://img.shields.io/badge/Site%20Oficial-darklightrequiemgame.vercel.app-9b1c31?style=flat-square)](https://darklightrequiemgame.vercel.app)

</div>

---

## Destaques das Últimas Atualizações (`0.6` → `0.6.3-pre`)

### Árvore de Conquistas 2.0 (`0.6.3-pre`)
- **25 medalhões exclusivos** (`Medals31.png`, grade 5×5) distribuídos em ramos navegáveis com **contadores ao vivo** (`CAPÍTULOS 10/10`, `RELÍQUIAS 10/10`, `ASCENSÃO 4/4`).
- **6 raridades** (`COMUM`, `INCOMUM`, `RARA`, `ÉPICA`, `LENDÁRIA`, `SUPREMA`) com cores, molduras, durações e **acordes sonoros distintos**.
- **3 conquistas secretas** com pistas narrativas até serem descobertas, **zoom/pan suave** (`Z` ou scroll do mouse) e centralização automática.
- **Data de desbloqueio persistida** (`awardDates[25]`), destaque da conquista mais recente e fila organizada de toasts com partículas PixelFX.
- **100% compatível com saves antigos** e desbloqueio permanente do **Menu Obsidiana Dourada** ao completar as 24 conquistas principais.

<p align="center">
  <img src="Docs/Images/Showcase063/conquistas-063.png" alt="Árvore de Conquistas 2.0 — 24/24" width="88%" />
</p>

### Depth & World Layering Evolution (`0.6.3-pre`)
- **Oclusão real por base (`foot.y`):** árvores, pilares, paredes e arcos mantêm sua profundidade real e **ocultam Fabius** quando ele está atrás — usando *alpha fade* suave apenas quando necessário, sem desligar o cenário (`forceRenderingOff`).
- **Profundidade 2.5D simulada nos 10 mapas:** névoa abissal em duas camadas com *parallax* seletivo, elevação luminosa por patamar e faixas de oclusão ambiental (`AO`), com rollback individual por capítulo.
- **Ordenação unificada:** `DarklightSorting.OrderForY(...)` aplicado a atores, props, correntes e efeitos **PixelFX**.

<p align="center">
  <img src="Docs/Images/Showcase063/mapa08-depth-063.png" alt="Mapa 08 — Véspera sob Eclipse com Depth Evolution" width="88%" />
</p>

### PixelFX Evolution — 48 Efeitos Exclusivos (`0.6.1` → `0.6.2-pre`)
- Integração de **48 efeitos distintos** do catálogo [`patch-gg/pixelfx`](https://github.com/patch-gg/pixelfx) (**MIT**), empacotados em `darklight-surfaces` (`8,64 MB`, `FilterMode.Point`, escala estritamente uniforme).
- **Zero sobreposição visual:** na `0.6.2`, emissores antigos de impacto, corte e faísca foram substituídos exclusivamente pelo PixelFX (preservando iluminação de contato e impulso de câmera).
- **Cobertura completa:** Katana Normal, Punhos & Grevas Abissais, Defesa/Parry, Ruptura, Serafim Carmesim, Deus das Histórias (esmeralda & dourado), Lucius (Normal e Arconte), transformações, habilidades de forma, esquiva, ambiente dos 10 mapas, cura/elixir, level-up e conquistas.
- **Licença Leira PixelFX auditada** em `Docs/Darklight/ThirdParty/LeiraPixelFX/` (1.046 efeitos verificados no catálogo oficial `beta-1.7.78`).

<p align="center">
  <img src="Docs/Images/Showcase063/combate-063.png" alt="Precisão de impacto em combate real" width="48%" />
  <img src="Docs/Images/Showcase063/pixelfx-combat.gif" alt="GIF de combate PixelFX 0.6.2" width="48%" />
</p>

### Precisão de Impactos & HUD Evolution (`Interface 3.1`)
- Projeção de impacto corrigida pela altura real do atacante e plano de profundidade (`DarklightStrikeResolver.cs`), alinhando centelhas exatamente ao ponto de contato (`contact4` → `contact9`).
- HUD agrupado com atalhos contextuais, elixires e menu à direita, sem sobreposição com dicas de treino ou barra de chefe.

---

## Desempenho Real (RTX 3050 · 1080p · Janela Focada)

| Cena (1920×1080) | `0.6.2-pre` (`fps6`) | `0.6.3-pre` (`fps9`) | Evolução |
|---|---:|---:|---|
| `exploration-dark` | 120,14 FPS · 1% low 100,22 | **120,15 FPS · 1% low 102,10** | +1,88 FPS 1% low |
| `exploration-bright` *(Mapa 08 + Depth)* | 120,12 FPS · 1% low 100,58 | **120,15 FPS · 1% low 100,80** | Estável |
| `motorcycle-combat-three-AI` | 119,73 FPS · 1% low 81,09 | **120,14 FPS · 1% low 105,39** | **+24,30 FPS 1% low** (`PrewarmCombat`) |

---

## Histórico de Versões Recentes

- **`0.6.3-pre`** — Achievement Evolution 2.0 (6 raridades, zoom/pan, datas, secretas), Depth Evolution nos 10 mapas, `PrewarmCombat` (+24,3 FPS no 1% low) e licenças oficiais Leira PixelFX.
- **`0.6.2-pre`** — Substituição exclusiva de impactos, cortes e faíscas legados pelo PixelFX, perfis individuais por efeito e deduplicação por frame.
- **`0.6.1-pre`** — Integração funcional de 48 efeitos PixelFX (MIT) em pool reutilizável, correção da altura de impacto e auditoria completa das 25 conquistas.
- **`a8d65e27` (Interface 3.1)** — Novo HUD agrupado e 25 medalhões `Medals31.png`.
- **`0.4.2-pre`** — Rastro acompanhando a lâmina nas 8 direções e pausa de impacto em golpes pesados.

---

## Estrutura do Repositório

- `Assets/Darklight/Runtime/` — Combate, campanha, IA, HUD, conquistas (`DarklightAchievements.cs`), profundidade (`DarklightMap08DepthPilot.cs`) e banco PixelFX (`DarklightPixelFXBank.cs`).
- `Assets/Darklight/Resources/Darklight/PixelFX/` — 48 spritesheets curados + `manifest.json`.
- `Assets/Darklight/Resources/Darklight/ApprovedMaps/` — Os 10 mapas ilustrados com dados vetoriais e iluminação.
- `Docs/Darklight/ThirdParty/` — Licenças MIT (`PixelFX-MIT.txt`, `PixelFX-NOTICE.md`) e documentos oficiais Leira PixelFX.
- `Website/dist/` — Site oficial do jogo.

---

## Licenças & Notas

- **PixelFX (`patch-gg/pixelfx`):** Licença **MIT** (`Docs/Darklight/ThirdParty/PixelFX-MIT.txt`).
- **Leira PixelFX:** Sprites e animações exportadas gratuitas para uso comercial (`Docs/Darklight/ThirdParty/LeiraPixelFX/LICENSE.md`).
- **Áudio local pendente:** `ObsidianReward.mp3` **não está rastreado nem distribuído** neste repositório até confirmação formal de licença.
- **Arquivos excluídos do Git:** executáveis, builds locais, caches e temporários.

---

<div align="center">
  <sub>© 2026 Darklight: Requiem · Abra <code>Assets/Darklight/Scenes/DarklightCampaign.unity</code> no Unity 6000.6.0f1</sub>
</div>
