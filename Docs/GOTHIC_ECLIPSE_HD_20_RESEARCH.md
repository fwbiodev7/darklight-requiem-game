# Gothic Eclipse HD Rendering 2.0 — Pesquisa Tecnológica e Licenças

**Projeto:** Darklight: Requiem — Pré-Oficial 0.6.4  
**Engine:** Unity `6000.6.0f1` / URP 2D `17.6.0`  
**Alvo:** `1920×1080 @ 120 FPS` (~`8,33 ms`/frame) na **NVIDIA GeForce RTX 3050 6 GB**

---

## Matriz de Repositórios Analisados

| Repositório | Licença | Compatibilidade URP 2D / Unity 6 | Decisão | Técnicas Adaptadas |
| --- | --- | --- | --- | --- |
| [Hugo-Dz/spritefusion-sprite-normals](https://github.com/Hugo-Dz/spritefusion-sprite-normals) | **MIT** (© 2026 Hugo Duprez) | Alta (texturas lineares `sRGB=false`) | **Integrado** (`Tools/SpriteNormals/`) | EDT parabólico, bevel logarítmico, Oklab lightness, Sobel 3×3, isolamento por célula `WxH` |
| [jess-hammer/2d-pixel-water-shader](https://github.com/jess-hammer/2d-pixel-water-shader) | **MIT** | Alta (shader HLSL 2D leve) | **Adaptado** | Ondulação pixel-stepped, borda de espuma quantizada, reflexos sem câmera extra |
| [cannoli-cat/stylized-rendering](https://github.com/cannoli-cat/stylized-rendering) | **CC BY 4.0** (Tyler Wolfe; *BlueNoise* CC0) | Média/Alta (conceitos HLSL) | **Adaptado com crédito** | Bandas discretas de luz, controle de contraste sem bloom plástico |
| [bababuyyy/unity-isometric-pixel-pipeline](https://github.com/bababuyyy/unity-isometric-pixel-pipeline) | **MIT** | Alta (conceitos de snap/sombra) | **Adaptado** | Sombras alinhadas ao texel e preservação de nitidez `Point` |
| [matbcontrol/Nitrate](https://github.com/matbcontrol/Nitrate) | **MIT** | Média | **Adaptado** | Matemática econômica de shader e disciplina de alocação zero |
| [schyro/PixelPipeline](https://github.com/schyro/PixelPipeline) | Verificar repo (autor Serkan Yalniz usa MIT em utilitários públicos) | Média (estudo de referência) | **Somente referência conceitual** | Lighting em bandas, rim seletivo, buffer de luz em resolução reduzida |
| [JamesMartinGithub/Pixel-Lighting](https://github.com/JamesMartinGithub/Pixel-Lighting) | Não localizado/não confirmado | — | **Somente referência conceitual** | Conceito de iluminação discreta sobre normal maps 2D |
| [NullTale/GiLight2D](https://github.com/NullTale/GiLight2D) | **MIT** | Experimental (raytracing 2D) | **NÃO integrado na build principal** | Mantido fora da build para proteger o orçamento de `8,33 ms`/frame; substituído por luz indireta analítica (`IndirectBounceHD`) + feixes direcionais |

---

## Avaliação de Compressão BC5 para Normal Maps

- **Antes (RGBA32 descomprimido):** cada planilha `3904×1952` ocupa **~29,1 MB** em VRAM/RAM (`16` planilhas = `~465 MB` se carregadas juntas; `~116 MB` com nosso LRU de 4).
- **Com BC5 (RG linear, sem alfa):** cada planilha `3904×1952` ocupa **~7,6 MB** em VRAM (**economia de ~74%** — 4 planilhas no LRU = `~30,4 MB`).
- **Reconstrução no shader:** `n.xy = raw.rg * 2 - 1; n.z = sqrt(max(0.01, 1.0 - dot(n.xy, n.xy)))`.
- **Fallback automático:** texturas com `alpha`/RGB legado continuam suportadas em `RemasterSpriteLit.shader` através do helper `DecodeSpriteNormal()`.
- **Nota:** como BC5 não armazena canal alfa, a máscara de silhueta continua vindo exclusivamente de `_MainTex.a` (que já preserva a transparência pixel-perfect original).

---

## Créditos e Avisos

- Sprite Fusion Sprite Normals — Copyright (c) 2026 Hugo Duprez (MIT License). Ver `Tools/SpriteNormals/LICENSE-spritefusion-sprite-normals.txt`.
- Conceitos de água pixel art — inspirados em `jess-hammer/2d-pixel-water-shader` (MIT).
- Conceitos de estilização em bandas — inspirados em `cannoli-cat/stylized-rendering` por Tyler Wolfe (CC BY 4.0).
- Conceitos de pipeline isométrico/pixel — inspirados em `bababuyyy/unity-isometric-pixel-pipeline` (MIT) e `matbcontrol/Nitrate` (MIT).
