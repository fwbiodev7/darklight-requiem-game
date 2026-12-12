# EVOLUTION 3.0 — diário de execução (Claude Code, 13/12/2026)

> Documento de trabalho. Registra o que foi **executado e verificado**, item por item, na ordem
> aprovada pelo usuário. Não é entrega: a entrega consolidada é escrita ao final.
> Branch de trabalho: `codex/evolution-3-20261213` (base `1beab563` = `origin/main`).
> Worktree: `f/work/consolidate-20261212`. Build funcional preservada: `f/work/build-lady2-20261212`.
> Logs e evidências desta operação: `f/work/evolution-3-20261213/`.

## Índice de status

| # | Item | Estado |
|---|---|---|
| 1 | F7 → P0: travamento de movimento no checkpoint 3 | **não reproduzido**; causa provável eliminada (corpo de inimigo bloqueando o jogador) + teste de rota por capítulo |
| 2 | Métricas confiáveis de performance | pendente (exige build nova) |
| 3 | HUD e legibilidade | em execução (retrato, margem, legenda do estilo) |
| 4 | Fabius 2.0 (formas e skins) | pendente |
| 5 | Combos, cancelamentos, hitboxes, responsividade | auditoria criada; moto retimada |
| 6 | Lady 2.1 e interações com Fabius | pendente |
| 7 | Lucius 3.0 | pendente |
| 8 | IA de inimigos e aliados | pendente |
| 9 | Exploração, progressão e ambientação | pendente |
| 10 | Áudio, VFX, iluminação e performance | iluminação: dois capítulos sem lampião na entrada — corrigido |
| 11 | Provedor gratuito para o Pixel Studio | pendente |
| 12 | Testes completos + build validada | EditMode 604/601/0/3 sem regressão; build em andamento |

## 1. Diferença 606 → 604 testes (resolvida)

Contagem de `[Test]`/`[UnityTest]`: tech-stab 326 + 253 `[TestCase]`, consolidada 324 + 253.
A diferença são **dois testes de `DarklightTemporalTrailTests.cs`** que só existem como alteração
**não commitada** no worktree compartilhado (`DodgeWakeFollowsTravelAndFadesWithoutTintingTheFigure`,
`AttackDoesNotReconnectAnExpiredBladeSample`). **Não houve regressão nem perda.**

## 2. Travamento do checkpoint 3 (P0)

Evidência de origem (`f/work/playtest-0.1-20261211/e2e/receipt.json`): `Movement input stuck at
(-17.05, -16.89) toward (6.96, 10.27)`, fase 2, checkpoint 3, `runtimeErrors: 0`.

**O que foi feito:**

1. Diagnóstico no Editor a partir do ponto exato: o jogador anda normalmente (4,5 m/s,
   `state=Neutral`), `FindPath` devolve 79 pontos, e o único bloqueio local é uma parede 0,51 m ao
   norte. A geometria não é a causa.
2. **Reprodução do capítulo inteiro** com o driver real (`DarklightCampaignEndToEnd`), capítulos 0 e
   1 completos, com rastro de posição/estado/`CombatDelta`/`solid` a cada 0,5 s: **nenhum travamento**
   (capítulo 1 fechado em 234 s contra 228 s da build de 11/12). Resultado: o defeito **não reproduz**
   na árvore atual do Editor — é dependente de estado/timing, não de rota.
3. Causa provável eliminada: **corpo de inimigo bloqueando os pés do jogador**. Os inimigos nasciam
   com colisores sólidos contra o jogador (só as aliadas ignoravam contato), então uma matilha podia
   prensar o jogador contra a parede. Como a navegação já ignora colisores de combatente ao mover
   atores, o colisor sólido só produzia esse efeito. `IgnorePlayerContact` agora é aplicado no
   nascimento de inimigos e de Lucius.
4. Instrumentação permanente: `DarklightEndToEndPlayer.Trace` registra posição, waypoint, estado,
   `CombatDelta`, `Paused`, `Active` e quantos colisores sólidos tocam o jogador — se o E2E da build
   travar de novo, o recibo diz por quê.
5. Regressão criada: `DarklightCheckpointRouteWalkPlayTests` percorre, em **todos os dez capítulos**,
   a rota do segundo selo até a arena final com input virtual, e falha no primeiro travamento.

**Pendência honesta:** a confirmação final do P0 é o E2E standalone (`--requiem-campaign-e2e`) na
próxima build; só então o item será declarado fechado.

## 3. Iluminação — dois capítulos escuros na entrada (defeito real)

`DarklightLightingCoveragePlayTests` mede os dez capítulos: capítulo **2** (Distrito do Vinil) e
capítulo **9** (Véu Profundo) não tinham **nenhum** lampião aceso a menos de 12 m do spawn — o lampião
autorado mais próximo estava a 22,4 m e 17,6 m. O jogador começava o capítulo no escuro.

Correção em dois níveis:

1. `DarklightApprovedMapLifetime.Configure` passa a **criar a luz que a fonte autorada descreve quando
   o prefab da sala não a traz** (a data é a autoridade sobre onde o mapa é iluminado).
2. Uma fonte nova por capítulo: `Lanterna da chegada` (cap. 2, 3,6 m do spawn) e `Cristal da chegada`
   (cap. 9, 3,6 m do spawn). Nenhuma arte nova, nenhum pixel alterado.

## 4. HUD e legibilidade (F1)

| Defeito comprovado | Correção |
|---|---|
| Retrato do HUD mostrava um rosto de design antigo, diferente do personagem em cena | `FabiusPortraitSprite()`: usa a arte da skin equipada (o mesmo preview do seletor de skins); o diálogo passou a usar a mesma fonte |
| Coluna esquerda a 7 px (e emblema a 5 px) da borda | coluna deslocada para ≥ 9 px |
| Legenda "CONTINUE?" do painel de estilo lia como botão de confirmação | passa a dizer "MANTENHA O COMBO" (o painel não recebe input) |

Testes: `DarklightHudLegibilityPlayTests` (margem de 8 px em todo elemento desenhado, texto dentro da
própria caixa, retrato igual ao corpo equipado).

## 5. Responsividade medida (A1/A3/A4)

`DarklightCombatResponsivenessPlayTests` mede, com o `CombatModel` real: quadros até o primeiro quadro
ativo, janela de encadeamento de cada golpe leve e existência de janela de cancelamento. Achado real:
**CAVALEIRO DO ABISMO levava 16 quadros (267 ms) até o primeiro quadro ativo** — o único fora do
orçamento de 8 quadros. `Serra de Entrada` 0,25 → 0,14 s e `Dentes Cruzados` 0,30 → 0,18 s, mantendo
peso e identidade da moto nos golpes seguintes.

## 6. Build da operação — produzida e validada (12/12/2026, 00:17)

| Item | Valor |
|---|---|
| Executável | `f\work\build-evolution-20261213\Windows\DarklightRequiem.exe` |
| Receipt | `"result": "Succeeded"`, 0 erros, 7 avisos |
| Tamanho | 2.705.426.951 bytes (2,52 GB) |
| Tempo | 1.831 s (~30,5 min), LZ4HC, `-nographics` só no build |
| Disco | mínimo transitório 8,7 GB; 23,2 GB livres ao encerrar |

**Checagem de integração no executável, com GPU** (`--darklight-integration-check`, recibo em
`f\work\evolution-3-20261213\standalone\integration\`):

```json
"region": "Rua das Cinzas", "singleMoon": true, "lantern": true, "portal": true,
"ladyMuzzleAndHit": true, "contactExpires": true, "lightCount": 46, "enabledPoints": 2,
"samples": 60, "timingSamples": 60,
"averageFrameMs": 5.93, "p95FrameMs": 11.11,
"averageCpuFrameMs": 6.31, "averageGpuFrameMs": 0.44
```

**Métrica de performance agora confiável:** `timingSamples: 60` (antes 0) — o
`enableFrameTimingStats` funciona na build. CPU 6,31 ms / GPU 0,44 ms médios; a GPU fica ociosa
porque a cena é 2D com poucas luzes. Ressalva honesta: a medição roda com a janela sem foco, então
o p95 (11,1 ms) é o número a acompanhar, não a média.

O `runtime.json` (segunda metade da checagem, com formas de Fabius, Lucius e barra de chefe) **não foi
gravado**: a execução foi interrompida antes dessa etapa. Rodar de novo amanhã.

## 7. Estado ao encerrar (12/12/2026)

- **Commits locais nesta branch** (sem push, conforme a diretriz até a próxima aprovação de entrega):
  `0798443f` (corpos de inimigo não bloqueiam o jogador, rastro do E2E, teste de rota por capítulo) e
  `7d24faf4` (retrato coerente, margens do HUD, legenda do estilo, entradas iluminadas dos capítulos 2
  e 9, moto responsiva, testes de HUD/iluminação/responsividade).
- **EditMode completo na árvore atual: 604 / 601 aprovados / 0 falhas / 3 ignorados.**
- **PlayMode novo (9 testes): todos aprovados** — rota dos dez capítulos, corpo de inimigo, margem de
  8 px, texto dentro da caixa, retrato da skin, primeiro quadro ativo, encadeamento, hitbox, luz dos
  dez capítulos.
- **Pendências para amanhã, em ordem:**
  1. Rodar o E2E standalone completo na build (é a confirmação final do P0):
     `DarklightRequiem.exe --darklight-isolated-session <dir-novo> --requiem-campaign-e2e <dir-novo> --requiem-e2e-timeout-seconds 7200`
     (sem `-nographics`; pasta de saída sempre nova; as capturas por fase saem no mesmo diretório).
  2. Concluir a checagem de integração (gravar `runtime.json` de novo).
  3. Suíte PlayMode completa (as classes novas rodam pelo `DarklightEvolutionBatch`).
  4. Seguir o plano nos itens 4–9 (Fabius, Lady, Lucius, IA, mapas).
- **Não iniciado hoje:** itens 4 (Fabius 2.0), 6 (Lady 2.1), 7 (Lucius 3.0), 8 (IA de inimigos e
  aliados), 9 (exploração/progressão), 11 (provedor gratuito do Pixel Studio).

## Retomada da integração artística

O [handoff de integração de arte](HANDOFF-ART-INTEGRATION-20261212.md) registra cobertura das folhas, commits, validação e estado da build.
