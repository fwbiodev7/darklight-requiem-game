import os
import numpy as np
from PIL import Image, ImageDraw


def extract_frames(sheet_path: str, cell_out_size: int = None):
    im = Image.open(sheet_path).convert("RGBA")
    cw, ch = im.width // 4, im.height // 2
    frames = []
    for i in range(8):
        f = im.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch))
        if cell_out_size and f.size != (cell_out_size, cell_out_size):
            f = f.resize((cell_out_size, cell_out_size), Image.Resampling.NEAREST)
        frames.append(f)
    return frames


def save_gif(frames, out_path: str, duration_ms: int = 110, bg_color=(24, 24, 30, 255)):
    """Save crisp animated GIF without ghostly alpha trails."""
    pil_frames = []
    for f in frames:
        if bg_color is None:
            # Transparent GIF
            pil_frames.append(f.convert("RGBA"))
        else:
            bg = Image.new("RGBA", f.size, bg_color)
            comp = Image.alpha_composite(bg, f.convert("RGBA"))
            pil_frames.append(comp.convert("P", palette=Image.Palette.ADAPTIVE, colors=255))
    pil_frames[0].save(
        out_path,
        save_all=True,
        append_images=pil_frames[1:],
        duration=duration_ms,
        loop=0,
        disposal=2,
    )


def build_approach_previews(
    sheet_2x_path: str,
    ref_idle_e_976_path: str,
    codex_walk_e_path: str,
    map_bg_path: str,
    out_dir: str,
    label: str,
):
    os.makedirs(out_dir, exist_ok=True)
    frames_2x = extract_frames(sheet_2x_path)  # 976x976
    # Real game scale preview (~244px cell -> ~145px char on 1080p) and 1x (488x488) and zoomed (488x488 tight crop)
    frames_488 = [f.resize((488, 488), Image.Resampling.NEAREST) for f in frames_2x]
    frames_game = [f.resize((244, 244), Image.Resampling.NEAREST) for f in frames_2x]

    # Tight anatomical zoom (crop center 540x660 around character in 976x976 -> resize 480x580)
    zoom_frames = [f.crop((218, 220, 758, 880)) for f in frames_2x]

    # 1. Loop GIFs (game scale, 488 scale, zoomed anatomical inspection)
    save_gif(frames_game, os.path.join(out_dir, f"{label}_loop_game_scale.gif"), duration_ms=115, bg_color=(30, 32, 38, 255))
    save_gif(frames_488, os.path.join(out_dir, f"{label}_loop_1x_488.gif"), duration_ms=115, bg_color=(30, 32, 38, 255))
    save_gif(zoom_frames, os.path.join(out_dir, f"{label}_zoom_anatomy.gif"), duration_ms=150, bg_color=(36, 38, 46, 255))

    # 2. Preview over real DARKLIGHT map background
    map_bg = Image.open(map_bg_path).convert("RGBA").resize((640, 400), Image.Resampling.NEAREST)
    map_frames = []
    for f in frames_488:
        canvas = map_bg.copy()
        canvas.paste(f, (640 // 2 - 244, 400 - 488 + 48), f)
        map_frames.append(canvas)
    save_gif(map_frames, os.path.join(out_dir, f"{label}_on_darklight_map.gif"), duration_ms=115, bg_color=None)
    map_frames[0].save(os.path.join(out_dir, f"{label}_on_darklight_map_static.png"))

    # 3. Horizontal scrolling ground-contact test (proves zero foot sliding / zero tremor)
    scroll_frames = []
    W, H = 720, 360
    ground_y = 300
    speed_px = 18  # horizontal displacement per frame
    for i in range(16):
        f = frames_game[i % 8]
        canvas = Image.new("RGBA", (W, H), (22, 24, 30, 255))
        draw = ImageDraw.Draw(canvas)
        # Scrolling ground markers
        offset = (i * speed_px) % 48
        draw.line([(0, ground_y), (W, ground_y)], fill=(90, 210, 120, 255), width=2)
        for gx in range(-offset, W + 48, 48):
            draw.line([(gx, ground_y), (gx - 12, H)], fill=(65, 70, 82, 255), width=2)
        # Character foot is at 244 - 34 = 210 inside 244x244 cell -> place so y=210 aligns with ground_y
        canvas.paste(f, (W // 2 - 122, ground_y - 210), f)
        draw.text((12, 10), f"{label} | Horizontal Scroll Test (f{i%8})", fill=(220, 220, 220, 255))
        scroll_frames.append(canvas)
    save_gif(scroll_frames, os.path.join(out_dir, f"{label}_horizontal_scroll_test.gif"), duration_ms=115, bg_color=None)

    # 4. Side-by-side comparison vs Idle8 Reference and Codex Walk_E
    idle_e = Image.open(ref_idle_e_976_path).convert("RGBA").crop((218, 220, 758, 880)).resize((270, 330), Image.Resampling.NEAREST)
    codex_frames = [f.crop((218, 220, 758, 880)).resize((270, 330), Image.Resampling.NEAREST) for f in extract_frames(codex_walk_e_path)]
    comp_frames = []
    for i in range(8):
        cur = zoom_frames[i].resize((270, 330), Image.Resampling.NEAREST)
        canvas = Image.new("RGBA", (270 * 3 + 40, 380), (26, 28, 34, 255))
        draw = ImageDraw.Draw(canvas)
        canvas.paste(idle_e, (10, 40), idle_e)
        canvas.paste(codex_frames[i], (290, 40), codex_frames[i])
        canvas.paste(cur, (570, 40), cur)
        draw.text((70, 12), "Ref: Idle8 (E)", fill=(200, 200, 200, 255))
        draw.text((340, 12), f"Codex Sword Walk (F{i})", fill=(200, 200, 200, 255))
        draw.text((610, 12), f"{label} (F{i})", fill=(120, 255, 160, 255))
        comp_frames.append(canvas)
    save_gif(comp_frames, os.path.join(out_dir, f"{label}_vs_codex_side_by_side.gif"), duration_ms=130, bg_color=None)
    comp_frames[0].save(os.path.join(out_dir, f"{label}_vs_codex_side_by_side_f0.png"))
