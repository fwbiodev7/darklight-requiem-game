<div align="center">

<img src="Website/dist/assets/banner-severance.jpg" alt="Darklight: Severance" width="100%" />

<br />

<img src="Website/dist/assets/darklight-logo-pixel.png" alt="Darklight: Severance" width="420" />

# DARKLIGHT: SEVERANCE

**Hack and Slash 2D em Pixel Art · Fantasia Sombria · Gothic Eclipse**

*Atravesse o Véu e enfrente seu irmão nas ruínas de Vespera.*

[![Status](https://img.shields.io/badge/Vers%C3%A3o-Pr%C3%A9--Oficial%200.6.6.6--pre%20Windows-2bb89c?style=flat-square)](https://github.com/fwbiodev7/darklight-requiem-game/releases)
[![Engine](https://img.shields.io/badge/Unity-6000.6%20URP%202D-1f2937?style=flat-square&logo=unity)](https://unity.com/)
[![Normal Maps](https://img.shields.io/badge/Normal%20Maps-294%20BC5%20%28-75%25%20VRAM%29-16a34a?style=flat-square)](Docs/GOTHIC_ECLIPSE_HD_20_RESEARCH.md)
[![PixelFX](https://img.shields.io/badge/PixelFX-48%20efeitos%20MIT-7c3aed?style=flat-square)](Docs/Darklight/ThirdParty/PixelFX-MIT.txt)
[![Site](https://img.shields.io/badge/Site%20Oficial-darklightrequiemgame.vercel.app-9b1c31?style=flat-square)](https://darklightrequiemgame.vercel.app)

</div>

---

## Windows x64 · 0.6.6.6-pre

[Parte 1 · 1,60 GB](https://github.com/fwbiodev7/darklight-requiem-game/releases/download/v0.6.6.6-pre/Darklight-Severance-0.6.6.6-pre-Windows-x64.zip.001) · [Parte 2 · 1,47 GB](https://github.com/fwbiodev7/darklight-requiem-game/releases/download/v0.6.6.6-pre/Darklight-Severance-0.6.6.6-pre-Windows-x64.zip.002) · [SHA-256](https://github.com/fwbiodev7/darklight-requiem-game/releases/download/v0.6.6.6-pre/SHA256SUMS.txt) · [Release](https://github.com/fwbiodev7/darklight-requiem-game/releases/tag/v0.6.6.6-pre)

Salve as duas partes juntas. Abra a extensão .001 no 7-Zip, extraia a pasta e execute `Jogar-Severance-0666.cmd`. Reserve 7 GB para baixar e extrair o jogo.

O novo jogo começa no Prólogo de Inverno. Encontre os três selos e procure calor junto aos braseiros para abrir o portão de Vespera. A versão inclui oito cinematográficas e os dez capítulos da campanha.

## Android ARM64 · 0.6.6.6-pre

[Baixar APK · 816,6 MB](https://github.com/fwbiodev7/darklight-requiem-game/releases/download/v0.6.6.6-pre/Darklight-Severance-0.6.6.6-pre.apk) · [SHA-256](https://github.com/fwbiodev7/darklight-requiem-game/releases/download/v0.6.6.6-pre/SHA256-Android.txt) · [Trailer oficial](https://darklightrequiemgame.vercel.app/#trailer)

Android 8 ou posterior, ARM64, IL2CPP, versionCode 111. Para manter o progresso, instale sobre a versão anterior. Assinatura v2 e oito cinematográficas verificadas no pacote. Teste físico pendente.

[Comparador e galeria local](Website/dist/divine066.html) · [Website preparado](Website/dist/index.html)

<p align="center"><img src="Website/dist/assets/divine066/map-7.png" alt="Deus da Trovoada em uma captura real da build Windows Divine 1.0, mapa 07" width="78%" /></p>

<p align="center"><img src="Website/dist/assets/divine066/mobile-landscape.png" alt="Interface touch em simulação na Unity; não é uma captura de aparelho Android" width="78%" /></p>

As imagens são da build Windows Divine 1.0 e da inspeção de interface na Unity. **Pendentes:** build final 0.6.6, novas comparações com luzes ligadas/desligadas, benchmark Windows, APK e testes em aparelho Android. Layout vertical não certifica suporte de gameplay vertical. Nenhum número histórico de FPS, RAM, VRAM ou tamanho descreve a 0.6.6 sem nova medição.

---

## Histórico das atualizações (`0.6` → `0.6.4-pre`)

### Gothic Eclipse HD Rendering 2.0 (`0.6.4-pre`)
- **Normal Map Pipeline global (`294/294` validados em BC5):** integração do algoritmo open source [`Hugo-Dz/spritefusion-sprite-normals`](https://github.com/Hugo-Dz/spritefusion-sprite-normals) (**MIT**) cobrindo **todos os 10 mapas (`01`–`10`)** e **16 planilhas 8-direções** do Deus das Linhas Temporais (`3904×1952`).
- **Compressão BC5 (-75% VRAM):** erro angular médio `< 0,03°` com reconstrução automática de `Z` no shader `RemasterSpriteLit.shader` e carregamento sob demanda (LRU máx. 4 planilhas).
- **Material Evolution 1.0 & Living World 2.0:** perfis individuais por mapa e classificação automática de materiais em runtime (`metal/Katana`, `pedra molhada`, `madeira`, `tecido`, `vegetação` com `_WindSway`, `magia` emissiva), além de água pixel art reativa (`ReactiveWaterHD`), feixes direcionais únicos e luz indireta econômica (`IndirectBounceHD`).
- **Deus das Linhas Temporais Power Evolution:** aura esmeralda dinâmica (6 fios temporais + 7 fragmentos rúnicos), `ContactLight` esmeralda na transformação e impactos arcanos, e ressonância luminosa no ambiente.
- **Opções gráficas escaláveis:** `Normal Maps (HD Pixel)`, `Força do Relevo (0%–150%)` e `HD Pixel (Global 10 Mapas)` em *Opções → Vídeo / Gráficos*.
- **Benchmark RTX 3050 (`1920×1080`):** build `2,85 GB` (`-0,08 GB` vs `0.6.3`), VRAM `3212 MB` (`-113 MB` vs `0.6.3`), RAM `851,9 MB`, GPU `66%`, `0` erros no `Player.log`.

<p align="center">
  <img src="Docs/Images/Showcase064/ultimate-loki-064.gif" alt="Deus das Linhas Temporais — Aura Esmeralda e Golpe Pesado 0.6.4" width="68%" />
</p>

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
- **Cobertura completa:** Katana Normal, Punhos & Grevas Abissais, Defesa/Parry, Ruptura, Serafim Carmesim, Deus das Linhas Temporais (esmeralda & dourado), Lucius (Normal e Arconte), transformações, habilidades de forma, esquiva, ambiente dos 10 mapas, cura/elixir, level-up e conquistas.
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

- **`0.6.4-pre`** — **Gothic Eclipse HD Rendering 2.0**: 294 Normal Maps (BC5, `-75%` VRAM) nos 10 mapas e 8 direções, perfis visuais individuais por região, `Material Evolution 1.0`, `Living World 2.0` (`_WindSway` + vento global), água pixel art reativa e **Deus das Linhas Temporais** esmeralda.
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
  <sub>© 2026 Darklight: Severance (anteriormente Darklight: Requiem) · Abra <code>Assets/Darklight/Scenes/DarklightCampaign.unity</code> no Unity 6000.6.0f1</sub>
</div>
