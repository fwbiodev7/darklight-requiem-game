# ENTREGA — consolidação na main (12/12/2026)

**Repositório:** `fwbiodev7/darklight-requiem-game`
**Push:** `1f378829..6d62b753` → `origin/main` (fast-forward, sem force)
**Plano da próxima etapa:** [`PLANO-EVOLUCAO-POS-LADY2.md`](PLANO-EVOLUCAO-POS-LADY2.md)

---

## 1. Commits publicados

| Commit | Título | Escopo |
|---|---|---|
| `5176466b` | feat(lady): flecha com facção, esquiva verificada e telegrafia do arco | `DarklightEnemy`, `DarklightCampaignAlly`, brain, esquiva, telegrafia e 3 suítes |
| `3b37d4f1` | feat(lady): infraestrutura da skin Sylvie com fallback à arte aprovada | `DarklightLadySkins`, apresentação, campanha, folhas de ação |
| `ea511cbc` | feat(tools): contrato de arte do elenco e auditoria de formas | Contrato, validador de menu, auditoria de formas |
| `a480fbad` | fix(qa): mede a iluminação real do mapa aprovado | Checagem de integração, `LevelRootName`, frame timing |
| `7d281e9b` | test(maps): colisão e progressão nos dez capítulos | 30 casos EditMode + 3 PlayMode |
| `3b5500f5` | fix(tests): restaura o probe ausente e alinha a rota do ritual | `origin/main` não compilava; rota vermelha corrigida |
| `6d62b753` | docs: consolida Lady 2.0, validação da build e ferramentas de arte | Handoffs |

**Total:** 42 arquivos (32 novos, 10 modificados), 3.082 inserções, 50 exclusões.

### O que estava errado na `origin/main` e foi corrigido

1. **Não compilava.** `DarklightStoriesVfxCampaignTests` referencia `DarklightStoriesPlayModeProbe`,
   que existia apenas como arquivo não rastreado no worktree compartilhado. O arquivo entrou no
   repositório.
2. **Teste de rota vermelho por expectativa, não por código.** `DefeatingTheGuardsWithLadyOpensTheFirstPortal`
   esperava que os selos do ritual **não** existissem no checkpoint 3 e que os guardiões surgissem ao
   caminhar até a arena. O código entregue faz o contrário: `FinalRitualReady` já é verdadeiro ao
   carregar o checkpoint, os selos existem e os guardiões surgem quando o terceiro selo fecha. O teste
   foi alinhado ao fluxo real e passou a considerar a destruição diferida da companheira.
   *Comprovado antes de alterar:* a mesma falha ocorre em `origin/main` puro.

---

## 2. Testes

Rodados na árvore consolidada (`origin/main` + estes commits), com GPU real e sem `-nographics`.

| Suíte | Total | Aprovados | Falhas | Ignorados |
|---|---|---|---|---|
| **EditMode completa** | 604 | **601** | **0** | 3 |
| PlayMode — flecha da Lady | 7 | **7** | 0 | 0 |
| PlayMode — iluminação da Rua das Cinzas | 5 | **5** | 0 | 0 |
| PlayMode — colisão/progressão nos 10 capítulos | 3 | **3** | 0 | 0 |
| PlayMode — rota da campanha | 2 | **2** | 0 | 0 |
| **PlayMode focado (total)** | **17** | **17** | **0** | **0** |

Os 3 ignorados são os mesmos de antes: arte de golpe individual aguardando revisão de quadro inteiro.

**O que o teste de flecha prova em jogo:** a flecha existe como corpo em movimento, avança na direção
declarada sem desvio, não causa dano no quadro do disparo, causa **exatamente um** acerto no contato,
é bloqueada por parede real, atravessa gatilho, não fere Fabius nem outra aliada, e o tiro inimigo
continua ferindo o jogador. O disparo é verificado no fluxo real de `CallLady`.

**Não executado:** suíte PlayMode completa (somente as quatro classes acima) e captura de performance
em gameplay (exige foco de janela real).

---

## 3. Lady 2.0

- **Projétil com facção:** `fromAlly` no `Spawn`, resetado em `OnDisable` (senão um tiro reciclado herda
  a facção anterior). Velocidade 11 m/s, alcance 4,8 m, dano 7, recarga 2 s.
- **Esquiva verificada:** `DarklightLadyDodge.TryStep` decide por função pura com o teste de parede
  como delegate; ela desvia para o lado que já ocupa, inverte uma vez e recusa quando os dois lados
  bloqueiam.
- **Telegrafia:** marcador de trajetória no chão durante os 0,32 s de preparação.
- **Skin:** `DarklightLadySkins` + apresentação com cache por skin e **fallback quadro a quadro** para
  a arte aprovada (80 quadros verificados em teste).

---

## 4. Iluminação — diagnóstico e correção

Era **defeito de medição**, não do mapa. A checagem lia `remaster.GetComponentsInChildren<Light2D>()`
— apenas as 10 luzes do próprio remaster — e ignorava os **35 lampiões** do mapa aprovado, que vivem
sob a raiz do nível. Também exigia um portal que só existe após limpar a fase.

Recibo da build validada, com GPU:

```json
{ "region": "Rua das Cinzas", "mapLoaded": true, "lightCount": 46, "enabledPoints": 2,
  "singleMoon": true, "lantern": true, "portal": true,
  "ladyMuzzleAndHit": true, "contactExpires": true,
  "averageFrameMs": 5.74, "p95FrameMs": 5.56 }
```

---

## 5. Build

| Item | Valor |
|---|---|
| Caminho | `f\work\build-lady2-20261212\Windows\DarklightRequiem.exe` |
| Resultado | `Succeeded`, 0 erros, 6 avisos |
| Tamanho | 2.708.783.799 bytes (2,58 GB) |
| Validação no executável | `runtime.json` → `passed: true` (arena, minimapa, barra final, spawn livre, movimento, Arconte < 60%) |

**Duas correções ficaram depois desta build** (entraram na main, valem para a próxima):
`PlayerSettings.enableFrameTimingStats = true` no build — é o que zera `timingSamples` e as médias
CPU/GPU — e `Directory.CreateDirectory(output)` no início da checagem de iluminação.

---

## 6. Pixel Studio

Instalado, MIT, revisão `cd5a9ca4`, validado **com o provedor simulado**: projeto → asset → plano →
job → **2 revisões candidatas 32×32 RGBA**, job `succeeded`, idempotência devolvendo o mesmo job.
Zero chave, zero custo. Relatório completo em
`f\work\pixel-studio-20261212\RELATORIO-PIXEL-STUDIO-20261212.md`.

**Provedor gratuito real: não executado.** OpenRouter é pago por imagem; Pollinations devolve HTTP 402
acima de 256×256 (medido); Codex CLI consumiria o plano ChatGPT; ComfyUI local não está instalado.

**Sprite Forge:** inviável nos 6 GB — o README exige "RTX 5090 class, ~30 GB VRAM" e um conjunto fixo
de modelos sem versão leve.

---

## 7. Pendências artísticas

| Item | Volume | Estado |
|---|---|---|
| Skin Sylvie da Lady | **121 sprites** (1 mestre + 80 suporte + 40 queda) | infraestrutura pronta, arte inexistente |
| Combinações forma × arma sem clipe (ex.: punhos na forma Ruptura) | reportado por `Validar/Formas e armas` | fallback declarado |
| Botão da skin no painel | 1 linha de UI | bloqueado pela arte e pelo layout fixo do painel |

---

## 8. Disco e integridade

| Item | Valor |
|---|---|
| Espaço livre em C: | **26,4 GB** (mínimo transitório observado durante import: 11,9 GB) |
| Builds preservadas | 3 (`outputs/build-windows-stories-final-20261130`, `build-0.1-pre-oficial-20261211`, `build-lady2-20261212`) |
| Checkpoints de Git | os 5 da sessão anterior intactos (nenhum ref movido ou apagado) |
| Worktrees | todas preservadas, nenhuma removida |
| Alterações de outros agentes | intactas no worktree compartilhado (966 arquivos sujos não foram tocados) |

---

## 9. Limitações honestas desta entrega

1. A suíte **PlayMode completa** não foi executada — apenas as quatro classes listadas.
2. **Performance em gameplay** continua sem medição (depende de foco de janela real).
3. O **E2E da campanha** segue com o travamento de movimento no checkpoint 3, anterior a esta operação
   e não alterado nesta operação. Está como P2/F7 no plano.
4. A arte da **Sylvie** não existe; nenhuma skin incompleta é selecionável.
5. Durante o import no worktree de consolidação a Library compartilhada foi regravada; o worktree de QA
   pode precisar de reimport na próxima abertura.
