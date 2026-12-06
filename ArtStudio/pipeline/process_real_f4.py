import os
import shutil
import numpy as np
from PIL import Image, ImageDraw

from fix_benchmark01_v2 import clean_background_and_interior_pockets
from postprocess_and_normalize import analyze_cell
from preview_generator import save_gif

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
ARTIFACTS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da"
OUT = os.path.join(BASE, "benchmark_02_f4_tests")

RAW_F4 = os.path.join(OUT, "f4_flux_kontext_east_raw.png")
REF_IDLE_976 = os.path.join(BASE, "references", "loki_idle_e_976.png")
MAP_BG = os.path.join(BASE, "references", "darklight_map01_bg.png")

# 1. Clean background & interior white pockets + border halos
raw_im = Image.open(RAW_F4).convert("RGBA")
raw_im.save(os.path.join(OUT, "f4_flux_kontext_east_raw_rgba.png"))
clean_im = clean_background_and_interior_pockets(raw_im)
inf = analyze_cell(clean_im)

# 2. Scale uniformly to match Idle8 East (581px at 976x976, ~290px at 488x488)
# Lunge stance is slightly lower than upright idle (~94% height), so scale by 546 / inf['h'] at 2x
scale_2x = 546.0 / float(inf["h"])
crop = clean_im.crop((inf["xmin"], inf["ymin"], inf["xmax"] + 1, inf["ymax"] + 1))
nw = int(round(crop.width * scale_2x))
nh = int(round(crop.height * scale_2x))
scaled = crop.resize((nw, nh), Image.Resampling.NEAREST)

cell_2x = Image.new("RGBA", (976, 976), (0, 0, 0, 0))
local_px = (inf["pelvis_x"] - inf["xmin"]) * scale_2x
px = int(round(488.0 - local_px))
py = int(round(840 - nh + 1))
cell_2x.paste(scaled, (px, py), scaled)
cell_1x = cell_2x.resize((488, 488), Image.Resampling.NEAREST)

p_2x = os.path.join(OUT, "f4_real_processed_2x.png")
p_1x = os.path.join(OUT, "f4_real_processed_1x.png")
cell_2x.save(p_2x)
cell_1x.save(p_1x)

# 3. Load Linhas Temporais v2 Hand FX (F4) & Projectile (F0..F7)
fx_sheet = Image.open(os.path.join(BASE, "benchmark_02_rajada_arcana_v2", "b02_v2_hand_fx_spritesheet.png")).convert("RGBA")
fx_f4 = fx_sheet.crop((0, 256, 256, 512))  # F4 = col 0, row 1

proj_sheet = Image.open(os.path.join(BASE, "benchmark_02_rajada_arcana_v2", "b02_v2_projectile_spritesheet.png")).convert("RGBA")
proj_frames = [proj_sheet.crop(((i % 4) * 420, (i // 4) * 200, (i % 4 + 1) * 420, (i // 4 + 1) * 200)) for i in range(8)]

# Locate casting hand in cell_1x (rightmost opaque region in upper-mid torso)
arr1 = np.array(cell_1x)
ys1, xs1 = np.where(arr1[:, :, 3] > 24)
y_lo, y_hi = int(ys1.min() + 0.35 * (ys1.max() - ys1.min())), int(ys1.min() + 0.58 * (ys1.max() - ys1.min()))
hys, hxs = np.where(arr1[y_lo:y_hi, :, 3] > 24)
hx = int(np.percentile(hxs, 97))
hy = y_lo + int(np.median(hys[hxs >= hx - 20]))

# 4. Comparison image: Idle8 E vs Raw FLUX.1-Kontext vs Processed F4 vs F4 + Linhas Temporais FX
idle_1x = Image.open(REF_IDLE_976).convert("RGBA").resize((488, 488), Image.Resampling.NEAREST)
raw_488 = raw_im.resize((488, 488), Image.Resampling.NEAREST)
f4_with_fx = cell_1x.copy()
f4_with_fx.paste(fx_f4, (hx - 128, hy - 128), fx_f4)

comp = Image.new("RGBA", (488 * 4, 520), (24, 26, 34, 255))
comp.paste(idle_1x, (0, 32), idle_1x)
comp.paste(raw_488, (488, 32), raw_488)
comp.paste(cell_1x, (976, 32), cell_1x)
comp.paste(f4_with_fx, (1464, 32), f4_with_fx)
dc = ImageDraw.Draw(comp)
dc.text((160, 10), "1. Ref: Idle8 (E)", fill=(220, 220, 220, 255))
dc.text((610, 10), "2. Raw FLUX.1-Kontext F4", fill=(150, 220, 255, 255))
dc.text((1110, 10), "3. Processed F4 (RGBA, PPU 136)", fill=(120, 255, 160, 255))
dc.text((1560, 10), "4. F4 + Linhas Temporais Hand FX", fill=(230, 255, 170, 255))
p_comp = os.path.join(OUT, "f4_real_comparison.png")
comp.save(p_comp)

# 5. Real Map GIF: F4 Ultimate Loki firing Linhas Temporais Projectile on ApprovedMaps/01
map_bg = Image.open(MAP_BG).convert("RGBA").resize((840, 460), Image.Resampling.NEAREST)
gif_frames = []
cx, cy = 40, -10
for step in range(10):
    canvas = map_bg.copy()
    canvas.paste(cell_1x, (cx, cy), cell_1x)
    if step < 4:
        canvas.paste(fx_f4, (cx + hx - 128, cy + hy - 128), fx_f4)
    pf = proj_frames[min(7, step)]
    canvas.paste(pf, (cx + hx + step * 52 - 30, cy + hy - 100), pf)
    d = ImageDraw.Draw(canvas)
    d.text((14, 12), f"Ultimate Loki F4 (FLUX.1-Kontext) + Linhas Temporais | Step {step+1}/10", fill=(220, 255, 225, 255))
    gif_frames.append(canvas)

p_gif = os.path.join(OUT, "f4_real_on_darklight_map.gif")
save_gif(gif_frames, p_gif, duration_ms=95, bg_color=None)

# Copy to artifacts
for src, name in [
    (p_1x, "f4_real_processed_1x.png"),
    (p_comp, "f4_real_comparison.png"),
    (p_gif, "f4_real_on_darklight_map.gif"),
]:
    shutil.copy2(src, os.path.join(ARTIFACTS, name))

print("Processed F4 real deliverables:", {"hand_emit_1x": [hx, hy], "scaled_size": [nw, nh]})
