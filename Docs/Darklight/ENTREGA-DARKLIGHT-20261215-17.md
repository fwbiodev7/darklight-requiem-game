# DARKLIGHT: REQUIEM — entrega de 15 a 17 de dezembro

Objetivo até **15/12**: um candidato Windows x64 reproduzível, com a Rua das Cinzas funcionando, Combate 2.0 validado e Ultimate Loki com a Espada Mística. Até **17/12 às 12h07 de Brasília**: corrigir bloqueadores, registrar a aprovação da build e publicar o escopo autorizado na main. A data também é a referência para preservar a retomada fora do Plus.

## Estado conferido em 10/12

- A build incremental anterior abriu na Rua das Cinzas. Ela inclui a versão anterior do combate e as caminhadas S/E da Ruptura. Ela precede as novas folhas do Ultimate Loki e as caminhadas Normal S/E.
- Os recibos PlayMode `reach-and-walls.xml`, `visual-green.xml` e `walk-ruptura.xml` registram um teste aprovado cada. Cobrem alcance/parede, apresentação e caminhada da Ruptura, respectivamente. Há falhas históricas em `baseline.xml` e `combat-green.xml`. Cruzar teste, código e build antes de tratar essas falhas como atuais.
- A caminhada com Espada Mística e o especial Time Severance foram importados em oito direções. Os 128 quadros têm margens transparentes. O EditMode direcionado passou 8/8, com pico de 0,55 GB no modo sem interface. As 40 poses de Leve1 são a referência preservada. Dano e morte novos do Loki seguem como pendência até haver folhas aprovadas e importadas.
- Lacunas restantes incluem caminhadas de punhos em mais direções, consistência de reações direcionais e validação de Lucius 2.0. A matriz original lista cada banco e direção.
- O laboratório de arte tem relatório, dois MCPs configurados para inspeção e ensaio local de VRAM. O gerador local ainda fica abaixo do padrão visual exigido para sprites centrais.

## Caminho crítico

| Prazo | Entrega | Critério de saída |
|---|---|---|
| 10–11/12 | Integrar Espada Mística e fechar verificação do Combate 2.0 na Rua das Cinzas | Repouso e caminhada em oito direções, especial exibido no quadro ativo, carga e rajada consistentes contra alvo, fora de alcance e diante de parede. Sem regressão de ataque leve ou save. |
| 12–13/12 | Priorizar lacunas de arte perceptíveis no jogo | Caminhadas de punhos em lotes de ao menos duas direções. Dano, morte e retomada após esquiva do Loki. Validar em jogo. Manter fallback seguro para direções ainda sem fonte aprovada. |
| 14/12 | Lucius 2.0 após o Combate 2.0 | Validar entrada, telegráficos, colisões, transições de fase, derrota e retorno ao fluxo de campanha. Usar o banco atual e o mesmo save isolado. |
| 15/12 | Candidato Windows x64 | Abre do zero, carrega save isolado, atravessa Rua das Cinzas, completa uma luta representativa e retorna ao ponto de controle. Entregar executável e recibos. |
| 16–17/12 | Correções que bloqueiam a entrega, checkpoint e publicação | Uma build final, instrução de abertura e lista objetiva do que falta. Commit/push do código, docs e artes pertinentes quando atingir o limiar autorizado de 10% restante ou houver ordem expressa de entrega. |

O recorte viável para o prazo é essa build jogável. Concluir todas as reações em oito direções de todas as formas e finalizar a campanha inteira exigem um inventário e validação mais amplos. Se um lote estourar prazo, preservar o fallback que já passou por teste e fechar a build candidata dentro do intervalo. Um cenário crítico continua sendo uma operação da Unity que atinja o limite de disco. Nesse caso, reutilizar a cópia aquecida, executar um único editor e preservar a build anterior durante o diagnóstico.

A maior economia vem de testar os recursos pelo mesmo caminho usado pela build, corrigir regressões de um lote de cada vez e reutilizar fontes já produzidas. Enquanto o editor valida o Combate 2.0, Mírr, Guardião das Runas, avança em diretório independente.

[Inventário de ações e direções](MATRIZ-COMBATE-ARTE-20261210.md) · [Pipeline artística](DARKLIGHT_ART_PIPELINE_RESEARCH.md)


## Disco e prova desta rodada

- Removidos 218.909.808 bytes de arquivos intermediários idênticos aos da build preservada.
- Removida a réplica local do ZIP de novembro após verificação SHA-256 com o ativo publicado. O download do GitHub preserva o mesmo arquivo. [Release de teste de novembro](https://github.com/fwbiodev7/darklight-requiem-game/releases/tag/teste-20261115)
- Espaço medido após a limpeza: 15.482.359.808 bytes. O cache de 16 GiB da raiz também é o cache da cópia aquecida por junção NTFS. Diretórios de referência, saves e fontes foram preservados.
- Os dois atlas Leve1 foram comparados por SHA-256 com o checkpoint anterior e continuam idênticos.
- O EditMode sem interface validou as oito direções. O PlayMode da rajada já havia passado antes das novas artes. A repetição sem GPU falhou por inicialização de RenderTexture e a repetição Direct3D 11 foi interrompida pelo monitor. A rodada atual não certifica a apresentação visual em gameplay.

## Build incremental

A Unity compilou os scripts e empacotou o conteúdo, com código de saída 0. O executável abriu Distrito do Vinil com save isolado. O parâmetro de mapa era indexado a partir de zero e selecionou o Distrito. A checagem de Rua das Cinzas foi encerrada a pedido do usuário antes de repetir. O EditMode das oito direções passou 8/8.
 
SHA-256 do conteúdo: D11CD38C6F72272989BEDA1B19D8108ED3468E39DA064262B01AD70ED975B239.
SHA-256 da DLL: 23E5C3E3897ED622931C15B3BD7FFBBED5AA8CD730D4475389184619CC0FF0A6.
