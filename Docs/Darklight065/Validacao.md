# Validação de integração · 26/12/2026

Revisão 6c14833c em codex/veil065. [Abrir atlas e capturas](../../Website/previa065.html#atlas). Apenas local.

## O que mudou

- 531b5f4e migra as conquistas e preserva o histórico de capítulos. [Lista e condições](Conquistas.md).
- edf429ab liga ao PixelFX oito folhas de 12 quadros. [Evolução das formas](../../ArtSources/Veil065/Effects/ascensao.gif) e [santuário](../../ArtSources/Veil065/Effects/santuario.gif) são prévias das folhas. O indicador usa textos conforme o resultado da gravação síncrona. O estado em curso pode terminar antes de um frame. Sons de selo e ascensão são efeitos sintetizados originais no diretor existente, sem reprodução nesta sessão.
- 00d0cdc7 traz [24 efeitos ambientais](Ambiente.md) e [12 vestígios](Ecos.md). 6c14833c evita usar SafeSpawn em cada posição hipotética de descoberta. Cada candidato passa pelo mesmo teste geométrico do mapa antes de receber uma pontuação. A primeira versão interrompia a carga de regiões ao consultar pontos sem saída.
- [Rajada em jogo](../../Website/atlas065/burst.gif) e [defesa em jogo](../../Website/atlas065/ward.gif) usam os sprites preexistentes, em sequência controlada a 30 Hz, sem adversário garantido no ponto de contato. Não validam por si sós colisões em oito direções.
- Nenhuma modificação rastreada em FabiusStories, ApprovedMaps, NormalMaps ou MP3. A folha rejeitada de raio diagonal e seu GIF foram retirados. Nenhum estudo de personagem foi usado para substituir as poses originais.

## Evidência local

|XML na pasta work externa|Resultado|Escopo|
|---|---|---|
|save-065a.xml|39 de 47|Oito importações redimensionadas para 256×256. Ajustado nPOTScale para manter 256×192.|
|save-065b.xml|48 de 48|Desafios, migração, bindings, grade de efeitos.|
|map8-065a.xml|5 de 7|Chamada de ataque e encontro legado de Seraphine divergiam do código vigente.|
|probe065d.xml|1 de 9|Falha de posicionamento das descobertas.|
|probe065e.xml|9 de 9|Dez mapas, combate, captura, atmosfera, rotas, encontro legado e recuperação após falha de gravação.|
|edit065f.xml|46 de 46|Desafios, saves, catálogo de ecos, efeitos e HD.|

Os filtros se sobrepõem. Não somar passagens para obter cobertura total. PlayMode foi executado com silêncio e armazenamento isolado. A falha de gravação é induzida criando uma pasta no lugar do temporário do perfil de teste. O teste exige manutenção dos bytes anteriores, aviso de falha e sucesso após a remoção do obstáculo. Os dois testes antigos de recursos MP3 não entraram nos filtros.

## Arte e pendências

Estudos de composição de [01–04](ArteInicio.md), [05](Jardim.md), [06](ArteMundo.md) e [07–10](ArteFinal.md) não substituem os fundos aprovados. Escala e geometria divergiram. As capturas de entrada são reais. As pranchas conceituais ficam separadas da versão jogável. Para movimentos de personagem usar só as referências canônicas de cada ação e direção. [Decisão de descarte](Rajada.md).

Continuam pendentes homologação das interações nos doze pontos, inspeção em todas as direções, campanha completa, validação no executável, revisão humana, trailer e build distribuível. Não há certificação de 120 FPS. Não publicar.
