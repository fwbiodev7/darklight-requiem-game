# Piloto conceitual ambiental — Observatório Vespera

Produzido e revisado em 25/12/2026, fora de Assets, na worktree `veil065`. A candidata é um estudo visual estático de uma câmara do mapa 06. Não foi integrada, importada ou testada na Unity.

## Fontes preservadas

| Arquivo em ArtSources/Veil065/World | Origem e função |
|---|---|
| map06-gameplay-source.png | Cópia integral de Website/dist/assets/map6.png. Captura real com HUD e identificação Observatório Vespera / Cap 6. Base de enquadramento, proporção e colocação dos instrumentos. A versão da build dessa captura não está confirmada |
| map06-approved-architecture.png | Cópia integral de Assets/Darklight/Resources/Darklight/ApprovedMaps/06/Map.png. Arquitetura vigente consultada para revisão. O mapa inteiro e a captura de gameplay têm composições diferentes |
| reference05-torches.jpeg | WhatsApp Image 2026-12-25 at 1.47.43 PM (2).jpeg. Contraste entre tochas quentes e sombra fria. O personagem dessa referência não foi reproduzido |
| reference06-interior.jpeg | WhatsApp Image 2026-12-25 at 1.47.43 PM (1).jpeg. Materiais, objetos funcionais, manuscritos e luz local de um interior |
| reference07-monument.jpeg | WhatsApp Image 2026-12-25 at 1.47.43 PM.jpeg. Hierarquia arquitetônica e contenção de pontos focais. A figura central não foi reproduzida |

O manifesto `sources-sha256.json` registra SHA-256 e tamanhos das cópias, do prompt e da candidata. As referências foram fornecidas pelo usuário para estudo interno. Não foi verificada licença de redistribuição dessas referências.

## Geração

Ferramenta integrada `image_gen`, chamada única com as cinco imagens efetivamente anexadas como referências. Prompt integral preservado em `ArtSources/Veil065/World/prompt.txt`. Foram aplicadas as skills `imagegen`, `segredo-varginha-pixelart` e `darklight-gothic-eclipse`, com a arte e a direção atuais de Darklight prevalecendo sobre o estilo do projeto Varginha.

A candidata `map06-concept-candidate-v01.png` apresenta o ambiente sem personagem ou HUD. A captura original tem 1280×720 e foi preservada integralmente. O tamanho nativo gerado é 1672×941. Nenhum redimensionamento, recorte, montagem ou pós-processamento foi aplicado. O pacote local ocupa aproximadamente 6,9 MB, dentro do limite de 100 MB.

## Revisão visual da figura inteira

| Critério | Observação |
|---|---|
| Enquadramento e identidade | Câmara circular, vazio azul-violeta, biblioteca, carta celeste ao norte, telescópio diagonal à esquerda, armilar central, pequena cúpula azul à direita e estandartes vermelhos continuam reconhecíveis |
| Materiais e iluminação | Pedra azul-acinzentada e bronze com arestas legíveis. Chamas têm fontes localizadas, sem névoa global ou bloom que apague o piso. Contraste mais forte que na captura original |
| Narrativa ambiental | Livro aberto na mesa à esquerda e mapas no móvel à direita dão função à biblioteca. Esses detalhes são propostas, sem gatilhos narrativos implementados |
| Personagens protegidos | Nenhum personagem gerado. Fabius, Lucius, formas e pivôs permanecem fora desta candidata |
| Divergências | Alterações nos anéis do armilar, detalhes dos pilares, quantidade/disposição das chamas e padrões da alvenaria. Pequenos suportes e ornamentos foram reinterpretados. A diferença entre o layout da captura histórica e ApprovedMaps/06 impede tratá-la como substituição do mapa atual |
| Pixel art e escala | Contornos e grupos de pixels são claros na visão geral. O nível de detalhe e a escala nativa divergem da captura. A imagem não atende ao contrato de tile ou folha de produção e exige trabalho específico antes de qualquer uso no jogo |
| Movimento e custo | Imagem estática. Vento, oclusão, partículas animadas, colisão e desempenho não foram medidos |

Resultado da revisão — útil para discutir materiais, fontes de luz e objetos de observação. Mantida como candidata conceitual. Reprovada para integração direta em Assets pela divergência arquitetônica e de escala. Não há aprovação humana registrada.

## Próximo passo exato

Obter uma captura atual do Observatório usando ApprovedMaps/06, com save isolado e silêncio, no enquadramento que será polido. Comparar com a composição inteira vigente e reutilizar a mesma câmera em geração posterior. Aplicar apenas detalhes ambientais locais e conservar pedra, armilar, rotas, luzes e escala originais. O mapa não recebeu alteração nesta frente.
