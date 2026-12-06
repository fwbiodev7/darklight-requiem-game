import os
import json
import math
import shutil
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from preview_generator import save_gif

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
ARTIFACTS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da"
OUT = os.path.join(BASE, "benchmark_02_rajada_arcana_v2")
B02_V1 = os.path.join(BASE, "benchmark_02_rajada_arcana")
os.makedirs(OUT, exist_ok=True)

MAP_BG = os.path.join(BASE, "references", "darklight_map01_bg.png")
REF_IDLE_976 = os.path.join(BASE, "references", "loki_idle_e_976.png")


def draw_timeline_strand(draw: ImageDraw.ImageDraw, pts, w_start: float, w_end: float, alpha_start: int, alpha_end: int, has_core: bool = True):
    """Draw a fluid, tapering organic timeline strand with gradual tail dissipation."""
    n = len(pts)
    if n < 2:
        return
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = max(1, int(round(w_start * (1 - t) + w_end * t)))
        a = int(round(alpha_start * (1 - t) + alpha_end * t))
        if a < 18:
            continue
        draw.line([pts[i], pts[i + 1]], fill=(6, 62, 22, min(255, int(a * 0.92))), width=w + 3)
        draw.line([pts[i], pts[i + 1]], fill=(32, 215, 92, a), width=w)
        if has_core and w >= 2 and a > 90:
            draw.line([pts[i], pts[i + 1]], fill=(232, 255, 240, min(255, a)), width=max(1, w // 2))


def build_hand_fx_v2():
    """
    Component B v2: Visually distinct stages:
      - F0: Subtle ready spark
      - F1-F3 (Concentracao): Inward-spiraling timeline threads converging onto palm singularity
      - F4-F5 (Liberacao): Directional forward burst cone + shockwave ring + streaming tendrils
      - F6-F7 (Recuperacao): Upward-drifting slackened wisps + dimming embers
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
            # Postura inicial: faint pulse
            gd.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(24, 200, 85, 55))
            gd.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(225, 255, 235, 160))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=5))
            for k in range(3):
                ang = k * 2.09 + 0.4
                pts = [(cx + math.cos(ang + t * 0.6) * (6 + t * 18), cy + math.sin(ang + t * 0.6) * (6 + t * 18)) for t in np.linspace(0, 1, 7)]
                draw_timeline_strand(fd, pts, 2.2, 1.0, 200, 40)

        elif i in (1, 2, 3):
            # CONCENTRACAO: inward spiral converging toward tightening white-green singularity
            intensity = (i / 3.0)
            r_aura = int(28 + 18 * intensity)
            r_core = int(7 + 13 * intensity)
            gd.ellipse([cx - r_aura, cy - r_aura, cx + r_aura, cy + r_aura], fill=(26, 215, 90, int(70 + 65 * intensity)))
            gd.ellipse([cx - r_core, cy - r_core, cx + r_core, cy + r_core], fill=(240, 255, 245, int(190 + 60 * intensity)))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=6))

            n_strands = 4 + i
            outer_r = 72 - i * 10
            for k in range(n_strands):
                ang0 = k * (2 * math.pi / n_strands) + i * 0.55
                pts = []
                for s in range(12):
                    t = s / 11.0
                    # Spiral inward from outer_r -> 0
                    r = outer_r * (1.0 - t)
                    ang = ang0 + t * 1.45
                    pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
                draw_timeline_strand(fd, pts, 1.0, 3.6, 45, 245)
                # Secondary branch splitting near midpoint
                if k % 2 == 0:
                    mp = pts[5]
                    bpts = [(mp[0] + math.cos(ang0 + 0.9) * bt * 18, mp[1] + math.sin(ang0 + 0.9) * bt * 18) for bt in np.linspace(0, 1, 5)]
                    draw_timeline_strand(fd, bpts, 2.0, 1.0, 180, 35, has_core=False)

        elif i in (4, 5):
            # LIBERACAO: directional forward launch cone + shockwave ring
            is_peak = (i == 4)
            gd.ellipse([cx - 24, cy - 44, cx + 82, cy + 44], fill=(32, 230, 98, 125 if is_peak else 75))
            gd.ellipse([cx - 10, cy - 18, cx + 32, cy + 18], fill=(255, 255, 250, 245 if is_peak else 170))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=7))

            # Expanding shockwave ring tilted slightly forward
            rw, rh = (20, 42) if is_peak else (28, 52)
            rx = cx + (18 if is_peak else 34)
            fd.arc([rx - rw, cy - rh, rx + rw, cy + rh], start=-75, end=75, fill=(210, 255, 225, 215 if is_peak else 120), width=3 if is_peak else 2)

            n_strands = 6 if is_peak else 4
            length = 112 if is_peak else 84
            for k in range(n_strands):
                ang = -0.58 + (k / max(1, n_strands - 1)) * 1.16
                pts = []
                for s in range(12):
                    t = s / 11.0
                    wiggle = math.sin(t * 5.0 + k * 1.4 + i) * 0.22 * (1 - t * 0.4)
                    pts.append((cx + math.cos(ang + wiggle) * t * length, cy + math.sin(ang + wiggle) * t * length))
                draw_timeline_strand(fd, pts, 4.5 if is_peak else 3.0, 1.0, 245, 30)

        else:
            # RECUPERACAO (F6-F7): slackened upward-drifting wisps & dimming embers
            fade = 1.0 if i == 6 else 0.55
            gd.ellipse([cx - 18, cy - 22, cx + 22, cy + 16], fill=(24, 200, 85, int(45 * fade)))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=6))
            for k in range(3 if i == 6 else 2):
                sx = cx + k * 8 - 8
                sy = cy - (i - 5) * 10
                pts = [(sx + math.sin(t * 4.0 + k) * 10, sy - t * 38 * fade) for t in np.linspace(0, 1, 9)]
                draw_timeline_strand(fd, pts, 2.2, 1.0, int(190 * fade), 20, has_core=(i == 6))

        # Discrete particles
        for p in range(4):
            ang = i * 0.9 + p * 1.57
            dist = 24 + (p % 2) * 16 + (16 if i in (4, 5) else 0)
            px = int(cx + math.cos(ang) * dist)
            py = int(cy + math.sin(ang) * dist)
            fd.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(45, 230, 105, 190))
            fd.point((px, py), fill=(245, 255, 245, 240))

        comp = Image.alpha_composite(glow, fil)
        frames.append(comp)
        sheet.paste(comp, ((i % 4) * cell, (i // 4) * cell), comp)

    p_fx = os.path.join(OUT, "b02_v2_hand_fx_spritesheet.png")
    sheet.save(p_fx)
    save_gif(frames, os.path.join(OUT, "b02_v2_hand_fx_loop.gif"), duration_ms=105, bg_color=(20, 22, 28, 255))
    return p_fx, frames


def build_projectile_v2():
    """
    Component C v2: Loki Timeline Arcane Blast Projectile (8 frames 4x2, 420x200/cell = 1680x400).
    - More organic, branched, fluid timeline strands
    - Upgraded luminous white-green multi-layered core
    - Gradual energy dissipation along the tail + wake motes
    """
    cw, ch = 420, 200
    sheet = Image.new("RGBA", (cw * 4, ch * 2), (0, 0, 0, 0))
    frames = []
    cy = ch // 2

    for i in range(8):
        glow = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow)
        fil = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        fd = ImageDraw.Draw(fil)

        if i <= 4:
            tail_x = 18 + (4 - i) * 28
            head_x = 382 - (4 - i) * 14

            # Soft outer emerald aura + intense tip bloom
            gd.ellipse([tail_x + 70, cy - 26, head_x + 14, cy + 26], fill=(22, 210, 88, 75))
            gd.ellipse([head_x - 52, cy - 22, head_x + 18, cy + 22], fill=(220, 255, 232, 165))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=7))

            # 4 fluid intertwined timeline strands with gradual tail dissipation (alpha_start=25 -> alpha_end=250 at head)
            strand_specs = [
                (18, 2.2, i * 0.85, 1.2, 4.8),
                (-16, 2.4, i * 0.85 + 1.8, 1.2, 4.8),
                (26, 1.7, i * 0.85 + 3.2, 1.0, 3.6),
                (-24, 1.9, i * 0.85 + 4.7, 1.0, 3.4),
            ]
            for amp, freq, ph, ws, we in strand_specs:
                pts = []
                steps = 32
                for s in range(steps + 1):
                    t = s / steps
                    x = tail_x + (head_x - 28 - tail_x) * t
                    env = math.sin(t * math.pi) * (0.45 + 0.55 * t)
                    y = cy + math.sin(t * freq * math.pi + ph) * amp * env + math.cos(t * 4.1 + ph) * 4.0 * env
                    pts.append((x, y))
                draw_timeline_strand(fd, pts, ws, we, 25, 250, has_core=True)

                # Organic timeline fork branches trailing off backward
                if len(pts) > 20:
                    bp = pts[16]
                    bpts = [(bp[0] - bt * 42, bp[1] + math.copysign(1, amp) * (bt * 22 + math.sin(bt * 3) * 5)) for bt in np.linspace(0, 1, 7)]
                    draw_timeline_strand(fd, bpts, 2.4, 1.0, 195, 20, has_core=False)

            # Multi-layered luminous white-green arrowhead core
            outer_tip = [
                (head_x + 16, cy),
                (head_x - 42, cy - 28),
                (head_x - 24, cy - 10),
                (head_x - 48, cy),
                (head_x - 24, cy + 10),
                (head_x - 42, cy + 28),
            ]
            fd.polygon(outer_tip, fill=(24, 195, 82, 255), outline=(6, 62, 22, 255))
            mid_tip = [(head_x + 12, cy), (head_x - 32, cy - 16), (head_x - 18, cy), (head_x - 32, cy + 16)]
            fd.polygon(mid_tip, fill=(140, 255, 175, 255))
            core_tip = [(head_x + 8, cy), (head_x - 22, cy - 8), (head_x - 12, cy), (head_x - 22, cy + 8)]
            fd.polygon(core_tip, fill=(255, 255, 255, 255))

        else:
            # F5..F7: Fragmentation & gradual tail dissolution
            fade = (i - 4) / 3.0
            n_seg = max(2, 6 - (i - 4) * 2)
            gd.ellipse([100, cy - 16, 330, cy + 16], fill=(24, 210, 85, int(55 * (1 - fade))))
            glow = glow.filter(ImageFilter.GaussianBlur(radius=6))
            for k in range(n_seg):
                sx = 50 + k * 56 + (i - 4) * 16
                sy = cy + int(math.sin(k * 2.1 + i) * 22)
                pts = [(sx + t * 52, sy + math.sin(t * 3.5 + k) * 10) for t in np.linspace(0, 1, 8)]
                draw_timeline_strand(fd, pts, 2.5, 1.0, int(210 * (1 - fade * 0.7)), 25, has_core=(i == 5))

        # Wake motes & ring particles
        for p_idx in range(5):
            px = int(55 + p_idx * 72 + (i * 13) % 28)
            py = int(cy + (26 if p_idx % 2 == 0 else -26) + math.sin(i + p_idx * 1.4) * 7)
            a_p = max(45, 220 - p_idx * 15) if i <= 4 else max(30, 160 - (i - 4) * 40)
            fd.ellipse([px - 4, py - 4, px + 4, py + 4], outline=(35, 215, 90, a_p), width=2)
            fd.point((px, py), fill=(245, 255, 245, a_p))

        comp = Image.alpha_composite(glow, fil)
        frames.append(comp)
        sheet.paste(comp, ((i % 4) * cw, (i // 4) * ch), comp)

    p_proj = os.path.join(OUT, "b02_v2_projectile_spritesheet.png")
    sheet.save(p_proj)
    save_gif(frames, os.path.join(OUT, "b02_v2_projectile_loop.gif"), duration_ms=95, bg_color=(20, 22, 28, 255))
    return p_proj, frames


def main():
    p_fx, fx_frames = build_hand_fx_v2()
    p_proj, proj_frames = build_projectile_v2()

    # Reuse exact anatomical storyboard from Benchmark 02 v1 (preserved intact!)
    p_body = os.path.join(B02_V1, "b02_storyboard_body_8frames.png")
    with open(os.path.join(B02_V1, "b02_metadata.json"), "r", encoding="utf-8") as f:
        meta = json.load(f)
    anchors = meta["frames"]

    map_bg = Image.open(MAP_BG).convert("RGBA").resize((840, 460), Image.Resampling.NEAREST)
    body_sheet = Image.open(p_body).convert("RGBA")
    body_frames = [body_sheet.crop(((i % 4) * 488, (i // 4) * 488, (i % 4 + 1) * 488, (i // 4 + 1) * 488)) for i in range(8)]

    # Projectile horizontal travel preview over real DARKLIGHT map
    travel_frames = []
    for step in range(14):
        canvas = map_bg.copy()
        pf = proj_frames[min(7, step // 2 if step < 8 else (3 if step < 11 else min(7, 4 + (step - 10))))]
        canvas.paste(pf, (120 + step * 44, 186), pf)
        d = ImageDraw.Draw(canvas)
        d.text((14, 12), f"Benchmark 02 v2: Linhas Temporais Projectile Travel (step {step+1}/14)", fill=(230, 255, 235, 255))
        travel_frames.append(canvas)
    save_gif(travel_frames, os.path.join(OUT, "b02_v2_projectile_travel.gif"), duration_ms=85, bg_color=None)

    # Combined preview over real DARKLIGHT map
    comb_frames = []
    char_x, char_y = 40, -10
    for i in range(12):
        b_idx = min(7, i)
        canvas = map_bg.copy()
        canvas.paste(body_frames[b_idx], (char_x, char_y), body_frames[b_idx])
        hx, hy = anchors[b_idx]["handEmitXY_1x"]
        canvas.paste(fx_frames[b_idx], (char_x + hx - 128, char_y + hy - 128), fx_frames[b_idx])
        if i >= 4:
            pf = proj_frames[min(7, i - 4)]
            canvas.paste(pf, (char_x + hx + (i - 4) * 58 - 40, char_y + hy - 100), pf)
        d = ImageDraw.Draw(canvas)
        d.text((14, 12), f"Benchmark 02 v2 (Linhas Temporais) | F{b_idx}", fill=(255, 225, 130, 255))
        comb_frames.append(canvas)
    save_gif(comb_frames, os.path.join(OUT, "b02_v2_combined_on_map.gif"), duration_ms=105, bg_color=None)
    save_gif([f.resize((420, 230), Image.Resampling.NEAREST) for f in comb_frames], os.path.join(OUT, "b02_v2_game_scale.gif"), duration_ms=105, bg_color=None)

    # Side-by-side comparison with Idle8
    idle_e = Image.open(REF_IDLE_976).convert("RGBA").resize((488, 488), Image.Resampling.NEAREST)
    comp = Image.new("RGBA", (488 * 2 + 440, 520), (24, 26, 34, 255))
    comp.paste(idle_e, (10, 30), idle_e)
    comp.paste(body_frames[4], (500, 30), body_frames[4])
    comp.paste(fx_frames[4], (500 + anchors[4]["handEmitXY_1x"][0] - 128, 30 + anchors[4]["handEmitXY_1x"][1] - 128), fx_frames[4])
    comp.paste(proj_frames[3], (990, 170), proj_frames[3])
    dc = ImageDraw.Draw(comp)
    dc.text((160, 10), "Ref: Idle8 (E)", fill=(220, 220, 220, 255))
    dc.text((590, 10), "B02 v2 Storyboard F4 + FX (E)", fill=(255, 200, 110, 255))
    dc.text((1060, 10), "B02 v2 Linhas Temporais Projectile", fill=(120, 255, 160, 255))
    comp.save(os.path.join(OUT, "b02_v2_vs_idle_comparison.png"))

    for fname in [
        "b02_v2_hand_fx_spritesheet.png",
        "b02_v2_hand_fx_loop.gif",
        "b02_v2_projectile_spritesheet.png",
        "b02_v2_projectile_loop.gif",
        "b02_v2_projectile_travel.gif",
        "b02_v2_combined_on_map.gif",
        "b02_v2_game_scale.gif",
        "b02_v2_vs_idle_comparison.png",
    ]:
        shutil.copy2(os.path.join(OUT, fname), os.path.join(ARTIFACTS, fname))
    print("Benchmark 02 v2 refinement complete!")


if __name__ == "__main__":
    main()
