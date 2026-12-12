# PLANO DE EVOLUÇÃO — pós-Lady 2.0

**Data:** 12/12/2026
**Base consolidada:** `origin/main` em `6d62b753` (7 commits desta operação sobre `1f378829`)
**Autor:** Claude Code
**Estado:** aguardando aprovação. Nada deste plano foi implementado.

> Regra deste documento: **problema comprovado** significa que existe código, teste ou recibo
> apontando o defeito. Onde é hipótese, está escrito *hipótese*. Onde depende de arte que não
> existe, está escrito **art-dependente**.

## Legenda de prioridade

| Nível | Significado |
|---|---|
| **P0** | Defeito que quebra build, suíte ou progressão. Corrigir antes de qualquer melhoria. |
| **P1** | Melhoria que o jogador sente em toda partida: combate, IA, legibilidade, controle. |
| **P2** | Melhoria sentida em partes específicas: chefes, mapas, transições, variedade. |
| **P3** | Polimento e profundidade: personalidade, coordenação de IA, eventos ambientais. |
| **P4** | Infraestrutura, produção, dívida técnica e experimentos. |

## Estado de partida (verificado nesta operação)

| Fato | Valor |
|---|---|
| Suíte EditMode na árvore consolidada | **604 testes · 601 aprovados · 0 falhas · 3 ignorados** |
| PlayMode focado | flecha 7/7 · iluminação 5/5 · colisão 3/3 · rota 2/2 |
| `origin/main` antes desta operação | **não compilava** (arquivo ausente) e tinha 1 teste de rota vermelho |
| Build mais recente | `f\work\build-lady2-20261212\Windows\DarklightRequiem.exe`, 2.58 GB, validada, 5,74 ms/frame médio |
| Espaço livre em C: | **26,4 GB** |
| GPU | RTX 3050, **6 GB** (não 8) — inviabiliza SDXL e modelos de imagem grandes |

---

# Área A — Fabius 2.0

## A1 · Cancelamento de ataque e buffer de entrada (P1)

- **Problema comprovado:** `Runtime/Combat/CombatModel.cs` avança `startup → active → recovery` sem janela de
  cancelamento; `DarklightFighter` só lê a intenção de entrada no quadro, e existe teste dedicado a
  buffer (`DarklightCombatBufferRegressionTests`) — o próprio nome registra que o buffer já regrediu
  uma vez. Hoje o jogador que aperta esquiva no meio do `startup` sente o comando perdido.
- **Solução:** formalizar três janelas por `AttackDefinition`: `cancelFrom` (fração do startup a partir
  da qual a esquiva cancela), `feintUntil` (retorno à posição neutra antes do contato) e
  `bufferWindow` (quanto tempo uma intenção fica guardada). Tudo derivado de dados no
  `AttackDefinition`, não de `if` espalhado.
- **Arquivos/sistemas:** `Runtime/Combat/CombatModel.cs`, `AttackDefinition`, `Runtime/Character/DarklightFighter.cs`,
  `Runtime/Character/DarklightAttackFrameTiming.cs`.
- **Impacto no gameplay:** o combate passa a responder na primeira intenção; erro de entrada deixa de
  ser punido com um ataque fantasma.
- **Complexidade:** média. **Risco de regressão:** alto (é o núcleo do combate).
- **Arte:** nenhuma.
- **Testes:** EditMode para as janelas (tabela de tempos por ataque); PlayMode comparando dano
  recebido com esquiva antecipada, no meio e tardia; preservar `DarklightCombatBufferRegressionTests`.
- **Conclusão:** janelas declaradas em dados, 100% dos ataques com teste de cancelamento, e os 3
  testes de buffer existentes verdes sem alteração de expectativa.

## A2 · Combos terrestres e aéreos com continuidade real (P1)

- **Problema comprovado:** `DarklightFabiusFormsTests` cobre resolução de quadros por forma/arma, mas a
  ligação combo→combo (janela de continuação, troca de arma no meio, aéreo→terrestre) não tem
  asserção de tempo; `DarklightAirExpansionTests` e `DarklightCombat20AirTests` cobrem o ar isolado.
- **Solução:** tabela de grafo de combos (nó atual → entrada → próximo nó → janela), validada por
  teste; um ataque aéreo que termina no chão precisa declarar `landingRecovery`.
- **Arquivos/sistemas:** `DarklightWeaponComboGuide`, `CombatModel`, `Runtime/Combat/DarklightCombatProfiles.cs`,
  `DarklightAirCombo` (classe referida por `DarklightFighter.AirCombo`).
- **Impacto:** combos deixam de "comer" a entrada e o aéreo encaixa no terrestre.
- **Complexidade:** alta. **Risco:** alto. **Arte:** nenhuma nova; usa clipes existentes.
- **Testes:** EditMode do grafo (determinismo entrada→saída); PlayMode de 3 cadeias por arma.
- **Conclusão:** grafo completo para Katana, Punhos e Moto, sem nó órfão, com teste por aresta.

## A3 · Hitbox, hurtbox e alcance declarado (P1)

- **Problema comprovado:** a hitbox é derivada em tempo real de `attack.range` + `StrikeRangeBonus`
  (`Runtime/Combat/DarklightStrikeResolver.cs`), então não existe dado separado para conferir; e
  `DarklightCombatDebug` desenha a hitbox apenas no treino.
- **Solução:** expor `DarklightHitGeometry.Describe(attack, origem, direção)` devolvendo a região
  efetiva, usada tanto pelo resolvedor quanto pelo depurador e pelo teste. Hurtbox do jogador passa a
  ser declarada por forma.
- **Impacto:** fim de acerto "fantasma" fora do alcance visual; depuração honesta.
- **Complexidade:** média. **Risco:** médio. **Arte:** nenhuma.
- **Testes:** EditMode varrendo grades de pontos contra a região declarada;
  PlayMode medindo o alcance efetivo com um alvo fixo.
- **Conclusão:** para cada arma, o alcance medido no PlayMode difere ≤ 0,05 m do declarado.

## A4 · Responsividade: hitstop, tremor e leitura de impacto (P1)

- **Problema comprovado:** `DarklightCombatLab.Hitstop` limita a 0,065 s e o valor vem de
  `attack.hitstop` com acréscimos por forma; não há teste de duração nem de frequência.
- **Solução:** orçamento de hitstop por segundo (evitar "congelamento" em cadeia), tremor por tipo de
  golpe e verificação de que nenhum ataque soma mais de X ms por acerto.
- **Impacto:** o golpe pesa sem travar a mão.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** EditMode do orçamento; PlayMode medindo frames congelados por segundo.
- **Conclusão:** nenhuma cadeia de 1 s ultrapassa o orçamento declarado.

## A5 · Compatibilidade skin × arma × transformação (P1)

- **Problema comprovado:** `DarklightCharacterView` e `DarklightStoriesBank` ramificam por
  `EquippedCosmetic`, e `DarklightStrikeResolver` troca o caminho de acerto quando
  `cosmetic == 1 && weapon == RuinFists`. Não existe teste que garanta que a skin **não** altera
  dano, alcance ou collider.
- **Solução:** teste de paridade de atributos por (forma, arma) entre skins; qualquer diferença passa
  a ser declarada em tabela explícita (a mudança de geometria do Punhos Arcanos na skin Deus das
  Histórias permanece, mas como decisão documentada, não efeito colateral).
- **Impacto:** a skin vira cosmético de verdade; o jogador confia que trocar visual não muda o jogo.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** EditMode comparando `AttackDefinition` completo e collider entre skins.
- **Conclusão:** tabela de paridade 100% igual, exceto as entradas declaradas.

## A6 · Fallbacks de animação e arte faltante (P2)

- **Problema comprovado:** `TryResolveFormPose` devolve `false` para combinações não autoradas
  (ex.: Punhos na forma Ruptura resolve 0/8 na auditoria de formas), e o jogo cai no último quadro.
- **Solução:** o validador de formas já lista as lacunas; gerar a lista de clipes necessários e
  decidir, por combinação, entre arte nova (art-dependente) e fallback declarado e visível no
  relatório.
- **Impacto:** nenhuma pose "congelada" sem intenção.
- **Complexidade:** baixa para o relatório, alta para a arte. **Risco:** baixo.
- **Arte:** **art-dependente** para as combinações faltantes.
- **Testes:** o próprio `DarklightFormWireTests` + relatório do menu `Validar/Formas e armas`.
- **Conclusão:** toda combinação forma×arma aparece como "completa" ou "fallback declarado".

---

# Área B — Lady 2.1

## B1 · IA tática com memória e personalidade (P2)

- **Problema comprovado:** o brain é puro e sem memória por decisão de projeto (`flankSign` mora no
  chamador justamente porque o brain não guarda estado). Por isso hoje ela não tem "opinião":
  reage igual a qualquer situação, sem preferência de flanco, sem cuidado com a Nero, sem reação a
  escudo de inimigo.
- **Solução:** acrescentar ao `LadyRangedInput` o mínimo de contexto que o chamador pode fornecer
  (aliados vivos, inimigo com escudo, tempo desde o último acerto) e codificar preferências
  explícitas: prioriza alvo que ameaça Fabius, evita atirar por cima de aliada, troca de flanco depois
  de errar.
- **Impacto:** a arqueira deixa de ser previsível.
- **Complexidade:** média. **Risco:** baixo (é função pura, coberta por teste).
- **Arte:** nenhuma.
- **Testes:** EditMode por preferência, incluindo conflito entre regras.
- **Conclusão:** cada preferência tem teste próprio e o determinismo (mesma entrada → mesma saída)
  continua valendo.

## B2 · Posicionamento com consciência de geometria (P2)

- **Problema comprovado:** a esquiva valida parede pelo delegate, mas o flanqueio só testa a linha
  até o alvo; ela pode escolher um lado que termina em beco.
- **Solução:** ao entrar em `Flank`, amostrar os dois lados até `DodgeReach` com `DarklightNavigation.Clear`
  e escolher o que tem saída; se nenhum tiver, manter distância em vez de encostar na parede.
- **Impacto:** ela para de "tremer" contra cantos.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** EditMode com sonda de parede simulando beco e saída.
- **Conclusão:** nenhum quadro de flanqueio escolhe lado sem saída, em teste de grade.

## B3 · Interações com Fabius (P2)

- **Problema comprovado:** a aliada segue a 2,6 m e recua quando o alvo chega perto; não há resposta a
  comando do jogador além de chamar/dispensar (`CallLady`).
- **Solução:** ordem contextual (segurar posição, focar alvo marcado, cobrir recuo) com um único
  comando já existente, sem novo botão se possível.
- **Impacto:** companheira deixa de ser decorativa.
- **Complexidade:** média. **Risco:** médio (entrada do jogador). **Arte:** nenhuma.
- **Testes:** EditMode da ordem; PlayMode de foco de alvo.
- **Conclusão:** ordem tem efeito observável em ≤ 1 s e volta ao automático quando dispensada.

## B4 · Integração dos 121 sprites da Sylvie (P2)

- **Problema comprovado:** a infraestrutura está pronta e testada; `DarklightLadySkins.Missing(Sylvie)`
  conta exatamente o que falta (1 mestre + 80 suporte + 40 queda) e a skin não é selecionável.
- **Solução:** pipeline de produção (Área G) → importação com o contrato existente → botão no painel
  de skins.
- **Impacto:** skin nova para a personagem mais presente no combate de apoio.
- **Complexidade:** baixa no código, alta na arte. **Risco:** baixo (fallback protege).
- **Arte:** **art-dependente** — 121 sprites.
- **Testes:** `DarklightLadySkinTests` já cobre fallback e prontidão; acrescentar PlayMode de troca
  ao vivo.
- **Conclusão:** `Missing(Sylvie) == 0`, botão habilitado, troca ao vivo verificada em jogo.

---

# Área C — Lucius 3.0

## C1 · Ritmo de bossfight e dificuldade justa (P1)

- **Problema comprovado:** a luta nunca foi exercitada por harness nesta linha; o que existe são
  testes de perfil e de banco de sprites (`DarklightLuciusCombatEncounterTests` 358 linhas,
  `DarklightLuciusHoodedTests`, `DarklightLuciusCombatProfileTests`). Sem recibo de luta, qualquer
  ajuste é chute.
- **Solução:** harness de duelo determinístico (já existe `RestartLuciusDuel`) que registra tempo até
  a primeira morte, dano recebido por fase e janelas de telegrafia; só então calibrar.
- **Impacto:** chefão deixa de ser saco de pancada ou muro.
- **Complexidade:** média. **Risco:** médio. **Arte:** nenhuma.
- **Testes:** PlayMode de duelo com recibo em JSON (tempo, dano, janelas).
- **Conclusão:** recibo mostra todas as fases alcançadas com dano recebido dentro da faixa declarada.

## C2 · Transições de fase e forma Arconte (P2)

- **Problema comprovado:** `arconteAtSixty` é verificado no executável (entra em Arconte abaixo de
  60% com escala correta), mas a transição visual e a troca de repertório não têm asserção.
- **Solução:** transição com convite visual e troca de padrão de ataque declarada em dados; o
  primeiro ataque após a transição precisa respeitar janela de leitura.
- **Impacto:** a virada de fase passa a ser memorável em vez de instantânea.
- **Complexidade:** média. **Risco:** médio. **Arte:** nenhuma nova (bancos existentes).
- **Testes:** PlayMode medindo janela entre cruzamento de 60% e primeiro ataque.
- **Conclusão:** janela ≥ 0,6 s e nenhum ataque órfão durante a troca.

## C3 · Variedade e leitura de telegrafia (P2)

- **Problema comprovado:** `DarklightAttackWarning` existe e desenha a área real do golpe; não há
  teste de que todo ataque de chefe **use** o marcador antes do contato.
- **Solução:** exigir marcador para todo ataque com `startup ≥ 0,25 s` e teste que percorre o
  repertório.
- **Impacto:** morte deixa de parecer injusta.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** EditMode/PlayMode percorrendo ataques e conferindo `Warning.Visible` antes do contato.
- **Conclusão:** 100% dos ataques lentos telegrafados.

---

# Área D — Inimigos e aliados 2.0

## D1 · Diferenciação de arquétipos (P2)

- **Problema comprovado:** `RequiemEnemyKind` define o tipo, mas o comportamento vem de
  `DarklightEnemy.Update` com limiares; a evasão existe só para `Kael` e `Hunter` e depende de
  `serial % 3 == 1` (`EvadeStrike`), ou seja: previsível e igual entre si.
- **Solução:** perfis de arquétipo em dados (agressivo, guardião, atirador, evasivo) com repertório e
  cadência próprios; o brain puro da Lady serve de modelo.
- **Impacto:** cada inimigo se lê diferente.
- **Complexidade:** média. **Risco:** médio. **Arte:** nenhuma.
- **Testes:** EditMode por arquétipo (decisão pura) + PlayMode de encontro.
- **Conclusão:** dois inimigos do mesmo tipo nunca escolhem a mesma sequência em 10 s de combate.

## D2 · Coordenação de grupo (P3)

- **Problema comprovado:** a seleção de alvo da Lady já lê `game.MapEnemies`, mas inimigos não leem
  uns aos outros: todos avançam juntos e atacam no mesmo instante.
- **Solução:** um coordenador simples (quem ataca, quem cerca, quem espera) com rodízio por tempo.
- **Impacto:** lutas com vários inimigos deixam de ser um único bloco.
- **Complexidade:** média-alta. **Risco:** médio. **Arte:** nenhuma.
- **Testes:** EditMode do rodízio + PlayMode medindo ataques simultâneos.
- **Conclusão:** no máximo N ataques no mesmo segundo, N declarado por arquétipo.

## D3 · Nero e demais aliados (P3)

- **Problema comprovado:** o caminho corpo a corpo da Nero é explicitamente intocado em
  `DarklightCampaignAlly` (dano instantâneo com VFX) e não tem brain próprio; ela usa `if/else`.
- **Solução:** extrair `DarklightMeleeAllyBrain` com o mesmo padrão da arqueira (largura de banda,
  aproximação com ângulo, recuo por vida baixa) e telegrafia corpo a corpo.
- **Impacto:** o aliado corpo a corpo fica legível e não rouba abates.
- **Complexidade:** média. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** EditMode do brain; PlayMode de convivência com a Lady.
- **Conclusão:** mesma cobertura de teste que a Lady 2.0 tem hoje.

---

# Área E — Mapas e campanha

## E1 · Auditoria visual dos dez mapas (P2)

- **Problema comprovado:** existem capturas por capítulo (`--requiem-map-capture`) e um teste de
  composição, mas nenhuma comparação automática de legibilidade (contraste jogador×chão, densidade de
  detalhe, caminho livre mínimo).
- **Solução:** auditoria de captura com métricas objetivas (distância mínima livre entre corredores,
  luminância média por zona, contraste da silhueta do jogador) e relatório por capítulo.
- **Impacto:** corrige "onde eu passo?" sem depender de opinião.
- **Complexidade:** média. **Risco:** baixo. **Arte:** pode exigir ajuste de mapa (art-dependente).
- **Testes:** o próprio relatório + testes existentes de composição (`DarklightMap1ReviewTests` etc.).
- **Conclusão:** dez recibos com limites declarados e nenhum capítulo abaixo do mínimo.

## E2 · Exploração, progressão e checkpoints (P2)

- **Problema comprovado:** agora existe prova de alcançabilidade (3 testes PlayMode sobre os 10
  capítulos), mas não de **qualidade** do caminho: nada mede desvio, beco sem saída ou densidade de
  checkpoints.
- **Solução:** métricas de grafo sobre a navegação (distância spawn→arena, número de bifurcações
  mortas) e regra de checkpoint: nenhum trecho jogável acima de X metros sem ponto.
- **Impacto:** menos caminhada vazia, mais pontos de respiro.
- **Complexidade:** média. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** extensão dos testes de mapa já criados.
- **Conclusão:** nenhum capítulo excede o limite declarado de trecho sem checkpoint.

## E3 · Distribuição de inimigos e eventos ambientais (P3)

- **Problema comprovado:** `DarklightCampaign.Spawn` posiciona inimigos em offsets fixos por arena
  (`(i%3-1)*1.2, ±(1.1+(i%2)*.6)`); composição = `(i+encounter+chapter)%…`.
- **Solução:** tabela por arena com composição e onda, e eventos ambientais com gatilho por zona
  (já existe `DarklightRegionAtmosphere` como base).
- **Impacto:** cada capítulo deixa de repetir a mesma formação.
- **Complexidade:** média. **Risco:** médio. **Arte:** nenhuma.
- **Testes:** EditMode da tabela; PlayMode de uma onda por capítulo.
- **Conclusão:** nenhuma arena repete a formação de outra no mesmo capítulo.

## E4 · Transições entre capítulos (P2)

- **Problema comprovado:** `DarklightCampaignLoading` e as cartelas existem e a captura `phase-01-cp-0`
  mostra composição correta; não há medição de duração de carregamento por capítulo.
- **Solução:** medir tempo até o primeiro quadro jogável por capítulo e cortar o que passar do
  orçamento (a maior parte é import de `Resources`, ver F6).
- **Impacto:** menos espera entre capítulos.
- **Complexidade:** baixa para medir, alta para cortar. **Risco:** baixo.
- **Arte:** nenhuma.
- **Testes:** recibo de tempo por capítulo no executável.
- **Conclusão:** nenhum capítulo acima de 3 s até o primeiro quadro jogável.

---

# Área F — Polimento geral

## F1 · HUD e legibilidade (P1)

- **Problema comprovado:** o frame `phase-01-cp-1` registrou quatro defeitos verificáveis: retrato do
  HUD com identidade diferente do personagem em cena, silhueta escura sobre piso escuro, prompt
  "RB CHAMAR LADY" encostando na borda e painel "ESTILO DO COMBATE" sem indicar o botão de confirmação.
- **Solução:** corrigir o retrato (usar a arte da skin equipada), subir o contraste do jogador com
  contorno de oclusão, margem mínima de 8 px no prompt e rótulo de confirmação no painel de estilo.
- **Impacto:** primeira impressão do jogo.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** o retrato depende da arte da skin (já existe
  para as duas skins atuais).
- **Testes:** PlayMode de HUD já existente (`DarklightFocusedHUDTests`) + novo teste de margem e de
  retrato coerente com a skin.
- **Conclusão:** nenhum elemento de HUD a menos de 8 px da borda; retrato igual à skin equipada.

## F2 · Feedback visual de ataque (P2)

- **Problema comprovado:** o frame registrou o rastro vermelho da lâmina "como faixa espinhosa
  separada do corpo, parecendo telegrafia".
- **Solução:** amarrar o rastro ao seguimento real da lâmina (`DarklightBladeGeometry`) e reduzir a
  espessura quando o golpe é leve.
- **Impacto:** o golpe se lê como golpe.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** teste existente de rastro temporal + captura comparativa.
- **Conclusão:** rastro começa e termina nas extremidades da lâmina em todos os quadros.

## F3 · Áudio e partículas (P2)

- **Problema comprovado:** há cobertura de SFX entregues (`DarklightDeliveredSfxTests`) e de partículas
  V2 (`DarklightCombatParticlesV2Tests`), mas nenhuma medição de mistura — só de presença.
- **Solução:** medir picos por categoria (impacto, magia, ambiente, música) e garantir que impacto não
  mascare a telegrafia sonora do chefe.
- **Impacto:** o jogador ouve perigo antes de ver.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** recibo de níveis por categoria.
- **Conclusão:** nenhuma categoria acima do teto declarado durante combate com chefe.

## F4 · Iluminação (P3)

- **Problema comprovado:** a medição foi corrigida e provada (46 luzes, 2 acesas junto ao spawn, 1
  ambiente). O que resta é cobertura: só o capítulo 1 tem recibo de iluminação.
- **Solução:** estender a checagem para os 10 capítulos com o mesmo critério (lampião aceso junto ao
  jogador, um único ambiente, orçamento limitado).
- **Impacto:** nenhum capítulo "apagado".
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** generalizar `DarklightStreetLightingPlayTests` por capítulo.
- **Conclusão:** dez recibos, todos aprovados.

## F5 · Performance e estabilidade (P2)

- **Problema comprovado:** 5,74 ms médio / 5,56 p95 na cena 1 (RTX 3050), mas `timingSamples` sempre
  0 porque `FrameTimingManager` não estava ligado — corrigido nesta operação (ainda não verificado em
  build nova). A captura de performance em gameplay exige foco de janela real e não foi medida.
- **Solução:** nova build com `enableFrameTimingStats`, recibo com CPU/GPU ms e captura de
  performance executada com a janela em foco; orçamento por cena.
- **Impacto:** medir antes de otimizar.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** recibo de performance por cena.
- **Conclusão:** CPU e GPU em ms não nulos em todos os recibos e nenhuma cena acima do orçamento.

## F6 · Otimização de carregamento (P4)

- **Problema comprovado:** a build tem 2,58 GB porque **tudo** está em `Resources` (~1,27 GB) e entra
  integralmente em `data.unity3d`; nenhum ganho real virá de compressão (LZ4HC rendeu 1,1%).
- **Solução:** migrar conteúdo de cena para Addressables/cenas separadas por capítulo, carregando só o
  capítulo atual.
- **Impacto:** tempo de carregamento e tamanho de download.
- **Complexidade:** alta. **Risco:** alto. **Arte:** nenhuma.
- **Testes:** recibo de tamanho e de tempo por capítulo.
- **Conclusão:** redução ≥ 30% do pacote com todos os testes verdes.

## F7 · Experiência de usuário final (P2)

- **Problema comprovado:** o E2E automático travou em movimento no checkpoint 3 (relatado no handoff
  anterior); não foi reproduzido nem alterado nesta operação.
- **Solução:** reproduzir com o harness, capturar a posição/estado no travamento e corrigir a causa
  (colisão, input preso ou estado não liberado).
- **Impacto:** risco de o jogador ficar preso — o pior defeito possível.
- **Complexidade:** média. **Risco:** baixo. **Arte:** nenhuma.
- **Testes:** o próprio E2E (`--requiem-campaign-e2e`).
- **Conclusão:** E2E percorre a campanha inteira com `runtimeErrors: 0` e sem timeout.

---

# Área G — Produção artística independente

## G1 · Provedor gratuito compatível com 6 GB (P2)

- **Problema comprovado:** Pixel Studio instalado e validado com o provedor **simulado** (2 candidatas
  32×32 RGBA, job `succeeded`, idempotência confirmada). Nenhum provedor real foi executado:
  OpenRouter é pago por imagem, Pollinations devolve 402 acima de 256×256 (medido), Codex CLI consome
  o plano ChatGPT (proibido) e ComfyUI local não está instalado.
- **Solução:** escolher entre (a) token gratuito do Hugging Face Inference Providers ou (b) ComfyUI
  local com SD1.5 (512×512, cabe em 6 GB). Ambos usam o Pixel Studio como camada de conversão
  (recuperação de grade, remoção de fundo, encaixe no tamanho lógico).
- **Impacto:** destrava toda a produção artística.
- **Complexidade:** baixa. **Risco:** baixo. **Arte:** habilitadora.
- **Testes:** smoke igual ao `simulated_smoke.py`, com licença e limite registrados.
- **Conclusão:** uma folha real gerada, convertida e importada por um provedor gratuito com licença
  comercial registrada.

## G2 · Sprite Forge — descartado em 6 GB (P2)

- **Problema comprovado:** o README de `kitepon/sprite-forge-mcp` exige "RTX 5090 class, ~30 GB VRAM"
  com ComfyUI 0.34+ e um conjunto fixo de modelos (Anima, JoyAI-Image-Edit-Plus, ToonOut, SAM 3.1).
  Não há configuração leve.
- **Solução:** não usar. Manter o Pixel Studio + ComfyUI/SD1.5 como caminho.
- **Impacto:** evita dias de tentativa fadada a falhar.
- **Complexidade:** nula. **Risco:** nulo. **Arte:** nenhuma.
- **Critério de conclusão:** decisão registrada (este item).

## G3 · Pipeline automatizado geração → validação → importação (P3)

- **Problema comprovado:** hoje a validação é manual por menu e o contrato de arte já é dado; falta o
  elo entre "arquivo gerado" e "folha importada com 8 direções e pivô de chão".
- **Solução:** script único que recebe um lote de imagens, roda a conversão do Pixel Studio, verifica
  o contrato (`DarklightCastArtContract`), recusa lote incompleto e só então importa — com relatório
  por quadro.
- **Impacto:** cada skin deixa de custar horas de auditoria manual.
- **Complexidade:** média. **Risco:** baixo. **Arte:** habilitadora.
- **Testes:** rodar o pipeline contra a Lady aprovada e exigir "completo" sem importar nada.
- **Conclusão:** pipeline reproduz o contrato 80/100 da Lady a partir dos arquivos existentes.

## G4 · Banco de referências e licenças (P4)

- **Problema comprovado:** as decisões de modelo foram registradas em documento, mas não há inventário
  com licença por fonte usada.
- **Solução:** tabela fonte → licença → uso permitido, versionada junto do contrato de arte.
- **Impacto:** segurança jurídica para publicação.
- **Complexidade:** baixa. **Risco:** nulo. **Arte:** nenhuma.
- **Conclusão:** toda arte do jogo com licença declarada.

---

# Ordem recomendada

| Ordem | Itens | Motivo |
|---|---|---|
| 1 | **F7 → F5 → F1** | Travamento, medição e primeira impressão: o que o jogador sente primeiro |
| 2 | **A1 → A3 → A2 → A4** | Combate é o coração; cancelamento antes de combo |
| 3 | **A5 → B4 → G1 → G3** | Paridade de skin e pipeline destravam arte |
| 4 | **B1 → B2 → B3** | Personalidade da Lady |
| 5 | **C1 → C3 → C2** | Medir o chefe antes de ajustá-lo |
| 6 | **D1 → D2 → D3** | Variedade de inimigos e aliados |
| 7 | **E1 → E2 → E4 → E3** | Mapas: medir, depois povoar |
| 8 | **F2 → F3 → F4 → F6** | Polimento e, por último, a mudança estrutural de carga |

## Fora de escopo por decisão

- Migrar para Addressables (F6) sem autorização: muda a estrutura de entrega.
- Qualquer provedor pago de imagem.
- Reescrita do combate em outro paradigma: A1–A4 são incrementais, não troca de motor.
