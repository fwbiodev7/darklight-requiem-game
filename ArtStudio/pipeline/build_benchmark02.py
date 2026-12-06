import os
import json
import math
import shutil
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from preview_generator import save_gif

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
ARTIFACTS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da"
OUT = os.path.join(BASE, "benchmark_02_rajada_arcana")
os.makedirs(OUT, exist_ok=True)

MAP_BG = os.path.join(BASE, "references", "darklight_map01_bg.png")
REF_IDLE_976 = os.path.join(BASE, "references", "loki_idle_e_976.png")


def limb(p, angle_deg, length):
    rad = math.radians(angle_deg)
    return (p[0] + math.sin(rad) * length, p[1] + math.cos(rad) * length)


def build_storyboard_body():
    """
    Component A (Anatomical Storyboard — 8 frames 4x2, 488x488 per cell = 1952x976).
    Clearly labeled as ANATOMICAL STORYBOARD because image-generator quota is exhausted.
    """
    cell = 488
    cols, rows = 4, 2
    sheet = Image.new("RGBA", (cell * cols, cell * rows), (0, 0, 0, 0))
    numbered = Image.new("RGBA", (cell * cols, cell * rows), (24, 26, 32, 255))

    # (name, duration_ms, hip_dx, hip_dy, lean_deg, front_thigh, front_knee, back_thigh, back_knee, cast_arm, cast_forearm, off_arm, cape_lift_deg)
    choreo = [
        ("F0: Postura Inicial",     100,   0,   0,  4,  18, -14, -18, -10,  26,  52, -20,  18),
        ("F1: Antecipacao",         110, -14,   4, -8,  10, -20, -28, -22, -42,  35,  24,  10),
        ("F2: Concentracao",        120, -18,   8, -10,  8, -24, -30, -28, -30,  68,  30,  14),
        ("F3: Preparacao Disparo",  90,  -6,   3,  8,  26, -18, -24, -12,  10,  72,  -5,  26),
        ("F4: Disparo (Release)",   130,  18,   5, 18,  38, -22, -36,  -8,  84,   4, -42,  44),
        ("F5: Continuacao",         110,  14,   3, 14,  34, -18, -32, -10,  76,  12, -34,  52),
        ("F6: Recuperacao",         110,   6,   1,  7,  24, -16, -24, -12,  46,  42, -24,  32),
        ("F7: Retorno",             100,   0,   0,  4,  18, -14, -18, -10,  28,  50, -20,  20),
    ]

    ground_y = 420  # 488 - 68 = 420 (exact canonical foot plane)
    emit_anchors = []

    for idx, (label, dur, hdx, hdy, lean, ft, fk, bt, bk, ca, cfa, oa, cape_deg) in enumerate(choreo):
        c_trans = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        d = ImageDraw.Draw(c_trans)

        cx = 244 + hdx
        hip = (cx, 290 + hdy)
        neck = (hip[0] + math.sin(math.radians(lean)) * 78, hip[1] - math.cos(math.radians(lean)) * 78)
        head = (neck[0] + math.sin(math.radians(lean)) * 34, neck[1] - 34)

        # Back leg (Blue)
        b_knee = limb(hip, bt, 66)
        b_foot = limb(b_knee, bt + bk, 64)
        d.line([hip, b_knee, b_foot], fill=(50, 120, 235, 255), width=12)
        d.line([b_foot, (b_foot[0] + 22, min(ground_y, b_foot[1]))], fill=(50, 120, 235, 255), width=10)

        # Cape flow arc (Dark emerald + gold edge)
        cape_mid = (neck[0] - math.cos(math.radians(cape_deg)) * 75, neck[1] + 85 - math.sin(math.radians(cape_deg)) * 25)
        cape_tip = (neck[0] - math.cos(math.radians(cape_deg)) * 125, neck[1] + 155 - math.sin(math.radians(cape_deg)) * 48)
        d.polygon([neck, cape_mid, cape_tip, (hip[0] - 18, hip[1] + 55)], fill=(26, 46, 34, 210), outline=(215, 175, 65, 255))

        # Off-hand / balancing arm (Purple)
        o_elb = limb(neck, oa, 46)
        o_hand = limb(o_elb, oa + 15, 42)
        d.line([neck, o_elb, o_hand], fill=(165, 80, 220, 255), width=9)

        # Torso & shoulder line
        d.line([hip, neck], fill=(220, 220, 230, 255), width=14)
        # Front leg (Red-Orange)
        f_knee = limb(hip, ft, 66)
        f_foot = limb(f_knee, ft + fk, 64)
        d.line([hip, f_knee, f_foot], fill=(235, 85, 55, 255), width=12)
        d.line([f_foot, (f_foot[0] + 24, min(ground_y, f_foot[1]))], fill=(235, 85, 55, 255), width=10)

        # Casting arm (Emerald Green — open palm, NO sword)
        c_elb = limb(neck, ca, 48)
        c_hand = limb(c_elb, ca + cfa, 46)
        d.line([neck, c_elb, c_hand], fill=(40, 225, 110, 255), width=11)
        d.ellipse([c_hand[0] - 9, c_hand[1] - 9, c_hand[0] + 9, c_hand[1] + 9], fill=(200, 255, 215, 255), outline=(30, 180, 80, 255), width=2)

        # Head + Golden Horns
        d.ellipse([head[0] - 28, head[1] - 28, head[0] + 28, head[1] + 28], fill=(45, 38, 34, 255), outline=(235, 190, 90, 255), width=3)
        d.arc([head[0] - 24, head[1] - 62, head[0] + 32, head[1] - 8], start=165, end=350, fill=(235, 185, 55, 255), width=6)

        ox, oy = (idx % cols) * cell, (idx // cols) * cell
        sheet.paste(c_trans, (ox, oy), c_trans)

        # Numbered inspection sheet with ground line & emission crosshair
        c_num = Image.new("RGBA", (cell, cell), (28, 30, 38, 255))
        dn = ImageDraw.Draw(c_num)
        dn.line([(20, ground_y), (cell - 20, ground_y)], fill=(90, 200, 120, 255), width=2)
        c_num = Image.alpha_composite(c_num, c_trans)
        dn = ImageDraw.Draw(c_num)
        hx, hy = int(round(c_hand[0])), int(round(c_hand[1]))
        dn.line([(hx - 12, hy), (hx + 12, hy)], fill=(255, 255, 120, 255), width=1)
        dn.line([(hx, hy - 12), (hx, hy + 12)], fill=(255, 255, 120, 255), width=1)
        dn.text((14, 12), f"{label} ({dur}ms)", fill=(235, 235, 240, 255))
        dn.text((14, 28), f"STORYBOARD (COTA IA ESGOTADA)", fill=(255, 180, 90, 255))
        numbered.paste(c_num, (ox, oy), c_num)

        emit_anchors.append({"frame": idx, "label": label, "durationMs": dur, "handEmitXY_1x": [hx, hy]})

    p_body = os.path.join(OUT, "b02_storyboard_body_8frames.png")
    p_num = os.path.join(OUT, "b02_storyboard_numbered_sheet.png")
    sheet.save(p_body)
    numbered.save(p_num)

    # Storyboard GIF
    frames = [numbered.crop(((i % 4) * cell, (i // 4) * cell, (i % 4 + 1) * cell, (i // 4 + 1) * cell)) for i in range(8)]
    save_gif(frames, os.path.join(OUT, "b02_storyboard_anim.gif"), duration_ms=110, bg_color=None)
    return p_body, p_num, emit_anchors


def draw_organic_tendril_bolt(draw, x0, y0, x1, y1, amp, freq, phase, w_start, w_end):
    steps = 28
    pts = []
    for s in range(steps + 1):
        t = s / steps
        x = x0 + (x1 - x0) * t
        env = math.sin(t * math.pi)
        y = y0 + (y1 - y0) * t + math.sin(t * freq * math.pi + phase) * amp * env
        pts.append((x, y))
    for i in range(len(pts) - 1):
        t = i / (len(pts) - 1)
        w = max(1, int(round(w_start * (1 - t) + w_end * t)))
        draw.line([pts[i], pts[i + 1]], fill=(8, 77, 29, 225), width=w + 3)
        draw.line([pts[i], pts[i + 1]], fill=(38, 222, 95, 240), width=w)
        if w >= 2:
            draw.line([pts[i], pts[i + 1]], fill=(235, 255, 240, 245), width=max(1, w // 2))
    return pts


def build_hand_fx():
    """
    Component B: Independent Hand Concentration & Release FX (8 frames 4x2, 256x256 per cell = 1024x512).
    """
    cell = 256
    sheet = Image.new("RGBA", (cell * 4, cell * 2), (0, 0, 0, 0))
    cx, cy = 128, 128
    frames = []

    for i in range(8):
        glow = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        fil = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        fd = ImageDraw.Draw(fil)

        if i == 0:
            r_aura, r_core, n_t, length = 18, 6, 3, 22
        elif i == 1:
            r_aura, r_core, n_t, length = 26, 9, 4, 34
        elif i == 2:
            r_aura, r_core, n_t, length = 36, 14, 5, 48
        elif i == 3:
            r_aura, r_core, n_t, length = 42, 20, 6, 56
        elif i == 4:
            # Release burst! Directional forward cone + core flash
            r_aura, r_core, n_t, length = 54, 24, 6, 95
        elif i == 5:
            r_aura, r_core, n_t, length = 38, 12, 4, 68
        elif i == 6:
            r_aura, r_core, n_t, length = 22, 6, 3, 36
        else:
            r_aura, r_core, n_t, length = 12, 3, 2, 18

        gd.ellipse([cx - r_aura, cy - r_aura, cx + r_aura, cy + r_aura], fill=(30, 220, 90, 95))
        gd.ellipse([cx - r_core, cy - r_core, cx + r_core, cy + r_core], fill=(235, 255, 240, 200))
        glow = glow.filter(ImageFilter.GaussianBlur(radius=6))

        for k in range(n_t):
            if i in (4, 5):
                # Directional forward fan toward East (+X)
                ang = -0.65 + (k / max(1, n_t - 1)) * 1.3
            else:
                ang = i * 0.7 + k * (2 * math.pi / n_t)
            pts = []
            for s in range(10):
                t = s / 9.0
                wiggle = math.sin(t * 4.5 + i + k) * 0.35
                pts.append((cx + math.cos(ang + wiggle) * t * length, cy + math.sin(ang + wiggle) * t * length))
            for s in range(len(pts) - 1):
                t = s / (len(pts) - 1)
                w = max(1, int(round((5 if i in (3, 4) else 3) * (1 - t) + 1)))
                fd.line([pts[s], pts[s + 1]], fill=(8, 77, 29, 210), width=w + 2)
                fd.line([pts[s], pts[s + 1]], fill=(44, 228, 98, 235), width=w)
                if t < 0.65:
                    fd.line([pts[s], pts[s + 1]], fill=(235, 255, 240, 245), width=max(1, w // 2))

            # Discrete orbiting particles
            px = int(cx + math.cos(ang + 0.5) * (r_aura + 10 + (k % 2) * 8))
            py = int(cy + math.sin(ang + 0.5) * (r_aura + 8))
            fd.ellipse([px - 3, py - 3, px + 3, py + 3], fill=(40, 225, 95, 210))
            fd.point((px, py), fill=(245, 255, 245, 255))

        comp = Image.alpha_composite(glow, fil)
        frames.append(comp)
        sheet.paste(comp, ((i % 4) * cell, (i // 4) * cell), comp)

    p_fx = os.path.join(OUT, "b02_hand_fx_spritesheet.png")
    sheet.save(p_fx)
    save_gif(frames, os.path.join(OUT, "b02_hand_fx_loop.gif"), duration_ms=105, bg_color=(20, 22, 28, 255))
    return p_fx, frames


def build_projectile():
    """
    Component C: Independent Arcane Blast Projectile (8 frames 4x2, 384x192 per cell = 1536x384).
    Faithfully reproduces media_1796589247078_83a8a001.png: intertwined organic green tendrils,
    bright white-green arrowhead core, small haloed particles, and gradual dissolution.
    """
    cw, ch = 384, 192
    sheet = Image.new("RGBA", (cw * 4, ch * 2), (0, 0, 0, 0))
    frames = []

    for i in range(8):
        glow = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        fil = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        fd = ImageDraw.Draw(fil)

        cy = ch // 2
        if i <= 4:
            # Startup -> full intertwined bolt
            tail_x = 30 + (4 - i) * 26
            head_x = 345 - (4 - i) * 14
            # Outer green aura along bolt
            gd.ellipse([tail_x + 40, cy - 28, head_x + 12, cy + 28], fill=(24, 210, 85, 85))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=7))

            # 3 intertwined organic tendrils
            draw_organic_tendril_bolt(fd, tail_x, cy, head_x - 24, cy, 18, 2.5, i * 0.9, 2.0, 6.0)
            draw_organic_tendril_bolt(fd, tail_x + 15, cy, head_x - 24, cy, -16, 2.3, i * 0.9 + 1.6, 2.0, 6.0)
            draw_organic_tendril_bolt(fd, tail_x + 35, cy, head_x - 30, cy, 24, 1.8, i * 0.9 + 3.1, 1.5, 4.0)

            # Organic curved arrowhead tip with luminous white-green core
            tip = [
                (head_x + 10, cy),
                (head_x - 36, cy - 24),
                (head_x - 22, cy - 8),
                (head_x - 42, cy),
                (head_x - 22, cy + 8),
                (head_x - 36, cy + 24),
            ]
            fd.polygon(tip, fill=(28, 200, 85, 255), outline=(8, 77, 29, 255))
            inner_tip = [(head_x + 4, cy), (head_x - 26, cy - 11), (head_x - 16, cy), (head_x - 26, cy + 11)]
            fd.polygon(inner_tip, fill=(235, 255, 240, 255))
        else:
            # F5..F7: Fragmentation & gradual dissolution
            fade = (i - 4) / 3.0
            n_seg = max(2, 6 - (i - 4) * 2)
            gd.ellipse([90, cy - 18, 300, cy + 18], fill=(24, 210, 85, int(60 * (1 - fade))))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=6))
            for k in range(n_seg):
                sx = 60 + k * 52 + (i - 4) * 14
                sy = cy + int(math.sin(k * 1.9 + i) * 22)
                draw_organic_tendril_bolt(fd, sx, sy, sx + 48, sy + int(math.cos(k + i) * 14), 10, 1.5, k, 2.5, 1.0)

        # Small crisp ring/core particles
        for p_idx in range(4):
            px = int(80 + p_idx * 75 + (i * 11) % 30)
            py = int(cy + (26 if p_idx % 2 == 0 else -26) + math.sin(i + p_idx) * 6)
            fd.ellipse([px - 4, py - 4, px + 4, py + 4], outline=(35, 215, 90, 220), width=2)
            fd.point((px, py), fill=(240, 255, 245, 255))

        comp = Image.alpha_composite(glow, fil)
        frames.append(comp)
        sheet.paste(comp, ((i % 4) * cw, (i // 4) * ch), comp)

    p_proj = os.path.join(OUT, "b02_projectile_spritesheet.png")
    sheet.save(p_proj)
    save_gif(frames, os.path.join(OUT, "b02_projectile_loop.gif"), duration_ms=95, bg_color=(20, 22, 28, 255))
    return p_proj, frames


def build_b02_combined_and_travel(p_body_path, fx_frames, proj_frames):
    map_bg = Image.open(MAP_BG).convert("RGBA").resize((840, 460), Image.Resampling.NEAREST)
    body_sheet = Image.open(p_body_path).convert("RGBA")
    cw, ch = 488, 488
    body_frames = [body_sheet.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch)) for i in range(8)]

    with open(os.path.join(OUT, "b02_metadata.json"), "r", encoding="utf-8") as f:
        meta = json.load(f)
    anchors = meta["frames"]

    # 1. Projectile horizontal travel preview over real DARKLIGHT map
    travel_frames = []
    for step in range(14):
        canvas = map_bg.copy()
        pf = proj_frames[min(7, step // 2 if step < 8 else (3 if step < 11 else min(7, 4 + (step - 10))))]
        px = 140 + step * 44
        py = 190
        canvas.paste(pf, (px, py), pf)
        d = ImageDraw.Draw(canvas)
        d.text((14, 12), f"Component C: Arcane Projectile Travel (step {step+1}/14)", fill=(230, 255, 235, 255))
        travel_frames.append(canvas)
    save_gif(travel_frames, os.path.join(OUT, "b02_projectile_horizontal_travel.gif"), duration_ms=85, bg_color=None)

    # 2. Combined preview (Storyboard Body + Hand FX + Projectile) over real DARKLIGHT map
    comb_frames = []
    comb_zoom = []
    char_x, char_y = 40, -10
    for i in range(12):
        b_idx = min(7, i)
        canvas = map_bg.copy()
        bf = body_frames[b_idx]
        canvas.paste(bf, (char_x, char_y), bf)
        hx, hy = anchors[b_idx]["handEmitXY_1x"]
        fx = fx_frames[b_idx]
        canvas.paste(fx, (char_x + hx - 128, char_y + hy - 128), fx)

        if i >= 4:
            p_idx = min(7, i - 4)
            pf = proj_frames[p_idx]
            proj_x = char_x + hx + (i - 4) * 58 - 30
            proj_y = char_y + hy - 96
            canvas.paste(pf, (proj_x, proj_y), pf)

        d = ImageDraw.Draw(canvas)
        d.text((14, 12), f"Benchmark 02 Combined (Storyboard Body + Hand FX + Projectile) | F{b_idx}", fill=(255, 220, 120, 255))
        comb_frames.append(canvas)
        if i < 8:
            comb_zoom.append(canvas.crop((80, 40, 640, 440)))

    save_gif(comb_frames, os.path.join(OUT, "b02_combined_preview_on_map.gif"), duration_ms=105, bg_color=None)
    save_gif(comb_zoom, os.path.join(OUT, "b02_zoom_anatomy.gif"), duration_ms=130, bg_color=None)

    # Game-scale preview (50% scale)
    game_frames = [f.resize((420, 230), Image.Resampling.NEAREST) for f in comb_frames]
    save_gif(game_frames, os.path.join(OUT, "b02_game_scale.gif"), duration_ms=105, bg_color=None)

    # Visual comparison with Idle8 East
    idle_e = Image.open(REF_IDLE_976).convert("RGBA").resize((488, 488), Image.Resampling.NEAREST)
    comp_img = Image.new("RGBA", (488 * 2 + 420, 520), (24, 26, 34, 255))
    comp_img.paste(idle_e, (10, 30), idle_e)
    comp_img.paste(body_frames[4], (500, 30), body_frames[4])
    comp_img.paste(fx_frames[4], (500 + anchors[4]["handEmitXY_1x"][0] - 128, 30 + anchors[4]["handEmitXY_1x"][1] - 128), fx_frames[4])
    comp_img.paste(proj_frames[3], (1000, 170), proj_frames[3])
    dc = ImageDraw.Draw(comp_img)
    dc.text((160, 10), "Ref: Idle8 (E)", fill=(220, 220, 220, 255))
    dc.text((610, 10), "B02 Storyboard F4 + Hand FX (E)", fill=(255, 200, 110, 255))
    dc.text((1080, 10), "B02 Independent Projectile", fill=(120, 255, 160, 255))
    comp_img.save(os.path.join(OUT, "b02_vs_idle_comparison.png"))


def main():
    p_body, p_num, emit_anchors = build_storyboard_body()
    p_fx, fx_frames = build_hand_fx()
    p_proj, proj_frames = build_projectile()

    meta = {
        "schemaVersion": 1,
        "benchmark": "Benchmark_02_Rajada_Arcana",
        "character": "Fabius",
        "skin": "DeusDasHistorias",
        "form": "UltimateLoki",
        "arsenal": "PunhosArcanos",
        "attack": "RajadaArcana",
        "direction": "E",
        "status": "STORYBOARD_AND_FX_READY__BODY_BLOCKED_BY_IMAGE_GEN_QUOTA",
        "components": {
            "A_body": "b02_storyboard_body_8frames.png (Anatomical Storyboard 4x2, 488x488/cell, ppu 136)",
            "B_hand_fx": "b02_hand_fx_spritesheet.png (4x2, 256x256/cell)",
            "C_projectile": "b02_projectile_spritesheet.png (4x2, 384x192/cell)",
        },
        "frames": emit_anchors,
    }
    with open(os.path.join(OUT, "b02_metadata.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2)

    build_b02_combined_and_travel(p_body, fx_frames, proj_frames)

    # Copy all Benchmark 02 previews to Artifacts
    for fname in [
        "b02_storyboard_body_8frames.png",
        "b02_storyboard_numbered_sheet.png",
        "b02_storyboard_anim.gif",
        "b02_hand_fx_spritesheet.png",
        "b02_hand_fx_loop.gif",
        "b02_projectile_spritesheet.png",
        "b02_projectile_loop.gif",
        "b02_projectile_horizontal_travel.gif",
        "b02_combined_preview_on_map.gif",
        "b02_zoom_anatomy.gif",
        "b02_game_scale.gif",
        "b02_vs_idle_comparison.png",
    ]:
        shutil.copy2(os.path.join(OUT, fname), os.path.join(ARTIFACTS, fname))
    print("Benchmark 02 build complete!")


if __name__ == "__main__":
    main()
