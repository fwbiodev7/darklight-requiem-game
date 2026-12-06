import os
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# Canonical Darklight FabiusStories V3 metrics (2x = 976x976, 1x = 488x488)
CELL_2X = 976
CELL_1X = 488
COLS = 4
ROWS = 2
TARGET_FOOT_FROM_BOTTOM_2X = 136  # 2 * 68 px -> pivot.y = 0.139344
TARGET_FOOT_Y_2X = CELL_2X - TARGET_FOOT_FROM_BOTTOM_2X  # 840


def remove_background_clean(im: Image.Image) -> Image.Image:
    """Remove solid/near-white background via border flood-fill and clean stray semi-transparent fringes."""
    im = im.convert("RGBA")
    arr = np.array(im)
    h, w, _ = arr.shape

    # Check if already has substantial transparency (>20% transparent)
    transparent_ratio = np.mean(arr[:, :, 3] < 24)
    if transparent_ratio < 0.20:
        # Border flood-fill for near-white / uniform background
        from collections import deque
        bg_sample = arr[0, 0, :3].astype(np.int16)
        visited = np.zeros((h, w), dtype=bool)
        q = deque()
        for x in range(w):
            q.append((0, x))
            q.append((h - 1, x))
        for y in range(h):
            q.append((y, 0))
            q.append((y, w - 1))
        while q:
            y, x = q.popleft()
            if y < 0 or y >= h or x < 0 or x >= w or visited[y, x]:
                continue
            rgb = arr[y, x, :3].astype(np.int16)
            a = arr[y, x, 3]
            is_bg = a < 24 or (np.max(np.abs(rgb - bg_sample)) < 28) or (rgb.min() > 232 and (rgb.max() - rgb.min()) < 22)
            if is_bg:
                visited[y, x] = True
                arr[y, x, 3] = 0
                q.append((y - 1, x))
                q.append((y + 1, x))
                q.append((y, x - 1))
                q.append((y, x + 1))

    # Clean semi-transparent fringes on character pixels while preserving crisp dark outlines
    alpha = arr[:, :, 3]
    arr[alpha < 24, 3] = 0
    arr[alpha >= 180, 3] = 255
    # Decontaminate white fringe on mid-alpha edge pixels
    mid = (alpha >= 24) & (alpha < 180)
    if np.any(mid):
        rgb_mid = arr[mid, :3]
        bright = np.mean(rgb_mid, axis=1) > 200
        # Snap bright semi-transparent halo to 0, keep dark outline pixels opaque
        mid_idx = np.where(mid)
        for i, is_bright in enumerate(bright):
            y, x = mid_idx[0][i], mid_idx[1][i]
            if is_bright:
                arr[y, x, 3] = 0
            else:
                arr[y, x, 3] = 255
    return Image.fromarray(arr, "RGBA")


def analyze_cell(cell_im: Image.Image):
    arr = np.array(cell_im)
    ys, xs = np.where(arr[:, :, 3] > 24)
    if len(ys) == 0:
        return None
    ymin, ymax = int(ys.min()), int(ys.max())
    xmin, xmax = int(xs.min()), int(xs.max())
    ch = max(1, ymax - ymin + 1)

    # Dark torso core (0.35..0.65 of body height) for pelvis/torso X alignment
    core_mask = (ys >= ymin + 0.35 * ch) & (ys <= ymin + 0.65 * ch)
    core_xs = xs[core_mask]
    if len(core_xs) >= 20:
        pelvis_x = float(np.median(core_xs))
    else:
        pelvis_x = float(np.median(xs))

    return {
        "ymin": ymin, "ymax": ymax, "xmin": xmin, "xmax": xmax,
        "h": ch, "w": int(xmax - xmin + 1),
        "pelvis_x": pelvis_x, "foot_y": ymax,
    }


def add_discrete_arcane_magic(cell_im: Image.Image, frame_idx: int) -> Image.Image:
    """Add subtle organic green arcane energy filaments & white-green core around the front conjuring hand."""
    arr = np.array(cell_im)
    ys, xs = np.where(arr[:, :, 3] > 24)
    if len(ys) == 0:
        return cell_im
    ymin, ymax = int(ys.min()), int(ys.max())
    ch = ymax - ymin + 1

    # Locate front-most hand region in upper-mid torso (0.36..0.56 of height, rightmost 35% of character)
    hand_mask = (arr[:, :, 3] > 24)
    y_lo, y_hi = int(ymin + 0.34 * ch), int(ymin + 0.56 * ch)
    sub_ys, sub_xs = np.where(hand_mask[y_lo:y_hi, :])
    if len(sub_xs) == 0:
        return cell_im
    # Rightmost cluster is the raised front hand
    max_x = int(np.percentile(sub_xs, 97))
    near_front = sub_xs >= (max_x - 36)
    hx = int(np.median(sub_xs[near_front]))
    hy = y_lo + int(np.median(sub_ys[near_front]))

    # Create translucent glow + crisp pixel-style organic filaments
    glow = Image.new("RGBA", cell_im.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    pulse = 1.0 + 0.15 * np.sin(frame_idx * np.pi / 4.0)
    r_outer = int(26 * pulse)
    r_inner = int(10 * pulse)
    gd.ellipse([hx - r_outer, hy - r_outer, hx + r_outer, hy + r_outer], fill=(32, 220, 90, 55))
    gd.ellipse([hx - r_inner, hy - r_inner, hx + r_inner, hy + r_inner], fill=(220, 255, 225, 110))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=6))

    # Crisp organic filaments & small particles (non-blurred)
    fil = Image.new("RGBA", cell_im.size, (0, 0, 0, 0))
    fd = ImageDraw.Draw(fil)
    phase = frame_idx * 0.785
    for k in range(3):
        ang = phase + k * 2.094
        x1 = hx + int(np.cos(ang) * 14)
        y1 = hy + int(np.sin(ang) * 14)
        x2 = hx + int(np.cos(ang + 0.6) * 26)
        y2 = hy + int(np.sin(ang + 0.6) * 24)
        fd.line([(hx, hy), (x1, y1), (x2, y2)], fill=(46, 230, 100, 210), width=3)
        fd.line([(hx, hy), (x1, y1)], fill=(235, 255, 240, 230), width=1)
        # Small orbiting particle
        px = hx + int(np.cos(ang + 1.2) * (24 + (k % 2) * 8))
        py = hy + int(np.sin(ang + 1.2) * (22 + (k % 2) * 8))
        fd.rectangle([px - 2, py - 2, px + 2, py + 2], fill=(160, 255, 180, 220))

    out = Image.alpha_composite(cell_im, glow)
    out = Image.alpha_composite(out, fil)
    return out


def normalize_sheet(raw_path: str, out_base_dir: str, prefix: str, target_idle_h_2x: int = 581, add_magic: bool = True):
    """
    Normalize a 4x2 raw generated sheet into Unity-ready 2x (3904x1952) and 1x (1952x976) sheets.
    IMPORTANT: Uses ONE uniform scale factor for the entire 8-frame sheet so natural hip & head bob
    between frames is 100% preserved! Only anchors foot_y to TARGET_FOOT_Y_2X and pelvis_x to center.
    """
    os.makedirs(out_base_dir, exist_ok=True)
    raw = Image.open(raw_path).convert("RGBA")
    rcw, rch = raw.width // COLS, raw.height // ROWS

    cleaned_cells = []
    infos = []
    for i in range(8):
        c = raw.crop(((i % COLS) * rcw, (i // COLS) * rch, (i % COLS + 1) * rcw, (i // COLS + 1) * rch))
        c = remove_background_clean(c)
        info = analyze_cell(c)
        cleaned_cells.append(c)
        infos.append(info)

    valid_hs = [inf["h"] for inf in infos if inf is not None]
    median_h = float(np.median(valid_hs)) if valid_hs else float(rcw)
    # Uniform scale factor across all 8 frames (preserves natural vertical bob!)
    uniform_scale = target_idle_h_2x / median_h

    atlas_2x_nomagic = Image.new("RGBA", (CELL_2X * COLS, CELL_2X * ROWS), (0, 0, 0, 0))
    atlas_2x_magic = Image.new("RGBA", (CELL_2X * COLS, CELL_2X * ROWS), (0, 0, 0, 0))

    frame_logs = []
    for i, (c, inf) in enumerate(zip(cleaned_cells, infos)):
        if inf is None:
            continue
        # Crop tight to character and scale with NEAREST to preserve crisp pixel edges
        crop_im = c.crop((inf["xmin"], inf["ymin"], inf["xmax"] + 1, inf["ymax"] + 1))
        nw = max(1, int(round(crop_im.width * uniform_scale)))
        nh = max(1, int(round(crop_im.height * uniform_scale)))
        scaled = crop_im.resize((nw, nh), Image.Resampling.NEAREST)

        # Anchor pelvis_x to cell center (CELL_2X // 2) and planted foot_y to TARGET_FOOT_Y_2X
        local_pelvis_x = (inf["pelvis_x"] - inf["xmin"]) * uniform_scale
        paste_x = int(round(CELL_2X / 2.0 - local_pelvis_x))
        paste_y = int(round(TARGET_FOOT_Y_2X - nh + 1))

        cell_out = Image.new("RGBA", (CELL_2X, CELL_2X), (0, 0, 0, 0))
        cell_out.paste(scaled, (paste_x, paste_y), scaled)

        ox = (i % COLS) * CELL_2X
        oy = (i // COLS) * CELL_2X
        atlas_2x_nomagic.paste(cell_out, (ox, oy), cell_out)

        if add_magic:
            cell_magic = add_discrete_arcane_magic(cell_out, i)
            atlas_2x_magic.paste(cell_magic, (ox, oy), cell_magic)

        frame_logs.append({
            "frame": i,
            "raw_h": inf["h"],
            "scaled_h": nh,
            "paste_x": paste_x,
            "paste_y": paste_y,
            "foot_y_2x": paste_y + nh - 1,
        })

    out_2x_nomagic = os.path.join(out_base_dir, f"{prefix}_nomagic_2x.png")
    atlas_2x_nomagic.save(out_2x_nomagic)
    out_1x_nomagic = os.path.join(out_base_dir, f"{prefix}_nomagic_1x.png")
    atlas_2x_nomagic.resize((CELL_1X * COLS, CELL_1X * ROWS), Image.Resampling.NEAREST).save(out_1x_nomagic)

    paths = {"2x_nomagic": out_2x_nomagic, "1x_nomagic": out_1x_nomagic}
    if add_magic:
        out_2x_magic = os.path.join(out_base_dir, f"{prefix}_magic_2x.png")
        atlas_2x_magic.save(out_2x_magic)
        out_1x_magic = os.path.join(out_base_dir, f"{prefix}_magic_1x.png")
        atlas_2x_magic.resize((CELL_1X * COLS, CELL_1X * ROWS), Image.Resampling.NEAREST).save(out_1x_magic)
        paths["2x_magic"] = out_2x_magic
        paths["1x_magic"] = out_1x_magic

    # Save Unity V3 metadata JSON
    meta = {
        "schemaVersion": 1,
        "sheetName": "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E",
        "character": "Fabius",
        "skin": "DeusDasHistorias",
        "form": "UltimateLoki",
        "arsenal": "PunhosArcanos",
        "action": "ArcaneWalk",
        "direction": "E",
        "grid": {"columns": COLS, "rows": ROWS, "cellSize2x": CELL_2X, "cellSize1x": CELL_1X},
        "ppu2x": 272,
        "ppu1x": 136,
        "pivot": [0.5, 0.139344],
        "uniformScaleApplied": round(uniform_scale, 4),
        "frames": frame_logs,
    }
    meta_path = os.path.join(out_base_dir, f"{prefix}_metadata.json")
    with open(meta_path, "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2)
    paths["metadata"] = meta_path
    return paths
