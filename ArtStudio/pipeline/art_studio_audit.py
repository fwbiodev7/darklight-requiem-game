import os
import json
import numpy as np
from PIL import Image


def audit_spritesheet(sheet_path: str, ref_idle_path: str, out_json: str):
    im = Image.open(sheet_path).convert("RGBA")
    arr = np.array(im)
    cw, ch = im.width // 4, im.height // 2

    # Reference Idle East metrics
    ref_im = Image.open(ref_idle_path).convert("RGBA")
    ref_arr = np.array(ref_im)
    # Resize ref to match cell size if needed
    if ref_im.size != (cw, ch):
        ref_im_scaled = ref_im.resize((cw, ch), Image.Resampling.NEAREST)
        ref_arr = np.array(ref_im_scaled)
    rys, rxs = np.where(ref_arr[:, :, 3] > 24)
    ref_h = int(rys.max() - rys.min() + 1)

    # Extract reference palette (quantized opaque pixels)
    ref_opaque = ref_arr[ref_arr[:, :, 3] > 200][:, :3].astype(np.int16)
    # Subsample for fast nearest-color check
    step = max(1, len(ref_opaque) // 800)
    ref_pal = ref_opaque[::step]

    frames = []
    heights = []
    foots = []
    pelvis_xs = []
    head_ys = []
    semi_transparent_counts = []
    pal_adherence = []
    lower_masks = []
    full_masks = []
    cell_arrays = []

    for i in range(8):
        c = arr[(i // 4) * ch:(i // 4 + 1) * ch, (i % 4) * cw:(i % 4 + 1) * cw]
        cell_arrays.append(c)
        alpha = c[:, :, 3]
        ys, xs = np.where(alpha > 24)
        if len(ys) == 0:
            frames.append({"frame": i, "empty": True})
            continue

        ymin, ymax = int(ys.min()), int(ys.max())
        xmin, xmax = int(xs.min()), int(xs.max())
        fh = ymax - ymin + 1
        foot_from_bottom = ch - 1 - ymax

        # Torso pelvis X
        core = (ys >= ymin + 0.35 * fh) & (ys <= ymin + 0.65 * fh)
        px = float(np.median(xs[core])) if np.any(core) else float(np.median(xs))

        # Semi-transparent pixels (0 < alpha < 255)
        semi = int(np.sum((alpha > 0) & (alpha < 255)))
        total_opaque = int(np.sum(alpha > 0))
        semi_ratio = semi / max(1, total_opaque)

        # Palette adherence (% of opaque pixels within RGB L2 distance <= 45 of Idle8 palette)
        op_rgb = c[alpha > 200][:, :3].astype(np.int16)
        if len(op_rgb) > 0:
            sub_op = op_rgb[::max(1, len(op_rgb) // 500)]
            dists = np.sqrt(np.min(np.sum((sub_op[:, None, :] - ref_pal[None, :, :]) ** 2, axis=2), axis=1))
            adherence = float(np.mean(dists <= 45.0))
        else:
            adherence = 0.0

        # Masks for silhouette & leg alternation checks
        mask = (alpha > 24)
        full_masks.append(mask)
        lower_y = int(ymin + 0.62 * fh)
        lower_masks.append(mask[lower_y:ymax + 1, :])

        heights.append(fh)
        foots.append(foot_from_bottom)
        pelvis_xs.append(px)
        head_ys.append(ymin)
        semi_transparent_counts.append(semi_ratio)
        pal_adherence.append(adherence)

        frames.append({
            "frame": i,
            "height_px": fh,
            "width_px": xmax - xmin + 1,
            "head_top_y": ymin,
            "foot_bottom_y": ymax,
            "foot_from_bottom": foot_from_bottom,
            "pelvis_x": round(px, 2),
            "semi_transparent_ratio": round(semi_ratio, 4),
            "palette_adherence": round(adherence, 4),
        })

    # Duplicate frame check (consecutive & half-cycle)
    dup_pairs = []
    for i in range(8):
        j = (i + 1) % 8
        mse = float(np.mean((cell_arrays[i].astype(np.float32) - cell_arrays[j].astype(np.float32)) ** 2))
        if mse < 25.0:
            dup_pairs.append([i, j, round(mse, 2)])

    # Leg alternation check: compare lower-body silhouette of f0..f3 vs f4..f7
    # Note: in a real alternating walk, f0 vs f4 should differ in leg overlap/position (not identical!)
    half_cycle_ious = []
    for i in range(4):
        m1 = full_masks[i]
        m2 = full_masks[i + 4]
        h_slice = int(ch * 0.60)
        l1 = m1[h_slice:, :]
        l2 = m2[h_slice:, :]
        inter = np.sum(l1 & l2)
        union = np.sum(l1 | l2)
        half_cycle_ious.append(round(float(inter / max(1, union)), 4))

    report = {
        "sheet": os.path.basename(sheet_path),
        "dimensions": list(im.size),
        "cell_size": [cw, ch],
        "unity_v3_compatible": (im.size in [(3904, 1952), (1952, 976)] and im.mode == "RGBA"),
        "ref_idle_height_px": ref_h,
        "height_min": min(heights),
        "height_max": max(heights),
        "height_delta_vs_idle_pct": round(100.0 * (np.mean(heights) - ref_h) / ref_h, 2),
        "natural_bob_range_px": max(head_ys) - min(head_ys),
        "foot_from_bottom_min": min(foots),
        "foot_from_bottom_max": max(foots),
        "foot_vertical_jitter_px": max(foots) - min(foots),
        "pelvis_x_jitter_px": round(max(pelvis_xs) - min(pelvis_xs), 2),
        "avg_semi_transparent_ratio": round(float(np.mean(semi_transparent_counts)), 4),
        "avg_palette_adherence": round(float(np.mean(pal_adherence)), 4),
        "duplicate_frame_pairs": dup_pairs,
        "half_cycle_lower_body_iou": half_cycle_ious,
        "frames": frames,
    }

    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    return report
