import os
import json
from PIL import Image
import numpy as np

OUT_DIR = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\references"
os.makedirs(OUT_DIR, exist_ok=True)

TECH_STAB = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201"
USER_UPLOADS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da\.user_uploaded"

# 1. Extract Ultimate Loki Idle8 East (index 6 in 4x2 grid -> col 2, row 1)
idle8_path = os.path.join(TECH_STAB, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStoriesV3_UltimateLoki_Idle8.png")
idle8 = Image.open(idle8_path).convert("RGBA")
cw, ch = idle8.width // 4, idle8.height // 2  # 976x976
idle_e = idle8.crop((2 * cw, 1 * ch, 3 * cw, 2 * ch))
idle_e.save(os.path.join(OUT_DIR, "loki_idle_e_976.png"))

# Also save tight-cropped 512x512 version for image-generator conditioning
arr = np.array(idle_e)
ys, xs = np.where(arr[:, :, 3] > 24)
cx = (xs.min() + xs.max()) // 2
cy = (ys.min() + ys.max()) // 2
half = max(ys.max() - ys.min(), xs.max() - xs.min()) // 2 + 48
crop_box = (max(0, cx - half), max(0, cy - half), min(cw, cx + half), min(ch, cy + half))
idle_e_tight = idle_e.crop(crop_box).resize((512, 512), Image.Resampling.NEAREST)
idle_e_tight.save(os.path.join(OUT_DIR, "loki_idle_e_tight512.png"))

# 2. Extract Codex Walk_E (sword walk) for comparison
walk_e_path = os.path.join(TECH_STAB, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStoriesV3_UltimateLoki_Walk_E.png")
walk_e = Image.open(walk_e_path).convert("RGBA")
walk_e.resize((2048, 1024), Image.Resampling.NEAREST).save(os.path.join(OUT_DIR, "codex_loki_walk_e_2048.png"))

# 3. Extract user-uploaded East arcane hand-raise pose (media_1796587253772_9b5c13cb.png) frame 3 & 4
hand_sheet = Image.open(os.path.join(USER_UPLOADS, "media_1796587253772_9b5c13cb.png")).convert("RGBA")
hcw, hch = hand_sheet.width // 4, hand_sheet.height // 2
hand_ready = hand_sheet.crop((3 * hcw, 0, 4 * hcw, hch))
hand_ready.save(os.path.join(OUT_DIR, "loki_arcane_hand_e_256.png"))
hand_sheet.save(os.path.join(OUT_DIR, "loki_arcane_hand_sheet_1024.png"))

# 4. Extract green magic reference
magic_sheet = Image.open(os.path.join(USER_UPLOADS, "media_1796587253768_eda7e3f0.png")).convert("RGBA")
magic_sheet.save(os.path.join(OUT_DIR, "loki_magic_fx_ref.png"))

# 5. Extract real DARKLIGHT map background crop (ApprovedMaps/01/Map.png)
map_path = os.path.join(TECH_STAB, r"Assets\Darklight\Resources\Darklight\ApprovedMaps\01\Map.png")
bg = Image.open(map_path).convert("RGBA")
# Pick a nice playable ground region near center
mw, mh = bg.size
bg_crop = bg.crop((mw // 2 - 480, mh // 2 - 270, mw // 2 + 480, mh // 2 + 270))
bg_crop.save(os.path.join(OUT_DIR, "darklight_map01_bg.png"))

# 6. Extract canonical palette stats from idle_e
opaque = arr[arr[:, :, 3] > 200][:, :3]
# Quantize top 32 colors
q_im = Image.fromarray(arr).quantize(colors=32, method=Image.Quantize.FASTOCTREE)
pal = q_im.getpalette()[:32 * 3]
colors = [[pal[i], pal[i + 1], pal[i + 2]] for i in range(0, len(pal), 3)]
meta = {
    "idle_e_size": list(idle_e.size),
    "idle_e_char_bbox": [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())],
    "idle_e_char_height": int(ys.max() - ys.min() + 1),
    "idle_e_foot_from_bottom": int(ch - 1 - ys.max()),
    "map_size": list(bg.size),
    "top_colors_rgb": colors[:16],
}
with open(os.path.join(OUT_DIR, "reference_metrics.json"), "w", encoding="utf-8") as f:
    json.dump(meta, f, indent=2)

print("Extracted references successfully:", json.dumps(meta, indent=2))
