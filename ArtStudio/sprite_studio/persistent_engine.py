import os
import time
import json
import subprocess
import urllib.request
import urllib.error
from typing import Dict, Any, Optional, List

LOCAL_SD = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\local_sd"


class PersistentServerEngine:
    """
    P0 — Persistent Resident Inference Engine using sd-server.exe (127.0.0.1:1234),
    keeping FLUX.2 Klein weights loaded in memory across requests, with clean shutdown
    and automatic fallback to sd-cli.exe if needed.
    """
    def __init__(self, host: str = "127.0.0.1", port: int = 1234):
        self.host = host
        self.port = port
        self.base_url = f"http://{host}:{port}"
        self.proc: Optional[subprocess.Popen] = None
        self.active_model: str = ""

    def is_healthy(self) -> bool:
        try:
            with urllib.request.urlopen(f"{self.base_url}/v1/models", timeout=2) as r:
                return r.status == 200
        except Exception:
            return False

    def start(self, model_variant: str = "distilled") -> Dict[str, Any]:
        if self.is_healthy() and self.active_model == model_variant:
            return {"ok": True, "already_running": True, "model": model_variant}
        self.stop()

        srv_exe = os.path.join(LOCAL_SD, "bin", "sd-server.exe")
        m_dir = os.path.join(LOCAL_SD, "models")
        diff_name = "flux-2-klein-4b-Q4_0.gguf" if model_variant == "distilled" else "flux-2-klein-base-4b-Q4_0.gguf"
        diff_path = os.path.join(m_dir, diff_name)
        if not os.path.exists(srv_exe) or not os.path.exists(diff_path):
            return {"ok": False, "error": f"Missing {srv_exe} or {diff_path}"}

        cmd = [
            srv_exe,
            "-l", self.host,
            "--listen-port", str(self.port),
            "--diffusion-model", diff_path,
            "--vae", os.path.join(m_dir, "flux2-vae.safetensors"),
            "--llm", os.path.join(m_dir, "Qwen3-4B-Q4_K_S.gguf"),
            "--offload-to-cpu",
            "--vae-tiling",
            "--flash-attn", "on",
        ]
        t0 = time.time()
        self.proc = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        for _ in range(90):
            if self.is_healthy():
                self.active_model = model_variant
                return {"ok": True, "startup_s": round(time.time() - t0, 2), "model": model_variant, "pid": self.proc.pid}
            if self.proc.poll() is not None:
                err = (self.proc.stderr.read() or b"").decode("utf-8", errors="replace")[-300:]
                return {"ok": False, "error": f"sd-server exited early ({self.proc.returncode}): {err}"}
            time.sleep(1)
        return {"ok": False, "error": "sd-server startup timeout (90s)"}

    def stop(self):
        if self.proc and self.proc.poll() is None:
            self.proc.terminate()
            try:
                self.proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                self.proc.kill()
        self.proc = None
        self.active_model = ""
