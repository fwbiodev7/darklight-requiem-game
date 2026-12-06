# DARKLIGHT Knowledge Core — Art Knowledge (`ART_KNOWLEDGE.md`)

> **Última atualização:** 2026-12-06 | **Integração:** Complementa `DARKLIGHT_ART_BIBLE.md` sem contradições. O cânone aprovado pelo criador tem prioridade absoluta sobre qualquer referência externa.

## 1. Fundamentos de Pixel Art Aplicados ao DARKLIGHT
- **Pixels Quadrados e Nitidez (`FilterMode.Point`):** Sprites no Unity usam filtragem *Point* sem mipmaps (`mipmapCount = 1`). Qualquer suavização bilinear ou *blur* global destrói a leitura em `WorldVisualScale = 1.325f`.
- **Contornos Seletivos (*Sel-out*) e Silhueta:** Contorno externo escuro (`#120E0B`–`#28201C`) separa o personagem de mapas góticos escuros (`ApprovedMaps/01`); contornos internos usam tons mais escuros do próprio material (ex.: dobra da capa verde-escura ou borda dourada).
- **Evitar *Pillow Shading* e *Mixels*:** A luz principal vem de cima/frente-superior; volumes (ombreiras, chifres dourados, pregas da calça cargo) devem ter rampa clara → média → sombra → oclusão.
- **8 Direções Reais (`S, SW, W, NW, N, NE, E, SE`):** Assimetrias (capa, franja, coldre, mão dominante, espada) nunca devem ser espelhadas mecanicamente.

## 2. Teoria das Cores e Materiais por Personagem
- **Fabius — Normal:** Pele `[246, 174, 130]`, olhos vermelho-escuros (`#C40814` / `#5A0000`), cabelo castanho escuro canônico.
- **Fabius — Ultimate Loki (Skin Deus das Histórias):**
  - Chifres/elmo/braceletes: Ouro envelhecido com brilho especular quente (`#F5D27A` → `#C89838` → `#5E4212`).
  - Traje: Carvão/ameixa escuro (`#1F1B20` → `#3A3238`), nunca tingido de vermelho/azul.
  - Capa: Verde-musgo quase preto (`#1B241E` → `#2B382D`) com borda e veios/fissuras douradas luminosas.
  - Olhos: Verde-esmeralda brilhante.
- **Lucius:** Normal e Arconte (cabelo prateado curto, olhos azuis, sobretudo preto/azul).
- **Lady (`LadySupport`):** Sobretudo vinho com cruzes douradas, livro azul na mão esquerda, pistola prateada na direita.
