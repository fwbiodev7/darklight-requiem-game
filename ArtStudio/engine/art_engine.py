import os
import json
import time
import shutil
import subprocess
import urllib.request
import urllib.parse
from dataclasses import dataclass, asdict
from typing import Optional, List, Dict, Any


@dataclass
class ProviderCapability:
    name: str
    available: bool
    requires_auth: bool
    cost: str
    quota_remaining: str
    max_resolution: str
    supports_reference: bool
    supports_pose: bool
    supports_edit: bool
    supports_transparency: bool
    license: str
    operational_state: str  # "OPERATIONAL", "BLOCKED_QUOTA", "BLOCKED_AUTH", "BLOCKED_STORAGE", "UNTESTED"
    notes: str = ""


class SystemMonitor:
    @staticmethod
    def get_vram_mb() -> Dict[str, Any]:
        try:
            out = subprocess.check_output(
                ["nvidia-smi", "--query-gpu=name,memory.total,memory.free", "--format=csv,noheader,nounits"],
                text=True, timeout=5
            ).strip()
            parts = [p.strip() for p in out.split(",")]
            return {"gpu": parts[0], "total_mb": int(parts[1]), "free_mb": int(parts[2])}
        except Exception as e:
            return {"error": str(e)}

    @staticmethod
    def get_disk_free_gb(path: str = "C:\\") -> float:
        usage = shutil.disk_usage(path)
        return round(usage.free / (1024 ** 3), 2)


class BaseProvider:
    def probe(self) -> ProviderCapability:
        raise NotImplementedError

    def generate(self, prompt: str, out_path: str, ref_images: Optional[List[str]] = None,
                 pose_image: Optional[str] = None, width: int = 512, height: int = 512,
                 seed: Optional[int] = None) -> Dict[str, Any]:
        raise NotImplementedError


class NativeImageGeneratorProvider(BaseProvider):
    def __init__(self):
        self.last_error = "HTTP 429 RESOURCE_EXHAUSTED (quota reset ~168h)"

    def probe(self) -> ProviderCapability:
        return ProviderCapability(
            name="NativeImageGeneratorProvider",
            available=False,
            requires_auth=False,
            cost="$0 (native quota)",
            quota_remaining="0 (reset ~168h)",
            max_resolution="1024x1024 / 2048x1024",
            supports_reference=True,
            supports_pose=True,
            supports_edit=True,
            supports_transparency=False,
            license="Antigravity built-in",
            operational_state="BLOCKED_QUOTA",
            notes=self.last_error,
        )


class StableDiffusionCppProvider(BaseProvider):
    def __init__(self, bin_path: str = "", model_path: str = ""):
        self.bin_path = bin_path or shutil.which("sd-cli") or ""
        self.model_path = model_path

    def probe(self) -> ProviderCapability:
        free_gb = SystemMonitor.get_disk_free_gb("C:\\")
        vram = SystemMonitor.get_vram_mb()
        has_bin = bool(self.bin_path and os.path.exists(self.bin_path))
        has_model = bool(self.model_path and os.path.exists(self.model_path))
        ok = has_bin and has_model
        return ProviderCapability(
            name="StableDiffusionCppProvider",
            available=ok,
            requires_auth=False,
            cost="$0 (local open-source MIT)",
            quota_remaining="Unlimited (local)",
            max_resolution="1024x1024 (with --offload-to-cpu --vae-tiling)",
            supports_reference=True,
            supports_pose=True,
            supports_edit=True,
            supports_transparency=False,
            license="MIT (leejet/stable-diffusion.cpp)",
            operational_state="OPERATIONAL" if ok else "BLOCKED_STORAGE",
            notes=f"bin={has_bin}, model={has_model}, disk_free={free_gb}GB, vram={vram}",
        )


class FluxKleinProvider(BaseProvider):
    """FLUX.2 Klein 4B GGUF via stable-diffusion.cpp (--diffusion-model + Qwen3-4B + flux2-vae = ~4.98 GB)."""
    def __init__(self, sd_cli: str = "", weights_dir: str = ""):
        self.sd_cli = sd_cli or shutil.which("sd-cli") or ""
        self.weights_dir = weights_dir

    def probe(self) -> ProviderCapability:
        free_gb = SystemMonitor.get_disk_free_gb("C:\\")
        ok = bool(self.sd_cli and os.path.exists(self.sd_cli) and self.weights_dir and os.path.exists(self.weights_dir))
        return ProviderCapability(
            name="FluxKleinProvider",
            available=ok,
            requires_auth=False,
            cost="$0 (weights ~4.98 GB)",
            quota_remaining="Unlimited (local)",
            max_resolution="1024x1024",
            supports_reference=True,
            supports_pose=True,
            supports_edit=True,
            supports_transparency=False,
            license="FLUX.2 Klein / Apache-2.0 (Qwen3)",
            operational_state="OPERATIONAL" if ok else "BLOCKED_STORAGE",
            notes=f"Requires ~5.1 GB for weights+CLI; disk_free={free_gb}GB (needs authorization if <8GB margin)",
        )


class ControlNetProvider(BaseProvider):
    """SD 1.5 + ControlNet/T2I-Adapter OpenPose + IP-Adapter Plus (~3.8-4.5 GB weights)."""
    def __init__(self, weights_dir: str = ""):
        self.weights_dir = weights_dir

    def probe(self) -> ProviderCapability:
        free_gb = SystemMonitor.get_disk_free_gb("C:\\")
        ok = bool(self.weights_dir and os.path.exists(self.weights_dir))
        return ProviderCapability(
            name="ControlNetProvider",
            available=ok,
            requires_auth=False,
            cost="$0 (local)",
            quota_remaining="Unlimited (local)",
            max_resolution="512x512 / 768x768 (6GB VRAM)",
            supports_reference=True,
            supports_pose=True,
            supports_edit=True,
            supports_transparency=False,
            license="OpenRAIL / Apache-2.0",
            operational_state="OPERATIONAL" if ok else "BLOCKED_STORAGE",
            notes=f"Minimal SD1.5+T2I-Adapter+IP-Adapter ~3.9GB weights; disk_free={free_gb}GB",
        )


class PollinationsProvider(BaseProvider):
    """Public keyless endpoint https://image.pollinations.ai/prompt/ (text-to-image, rate-limited)."""
    def probe(self) -> ProviderCapability:
        try:
            req = urllib.request.Request(
                "https://image.pollinations.ai/prompt/pixel%20art%20sword?width=64&height=64&nologo=true",
                headers={"User-Agent": "Mozilla/5.0"},
            )
            with urllib.request.urlopen(req, timeout=15) as r:
                ok = (r.status == 200 and "image" in (r.headers.get("Content-Type") or ""))
                return ProviderCapability(
                    name="PollinationsProvider",
                    available=ok,
                    requires_auth=False,
                    cost="$0",
                    quota_remaining="Public rate-limited",
                    max_resolution="1024x1024",
                    supports_reference=False,
                    supports_pose=False,
                    supports_edit=False,
                    supports_transparency=False,
                    license="Pollinations public",
                    operational_state="OPERATIONAL" if ok else "BLOCKED_QUOTA",
                    notes=f"HTTP {r.status} {r.headers.get('Content-Type')}; text-to-image only (no exact character-ref lock)",
                )
        except Exception as e:
            return ProviderCapability(
                name="PollinationsProvider",
                available=False,
                requires_auth=False,
                cost="$0",
                quota_remaining="Unknown",
                max_resolution="1024x1024",
                supports_reference=False,
                supports_pose=False,
                supports_edit=False,
                supports_transparency=False,
                license="Pollinations public",
                operational_state="BLOCKED_QUOTA",
                notes=repr(e),
            )

    def generate(self, prompt: str, out_path: str, ref_images: Optional[List[str]] = None,
                 pose_image: Optional[str] = None, width: int = 512, height: int = 512,
                 seed: Optional[int] = None) -> Dict[str, Any]:
        q = urllib.parse.quote(prompt)
        seed_q = f"&seed={seed}" if seed is not None else ""
        url = f"https://image.pollinations.ai/prompt/{q}?width={width}&height={height}&nologo=true{seed_q}"
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        t0 = time.time()
        with urllib.request.urlopen(req, timeout=45) as r:
            data = r.read()
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        with open(out_path, "wb") as f:
            f.write(data)
        return {"ok": True, "out_path": out_path, "bytes": len(data), "elapsed_s": round(time.time() - t0, 2), "url": url}


class PublicGradioProvider(BaseProvider):
    """Public Hugging Face Gradio Spaces (ZeroGPU anonymous quota)."""
    def __init__(self, space_host: str = "qwen-qwen-image-edit.hf.space"):
        self.space_host = space_host

    def probe(self) -> ProviderCapability:
        try:
            req = urllib.request.Request(f"https://{self.space_host}/gradio_api/info", headers={"User-Agent": "Mozilla/5.0"})
            with urllib.request.urlopen(req, timeout=10) as r:
                info = json.loads(r.read())
                eps = list((info.get("named_endpoints") or {}).keys())
                return ProviderCapability(
                    name=f"PublicGradioProvider({self.space_host})",
                    available=True,
                    requires_auth=False,
                    cost="$0 (ZeroGPU ~2min/day anonymous)",
                    quota_remaining="ZeroGPU anonymous IP limit",
                    max_resolution="1024x1024",
                    supports_reference=True,
                    supports_pose=False,
                    supports_edit=True,
                    supports_transparency=False,
                    license="Space-dependent",
                    operational_state="OPERATIONAL",
                    notes=f"Endpoints: {eps[:5]}",
                )
        except Exception as e:
            return ProviderCapability(
                name=f"PublicGradioProvider({self.space_host})",
                available=False,
                requires_auth=False,
                cost="$0",
                quota_remaining="0 / Blocked",
                max_resolution="1024x1024",
                supports_reference=True,
                supports_pose=False,
                supports_edit=True,
                supports_transparency=False,
                license="Space-dependent",
                operational_state="BLOCKED_QUOTA",
                notes=repr(e),
            )


class SpriteSheetProvider(BaseProvider):
    """Local deterministic Python+Pillow+OpenCV spritesheet packer, cleaner, normalizer, FX & GIF generator."""
    def probe(self) -> ProviderCapability:
        return ProviderCapability(
            name="SpriteSheetProvider",
            available=True,
            requires_auth=False,
            cost="$0 (local)",
            quota_remaining="Unlimited",
            max_resolution="Unlimited (4096x4096+)",
            supports_reference=True,
            supports_pose=True,
            supports_edit=True,
            supports_transparency=True,
            license="MIT (Project local)",
            operational_state="OPERATIONAL",
            notes="Packing, bg/halo cleanup, uniform scale, pivot lock, organic magic FX, audit & GIFs",
        )


class DarklightArtEngine:
    def __init__(self, log_path: str):
        self.log_path = log_path
        self.providers: List[BaseProvider] = [
            NativeImageGeneratorProvider(),
            StableDiffusionCppProvider(),
            FluxKleinProvider(),
            ControlNetProvider(),
            PollinationsProvider(),
            PublicGradioProvider("qwen-qwen-image-edit.hf.space"),
            PublicGradioProvider("black-forest-labs-flux-1-kontext-dev.hf.space"),
            SpriteSheetProvider(),
        ]

    def probe_all(self) -> Dict[str, Any]:
        report = {
            "timestamp": time.strftime("%Y-%m-%d %H:%M:%S"),
            "vram": SystemMonitor.get_vram_mb(),
            "disk_c_free_gb": SystemMonitor.get_disk_free_gb("C:\\"),
            "providers": [asdict(p.probe()) for p in self.providers],
        }
        os.makedirs(os.path.dirname(self.log_path), exist_ok=True)
        with open(self.log_path, "w", encoding="utf-8") as f:
            json.dump(report, f, indent=2)
        return report
