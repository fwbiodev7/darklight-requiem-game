# DARKLIGHT: REQUIEM — animação e contato de espada

10/12/2026. Guia de produção para o Combate 2.0. O anexo de Slynyrd é material didático. A [Espada Mística aprovada](References/UltimateLokiSword20261210/Espada-Mistica-Ultimate-Loki.png) pertence exclusivamente ao Ultimate Loki. Preserve as 40 poses de Leve1 aprovadas, os atlas e as referências anteriores. Normal e Ruptura Arcana seguem com suas armas canônicas. Preserve os pivôs protegidos de Fabius Normal.

## Decisão visual do Ultimate Loki

O Idle8 reanexado pelo usuário é idêntico, byte a byte, ao [Idle8 carregado pelo jogo](../../Assets/Darklight/Resources/Darklight/FabiusStories/FabiusStoriesV3_UltimateLoki_Idle8.png). SHA-256: `0183839CC1AFE26DB491F3712C0C4323D2F73E3CEDDEB48F8D42F7CB55E8C2D2`. Ele define rosto, olhos verdes, volume e corte do cabelo, chifres, proporções, escala, traje e capa escura com veios dourados em oito vistas. A primeira candidata de ataque com a Espada Mística foi reprovada e permanece fora dos Assets. O Idle8 e as 40 poses já aprovadas seguem como base. A ficha da espada é referência do equipamento exclusivo e tem aprovação distinta de qualquer sprite que a use.

### Escala e apoio na caminhada do Ultimate Loki

Use as folhas existentes `FabiusStoriesV3_UltimateLoki_Walk_E`, `Walk_W` e `Walk_S` em conjunto com o Idle8. Em células de 976 px e 272 PPU, a silhueta com alpha ≥ 128 mede 535–551 px no Leste, 564–570 px no Oeste e 572–583 px no Sul. Esses intervalos descrevem as poses existentes, incluindo chifres e possíveis extensões da roupa ou da arma. Use-os como conferência de escala, com o mesmo pivô e chão.

O Leste desarmado inicial foi reprovado pelo usuário por pernas alongadas. A comparação de figuras inteiras à mesma altura deixa visíveis a passada mais aberta e o joelho levantado nas poses de passagem. Para a correção, compare Leste com Leste nas mesmas fases, verificando altura do quadril, curvatura dos joelhos, comprimento aparente das coxas e canelas e tamanho das botas. PPU e proporções internas são verificados separadamente. Redesenhe a figura inteira seguindo o Idle8 para identidade e a caminhada existente para escala, apoio e ritmo.

## Leitura da referência

O painel mostra guarda equilibrada, antecipação, aceleração com smear, contato, continuação, recuperação e um pequeno overshoot na volta à guarda. O segundo momento do arco muda a posição e a extensão da faixa para indicar que a lâmina continua a viajar. Os rótulos de 50 e 100 ms ensinam contraste de duração. No jogo, as janelas reais do ataque e a leitura na câmera determinam os tempos.

```text
Entrada → apoio e antecipação → lâmina cruza o alvo → continuação → guarda / próximo golpe
         └──── startup ───────┘ └──── active ────┘ └────────── recovery ─────────────┘
                                    ↑ dano, reação e hitstop quando houver contato
```

Desenhe primeiro o pé de apoio, a direção dos joelhos e a massa do tronco. A pelve inicia ou acompanha a transferência de peso. O tórax e a cintura escapular conduzem o ombro, o cotovelo regula o raio e o antebraço gira a empunhadura. A mão que empunha mantém continuidade entre pulso, cabo, guarda e lâmina. A mão livre ajuda no equilíbrio. Mostre escorço com a relação entre guarda, mão e ponta e com continuidade nos quadros vizinhos. Faça cabelo e capa seguirem o tronco com atraso. Em um passo intencional, marque quando o pé solta e quando volta a apoiar.

Slynyrd usa smear curto para comunicar velocidade sem exigir um quadro detalhado para cada posição. Mantenha os pontos materiais da lâmina descritos no catálogo mesmo com um arco largo em tela. Ao inspecionar o clipe, desligue o efeito para conferir a figura e a trajetória. No Loki, o núcleo branco-esverdeado e os filamentos esmeralda seguem a ponta, decaem depois da passagem e respeitam a oclusão da capa. A guarda dourada com pontas curvas, as gemas verdes, o cabo escuro trançado e a lâmina reta, escura e luminosa identificam a arma. Preserve rosto, cabelo, chifres, traje, capa e escala do Loki.

## Poses e tempo por categoria

Faixas de protótipo em frames equivalentes a 60 Hz. Use primeiro as janelas configuradas no perfil do jogo. Os valores orientam comparação e revisão, sem alterar balanceamento automaticamente.

| Ação | Startup / active / recovery | Leitura da figura |
|---|---|---|
| Leve horizontal | 5–8 / 3–5 / 6–10 | Ombros giram sobre apoio estável. A ponta atravessa a direção anunciada e continua depois do contato. |
| Diagonal ascendente / descendente | 6–10 / 3–5 / 7–12 | Use alturas de guarda, rotação e destino diferentes. A subida abre o tronco e a descida mostra a carga acima antes de cair. |
| Vertical / pesado | 10–18 / 4–7 / 10–18 | Silhueta de preparação legível, concentração do peso no contato, assentamento visível. |
| Estocada | 6–10 / 3–5 / 7–12 | A ponta progride pelo eixo. A mão percorre o corredor do golpe e o apoio recebe a extensão antes da volta. |
| Giro / deslocamento | 8–14 / 5–9 / 8–14 | Mostre a troca de apoio ou passada. Registre trajetória do corpo e arco da lâmina em coordenadas distintas. |
| Aéreo | 5–10 / 3–6 / 6–12 | Faça o arco de ataque legível durante a trajetória. Confira a interrupção pelo pouso e o retorno ao movimento. |
| Mágico | 8–16 / 4–8 / 8–14 | Marque quando a lâmina faz contato e quando a magia se desprende. Se o projétil causa dano próprio, dê a ele janela e geometria próprias. |

Nos combos, compare lado a lado a última pose do ataque atual e a primeira pose do próximo. Conserve pé carregado, lado da guarda e momento da capa. Teste buffer, defesa e esquiva nos limites das janelas de cancelamento existentes. A sequência deve aceitar a entrada no tempo devido e concluir sua inércia visual na falha.

## Auditoria no DARKLIGHT

- Ultimate Loki tem 40 poses aprovadas de Leve1 em oito direções. As demais chaves podem usar o fallback Leve1. Uma repetição de silhueta entre ataques pode vir da seleção do catálogo, antes de qualquer problema de desenho.
- A passagem do Leve1 Sul da V3 já foi registrada com a ponta mudando de lado entre antecipação e aceleração. Julgue a continuidade com o pivô e o chão fixos, cotejando o tamanho escorçado e as poses vizinhas. Preserve o quadro aprovado enquanto a alternativa estiver em revisão. [Pesquisa anterior](PESQUISA-KATANA-POS-BUILD-20261205.md)
- O catálogo já aceita base e ponta por quadro ativo. O resolver usa a varredura quando esses pontos existem e recorre à geometria do perfil quando faltam. Audite chave pedida, clipe resolvido e presença das duas marcas para cada combinação. A projeção atual reduz o Y ao plano de jogo. Verifique a relação entre contato aparente e chão nas diagonais antes de calibrar.
- A rajada arcana usa geometria de trajetória compartilhada, com apresentação e acertos em caminhos separados. Verifique origem, avanço e duração sob FPS variável e hitstop, além de paredes e alvos com múltiplos colliders. [Handoff técnico](HANDOFF-ANTIGRAVITY-COMBATE-POS-BUILD-20261205.md)

## Método de produção e aceite

1. Abra a referência oficial da forma e os quadros aprovados da arma. Defina ação, direção, apoio e posição final que liga o combo. Faça um piloto de figuras inteiras, com guarda, antecipação, passagem, contato e recuperação.
2. Revise o piloto com pivô na mesma posição e escala de jogo, primeiro em sequência, depois em loop na cadência do ataque. Confirme olho, cabelo, silhueta, pegada, comprimento aparente coerente, pés e altura do quadril. Corrija figuras completas afetadas e guarde os quadros aprovados.
3. Desdobre nas oito direções com o mesmo tempo de ação e a mesma empunhadura. Revise diagonais e oclusão de vista traseira. Preserve as assimetrias do traje. Registre quais direções usam arte própria e quais ainda usam fallback.
4. Anote base e ponta materiais por pose ativa, projete ao plano físico e varra entre amostras. Cubra alvo no limite, fora da área, na lacuna entre amostras, atrás de parede e com vários colliders. Preserve parry, hitstop por contato, deduplicação e pulsos intencionais.
5. Valide PNG, retângulos, pivôs, PPU, filtro Point, nomes do catálogo e importação. Na Rua das Cinzas, capture começo, contato e dissipação com saves isolados e áudio desativado. Registre separadamente fonte, aprovação, integração, teste e build.

## Referências de produção

- Fundamentos de preparo, smear, contato, overshoot e leitura top-down. [Slynyrd, estudo anexado](https://www.patreon.com/slynyrd/posts/tutorial-17-21489440) · [Ataques corpo a corpo](https://www.slynyrd.com/blog/2018/9/8/pixelblog-9-melee-attacks) · [Ataques top-down](https://www.slynyrd.com/blog/2025/5/23/pixelblog-56-top-down-character-attack-animation)
- Pontos anatômicos para conferir apoio, rotação e continuidade da empunhadura. [OpenStax, ombro e braço](https://openstax.org/books/anatomy-and-physiology-2e/pages/11-5-muscles-of-the-pectoral-girdle-and-upper-limbs) · [OpenStax, quadril e pernas](https://openstax.org/books/anatomy-and-physiology/pages/11-6-appendicular-muscles-of-the-pelvic-girdle-and-lower-limbs)
- Precisão e continuidade de guarda de Vergil, leitura de ameaça e resposta no duelo de Ghost, contraste de velocidade e preparação em Phantom Blade Zero. [Capcom, DMC5 Special Edition](https://blog.playstation.com/2020/09/16/devil-may-cry-5-special-edition-slices-its-way-onto-playstation-5/) · [Sucker Punch](https://blog.playstation.com/2020/06/23/ghost-of-tsushima-mastering-the-katana/) · [S-GAME, entrevista](https://store.epicgames.com/news/phantom-blade-zero-interview-kung-fu-combat-approachability-authentic-wuxia-homage)
- Silhueta, duração e contraste entre corrida e corte em Dead Cells, Hyper Light Drifter e Katana ZERO. Use os trailers como referência de leitura, sem inferir seus tempos internos. [Motion Twin](https://www.youtube.com/watch?v=rUb-6F1TV6M) · [Heart Machine](https://www.youtube.com/watch?v=5nueoJUkv-M) · [Katana ZERO](https://www.youtube.com/watch?v=9TpUyq8Ms1I)
- Diferenciação de peso e arma em Blasphemous 1/2 e de área e compromisso de ação em Hades 1/2. [Blasphemous](https://www.team17.com/games/blasphemous) · [Blasphemous 2](https://www.team17.com/news/blasphemous-2-is-out-now-on-pc-and-consoles) · [Hades](https://www.supergiantgames.com/games/hades/) · [Hades II](https://www.supergiantgames.com/games/hades-ii/)
