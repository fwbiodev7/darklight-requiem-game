# Darklight Art Bible 0.6

## Gothic Pixel Fantasy

Versão de trabalho para o piloto da Rua das Cinzas. A direção usa construção medieval monumental, vegetação que ocupa as ruínas, superfícies com resposta distinta à luz e silhuetas legíveis mesmo sob chuva. As quatro referências orientam ritmo dos conjuntos decorativos, agrupamento de folhas, contraste entre luz quente e pedra fria, leitura de ícones e fases do golpe. A arte do jogo usa formas, texturas, cores e motivos próprios.

A base visual é a 0.5.1 no commit `d83f6bc8`. O ajuste aprovado parcialmente pede reduzir a cobertura da névoa e concentrar a próxima evolução nos materiais. A direção para os outros nove mapas depende da avaliação do piloto.

## Paleta de trabalho

As cores são amostras de referência para criação e revisão. Usar as cores canônicas nas figuras e equipamentos aprovados. Adaptar o valor da paleta à exposição do cenário e comparar o resultado no executável.

| Uso | Sombra | Base | Luz | Destaque pontual |
| --- | --- | --- | --- | --- |
| Pedra seca | `#161B29` | `#343E51` | `#59677A` | `#8A97A6` |
| Pedra molhada | `#101821` | `#283746` | `#42586B` | `#789BA9` |
| Bronze envelhecido | `#382829` | `#75513C` | `#B68152` | `#E5BE80` |
| Chama e vidro | `#804035` | `#D57243` | `#F8AB5B` | `#FFDEA0` |
| Folhas esmeralda | `#142728` | `#244942` | `#477B61` | `#89A86B` |
| Folhas carmesim | `#321A2C` | `#703143` | `#A94852` | `#CE735F` |
| Energia divina | `#173633` | `#39795E` | `#78B892` | `#ECDB9B` |
| Energia abissal | `#231830` | `#4C315A` | `#815D96` | `#C1A4DA` |

O dourado pálido marca picos breves do divino. O abissal usa massas escuras, núcleos frios e fragmentos bem recortados. A paleta de cada forma aprovada prevalece. Preserve cor de pele e dos olhos. Em escala de cinza, personagem, piso navegável, obstáculos e sinais de combate precisam continuar distintos.

## Escala, perspectiva e arquitetura

- A Rua das Cinzas registra 1536×1024 px e 24 px por unidade em `ApprovedMaps/01/MapData.json`. Mantenha essas referências ao posicionar detalhes. Compare a altura aparente com portas e pilares da cena e com Fabius em repouso.
- A câmera de campanha usa meia altura ortográfica de 4,96875 unidades como referência. A projeção visual usa RenderTexture 16:9 com filtro Point. Preserve enquadramento, grade, assentamento dos pés e escala aprovada.
- Priorize massas grandes, junções estruturais e uma segunda leitura em detalhe. Arcos ogivais e lancetas de bronze podem enquadrar entradas ou nichos existentes. Use blocos de pedra com faces largas e arestas localizadas. Rachaduras terminam em juntas ou cantos sob carga.
- Cada conjunto deve possuir um motivo reconhecível. Para a entrada sul, usar relicários de corte ogival, relevos de cinza prensada e bronze gravado em padrão próprio. Reservar inscrições a peças com papel ambiental. Leia primeiro o trajeto do jogador e a escadaria, depois a ornamentação.
- Crie variantes de blocos e acessórios por exposição e desgaste. Sobreponha ornamentos aos volumes existentes. Preserve colisões, mapa de navegação, interações, linha de visão e zonas de câmera. Um novo relevo em área caminhável deve parecer raso ou plano.

## Vegetação e objetos

- Grupos de folhas começam com massas grandes e finalizam com poucos recortes de luz. Use esmeralda em zonas de umidade e carmesim como contraste regional. Evite alternar as duas cores por ladrilho.
- Musgo e raízes seguem juntas, pilares e degraus. As folhas altas ocluem bases laterais, mantendo centro da passagem desobstruído. Compare o chão entre as folhagens com um quadro de esquiva e um de golpe pesado.
- Relicários, livros, barris e ferragens usam volumes reconhecíveis e escala coerente. Objetos decorativos menores ficam em grupos nos limites do caminho. Papéis e lâminas metálicas devem permanecer distintos de itens coletáveis.
- Origem de candidatos, versão, posição de referência e estado de revisão precisam constar no inventário de arte. A aprovação visual considera cada figura ou peça inteira.

## Luz, materiais e clima

As tochas dão luz de cor ao bronze, aos relevos das pedras e aos contornos voltados à chama. O luar frio define superfícies abertas e alguns recortes verticais. Controle a leitura da fonte pela direção da luz no material. Mantenha sombras de contato compactas sob pés e bases, estáveis com a câmera.

| Material | Tratamento |
| --- | --- |
| Pedra seca | Face fosca e aresta quebrada. Oclusão nas juntas e brilho limitado às faces expostas. |
| Pedra molhada | Escurecimento localizado e reflexos rasantes com falhas nas juntas. Concentração do brilho em pontos de acúmulo delimitados pela geometria. |
| Ferro e bronze | Pico especular mais estreito e refletido na borda voltada à luz. Pátina ou desgaste nas reentrâncias. |
| Couro e tecido | Couro tem brilho largo e fraco nas dobras tensionadas. Tecido usa transição difusa e recortes discretos na silhueta. |

- Mascare a umidade por superfície. Flashes e poças contínuas atravessando muretas ou espelhos de degraus reprovam a cena. Para os reflexos, use a fonte real, mantenha contato com a superfície e quebre a imagem com ondulação curta. Restrinja os mapas normais às superfícies onde a direção de luz melhora a forma.
- Névoa em bolsas baixas perto da água e da vegetação. Preserve corredores de visibilidade. Gotas e anéis aparecem apenas onde há acúmulo. Chuva em primeiro plano tem menor densidade na área de ação. Feixes recebem contraste localizado junto à origem.
- Herde os níveis gráficos do Gothic Eclipse. Preserve máscaras e materiais base no modo econômico. Escalone leituras especulares, alcance dos reflexos e quantidade de partículas nos modos superiores. Garanta o mesmo contraste necessário para jogar em todos os níveis.

## Animação de combate e VFX

Referências de espada definem a leitura por etapa. O ciclo autoral usa apoio dos pés, transferência de peso e rotação visível do tronco. Quadros de passagem podem estender o metal ou o contorno do golpe por instantes. Ataque leve mantém antecipação curta e janela de resposta. Pesado usa compressão, impacto definido e recuperação legível. Preserve pivôs, proporções, armas e desenho do rosto em corpo inteiro.

- Audite Katana e Punhos/Grevas em oito direções. Nos Punhos, a energia acompanha mãos e pés. Na Katana, compare ponta e início do rastro nos quadros de contato. Garanta que recuperação e cancelamentos existentes respeitam a lógica do impacto.
- Ao revisar Normal, Ruptura, Serafim, Deus das Histórias, Ultimate Loki e Lucius, preserve as regras canônicas. Em treino, compare a mesma ação em escala de jogo, quadro a quadro e em velocidade normal. Valide que as ações removidas seguem ausentes.
- Cada efeito precisa de origem, pico e dissipação. Aço usa refletido estreito e choque seco. Impactos dos Punhos concentram fragmentos curtos no contato. Energia divina combina esmeralda com pontos dourados. A assinatura abissal usa escuro e brilho interno. Reduza efeitos quando competirem com o contorno, com ataques inimigos ou com configurações de flashes.
- Repouso e movimento ambiental usam ciclos curtos com variação de fase. Preserve pés fixos no repouso. Mantos, folhas e chamas podem mover-se em pequenas amplitudes independentes. Distinga textura de efeito e animação de lógica de combate.

## HUD e menus

Como base, o HUD atual usa moldura em losango, dois retratos, barras VIDA e SANGUE, Onda do Véu e pistas contextuais. Mantenha hierarquia entre vital, situacional e decoração.

- Dourado discreto nas molduras, preenchimentos com leitura clara, sombra curta e ícones legíveis em escala de jogo. Graduações de transformação podem usar a cor de acento de cada forma e continuam compreensíveis pela forma dos ícones.
- Tipografia em português, labels compactos e redundância mínima. Bronze e ornamento concentram-se em bordas. Verifique números de vida e sangue, estado indisponível, teclado e controle, indicação da arma e habilidades em cooldown. Compare quadros em mapas claros e escuros.
- Preserve fluxos aprovados de seleção de skins, rachaduras e menu pós-campanha. Qualquer novo desenho deve manter a mesma cobertura de estados e foco navegável.

## Critérios do piloto

1. Capturar o mesmo ponto da Rua das Cinzas antes e depois, em 1920×1080, com e sem HUD. Registrar o enquadramento e as opções de render.
2. Exibir caminhada, aterramento nos degraus, troca de direção e uma ação de combate em captura real. Mostrar que chuva e reflexos acompanham a posição do personagem e continuam limitados ao piso úmido.
3. Conferir a leitura de Fabius em frente a pedra clara e sombra, nas duas skins vigentes. Verificar arma, HUD e passagem sob o arco de entrada. Fazer também comparação em escala de cinza.
4. Confirmar colisões, navegação, pontos de interação, portal, save isolado, níveis gráficos e modo de flashes reduzidos. Registrar testes realizados e limitações do piloto.
5. Comparar a 0.5.1 e a candidata nas mesmas condições na RTX 3050 de 6 GB, com exploração e combate separados. Usar aquecimento, percursos reproduzíveis e ordem A/B/B/A. Medir média, 1% low, p95 de frametime, memória residente e VRAM por processo. O alvo de 120 FPS equivale a 8,33 ms por quadro. Usar o mesmo teto e as mesmas opções nos dois lados.
6. Salvar a base e o commit, validar o pacote piloto e apresentar a cena para avaliação. Integrar os outros mapas somente após aprovação do piloto. A entrega final exige a matriz de animação completa, campanha, pós-jogo e validações dos dez mapas.

## Referências de produção

- Direção artística. Os quatro painéis anexados em 20/12/2026 são referência de composição e técnica. Exemplos autorais em produção para a prévia da Rua das Cinzas.
- Base visual no arquivo local review-ge4f, capturas sem-hud.png e depois1.png.
- Fonte técnica local. `DarklightLabCamera.cs`, `DarklightCombatLab.cs`, `DarklightCampaignMinimalHUD.cs`, `DarklightAtmosphereController.cs` e `ApprovedMaps/01/MapData.json`.

## Proposta para a Rua das Cinzas

A passagem entre as duas vigílias é o eixo da cena. A hera verde marca a esquerda e as folhas rubras, a direita. O ácer e o relicário quebrado recortam as bordas da rua. Deixar o centro de pedra livre para ler pés, lâminas e impactos. Repetir o metal envelhecido das ogivas nos terminais das barras.

O atlas Cinzas06 contém quatro células de 627 × 627. As vigílias têm 5,25 unidades de altura, o ácer 5,15 e o arco 4,65. Cada elemento usa a mesma textura, com ordenação própria, sem nova colisão. Avaliar primeiro a leitura das bases, o encaixe com as tochas e a silhueta contra a chuva. Se aprovado, produzir conjuntos específicos de cada região respeitando os mesmos limites de contraste e de custo.

A documentação de [grade de pixels](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/2d-pixelperfect-ref.html) e [luzes 2D](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/2DLightProperties.html) orienta os testes de escala e relevo. A implementação reaproveita o shader do projeto.
[Atlas do piloto](../../Assets/Darklight/Resources/Darklight/Rendering/Cinzas06.png)
