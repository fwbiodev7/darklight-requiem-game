## Transferência ao Antigravity — estado mais recente

RC2 atual com código e69d5070. A rodada rc02b-e2e concluiu as 10 fases e 9 portais em 1785 s, saves preservados. Recibo reprovado por um erro de captura 1280×720 sobre alvo 640×360. Corrigido no commit acima usando DarklightNativeCapture. O executável atualizado passou novamente em rc02d-combat e rc02d-integration. Capturas iniciais da fase 1 voltaram a ter imagem.
A repetição rc02d-e2e foi interrompida a pedido do usuário na fase 4, passo checkpoint-2, com 0 erros registrados no último recibo. O status running é residual. Não equivale a aprovação integral. Prosseguir pelas prioridades 1 e 2 abaixo. Não há push. Usuário assume a transferência.
# DARKLIGHT REQUIEM · Antigravity · 13/12/2026 · RC2

## Retomada

Use a worktree aquecida `C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/consolidate-20261212`, branch `codex/evolution-3-20261213`. Caminhos seguintes relativos a ela. A versão jogável correta é **../build-02-rc2-20261213/Windows/DarklightRequiem.exe**. A primeira RC não contém as correções finais de mira e apoio. Preserve a referência ../build-art-integration-20261213 e a 0.1. Não faça push. Confira git status por escopo. Há alterações de outras sessões em Resources, ArtSources e temporários de testes. Não use reset, clean ou git add global.

## Alterações implementadas

- Base 35a26d5e. dfa12861 vinculou o cosmético Deus das Histórias à Sylvie sem recriar o combatente. Retirar a skin restaura a preferência normal. Reposicionamento tático mantido. Só Sylvie dispensa esquiva e idle exclusivo. Repouso usa Walk 0.
- 5f1d8981 integrou as 25 folhas em Assets/Darklight/Resources/Darklight/OfficialCast/SylvieSupportBow8. Walk, Shot e Hurt usam 8 quadros por direção. Defeat usa 5. Total de 232 sprites. Todas as oito direções conferidas. O disparo W integrado é o aprovado pelo usuário. A edição extra da tiara continua fora dos Assets.
- 48edcaf2 e a2945df3 preservam a pose mística na carga e direcionam Heavy, Charged e WeaponSpecial ao TimeSeverance da forma 2. Não reintroduzir Leve1. O contato usa o perfil de combate, sem segmento da katana antiga. Ajustados também frenagem, direção de caminhada e ativação pelo contrato completo de Sylvie.
- f46303dc é o código da RC2. Em DarklightCampaignAlly e DarklightLadyPresentation, Lady e Sylvie usam a mesma grade de pixels de Fabius, sem mover o corpo físico. Calibração dos pivôs por núcleo do tronco e apoio dos pés em 96 quadros da Lady e 64 da Sylvie. A oscilação horizontal máxima do ponto medido caiu de 38,1 e 8,1 px para zero na escala de análise de 70 px por unidade. Isso mede os sprites, não prova ausência de tremor em todas as situações. A mira seleciona a direção pelo vetor da saída do arco ao alvo, suaviza as trocas na preparação e recalcula na soltura. Flecha e aviso usam a mesma origem. Fabius normal e seus pivôs não foram editados.

## Evidências

Em ../art-integration-20261212 ficam os recibos. Reutilize-os em vez de repetir auditorias gerais.

- edit08.xml passou 32/32, incluindo Heavy, especial, carga longa, poses e mira móvel dos dois corpos nas oito direções. play05.xml passou 8/8, incluindo projétil, paredes, aliados, troca de cosmético e recarga de mapa. Capturas da Sylvie em capturesplay05. Teste gráfico anterior falhou sem renderizador. Para PlayMode use D3D11, -batchmode, -darklightSilent, --darklight-isolated-session com diretório novo e uma única Unity 6000.6.0f1.
- RC2 incremental Windows x64 com DLL de stage02d e pacote de stage02b. Base e correção darklight-mystic-alpha preservadas. SHA-256 comparado para executável, DLL e ambos os pacotes. Nenhum tmp ou partial. Tamanho lógico 2.898.725.438 bytes. data.unity3d é um hardlink do arquivo imutável da referência. Nunca sobrescrever em lugar. Distribuir a pasta Windows inteira.
- rc02b-combat/combat-art.json passou 32 verificações de locomoção e 16 de golpe. As 64 capturas do especial ficam em rc02b-combat/game-frames/TimeSeverance-*. rc02b-integration/runtime.json passou. gothic-lighting.json confirmou efeitos de arco e contato. Rua das Cinzas em 60 amostras, média 6,76 ms, p95 11,11 ms.
- Campanha da primeira RC encerrou pelo tempo de 390 s após o portal do capítulo 3. A execução da RC2 usa entrada virtual desde o menu, sem teleporte ou dano injetado. Consulte rc02b-e2e/receipt.json e events.jsonl antes de reiniciar. Não confundir os diretórios rc02 e rc02b.

## Prioridade 1 do Antigravity — colisões de todos os mapas

O jogador relatou que consegue atravessar casas ou telhados na **fase do disco**. Comece por ela. O ponto exato e a presença do defeito em outros capítulos ainda são desconhecidos. Uma campanha concluída pela rota principal não comprova a integridade das colisões.

- Identifique a fase do disco pelo nome da cena, capítulo e bairro. Reproduza na RC2 com save isolado e grave as coordenadas, a direção de entrada, a ação e uma captura com a colisão visível.
- Revise todos os mapas e áreas acessíveis, inclusive ruas laterais, becos, fundos de casas, áreas opcionais, interiores, bordas e transições. Compare o desenho do chão, fachadas, telhados e quinas com os colliders e a navegação. Identifique lacunas entre polígonos, camadas incorretas, obstáculos ausentes e desalinhamento de escala ou posição.
- Teste o perímetro de cada construção por todos os lados acessíveis, inclusive em diagonal, andando, correndo, esquivando, usando moto quando permitida e sob empurrão. Verifique Fabius, as aliadas e inimigos. Confira também spawn, retorno de checkpoint e entrada por portal.
- Diferencie invasão real do volume da construção de erro de ordenação visual. Use a posição dos pés e o collider de movimento. Preserve passagens intencionais atrás de beirais e sob coberturas, portas e caminhos válidos. O jogador não pode atravessar uma casa fechada, andar sobre telhado inacessível nem desaparecer dentro da construção.
- Corrija a causa compartilhada quando houver padrão, ajuste os casos locais e adicione testes de regressão para os pontos reproduzidos. Revalide rotas obrigatórias, portas, portais e navegação de aliados. Entregue por mapa a área inspecionada, coordenadas dos defeitos, evidência antes/depois e resultado. Marque áreas não verificadas como pendentes. Não declare aprovação global com base apenas no E2E.

## Prioridade 2 do Antigravity — melhorar todos os projéteis do jogo

A solicitação mais recente amplia o escopo para o jogo inteiro. Depois das colisões dos mapas, faça a revisão completa dos projéteis de Fabius em todas as formas, aliados, inimigos e chefes. Comece pela flecha da Lady e da Sylvie, detalhada abaixo. Não encerre ao corrigir apenas a arqueira.

1. Mapeie os emissores em DarklightCampaign.cs, DarklightCampaignAlly.cs e DarklightEnemy.cs, as chamadas a DarklightProjectile.Spawn e a apresentação em Runtime/World/DarklightProjectilePresentation.cs. Há três estilos compartilhados na RC2, Bullet, Veil e Spectral. Procure também rajadas arcanas, magias e ataques à distância com lógica própria. Registre por ação o emissor, o recurso visual usado e os mapas onde testar. Não presuma que os três estilos cobrem todos os casos.
2. Dê a cada família uma silhueta reconhecível em pixel art, coerente com seu emissor. Diferencie flechas, munição, energia arcana e magia espectral pela forma e movimento. Preserve características das habilidades e referências aprovadas. Mantenha clara a diferença entre projéteis hostis e aliados sem depender só da cor.
3. Revise aviso, ponto de emissão, instante de saída, rotação ao longo da trajetória, velocidade aparente, rastro, profundidade e impacto. Evite que o rastro pareça outra hitbox ou que brilho, partículas e flashes escondam o alvo. Confira paredes, contato, bloqueio, esquiva, parry, reflexão, perfuração e expiração quando aplicáveis. Efeitos devem acompanhar os eventos reais de combate.
4. Preserve as regras de dano, cadência, dificuldade e alcance. Corrija divergências comprovadas entre visual e colisão e registre mudanças funcionais separadamente. Reutilize o pool, limpe os estados visuais na reutilização e meça custo em cenas com muitos disparos simultâneos.
5. Entregue matriz por família e emissor com antes/depois, capturas em jogo, testes em ângulos cardinais e diagonais, fundos claros e escuros, situações de combate intenso e evidências no executável final. Liste pendências sem declarar verificados os casos que não conseguiu reproduzir.

### Primeiro caso — flecha da Lady e de Sylvie

O jogador relatou que o projétil parece uma bala de arma de fogo. Em DarklightCampaignAlly.cs, o disparo da arqueira ainda solicita DarklightProjectileStyle.Bullet. Verifique também os demais pontos de disparo da Lady. Reutilize o sistema atual de projéteis e dê ao arco uma apresentação própria sem aplicar o desenho de flecha aos demais emissores.

- Mostre uma flecha inteira em pixel art, com ponta, haste fina e penas distinguíveis na escala normal de jogo. Use o desenho que aparece no arco antes da soltura. Siga as referências aprovadas da Lady Arqueira e da Ultimate Sylvie. Na Sylvie, um brilho verde discreto pode acompanhar a flecha sem esconder sua forma.
- Faça a flecha partir da posição da flecha desenhada na soltura, sem duplicação ou salto. Alinhe a ponta ao vetor real do voo nas oito direções e nos ângulos intermediários. Remova o aspecto de esfera, clarão de tiro ou traço de munição. Confira impacto contra cenário, inimigo e expiração, inclusive ao reutilizar o objeto do pool.
- Preserve temporização, velocidade, dano, alcance, colisões, equipes e defesas existentes. Registre capturas em velocidade normal e quadro a quadro de Lady e Sylvie, da preparação ao impacto. Confirme que a silhueta continua legível em fundos claros e escuros. Rode DarklightLadyArrowPlayTests e verifique que nenhum outro emissor herda o visual de flecha por engano.
- Essa melhoria está pendente na RC2. Os testes de mira e colisão da flecha não avaliam sua aparência.

## Demais verificações do Antigravity

1. Após a revisão das colisões, faça um teste visual manual da RC2 com perfil isolado. Observe Lady e Sylvie separadamente contra ladrilhos fixos, em repouso, caminhada, inversão e parada. Teste diagonais e passagens estreitas. Se persistir tremor, registre direção, nome do sprite, posição do Rigidbody2D e do renderer no mesmo quadro. Separe mudança de folha, movimento de câmera e oscilação do desenho. Não recorte nem regenere figuras aprovadas.
2. Faça um inimigo cruzar a linha de mira durante a preparação. Compare orientação, ponto do arco e flecha no instante do disparo. Verifique mãos em SW, tiara em W e detalhe dourado de Hurt NW. Confira dano e queda com a aliada em campo. A prova de mira por código não substitui esta inspeção.
3. Troque Deus das Histórias com a aliada já presente, salve, feche e reabra o processo isolado. Verifique retorno à Lady padrão e persistência entre capítulos. O teste automatizado de recarga não cobre um novo processo com o mesmo perfil.
4. Reproduza a gravação Gravação de Tela 2026-12-13 094221.mp4, em especial 14–24 s. Confira continuidade da espada, soltura curta e longa, especial, dano e recuperação contra alvos móveis nos oito rumos. Se precisar alterar algo, corrija apenas a causa comprovada e repita o teste relacionado.
5. Só classifique como Pré-Oficial 0.2 quando os critérios estiverem comprovados. Preservar pelo menos 30 GB livres ao final. O usuário pediu desligar o monitor com corte automático e parar aos 5% semanais. Não editar outros projetos nem publicar sem autorização.

## Melhorias gerais sugeridas após as prioridades 1 e 2

As observações vêm da RC2 e orientam investigação. Preserve a identidade do HUD e do elenco. Trate cada correção como uma mudança separada, com evidência antes/depois.

### Alta prioridade

1. **Leitura do combate em grupo.** Em rc02b-e2e/phase-02-cp-3-checkpoint_earned.png e nas equivalentes 04 e 07, Fabius e inimigos grandes se sobrepõem. Meça o tempo que o jogador fica encoberto e verifique se os pés estão de fato na mesma posição. Se for aglomeração, distribua posições de aproximação ao redor do jogador, respeitando paredes e evitando empurrões. Se for apenas sobreposição de sprites, teste contorno discreto de Fabius e ordenação pela base dos pés. Preserve ataques legíveis em meio aos efeitos.
2. **Orientação e rota no Observatório Vespera.** Entre entrada e checkpoint 1 a fase 6 levou 183 s. As fases 1–5 e 7 levaram 51, 40, 41, 38, 11 e 30 s. O intervalo entre a relíquia e o primeiro checkpoint foi de 160 s. Dados de uma única execução automatizada, não um veredito sobre a dificuldade humana. Repita com um jogador e registre caminho, distância ao objetivo e tempo parado. Investigue navegação do agente, colisões e pistas ambientais antes de alterar o mapa. Se o problema for orientação, realce acessos e objetivo no minimapa sem revelar segredos.
3. **Continuidade e recuperação.** Verifique se fechar e reabrir após selo, chefe ou transição preserva progresso, equipamentos, aliada e dificuldade. Inclua morte logo após checkpoint e recarregamento perto de uma parede. Teste perfis descartáveis. O percurso contínuo não cobre esses casos.

### Qualidade de apresentação e manutenção

4. **Capturas confiáveis.** Os cinco PNGs de phase-01 no diretório rc02b-e2e estão pretos. O jogo progrediu e as outras capturas de integração mostram a Rua das Cinzas. Diferencie falha do driver de captura, transição e iluminação. Detecte quadro vazio e repita após renderização válida. Em phase_entered aparecem telas de carregamento. Capture também o primeiro quadro jogável após cada transição.
5. **Dificuldade e aliados.** Compare no mesmo encontro tempo para vencer, dano recebido, número de ataques simultâneos, tempo sem visão do alvo e disparos úteis da aliada por dificuldade. Faça o teste com e sem Lady. Evite ajustar vida ou dano global por um único resultado do bot.
6. **HUD e minimapa.** Confira contraste de objetivo e recarga nos fundos claros do Jardim e nas cenas de chuva. Verifique a leitura em 720p e 1080p e a sobreposição entre combo, minimapa, avisos e chefes. Ajuste apenas conflitos observados.
7. **Desempenho e recursos.** A amostra inicial de 60 frames da primeira área não mede chefes ou troca de mapas. Registre p95, p99, alocações e memória após retornar ao menu. Investigue o aviso de descarte de ComputeBuffer pelo coletor no encerramento do Player. Identifique o proprietário antes de mudar o código. Não há prova de vazamento persistente.
