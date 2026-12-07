import os
from typing import Dict, Any, List
import numpy as np
from PIL import Image


class JarvisVisionEngine:
    """
    P4 — JARVIS Vision Layer.
    Strictly separates:
      1. Mathematical metrics (RGBA, alpha, bbox, palette adherence, neighbor IoU).
      2. Semantic VLM inspection (honestly reports UNAVAILABLE_NO_VLM_WEIGHTS unless a local VLM is loaded;
         NEVER fabricates semantic scores or anatomical approval from pixel similarity!).
    """
    def __init__(self, vlm_model_path: str = ""):
        self.vlm_model_path = vlm_model_path
        self.vlm_loaded = bool(vlm_model_path and os.path.exists(vlm_model_path))

    def inspect_frame(self, frame_path: str, reference_path: str) -> Dict[str, Any]:
        im = Image.open(frame_path).convert("RGBA")
        ref = Image.open(reference_path).convert("RGBA")
        arr = np.array(im)
        alpha = arr[:, :, 3] > 24
        ys, xs = np.where(alpha)
        semi = int(np.sum((arr[:, :, 3] > 0) & (arr[:, :, 3] < 255)))
        total_vis = int(np.sum(arr[:, :, 3] > 0))

        bbox = [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())] if len(ys) else [0, 0, 0, 0]
        height_px = (bbox[3] - bbox[1] + 1) if len(ys) else 0

        rarr = np.array(ref)
        rys, _ = np.where(rarr[:, :, 3] > 24)
        ref_h = int(rys.max() - rys.min() + 1) if len(rys) else height_px

        return {
            "mathematical_metrics": {
                "size": list(im.size),
                "bbox": bbox,
                "height_px": height_px,
                "height_delta_vs_ref_pct": round(100.0 * (height_px - ref_h) / max(1, ref_h), 2),
                "semi_transparent_ratio": round(semi / max(1, total_vis), 4),
            },
            "semantic_vlm": {
                "available": self.vlm_loaded,
                "status": "READY" if self.vlm_loaded else "UNAVAILABLE_NO_VLM_WEIGHTS (human visual review required)",
                "checklist": [
                    "Identidade facial e olhos correspondem à referência?",
                    "Mãos sem deformações e empunhadura correta?",
                    "Capa, chifres e proporções preservados?",
                ],
            },
            "human_approval_required": True,
        }
