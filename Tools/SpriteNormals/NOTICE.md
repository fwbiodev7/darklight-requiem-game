# Sprite Fusion Sprite Normals — Third-Party Notice

Darklight: Requiem (Pré-Oficial 0.6.4 — HD Pixel Evolution 1.0) integrates the tangent-space normal map generation algorithm from:

- **Project:** Sprite Fusion Sprite Normals
- **Author:** Hugo Duprez
- **Repository:** https://github.com/Hugo-Dz/spritefusion-sprite-normals
- **License:** MIT License (see [LICENSE-spritefusion-sprite-normals.txt](LICENSE-spritefusion-sprite-normals.txt))

## Implementation Note

Because the development workstation does not currently have a Rust toolchain installed (`rustc`/`cargo`), `spritefusion_normals.py` provides a faithful NumPy/Pillow implementation of the exact algorithm in `src/relief.rs`, `src/distance.rs`, `src/field.rs`, `src/color.rs`, `src/components.rs`, and `src/settings.rs`:

1. Exact Euclidean distance transform (Felzenszwalb-Huttenlocher separable lower envelope of parabolas).
2. Logarithmic silhouette bevel: `shape_strength * shape_radius * ln(1 + max(d - 0.5, 0) / shape_radius)`.
3. Separable Gaussian smoothing (`shape_softness`).
4. Oklab lightness calculation + opacity-weighted masked Gaussian detail (`detail_scale` at 0.7 weight, `2 * detail_scale` at 0.3 weight).
5. Normalized 3x3 Sobel gradient converted to tangent-space normals (OpenGL default, optional DirectX green-channel flip).
6. Independent processing per connected silhouette component and per uniform sprite-sheet frame (`--frame-size WxH`).
7. Exact preservation of native resolution, alignment, dimensions, and alpha channel, with neutral `(128, 128, 255, alpha)` outside masks.

Original sprite assets are never overwritten; generated `_n.png` normal maps are stored separately under `Assets/Darklight/Resources/Darklight/NormalMaps/`.

If a native Rust binary (`spritefusion-sprite-normals.exe`) is built later via `cargo build --release --locked`, `generate_darklight_normals.py` automatically detects and can delegate to it with `--use-native`.
