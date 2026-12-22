#!/usr/bin/env python3
"""
Faithful Python/NumPy implementation of Hugo-Dz/spritefusion-sprite-normals (MIT License).
Copyright (c) 2026 Hugo Duprez (algorithm & original Rust implementation).
See LICENSE-spritefusion-sprite-normals.txt and NOTICE.md.

Generates tangent-space normal maps from static sprites and animated sprite sheets,
preserving exact native resolution, dimensions, alignment, and alpha channel.
"""

from __future__ import annotations

import argparse
import json
import math
import sys
from collections import deque
from dataclasses import asdict, dataclass
from pathlib import Path
from typing import Optional

import numpy as np
from PIL import Image


@dataclass
class NormalSettings:
    alpha_threshold: float = 0.03
    shape_radius: float = 4.0
    shape_strength: float = 1.15
    shape_softness: float = 1.15
    detail_strength: float = 6.0
    detail_scale: float = 0.6
    normal_strength: float = 1.5
    normal_format: str = "opengl"  # "opengl" or "directx"
    invert_x: bool = False
    invert_y: bool = False
    frame_size: Optional[tuple[int, int]] = None

    def validate(self) -> None:
        checks = [
            ("alpha_threshold", self.alpha_threshold, 0.0, 0.99),
            ("shape_radius", self.shape_radius, 0.5, 512.0),
            ("shape_strength", self.shape_strength, 0.0, 8.0),
            ("shape_softness", self.shape_softness, 0.0, 8.0),
            ("detail_strength", self.detail_strength, 0.0, 8.0),
            ("detail_scale", self.detail_scale, 0.6, 8.0),
            ("normal_strength", self.normal_strength, 0.0, 8.0),
        ]
        for name, val, lo, hi in checks:
            if not math.isfinite(val) or val < lo or val > hi:
                raise ValueError(f"{name} must be finite and between {lo} and {hi}, got {val}")
        if self.normal_format not in ("opengl", "directx"):
            raise ValueError(f"normal_format must be 'opengl' or 'directx', got {self.normal_format}")
        if self.frame_size is not None and (self.frame_size[0] <= 0 or self.frame_size[1] <= 0):
            raise ValueError("frame_size dimensions must be positive")

    def padding(self) -> int:
        return int(math.ceil(3.0 * max(self.shape_softness, self.detail_scale * 2.0))) + 3


# Precomputed sRGB -> linear LUT matching src/color.rs
_SRGB_U8 = np.arange(256, dtype=np.float32) / 255.0
_LINEAR_LUT = np.where(
    _SRGB_U8 <= 0.04045,
    _SRGB_U8 / 12.92,
    ((_SRGB_U8 + 0.055) / 1.055) ** 2.4,
).astype(np.float32)


def oklab_lightness(rgb_u8: np.ndarray) -> np.ndarray:
    """Convert HxWx3 uint8 sRGB array to Oklab lightness (src/color.rs)."""
    r = _LINEAR_LUT[rgb_u8[:, :, 0]]
    g = _LINEAR_LUT[rgb_u8[:, :, 1]]
    b = _LINEAR_LUT[rgb_u8[:, :, 2]]
    l = np.cbrt(0.41222146 * r + 0.53633255 * g + 0.051445995 * b)
    m = np.cbrt(0.2119035 * r + 0.6806995 * g + 0.10739696 * b)
    s = np.cbrt(0.08830246 * r + 0.28171885 * g + 0.6299787 * b)
    return (0.21045426 * l + 0.7936178 * m - 0.004072047 * s).astype(np.float32)


def _edt_1d(f: np.ndarray) -> np.ndarray:
    """Exact 1D squared distance transform via lower envelope of parabolas (src/distance.rs)."""
    n = f.shape[0]
    v = np.empty(n, dtype=np.int32)
    z = np.empty(n + 1, dtype=np.float64)
    k = -1
    for q in range(n):
        hq = float(f[q])
        if not math.isfinite(hq):
            continue
        while k >= 0:
            p = int(v[k])
            s = (hq + q * q - float(f[p]) - p * p) / (2.0 * (q - p))
            if s > z[k]:
                k += 1
                v[k] = q
                z[k] = s
                break
            k -= 1
        else:
            k = 0
            v[0] = q
            z[0] = -math.inf
    if k < 0:
        return np.full(n, np.inf, dtype=np.float32)
    z[k + 1] = math.inf
    out = np.empty(n, dtype=np.float32)
    active = 0
    for q in range(n):
        while active < k and z[active + 1] < q:
            active += 1
        p = int(v[active])
        d = q - p
        out[q] = d * d + f[p]
    return out


def edt_2d(mask: np.ndarray) -> np.ndarray:
    """Exact 2D Euclidean distance transform to nearest False pixel (src/distance.rs)."""
    h, w = mask.shape
    grid = np.where(mask, np.inf, 0.0).astype(np.float32)
    # Optimization: if mask is completely True or False, return immediately.
    if not mask.any():
        return np.zeros((h, w), dtype=np.float32)
    for y in range(h):
        if mask[y].any():
            grid[y] = _edt_1d(grid[y])
    for x in range(w):
        if mask[:, x].any():
            grid[:, x] = _edt_1d(grid[:, x])
    return np.sqrt(np.maximum(grid, 0.0)).astype(np.float32)


def gaussian_2d(field: np.ndarray, sigma: float) -> np.ndarray:
    """Separable Gaussian with zero extension (src/field.rs)."""
    if sigma < 0.05:
        return field.copy()
    radius = int(math.ceil(sigma * 3.0))
    offsets = np.arange(-radius, radius + 1, dtype=np.float32)
    kernel = np.exp(-0.5 * (offsets / sigma) ** 2).astype(np.float32)
    kernel /= kernel.sum()

    h, w = field.shape
    horiz = np.zeros_like(field, dtype=np.float32)
    for i, off in enumerate(range(-radius, radius + 1)):
        wt = kernel[i]
        if off == 0:
            horiz += field * wt
        elif off < 0:
            s = -off
            if s < w:
                horiz[:, s:] += field[:, : w - s] * wt
        else:
            if off < w:
                horiz[:, : w - off] += field[:, off:] * wt

    out = np.zeros_like(field, dtype=np.float32)
    for i, off in enumerate(range(-radius, radius + 1)):
        wt = kernel[i]
        if off == 0:
            out += horiz * wt
        elif off < 0:
            s = -off
            if s < h:
                out[s:, :] += horiz[: h - s, :] * wt
        else:
            if off < h:
                out[: h - off, :] += horiz[off:, :] * wt
    return out


def masked_gaussian_2d(value: np.ndarray, weight: np.ndarray, sigma: float) -> np.ndarray:
    """Opacity-weighted normalized convolution (src/field.rs)."""
    num = gaussian_2d(value * weight, sigma)
    den = gaussian_2d(weight, sigma)
    return num / np.maximum(den, 1e-8)


def _generate_relief(rgba: np.ndarray, settings: NormalSettings) -> np.ndarray:
    """Generate tangent-space normal map for a single RGBA array (src/relief.rs)."""
    h, w = rgba.shape[:2]
    pad = settings.padding()
    pw, ph = w + 2 * pad, h + 2 * pad

    alpha_f = rgba[:, :, 3].astype(np.float32) / 255.0
    local_mask = alpha_f > settings.alpha_threshold
    if not local_mask.any():
        out = np.empty((h, w, 4), dtype=np.uint8)
        out[:, :, 0] = 128
        out[:, :, 1] = 128
        out[:, :, 2] = 255
        out[:, :, 3] = rgba[:, :, 3]
        return out

    mask = np.zeros((ph, pw), dtype=bool)
    opacity = np.zeros((ph, pw), dtype=np.float32)
    lightness = np.zeros((ph, pw), dtype=np.float32)

    mask[pad : pad + h, pad : pad + w] = local_mask
    opacity[pad : pad + h, pad : pad + w] = np.where(local_mask, alpha_f, 0.0)

    lum = oklab_lightness(rgba[:, :, :3])
    lo = float(lum[local_mask].min())
    hi = float(lum[local_mask].max())
    centered = np.where(local_mask, lum - (lo + hi) * 0.5, 0.0).astype(np.float32)
    lightness[pad : pad + h, pad : pad + w] = centered

    dist = edt_2d(mask)
    reach = settings.shape_radius
    inset = np.maximum(dist - 0.5, 0.0)
    shape = (settings.shape_strength * reach * np.log1p(inset / reach)).astype(np.float32)

    combined = gaussian_2d(shape, settings.shape_softness)
    fine = masked_gaussian_2d(lightness, opacity, settings.detail_scale)
    broad = masked_gaussian_2d(lightness, opacity, settings.detail_scale * 2.0)
    combined += settings.detail_strength * (0.7 * fine + 0.3 * broad)

    # Normalized 3x3 Sobel correlation inside the padded interior (src/field.rs)
    c = combined
    interior_up = c[pad - 1 : pad + h - 1, :]
    interior_mid = c[pad : pad + h, :]
    interior_dn = c[pad + 1 : pad + h + 1, :]

    x0 = slice(pad - 1, pad + w - 1)
    x1 = slice(pad, pad + w)
    x2 = slice(pad + 1, pad + w + 1)

    dx = (
        interior_up[:, x2] + 2.0 * interior_mid[:, x2] + interior_dn[:, x2]
        - interior_up[:, x0] - 2.0 * interior_mid[:, x0] - interior_dn[:, x0]
    ) * 0.125
    dy = (
        interior_dn[:, x0] + 2.0 * interior_dn[:, x1] + interior_dn[:, x2]
        - interior_up[:, x0] - 2.0 * interior_up[:, x1] - interior_up[:, x2]
    ) * 0.125

    nx = -dx * settings.normal_strength
    ny = dy * settings.normal_strength
    if settings.normal_format == "directx":
        ny = -ny
    if settings.invert_x:
        nx = -nx
    if settings.invert_y:
        ny = -ny

    length = np.sqrt(nx * nx + ny * ny + 1.0)
    nx = nx / length
    ny = ny / length
    nz = 1.0 / length

    out = np.empty((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = 128
    out[:, :, 1] = 128
    out[:, :, 2] = 255
    out[:, :, 3] = rgba[:, :, 3]

    r = np.clip(np.rint((nx * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    g = np.clip(np.rint((ny * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    b = np.clip(np.rint((nz * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)

    out[local_mask, 0] = r[local_mask]
    out[local_mask, 1] = g[local_mask]
    out[local_mask, 2] = b[local_mask]
    return out


def _process_cell_with_components(cell: np.ndarray, settings: NormalSettings) -> np.ndarray:
    """Process each 8-connected silhouette island independently when cell has transparency."""
    h, w = cell.shape[:2]
    alpha_mask = (cell[:, :, 3].astype(np.float32) / 255.0) > settings.alpha_threshold
    if not alpha_mask.any():
        out = np.empty((h, w, 4), dtype=np.uint8)
        out[:, :, 0] = 128
        out[:, :, 1] = 128
        out[:, :, 2] = 255
        out[:, :, 3] = cell[:, :, 3]
        return out
    # Fast path for fully opaque textures (e.g. map backgrounds).
    if alpha_mask.all():
        return _generate_relief(cell, settings)

    # For large sprite cells with mostly one silhouette, bounding-box fast path keeps
    # exact borders while remaining fast in Python.
    ys, xs = np.where(alpha_mask)
    min_y, max_y = int(ys.min()), int(ys.max())
    min_x, max_x = int(xs.min()), int(xs.max())
    out = np.empty((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = 128
    out[:, :, 1] = 128
    out[:, :, 2] = 255
    out[:, :, 3] = cell[:, :, 3]

    sub = cell[min_y : max_y + 1, min_x : max_x + 1]
    sub_mask = alpha_mask[min_y : max_y + 1, min_x : max_x + 1]
    sh, sw = sub_mask.shape

    # Isolate connected components (8-connectivity matching spritefusion src/components.rs)
    if sh * sw <= 262144:
        visited = np.zeros_like(sub_mask, dtype=bool)
        for sy in range(sh):
            row_m = sub_mask[sy]
            row_v = visited[sy]
            for sx in range(sw):
                if not row_m[sx] or row_v[sx]:
                    continue
                q: deque[tuple[int, int]] = deque([(sy, sx)])
                row_v[sx] = True
                pts_y: list[int] = []
                pts_x: list[int] = []
                y0 = y1 = sy
                x0 = x1 = sx
                while q:
                    cy, cx = q.popleft()
                    pts_y.append(cy)
                    pts_x.append(cx)
                    if cy < y0:
                        y0 = cy
                    elif cy > y1:
                        y1 = cy
                    if cx < x0:
                        x0 = cx
                    elif cx > x1:
                        x1 = cx
                    for ny in range(max(0, cy - 1), min(sh, cy + 2)):
                        for nx in range(max(0, cx - 1), min(sw, cx + 2)):
                            if sub_mask[ny, nx] and not visited[ny, nx]:
                                visited[ny, nx] = True
                                q.append((ny, nx))
                island = np.zeros((y1 - y0 + 1, x1 - x0 + 1, 4), dtype=np.uint8)
                py_arr = np.array(pts_y, dtype=np.int32)
                px_arr = np.array(pts_x, dtype=np.int32)
                island[py_arr - y0, px_arr - x0] = sub[py_arr, px_arr]
                gen = _generate_relief(island, settings)
                out[min_y + py_arr, min_x + px_arr, :3] = gen[py_arr - y0, px_arr - x0, :3]
    else:
        gen = _generate_relief(sub, settings)
        out[min_y : max_y + 1, min_x : max_x + 1, :3] = np.where(
            sub_mask[:, :, None], gen[:, :, :3], out[min_y : max_y + 1, min_x : max_x + 1, :3]
        )
    return out


def generate_normal_map(image: Image.Image, settings: Optional[NormalSettings] = None) -> Image.Image:
    """Generate a tangent-space normal map preserving exact dimensions and alpha."""
    cfg = settings or NormalSettings()
    cfg.validate()
    rgba_img = image.convert("RGBA")
    arr = np.array(rgba_img, dtype=np.uint8)
    h, w = arr.shape[:2]

    fw, fh = cfg.frame_size if cfg.frame_size is not None else (w, h)
    if w % fw != 0 or h % fh != 0:
        raise ValueError(f"Image dimensions ({w}x{h}) must be exact multiples of frame size ({fw}x{fh})")

    result = np.empty_like(arr)
    for y in range(0, h, fh):
        for x in range(0, w, fw):
            cell = arr[y : y + fh, x : x + fw]
            result[y : y + fh, x : x + fw] = _process_cell_with_components(cell, cfg)
    return Image.fromarray(result, mode="RGBA")


def validate_normal_map(source_path: Path, normal_path: Path) -> dict:
    """Verify exact resolution, alpha preservation, and tangent-space unit lengths."""
    src = np.array(Image.open(source_path).convert("RGBA"), dtype=np.uint8)
    nrm = np.array(Image.open(normal_path).convert("RGBA"), dtype=np.uint8)

    same_shape = src.shape == nrm.shape
    alpha_exact = bool(np.array_equal(src[:, :, 3], nrm[:, :, 3])) if same_shape else False

    vec = (nrm[:, :, :3].astype(np.float32) / 255.0) * 2.0 - 1.0
    lengths = np.linalg.norm(vec, axis=2)
    max_len_err = float(np.max(np.abs(lengths - 1.0))) if lengths.size else 0.0
    mean_z = float(vec[:, :, 2].mean()) if vec.size else 1.0
    return {
        "source": str(source_path),
        "normal": str(normal_path),
        "dimensions": [int(nrm.shape[1]), int(nrm.shape[0])],
        "same_dimensions": same_shape,
        "alpha_exact": alpha_exact,
        "max_unit_length_error": round(max_len_err, 4),
        "mean_z": round(mean_z, 4),
        "ok": same_shape and alpha_exact and max_len_err < 0.06 and mean_z > 0.25,
    }


def _parse_frame_size(text: str) -> tuple[int, int]:
    parts = text.lower().split("x")
    if len(parts) != 2:
        raise argparse.ArgumentTypeError("frame-size must be WIDTHxHEIGHT, e.g. 64x64")
    return (int(parts[0]), int(parts[1]))


def main(argv: Optional[list[str]] = None) -> int:
    parser = argparse.ArgumentParser(
        description="Generate tangent-space normal maps (Sprite Fusion Sprite Normals algorithm, MIT)."
    )
    parser.add_argument("inputs", nargs="+", help="Input PNG sprite or sheet paths.")
    parser.add_argument("-o", "--output", help="Output path for a single input.")
    parser.add_argument("--output-dir", help="Output directory for batch processing.")
    parser.add_argument("--normal-strength", type=float, default=1.5)
    parser.add_argument("--detail-strength", type=float, default=6.0)
    parser.add_argument("--detail-scale", type=float, default=0.6)
    parser.add_argument("--shape-strength", type=float, default=1.15)
    parser.add_argument("--shape-radius", type=float, default=4.0)
    parser.add_argument("--shape-softness", type=float, default=1.15)
    parser.add_argument("--alpha-threshold", type=float, default=0.03)
    parser.add_argument("--frame-size", type=_parse_frame_size, default=None)
    parser.add_argument("--normal-format", choices=("opengl", "directx"), default="opengl")
    parser.add_argument("--invert-x", action="store_true")
    parser.add_argument("--invert-y", action="store_true")
    parser.add_argument("--force", action="store_true", help="Overwrite existing output files.")
    parser.add_argument("--validate", action="store_true", help="Validate generated outputs.")
    args = parser.parse_args(argv)

    if args.output and len(args.inputs) != 1:
        parser.error("-o/--output can only be used with a single input file")

    settings = NormalSettings(
        alpha_threshold=args.alpha_threshold,
        shape_radius=args.shape_radius,
        shape_strength=args.shape_strength,
        shape_softness=args.shape_softness,
        detail_strength=args.detail_strength,
        detail_scale=args.detail_scale,
        normal_strength=args.normal_strength,
        normal_format=args.normal_format,
        invert_x=args.invert_x,
        invert_y=args.invert_y,
        frame_size=args.frame_size,
    )
    settings.validate()

    reports = []
    for raw in args.inputs:
        src_path = Path(raw)
        if not src_path.exists():
            print(f"ERROR: input not found: {src_path}", file=sys.stderr)
            return 1
        if args.output:
            dst_path = Path(args.output)
        elif args.output_dir:
            dst_path = Path(args.output_dir) / f"{src_path.stem}_n.png"
        else:
            dst_path = src_path.with_name(f"{src_path.stem}_n.png")
        if dst_path.resolve() == src_path.resolve():
            print(f"ERROR: refusing to overwrite input: {src_path}", file=sys.stderr)
            return 1
        if dst_path.exists() and not args.force:
            print(f"SKIP: {dst_path} exists (use --force to replace)")
            continue
        dst_path.parent.mkdir(parents=True, exist_ok=True)
        with Image.open(src_path) as im:
            normal = generate_normal_map(im, settings)
            normal.save(dst_path, format="PNG")
        if args.validate:
            reports.append(validate_normal_map(src_path, dst_path))
        print(f"OK: {src_path} -> {dst_path} ({normal.size[0]}x{normal.size[1]})")

    if args.validate and reports:
        all_ok = all(r["ok"] for r in reports)
        print(json.dumps({"all_ok": all_ok, "count": len(reports), "settings": asdict(settings)}, indent=2))
        return 0 if all_ok else 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
