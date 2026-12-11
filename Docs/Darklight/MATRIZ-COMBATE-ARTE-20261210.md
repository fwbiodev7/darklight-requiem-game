# DARKLIGHT: REQUIEM — matriz de arte e validação do Combate 2.0

10/12/2026. Base `tech-stab-20261201` em `60bcb6bc` com trabalho local preservado. Direções em ordem S, SW, W, NW, N, NE, E, SE. **Todas** equivale a oito direções. A matriz usa entrada por ação no catálogo efetivamente carregado. Um fallback pode manter o jogo funcional enquanto falta arte dedicada.

## Caminhadas com Punhos Arcanos

| Personagem e forma | Integrada e testada nesta rodada | Integração anterior ou validação pendente | Produzida fora dos Assets ou pendente |
|---|---|---|---|
| Fabius · Deus das Histórias Normal | Em validação | W anterior. S/E integradas após revisão. O PlayMode focado foi interrompido pelo monitor de disco, sem recibo de teste. | SW, NW, N, NE, SE |
| Fabius · Ruptura Arcana | S/E | N anterior | SW/SE em revisão. W, NW, NE pendentes. |
| Fabius · Ultimate Loki | — | — | E corrigida, W com correção seletiva pendente. S inicial reprovada por apoio unilateral. SW, NW, N, NE, SE pendentes. |

Cada lote tem pelo menos duas direções. As folhas usam oito poses temporais por direção, em 4×2. O banco usa um repouso desarmado seguro quando falta caminhada desarmada, preservando a arma selecionada. Os clipes andam por deslocamento do corpo.

## Outras ações do Deus das Histórias V3

| Forma | Família | Cobertura própria encontrada | Lacuna principal |
|---|---|---|---|
| Normal | Katana | Idle e caminhada: todas. Leve1 S/W/E. Parry, dano, morte e esquiva S. | Outros leves, pesado, giro, aéreo, partida/frenagem e reações restantes requerem clipes dedicados ou auditoria do fallback. |
| Ruptura Arcana | Katana | Idle8 e caminhada: todas. Leve1 em sete vistas, falta SE. Esquiva e dano S/E. Morte E. | Reações, golpes do combo e transições específicas com arte dedicada. |
| Ultimate Loki | Katana atual | Idle8 preservado e caminhada: todas. Leve1 com 40 poses aprovadas nas oito direções. Esquiva, dano e morte S/E. Parry e carga S. | Outros golpes usam Leve1 ou clipes de fallback. A nova Espada Mística fica exclusiva do Loki, em produção após as caminhadas. Primeira candidata armada reprovada. |
| Normal / Ruptura Arcana / Ultimate Loki | Punhos Arcanos | Direto da Ruína, carga e Juízo da Ruína: todas. Parry próprio S/E. O repouso usa a pose inicial de `Direto da Ruína` de cada direção. | Demais parries e técnicas especiais com figuras dedicadas. Confirmar por chave antes de abrir lote. |

Fontes locais: `DarklightStoriesBank.cs`, `DarklightStoriesBank.Actions.cs`, `FabiusStoriesV3_{forma}_Actions_{direção}.json` e `FabiusStoriesV3_{forma}_Arcane_{direção}.json`. Foram contadas entradas cujos atlas existem; a enumeração estática não certifica todas as poses em gameplay. A classificação de hitbox exige base e ponta por quadro ativo; o fallback geométrico do perfil segue ativo nas entradas sem ambos os pontos.

## Fabius canônico e Lucius fora do Deus das Histórias

Inventário estático por banco e referência declarada. “Própria” indica entrada dedicada no catálogo. A ausência de entrada deixa pendente localizar o recurso ou revisar o fallback em jogo.

| Personagem e forma | Arma | Cobertura própria | Pendência de arte ou validação |
|---|---|---|---|
| Fabius Normal | Katana | Idle, parry, esquiva, dano, morte e oito técnicas em todas. Walk em todas, 4–6 poses por direção. | Conferir transições, defesa sustentada e combos sob as janelas atuais antes de abrir lote. |
| Fabius Normal | Punhos e Grevas | Catálogo ativo com Idle, Walk, parry, esquiva, dano, morte e oito técnicas em todas. | Novo banco de postura incompleto: S, SW, N e NE têm Idle/Walk; faltam W, NW, E, SE. O fallback mantém o banco ativo. |
| Fabius Ruptura | Katana e Punhos | Walk e ataque básico de três poses em todas para cada arma. Guard Katana S/N, esquiva e reação compartilhada de dano/morte E. | Golpes distintos por técnica, reações das demais direções e transições. |
| Fabius Serafim Carmesim | Katana e Punhos | Walk e ataque básico de três poses em todas para cada arma. Guard, dano e morte Katana SE. Dano/morte compartilhados, esquiva e voo E. | Golpes distintos, reações/direções restantes e transições. |
| Lucius Normal | Espada | Idle, guarda e horizontal/vertical/estocada em todas. Walk em todas (quatro ou seis poses). Draw N. | Ciclo armado (guarda estática em todas), esquiva SW/W/NE/E, dano SW/NW/NE/SE, morte fora de S/N e Draw restante. |
| Lucius Arconte | Espada | Idle, guarda, dano, morte, Walk e três técnicas em todas. Esquiva S/NW/NE/SE. | Esquiva SW/W/N/E e derivações de transformação por vista. O catálogo de transformação reaproveita a mesma sequência frontal de oito poses. |

Bancos conferidos em `Assets/Darklight/Resources/Darklight/`: `WeaponRedesign20261023`, `FistsCombatStance20261118`, `FabiusForms20261111`, `LuciusNormal20261109` e `LuciusArconte20261111`. As três transições oficiais têm oito poses temporais frontais por forma. O perfil pode usar `Walk` para movimento/transições e `Idle` para ações sem entrada própria.

## Ordem de execução

As fontes de caminhada foram produzidas nas três formas. A direção mais recente do usuário coloca a produção de uma única folha de golpe da Espada Mística do Ultimate Loki antes da revisão, correção e integração dos lotes. A ficha da Espada Mística rege o equipamento. O Idle8 aprovado rege o personagem e as caminhadas existentes regem escala e proporções. A arma substitui a katana anterior exclusivamente no Ultimate Loki. Preserve as 40 poses aprovadas e as armas canônicas das demais formas.

| Lote | Fontes ou destino de trabalho | Revisão após a produção |
|---|---|---|
| Loki · Espada Mística | `art-loki/espada-mistica/pesado-e/`: um pesado Leste forte | Usar o [guia de anatomia, tempo e contato](GUIA-ANIMACAO-ESPADAS-20261210.md). Auditar apoio, antecipação, empunhadura direita, lâmina ativa, dissipação e recuperação. A única ação desta rodada é `Pesado` Leste. |
| Normal · Punhos Arcanos | `art-normal/diagonais/` SW+SE e `art-normal/norte/` N+NE+NW | Íris vermelha, proporções e apoio com Walk oficial e Idle em cada vista. |
| Ruptura Arcana · Punhos Arcanos | `art-ruptura/diagonais/` SW+SE e `art-ruptura/oeste-noroeste/` W+NW+NE | Mãos vazias, Yggdrasil e apoio dos pés. |
| Ultimate Loki · Punhos Arcanos | `art-loki/walk-production-sources-only/`: inventário das oito direções | Alternância de S, remoção de resíduo de guarda em W, comparação de pernas e escala de cada vista com as caminhadas próprias. |

Só integrar lotes de caminhada com pelo menos duas direções aprovadas. Após revisão do pesado Leste, integrar e validar somente esse golpe. A Bossfight Lucius 2.0 vem após o Combate 2.0 aprovado.

## Evidências

- Checkpoint anterior às alterações: `../work/checkpoint-tech-stab-20261210-before-combat.zip` a partir da raiz primária, com SHA-256 por arquivo e estado Git.
- Recibos no diretório irmão `work/combat-20261210/`: `visual-green.xml` (efeitos da campanha), `reach-and-walls.xml` (pulsos, distância, parede, colliders), `walk-ruptura.xml` (direções S/E).
- Build incremental Windows x64 da base de 04/12 com código desta rodada e Ruptura S/E: `work/combat-20261210/Windows/`. A inicialização silenciosa em Rua das Cinzas foi registrada em `windows-smoke.log`. Testes das mecânicas e das caminhadas foram em PlayMode. A build precede a integração Normal S/E.

### Prévia 2.5D do pesado Leste

Fonte candidata produzida em `art-loki/espada-mistica/pesado-e/UltimateLoki_MysticSword_HeavyHorizontal_E-source-v1.png`. Prévia com oito quadros e malha original OBJ/MTL em `C:/Users/Usuario/.codex/visualizations/2026/12/10/01a2607e-d8ca-7410-96cc-bddfa9947f3c/`. A seção do personagem usa a folha inteira quadro a quadro. A seção da espada demonstra um modelo tridimensional separado. O arco ilustrativo é conceitual. A composição e a malha ainda aguardam integração e validação no gameplay.

### Espada Mística 2.5D aprovada

Modelo com runas orbitantes aprovado e arquivado em `ArtSources/EspadaMisticaUltimateLoki20261210/ModeloAprovado/`. O escopo passa a ser um único ataque pesado horizontal em oito direções. A frente `arte_loki` concentra todas as folhas desse golpe. `arte_normal` produz caminhadas armadas do Ultimate Loki. `arte_ruptura` produz dano, morte e outras reações do Ultimate Loki com a Espada Mística. Compare cada figura inteira com a vista correspondente do Idle8 reanexado antes de integrar. Preserve o Idle8 e as 40 poses aprovadas.
