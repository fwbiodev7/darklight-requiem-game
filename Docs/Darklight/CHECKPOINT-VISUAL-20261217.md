# Retomada visual — 17/12/2026, 15h12 BRT

Worktree build-wt-0.3.7.1-20261215, branch codex/night-040-20261216. Apenas commits locais. Preservar a RC1 funcional de 35360cc7, a 0.3.8.1 e as originais. Evidências em ../night-040-20261216. A build incremental em ../build-0.4-visual-20261217/Windows é uma cópia separada. Não publicar. Respeitar orçamento com Invoke-UnityDiskBudget.ps1, uma Unity e saves isolados.

## Escopo atual

Exclusivamente idle autoral de Ultimate Loki nas oito direções, reações dos Punhos sem Katana em Normal e Loki, fluxo, atores, luzes, sombras geradas em tempo real em pixel art e profundidade Gothic Eclipse nos dez mapas. Sem mecânicas, menus, campanha, narrativa ou site. Referência oficial da auditoria em ../night-040-20261216/visual-audit/RELATORIO.md, scripts e CSVs na mesma pasta. 20.677 recortes no inventário, inclusive históricos. Priorizar bancos C# ativos. Não alterar pivôs nem fontes originais.

## Trabalho preservado

adbad354 contém alterações do coordenador e agentes profundidade e fluxo. O agente auditoria gerou a referência acima fora de Assets. Roupas, pele, olhos e arma originais preservados. Ciclo de três segundos de clavículas, pontas do cabelo e capa na malha das oito figuras. Punhos utilizam apenas poses de ArcaneWalk, Charging e Parry da própria forma com articulação temporal, sem novas folhas. A perda do quadro de impacto em ticks longos foi corrigida em seletores de Fabius e Lucius. Retirado deslocamento de NPCs. Projeção e contato em grade de pixels, contribuição das fontes locais. Dez perfis de profundidade com três planos. Nenhum controlador convencional adicionado.

## Estado medido e próximos passos

- A RC1 anterior passou e2e-arvore08 e perf-arvore08. Não transferir aprovação para esta revisão. As capturas map-before/fase-01..10.png e idle-before-120/game-frames são referências. visual00 é instrumentação. visual01 rodou em Windows e gerou map-v01, idle-v01-120 e idle-v01-122. As poses de repouso e a comparação de mapas foram inspecionadas parcialmente.
- visual02 compilou e rodou em Windows. react-v02-102 e react-v02-122 registram 384 amostras corretas de textura, forma e direção e 384 capturas de Dodge, Hurt, Dead e Parry nas 8 direções. Ver react-review.png. Não é validação anatômica de todo o elenco.
- visualEdit02.xml registrou 57/60. Corrigir OverrideGeometry usado em FullRect no RigMantle, criar com Tight apenas as figuras articuladas e comprovar contagem de vértices, validar em Editor e Player. Repetir EditMode, PlayMode de DarklightStoriesNormal320Tests, ApprovedMapFogRecedesByPlaneWhenCameraMoves, iluminação, transformação e LadyArrow. Verificar logs de shader. Conferir leitura das sombras sob os pés.
- Recompilar pelo método Darklight.Editor.DarklightIncrementalTestBuild.BuildBundleAndScripts com -darklightCandidate04 em nova saída, copiar só Darklight.Runtime.dll e darklight-requiem-content para a pasta visual. Nunca sobrescrever RC1. Executar --requiem-approved-capture e --requiem-hud-performance-capture com armazenamento isolado, criar run.request após ready.txt. Para revisar usar --requiem-combat-art-capture DIR --requiem-loadout-check 1 2 0 --requiem-idle-review e trocar arma por 2. Para Punhos usar --requiem-reaction-review e forma 0 e 2. Manter -darklightSilent. Comparar e registrar resultados e lacunas reais.
