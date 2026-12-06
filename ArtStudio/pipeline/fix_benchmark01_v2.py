import os
import json
import math
import shutil
from collections import deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from postprocess_and_normalize import (
    CELL_2X, CELL_1X, COLS, ROWS, TARGET_FOOT_Y_2X,
    analyze_cell,
)
from art_studio_audit import audit_spritesheet
from preview_generator import build_approach_previews, save_gif

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
ARTIFACTS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da"
TECH_STAB = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201"
ART_WT = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\art-studio-benchmark\ArtStudio"

RAW_B_JPG = os.path.join(ARTIFACTS, "approach_b_raw_1796588234953.jpg")
REF_IDLE_976 = os.path.join(BASE, "references", "loki_idle_e_976.png")
CODEX_WALK_E = os.path.join(TECH_STAB, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStoriesV3_UltimateLoki_Walk_E.png")
MAP_BG = os.path.join(BASE, "references", "darklight_map01_bg.png")


def clean_background_and_interior_pockets(im: Image.Image) -> Image.Image:
    """
    1. Flood-fill exterior white background.
    2. Remove interior white pockets between cape and legs (e.g. F1, F2, F6) safely below head/neck.
    3. Eliminate bright 1-2px border halos without destroying dark outlines.
    """
    arr = np.array(im.convert("RGBA"))
    h, w, _ = arr.shape
    r = arr[:, :, 0].astype(np.int16)
    g = arr[:, :, 1].astype(np.int16)
    b = arr[:, :, 2].astype(np.int16)
    a = arr[:, :, 3]

    # Step 1: Exterior flood-fill
    bg_sample = arr[0, 0, :3].astype(np.int16)
    visited = np.zeros((h, w), dtype=bool)
    q = deque()
    for x in range(w):
        q.append((0, x)); q.append((h - 1, x))
    for y in range(h):
        q.append((y, 0)); q.append((y, w - 1))
    while q:
        y, x = q.popleft()
        if y < 0 or y >= h or x < 0 or x >= w or visited[y, x]:
            continue
        rgb = arr[y, x, :3].astype(np.int16)
        is_bg = a[y, x] < 24 or (np.max(np.abs(rgb - bg_sample)) < 32) or (rgb.min() > 225 and (rgb.max() - rgb.min()) < 26)
        if is_bg:
            visited[y, x] = True
            arr[y, x, 3] = 0
            q.extend([(y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)])

    # Step 2: Interior white pockets below the head/collar (y > ymin + 0.32 * ch)
    ys, xs = np.where(arr[:, :, 3] > 24)
    if len(ys) > 0:
        ymin, ymax = int(ys.min()), int(ys.max())
        ch = ymax - ymin + 1
        y_cut = int(ymin + 0.32 * ch)
        # Near-white low-saturation pixels in lower body/cape gap
        mx = np.maximum(np.maximum(r, g), b)
        mn = np.minimum(np.minimum(r, g), b)
        white_pockets = (arr[:, :, 3] > 0) & (mn > 205) & ((mx - mn) < 28)
        white_pockets[:y_cut, :] = False
        arr[white_pockets, 3] = 0

    # Step 3: Remove 1-2px bright edge-bleed halos adjacent to transparency (2 passes)
    for _ in range(2):
        alpha = arr[:, :, 3]
        opaque = alpha > 24
        # A pixel is on the boundary if any 4-neighbor is transparent
        pad = np.pad(opaque, 1, mode="constant", constant_values=False)
        boundary = opaque & (~pad[:-2, 1:-1] | ~pad[2:, 1:-1] | ~pad[1:-1, :-2] | ~pad[1:-1, 2:])
        r = arr[:, :, 0].astype(np.int16)
        g = arr[:, :, 1].astype(np.int16)
        b = arr[:, :, 2].astype(np.int16)
        mx = np.maximum(np.maximum(r, g), b)
        mn = np.minimum(np.minimum(r, g), b)
        mean_lum = (r + g + b) / 3.0
        # Halo = bright & low-saturation (gray/white JPEG bleed), NOT gold trim (gold has R>B+30) and NOT dark outline (lum<125)
        is_halo = boundary & (mean_lum > 140) & ((mx - mn) < 34)
        arr[is_halo, 3] = 0

    # Snap remaining alpha cleanly
    arr[arr[:, :, 3] < 24, 3] = 0
    arr[arr[:, :, 3] >= 24, 3] = 255
    return Image.fromarray(arr, "RGBA")


def draw_organic_tendril(draw: ImageDraw.ImageDraw, pts, width_start: float, width_end: float, color_edge, color_mid, color_core):
    """Draw a smooth tapering organic tendril with dark-green edge, emerald body, and white-green core."""
    n = len(pts)
    if n < 2:
        return
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = max(1, int(round(width_start * (1 - t) + width_end * t)))
        draw.line([pts[i], pts[i + 1]], fill=color_edge, width=w + 2)
        draw.line([pts[i], pts[i + 1]], fill=color_mid, width=w)
        if w >= 2 and t < 0.75:
            draw.line([pts[i], pts[i + 1]], fill=color_core, width=max(1, w // 2))


def add_organic_branched_magic(cell_im: Image.Image, frame_idx: int) -> Image.Image:
    """Replace geometric lines with organic curved branched tendrils + white-green core + discrete particles."""
    arr = np.array(cell_im)
    ys, xs = np.where(arr[:, :, 3] > 24)
    if len(ys) == 0:
        return cell_im
    ymin, ymax = int(ys.min()), int(ys.max())
    ch = ymax - ymin + 1

    # Locate front raised casting hand
    y_lo, y_hi = int(ymin + 0.34 * ch), int(ymin + 0.56 * ch)
    sub_ys, sub_xs = np.where(arr[y_lo:y_hi, :, 3] > 24)
    if len(sub_xs) == 0:
        return cell_im
    max_x = int(np.percentile(sub_xs, 97))
    near_front = sub_xs >= (max_x - 36)
    hx = int(np.median(sub_xs[near_front]))
    hy = y_lo + int(np.median(sub_ys[near_front]))

    # Soft translucent emerald aura (kept subtle)
    glow = Image.new("RGBA", cell_im.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    pulse = 1.0 + 0.14 * math.sin(frame_idx * math.pi / 4.0)
    gd.ellipse([hx - int(28 * pulse), hy - int(28 * pulse), hx + int(28 * pulse), hy + int(28 * pulse)], fill=(24, 210, 85, 50))
    gd.ellipse([hx - int(11 * pulse), hy - int(11 * pulse), hx + int(11 * pulse), hy + int(11 * pulse)], fill=(225, 255, 232, 115))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=7))

    # Crisp organic curved tendrils + branches
    fil = Image.new("RGBA", cell_im.size, (0, 0, 0, 0))
    fd = ImageDraw.Draw(fil)
    phase = frame_idx * 0.785
    for k in range(4):
        base_ang = phase + k * 1.57
        pts = []
        for s in range(9):
            t = s / 8.0
            r_dist = t * 34.0 * pulse
            wiggle = math.sin(t * 4.5 + phase + k) * 0.45
            ang = base_ang + wiggle
            pts.append((hx + math.cos(ang) * r_dist, hy + math.sin(ang) * r_dist))
        draw_organic_tendril(fd, pts, 3.2, 1.0, (8, 77, 29, 210), (46, 230, 100, 230), (235, 255, 240, 245))
        # Small organic branch off mid-tendril
        if k % 2 == 0:
            bp = pts[4]
            b_pts = [bp]
            for bs in range(1, 5):
                bt = bs / 4.0
                bang = base_ang + 0.65 + bt * 0.3
                b_pts.append((bp[0] + math.cos(bang) * bt * 15, bp[1] + math.sin(bang) * bt * 15))
            draw_organic_tendril(fd, b_pts, 2.0, 1.0, (8, 77, 29, 190), (46, 230, 100, 215), (220, 255, 230, 230))

        # Discrete pixel particles
        px = int(hx + math.cos(base_ang + 0.9) * (26 + (k % 2) * 10))
        py = int(hy + math.sin(base_ang + 0.9) * (24 + (k % 2) * 10))
        fd.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(60, 235, 115, 200))
        fd.point((px, py), fill=(240, 255, 245, 255))

    out = Image.alpha_composite(cell_im, glow)
    out = Image.alpha_composite(out, fil)
    return out


def run_benchmark01_v2():
    from approach_c_hybrid import neutralize_tinted_pants_and_boots
    im = Image.open(RAW_B_JPG).convert("RGBA")
    cw, ch = im.width // 4, im.height // 2

    cleaned_cells = []
    infos = []
    for i in range(8):
        c = im.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch))
        c = clean_background_and_interior_pockets(c)
        c = neutralize_tinted_pants_and_boots(c)
        info = analyze_cell(c)
        cleaned_cells.append(c)
        infos.append(info)

    valid_hs = [inf["h"] for inf in infos if inf is not None]
    uniform_scale = 581.0 / float(np.median(valid_hs))

    atlas_2x_nomagic = Image.new("RGBA", (CELL_2X * COLS, CELL_2X * ROWS), (0, 0, 0, 0))
    atlas_2x_magic = Image.new("RGBA", (CELL_2X * COLS, CELL_2X * ROWS), (0, 0, 0, 0))

    for i, (c, inf) in enumerate(zip(cleaned_cells, infos)):
        crop_im = c.crop((inf["xmin"], inf["ymin"], inf["xmax"] + 1, inf["ymax"] + 1))
        nw = max(1, int(round(crop_im.width * uniform_scale)))
        nh = max(1, int(round(crop_im.height * uniform_scale)))
        scaled = crop_im.resize((nw, nh), Image.Resampling.NEAREST)

        local_pelvis_x = (inf["pelvis_x"] - inf["xmin"]) * uniform_scale
        paste_x = int(round(CELL_2X / 2.0 - local_pelvis_x))
        paste_y = int(round(TARGET_FOOT_Y_2X - nh + 1))

        cell_out = Image.new("RGBA", (CELL_2X, CELL_2X), (0, 0, 0, 0))
        cell_out.paste(scaled, (paste_x, paste_y), scaled)

        ox, oy = (i % COLS) * CELL_2X, (i // COLS) * CELL_2X
        atlas_2x_nomagic.paste(cell_out, (ox, oy), cell_out)
        cell_magic = add_organic_branched_magic(cell_out, i)
        atlas_2x_magic.paste(cell_magic, (ox, oy), cell_magic)

    c_dir = os.path.join(BASE, "outputs", "approach_c_v2")
    os.makedirs(c_dir, exist_ok=True)
    p_2x_nm = os.path.join(c_dir, "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_nomagic_2x.png")
    p_1x_nm = os.path.join(c_dir, "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_nomagic_1x.png")
    p_2x_m = os.path.join(c_dir, "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_2x.png")
    p_1x_m = os.path.join(c_dir, "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_1x.png")

    atlas_2x_nomagic.save(p_2x_nm)
    atlas_2x_nomagic.resize((CELL_1X * COLS, CELL_1X * ROWS), Image.Resampling.NEAREST).save(p_1x_nm)
    atlas_2x_magic.save(p_2x_m)
    atlas_2x_magic.resize((CELL_1X * COLS, CELL_1X * ROWS), Image.Resampling.NEAREST).save(p_1x_m)

    audit_nm = audit_spritesheet(p_2x_nm, REF_IDLE_976, os.path.join(BASE, "audit", "audit_approach_c_v2_nomagic.json"))
    audit_m = audit_spritesheet(p_2x_m, REF_IDLE_976, os.path.join(BASE, "audit", "audit_approach_c_v2_magic.json"))

    prev_dir = os.path.join(BASE, "previews", "approach_c_v2_magic")
    build_approach_previews(p_2x_m, REF_IDLE_976, CODEX_WALK_E, MAP_BG, prev_dir, "Approach_C_v2_Magic")

    # Copy v2 deliverables to artifacts
    shutil.copy2(p_1x_m, os.path.join(ARTIFACTS, "approach_c_v2_magic_spritesheet_1x.png"))
    shutil.copy2(p_1x_nm, os.path.join(ARTIFACTS, "approach_c_v2_nomagic_spritesheet_1x.png"))
    shutil.copy2(os.path.join(prev_dir, "Approach_C_v2_Magic_zoom_anatomy.gif"), os.path.join(ARTIFACTS, "approach_c_v2_zoom_anatomy.gif"))
    shutil.copy2(os.path.join(prev_dir, "Approach_C_v2_Magic_horizontal_scroll_test.gif"), os.path.join(ARTIFACTS, "approach_c_v2_scroll_test.gif"))
    shutil.copy2(os.path.join(prev_dir, "Approach_C_v2_Magic_on_darklight_map.gif"), os.path.join(ARTIFACTS, "approach_c_v2_on_map.gif"))

    print("Benchmark 01 v2 audit:", json.dumps({
        "v2_nomagic": {k: audit_nm[k] for k in ["height_min", "height_max", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence"]},
        "v2_magic": {k: audit_m[k] for k in ["height_min", "height_max", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence"]},
    }, indent=2))


if __name__ == "__main__":
    run_benchmark01_v2()
