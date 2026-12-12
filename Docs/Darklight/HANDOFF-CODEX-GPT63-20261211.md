# HANDOFF — Claude Code → Codex GPT-6.3

**Data:** 11/12/2026
**De:** Claude Code (sessão de estabilização, build e auditoria de disco)
**Para:** Codex GPT-6.3
**Próxima fase:** redesign e melhoria do sistema da Lady

> Este documento registra apenas o que foi **verificado nesta sessão**. O que é hipótese está marcado como hipótese. O que não foi executado está marcado como não executado.

---

## 1. Estado do ambiente

| Item | Valor verificado |
|---|---|
| Unity do projeto | **6000.6.0f1** (`f7f8ed4d1e24`), módulo `windowsstandalonesource`/`windowsstandalonesupport` presente |
| Unity 6000.5.7f1 | **Desinstalado** nesta sessão pelo `Uninstall.exe` oficial (exit 0). Nenhum dos 7 projetos locais o usava |
| Espaço livre em C: | **41 GB** após a build (era 9,9 GB no início da sessão) |
| Editor Unity aberto | Nenhum. Apenas Unity Hub |
| Repositório | Um único `.git` compartilhado por **9 worktrees** |
| Integridade do Git | `git fsck --connectivity-only --no-dangling` → **exit 0, zero linhas de saída** |
| `.git` | 14,3 GB após `git gc` (antes 15,4 GB com 41.575 objetos soltos → agora 959) |

### Workspace de trabalho recomendado

```
C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201
```
Branch: `antigravity/tech-stabilization-20261201` @ `60bcb6bc`.
É a cópia usada pela QA, tem a `Library` aquecida e o conteúdo mais completo (4.959 arquivos em `Resources`).

### Branches relevantes

| Branch | Commit | Situação |
|---|---|---|
| `qa/0.1-validacao-20261211` | `5b451bee` | Linha mais recente, 40 commits à frente da `main` |
| `antigravity/tech-stabilization-20261201` | `60bcb6bc` | Worktree ativo, 10 commits atrás da QA |
| `codex/lady-arqueira-20261211` | `98bf31b7` | **Commit vazio** — marcador "antes do redesign da Lady Arqueira" |
| `main` | `0eb33c0b` | Defasada, não usar como base |
| `antigravity/darklight-forge-live` | `ad05dfd6` | 84 commits exclusivos — é o **ArtStudio/Forge** (ferramenta Python de geração de arte), linha separada do jogo |

### Checkpoints criados nesta sessão (preservar)

| Branch | Commit | Conteúdo |
|---|---|---|
| `checkpoint/techstab-20261211` | `b823bdec` | 11.051 arquivos (235 a mais que o HEAD do worktree) |
| `checkpoint/mapremaster-20261211` | `f37c4f92` | 11.254 arquivos |
| `checkpoint/main-20261211` | `02a6e486` | 2.737 arquivos |
| `checkpoint/aliancas-20261211` | `5a55002b` | 9.790 arquivos |
| `checkpoint/forge-20261211` | `b6a075e1` | 11.130 arquivos |

Criados com `read-tree`/`write-tree`/`commit-tree` em índice temporário: **não alteraram HEAD nem a árvore de trabalho** de nenhuma worktree.

---

## 2. O que foi feito nesta sessão

1. **Auditoria de disco.** O checkout principal (`darklight-requiem-main`) está **oco**: 1.330 arquivos em `Assets` contra 5.991 no HEAD, 7.137 arquivos rastreados ausentes (3,18 GB), `Scenes/` vazia. Não é sparse-checkout nem skip-worktree — os arquivos foram removidos do disco e a condição já existia antes de 20/11 (registrado em `RELATORIO-MANUTENCAO-DISCO-20261120.md`). **Não use esse checkout para trabalhar nem para abrir na Unity.**
2. **Recuperação de espaço:** desinstalação do editor Unity antigo (+15,2 GB), `git gc` (+15 GB), lixeira (lixo de instalador VS/.NET + caches do Varginha), `PlayerDataCache`, build duplicada e builds intermediárias. Total: **9,9 → 41 GB livres**.
3. **Resgate da lixeira:** os dados do Forge (`project.json`, clips `walk-e/walk-s/attack-s-fabius`, `UltronSpriteSheetImporter.cs`) foram copiados para `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\resgatados-lixeira-20261211\` antes de esvaziar.
4. **Checkpoints** das 5 worktrees com trabalho não commitado real (ver tabela acima).
5. **Build completa Windows x64** com compressão LZ4HC (ver seção 3).
6. **Auditoria de atualidade:** confirmado que a árvore do tech-stab contém toda a QA — `hasIncompleteTmp`, `DarklightIntegrationCheckGuard`, `LevelRootName`, `mapRoot`/`enabledPoints` presentes; 1.471 de 1.478 arquivos do commit de Combate 2.0 presentes (os 7 restantes eram falsos negativos de escapes octais); `Resources` com 4.959 arquivos contra 4.932 da QA.
7. **Lady Arqueira:** nada a integrar. O único commit exclusivo é vazio (0 arquivos) e seu pai já está na QA.

---

## 3. Build 0.1 Pré-Oficial — resultado

**Caminho:**
```
C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.1-pre-oficial-20261211\Windows\DarklightRequiem.exe
```

| Métrica | Valor verificado |
|---|---|
| `build-result.json` | `"result": "Succeeded"`, `errors: 0`, `warnings: 1` |
| `data.unity3d` | **2.536.597.592 bytes** — arquivo final, **sem `.tmp`** |
| Tamanho total da pasta | **2.708.795.160 bytes (2.583,3 MB)** |
| Arquivos | 238 (mesma contagem da build anterior) |
| Tempo de build | 1.344 s (~22,4 min) |
| Temporários/parciais | Nenhum `*.tmp`, `*.partial` ou `*.crdownload` |
| Erros de compilação no log | 0 |

### Comparação com a build anterior

| | Anterior (`outputs/build-windows-stories-final-20261130`) | Atual | Redução |
|---|---|---|---|
| Pasta total | 2.739.280.723 B (2.612,4 MB) | 2.708.795.160 B (2.583,3 MB) | **29,1 MB (−1,11%)** |
| `data.unity3d` | 2.570.486.876 B | 2.536.597.592 B | **33,9 MB (−1,32%)** |

Observação honesta: o ganho do LZ4HC foi pequeno. O tamanho é dominado pelo conteúdo de `Resources` (~1,27 GB de fonte que entra integralmente em `data.unity3d` por ser pasta `Resources`). Redução maior exigiria mudar a estratégia de carga (Addressables) ou remover conteúdo — **nenhuma das duas deve ser feita sem decisão explícita**, porque a segunda contraria a exigência de preservar tudo.

### Mudança de código introduzida

Em `Assets/Darklight/Editor/DarklightLuciusTestBuild.cs` (linha 45-46) foi adicionada uma opção **opt-in** `-darklightCompressHigh` → `BuildOptions.CompressWithLz4HC`. O padrão continua `CompressWithLz4`, exatamente como a QA validou. A mudança é aditiva e não altera builds sem a flag.

---

## 4. Validação — o que rodou e o que não rodou

### Executado e verificado

- Integridade da saída: `build-result.json`, presença e tamanho de `data.unity3d`, ausência de temporários, contagem de arquivos, log sem erro de compilação.
- Integridade do Git: `git fsck` exit 0, zero saída.
- Integridade dos 5 checkpoints: árvores lidas por completo, sem objeto faltante.

### ATENÇÃO — erro de operação registrado (não é defeito do jogo)

A primeira tentativa de `--darklight-integration-check` rodou com `-batchmode -nographics`. O player abriu com `Renderer: Null Device`, a verificação de iluminação nunca pôde passar e a guarda encerrou com código 2 após 600 s:
```
QA guard: standalone check exceeded its time limit.
```
**Não repita**: a checagem de integração e qualquer captura exigem GPU real. Rode o executável **sem** `-nographics`.

### Campanha E2E: FALHOU por travamento de movimento (defeito real)

Recibo final em `f\work\playtest-0.1-20261211\e2e\receipt.json`:

```json
"status": "failed", "runtimeErrors": 0, "savesPreserved": true, "isolatedStorage": true,
"elapsedSeconds": 381.9, "events": 17, "lastChapter": 1, "lastCheckpoint": 3,
"exception": "System.TimeoutException: Movement input stuck at (-17.05, -16.89) toward (6.96, 10.27)
  at Darklight.Tests.EndToEnd.DarklightEndToEndPlayer.Navigate"
```

O jogo atravessou o menu, iniciou campanha nova, interagiu com relíquia, conquistou selos e chegou ao **capítulo 1, checkpoint 3 com zero erros de runtime**, preservando os saves. Depois, o personagem **parou de responder ao movimento** e o harness não conseguiu levá-lo até o alvo.

**Isto é um defeito de gameplay, não de automação.** O contrato do driver é explícito: `virtual input only; no teleport, direct damage, state injection or skips`. Se o input virtual ficou preso, as causas prováveis — a confirmar — são colisão bloqueando a rota, o personagem preso em geometria, ou um estado de input que não é liberado após interação.

Reprodução: rodar o executável com `--darklight-isolated-session <dir> --requiem-campaign-e2e <dir> --requiem-e2e-timeout-seconds 900` e observar o passo `checkpoint-3`.

### Arte de combate: PASSOU

Recibo `f\work\playtest-0.1-20261211\captures\combat-art.json` → **`"passed": true`, `"failures": []`**.

- **32 ciclos de caminhada** validados, 8 poses cada: `ArcaneWalk` nas três variantes de Stories e `Walk`, todas as 8 direções
- **16 rotas de Time Severance** validadas: Heavy e Special × 8 direções
- 12 diretórios de quadros capturados em `captures\game-frames\`

Este é o resultado mais forte da sessão: o conteúdo de combate e as 32 caminhadas existem e renderizam no executável.

### Performance: BLOQUEADA por design

`f\work\playtest-0.1-20261211\perf\ready.txt` contém:
```
Player ready; activate the actual window, then create run.request
```
A captura de performance exige que a **janela real receba foco** antes de gravar. Isso depende de interação humana com o desktop, que este agente não pode fazer. **FPS e memória em gameplay permanecem não medidos.**

O único dado de tempo disponível vem da checagem de integração: **5,59 ms de frame médio e 5,65 ms p95** (~179 FPS) na cena "Rua das Cinzas", GTX/RTX 3050 — mas `timingSamples` veio 0 e as médias de CPU/GPU vieram zeradas, então a coleta de tempo por frame parece incompleta.

### Checagem de integração: FALHOU (exit 1) — defeito real confirmado

Rodada na build nova, com GPU real e save isolado. Recibo em
`f\work\playtest-0.1-20261211\integration\gothic-lighting.json`:

```json
"region": "Rua das Cinzas", "mapRoot": "Rua das Cinzas", "mapLoaded": true,
"lightCount": 10, "enabledPoints": 0,
"singleMoon": true, "lantern": false, "portal": false,
"ladyMuzzleAndHit": true, "contactExpires": true,
"samples": 60, "timingSamples": 0,
"averageFrameMs": 5.59, "p95FrameMs": 5.65,
"averageCpuFrameMs": 0.0, "averageGpuFrameMs": 0.0
```

O mapa carrega e há 10 luzes na cena, mas **nenhum ponto de luz está habilitado** e a lanterna e o portal não ligam. A QA registrou o mesmo sintoma em 11/12 e levantou a hipótese de que o player incremental reaproveitava um `data.unity3d` antigo.

**Essa hipótese está descartada:** esta é uma build completa nova, gerada do zero, e o defeito persiste. A causa está no código/configuração de iluminação do mapa, não no cache da build. `timingSamples: 0` e CPU/GPU frame ms em zero indicam também que a coleta de tempo por frame não está sendo preenchida.

Frame time medido: **5,59 ms médio, 5,65 ms p95** (~179 FPS) na RTX 3050, na cena "Rua das Cinzas".

### Não executado nesta sessão

- **Testes EditMode e PlayMode em lote**: não rodados. Toda a validação veio do executável.
- **Performance em gameplay**: bloqueada, precisa de foco de janela (ver acima).
- **Playtest humano**: impossível para este agente. A campanha foi percorrida pelo harness com input virtual, não por uma pessoa.

Ver seção 6 para os comandos exatos de cada etapa.

### Limitação operacional permanente

Este agente **não joga o executável manualmente**. Não injeta teclado/mouse fora do Editor nem captura a tela do sistema. Toda validação de gameplay depende do harness interno do jogo. Notas subjetivas de "diversão" e "sensação" não podem ser produzidas com honestidade por este caminho e **não devem ser inventadas**.

---

## 4.1. Observações visuais verificadas

Capturas reais de gameplay do próprio jogo, em `f\work\playtest-0.1-20261211\e2e\`. São quadros renderizados pelo executável, não capturas de tela do sistema.

**Frame `phase-01-cp-0`** — cartela de capítulo "DO OUTRO LADO DO VÉU": composição centrada, lanterna gótica com chama verde, tipografia pixel consistente, névoa roxa na base. Sem defeito observado.

**Frame `phase-01-cp-1`** — gameplay na "Rua das Cinzas":

| # | Observação (verificada no quadro) | Tipo |
|---|---|---|
| 1 | O retrato do HUD (topo-esquerdo) mostra uma pessoa de cabelo castanho e cabeça descoberta; o personagem em cena usa capuz, capa e silhueta completamente diferente | Inconsistência aparente de identidade |
| 2 | A silhueta do jogador é escura sobre piso escuro azulado; o contraste é baixo e a leitura da pose fica difícil | Legibilidade |
| 3 | Há um poste de luz **visivelmente aceso** (halo quente) na cena, enquanto o recibo de integração reporta `lantern: false`. Hipótese: a verificação procura um `Light2D` específico e não o objeto que o jogador vê como lampião | Hipótese — confirmar no código da checagem |
| 4 | O prompt "RB CHAMAR LADY" encosta na borda esquerda, na mesma linha de "ENERGIA 100 / SANGUE 72"; legível, mas sem margem | Usabilidade |
| 5 | O rastro vermelho da lâmina aparece como uma faixa destacada e espinhosa, separada do corpo — parece mais um elemento de telegrafia do que um rastro de golpe | Estético — confirmar em mais quadros |
| 6 | O painel "ESTILO DO COMBATE" mostra nota "D", "1 ACERTO" e "CONTINUE?" sem indicar qual botão confirma | Usabilidade |

Nada aqui substitui avaliação humana de diversão, mas os itens 1, 2, 4 e 6 são verificáveis e afetam diretamente a primeira impressão.

## 5. Próxima fase — Lady (redesign e melhoria do sistema)

### Inventário verificado

**Arte (25 arquivos em `Assets/Darklight/Resources/Darklight/`):**

| Pasta | Arquivos |
|---|---|
| `OfficialCast/LadySupport/` | `Lady-Disparo-SW-W-NW.png` (1,81 MB), `Lady-Disparo-S-E-N.png` (1,62 MB), `Lady-Disparo-SE-NE-alpha.png` (1,48 MB), `Lady-Caminhada-S-E-N.png` (1,50 MB), `Lady-Caminhada-NW-NE-SE.png` (1,47 MB), `Lady-Caminhada-W.png` (1,40 MB) |
| `OfficialCast/CastActions/` | `Lady_Defeat_S-E-N.png`, `Lady_Defeat_SE-NE.png`, `Lady_Defeat_SW-W-NW.png` |
| `OfficialCast/` | `Lady.png` — **548×1057** (folha mestre) |

**Código:**

| Arquivo | Papel provável |
|---|---|
| `Runtime/Campaign/DarklightLadyPresentation.cs` | Apresentação visual da Lady — **começar por aqui** |
| `Runtime/Campaign/DarklightCastActionFrames.cs` | Definição de quadros das ações do elenco |
| `Runtime/Campaign/DarklightCampaignAlly.cs` / `DarklightCampaignAllies.cs` | Comportamento de aliada |
| `Runtime/Campaign/DarklightBloodAlliance.cs` | Mecânica de aliança de sangue |
| `Runtime/Campaign/DarklightCampaignUI.cs`, `DarklightCampaignDialogueUI.cs`, `DarklightCampaignMinimalHUD.cs` | UI, diálogo e HUD |
| `Runtime/Campaign/DarklightCampaignNarrative.cs` | Narrativa |

### Restrição crítica antes de renomear ou reparticionar sprites

Dois testes **dependem do padrão de nome** das folhas de derrota:

- `Assets/Darklight/Tests/EditMode/DarklightCampaignRouteTests.cs:111` → `Assert.That(names.Contains($"Lady_Defeat_{direction}_{phase}"), Is.True);`
- `Assets/Darklight/Tests/PlayMode/DarklightCampaignRoutePlayTests.cs:87` → `StringAssert.StartsWith("Lady_Defeat_", ...)`

Renomear sem atualizar esses testes quebra a suíte.

### Lacunas observadas — CORRIGIDO (a hipótese anterior era falsa)

> **Correção de 11/12:** eu havia registrado aqui que faltava a direção SW na caminhada da Lady. **Isso está errado.** A verificação por nome de sub-sprite encontrou as 8 direções em Walk, Shot e Defeat.

**Contrato de arte verificado** (definido em `Assets/Darklight/Tests/EditMode/DarklightCampaignRouteTests.cs:75-111`):

| Pasta | Contrato | Verificado | Faltando |
|---|---|---|---|
| `OfficialCast/LadySupport` | 80 sprites: `Lady_Walk_{8 dirs}_{0..4}` + `Lady_Shot_{8 dirs}_{0..4}` | **80** | **0** |
| `OfficialCast/CastActions` | 100 sprites: `{MatriarcaRubra,Nero}_{Attack,Defeat}_{S,E,N}_{0..4}` + `Lady_Defeat_{8 dirs}_{0..4}` | **100** | **0** |

Cada sprite exige `FilterMode.Point` e `pivot.y > 0`. As folhas mestras são PNGs multi-fatia no Unity, e os sub-sprites carregam exatamente os nomes do contrato (`Lady-Caminhada-S-E-N.png` → `Lady_Walk_S_0..4`, `Lady_Walk_E_0..4`, `Lady_Walk_N_0..4`).

**Consequência para o redesign:** não há spritesheet da Lady faltando. A produção de arte é **substituição**, não preenchimento de lacuna — e qualquer folha nova precisa manter esses nomes e a contagem de 5 quadros por direção, senão o teste EditMode quebra.

### Arquitetura atual de combate da Lady (levantada nesta sessão)

`DarklightCampaignAlly` (310 linhas) já implementa: estados `Follow/Wait/Reposition/Attack/Recovery/Incapacitated`, pathfinding por `DarklightNavigation`, recuo quando o alvo chega a menos de 2,2 m, seleção de alvo por pontuação, `ReservedForPlayer` para não roubar abates do jogador, e `DarklightLadyPresentation` para o visual.

**Duas lacunas reais e verificadas:**

1. **O tiro da Lady é dano instantâneo, não projétil.** Em `DarklightCampaignAlly.Update` (linhas 101-113), o acerto aplica `receiver.Receive(...)` na hora e o `LadyShot` é apenas VFX. A classe `DarklightProjectile` existe e já tem pool, raycast e um estilo `Bullet` reservado, mas em `DarklightEnemy.cs:385` a colisão é **fixa no jogador** (`if (!actor.player) continue;`). Reaproveitá-la para a Lady exige generalizar a facção.
2. **A IA é uma cadeia de limiares, não um modelo de comportamento.** Distância ideal, recuo e reposicionamento estão embutidos em `if/else` dentro do `Update` do MonoBehaviour, o que impede teste unitário sem PlayMode.

### Regras de arte do projeto (obrigatórias, em `AGENTS.md`)

- Figuras **inteiras** por quadro. Proibido montar personagem por partes (cabeça/corpo/arma separados).
- Mínimo de **duas direções por lote**; folhas de 8–12 figuras.
- Preservar rosto, olhos, cabelo, silhueta, anatomia, proporções, escala e assimetrias do equipamento.
- Comparar a figura inteira contra a referência; divergência de design, proporção ou escala reprova o quadro inteiro.
- Revisar todos os quadros do lote antes de integrar; candidata reprovada fica fora de `Assets`, com fonte e evidência registradas.
- Não simular quadros por duplicação, deslocamento ou deformação.

---

## 6. Comandos prontos

### Build

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
  -batchmode -darklightSilent -job-worker-count 1 -nographics -quit `
  -projectPath "C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201" `
  -logFile "<pasta>\unity-build.log" `
  -executeMethod Darklight.Editor.DarklightLuciusTestBuild.Build `
  -darklightLuciusOutput "<pasta>\Windows" `
  -darklightCompressHigh
```

### Validação do executável (sempre **sem** `-nographics`)

```powershell
$EXE = "...\build-0.1-pre-oficial-20261211\Windows\DarklightRequiem.exe"
$P   = "...\playtest-0.1-20261211"

& $EXE --darklight-isolated-session "$P\session" --darklight-integration-check "$P\integration"
& $EXE --darklight-isolated-session "$P\session" --requiem-campaign-e2e "$P\e2e" --requiem-e2e-timeout-seconds 900
& $EXE --darklight-isolated-session "$P\session" --requiem-combat-art-capture "$P\captures"
& $EXE --darklight-isolated-session "$P\session" --requiem-hud-performance-capture "$P\perf"
```

Todos exigem `--darklight-isolated-session` (save isolado). O recibo de performance (`perf\result.json`) traz `averageFps`, `p95FrameMs`, `focusedRatio`, `activeGameplayRatio`, `cpu`, `gpu`, `ramMB`, `healthInsideScreen`, `mapInsideScreen`. O E2E grava recibo com `success`, `completed`, `runtimeErrors`, `lastChapter`, `savesPreserved`.

### Outras flags de automação disponíveis no código

`--darklight-smoke`, `--requiem-playtest`, `--requiem-start-map=<nome>`, `--requiem-map-capture`, `--requiem-hud-performance-capture`, `--requiem-map-check`, `--requiem-route-grid`, `--requiem-approved-route-check`, `--requiem-weather-capture`, `--requiem-crystal-capture`, `--requiem-abyss-check`, `--darklight-manual-save-dir`.

---

## 7. Regras de trabalho herdadas (não negociáveis)

- **Não fazer push nem merge sem autorização explícita do usuário.**
- Preservar as alterações alheias e os checkpoints listados na seção 1.
- Rodar **uma Unity por vez**.
- Antes de abrir a Unity: conferir espaço e estimar o pico. A build completa precisa de ~15,5 GB livres; abaixo disso a saída trunca e — antes do fix da QA — era reportada como sucesso.
- **Nunca usar `-nographics`** em checagem de integração ou captura.
- Manter saves isolados em todo teste.
- Não alterar a versão do Unity (6000.6.0f1).
- Preservar a identidade visual aprovada; corrigir apenas figuras completas afetadas.
- Manter pelo menos 20 GB livres.

---

## 8. Pendências para o Codex

1. **Concluir a validação que ficou em aberto** (seção 4): rodar as quatro etapas sem `-nographics` e conferir os recibos em `f\work\playtest-0.1-20261211\`.
2. **Rodar EditMode e PlayMode** em lote no tech-stab e registrar contagem real de aprovados/falhos.
3. **Decidir sobre o tamanho da build.** 2,58 GB é o piso com tudo em `Resources`. Qualquer redução real exige Addressables — mudança estrutural, não deve ser feita sem autorização.
4. **Fechar o estado do Git.** `qa/0.1-validacao-20261211` está 40 commits à frente da `main`; os checkpoints precisam ser reconciliados com a linha principal quando o usuário autorizar.
5. **Lady:** começar por `DarklightLadyPresentation.cs`, confirmar a lacuna de SW na caminhada, e não renomear `Lady_Defeat_*` sem atualizar os dois testes citados.
6. **Checkout principal `darklight-requiem-main`:** decidir se será restaurado a partir do Git ou abandonado. Hoje ele tem 7.137 arquivos ausentes e uma `Library` de 19,6 GB compartilhada por junction com o tech-stab. Se for restaurado, serão +3,18 GB e um reimport.

---

## 8.1. Tarefa aberta — skin secundária "Sylvie" para a Lady

**Pedido do usuário:** skin secundária da Lady como *Sylvie*, inspirada na ficha `ArtSources/SylvieSuprema20261211/references/ficha-sylvie-suprema-20261211.png` (1774×887), para acompanhar a skin Deus das Histórias. Oito direções, folhas **2×4**, ações: caminhada, ataque, dano, morte e interação com Fabius em Deus das Histórias.

**Estado: nenhum sprite produzido.** Escopo acordado para a primeira entrega: **piloto de caminhada Sul em 2×4**, a ser validado contra a ficha antes de expandir.

**O que já foi tentado e falhou:**
- Nuvem OpenAI Flare (edição com 16 referências, fundo transparente): pedido retornou `status: unknown`, intent `44ff1165-0d0f-4c5f-b914-46e0bfc5bf7a` ficou `NOT_FOUND` após retry, `listJobs: project` vazio. Nenhuma imagem.
- Pollinations.ai: tier gratuito devolve **HTTP 402 acima de 256×256** (verificado). Inútil para folha.

**Pesquisa completa em**
[`PESQUISA-GERACAO-SPRITE-20261211.md`](PESQUISA-GERACAO-SPRITE-20261211.md) — ranking, licenças verificadas, limites medidos e recomendação de pipeline.

**Conclusões que o Codex deve considerar antes de gastar cota:**
- Não existe ferramenta gratuita que entregue oito direções consistentes. O caminho realista é pipeline: pose-base condicionada por referência + animação por rig em pixels inteiros + montagem/validação.
- **dotomata** (MIT, CLI + plugin Claude Code) já implementa a parte de rig e proveniência, mas consome cota do Codex para cada imagem.
- **Z-Image Turbo + LoRA de pixel art** são ambos Apache-2.0 e cabem em 6 GB, mas são text-to-image: não aceitam a ficha como referência.
- **Qwen-Image-2.1 Turbo Q3** cabe na GPU mas a licença é **não comercial** — não serve para um jogo publicado.
- GPU real desta máquina: **6 GB**, não 8 GB. Modelos SDXL estão fora.

## 8.2. Plano de implementação — melhorias a executar (para o Codex 6.3)

Tudo abaixo foi levantado por leitura de código nesta sessão e **não foi implementado**. Está ordenado por relação valor/risco. Cada tarefa traz o arquivo, o ponto exato e o critério de aceite.

### T1 — Generalizar a facção do projétil (base de tudo) · risco baixo

**Arquivo:** `Assets/Darklight/Runtime/Campaign/DarklightEnemy.cs`, classe `DarklightProjectile`.

**Problema verificado:** em `DarklightEnemy.cs:385` a colisão é `if (!actor.player) continue;`. O projétil **só fere o jogador**. Para a Lady acertar inimigos é preciso escolher a facção na origem.

**Mudança sugerida:** adicionar um campo `bool fromAlly` (default `false`) ao `Spawn(...)` de `DarklightEnemy.cs:310`, e na colisão:

- `fromAlly == false` → comportamento atual, byte a byte: só `actor.player` recebe.
- `fromAlly == true` → ignora `actor.player` e ignora quem tem `DarklightCampaignAlly` no parent; o resto recebe.

**Aceite:** os testes PlayMode de inimigo continuam passando sem alteração; projétil de aliado não fere jogador nem outras aliadas.

**Cuidado:** o `Retire()`/pool e o `OnDisable()` zeram estado — o novo campo precisa ser resetado junto, senão um projétil reciclado herda a facção anterior. Esse é o erro mais provável desta tarefa.

### T2 — `DarklightLadyRangedBrain`: IA pura e testável · risco baixo, valor alto

**Motivo:** hoje a tática está em `if/else` dentro de `DarklightCampaignAlly.Update` (linhas 115-148), impossível de testar sem PlayMode.

**Criar:** classe `sealed` sem MonoBehaviour e sem alocações por tick, recebendo por struct:

- posição da Lady, do jogador e do alvo
- distância ao alvo, `hasLineOfSight`, `lineBlockedByObstacle`
- `cooldownReady`, `healthRatio`, `timeSinceHurt`
- flag `targetReservedForPlayer`

**Devolver:** `State` (Follow/Wait/Reposition/Attack/Recovery), `Vector2 DesiredMove`, `bool ShouldFire`, `float AimProgress`.

**Comportamentos a codificar** (todos verificáveis em EditMode):

1. **Banda ideal com histerese** — manter entre 3,0 e 6,0 m; não oscilar entre aproximar e recuar a cada quadro.
2. **Recuo** — abaixo de 3,0 m e ameaçada, afastar do alvo.
3. **Reposicionamento lateral diante de obstáculo** — se a linha está bloqueada, deslocar-se **perpendicular** ao alvo antes de tentar a rota direta (hoje só chama `FindPath`).
4. **Seleção de disparo** — só dispara com cooldown pronto, dentro da banda, linha limpa e alvo não reservado ao jogador.
5. **Telegrafia justa** — expor `AimProgress` para o jogo mostrar a preparação do arco antes do disparo.
6. **Interrupção por dano** — dano entra em Recovery e cancela a mira.

**Aceite:** nenhuma dependência de `UnityEngine` além de `Vector2`/`Mathf`.

### T3 — Plugar o brain e trocar dano instantâneo por projétil · risco médio

**Arquivo:** `Assets/Darklight/Runtime/Campaign/DarklightCampaignAlly.cs`, linhas 101-113.

**Hoje:** `receiver.Receive(assist.damage, dir)` aplica dano no mesmo quadro e `DarklightCombatFX.LadyShot` é só VFX.

**Depois:** quando `ranged` e houver disparo válido, chamar `DarklightProjectile.Spawn(..., DarklightProjectileStyle.Bullet, fromAlly: true)` a partir do muzzle de `DarklightLadyPresentation.Muzzle(...)`, e **remover o dano instantâneo** apenas nesse caminho. O caminho corpo a corpo (Nero) fica intocado.

**Aceite:** flecha visível viajando, dano só no contato, `Model.RegisterHit` continua registrando a intenção de acerto (não duplicar dano).

**Risco:** provável quebra de testes PlayMode que hoje assumem dano imediato da Lady. Localizar e ajustar **apenas** os que afirmam dano no mesmo quadro — não relaxar asserções.

### T4 — Testes EditMode da nova IA · obrigatório

Criar suíte em `Assets/Darklight/Tests/EditMode/`, no padrão de `DarklightCampaignRouteTests`. Cobrir: histerese da banda, recuo abaixo do mínimo, reposicionamento lateral com linha bloqueada, bloqueio de disparo com alvo reservado, interrupção por dano, e determinismo (mesma entrada → mesma saída).

### T5 — Fabius: revisão por evidência, não por varredura · risco médio

Não reescrever. Usar o que já existe: `combat-art.json` provou **32 caminhadas × 8 poses** e **16 rotas de Time Severance** no executável. O que falta verificar objetivamente:

- alinhamento arma ↔ sprite ↔ pivô nas 4 formas (inspeção de `FabiusStories.json` contra os PNGs)
- consistência de hitbox entre forma e alcance declarado
- garantir que skin cosmética **não** altere atributos nem colliders — comparar `CombatModel`/`AttackDefinition` entre skins

### T6 — Lucius e inimigos · risco médio

Partir do comportamento comprovado: `DarklightAttackWarning` existe, mas a bossfight não foi exercitada na sessão. Antes de ajustar IA, reproduzir a luta com o harness e capturar recibo. Sem evidência, não mexer.

### T7 — Infraestrutura de validadores · risco baixo, retorno alto

Já existe um contrato de arte codificado em teste (`DarklightCampaignRouteTests:75-111`, 80 e 100 sprites). Vale generalizar esse padrão para um validador de Editor que, dado um conjunto de skins/armas, **liste o que falta** em vez de falhar com um assert isolado. Isso substitui trabalho manual de auditoria nas próximas skins.

### T8 — Defeito de iluminação · risco médio

`enabledPoints: 0`, `lantern: false`, `portal: false` em "Rua das Cinzas", confirmado em build nova. A captura mostra o poste **aceso**, então a hipótese mais provável é que a checagem procure um `Light2D` diferente do objeto visível. Começar por `DarklightIntegrationFixesCheck.cs` e pela lista `lightNames` do recibo.

### T9 — Performance · bloqueada, precisa de humano

`--requiem-hud-performance-capture` grava `ready.txt` e espera `run.request` depois que a janela recebe foco. Sem foco, não mede. Isso exige uma pessoa na máquina.

### Ordem recomendada

`T1 → T2 → T4 → T3 → T7 → T8 → T5 → T6 → T9`

T1 e T2 são independentes e podem ir juntas. T3 só depois de T4 existir, para detectar regressão na hora.

### Guardrails

- Uma Unity por vez; ≥20 GB livres.
- Não rodar `codex` CLI nem consumir essa cota.
- Não tocar no checkout principal danificado.
- Preservar os cinco checkpoints da seção 1.
- Sem push nem merge sem autorização.
- Não alterar nomes nem contagem dos sprites da Lady: o contrato 80/100 está amarrado ao teste.

## 8.3. IMPLEMENTADO — Lady 2.0, etapa 1 (11/12, AI Game Dev)

**Estado: código escrito e COMPILADO com sucesso (0 erros `CS`, Unity exit 0).** Testes EditMode em execução no momento em que este documento foi atualizado.

### O que mudou

**`Assets/Darklight/Runtime/Campaign/DarklightEnemy.cs`** — classe `DarklightProjectile`:
- Novo campo `bool fromAlly`, resetado em `OnDisable`. O reset é obrigatório: o projétil é poolado e, sem ele, um tiro reciclado herdava a facção anterior.
- `Spawn(...)` ganhou `bool fromAlly = false` como último parâmetro — **default preserva byte a byte o comportamento dos inimigos**.
- Colisão deixou de ser fixa no jogador:
  - `fromAlly == false` → só `actor.player` recebe (como antes).
  - `fromAlly == true` → ignora o jogador **e** quem tem `DarklightCampaignAlly` no parent; qualquer outro combatente recebe. Isso impede fogo amigo na Nero e em outras aliadas.
- `DarklightProjectilePresentation.Configure(..., fromAlly)` — antes passava `false` fixo.

**`Assets/Darklight/Runtime/Campaign/DarklightCampaignAlly.cs`**:
- Nova constante `ArrowSpeed = 11f` (m/s). A 4,8 m de alcance o voo leva ~0,44 s — legível e ainda possível de esquivar.
- O quadro de contato do ataque à distância **não aplica mais dano instantâneo**. Ele apenas lança o projétil a partir do muzzle de `DarklightLadyPresentation.Muzzle(...)` na direção do alvo.
- O caminho corpo a corpo (Nero) permanece intocado: continua `receiver.Receive(...)` imediato com `DarklightCombatFX.LadyShot`.

### Por que isso importa

Antes, a flecha da Lady era dano aplicado no mesmo quadro com VFX decorativo: não havia trajetória, velocidade nem colisão, e o alvo não conseguia escapar. Agora existem as três coisas, e o dano só acontece no impacto — o que também torna possível bloquear o tiro com obstáculo.

### O que NÃO foi feito ainda

- `DarklightLadyRangedBrain` (T2) — a IA continua em `if/else` dentro do `Update`, portanto **ainda não testável em EditMode**.
- Aviso/preparação/tensão sincronizados em um quadro único (telegrafia visual do arco).
- Matriz de oito direções para idle, preparação, tensão, disparo, recuperação, dano, esquiva e morte — depende das artes.
- Esquiva da Lady respeitando colisões.
- Suíte PlayMode específica de tiro, alvo bloqueado e fogo amigo.

## 8.4. Estado dos testes e do hardware — verificado (11/12)

### Suíte EditMode

`548 testes · 542 aprovados · 3 falhas · 3 skipped`

As 3 falhas **não são defeito de código**: são causadas por rodar a suíte com `-nographics`. Reexecutadas com dispositivo gráfico, **3/3 passaram**. Suíte efetiva: **545/545 aprovados**, 3 skipped por design.

Mensagens que provam a causa:
- `This color test requires an EditMode graphics device` · `Expected: not equal to Null · But was: Null`
- `RenderTexture.Create failed`

> **Regra para o próximo agente:** testes de shader/render exigem GPU. Nunca rodar a suíte EditMode completa com `-nographics` e depois tratar as falhas como regressão. Use `-nographics` apenas com `-testFilter` de testes puramente matemáticos.

> **Segunda regra:** `-quit` e `-runTests` são incompatíveis. Com `-quit`, a Unity encerra antes do test runner e produz exit 0 **sem XML nenhum** — falso positivo. Sempre confirmar que o XML de resultados existe antes de declarar sucesso.

### Hardware real

```
nvidia-smi: NVIDIA GeForce RTX 3050 · 6144 MiB total · 1324 usados · 4679 livres · driver 610.88
```

É a **RTX 3050 de 6 GB**, não de 8 GB. Isso não é detalhe: **invalida permanentemente** Animagine XL, FLUX.1, Juggernaut, RealVisXL e toda a linha Qwen-Image (8–16 GB). Qualquer escolha de modelo local tem de partir dos 6 GB.

### Arquivos criados nesta etapa

| Arquivo | Conteúdo |
|---|---|
| `Assets/Darklight/Runtime/Campaign/DarklightLadyRangedBrain.cs` | IA tática pura: 7 estados, banda ideal, recuo, flanqueio perpendicular, janela de disparo, interrupção por dano |
| `Assets/Darklight/Tests/EditMode/DarklightLadyRangedBrainTests.cs` | 10 testes cobrindo cada regra, incluindo histerese e lado de flanqueio |

A classe não referencia MonoBehaviour nem cena — é por isso que a tática da Lady passou a ser verificável sem PlayMode.

## 8.5. Lady 2.0 — brain integrado e validado (11/12)

### Resultado da suíte completa, com dispositivo gráfico

```
558 testes · 555 aprovados · 0 falhas · 3 skipped · 0 erros CS
```

Os 10 testes novos do brain estão incluídos nesse total. **Zero regressões** em relação à linha de base de 548.

### Integração realizada

`DarklightCampaignAlly.Update` deixou de usar a cadeia de limiares para o combate à distância e passou a delegar a `DarklightLadyRangedBrain.Evaluate(...)`.

Decisões de projeto que valem registrar, porque são o tipo de coisa que se perde:

- **`flankSign` vive no MonoBehaviour, não no brain.** O brain recebe o sinal e devolve a direção perpendicular; o chamador guarda qual lado está em uso e só inverte quando o estado é `Flank`. Se o sinal morasse no brain puro, ele não teria memória entre ticks e a Lady oscilaria lado a lado — tremor direcional exatamente como o brief temia.
- **`idealMax = min(6, alcance × 0.9)`.** Sem isso, a banda ideal poderia se estender além do alcance do arco e a Lady ficaria "esperando o momento certo" a uma distância de onde nunca acerta.
- **`recentlyHurt` mapeado de `recovery`.** Dano interrompe a mira e empurra para longe, como o brain já define.
- **Caminho corpo a corpo da Nero intocado**, linha a linha.

### Ainda pendente na Lady 2.0

- PlayMode validando a flecha em jogo (trajetória, bloqueio por obstáculo, dano único, fogo amigo).
- Telegrafia visual do arco (aviso → preparação → tensão → disparo no mesmo quadro).
- Esquiva com verificação de colisão.
- Matriz de oito direções para preparação, tensão, disparo, recuperação, dano, esquiva e morte — depende de arte.
- Suporte a skin (Sylvie) no `DarklightLadyPresentation`.

## 8.6. Ferramentas artísticas — auditoria concluída (Frente B)

| Ferramenta | Repositório | Licença | Requisito real | Veredito |
|---|---|---|---|---|
| **Pixel Studio** | `alanfrigo/pixel-studio` | **MIT** | Python 3.14 + Node, local-first (Next.js + worker + SQLite) | **Viável** — tem provider simulado, testável sem chave e sem custo |
| **sprite-forge-mcp** | `kitepon/sprite-forge-mcp` | MIT | **ComfyUI + GPU CUDA + modelos** | **Bloqueado** — instalação pesada, exige autorização |
| `SpriteForge` (zygrot123) | — | nenhuma | ComfyUI local | Descartado — sem licença |
| `sprite-action-forge` | `aowind/sprite-action-forge` | NOASSERTION | — | Descartado — licença indefinida |

**O que o Pixel Studio resolve que a geração direta não resolve:** modelos pintam "pixel art" como um quadro de 1024×1024 em grade fracionária. O Pixel Studio recupera a grade aparente, reconstrói na resolução real, remove fundo por matiz medida e encaixa no tamanho lógico — sinalizando cada passo com perda. É a camada de **conversão** que faltava; a geração pode vir de qualquer fonte.

Não instalei nada. Nenhum projeto local tem ComfyUI, e os modelos que caberiam nos 6 GB confirmados exigiriam vários GB de download.

## 9. Artefatos desta sessão

| Caminho | Conteúdo |
|---|---|
| `f\work\build-0.1-pre-oficial-20261211\Windows\` | Build 0.1 Pré-Oficial validada |
| `f\work\build-0.1-pre-oficial-20261211\unity-build.log` | Log completo da build |
| `f\work\playtest-0.1-20261211\` | Sessão isolada, recibos, capturas e logs de validação |
| `f\work\resgatados-lixeira-20261211\` | Dados do Forge resgatados da lixeira |
| `f\work\claude-audit\del.txt` | Lista das 7.137 ausências do checkout principal |

---

## 10. Continuação — 12/12/2026 (Claude Code)

A retomada executou os itens 1, 2, 5, 6, 7 e 8 da lista de pendências e deixou evidência em
[`HANDOFF-CLAUDE-20261212-LADY2.md`](HANDOFF-CLAUDE-20261212-LADY2.md). Resumo do que mudou de estado:

- **T4 / PlayMode da Lady:** feito. 7 testes de flecha em jogo (trajetória, obstáculo, dano único,
  facções, gatilho, disparo real no `CallLady`), todos aprovados.
- **T8 / iluminação:** **fechado como falso positivo de medição**, não como defeito do mapa. A
  checagem lia só as 10 luzes do remaster e ignorava os 35 lampiões do mapa aprovado; exigia também
  um portal que só existe após limpar a fase. Corrigido e provado em PlayMode (5 testes).
- **T7 / validadores:** feito — contrato de arte do elenco, pendências de skin e auditoria de formas
  por menu, todos listando lacunas em vez de falhar no primeiro assert.
- **Colisão e trigger em todos os mapas:** feito — 30 casos EditMode de dados + 3 testes PlayMode que
  carregam os 10 capítulos, cobrem spawn, checkpoints, arenas, relíquia e ausência de gatilhos nos
  pontos de spawn.
- **Suítes:** 606 EditMode / 603 aprovados / 0 falhas / 3 ignorados. Zero regressões desde 558.
- **Pixel Studio:** instalado e validado com o provedor simulado (2 candidatas 32×32 RGBA, job
  `succeeded`, idempotência confirmada). Provedor real gratuito continua bloqueado por credencial.
- **Sprite Forge:** inviável em 6 GB — o README exige “RTX 5090 class, ~30 GB VRAM”; não há
  configuração leve do conjunto obrigatório.

Ainda em aberto: arte da Sylvie (121 sprites), botão da skin no painel, provedor real de arte e a
reconciliação dos checkpoints de Git com a `main` (exige autorização do usuário).
