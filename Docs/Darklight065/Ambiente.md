# Ambiente animado 0.6.5

24 motivos autorais, oito quadros de 16 × 16 por motivo. Folha RGBA 128 × 448 com as 32 estampas legadas preservadas nos 64 pixels inferiores. Fonte e gerador em ArtSources/Veil065/Environment. Catálogo abrange folhas, vagalumes, borboletas, pétalas, sementes, poeira, pedras, cinzas, tecido, teia/vegetação, fogo, brasa, fumaça, faísca, oscilação luminosa, gotas/respingos, ondas, corrente, chuva, umidade, runas, fragmentos, esmeralda e rastro.

Inspeção visual da contact sheet realizada. QA estrutural registra oito quadros distintos em cada efeito, total de 192 quadros, conteúdo não vazio e borda transparente. Arquivo qa.json contém 24 grupos de oito quadros. PNG integrado no atlas existente de PixelFX, Point, sem mipmaps e sem redimensionamento NPOT.

LivingParticles mantém capacidade 96 e densidades 0/24/54/96. Reutiliza um material com três meshes e índices prealocados para superfície, plano intermediário e ar. UV avança por idade. Fontes usam luminárias e foreground do MapData. Vento global desloca motivos livres. Reação aos passos respeita material da superfície. Emissores afastados da câmera são ignorados. Redução de flashes evita oscilação adicional. O atlas Resources compartilhado não é destruído no descarte.

Permanecem pendentes compilação, PlayMode, comparação visual nas dez regiões, custo de três submissões e ordenação contra o jogador. Âncoras adicionais de tecido e corrente foram propostas pelo agente anterior e precisam de confirmação nas capturas atuais. Sem certificação de desempenho ou de oclusão. Nenhum personagem, pivô ou normal map foi alterado.
