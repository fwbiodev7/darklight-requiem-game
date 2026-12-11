import json, os, re, subprocess, io
from PIL import Image

RAW_DIR = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\map-remaster-30\operacao-20261129\personagens\DEUS-DAS-HISTORIAS\REDESIGN-COSPLAY"
REPO = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\darklight-requiem-main"
WT = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\stories-remaster-2x-v2"

# Read canonical 1x atlas from 48fc4112 (before our 2x edits) as base metadata/bladeTip reference
old_png_bytes = subprocess.check_output(["git", "-C", REPO, "show", "48fc4112:Assets/Darklight/Resources/Darklight/FabiusStories/FabiusStories.png"])
old_json_bytes = subprocess.check_output(["git", "-C", REPO, "show", "48fc4112:Assets/Darklight/Resources/Darklight/FabiusStories/FabiusStories.json"])
old_atlas = Image.open(io.BytesIO(old_png_bytes)).convert("RGBA")
old_H = old_atlas.height
data = json.loads(old_json_bytes)

META_PATH = os.path.join(WT, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStories.png.meta")

CELL = 488
COLS = 16
ROWS = 12
ATLAS_W = CELL * COLS  # 7808
ATLAS_H = CELL * ROWS  # 5856
TARGET_FOOT_FROM_BOTTOM = 68  # 2 * 34 px
TARGET_FOOT_Y = CELL - TARGET_FOOT_FROM_BOTTOM  # 420

def analyze_raw_cell(im):
    px = im.load()
    w, h = im.size
    pts = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 48]
    if not pts:
        return {"ymin": 0, "ymax": h - 1, "h": 1, "gh": 0, "torso_x": w / 2.0}
    by_y = {}
    for x, y in pts:
        by_y.setdefault(y, []).append(x)
    valid_ys = sorted([y for y, xs in by_y.items() if len(xs) >= 2]) or sorted(by_y.keys())
    ymin, ymax = valid_ys[0], valid_ys[-1]
    ch = max(1, ymax - ymin)

    # Rigid gold crown/horns in top 28%
    gpts = [
        (x, y) for x, y in pts
        if y <= ymin + 0.28 * ch
        and px[x, y][0] > 120 and px[x, y][1] > 100 and px[x, y][2] < 95 and (px[x, y][0] - px[x, y][2]) > 35
    ]
    gh = (max(p[1] for p in gpts) - min(p[1] for p in gpts)) if len(gpts) > 20 else 0

    return {"ymin": ymin, "ymax": ymax, "h": ch, "gh": gh}

def find_pelvis_torso_x_and_foot_y(im):
    px = im.load()
    w, h = im.size
    pts = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 48]
    if not pts:
        return w / 2.0, h - 1
    by_y = {}
    for x, y in pts:
        by_y.setdefault(y, []).append(x)
    valid_ys = sorted([y for y, xs in by_y.items() if len(xs) >= 2]) or sorted(by_y.keys())
    ymin, ymax = valid_ys[0], valid_ys[-1]
    ch = max(1, ymax - ymin)

    # Dark torso/pelvis core (0.35*h .. 0.65*h, dark neutral outfit, ignoring green cape & silver katana)
    dpts = [
        x for x, y in pts
        if ymin + 0.35 * ch <= y <= ymin + 0.65 * ch
        and px[x, y][0] < 78 and px[x, y][1] < 78 and px[x, y][2] < 78
        and px[x, y][1] <= px[x, y][0] + 6
    ]
    if len(dpts) >= 30:
        dpts.sort()
        pelvis_x = float(dpts[len(dpts) // 2])
    else:
        # Fallback to torso median X if pose is heavily occluded (e.g. Dead8)
        tpts = sorted(x for x, y in pts if ymin + 0.35 * ch <= y <= ymin + 0.65 * ch)
        if not tpts:
            tpts = sorted(x for x, _ in pts)
        pelvis_x = float(tpts[len(tpts) // 2])

    return pelvis_x, int(ymax)

# 1. Compute Idle8 2x reference per direction (scale_idle[d] and target crown_gh[d])
idle_im = Image.open(os.path.join(RAW_DIR, "Idle8-v1.png")).convert("RGBA")
icw, ich = idle_im.width // 4, idle_im.height // 2
old_by_key = {(fr["pose"], fr["direction"]): fr for fr in data["frames"]}

idle_scale = {}
idle_2x_gh = {}
for d in range(8):
    rc = idle_im.crop(((d % 4) * icw, (d // 4) * ich, (d % 4 + 1) * icw, (d // 4 + 1) * ich))
    info = analyze_raw_cell(rc)
    r = old_by_key[("Idle8", d)]["rect"]
    oc = old_atlas.crop((r["x"], old_H - (r["y"] + r["height"]), r["x"] + r["width"], old_H - r["y"]))
    ob = oc.getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox()
    oh = (ob[3] - ob[1]) if ob else 138
    sc = (2.0 * oh) / info["h"]
    idle_scale[d] = sc
    idle_2x_gh[d] = info["gh"] * sc

# 2. Group frames by pose and compute anatomical scale per sheet
pose_frames = {}
for idx, fr in enumerate(data["frames"]):
    pose_frames.setdefault(fr["pose"], []).append((idx, fr))

new_atlas = Image.new("RGBA", (ATLAS_W, ATLAS_H), (0, 0, 0, 0))
clamped_frames = 0

# Poses where the character is upright enough that crown height (gh) is a faithful anatomical ruler
CROWN_SCALED_POSES = {
    "Idle8", "Walk8", "WalkB8", "WalkPass8", "Guard8",
    "Hurt8", "HurtRecover8", "CutRecover8"
}

for pose, items in pose_frames.items():
    raw_im = Image.open(os.path.join(RAW_DIR, f"{pose}-v1.png")).convert("RGBA")
    cw, ch = raw_im.width // 4, raw_im.height // 2

    raw_cells = []
    crown_scales = []
    height_scales = []
    for idx, fr in items:
        d = fr["direction"]
        rc = raw_im.crop(((d % 4) * cw, (d // 4) * ch, (d % 4 + 1) * cw, (d // 4 + 1) * ch))
        info = analyze_raw_cell(rc)

        r = fr["rect"]
        oc = old_atlas.crop((r["x"], old_H - (r["y"] + r["height"]), r["x"] + r["width"], old_H - r["y"]))
        ob = oc.getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox()
        oh = (ob[3] - ob[1]) if ob else 130

        height_scales.append((2.0 * oh) / info["h"])
        if info["gh"] > 20 and idle_2x_gh[d] > 10:
            crown_scales.append(idle_2x_gh[d] / info["gh"])
        raw_cells.append((idx, fr, rc, info))

    if pose == "Idle8":
        pose_scales = [idle_scale[fr["direction"]] for _, fr, _, _ in raw_cells]
    elif pose in CROWN_SCALED_POSES and len(crown_scales) == 8:
        # Use single uniform median anatomical scale across the entire sheet so all 8 dirs share exact proportion!
        med_crown_sc = sorted(crown_scales)[len(crown_scales) // 2]
        pose_scales = [med_crown_sc] * 8
    else:
        # For dynamic combat/dodge/fall/dead poses, use sheet-uniform median height scale (no per-frame pulsing!)
        med_h_sc = sorted(height_scales)[len(height_scales) // 2]
        pose_scales = [med_h_sc] * 8

    print(f"{pose:14s}: scale={pose_scales[0]:.4f} (crown_med={sorted(crown_scales)[len(crown_scales)//2] if crown_scales else 0:.4f})")

    for (idx, fr, rc, info), sc in zip(raw_cells, pose_scales):
        rb = rc.getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox()
        if rb:
            rc_crop = rc.crop((max(0, rb[0] - 2), max(0, rb[1] - 2), min(rc.width, rb[2] + 2), min(rc.height, rb[3] + 2)))
        else:
            rc_crop = rc

        nw = max(1, int(round(rc_crop.width * sc)))
        nh = max(1, int(round(rc_crop.height * sc)))
        if nw > CELL or nh > CELL:
            fit = min(CELL / nw, CELL / nh)
            nw = max(1, int(round(nw * fit)))
            nh = max(1, int(round(nh * fit)))

        scaled = rc_crop.resize((nw, nh), Image.Resampling.LANCZOS)
        pelvis_x, foot_y = find_pelvis_torso_x_and_foot_y(scaled)

        px = int(round(CELL / 2.0 - pelvis_x))
        py = int(round(TARGET_FOOT_Y - foot_y))

        clamped_px = max(0, min(CELL - nw, px))
        clamped_py = max(0, min(CELL - nh, py))
        if clamped_px != px or clamped_py != py:
            clamped_frames += 1

        final_pelvis_x = clamped_px + pelvis_x
        final_foot_y = clamped_py + foot_y

        old_r = fr["rect"]
        col = old_r["x"] // 244
        old_row_top = (old_H - (old_r["y"] + old_r["height"])) // 244
        ax = col * CELL
        ay_top = old_row_top * CELL

        cell_img = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
        cell_img.paste(scaled, (clamped_px, clamped_py), scaled)
        new_atlas.paste(cell_img, (ax, ay_top), cell_img)

        unity_y = ATLAS_H - (ay_top + CELL)
        fr["rect"] = {"x": ax, "y": unity_y, "width": CELL, "height": CELL}
        fr["pivot"] = {
            "x": round(final_pelvis_x / CELL, 6),
            "y": round((CELL - final_foot_y) / CELL, 6)
        }

        if pose == "Idle8" and fr["direction"] == 0:
            sb = cell_img.getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox()
            if sb:
                fr["previewRect"] = {
                    "x": ax + sb[0],
                    "y": unity_y + (CELL - sb[3]),
                    "width": sb[2] - sb[0],
                    "height": sb[3] - sb[1]
                }

data["ppu"] = 136

out_png = os.path.join(WT, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStories.png")
out_json = os.path.join(WT, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStories.json")
new_atlas.save(out_png, "PNG")
with open(out_json, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=2)
    f.write("\n")

with open(META_PATH, "r", encoding="utf-8") as f:
    meta = f.read()
meta = re.sub(r"maxTextureSize:\s*\d+", "maxTextureSize: 8192", meta)
with open(META_PATH, "w", encoding="utf-8") as f:
    f.write(meta)

print(f"Saved {out_png} ({new_atlas.size}), ppu={data['ppu']}, clamped={clamped_frames}")
