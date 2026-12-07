import os
import subprocess
import time
import threading
import uuid
import shutil
from functools import lru_cache
from pathlib import Path
from PIL import Image

_INFERENCE_LOCK = threading.Lock()
from typing import Optional, List, Dict, Any

LOCAL_SD_ROOT = os.environ.get("DARKLIGHT_LOCAL_SD_ROOT", r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\local_sd")


def find_sd_cli() -> str:
    bin_dir = os.path.join(LOCAL_SD_ROOT, "bin")
    for root, _, files in os.walk(bin_dir):
        if "sd-cli.exe" in files:
            return os.path.join(root, "sd-cli.exe")
    return ""


def get_local_sd_status() -> Dict[str, Any]:
    cli = find_sd_cli()
    m_dir = os.path.join(LOCAL_SD_ROOT, "models")
    diff = os.path.join(m_dir, "flux-2-klein-base-4b-Q4_0.gguf")
    llm = os.path.join(m_dir, "Qwen3-4B-Q4_K_S.gguf")
    vae = os.path.join(m_dir, "flux2-vae.safetensors")
    ready = all(os.path.exists(p) and os.path.getsize(p) > 1000000 for p in [cli, diff, llm, vae])
    return {
        "ready": ready,
        "sd_cli": cli,
        "diffusion_model": os.path.exists(diff),
        "llm": os.path.exists(llm),
        "vae": os.path.exists(vae),
    }


@lru_cache(maxsize=4)
def supports_preview(cli):
    try:
        p=subprocess.run([cli,"--help"],capture_output=True,text=True,timeout=10)
        help_text=(p.stdout or "")+(p.stderr or "")
        return all(flag in help_text for flag in ("--preview","--preview-path","--preview-interval"))
    except (OSError,subprocess.SubprocessError):
        return False


@lru_cache(maxsize=4)
def supports_speed_flags(cli):
    try:
        p = subprocess.run([cli, "--help"], capture_output=True, text=True, timeout=10)
        help_text = (p.stdout or "") + (p.stderr or "")
        return {
            "flash_attn": "--flash-attn" in help_text,
            "easycache": "--cache-mode" in help_text,
        }
    except (OSError, subprocess.SubprocessError):
        return {"flash_attn": False, "easycache": False}

def generate_local_flux_klein(
    prompt: str,
    out_path: str,
    ref_images: Optional[List[str]] = None,
    width: int = 512,
    height: int = 512,
    steps: int = 28,
    seed: int = 108,
    pixel_adapter: bool = False,
    cfg_scale: float = 4.0,
    preview_path: Optional[str] = None,
    model_variant: str = "base",
) -> Dict[str, Any]:
    if not 1 <= int(steps) <= 50 or not 1.0 <= float(cfg_scale) <= 6.0:
        return {"ok":False,"error":"Parâmetros de inferência inválidos."}
    st = get_local_sd_status()
    if not st["ready"]:
        return {"ok": False, "error": "LOCAL_SD_NOT_READY (models/cli downloading or missing)", "status": st}

    m_dir = os.path.join(LOCAL_SD_ROOT, "models")
    if model_variant not in ("base","distilled"):
        return {"ok":False,"error":"UNKNOWN_MODEL_VARIANT"}
    diff_file = "flux-2-klein-4b-Q4_0.gguf" if model_variant == "distilled" else "flux-2-klein-base-4b-Q4_0.gguf"
    if model_variant == "distilled" and not os.path.isfile(os.path.join(m_dir,diff_file)):
        return {"ok":False,"error":"DISTILLED_WEIGHTS_MISSING"}
    if model_variant == "distilled" and (steps != 4 or cfg_scale != 1.0):
        return {"ok":False,"error":"DISTILLED_REQUIRES_4_STEPS_CFG_1"}
    cmd = [
        st["sd_cli"],
        "--diffusion-model", os.path.join(m_dir, diff_file),
        "--vae", os.path.join(m_dir, "flux2-vae.safetensors"),
        "--llm", os.path.join(m_dir, "Qwen3-4B-Q4_K_S.gguf"),
        "-p", prompt,
        "--offload-to-cpu",
        "--vae-tiling",
        "-W", str(width),
        "-H", str(height),
        "--steps", str(steps),
        "--cfg-scale", str(cfg_scale),
        "--sampling-method", "euler",
        "-s", str(seed),
        "-o", out_path,
    ]
    if pixel_adapter:
        adapter_dir = Path(LOCAL_SD_ROOT) / "loras"
        if not (adapter_dir / "darklight_pixel_art.safetensors").is_file():
            return {"ok": False, "error": "Adapter experimental ausente; execute setup_pixel_adapter.py."}
        cmd.extend(["--lora-model-dir", str(adapter_dir)])
        cmd[cmd.index("-p")+1] = "pixel art sprite, " + prompt + "<lora:darklight_pixel_art:0.85>"
    for r in (ref_images or []):
        if not r or not os.path.isfile(r):
            return {"ok":False,"error":"Referência ausente: " + str(r)}
        cmd.extend(["--ref-image", str(r)])

    out_path = os.path.abspath(out_path)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    if shutil.disk_usage(os.path.dirname(out_path)).free < 8 * 1024**3:
        return {"ok": False, "error": "STORAGE_INSUFFICIENT"}
    tmp_path = os.path.join(os.path.dirname(out_path), f".{uuid.uuid4().hex}.png")
    cmd[cmd.index("-o")+1] = tmp_path
    speed_flags = supports_speed_flags(st["sd_cli"])
    if speed_flags.get("flash_attn"):
        cmd.extend(["--flash-attn", "on"])
    if speed_flags.get("easycache"):
        cmd.extend(["--cache-mode", "easycache"])
    preview_enabled=bool(preview_path and supports_preview(st['sd_cli']))
    if preview_enabled:
        cmd.extend(['--preview','proj','--preview-path',str(preview_path),'--preview-interval','5'])
    t0 = time.time()
    if not _INFERENCE_LOCK.acquire(blocking=False):
        return {"ok": False, "error": "LOCAL_GPU_BUSY"}
    try:
        proc = subprocess.run(cmd, capture_output=True, text=True, timeout=1200)
        elapsed = round(time.time() - t0, 2)
        if proc.returncode != 0 or not os.path.isfile(tmp_path):
            return {"ok": False, "error": f"sd-cli exit={proc.returncode}: {(proc.stderr or proc.stdout)[-400:]}", "elapsed_s": elapsed}
        with Image.open(tmp_path) as image:
            if image.size != (width, height):
                return {"ok": False, "error": f"INVALID_OUTPUT_SIZE: {image.size}"}
            image.verify()
        os.replace(tmp_path, out_path)
        return {"ok": True, "out_path": out_path, "elapsed_s": elapsed, "seed": seed, "provider": "LocalFluxKlein(sd.cpp Vulkan)", "steps":steps, "cfg_scale":cfg_scale, "reference_count":len(ref_images or []),"preview_enabled":preview_enabled}
    except (OSError, ValueError, subprocess.TimeoutExpired) as exc:
        return {"ok": False, "error": str(exc)}
    finally:
        try:
            if os.path.exists(tmp_path):
                os.unlink(tmp_path)
        finally:
            _INFERENCE_LOCK.release()
