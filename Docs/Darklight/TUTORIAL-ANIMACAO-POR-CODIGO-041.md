# Animar um sprite inteiro por código no Darklight

## 1. Parta da arte aprovada
Use uma pose completa por direção. Para Ultimate Loki, abra DarklightStoriesBank.cs e procure RigMantle. A função distribui 25 × 25 pontos sobre o retângulo do sprite, formando 24 × 24 quadrados. Cada quadrado tem dois triângulos. Os 625 pontos continuam mostrando uma única figura. Converta cada posição em pixels para unidades locais subtraindo o pivô e dividindo pelos pixels por unidade. Calcule as UVs pelo retângulo original dentro da textura. Use filtro Point e preserve o pivô.

## 2. Separe movimento do combate
DarklightCharacterView.PresentMantle envia a fase pelo MaterialPropertyBlock. A malha é preparada ao criar o sprite, sem reconstrução a cada quadro. Exemplo de respiração com período de três segundos em C#:

    float fase = Mathf.Repeat(clock, 3f) * (2f * Mathf.PI / 3f);
    float peito = .014f * (1 - Mathf.Cos(fase));
    float capa = .043f * Mathf.Sin(fase - .95f);

Em zero e três segundos o movimento se encontra. O atraso da capa evita que todo o corpo se mova junto. Leia o bloco de propriedades existente, atualize somente as chaves necessárias e aplique de volta. Na saída do repouso, zere os parâmetros antes da pose de ataque. Trabalhe no tempo do jogo para respeitar a pausa.

## 3. Use os pés como âncora
Em RemasterSpriteLit.shader, acompanhe _MantleMotion, _MantleOrigin e _IdleBreath. Em uma grade densa, aumente o peso gradualmente acima do quadril. Em uma figura retangular simples, prefira uma escala afim com origem nos pés. Por exemplo, y *= 1 + respiracao deixa y igual a zero fixo. Aplique apenas na apresentação. Mantenha colisores, posição de mundo e IA independentes da respiração.

## 4. Aplique ao ataque
Em DarklightStoriesBank.Actions.cs, CutStance calcula o preparo, a transferência de peso e a recuperação a partir de PresentationTime. CutTip fornece a trajetória da lâmina ao rastro. Ajuste as posições separadamente por direção. Preserve os quadros completos nos quais o braço e a espada mudam de lado. Para desacelerar, CombatModel.Tick conserva o tempo até o contato e aplica 94% da velocidade ao trecho restante. Alterar apenas a exibição deixaria a hitbox fora de fase.

## 5. Confira no jogo
Compare início, metade e fim de dois ciclos em S, SW, W, NW, N, NE, E e SE. Observe sola, linha do chão, altura dos olhos, fechos da capa e ponta da lâmina. Teste virar, caminhar, parar, atacar, sofrer dano e retornar ao repouso. Confira se a sombra acompanha o tronco e se o estado anterior deixou algum deslocamento. Execute DarklightIdleFrameTimingTests e DarklightStoriesLightIdentityTests. Revise as capturas no tamanho de jogo antes de aceitar a alteração.

Referências de leitura e movimento secundário em [Riot Games](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) e [Epic Games](https://dev.epicgames.com/documentation/unreal-engine/creating-dynamic-animations-in-unreal-engine).
