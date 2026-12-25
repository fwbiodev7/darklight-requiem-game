# Auditoria de sistemas para 0.6.5

Revisão estática de `6003cfd3`, base de `veil065`, em 25/12/2026. Unity e campanha não executadas nesta auditoria.

## Conquistas e migração

`Assets/Darklight/Runtime/Campaign/DarklightAchievements.cs` calcula os bits 0–9 de `AchievementMask` diretamente de `stageResults[i].completed`. Os bits 10–19 vêm de relíquias, 20–23 de `expansionFlags`. `Earned` conta esses 24 bits. A suprema usa o índice 24, com datas em vetor de 25 posições. `AwardName`, `AwardTask`, `AwardDisplayLore`, `AwardCategory` e o cabeçalho CAPÍTULOS também dependem do significado antigo dos índices. A substituição exige atualizar todos esses consumidores, inclusive árvore e medalhas.

`DarklightProgressExpansion.cs` define `CurrentVersion=2`. `DecodeExpansion` aceita versões 1–2, normaliza resultados e conserva progresso. O caminho mínimo é acrescentar uma máscara própria para desafios, aumentar a versão e iniciar essa máscara em zero na migração. Conclusão de capítulo deve continuar em `stageResults` para a campanha. Datas antigas dos índices 0–9 precisam de armazenamento legado ou limpeza seletiva para que os novos desafios possam registrar suas datas reais.

`DarklightProgress.cs` já grava por arquivo temporário e substituição atômica, preserva `.bak`, guarda formatos ilegíveis em `.unreadable` e conserva `obsidianUnlocked` a partir do principal e backup. Manter esse comportamento. Capturar o direito legado à recompensa antes de trocar o cálculo de conquistas evita retirar Obsidiana de saves com 24 conquistas antigas.

Testes focados necessários abrangem save v1/v2 com capítulos completos e desafios zerados, 24 conquistas antigas com Obsidiana preservada, novo save v3, backup recuperável, datas antigas preservadas e desbloqueios novos idempotentes. Há base de testes em `Assets/Darklight/Tests/EditMode/DarklightSaveContractTests.cs`.

## Viabilidade dos desafios

| Proposta | Instrumentação e critério recomendado |
|---|---|
| Dança das Lâminas | Cinco mortes confirmadas entre danos efetivos. Reiniciar em dano, morte, troca de mapa e treinamento. |
| Precisão Abissal | Dez ataques pesados com contato confirmado. Contar um ataque uma vez, mesmo com múltiplos alvos. Uma tentativa pesada sem acerto interrompe a sequência. |
| Além do Tempo | Registrar a forma efetiva no instante da morte do chefe. Confirmar primeiro qual valor representa Deus das Histórias no banco de formas. |
| Mestre das Armas | Exigir acerto de Katana e Punhos no mesmo confronto. Há precedente em `DarklightCampaignNarrative.cs`, missão final com `missionWeaponHits`. |
| Intocável | Confronto com início/fim explícitos e pelo menos um inimigo válido. Dano real invalida. Evitar conceder ao carregar mapa vazio. |
| Ecos do Passado | Conceder na primeira interação narrativa válida de `DarklightMultiverse.cs`. |
| Entre Irmãos | Capturar uso real de cura durante o duelo de Lucius e avaliar na vitória. Checkpoint anterior não invalida. |
| Contra o Destino | Marcar passagem abaixo de 15% durante o confronto e avaliar ao vencê-lo. |
| Explorador do Véu | Vincular a descoberta ao gatilho real de área oculta, distinguindo relíquia e homenagem para evitar redundância. `DarklightAbyssSecret.cs` é um candidato a investigar. |
| Harmonia do Caos | Validar três formas realmente acessíveis no mesmo confronto antes de manter o requisito. Usar formas utilizadas em ação, evitando alternância vazia. |

## Combate

`Combat/CombatModel.cs` mantém estado, ataque ativo, tipo pesado, cooldown e encadeamento. `Combat/DarklightCombatant.cs` centraliza `Receive`, rejeita aliados, inimigos invulneráveis e evasões, calcula vida realmente perdida e chama `DarklightCampaign.Damaged(lost)`. `Character/HealthSystem.cs` oferece eventos de dano e vida. O ponto de integração deve respeitar essas decisões, evitando contabilizar animação de ataque, bloqueio ou dano recusado como acerto.

Para desafios, rastrear os pontos reais de morte inimiga, aplicação de dano de saída, consumo de cura e encerramento de encontro antes de implementar. Acrescentar observadores sem alterar janelas, invulnerabilidade ou balanceamento aprovados. Não há validação dinâmica de combos ou responsividade nesta revisão.

## Narrativa e referências

`Campaign/DarklightMultiverse.cs` contém referências textuais explícitas e cômicas a Steve, Night City, Jin Sakai, Dark Souls, Elden Ring, Arthur Morgan e Geralt. A entrada DESCANSO DAS CINZAS usa uma piada de aluguel. Esse texto conflita com a integração natural solicitada. Curar cada entrada conforme região e função narrativa, preservando a descoberta e o conteúdo interativo útil. Reescrita deve partir da localização e dos objetos reais.

`DarklightCampaignNarrative.cs` contém objetivos específicos de purificação de Nero, sobreviventes, memória ancestral e duelo de Lucius. Eles fornecem vínculos autorais para as descobertas. Preservar escolhas e condições dos finais. Evitar renomear formas aprovadas.

`DarklightCampaignInteractions.cs` já seleciona o alvo mais próximo em `TryGetInteraction`, estabiliza âncoras com `Map.SafeSpawn` e despacha em `PerformInteraction`. O conflito da tecla E deve ser reproduzido com distâncias de checkpoint e homenagem, avaliando também consumidores fora deste despachante. Reposicionar a homenagem usando sua própria âncora e um espaço de descoberta sem mudar o checkpoint.

## Prioridades de implementação

1. Mapear chamadas e salvar fixtures isoladas antes de migrar o formato.
2. Definir limites de confronto e eventos de ataque, morte, cura e forma com testes pequenos.
3. Implementar máscara e migração preservando recompensas, campanha e datas legadas.
4. Atualizar apresentação dos dez índices e validar 24/24 com suprema separada.
5. Curar uma descoberta piloto com captura real e reprodução do conflito de interação.
6. Expandir narrativa e desafios após evidência do piloto.

Permanecem pendentes validação em Unity, inspeção visual, teste de campanha completa, playtest humano e desempenho. Esta auditoria identifica pontos de mudança e riscos e não comprova qualidade visual ou conclusão da versão.
