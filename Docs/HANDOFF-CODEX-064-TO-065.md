# Handoff para Codex — Darklight: Requiem (`0.6.4-pre` → `0.6.5-pre`)

**Data:** 22/12/2026  
**Branch publicada:** `main` (e `feat/hd-pixel-evolution-064`)  
**Commit base (`0.6.4-pre`):** `a6a9beab`  
**Worktree ativa:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\hd-pixel-064`  
**Unity:** `6000.6.0f1` / URP 2D `17.6.0`  
**Alvo de hardware:** `1920×1080 @ 120 FPS` (~`8,33 ms`/frame) na **NVIDIA GeForce RTX 3050 6 GB**

---

## 1. Estado Atual (`Pré-Oficial 0.6.4` — Gothic Eclipse HD Rendering 2.0)

### Builds locais preservadas
- **`0.6.4-pre` (publicada na `main`):** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.4-pre\Windows\DarklightRequiem.exe` (`2,85 GB`, `0` erros, `8` warnings)
- **`0.6.3-pre` (rollback preservado):** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.3-pre\Windows\DarklightRequiem.exe` (`2,93 GB`, intacta)

### O que já foi entregue na `0.6.4-pre`
- **Normal Map Pipeline global (`294/294` validados em BC5):**
  - Baseado em [`Hugo-Dz/spritefusion-sprite-normals`](https://github.com/Hugo-Dz/spritefusion-sprite-normals) (**MIT**, licença em `Tools/SpriteNormals/LICENSE-spritefusion-sprite-normals.txt`).
  - Port fiel em Python/NumPy (`Tools/SpriteNormals/spritefusion_normals.py`) + automação (`Tools/SpriteNormals/generate_darklight_normals.py --all-maps`).
  - Cobre **todos os 10 mapas (`01`–`10`)** (`278` texturas) + **16 planilhas 8-direções** do Deus das Histórias (`3904×1952`).
  - **Compressão BC5 (-75% VRAM):** validada com erro angular médio `< 0,03°` (`DarklightNormalMapImporter.cs`, `UseBc5Compression = true`, fallback RGBA32 preservado).
  - **Carregamento sob demanda:** `DarklightNormalMapRegistry.cs` (LRU máx. 4 planilhas `3904×1952`, descarrega automaticamente ao trocar de capítulo ou desligar Normal Maps).
- **Gothic Eclipse HD Rendering 2.0 (10 mapas):**
  - Perfis individuais por mapa: `Assets/Darklight/Runtime/World/DarklightGothicEclipseProfiles.cs`.
  - Vento global e mundo reativo (zero alocações/frame): `Assets/Darklight/Runtime/World/DarklightWindController.cs`.
  - Shader `Assets/Darklight/Art/Remaster/RemasterSpriteLit.shader` (BC5/RGB `DecodeSpriteNormal`, perfis metal/pedra molhada/tecido/madeira/folhagem/magia, bandas discretas, `_WindSway`, rim esmeralda reativo).
  - Vínculo automático e em cache em runtime: `Assets/Darklight/Runtime/World/DarklightRemaster.cs`.
  - Camadas HD-2D, luz indireta econômica e água pixel art reativa (`ReactiveWaterHD`): `Assets/Darklight/Runtime/World/DarklightMap08DepthPilot.cs`.
- **Ultimate Loki Power Evolution:** luz esmeralda dinâmica, 6 fios temporais + 7 fragmentos rúnicos (`DarklightSmallTransformationAura.cs`) e `ContactLight` esmeralda (`DarklightCombatTrail.StoriesMagic.cs`).
- **Site & README:** atualizados no commit `a6a9beab` com `ultimate-loki-064.gif`.
- **Pesquisa técnica & licenças:** `Docs/GOTHIC_ECLIPSE_HD_20_RESEARCH.md` (8 repositórios analisados; `GiLight2D` mantido fora da build principal para proteger 120 FPS).

### Métricas `1920×1080` (RTX 3050 6 GB)
- **RAM estabilizada:** `851,9 MB` (`+8,3 MB` vs `0.6.3`)
- **VRAM total do sistema:** `3212 MB` (**`-113 MB` vs `0.6.3`** graças ao BC5)
- **GPU estabilizada:** `66%` (`0` erros no `Player.log`)
- **Espaço livre em `C:`:** `~28,1 GB` (a `Library` da worktree é uma junction compartilhada com `darklight-requiem-main\Library` — **não** duplique `Library`!).

### Pontos de atenção herdados (não regressões da `0.6.4`)
- **EditMode:** `652/680` passaram; `21/22` falhas não-gráficas são pré-existentes na base `0.6.3` (`AirCancel`, `WheelSurge`, `DaggerComboProfile`, `FabiusForms`, `FabiusRecovery`, áudio/bindings). Todos os testes `DarklightHdPixel064Tests` (`6/6`) e GPU (`ComplexionRenderTests`, `RuinFistsMaterialTests`, `SharedIrisRenderTests`) **passaram `9/9`**.
- **PlayMode:** `DarklightMap8ReviewTests` contém 4 testes legados de 2026-10-16 incompatíveis com `ApprovedMaps` (ex.: `DarklightMapDetails` removido).
- **Site (`#jogar`):** os links `.zip.001`/`.zip.002` ainda apontam para a última Release zipada no GitHub (`v0.4.2-pre`).
- **Observação visual Mapa 08:** dois pequenos recortes verticais retangulares nas colunas laterais pertencem aos assets `Layer00HD`/`Layer01HD` originais da `0.6.3`.

---

## 2. Próxima atualização — Pré-Oficial 0.6.5

*World Identity & Achievement Evolution*

A próxima sessão deve ser focada menos em tecnologia gráfica e mais em **identidade, personalidade e experiência do jogador**.

**Filosofia das versões:**
- **`0.6.3`:** profundidade e estabilidade.
- **`0.6.4`:** evolução gráfica global.
- **`0.6.5`:** identidade artística, referências e recompensas.

### 1. Identidade dos dez mapas

Não apenas diferenciar as cores e a iluminação, mas fazer cada região transmitir uma sensação completamente diferente.

- Atmosfera, ambientação sonora e trilha próprias.
- Elementos ambientais exclusivos.
- Pequenos acontecimentos durante a exploração.
- Composições arquitetônicas mais características.
- Sensações distintas de tranquilidade, tensão, abandono, grandiosidade e perigo.

O jogador deve conseguir reconhecer em qual região está mesmo sem olhar o minimapa.

### 2. Referências a outros jogos

| Inspiração         | Como incorporar                                     |
| ------------------ | --------------------------------------------------- |
| Devil May Cry 5    | Estilo, fluidez e detalhes dos combos.              |
| Ghost of Tsushima  | Vento, contemplação e direção cinematográfica.      |
| Phantom Blade Zero | Coreografia e intensidade dos confrontos.           |
| Minecraft          | Descobertas, conquistas e segredos recompensadores. |
| Octopath Traveler  | Composição ambiental e iluminação HD-2D.            |

Referências sutis, adaptadas à identidade autoral do Darklight, sem parecer uma coleção de elementos copiados.

### 3. Achievement Evolution 2.0

Remover as dez conquistas concedidas simplesmente por concluir capítulos e substituí-las por desafios interessantes.

Manter as **24 conquistas necessárias para desbloquear o menu Obsidiana Dourada**, reformulando sua distribuição:

| Conquista proposta | Requisito                                              |
| ------------------ | ------------------------------------------------------ |
| Dança das Lâminas  | Derrotar cinco inimigos consecutivos sem sofrer dano.  |
| Precisão Abissal   | Acertar dez golpes pesados consecutivos.               |
| Além do Tempo      | Derrotar um chefe na forma Deus das Histórias.         |
| Mestre das Armas   | Alternar entre Katana e Punhos durante um confronto.   |
| Intocável          | Vencer um confronto sem sofrer dano.                   |
| Ecos do Passado    | Descobrir uma referência secreta.                      |
| Entre Irmãos       | Vencer Lucius sem utilizar cura.                       |
| Contra o Destino   | Vencer um combate após ficar com menos de 15% de vida. |
| Explorador do Véu  | Descobrir uma área secreta.                            |
| Harmonia do Caos   | Utilizar três formas diferentes em um mesmo confronto. |

São propostas iniciais; os requisitos precisam ser ajustados à dificuldade real do jogo.

Preservar a conquista suprema, a fanfarra e a transição especial para o menu **Obsidiana Dourada** ao atingir 100%, mantendo compatibilidade segura com saves antigos.

---

### Checklist rápido para o Codex iniciar a `0.6.5`
1. Criar branch/worktree a partir de `main` (`a6a9beab`), **reutilizando** a junction `Library → darklight-requiem-main\Library`.
2. Inspecionar `DarklightAchievements.cs` e mapear a migração segura de saves das 10 conquistas de capítulo para as 10 novas conquistas de desafio.
3. Definir fichas de identidade sensorial (som, vento, eventos ambientais, composição) para os mapas `01`–`10` aproveitando `DarklightGothicEclipseProfiles.cs` e `DarklightWindController.cs`.
4. Preservar a meta de **120 FPS em 1080p na RTX 3050** e manter a `0.6.4-pre` / `0.6.3-pre` intactas como rollback.
