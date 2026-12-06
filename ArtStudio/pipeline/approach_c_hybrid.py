import os
import numpy as np
from PIL import Image


def neutralize_tinted_pants_and_boots(cell_im: Image.Image) -> Image.Image:
    """
    Recolor red/blue pose-guide tint on pants/boots back to Ultimate Loki's canonical
    dark charcoal/warm-umber palette, preserving shading, folds, and dark outlines.
    Only touches lower body (below belt, y > 48% of character) where high-saturation
    red or blue pixels appear; leaves cape gold veins and skin untouched.
    """
    arr = np.array(cell_im).astype(np.float32)
    alpha = arr[:, :, 3]
    ys, xs = np.where(alpha > 24)
    if len(ys) == 0:
        return cell_im
    ymin, ymax = ys.min(), ys.max()
    ch = ymax - ymin + 1

    # Lower body region: belt & below (0.50*ch to 1.0*ch)
    y_grid = np.arange(arr.shape[0])[:, None]
    lower_mask = (y_grid >= (ymin + 0.50 * ch)) & (alpha > 24)

    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(1.0, mx), 0.0)

    # Detect red-tinted pants/boots (R dominant, low G/B, sat > 0.25)
    red_tint = lower_mask & (r > g + 20) & (r > b + 20) & (sat > 0.25)
    # Detect blue-tinted pants/boots (B dominant, low R, sat > 0.25)
    blue_tint = lower_mask & (b > r + 20) & (b > g + 10) & (sat > 0.25)

    tint_mask = red_tint | blue_tint
    if np.any(tint_mask):
        # Compute perceptual luminance and map to canonical dark charcoal-plum-brown (#1B171B .. #4D4047)
        lum = (0.299 * r + 0.587 * g + 0.114 * b)
        # Scale luminance down slightly for red/blue so brightness matches canonical dark trousers
        target_lum = np.clip(lum * 0.52, 16.0, 92.0)
        # Canonical warm-charcoal tint ratio: R=1.06, G=0.95, B=1.02
        arr[tint_mask, 0] = np.clip(target_lum[tint_mask] * 1.06, 0, 255)
        arr[tint_mask, 1] = np.clip(target_lum[tint_mask] * 0.95, 0, 255)
        arr[tint_mask, 2] = np.clip(target_lum[tint_mask] * 1.02, 0, 255)

    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def reorder_and_clean_approach_b_for_c(raw_jpg_path: str, out_raw_c_path: str):
    """
    Load Approach B 4x2 raw sheet, clean background, neutralize red/blue pants tint,
    and arrange frames in optimal alternating walk order:
      [0] F0 (Contact A) -> [1] F1 (Down A) -> [2] F2 (Passing A) -> [3] F3 (High A)
      [4] F4 (Contact B) -> [5] F5 (Down B) -> [6] F6 (Passing B) -> [7] F7 (High B)
    """
    from postprocess_and_normalize import remove_background_clean
    im = Image.open(raw_jpg_path).convert("RGBA")
    cw, ch = im.width // 4, im.height // 2

    cells = []
    for i in range(8):
        c = im.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch))
        c = remove_background_clean(c)
        c = neutralize_tinted_pants_and_boots(c)
        cells.append(c)

    # Order: keep 0..7 sequence (already generated from F0..F7 pose sheet)
    out = Image.new("RGBA", (cw * 4, ch * 2), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        out.paste(c, ((i % 4) * cw, (i // 4) * ch), c)
    out.save(out_raw_c_path)
    return out_raw_c_path
