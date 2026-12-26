# Conquistas e migração 0.6.5

Implementação candidata em 25/12/2026. A validação em Unity fica registrada separadamente no relatório de testes da rodada.

## Lista de 24 conquistas

1. Dança das Lâminas — cinco inimigos consecutivos sem sofrer dano.
2. Precisão Abissal — dez ataques pesados com acerto, sem errar uma tentativa pesada.
3. Além do Tempo — vencer um chefe usando Deus das Histórias no momento da vitória.
4. Mestre das Armas — acertar com Katana e Punhos no mesmo confronto.
5. Intocável — vencer um confronto sem sofrer dano.
6. Ecos do Passado — ler um vestígio de outro mundo.
7. Entre Irmãos — vencer Lucius sem receber cura durante o duelo.
8. Contra o Destino — vencer após ficar abaixo de 15% de vida durante o confronto.
9. Explorador do Véu — alcançar o esconderijo do Motor Selado na Cripta dos Primeiros.
10. Harmonia do Caos — acertar nas três formas durante o mesmo confronto.
11. Relíquia de Rua das Cinzas.
12. Relíquia de Distrito do Vinil.
13. Relíquia de Catedral do Sangue.
14. Relíquia de Laboratorio Eclipse.
15. Relíquia de Jardim dos Ecos.
16. Relíquia de Observatorio Vespera.
17. Relíquia de Cripta dos Primeiros.
18. Relíquia de Catedral do Crepúsculo.
19. Relíquia de Véu Profundo.
20. Relíquia de Coração do Eclipse.
21. Memória ancestral.
22. Sobreviventes.
23. Purificação.
24. Domínio das armas.

A suprema Além da Eternidade permanece fora da contagem e exige as 24. Árvore, medalhas, raridades e apresentação de desbloqueio existentes permanecem. O ramo antigo CAPÍTULOS passa a DESAFIOS.

## Critérios de jogo

Sequências de mortes e pesados podem atravessar confrontos no mesmo mapa. Dano efetivo interrompe a sequência de mortes. Errar um pesado interrompe a sequência de precisão. Ataques com vários pulsos ou alvos contam uma vez por número de ataque. Golpes pesados carregados também contam. Mudança de mapa, morte, treinamento e troca de perfil descartam tentativas em andamento.

Cada grupo vencido, incluindo uma onda narrativa, constitui um confronto. A vitória exige ao menos uma derrota confirmada. Os desafios de armas e formas exigem acertos confirmados. A descoberta do Motor Selado é concedida por proximidade ao esconderijo, mesmo em saves que já liberaram a arma. Ela não exige coletar a arma novamente. O vestígio pode ser relido em um save antigo para registrar Ecos do Passado.

A cura efetivamente recebida durante o duelo invalida Entre Irmãos, incluindo restauração completa e regeneração. Cura zero não invalida. Recuperação entre confrontos não invalida o próximo duelo. A resolução misericordiosa de Lucius também constitui vitória. A finalização dos desafios do duelo ocorre no quadro seguinte para incluir o contato que provoca a resolução.

## Migração de saves

Versão de formato elevada de 2 para 3. `challengeMask` armazena dez bits independentes. `stageResults` mantém o histórico e a progressão de capítulos. Migração de versões 1 e 2 sempre inicia desafios em zero.

Datas antigas dos dez capítulos são arquivadas em `legacyChapterAwardDates`. Datas de relíquias, ascensão e suprema permanecem em `awardDates`. O índice de último desbloqueio é limpo quando apontava a capítulo. Cada novo desafio registra uma data própria. A migração é idempotente.

O direito ao Menu Obsidiana Dourada é preservado se o save anterior já possuía todas as 24 conquistas ou a marca permanente da recompensa. O cálculo captura o conjunto antigo antes de substituir seu significado. A conclusão dos novos desafios não é concedida por esse direito legado.

Leitura e recuperação de backup preservam os bytes originais. O mecanismo existente de gravação atômica com `.tmp`, `.bak` e proteção de arquivo ilegível foi mantido. Nenhum save real foi usado pelos novos testes.

## Verificação

Filtros focados `Darklight.Tests.DarklightChallengeTests` e `Darklight.Tests.DarklightSaveContractTests`. Os casos abrangem migração v1/v2, direitos antigos, datas, v3, recuperação de backup, limite 24, suprema separada, dano, morte, cura, trocas de perfil, tentativas vazias, multipulsos, erros de pesado, armas, formas e descobertas.

A inspeção estática e `git diff --check` não comprovam execução da campanha, apresentação visual ou desempenho. Esses pontos exigem os resultados da validação integrada.
