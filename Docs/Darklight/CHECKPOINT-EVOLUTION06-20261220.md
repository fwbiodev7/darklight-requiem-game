# Darklight: Requiem — Pré-Oficial 0.6 • Evolution

Sessão de 20/12/2026 BRT. Candidata Windows x64 local para avaliação, baseada no piloto Gothic Pixel Fantasy aprovado. Sem publicação. A pasta Windows inteira é necessária.

- [Executável](../../../build-0.6-evolution-20261220/Windows/DarklightRequiem.exe)
- [Comparador das dez regiões, vídeos e interface](../../../evolution06-20261220/COMPARAR.html)
- [Ambiente em repouso](../../../evolution06-20261220/review1/Ambiente.mp4) • [Exploração e golpes](../../../evolution06-20261220/move1/Combate.mp4) • [Cortes nas oito direções](../../../evolution06-20261220/Cortes-8-direcoes.mp4)
- [Matriz completa](../../../evolution06-20261220/combate.csv) • [Campanha](../../../evolution06-20261220/campaign06/receipt.json) • [Eventos](../../../evolution06-20261220/campaign06/events.jsonl)

## Estado da implementação

A base é fb577578, na branch codex/piloto-gothic-pixel-06-20261220. O commit local 47a0dd74 reúne runtime, configuração de vídeo, captura e testes. Preserve o checkout aquecido build-wt-0.3.7.1-20261215, que já tinha alterações de outras sessões. A candidata usa uma cópia independente do piloto, com data.unity3d conferido pelo hash da base, Darklight.Runtime.dll recompilado e bundle darklight-surfaces atualizado. O piloto segue em build-0.6-piloto-20261220. Build incremental em Unity 6000.6.0f1, log player1.log, saída 0, crescimento observado de 99,7 MB. Ainda falta uma build integral de distribuição.

### Implementado

- Preservados o ácer, o relicário, as duas vigílias, as artes dos personagens, a câmera e a geometria dos mapas. O shader adapta a resposta de bordas e juntas do piso à paleta da região, varia a largura dos feixes na rua e vincula chuva e ondulações à densidade. Mantém os materiais, reflexos e as luzes preexistentes. As chamas identificadas como fire e brazier passam a participar da oscilação da iluminação.
- O novo sistema em DarklightLivingParticles.cs cria um atlas procedural 32 × 32 com 16 desenhos autorais de 8 × 8 e filtragem Point. Brasa, fumaça, folha, pétala, poeira, gota, respingo, onda, estilhaço, faísca, runa, estrela, floco, cinza, filamento e inseto luminoso. Uma malha dinâmica com buffers reutilizados por controlador. Culling pela câmera, fontes consultadas a intervalos de 45 ms, variação determinística de tempo e trajetória, dissipação e reinicialização por região.
- Limites da nova camada por nível de 0, 24, 54 e 96, também sujeitos à qualidade geral. O banco anterior de chuva e motes continua limitado a 88, com contagem escalada. A soma não inclui VFX de gameplay nem todos os emissores legados. Desativar a decoração preserva os avisos de perigo.
- Contatos com base em TodayStepContacts e TodaySurfaces, detecção de deslocamento e esquiva, passos dos inimigos no ciclo de caminhada, golpes pesados, contato e reações contra Lucius. Paletas e formas de emissão para as transformações. A pedra sob chuva usa resposta molhada por região, sem uma máscara por poça. Parte dos efeitos de ataque usa direção e posição do ator, sem afirmar que cada partícula segue a ponta da arma.
- Rastros procedurais interrompidos ao perder âncora ou iniciar recuperação e cancelamento. Separação por forma, direção e ataque. Mantido o último contato que termina no mesmo tick. Os ataques do Deus das Histórias Normal e Ultimate já incluem os arcos nos atlas. O teste passou a exigir a ausência de malha duplicada. Preservados os tempos e hitboxes.
- Configurações de vídeo com densidade desativada, baixa, média e alta. Padrão alta. As trocas automáticas do benchmark usam uma preferência temporária.

### Perfis e inspeção visual

| Região | Tratamento configurado |
|---|---|
| Rua das Cinzas | Folhas carmesim, brasas e fumaça, poeira nos feixes, goteiras e respingos |
| Distrito do Vinil | Filamentos frios, néon e lanternas |
| Catedral do Sangue | Poeira quente e velas |
| Laboratório Eclipse | Faíscas, forja e cristais |
| Jardim dos Ecos | Pétalas, folhas e pontos luminosos |
| Observatório Véspera | Poeira astral, lanternas e relíquias |
| Cripta dos Primeiros | Cinza fria, velas e braseiros |
| Véspera sob Eclipse | Brasas e cristais |
| Véu Profundo | Flocos frios e fragmentos cristalinos |
| Coração do Eclipse | Runas e energia ritual |

As pastas antes-mapas e mapas1 contêm as dez entradas em 1080p e telas de menu. As capturas permitem avaliar composição e leitura. A arquitetura individual continua sendo a original de cada fase. A evidência em movimento concentra-se na Rua das Cinzas. Nas outras regiões faltam sequências longas e inspeção de todos os pontos de emissão.

## Desempenho e captura

RTX 3050, Ryzen 5 5500, 1920 × 1080, URP, preset 3, VSync desligado, limite 120 FPS. Uma janela de 8 segundos por nível em ordem crescente no mesmo ponto. O piloto anterior marcou 120,10 FPS e 8,73–8,77 ms p95. Os resultados limitados a 120 não medem a margem livre da GPU.

| Densidade | Partículas novas em uma amostra | FPS médios | 1% low | p95 ms | RAM MiB | VRAM MiB |
|---|---:|---:|---:|---:|---:|---:|
| Desativada | 0 | 120,16 | 101,49 | 8,86 | 407,0 | 537,6 |
| Baixa | 12 | 120,10 | 101,88 | 8,79 | 421,7 | 537,6 |
| Média | 26 | 120,09 | 102,17 | 8,74 | 423,1 | 537,6 |
| Alta | 37 | 120,10 | 99,86 | 8,74 | 422,5 | 537,6 |

24 fontes cadastradas na rua, incluindo fontes fora do enquadramento. Memória máxima amostrada do processo por nível, em review1/system.csv e vram.csv. A primeira janela só teve uma leitura de VRAM. O Profiler não retornou amostras de CPU/GPU por quadro, draw calls ou GC. Ainda faltam medições de overdraw, estresse simultâneo e vazamento prolongado. O aviso de descarte de ComputeBuffer no encerramento merece investigação. A matriz de combate registrou até 83 ms no primeiro quadro de um caso, fora do teste de exploração.

O recibo review1/result.json marca falha na cadência da captura após o benchmark. Foram 360 imagens JPEG em 20,43 s. O MP4 de 20,37 s respeita os tempos do CSV, em cadência variável. Confirmadas brasas e fumaça em quadros diferentes. A primeira tomada de movimento não se deslocou. A repetição move1 saiu com código 0 e 134 posições distintas, 192 quadros em 8 s, com comandos simulados e cortes no ar. Sem controle físico testado.

## Testes e lacunas

- EditMode edit1.xml, 94/94 antes dos últimos ajustes de materiais e eventos. PlayMode play5.xml, 1/1 em D3D11, saída do treino, três reinicializações do mesmo perfil e alternância de densidades. Esse teste não percorreu dez cenários diferentes.
- PlayMode play1 sem gráficos caiu em DrawSharedGeometryJobs. Adicionada proteção na submissão da malha quando a GPU é nula. Sem confirmação de correção da queda nesse modo. O monitor interrompeu play2, play4 e play6 com picos observados de aproximadamente 8 GB, acima do orçamento. O teste play3 revelou a arena de treino ativa, corrigida na preparação. Não há aprovação da suíte integral.
- Executável, 320/320 linhas aprovadas em dez combinações, oito direções, duas ações e duas passagens. Vídeo de inspeção dos atlas em combate simulado com o último quadro mantido até a próxima direção. A Ruptura SE continua com o rastro genérico por ausência de atlas específico. Não se verificou cada cancelamento em jogo.
- Seis recibos de menu em title-*, incluindo vídeo, vitória simulada, reabertura, novo jogo, save antigo e backup. Navegação e desbloqueio validados pela sonda. Revisar uma possível interrupção da revelação ao sair do fundo nos primeiros 0,48 s.

- EditMode final edit2.xml, 138/138 aprovados, sem pulos, após a integração. Inclui identidade, estabilidade, combate, apresentação de transformações, rotas, colisões e persistência.
- Campanha completa em campaign06/receipt.json. Status passed, completed e savesPreserved verdadeiros, runtimeErrors 0, armazenamento isolado, 78 eventos em 1.927,32 s. Dez capítulos, nove transições, ritual, purificação, prova de armas, narrativa e Lucius. Capítulo 10 no checkpoint 4. Confirmados a tela de conclusão e o desbloqueio do título, inclusive após nova campanha. Não foi feita uma segunda campanha de revisita.
- Pico amostrado do working set na campanha de 547,5 MiB. A primeira ação mais demorada na prova de combate foi Light S do Ultimate, passagem fria, 83,004 ms. Investigar a preparação da primeira ação sem alterar o timing.
- [Tela de conclusão](../../../evolution06-20261220/campaign06/phase-10-cp-4-completed.png) • [Menu alternativo](../../../evolution06-20261220/title-complete/menu-after.png) • [Densidade em vídeo](../../../evolution06-20261220/title-graphics/graphics-custom.png) • [Cortes por direção](../../../evolution06-20261220/cortes.png)

## Integridade e retomada

Candidata em C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/build-0.6-evolution-20261220/Windows/DarklightRequiem.exe. 236 arquivos, 3.006.888.156 bytes, nenhum .tmp ou .partial. Hashes dos cinco principais arquivos em hashes.csv. A DLL e o bundle conferem com player1-dll e player1. O data.unity3d confere com o piloto e sua referência anterior. A conferência com binaries.csv do piloto acusou divergência porque o registro é da montagem anterior à correção art06c. O bundle do piloto bate com art06c. Para a DLL do piloto falta a cópia intermediária daquela correção, portanto o campo False em pilot-hashes.csv indica verificação indisponível. A DLL do piloto segue com horário de gravação das 15h53 e o piloto foi executado em separado para as imagens de comparação.

Disco C com 30,67 GB livres no início e aproximadamente 26,23 GB ao final. A cópia independente da candidata e as evidências foram mantidas. Antes de nova compilação, repetir auditoria, conferir temporários, usar uma Unity com o monitor de disco e não iniciar suítes grandes sem explicar os picos. Nenhum push ou publicação realizado.

### Próximos passos

1. Investigar os picos transitórios observados em PlayMode e repetir isoladamente as provas interrompidas. Medir memória, draw calls, CPU, GPU, GC e sobreposição de transparências em Development Player com Profiler. Testar residência e dissipação por longas trocas, com chuva e combate simultâneos.
2. Separar no capturador o repouso da prova de movimento e reduzir o custo síncrono de JPEG. Confirmar as 24 capturas por segundo sem atraso e verificar o deslocamento no próprio recibo.
3. Revisar em movimento cada perfil fora da rua, materiais e poças, vegetação e tecidos, assinaturas das transformações, Punhos, impactos, projéteis e Ruptura SE. A biblioteca desta sessão é um núcleo funcional. Não há prova visual individual de todos os efeitos. As rachaduras e a persistência foram testadas, mas a reformulação completa da interface, novos idles de todo o elenco e nova direção de câmera de Lucius seguem pendentes.
4. Preservar builds e saves. Aguardar avaliação visual antes de considerar a 0.6 final.
