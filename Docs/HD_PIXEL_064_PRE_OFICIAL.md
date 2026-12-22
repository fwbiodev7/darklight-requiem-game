# Darklight: Requiem — Pré-Oficial 0.6.4 (HD Pixel Evolution 1.0)

**Base estável preservada:** Pré-Oficial 0.6.3 (`853c91a9`) — `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.3-pre`
**Worktree isolada 0.6.4:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\hd-pixel-064` (branch `feat/hd-pixel-evolution-064`)

## 1. Normal Map Pipeline (`spritefusion-sprite-normals`)

- **Ferramenta open source integrada:** https://github.com/Hugo-Dz/spritefusion-sprite-normals
- **Licença preservada:** MIT License (© 2026 Hugo Duprez) em `Tools/SpriteNormals/LICENSE-spritefusion-sprite-normals.txt` e `Tools/SpriteNormals/NOTICE.md`.
- **Implementação:** `Tools/SpriteNormals/spritefusion_normals.py` (port fiel em Python/NumPy do algoritmo exato: EDT parabólico separável, bevel logarítmico, Gaussian separável + masked Gaussian em Oklab lightness, Sobel 3x3 normalizado, OpenGL tangent-space, processamento independente por componente conectado e por célula `--frame-size WxH`). Suporta binário nativo Rust automaticamente via `--use-native` caso `rustc`/`cargo` seja instalado futuramente.
- **Automação:** `Tools/SpriteNormals/generate_darklight_normals.py` gera texturas secundárias em `Assets/Darklight/Resources/Darklight/NormalMaps/` **sem sobrescrever nenhum asset original**, e valida dimensões, canal alfa idêntico, comprimento unitário das normais e completude das 8 direções em `manifest.json`.
- **Integração Unity / URP 2D:**
  - `Assets/Darklight/Editor/DarklightNormalMapImporter.cs` importa os mapas como dados lineares (`sRGB = false`, `FilterMode.Point`, `mipmapEnabled = false`, sem compressão).
  - `Assets/Darklight/Runtime/World/DarklightNormalMapRegistry.cs` mantém índice e cache em memória.
  - `Assets/Darklight/Art/Remaster/RemasterSpriteLit.shader` expõe `_DLNormalMap`, `_UseNormalMap` (default `0`, preservando comportamento 0.6.3 quando ausente/desligado) e `_NormalStrength`, respeitando `unity_SpriteProps.xy` (`flipX`/`flipY`) para animações nas 8 direções.

## 2. HD Pixel Rendering — Laboratório Mapa 08

- **Escopo estrito:** As novas camadas atmosféricas HD-2D estão ativas **apenas no Mapa 08 (`chapter == 7`)** em `DarklightMap08DepthPilot.cs` até aprovação visual; os demais 9 mapas mantêm a apresentação exata da 0.6.3.
- **Adições no Mapa 08:**
  - Feixe direcional do Gothic Eclipse (`GothicEclipseShaftHD`) com banding pixel-stepped (`FilterMode.Point`).
  - Camada intermediária de névoa em profundidade (`AbyssMistMidHD`) com parallax sutil.
  - Reflexo/brilho sutil no piso de obsidiana (`ObsidianReflectionHD`).
- **Nitidez preservada:** `AntialiasingMode.None`, `FilterMode.Point`, sem aumento de bloom/desfoque/saturação.

## 3. Ultimate Loki Power Evolution (`Deus das Histórias` / `Tecelão do Véu`)

- **Iluminação dinâmica esmeralda:** Em `DarklightRemaster.cs`, quando `EquippedCosmetic == 1` e `form == 2`, a `weaponLight` passa de carmesim para esmeralda (`UltimateLokiEmerald = (0.14, 0.96, 0.56)`), com pulso suave (respeitando `ReducedFlashes`) e raio ampliado (`4.6`) para interagir com as superfícies normal-mapped ao redor.
- **Aura corporal:** Em `DarklightSmallTransformationAura.cs`, Ultimate Loki renderiza **6 fios temporais esmeralda** e **7 fragmentos rúnicos** orbitando o corpo no mesmo mesh dinâmico (sem GameObjects extras nem sobreposição de partículas).
- **Transformação e impactos:** Em `DarklightCombatTrail.StoriesMagic.cs`, a faixa de revelação e o disparo arcano em `form == 2` emitem `ContactLight` esmeralda sincronizada com os efeitos PixelFX existentes.
- **Equilíbrio e responsividade:** Nenhum tempo de ataque, hitbox, cooldown ou dano foi alterado.

## 4. Opções Gráficas Escaláveis e Meta 120 FPS (1080p / RTX 3050 6 GB)

Expostas em **Opções → Vídeo / Gráficos** (`DarklightCampaignSettings.cs` + `DarklightRemaster.cs`):

| Opção | Chave `PlayerPrefs` | Padrão | Escalabilidade |
| --- | --- | --- | --- |
| Normal Maps (HD Pixel) | `Darklight.NormalMaps` | ON em ALTA/ULTRA, OFF em BAIXA/MÉDIA | Desativa leitura de textura secundária instantaneamente |
| Força do Relevo | `Darklight.NormalStrength` | `100%` (`0%`–`150%`) | Ajuste fino de intensidade do relevo |
| HD Pixel (Mapa 08) | `Darklight.HdPixel` | ON em MÉDIA/ALTA/ULTRA | Rollback instantâneo das camadas HD-2D do Mapa 08 |

O pipeline mantém `LightRenderTextureScale = 0.5`, sem MSAA, sem passes full-screen extras, garantindo baixo custo de GPU/VRAM para o alvo de **120 FPS em 1080p na RTX 3050**.

## 5. Rollback

1. **Via menu:** Opções → Vídeo / Gráficos → desativar `NORMAL MAPS` e `HD PIXEL (MAPA 08)`.
2. **Via build:** A build `0.6.3-pre` permanece intacta em `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.3-pre`.
