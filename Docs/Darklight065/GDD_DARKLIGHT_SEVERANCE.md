# Game Design Document (GDD) Definitivo — DARKLIGHT: SEVERANCE

**Versão de referência:** `0.6.6.4-pre` (29/12/2026)
**Título definitivo:** **DARKLIGHT: SEVERANCE** *(migração não destrutiva de `DARKLIGHT: REQUIEM`)*
**Plataformas:** Windows x64 DX11 (meta `1080p / 120 FPS` na RTX 3050 6 GB) • Android ARM64 IL2CPP (`applicationId: com.darklight.requiem.inspection`)
**Engine:** Unity `6000.6.0f1` • URP 2D `17.6.0` • Input System `1.20.0` • uGUI `2.6.0`

**Legenda de estado usada em todo o documento:**
- **`[IMPLEMENTADO]`** — presente no código/assets da `0.6.6.4-pre`.
- **`[VALIDADO]`** — verificado por teste focado ou captura real na Unity.
- **`[PRODUZIDA]`** — cinematográfica externa já finalizada no Higgsfield.
- **`[PLANEJADO]`** — aprovado para próximas rodadas (Codex).
- **`[EXPERIMENTAL / PROPOSTA]`** — conceito ou ferramenta ainda não integrado em runtime.

---

## 1. Visão, Lore e Origem da Ruptura

**Vespera** foi erguida sobre condutores rúnicos antigos que extraíam energia do subsolo para iluminar oficinas, observatórios e catedrais. Quando a demanda superou o que o alicerce suportava, abriu-se a **Ruptura** — rasgando o céu em um **eclipse perpétuo** e conectando a cidade ao **Véu**.

- **Fabius** nasce com uma ponte no próprio sangue capaz de atravessar o Véu e empunha **Requiem**. Ao longo da campanha descobre que sua mãe não fugiu durante a primeira Ruptura: ela permaneceu na Catedral do Sangue para selar a fenda inicial.
- **Lucius** (irmão mais velho / *Lucien Veyr*) carrega a mesma herança e conhece *Requiem* antes de Fabius. Sua assinatura aparece nos condutores que drenam a energia da cidade para o Véu. Antes da Ruptura, os dois irmãos tinham o juramento de contar *"um, dois, três"* para respirar e nunca ficarem em lados opostos.
- **Aliados canônicos `[IMPLEMENTADO]`:**
  - **Lady (Lyra Moreau):** guia e suporte à distância (`CanCallLady`, pele/visual selecionável, botão `CHAMAR LADY` no HUD).
  - **Ícaro Nox:** técnico de frequências no Distrito do Vinil; auxilia contra os Ecos.
  - **Nero (Kael):** começa como antagonista/guarda da Rua das Cinzas, é corrompido pelo Véu Profundo (*Nero Fraturado*), pode ser poupado e atuar em trégua temporária (`NeroApoio`).
  - **Maelis, Cartógrafa das Fendas:** NPC de descoberta nos capítulos 1, 2 e 4 (`DarklightMultiverse.cs`).

---

## 2. Estrutura dos 10 Capítulos + Prólogo Opcional `[IMPLEMENTADO]`

Fonte canônica: `DarklightProgress.cs` (`DarklightStory`) e `Docs/Darklight065/Regioes.md`.

| # | Capítulo | Local (`Places`) | Chefe (`Bosses`) | Identidade Ambiental & Direção |
|---|---|---|---|---|
| **P** | **Prólogo de Inverno** *(opcional)* | Vale das Fundações | — (exploração e 3 vestígios) | Neve medieval/steampunk/rúnica, colisão aberta, pinheiros reposicionados, sombras frias compactadas, PixelFX 2.0, `winter-discoveries-v1.json`. `[VALIDADO 0.6.6.4-pre]` |
| **1** | **A Noite da Ruptura** | Rua das Cinzas | **Nero** | Praça circular, mercado, oficinas, capela e chuva nos telhados. Abertura da jornada e despertar de *Requiem*. |
| **2** | **Vozes do Abismo** | Distrito do Vinil | **Cantor do Abismo** | Lojas de discos, gramofone, dutos de vapor e palco; Ecos repetem vozes perdidas. Introdução de Ícaro Nox. |
| **3** | **Sangue Desperto** | Catedral do Sangue | **Matriarca Rubra** | Nave, altares e rosácea com feixes quentes. Revelação sobre a mãe de Fabius e a origem da primeira Ruptura. |
| **4** | **O Projeto Eclipse** | Laboratório Eclipse | **Sentinela Eclipse** | Cápsulas, cristal-mestre, terminais e válvulas de vapor. Três servidores ligam o projeto ao observatório. |
| **5** | **Além do Véu** | Jardim dos Ecos | **Guardião do Véu** | Árvores carmesim, arcos quebrados, pétalas ao vento; memórias viram pedra. |
| **6** | **O Último Eclipse** | Observatório Vespera | **Lucien Veyr** | Telescópios, armilares e biblioteca. Condutores drenam Vespera; assinatura de Lucius descoberta. |
| **7** | **Herança Carmesim** | Cripta dos Primeiros | **Valtherion — Primeiro Guardião** | Túmulos, capelas e estátuas. A linhagem antiga usava o símbolo de *Requiem*; esconde o *Motor Selado*. |
| **8** | **A Cidade Sem Amanhecer** | Catedral do Crepúsculo | **Seraphine — Rainha da Noite** | Sobreviventes cercados na praça e abrigo resistente; resgate e proteção da entrada. |
| **9** | **O Trono do Vazio** | Véu Profundo | **Nero Fraturado** | Ilhas irregulares e fissuras violetas. Três selos abrem caminho até Nero consumido pela corrupção. |
| **10** | **Darklight: Severance** | Coração do Eclipse | **Nocthar — Rei do Vazio** / **Lucius** (duelo final) | Arena circular ritual, eclipse gigante e escolha de postura diante de Lucius (*Ouvir* ou *Cobrar dívida de sangue*). |

> **Proposta futura `[EXPERIMENTAL / PROPOSTA]`:** *O Último Alicerce* (titã sob as fundações da região da Matriarca) segue apenas em pré-produção no roadmap, sem substituir encontros existentes.

---

## 3. Transformações, Skins e Retratos `[IMPLEMENTADO]`

Fonte: `DarklightCampaignTransformations.cs` e `SkinFaces.png` (`1536×1024`, 6 retratos lossless `512×512`).

| Slot | Identidade Visual | Desbloqueio / Uso | Duração / Custo | Retrato |
|---|---|---|---|---|
| **Base Normal** | Fabius clássico (sobretudo preto com forro carmesim) | Padrão | — | `SkinFace_0_Base_Normal` |
| **Ruptura (Forma 1)** | Cabelo com mechas e aura carmesim | Progresso da campanha (`FormUnlocked >= 1`) | `60` Sangue • `180s + 2s×mastery` (entrada `1.25s`) | `SkinFace_3_Base_Form1` |
| **Serafim Carmesim (Forma 2)** | Asas carmesim translúcidas e armadura prata/rubi | Progresso da campanha (`FormUnlocked >= 2`) | `60` Sangue • `180s + 2s×mastery` (entrada `4.6s`) | `SkinFace_4_Base_Form2` |
| **Stories Normal** | Traje místico verde/ouro com elmo ornamentado | Skin Stories (`EquippedCosmetic == 1`) | — | `SkinFace_1_Stories_Normal` |
| **Ultimate Loki (Deus das Histórias)** | Coroa dourada/esmeralda e manto do tempo | Skin Stories transformada (`OnlyUltimateLokiForm`) | `60` Sangue (entrada `1.35s` com wipe) | `SkinFace_5_Stories_Form2` |
| **Trovoada (Martelo)** | Elmo alado prata, capa carmesim/pele e raios | Skin Trovoada (`EquippedCosmetic == 2`) | Sem transformação (`EnforceCosmeticForm`) | `SkinFace_2_Trovoada_Hammer` |

---

## 4. Arsenal Completo `[IMPLEMENTADO]`

- **Requiem (Katana):** arma inicial, corte preciso e habilidade `Onda do Véu`.
- **Adagas:** golpes rápidos de curto alcance.
- **Corrente / Punhos & Grevas (*Punhos Arcanos*):** longo alcance; com *Ruin Fists* ativo alterna socos/chutes e rajada arcana.
- **Cavaleiro do Abismo (`AbyssRider`):** serra e moto (ataques pesados, derrapagem e final). Desbloqueio vinculado ao *Motor Selado* na Cripta dos Primeiros.
- **Martelo Rúnico / Trovoada (`HammerHUD.png`):** equipamento exclusivo da skin Trovoada com VFX/áudio dedicados (`Thunder0662`).

---

## 5. Progressão, Conquistas, Legados, Referências e Finais

- **Conquistas (`DarklightAchievements.cs`, save v3) `[IMPLEMENTADO]`:** **24 conquistas** (10 desafios de combate/exploração + 10 relíquias de capítulo + 4 marcos de ascensão/armas) + conquista suprema separada **Além da Eternidade** (exige 24/24). Desbloqueio legado do tema **Obsidiana Dourada** preservado na migração.
- **Árvore das Histórias & Legados Divinos `[IMPLEMENTADO]`:** sistemas preservados em `DarklightProgressDivineLegacy.cs` e `DarklightCampaignDivineLegacy.cs`.
- **12 Referências Secretas / Multiverso (`DarklightMultiverse.cs`) `[IMPLEMENTADO]`:** distribuídas pelos 10 capítulos com bitmask persistente (`multiverseRead`, `multiverseDefeated`) e 3 visitantes desafiáveis (*MossDetonator*, *NeonRevenant*, *AshRonin*). Inclui *O Último Peregrino* (Cap. 6), *Santuário da Raposa* (Cap. 5), *Clínica da Última Noite* (Cap. 2), *A Agência Vazia* (Cap. 10), etc. *(Revisão textual para tom mais natural segue como melhoria opcional de polimento.)*
- **Finais `[IMPLEMENTADO]`:** condicionados às escolhas da jornada e à postura final diante de **Lucius** (*Ouvir meu irmão* vs *Cobrar a dívida de sangue*), com registro persistente em `Progress.ending`, `Progress.luciusFate` e desbloqueio de `LegacyTitleUnlocked` / *Revisitar Vespera*.

---

## 6. Direção Artística, HUD e Pipeline Técnico

- **Mundo:** `RenderTexture` em `640×360` + `Pixel Perfect Camera` / `WorldPresentation0662` + `Gothic Eclipse HD 2.0` + `294` normal maps BC5 (meta `1080p / 120 FPS` na RTX 3050 6 GB).
- **Winter Evolution 2.0 `[VALIDADO 0.6.6.4-pre]`:** colisão aberta em áreas planas de neve, colisores apenas na base/tronco, 5 pinheiros reposicionados fora das estradas com `flipX` e sombras de contato em azul-ardósia, sombra projetada do Fabius compactada (`away.y * .36f`), 3 camadas de neve + 18 rajadas rasantes + 8 pegadas direcionais L/R.
- **HUD Evolution 4.0 `[VALIDADO 0.6.6.4-pre]`:** `Canvas` em `ScreenSpaceOverlay`, assets lossless em `Resources/Darklight/HUD4/` (`DarklightHUD4Bank.cs`), barras em ponta de seta (`Image.Type.Filled`), coroa de rubi, 3 gemas de vestígio dinâmicas, vórtice carmesim, chip `CHAMAR LADY` e tipografia **`PixelifySans.ttf` com oversampling `3×`** (`FilterMode.Bilinear`, `localScale / 3`).
- **Pendências de polimento `[PLANEJADO]`:**
  - *P1:* Winter PixelFX 3.0 — sprite sheet autoral de pegadas em 8 direções + respiração condensada.
  - *P2:* Global Typography Evolution — estender oversampling `3×` aos menus secundários (Principal, Pausa, Opções, Diálogos, Conquistas, Carregamento).
  - *P3:* APK Android **`versionCode 110`** (último efetivo: **`109`**).

---

## 7. Pipeline Cinematográfico (Higgsfield / Kling + Unity)

Detalhes completos, prompts em inglês e legendas por segundo em [ROTEIRO_CINEMATOGRAFICAS_HIGGSFIELD_0664.md](ROTEIRO_CINEMATOGRAFICAS_HIGGSFIELD_0664.md).

- **Já produzidas `[PRODUZIDA]`:**
  1. *Despertar do Ultimate Loki* (`10s`, Higgsfield)
  2. *The Severance of Fate* (`20s`, Higgsfield — *Ultimate Loki × Lucius Arconte*)
- **5 Cinematográficas Principais `[PLANEJADO]` (≤ 30s, sem dublagem, legendas via Unity):**
  1. *O Silêncio do Vale* (`26s`, Prólogo de Inverno)
  2. *O Juramento sob a Chuva* (`28s`, flashback dos irmãos — Cap. 2/6)
  3. *O Sangue da Catedral* (`28s`, revelação da mãe de Fabius — Cap. 3)
  4. *Asas da Ruptura* (`25s`, despertar de *Serafim Carmesim* — Cap. 8/9)
  5. *Três Segundos* (`30s`, prelúdio do duelo final — Cap. 10)
- **3 Sequências In-Engine `[PLANEJADO]`:** *O Guincho que Aquece*, *A Última Carga* e *O Portão do Mosteiro* (reaproveitando câmera e assets do prólogo).

---

## 8. Ferramenta Experimental — Tripo AI `[EXPERIMENTAL / PROPOSTA]`

O **Tripo AI** é registrado exclusivamente como ferramenta experimental de apoio de pré-produção (**não integrado ao runtime nem à build `0.6.6.4-pre`**):
- Geração rápida de modelos 3D para **referência anatômica e de iluminação**.
- Renderização auxiliar de poses/silhuetas em **8 direções** para orientar retrabalho manual em pixel art (ex.: *O Último Alicerce*, novos inimigos ou chefes).
- Eventual prototipagem 2.5D futura, sujeita a testes explícitos de desempenho, licenciamento e aprovação artística antes de qualquer inclusão no projeto.

---

## 9. Critérios de Qualidade, Builds e Documentação Relacionada

- **Meta de desempenho:** `1080p` / `120 FPS` na RTX 3050 6 GB (`worldRT = 640×360`, pooling de partículas, zero alocação desnecessária por frame).
- **Estabilidade e saves:** gravação atômica (`.tmp` + `.bak`), migração idempotente *Requiem → Severance*, prólogo isolado em `winter-discoveries-v1.json`.
- **Build Windows estável atual:** `../build-0.6.6.4-pre/Windows/DarklightSeverance.exe` (`3.068.722.012` bytes, `errors=0`, `294` normal maps BC5).
- **Build anterior preservada:** `../build-0.6.6.3-pre/Windows/DarklightSeverance.exe`.
- **Android atual:** `versionCode 109` (`0.6.6.1-pre`) • próximo alvo: **`110`**.
- **Documentos vinculados:** [ROTEIRO_CINEMATOGRAFICAS_HIGGSFIELD_0664.md](ROTEIRO_CINEMATOGRAFICAS_HIGGSFIELD_0664.md) • [HANDOFF_0664_ANTIGRAVITY_TO_CODEX.md](HANDOFF_0664_ANTIGRAVITY_TO_CODEX.md) • [Checkpoint.md](Checkpoint.md) • [Regioes.md](Regioes.md) • [Conquistas.md](Conquistas.md) • [Roadmap-Severance.md](Roadmap-Severance.md).

## Revisão 0.6.6.5-pre · Cinematic Evolution 1.0

Esta revisão atualiza o inventário de cenas da 0.6.6.4. Os oito mestres aprovados têm áudio AAC e imagem H.264, totalizando 103.161.753 bytes. CS01–02 usam cópias exatas. CS03–08 usam derivados H.264 Baseline com áudio original e a mesma resolução para corrigir avisos de timestamps do Windows Media Foundation. A contagem inclui somente filmes, sem arquivos da Unity.

| Filme | Duração | Gatilho no jogo |
|---|---:|---|
| CS01 · O Silêncio do Vale | 20,24 s | Entrada opcional no inverno |
| CS02 · O Guincho que Aquece | 10 s | Primeiro registro do guincho a oeste |
| CS03 · A Última Carga | 15,07 s | Primeiro registro do elevador a leste |
| CS04 · Despertar do Serafim Carmesim | 10,54 s | Primeira ativação da forma final de Fabius normal |
| CS05 · As Cinzas de Vespera | 10,71 s | Novo jogo, Rua das Cinzas, antes do diálogo |
| CS06 · Três Segundos | 10,79 s | Antes do diálogo que abre o duelo do capítulo 10 |
| CS07 · Despertar do Ultimate Loki | 10,63 s | Primeira ativação de Deus das Linhas Temporais |
| CS08 · The Severance of Fate | 20,54 s | Fase Arconte de Lucius com a forma das Linhas Temporais ativa |

Os filmes CS02 e CS03 ocupam o lugar das cenas internas planejadas para as duas descobertas. O portão continua no motor. As escolhas finais e a arma do jogador seguem o fluxo da campanha. O registro de exibição fica em cinema-v1, junto ao perfil. Conclusão ou salto gravam o marcador. Uma falha de leitura libera o jogo sem marcar o filme. Os filmes de transformação e a transição Arconte usam apenas o áudio original. A distribuição pública dos mestres depende da confirmação dos direitos comerciais da conta de geração.
