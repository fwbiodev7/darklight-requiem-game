"""Original DARKLIGHT gold lightning FX. Deterministic Pillow pixel drawing, no source artwork.
Rebuild: python Tools/DrawThunderFX.py. Four RGBA atlases: 12 frames, 4x3, 64px cells.
Strike pivot is bottom-center; other pivots center. Dodge/trail authored towards +X.
"""
from pathlib import Path
import math
import random
import uuid
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Darklight/Resources/Darklight/PixelFX"
GOLD = (255, 193, 44)
CORE = (255, 247, 190)
AMBER = (177, 95, 12)

def line(draw, points, alpha=255, width=1):
    points = [(round(x), round(y)) for x, y in points]
    draw.line(points, fill=(*AMBER, alpha // 2), width=width + 4)
    draw.line(points, fill=(*GOLD, alpha), width=width + 2)
    draw.line(points, fill=(*CORE, alpha), width=width)

def frame(kind, index):
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    rng = random.Random(20261225 + index // 3)
    t = index / 11
    alpha = max(10, round(255 * (1 - t) ** .8))
    if kind == "strike":
        # Main channel reaches the authored bottom pivot; residual branches fade in place.
        pts = [(32, 0), (27, 10), (36, 18), (25, 30), (35, 37), (29, 49), (32, 63)]
        line(d, pts, alpha, 2 if index < 4 else 1)
        for x, y, side in [(27, 10, -1), (36, 18, 1), (25, 30, -1), (35, 37, 1)]:
            reach = 7 + round(5 * math.sin(t * math.pi))
            line(d, [(x, y), (x + side * reach, y + 5), (x + side * (reach - 3), y + 11)], alpha // 2)
        if index < 6:
            line(d, [(25 - index, 61), (32, 57), (39 + index, 61)], alpha)
    elif kind == "ground":
        radius = 5 + t * 24
        ring = [(32 + math.cos(a) * radius, 33 + math.sin(a) * radius * .42)
                for a in [j * math.pi / 8 for j in range(17)]]
        line(d, ring, alpha)
        for j in range(7):
            a = j * math.tau / 7
            r = radius * (.9 + rng.random() * .25)
            pts = [(32, 33), (32 + math.cos(a + .2) * r * .5, 33 + math.sin(a + .2) * r * .28),
                   (32 + math.cos(a) * r, 33 + math.sin(a) * r * .55)]
            line(d, pts, alpha, 1)
    elif kind == "dodge":
        # Tapered electrical wake: direction +X; no circular magical glyph.
        for lane in range(3):
            y = 21 + lane * 11
            x = 5 + round(t * 13)
            pts = [(x, y), (x + 11, y - 3), (x + 18, y + 3), (x + 26, y - 2), (57, 32)]
            line(d, pts, alpha, 1)
    else:
        # Angular hammer swing, discrete corners instead of a sword crescent.
        shift = round(t * 6)
        pts = [(12 + shift, 10), (30 + shift, 14), (45 + shift, 26), (51, 41), (43, 52)]
        line(d, pts, alpha, 2 if index < 5 else 1)
        line(d, [(11 + shift, 15), (27 + shift, 18), (39 + shift, 29), (44, 41)], alpha // 2)
        for x, y in pts[1:]:
            if index < 8:
                line(d, [(x, y), (min(61, x + 5), y - 4), (min(61, x + 8), y - 2)], alpha // 2)
    # Sparse pixel motes move out, fade, and never introduce a full-frame flash.
    for j in range(5):
        a = j * 2.4
        x = round(32 + math.cos(a) * (10 + t * 17))
        y = round((52 if kind == "strike" else 32) + math.sin(a) * (5 + t * 13))
        if 1 <= x < 62 and 1 <= y < 62:
            d.rectangle((x, y, x + 1, y + 1), fill=(*GOLD, alpha // 2))
    return im

def build():
    OUT.mkdir(parents=True, exist_ok=True)
    template = (OUT / "veil-impact.png.meta").read_text(encoding="utf-8")
    for kind in ("strike", "ground", "dodge", "trail"):
        sheet = Image.new("RGBA", (256, 192))
        for i in range(12):
            cell = frame(kind, i)
            assert cell.getbbox(), (kind, i)
            sheet.paste(cell, ((i % 4) * 64, (i // 4) * 64))
        path = OUT / ("thunder-" + kind + ".png")
        sheet.save(path)
        meta = path.with_suffix(".png.meta")
        if not meta.exists():
            import re
            meta.write_text(re.sub(r"guid: [0-9a-f]+", "guid: " + uuid.uuid4().hex, template, count=1), encoding="utf-8")
        print(path.name, sheet.size, path.stat().st_size)

if __name__ == "__main__":
    build()
