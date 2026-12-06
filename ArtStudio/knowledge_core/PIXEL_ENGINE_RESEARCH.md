# PIXEL ENGINE — research and implementation (2026-12-06)
Scope: isolated ArtStudio branch. No Unity writes/builds, no paid APIs. User's classic pixel-art prompt is now an executable contract, not just prompt text.
## Profiles
Classic: 16/24/32/48/64/96/128/256 square pixels, shared visible RGB palette 2–16, alpha threshold, same transform per entire sheet, row-major clips, padding, PNG frames, PNG sheet, GIF per row, APNG lossless preview, GPL palette, JSON and README. Integer reductions use visible-color block voting; arbitrary ratios use nearest sampling. This is not inferred native grid reconstruction or semantic pose detection.
DARKLIGHT: exact 488/976, 4x2, eight frames of ONE clip; original RGBA preserved when background cleanup disabled, zero padding because existing consumer expects fixed grid; no forced quantization. PPU 136/272, pivot 0.5/0.139344. No automatic anatomical alignment or approval. No fake upscaling low-res output.
## Primary research
- https://learn-anything.xyz/ and /art, /design reviewed. Directory for learning, not a neural training engine. Design index includes Pixelorama. Use primary sources for details.
- https://lospec.com/pixel-art-tutorials/author/pedro-medeiros — walk cycles, planning, secondary motion, FX. Review full-size and actual-size, separate wind-up/active/recovery, avoid idle copies.
- https://www.pixellab.ai/docs/tools/animate-with-skeleton — pose guidance; same-direction reference; proprietary hosted service, not a dependency.
- https://github.com/alanfrigo/pixel-studio — local-first pipeline; grid detection, deterministic palette, content-addressed artifacts. Implemented shared palette and exact grid, not their full system.
- https://github.com/kenyonxu/pixel-game-kit — MIT Rust/WASM grid inference, dominant resampling, palette lock and OKLab. Candidate for native-grid inference benchmark, not currently installed.
- https://github.com/skulitom/Pixelbolt — MIT deterministic recipe renderer, editable VFX, tiles, animations, MCP/CLI and validation. Candidate for optional offline module; not a neural generator and not a replacement for canonical hand-drawn poses.
- https://github.com/brunocpf/spritekiln — local workflows for Klein 4B + pixel LoRA, rotations and walking, model-free normal maps and pixel cleanup. Full video workflows recommend ~24GB VRAM, so no Wan14B downloads.
- https://aseprite.org/docs/sprite-sheet/ and https://docs.unity3d.com/es/current/Manual/class-SpriteAtlas.html — consistent slicing, padding for general assets, no changes to canonical bank.
- https://huggingface.co/blog/black-forest-labs/flux-2-klein-lora — style captions, pixel LoRA, base vs distilled. Exclusive DARKLIGHT weights not trained; keep LoRA opt-in and benchmark.
## Current functionality
pixel_engine.py and /pixel-engine: import+compile, shared palette, alpha, grid checks, duplicate/edge/empty warnings, loop pixel differences, row preview, ZIP. Experimental single-call 1024x512 4x2 FLUX sheet for Classic, retains raw. Actual GPU geometry and artistic output unverified; mock test validates request contract only. Existing FORGE/JARVIS remains available. Structural pass is not art approval; cannot establish identity, native pixel grid, contact feet, hitbox or animation physics. 
## Next research benchmarks, ranked
1. Same approved master in the correct direction, reference-conditioned generation, fixed seed sweep, compare no-LoRA vs public pixel LoRA and Base vs Distilled. Record native size, elapsed, VRAM, prompt, model hash and visual acceptance. Do not compare with different seed/prompt.
2. Pixel Game Kit or unfake.js native grid detection vs integer block compiler, fixed reference palette and outline review. Do not force downsampling detailed Darklight.
3. Pixelbolt recipe generation for environment tiles, props and VFX; validate license and render real examples before adding to UI. Keep body complete; no cutout assembly as final Darklight pose.
4. Pose control: use existing approved directional art and explicit keyframes. OpenPose/ControlNet via compact alternative only after measuring disk/VRAM; no assumption FLUX ref-image equals actual pose ControlNet. 
5. Lightweight CPU rembg segmentation benchmark, preserve enclosed whites and fine VFX; no blind erasure. 
6. Exclusive style LoRA after rights-cleared dataset and actual training capacity measured; no public upload of weights by default. 
## Acceptance benchmark
Classic: exact grid, <=16 visible colors shared, transparent edges, all intended frames, no repeated frame unless deliberate hold, manual native-size clarity/identity/pose check. DARKLIGHT: approved Idle8 anchor, whole silhouettes, asymmetry, scale uniform, 8 directions, hand/grip, secondary motion and VFX separated; visual target 90/100 rubric, not an automated score. Compare 3 assets (character, weapon, magic) and two clips (idle/walk or attack) to approved references. Record failed cases. No claim of best generator on web without controlled comparison.
