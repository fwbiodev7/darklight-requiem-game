#!/usr/bin/env python3
"""
Automated Normal Map Pipeline for Darklight: Requiem (HD Pixel Evolution 1.0).

Generates tangent-space normal maps in Assets/Darklight/Resources/Darklight/NormalMaps/
WITHOUT modifying or overwriting any original sprite or map asset.

Targets:
  - Mapa 08 (Gothic Eclipse HD-2D lab): Map.png and Foregrounds/Layer*.png
  - Deus das Histórias / Ultimate Loki: 8-direction animated sprite sheets
"""

from __future__ import annotations

import argparse
import hashlib
import json
import shutil
import subprocess
import sys
import time
from dataclasses import asdict
from pathlib import Path
from typing import Optional

from PIL import Image

from spritefusion_normals import NormalSettings, generate_normal_map, validate_normal_map

REPO_ROOT = Path(__file__).resolve().parents[2]
RESOURCES_ROOT = REPO_ROOT / "Assets" / "Darklight" / "Resources" / "Darklight"
OUT_ROOT = RESOURCES_ROOT / "NormalMaps"

DIRECTIONS = ("N", "NE", "E", "SE", "S", "SW", "W", "NW")


def sha256_short(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()[:16]


def process_asset(
    src: Path,
    dst: Path,
    settings: NormalSettings,
    use_native: Optional[str] = None,
    force: bool = False,
) -> dict:
    dst.parent.mkdir(parents=True, exist_ok=True)
    if dst.exists() and not force:
        report = validate_normal_map(src, dst)
        report["skipped"] = True
        report["source_sha256"] = sha256_short(src)
        return report

    if use_native:
        cmd = [
            use_native,
            str(src),
            "-o",
            str(dst),
            "--normal-strength",
            str(settings.normal_strength),
            "--detail-strength",
            str(settings.detail_strength),
            "--detail-scale",
            str(settings.detail_scale),
            "--shape-strength",
            str(settings.shape_strength),
            "--normal-format",
            settings.normal_format,
        ]
        if settings.frame_size:
            cmd.extend(["--frame-size", f"{settings.frame_size[0]}x{settings.frame_size[1]}"])
        if force:
            cmd.append("--force")
        subprocess.run(cmd, check=True)
    else:
        with Image.open(src) as im:
            nrm = generate_normal_map(im, settings)
            nrm.save(dst, format="PNG")

    report = validate_normal_map(src, dst)
    report["skipped"] = False
    report["source_sha256"] = sha256_short(src)
    report["frame_size"] = list(settings.frame_size) if settings.frame_size else None
    return report


def collect_map_targets(chapters: list[int]) -> list[tuple[Path, Path, NormalSettings]]:
    targets: list[tuple[Path, Path, NormalSettings]] = []
    map_settings = NormalSettings(
        normal_strength=1.15,
        detail_strength=4.2,
        detail_scale=0.75,
        shape_strength=0.45,
        shape_radius=4.0,
        shape_softness=1.2,
        normal_format="opengl",
    )
    fg_settings = NormalSettings(
        normal_strength=1.35,
        detail_strength=5.0,
        detail_scale=0.65,
        shape_strength=1.05,
        shape_radius=3.5,
        shape_softness=1.1,
        normal_format="opengl",
    )
    for ch in chapters:
        tag = f"{ch:02d}"
        map_dir = RESOURCES_ROOT / "ApprovedMaps" / tag
        out_dir = OUT_ROOT / "ApprovedMaps" / tag
        map_png = map_dir / "Map.png"
        if map_png.exists():
            targets.append((map_png, out_dir / "Map_n.png", map_settings))
        fg_dir = map_dir / "Foregrounds"
        if fg_dir.exists():
            for png in sorted(fg_dir.glob("Layer*.png")):
                if png.name.endswith("_n.png"):
                    continue
                targets.append((png, out_dir / "Foregrounds" / f"{png.stem}_n.png", fg_settings))
    return targets


def collect_map08_targets() -> list[tuple[Path, Path, NormalSettings]]:
    return collect_map_targets([8])


def collect_stories_targets(all_sheets: bool = False) -> list[tuple[Path, Path, NormalSettings]]:
    src_dir = RESOURCES_ROOT / "FabiusStories"
    out_dir = OUT_ROOT / "FabiusStories"
    targets: list[tuple[Path, Path, NormalSettings]] = []
    if not src_dir.exists():
        return targets

    sheet_settings = NormalSettings(
        normal_strength=1.25,
        detail_strength=4.5,
        detail_scale=0.6,
        shape_strength=1.0,
        shape_radius=4.0,
        shape_softness=1.15,
        normal_format="opengl",
    )

    if all_sheets:
        candidates = sorted(src_dir.glob("FabiusStoriesV3_*.png"))
    else:
        # Focus initial 0.6.4 lab on the 8-direction Ultimate Loki ArcaneCast sheets.
        candidates = [
            src_dir / f"FabiusStoriesV3_ArcaneCast_Charge_{d}.png" for d in DIRECTIONS
        ] + [
            src_dir / f"FabiusStoriesV3_ArcaneCast_{d}.png" for d in DIRECTIONS
        ]

    for png in candidates:
        if not png.exists() or png.name.endswith("_n.png"):
            continue
        with Image.open(png) as im:
            w, h = im.size
        # Detect uniform 4x2 (8-frame) animation sheets automatically.
        cfg = NormalSettings(**asdict(sheet_settings))
        if w % 4 == 0 and h % 2 == 0 and w == h * 2:
            cfg.frame_size = (w // 4, h // 2)
        targets.append((png, out_dir / f"{png.stem}_n.png", cfg))
    return targets


def main() -> int:
    parser = argparse.ArgumentParser(description="Darklight: Requiem automated Normal Map pipeline.")
    parser.add_argument("--include-all-stories", action="store_true", help="Process all FabiusStoriesV3 sheets.")
    parser.add_argument("--all-maps", action="store_true", help="Process all 10 approved maps (01-10).")
    parser.add_argument("--map08-only", action="store_true", help="Process only Mapa 08 assets.")
    parser.add_argument("--force", action="store_true", help="Regenerate existing normal maps.")
    parser.add_argument("--use-native", action="store_true", help="Use native spritefusion-sprite-normals binary if on PATH.")
    args = parser.parse_args()

    native_bin = shutil.which("spritefusion-sprite-normals") if args.use_native else None
    if args.use_native and not native_bin:
        print("WARN: native binary not found on PATH; using faithful Python/NumPy implementation.")

    targets = collect_map_targets(list(range(1, 11))) if args.all_maps else collect_map08_targets()
    if not args.map08_only:
        targets.extend(collect_stories_targets(all_sheets=args.include_all_stories))

    if not targets:
        print("ERROR: no target assets found.", file=sys.stderr)
        return 1

    t0 = time.perf_counter()
    results = []
    for idx, (src, dst, cfg) in enumerate(targets, 1):
        rel_src = src.relative_to(REPO_ROOT)
        rel_dst = dst.relative_to(REPO_ROOT)
        report = process_asset(src, dst, cfg, use_native=native_bin, force=args.force)
        report["source_rel"] = str(rel_src).replace("\\", "/")
        report["normal_rel"] = str(rel_dst).replace("\\", "/")
        results.append(report)
        status = "OK" if report["ok"] else "FAIL"
        skip = " (cached)" if report.get("skipped") else ""
        print(f"[{idx:02d}/{len(targets):02d}] {status}{skip}: {rel_dst} {report['dimensions']}")

    elapsed = time.perf_counter() - t0
    all_ok = all(r["ok"] for r in results)

    # Check 8-direction symmetry/completeness for Ultimate Loki ArcaneCast sheets.
    dir_check = {}
    for prefix in ("FabiusStoriesV3_ArcaneCast_Charge", "FabiusStoriesV3_ArcaneCast"):
        present = [
            d for d in DIRECTIONS if (OUT_ROOT / "FabiusStories" / f"{prefix}_{d}_n.png").exists()
        ]
        dir_check[prefix] = {"present": present, "complete_8dir": len(present) == 8}

    OUT_ROOT.mkdir(parents=True, exist_ok=True)
    manifest = {
        "schemaVersion": 1,
        "tool": "spritefusion-sprite-normals (MIT)",
        "upstream": "https://github.com/Hugo-Dz/spritefusion-sprite-normals",
        "backend": native_bin if native_bin else "python-numpy-faithful-port",
        "elapsedSeconds": round(elapsed, 2),
        "allOk": all_ok,
        "totalAssets": len(results),
        "eightDirectionValidation": dir_check,
        "assets": results,
    }
    manifest_path = OUT_ROOT / "manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"Done in {elapsed:.2f}s | allOk={all_ok} | manifest={manifest_path}")
    return 0 if all_ok else 2


if __name__ == "__main__":
    raise SystemExit(main())
