import os
import subprocess
import time
from typing import Optional, List, Dict, Any

LOCAL_SD_ROOT = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\local_sd"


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


def generate_local_flux_klein(
    prompt: str,
    out_path: str,
    ref_images: Optional[List[str]] = None,
    width: int = 512,
    height: int = 512,
    steps: int = 16,
    seed: int = 108,
) -> Dict[str, Any]:
    st = get_local_sd_status()
    if not st["ready"]:
        return {"ok": False, "error": "LOCAL_SD_NOT_READY (models/cli downloading or missing)", "status": st}

    m_dir = os.path.join(LOCAL_SD_ROOT, "models")
    cmd = [
        st["sd_cli"],
        "--diffusion-model", os.path.join(m_dir, "flux-2-klein-base-4b-Q4_0.gguf"),
        "--vae", os.path.join(m_dir, "flux2-vae.safetensors"),
        "--llm", os.path.join(m_dir, "Qwen3-4B-Q4_K_S.gguf"),
        "-p", prompt,
        "--offload-to-cpu",
        "--vae-tiling",
        "-W", str(width),
        "-H", str(height),
        "--steps", str(steps),
        "--cfg-scale", "1.0",
        "-s", str(seed),
        "-o", out_path,
    ]
    for r in (ref_images or []):
        if r and os.path.exists(r):
            cmd.extend(["--ref-image", r])

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    t0 = time.time()
    proc = subprocess.run(cmd, capture_output=True, text=True, timeout=600)
    elapsed = round(time.time() - t0, 2)
    if proc.returncode == 0 and os.path.exists(out_path):
        return {"ok": True, "out_path": out_path, "elapsed_s": elapsed, "seed": seed, "provider": "LocalFluxKlein(sd.cpp Vulkan)"}
    return {
        "ok": False,
        "error": f"sd-cli exit={proc.returncode}: {(proc.stderr or proc.stdout)[-400:]}",
        "elapsed_s": elapsed,
    }
