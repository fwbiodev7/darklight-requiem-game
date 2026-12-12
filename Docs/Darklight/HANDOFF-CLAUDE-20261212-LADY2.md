# HANDOFF — Lady 2.0, validadores e iluminação (Claude Code, 12/12/2026)

> **Estado final:** consolidado e publicado na `main` (`6d62b753`). Resumo da entrega, commits e
> limitações em [`ENTREGA-20261212-CONSOLIDACAO.md`](ENTREGA-20261212-CONSOLIDACAO.md). Próxima
> etapa planejada em [`PLANO-EVOLUCAO-POS-LADY2.md`](PLANO-EVOLUCAO-POS-LADY2.md).

**De:** Claude Code (retomada autônoma)
**Workspace:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201`
**Branch:** `antigravity/tech-stabilization-20261201`
**Unity:** 6000.6.0f1, GPU RTX 3050 6 GB, uma instância por vez
**Base:** handoff `HANDOFF-CODEX-GPT63-20261211.md` (seções 8.3–8.5)

> Só está escrito aqui o que foi **executado e verificado** nesta sessão. O que não rodou está marcado.

---

## 1. Resultado dos testes

| Suíte | Total | Aprovados | Falhas | Ignorados |
|---|---|---|---|---|
| **EditMode completo** | 606 | **603** | **0** | 3 |
| PlayMode — flecha da Lady | 7 | **7** | 0 | 0 |
| PlayMode — iluminação da Rua das Cinzas | 5 | **5** | 0 | 0 |
| PlayMode — colisão/trigger nos 10 mapas | 3 | **3** | 0 | 0 |
| PlayMode — rota da campanha (regressão) | 2 | **2** | 0 | 0 |

Linha de base da sessão anterior: 558 EditMode / 555 aprovados. **+48 testes EditMode, zero regressões.**
Os 3 ignorados são os mesmos de antes (`DarklightDetailedCombatTests`, arte candidata aguardando revisão
de quadro inteiro).

Comandos usados (sempre **sem** `-nographics`):

```powershell
Unity.exe -batchmode -projectPath <worktree> -runTests -testPlatform EditMode -testResults <xml> -logFile <log>
Unity.exe -batchmode -projectPath <worktree> -runTests -testPlatform PlayMode -testFilter Darklight.Tests.<Classe> -testResults <xml> -logFile <log>
```

> `-testFilter` só aceita **uma** classe neste projeto; lista separada por vírgula executou 0 testes
> (silenciosamente, com `result=Passed`). Sempre conferir `total` no XML antes de afirmar sucesso.

---

## 2. Lady 2.0 — concluído

### 2.1 Esquiva com verificação de colisão

| Arquivo | Papel |
|---|---|
| `Runtime/Campaign/DarklightLadyDodge.cs` | Decisão pura do passo lateral; a parede chega como delegate |
| `Runtime/Campaign/DarklightEnemy.cs` | `DarklightProjectile.TryGetIncoming(ponto, raio, antecipação, out origem, out direção)` |
| `Runtime/Campaign/DarklightLadyRangedBrain.cs` | novo estado `Dodge`, campo `dodgeStep`; esquiva vence tiro, perde para atordoamento |
| `Runtime/Campaign/DarklightCampaignAlly.cs` | estado `AllyState.Dodge`, passo a 6 m/s, locomotiva suave |

Regra: ela desvia para o lado do trajeto que **já ocupa** (cruzar a flecha lê como tropeço), inverte
uma vez se aquele lado for parede e **não inventa passo** se os dois lados estiverem bloqueados.
6 testes EditMode cobrem lado preferido, inversão, recusa e comprimento do passo.

### 2.2 Telegrafia do arco

No quadro de preparação (`startup` 0,32 s) ela desenha no chão o marcador de trajetória
(`DarklightAttackWarning`, estilo `Projectile`), com progresso crescendo até o disparo. O marcador é
filho da aliada, some em qualquer outro estado e é destruído junto com ela. Sem arte nova: usa o
marcador geométrico que os inimigos já usam — não é quadro de personagem duplicado.

### 2.3 Infraestrutura da skin Sylvie

| Peça | Estado |
|---|---|
| `DarklightLadySkins` (Root/Prefix/MasterPath/DisplayName/Ready/Missing/ReadPreference/Persist) | pronto |
| `DarklightLadyPresentation(renderer, posição, skin)` com cache por skin | pronto |
| **Fallback quadro a quadro** para a Lady aprovada quando a folha da skin não tem o quadro | pronto e testado (80 quadros) |
| Preferência `Darklight.LadySkin` persistida e **recusada** enquanto a arte não existir | pronto |
| `DarklightCampaign.LadySkin` + `TryEquipLadySkin(int)` com troca ao vivo (reconstrói a aliada) | pronto |
| `CallLady` passa o skin e usa a folha mestre da skin quando pronta | pronto |
| `DarklightCastActionFrames` carrega as três folhas de ação de qualquer personagem | pronto |
| Validador lista os sprites que faltam (`/Validar/Pendencias das skins da Lady`) | pronto |
| Botão no painel de skins | **não feito de propósito**: o painel tem layout fixo e a skin ainda não tem arte; a linha entraria como “BLOQUEADA”. Fazer junto com a arte. |

**Arte:** zero sprites da Sylvie produzidos nesta sessão. `DarklightLadySkins.Missing(Sylvie)` conta
exatamente o que falta e nenhuma skin incompleta pode ser selecionada.

---

## 3. Iluminação da “Rua das Cinzas” — diagnóstico fechado

**Não era defeito de iluminação. Era defeito da medição.**

A checagem standalone lia `remaster.GetComponentsInChildren<Light2D>()`, ou seja **apenas as 10 luzes
do próprio remaster** (lua, auras, contatos, projéteis). Os 35 lampiões do mapa aprovado vivem em
`MapaIlustradoAprovado/LuzesModulares`, fora desse escopo. Daí `enabledPoints: 0` e `lantern: false`
com a rua visivelmente acesa, e `portal: false` porque **o portal só existe depois de limpar a fase**.

Correções (todas verificadas):

1. A checagem mede **todas** as `Light2D` da cena e considera lampião qualquer fonte nomeada em
   `map.Art.lights` (flame/lantern/torch/candle/forge) **acesa a até 12 m do jogador** — “a rua onde
   Fabius está é iluminada”, não “existe um objeto de luz”.
2. `portal` passa a significar “nenhum portal esperado agora, ou o portal presente está aceso”.
3. A checagem espera até 2 s o orçamento de luzes acompanhar a câmera antes de julgar.

Prova em PlayMode (`DarklightStreetLightingPlayTests`, 5/5): ≥30 fontes pontuais instanciadas,
**exatamente 1** luz ambiente acesa, ≥1 lampião aceso a ≤12 m do jogador, orçamento limitado
(nem tudo aceso ao mesmo tempo) e a seleção muda quando o jogador troca de checkpoint.

---

## 4. Validador de arte e auditoria de formas (item “ferramentas internas do Unity”)

| Ferramenta | O que faz |
|---|---|
| `Runtime/Campaign/DarklightCastArtContract.cs` | Contrato do elenco como dado: raiz, prefixo, ação, direções, quadros; devolve **todos** os ausentes, pivôs no chão, filtro `Point` e nomes duplicados de uma vez |
| `Editor/DarklightArtContractValidator.cs` | Menu `Darklight/Validar/…`: elenco, pendências da Sylvie, relatório completo e formas/armas de Fabius |
| `Runtime/Character/DarklightFormAudit.cs` | Mede por forma × arma: direções resolvidas, altura da figura, quantos quadros têm pivô de chão |
| Testes | `DarklightMapCollisionDataTests` (30 casos), `DarklightFormWireTests` (3), `DarklightLadySkinTests` (5), `DarklightLadyDodgeTests` (6) |

A auditoria de formas encontrou um erro **meu**, não do jogo: índices de arma são
**0 = Katana, 2 = Punhos/Grevas, 3 = Moto** (índice 1 não existe) e **a forma Normal não é servida pelo
banco de formas** — ela vem de `DarklightCharacterView`. Corrigido; a auditoria agora cobre só
Ruptura/Eclipse e reporta lacunas em vez de acusá-las.

---

## 5. Colisão e trigger em todos os mapas (pedido do usuário)
### EditMode — dados (30 casos, todos aprovados)
Por capítulo 0–9: anéis de caminhada são polígonos válidos e finitos, obstáculos fechados, spawn,
aliado, relíquia, portal, checkpoints e arenas dentro dos limites, arena contém o próprio centro, e o
spawn não precisa ser deslocado mais de uma célula.

### PlayMode — física real (3 testes, todos aprovados)
Para cada um dos 10 capítulos, com o mapa carregado de verdade:

1. **Geometria sólida existe** (`CompositeCollider2D` presente), o **spawn não está dentro de
   geometria** e a arena 3 tem piso livre.
2. **Todo ponto de progressão é alcançável a partir do spawn**: checkpoints, 4 arenas, relíquia e
   âncora do aliado — por linha direta ou por `DarklightNavigation.FindPath`.
3. **Nenhum gatilho cobre spawn, aliança, relíquia, portal, checkpoints ou arena**.

Achado relevante: **o jogo não usa colliders de gatilho em gameplay**. Interação é distância +
linha de visada (`TryInteract` → `DarklightNavigation.Clear`), e não existe `isTrigger = true` no
`Runtime`. O contrato de trigger que importa é o dos projéteis: **gatilho não bloqueia flecha** —
provado em PlayMode (`TriggersNeverStopAnArrow`).

---

## 6. Build e validação no executável — FEITO

| Métrica | Valor verificado |
|---|---|
| `build-result.json` | `"result": "Succeeded"`, `errors: 0`, `warnings: 6` |
| Bytes | **2.708.783.799** (2,58 GB) |
| Tempo | **1.528 s** (~25,5 min), LZ4HC, `-nographics` só no build |
| Pasta | `f\work\build-lady2-20261212\Windows\DarklightRequiem.exe` |

Checagem de integração rodada **com GPU** no executável (`--darklight-integration-check`, sessão
isolada), recibo em `f\work\validate-lady2-20261212\integration3\`:

```json
"region": "Rua das Cinzas", "mapLoaded": true, "lightCount": 46, "enabledPoints": 2,
"singleMoon": true, "lantern": true, "portal": true,
"ladyMuzzleAndHit": true, "contactExpires": true,
"averageFrameMs": 5.74, "p95FrameMs": 5.56
```

**É a prova de que a iluminação está correta fora do Editor**: 46 luzes na cena, as duas lâmpadas da
entrada acesas perto do spawn, um único ambiente, portal considerado. `runtime.json` → `passed: true`,
com arena gótica, minimapa, barra final de chefe, spawn livre, movimento aceito, Arconte abaixo de
60% e as quatro identidades renderizando com altura coerente (2,21 / 2,46 / 2,59 / 2,38 u).

Duas correções pequenas ficaram **depois** desta build (portanto valem para a próxima):
`PlayerSettings.enableFrameTimingStats = true` no build (é o que zera `timingSamples`/CPU/GPU ms) e
`Directory.CreateDirectory(output)` no início de `CheckLighting` — sem isso a flag standalone morria
com `DirectoryNotFoundException` quando a pasta de saída não existia. O árvore continua verde:
606 EditMode / 603 aprovados / 0 falhas após as duas mudanças.

### Cuidado operacional aprendido

Passar `--darklight-integration-check <pasta que não existe>` derruba a checagem com exit 1 e **sem**
`runtime.json`; o mesmo vale para `-logFile` em pasta inexistente. Criar as pastas antes.

---

## 7. Pixel Studio (item 7)

Instalado e validado com o provedor simulado. Relatório completo em
`f\work\pixel-studio-20261212\RELATORIO-PIXEL-STUDIO-20261212.md`.

- MIT, revisão `cd5a9ca4`, Node 24.21, Python 3.14.8 + Pillow 13, SQLite schema v6.
- Fluxo real exercitado: projeto → asset → plano → job → **2 revisões candidatas** 32×32 RGBA,
  job `succeeded`, idempotência devolvendo o mesmo job. Zero chave, zero custo.
- Duas correções de portabilidade Windows aplicadas **só no clone local** (spawn com `shell` e
  `PIXEL_STUDIO_PYTHON` apontando para `.venv\Scripts\python.exe`).
- **Provedor gratuito real: não executado.** Os caminhos viáveis (token HF gratuito, ComfyUI local)
  exigem credencial do usuário ou instalação pesada. OpenRouter é pago por imagem e Codex CLI
  consome o plano ChatGPT — ambos fora pelas regras.

## 8. Sprite Forge com 6 GB (item 8) — resposta definitiva

Lido na fonte primária (`kitepon/sprite-forge-mcp`, README):

> “A **CUDA GPU running ComfyUI 0.34+** reachable over HTTP (**RTX 5090 class**; the JoyAI int8 edit
> model and Anima co-load)” … “GPU box — **RTX-class, ~30 GB VRAM**”

O conjunto obrigatório (Anima Base/Turbo + Anima-Control-Pose + JoyAI-Image-Edit-Plus + qwen3vl_8b +
ToonOut + SAM 3.1) não tem versão “leve”. **Não existe configuração de 6 GB.** Alternativa viável nos
6 GB continua sendo ComfyUI + SD1.5 (512×512) ou Z-Image Turbo, com o Pixel Studio fazendo a
recuperação de grade/exportação por cima. Benchmarks artísticos seguem bloqueados por falta de
provedor real.

---

## 9. Arquivos tocados nesta sessão

**Novos:** `DarklightLadyDodge.cs`, `DarklightLadySkins.cs`, `DarklightCastArtContract.cs`,
`DarklightFormAudit.cs`, `Editor/DarklightArtContractValidator.cs`,
`Tests/EditMode/DarklightLadyDodgeTests.cs`, `Tests/EditMode/DarklightLadySkinTests.cs`,
`Tests/EditMode/DarklightFormWireTests.cs`, `Tests/EditMode/DarklightMapCollisionDataTests.cs`,
`Tests/PlayMode/DarklightLadyArrowPlayTests.cs`, `Tests/PlayMode/DarklightStreetLightingPlayTests.cs`,
`Tests/PlayMode/DarklightMapCollisionPlayTests.cs`.

**Alterados:** `DarklightCampaignAlly.cs`, `DarklightLadyPresentation.cs`,
`DarklightLadyRangedBrain.cs`, `DarklightCampaignSkins.cs`, `DarklightCampaignAllies.cs`,
`DarklightCastActionFrames.cs`, `DarklightEnemy.cs`, `DarklightIntegrationFixesCheck.cs`,
`Editor/DarklightLuciusTestBuild.cs` (FrameTimingStats no build), `Tests/EditMode/DarklightLadyRangedBrainTests.cs`.

**Git:** nada commitado, nada enviado. 965 arquivos com alteração pré-existente preservados.

---

## 10. Pendências reais

1. **Arte da Sylvie** — 121 sprites (1 mestre + 80 suporte + 40 queda). Sem isso a skin fica
   bloqueada; a infraestrutura já a recebe.
2. **Botão de skin da Lady no painel** — depois da arte, com o layout conferido.
3. **Provedor gratuito real** — depende de token HF ou ComfyUI local.
4. **Rebuild** para levar ao executável as duas correções pós-build (`enableFrameTimingStats` e
   `CreateDirectory` na checagem). A build atual já está validada e funcional; essas duas mudanças só
   melhoram a medição e a robustez da flag.
5. **E2E da campanha** — segue falhando por travamento de movimento no checkpoint 3 (defeito
   anterior a esta sessão, não reproduzido nem alterado aqui).
6. Reconciliar os checkpoints de Git com a `main` — segue exigindo autorização do usuário.
