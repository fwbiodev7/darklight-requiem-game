import os
import sys
import json
import time
import shutil
import hashlib
from typing import Dict, Any, List, Optional, Callable
import numpy as np
from PIL import Image, ImageDraw

_CUR = os.path.dirname(os.path.abspath(__file__))
_BASE = os.path.abspath(os.path.join(_CUR, ".."))
for _p in (_CUR, _BASE, os.path.join(_BASE, "pipeline")):
    if _p not in sys.path:
        sys.path.append(_p)

from local_sd_runner import generate_local_flux_klein, get_local_sd_status
from postprocess_and_normalize import remove_background_clean, analyze_cell
from art_studio_audit import audit_spritesheet

# Real measured RTX 3050 (6144 MiB VRAM, Driver 610.88, Vulkan da1c031 + flash-attn + easycache)
BENCHMARK_TURBO_S = 87.66
BENCHMARK_PRECISION_FRAME_S = 51.53


def estimate_production_time(strategy: str, num_frames: int = 8, expected_regen: int = 4) -> Dict[str, Any]:
    if strategy == "turbo":
        est = BENCHMARK_TURBO_S
    elif strategy == "precision":
        est = num_frames * BENCHMARK_PRECISION_FRAME_S
    else:  # jarvis_intelligent
        est = BENCHMARK_TURBO_S + expected_regen * BENCHMARK_PRECISION_FRAME_S
    return {
        "strategy": strategy,
        "estimated_seconds": round(est, 1),
        "estimated_minutes": round(est / 60.0, 2),
        "basis": f"RTX 3050 Vulkan+FlashAttn+EasyCache (Turbo={BENCHMARK_TURBO_S}s, Precision={BENCHMARK_PRECISION_FRAME_S}s/frame)",
    }


def select_strategy(task_type: str, speed_priority: bool = False) -> str:
    if task_type in ("prototype", "silhouette", "concept_grid") or speed_priority:
        return "turbo"
    if task_type in ("attack_keyframe", "hero_pose"):
        return "precision"
    return "jarvis_intelligent"


def evaluate_individual_frames(frames: List[Image.Image], canonical_ref: Image.Image) -> List[Dict[str, Any]]:
    """
    Objective technical + motion distinctiveness audit per frame.
    NOTE: Technical metrics (palette, alpha, IoU) NEVER certify anatomical or artistic quality —
    they only detect technical defects or stagnant/duplicated poses for selective Precision regen.
    """
    ref_arr = np.array(canonical_ref.convert("RGBA"))
    rys, _ = np.where(ref_arr[:, :, 3] > 24)
    ref_h = int(rys.max() - rys.min() + 1) if len(rys) else frames[0].height

    results = []
    masks = []
    for i, f in enumerate(frames):
        f_norm = f.convert("RGBA").resize((256, 256), Image.Resampling.NEAREST)
        arr = np.array(f_norm)
        alpha = arr[:, :, 3] > 24
        ys, xs = np.where(alpha)
        if len(ys) == 0:
            masks.append(np.zeros((256, 256), dtype=bool))
            results.append({"frame": i, "pass_technical": False, "reasons": ["EMPTY_FRAME"], "score_tech": 0})
            continue
        fh = int((ys.max() - ys.min() + 1) * (canonical_ref.height / 256.0))
        h_delta = abs(fh - ref_h) / max(1, ref_h)
        masks.append(alpha)
        reasons = []
        if h_delta > 0.25:
            reasons.append(f"HEIGHT_DELTA_{round(h_delta*100,1)}%")
        results.append({
            "frame": i,
            "height_px": fh,
            "height_delta_pct": round(h_delta * 100, 1),
            "reasons": reasons,
        })

    # Motion distinctiveness check against previous neighbor (detect stagnant poses)
    for i in range(len(frames)):
        prev_i = (i - 1) % len(frames)
        inter = int(np.sum(masks[i] & masks[prev_i]))
        union = int(np.sum(masks[i] | masks[prev_i]))
        iou = inter / max(1, union)
        results[i]["neighbor_iou"] = round(iou, 4)
        if iou > 0.90:
            results[i]["reasons"].append(f"STAGNANT_POSE_VS_F{prev_i}(IoU={round(iou,2)})")
        results[i]["needs_precision_regen"] = len(results[i]["reasons"]) > 0
        results[i]["technical_score"] = max(0, 100 - len(results[i]["reasons"]) * 35)
        results[i]["note"] = "Métrica técnica apenas; aprovação artística humana obrigatória."
    return results


def build_before_after_board(before_frames: List[Image.Image], after_frames: List[Image.Image], out_path: str):
    cw, ch = 244, 244
    board = Image.new("RGBA", (cw * 8, ch * 2 + 60), (14, 18, 22, 255))
    d = ImageDraw.Draw(board)
    d.text((12, 6), "ANTES (Turbo 4x2)", fill=(245, 185, 66, 255))
    d.text((12, ch + 34), "DEPOIS (JARVIS Intelligent — Preservados + Precision Seletivo)", fill=(46, 230, 100, 255))
    for i in range(min(8, len(before_frames), len(after_frames))):
        b = before_frames[i].resize((cw, ch), Image.Resampling.NEAREST)
        a = after_frames[i].resize((cw, ch), Image.Resampling.NEAREST)
        board.paste(b, (i * cw, 28), b)
        board.paste(a, (i * cw, ch + 56), a)
        d.text((i * cw + 8, 32), f"F{i}", fill=(200, 200, 200, 255))
        d.text((i * cw + 8, ch + 60), f"F{i}", fill=(120, 255, 160, 255))
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    board.save(out_path)
    return out_path


class JarvisIntelligentGenerator:
    """
    JARVIS Intelligent Generation Mode:
      1. Generate initial 4x2 sheet via Turbo (or load cached Turbo sheet).
      2. Audit all 8 frames individually; preserve approved/clean frames in persistent cache.
      3. Selectively regenerate flagged frames via Precision (512x512), conditioned on
         canonical reference + neighbor frame, up to max_retries_per_frame.
      4. Compile before/after comparison, run continuity audit, and log real timings.
    """
    def __init__(self, work_dir: str, generator_fn: Optional[Callable] = None):
        self.work_dir = work_dir
        os.makedirs(work_dir, exist_ok=True)
        self.cache_path = os.path.join(work_dir, "jarvis_frame_cache.json")
        self.generator_fn = generator_fn or generate_local_flux_klein

    def _load_cache(self) -> Dict[str, Any]:
        if os.path.exists(self.cache_path):
            with open(self.cache_path, "r", encoding="utf-8") as f:
                return json.load(f)
        return {}

    def _save_cache(self, data: Dict[str, Any]):
        with open(self.cache_path, "w", encoding="utf-8") as f:
            json.dump(data, f, indent=2, ensure_ascii=False)

    def run(
        self,
        job_id: str,
        prompt_base: str,
        canonical_ref_path: str,
        pose_descriptions: Optional[List[str]] = None,
        max_retries_per_frame: int = 2,
        seed_base: int = 108,
        steps: int = 20,
        character_id: str = "ultimate_loki",
        direction: str = "E",
    ) -> Dict[str, Any]:
        if not canonical_ref_path or not os.path.exists(canonical_ref_path):
            from darklight_visual_dna import DarklightVisualDNA
            dna = DarklightVisualDNA().query(character_id, "Idle", direction)
            canonical_ref_path = dna["canonical_refs"][0]
        if not canonical_ref_path or not os.path.exists(canonical_ref_path):
            return {"ok": False, "error": "VISUAL_DNA_REQUIRED: Canonical reference missing."}
        t_start = time.time()
        job_dir = os.path.join(self.work_dir, job_id)
        os.makedirs(job_dir, exist_ok=True)
        cache = self._load_cache()

        # Step 1: Turbo 4x2 generation (1024x512)
        turbo_raw = os.path.join(job_dir, "turbo_4x2_raw.png")
        turbo_key = hashlib.sha256(f"turbo|{prompt_base}|{seed_base}|{steps}".encode()).hexdigest()[:16]
        if turbo_key in cache and os.path.exists(cache[turbo_key]):
            shutil.copy2(cache[turbo_key], turbo_raw)
            turbo_elapsed = 0.0
            turbo_cached = True
        else:
            t0 = time.time()
            turbo_prompt = f"4 columns by 2 rows sprite sheet of 8 distinct animation frames on solid white background. {prompt_base}"
            tres = self.generator_fn(turbo_prompt, turbo_raw, ref_images=[canonical_ref_path], width=1024, height=512, steps=steps, seed=seed_base)
            turbo_elapsed = round(time.time() - t0, 2)
            turbo_cached = False
            if not tres.get("ok"):
                return {"ok": False, "phase": "turbo", "error": tres.get("error")}
            cache[turbo_key] = turbo_raw
            self._save_cache(cache)

        # Split Turbo 4x2 into 8 cleaned frames
        t_im = Image.open(turbo_raw).convert("RGBA")
        cw, ch = t_im.width // 4, t_im.height // 2
        before_frames = []
        for i in range(8):
            c = t_im.crop(((i % 4) * cw, (i // 4) * ch, (i % 4 + 1) * cw, (i // 4 + 1) * ch))
            before_frames.append(remove_background_clean(c))

        # Step 2: Individual frame evaluation
        ref_im = Image.open(canonical_ref_path).convert("RGBA")
        evals = evaluate_individual_frames(before_frames, ref_im)

        # Step 3: Preserve good frames & selectively regenerate flagged frames via Precision
        after_frames = list(before_frames)
        regen_log = []
        precision_total_s = 0.0
        for ev in evals:
            idx = ev["frame"]
            f_path = os.path.join(job_dir, f"frame_F{idx}.png")
            if not ev["needs_precision_regen"]:
                after_frames[idx].save(f_path)
                regen_log.append({"frame": idx, "action": "PRESERVED_FROM_TURBO", "elapsed_s": 0.0})
                continue

            # Condition on BOTH canonical ref AND previous neighbor frame
            prev_path = os.path.join(job_dir, f"frame_F{(idx-1)%8}.png")
            if not os.path.exists(prev_path):
                after_frames[(idx - 1) % 8].save(prev_path)

            pose_hint = (pose_descriptions[idx] if pose_descriptions and idx < len(pose_descriptions) else f"animation phase F{idx}")
            success = False
            for attempt in range(1, max_retries_per_frame + 1):
                prec_raw = os.path.join(job_dir, f"precision_F{idx}_try{attempt}.png")
                t_p = time.time()
                pres = self.generator_fn(
                    f"{prompt_base} Pose: {pose_hint}.",
                    prec_raw,
                    ref_images=[canonical_ref_path, prev_path],
                    width=512,
                    height=512,
                    steps=steps,
                    seed=seed_base + idx * 10 + attempt,
                )
                dt = round(time.time() - t_p, 2)
                precision_total_s += dt
                if pres.get("ok"):
                    cleaned = remove_background_clean(Image.open(prec_raw).convert("RGBA"))
                    after_frames[idx] = cleaned
                    cleaned.save(f_path)
                    regen_log.append({"frame": idx, "action": "REGENERATED_PRECISION", "attempt": attempt, "elapsed_s": dt})
                    success = True
                    break
            if not success:
                after_frames[idx].save(f_path)
                regen_log.append({"frame": idx, "action": "FALLBACK_TURBO_AFTER_RETRIES", "attempts": max_retries_per_frame})

        # Step 4: Compile final 4x2 sheet, before/after board, and post-replacement continuity check
        final_sheet = Image.new("RGBA", (488 * 4, 488 * 2), (0, 0, 0, 0))
        for i, fr in enumerate(after_frames):
            fr_488 = fr.resize((488, 488), Image.Resampling.NEAREST)
            final_sheet.paste(fr_488, ((i % 4) * 488, (i // 4) * 488), fr_488)
        final_sheet_path = os.path.join(job_dir, "jarvis_intelligent_4x2.png")
        final_sheet.save(final_sheet_path)

        board_path = build_before_after_board(before_frames, after_frames, os.path.join(job_dir, "before_after_comparison.png"))
        post_evals = evaluate_individual_frames(after_frames, ref_im)

        report = {
            "ok": True,
            "job_id": job_id,
            "strategy": "jarvis_intelligent",
            "turbo_cached": turbo_cached,
            "turbo_elapsed_s": turbo_elapsed,
            "precision_total_s": round(precision_total_s, 2),
            "total_elapsed_s": round(time.time() - t_start, 2),
            "initial_evaluation": evals,
            "selective_regeneration": regen_log,
            "post_replacement_continuity": post_evals,
            "final_sheet": final_sheet_path,
            "before_after_board": board_path,
            "human_approval_required": True,
        }
        with open(os.path.join(job_dir, "jarvis_intelligent_report.json"), "w", encoding="utf-8") as f:
            json.dump(report, f, indent=2, ensure_ascii=False)
        return report
