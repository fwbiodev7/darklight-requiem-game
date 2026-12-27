# CHANGELOG — 0.6.5.1-pre (Gothic Eclipse HD 2.5 · Shadow & Reflection Polish)

**Data:** 26/12/2026  
**Branch:** `codex/veil065`  
**Build:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.5.1-pre\Windows\DarklightRequiem.exe`

## Mudanças incluídas
- **Ultimate Loki limpo:** removida lavagem/aura verde sobre o personagem; mantidas apenas as partículas, preservando preto/dourado originais (`e0d9715d`).
- **Gothic Eclipse HD 2.5 — Reactive Lighting:** rim light direcional quantizada em pixel art, specular *Blinn-Phong* por material (metal, pedra molhada, tecido/folhagem) e brilho direcional dourado nos detalhes do Ultimate Loki (`goldMask`) (`11a14744` + `0.6.5.1`).
- **Sombras dinâmicas:** `DarklightRemaster.ShadowDirection` ajusta comprimento (`0,36–0,96`) e opacidade (`0,78–1,12`) conforme proximidade/intensidade da luz local mais forte.
- **Reatividade ambiental:** tochas, lanternas, braseiros e cristais respondem sutilmente a impactos próximos (desligado com `ReducedFlashes`).
- **Rajada Arcana:** espelhamento horizontal via UV na direção esquerda e validação de âncora da palma/escudo.
- **Defesa com Runas (`Q`):** segurar `Q` mantém a defesa e o escudo abertos continuamente até soltar (`parryHeld`), preservando `PerfectParry` (`0,14 s`) e duração mínima (`0,26 s`).

## Validação & Métricas Reais (1920×1080, D3D11, RTX 3050 6 GB)
- **PlayMode `Veil065UltimateLokiCombatCaptures`:** `1/1` aprovado (`0` falhas, `0` ignorados).
- **Benchmark standalone 20 cenários:**
  - Exploração: **`249,21 FPS`** médios | **1% Low:** `146,04 FPS` | **p95:** `4,66–5,72 ms`.
  - Combate: **`224,19 FPS`** médios | **1% Low:** `120,58 FPS` | **p95:** `5,23–6,94 ms`.
  - Rua das Cinzas (`M01-exp`): **`213,1 FPS`** | **1% Low:** `120,1 FPS` | **p95:** `5,72 ms` | **GPU:** `4,17 ms`.
  - RAM (Working Set pico): **`490,0 MiB`** | VRAM dedicada (PDH pico): **`725,2 MiB`**.
  - Saves pessoais preservados: **`True`**.
- **294/294 normal maps BC5** e **`StoriesRunes065.png`** preservados intactos.
