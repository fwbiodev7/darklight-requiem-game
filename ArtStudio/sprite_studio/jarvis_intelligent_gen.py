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
        self, job_id, prompt_base, canonical_ref_path=None, pose_descriptions=None,
        max_retries_per_frame=2, seed_base=108, steps=4,
        character_id="ultimate_loki", direction="E", action="RajadaArcana",
        arsenal="PunhosArcanos", model_variant="distilled", strategy="precision",
        resume_dir=None, progress=None, cancelled=None,
    ):
        """Fail closed for Darklight animation; one full sprite per inference.
        Technical identity proxy is a rejection aid, never human approval.
        """
        import re
        import uuid
        from pathlib import Path
        from darklight_visual_dna import DarklightVisualDNA
        from sprite_quality import strip_white_border, prepare_reference
        from production_artifacts import atomic_json, package_clip, sha
        from single_pose_guard import phase_prompt, inspect_single_pose
        if not re.fullmatch(r"[A-Za-z0-9_-]{1,100}",job_id):
            raise ValueError("INVALID_JOB_ID")
        if not 1<=max_retries_per_frame<=3:
            raise ValueError("INVALID_RETRY_LIMIT")
        if model_variant not in ("base","distilled"):
            raise ValueError("INVALID_MODEL_VARIANT")
        if strategy!="precision":
            raise ValueError("DARKLIGHT_ANIMATION_REQUIRES_PRECISION")
        if not pose_descriptions or len(pose_descriptions)!=8:
            raise ValueError("EXACTLY_EIGHT_PHASES_REQUIRED")
        dna=DarklightVisualDNA()
        plan=dna.query(character_id,action,direction,arsenal)
        canonical=Path(plan["canonical_refs"][0]).resolve()
        if canonical_ref_path and Path(canonical_ref_path).resolve()!=canonical:
            raise ValueError("CANONICAL_REFERENCE_MISMATCH")
        with Image.open(canonical) as im:
            reference=strip_white_border(im.convert("RGBA"))
        rb=reference.getchannel("A").getbbox()
        if not rb:raise ValueError("EMPTY_CANONICAL")
        if not inspect_single_pose(reference)["ok"]:raise ValueError("CANONICAL_REFERENCE_NOT_SINGLE_POSE")
        start=time.monotonic()
        root=(Path(self.work_dir)/job_id).resolve()
        out=Path(resume_dir).resolve() if resume_dir else root/uuid.uuid4().hex
        if out.parent!=root:raise ValueError("INVALID_RESUME_DIRECTORY")
        out.mkdir(parents=True,exist_ok=bool(resume_dir))
        identity=out/"identity_reference.png"
        prepare_reference(reference).save(identity)
        phases=list(pose_descriptions)
        frames=[]; logs=[]; evaluations=[]; unresolved=[]; uniform_scale=None
        cfg=1.0 if model_variant=="distilled" else 4.0
        steps=4 if model_variant=="distilled" else max(20,int(steps))
        signature={"schema":2,"reference_sha256":sha(canonical),"character":character_id,"direction":direction,"action":action,"arsenal":arsenal,"prompt":prompt_base,"phases":phases,"model_variant":model_variant,"steps":steps,"seed":seed_base}
        checkpoint=out/"checkpoint.json"
        saved={}
        if resume_dir:
            previous=json.loads(checkpoint.read_text(encoding="utf-8"))
            if previous["signature"]!=signature:raise ValueError("RESUME_PARAMETERS_CHANGED")
            saved=previous["frames"]
        def publish():
            atomic_json(checkpoint,{"signature":signature,"frames":saved,"artifact_dir":str(out)})
            if progress:progress({"artifact_dir":str(out),"completed":sorted(int(k) for k in saved),"total":8,"attempts":logs[-8:]})
        publish()
        for i,phase in enumerate(phases):
            if cancelled and cancelled():
                unresolved.extend(range(i,8));break
            existing=out/f"frame_F{i}.png"
            if str(i) in saved and existing.is_file() and sha(existing)==saved[str(i)]["sha256"]:
                with Image.open(existing) as im:frames.append(im.copy())
                uniform_scale=saved[str(i)]["scale"]
                evaluations.append({"frame":i,**saved[str(i)]["audit"]})
                logs.append({"frame":i,"action":"RESUMED_VERIFIED_FRAME"})
                continue
            saved.pop(str(i),None)
            accepted=None
            for attempt in range(1,max_retries_per_frame+1):
                if cancelled and cancelled():break
                token=uuid.uuid4().hex[:8]
                raw=out/f"raw_F{i}_try{attempt}_{token}.png"
                p=out/f"candidate_F{i}_try{attempt}_{token}.png"
                global_text,current_phase=phase_prompt(prompt_base,i,phase)
                prompt=(plan["prompt_anchor"]+" "+global_text+
                    f" Render exactly ONE whole figure, action phase {current_phase}. "+
                    "Keep the same adult body, face, costume, native pixel clusters and camera. "+
                    "A solid white background with clear margin around the entire figure. "+
                    "Body and equipment only, independent VFX.")
                refs=[str(identity)]
                # Match motion reference to phase when available; never use a different direction.
                motion_refs=plan["canonical_refs"][1:]
                if motion_refs:
                    mp=out/f"motion_F{i}.png"
                    with Image.open(motion_refs[min(len(motion_refs)-1,i*len(motion_refs)//8)]) as motion:
                        motion_clean=strip_white_border(motion.convert("RGBA"))
                    if inspect_single_pose(motion_clean)["ok"]:
                        prepare_reference(motion_clean).save(mp)
                        refs.append(str(mp))
                # The previous candidate is used only after passing the technical identity proxy.
                if frames and frames[-1] is not None:
                    neighbor=out/"neighbor.png"
                    prepare_reference(frames[-1]).save(neighbor)
                    refs.append(str(neighbor))
                res=self.generator_fn(prompt,str(raw),ref_images=refs,width=512,height=512,
                     steps=steps,seed=seed_base+i*10+attempt,cfg_scale=cfg,model_variant=model_variant)
                record={"frame":i,"attempt":attempt,"inference_ok":bool(res.get("ok")),"elapsed_s":res.get("elapsed_s")}
                if not res.get("ok"):
                    record["reason"]=res.get("error","INFERENCE_FAILED")
                    logs.append(record);continue
                try:
                    with Image.open(raw) as im: clean=strip_white_border(im.convert("RGBA"))
                    box=clean.getchannel("A").getbbox()
                    if not box or box==(0,0,512,512) or any(v in (0,512) for v in box):
                        raise ValueError("EMPTY_CLIPPED_OR_OPAQUE_BACKGROUND")
                    clean.save(p)
                    structural=inspect_single_pose(clean)
                    record["structure"]=structural
                    if not structural["ok"]:
                        record["reason"]=structural["reason"];logs.append(record);continue
                    audit=dna.audit_identity_vs_canonical(str(p),character_id,direction)
                    record["identity_audit"]=audit
                    if audit.get("rejected") or not audit.get("ok"):
                        record["reason"]="IDENTITY_PROXY_REJECTED";logs.append(record);continue
                    if any(f is not None and clean.tobytes()==f.tobytes() for f in frames if f.size==clean.size):
                        record["reason"]="EXACT_DUPLICATE";logs.append(record);continue
                    # One scale per clip, estimated from the first candidate only.
                    # Visible bounds cannot certify anatomical foot/pelvis anchors.
                    cropped=clean.crop(box)
                    target_h=round((rb[3]-rb[1])*488/reference.height) if reference.height in (488,976) else 290
                    proposed=uniform_scale if uniform_scale is not None else target_h/cropped.height
                    w,h=max(1,round(cropped.width*proposed)),max(1,round(cropped.height*proposed))
                    if w>468 or h>410:raise ValueError("UNIFORM_SCALE_OUT_OF_CELL")
                    cell=Image.new("RGBA",(488,488))
                    cell.alpha_composite(cropped.resize((w,h),Image.Resampling.NEAREST),((488-w)//2,420-h))
                    # Compare normalized output, which is the actual asset candidate.
                    if any(f is not None and cell.tobytes()==f.tobytes() for f in frames):
                        record["reason"]="EXACT_NORMALIZED_DUPLICATE";logs.append(record);continue
                    uniform_scale=proposed
                    accepted=cell
                    record["action"]="CANDIDATE_TECHNICALLY_RETAINED"
                    logs.append(record);evaluations.append({"frame":i,**audit})
                    break
                except (ValueError,OSError) as exc:
                    record["reason"]=str(exc);logs.append(record)
            frames.append(accepted)
            if accepted is None:
                unresolved.append(i)
            else:
                frame_path=out/f"frame_F{i}.png"
                accepted.save(frame_path)
                saved[str(i)]={"sha256":sha(frame_path),"scale":uniform_scale,"audit":evaluations[-1]}
            publish()
        report={"ok":not unresolved,"job_id":job_id,"strategy":"precision","model_variant":model_variant,
            "status":"candidate_review_required" if not unresolved else "incomplete",
            "unresolved_frames":unresolved,"identity_evaluations":evaluations,
            "selective_regeneration":logs,"total_elapsed_s":round(time.monotonic()-start,2),
            "human_approval_required":True,"alignment_verified":False,
            "semantic_identity_verified":False,"uniform_scale":uniform_scale,
            "reference":str(canonical),"reference_sha256":hashlib.sha256(canonical.read_bytes()).hexdigest(),
            "artifact_dir":str(out),"final_sheet":None}
        # Never publish a completed sheet when any slot has failed.
        if not unresolved:
            final=Image.new("RGBA",(1952,976))
            for i,fr in enumerate(frames):final.paste(fr,(i%4*488,i//4*488))
            sheet=out/"jarvis_intelligent_4x2.png";final.save(sheet)
            frames[0].save(out/"preview.gif",save_all=True,append_images=frames[1:],duration=100,loop=0,disposal=2)
            report.update(final_sheet=str(sheet),preview=str(out/"preview.gif"),
                grid={"columns":4,"rows":2,"cell":488,"ppu":136,"pivot":[.5,.139344]},
                timing_source="preview_only",post_replacement_continuity=evaluate_individual_frames(frames,reference))
            report.update(package_clip(out,report,character_id,action,direction))
        else:report["error"]="UNRESOLVED_FRAMES: "+",".join(map(str,unresolved))
        atomic_json(out/"jarvis_intelligent_report.json",report)
        return report
