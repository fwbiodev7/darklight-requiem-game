import os
from typing import Dict, Any, List

from local_sd_runner import LOCAL_SD_ROOT
LOCAL_SD_MODELS = os.path.join(LOCAL_SD_ROOT,"models")
LOCAL_SD_LORAS = os.path.join(LOCAL_SD_ROOT,"loras")


MODEL_REGISTRY = {
    "klein_distilled": {
        "id": "klein_distilled",
        "name": "FLUX.2 Klein 4B Distilled (Q4_0)",
        "file": "flux-2-klein-4b-Q4_0.gguf",
        "steps": 4,
        "cfg_scale": 1.0,
        "sampler": "euler",
        "measured_s_512": 25.09,
        "role": "Protótipos rápidos e variações de pose",
    },
    "klein_base": {
        "id": "klein_base",
        "name": "FLUX.2 Klein Base 4B (Q4_0)",
        "file": "flux-2-klein-base-4b-Q4_0.gguf",
        "steps": 20,
        "cfg_scale": 4.0,
        "sampler": "euler",
        "measured_s_512": 51.53,
        "role": "Geração detalhada e preservação de identidade",
    },
    "klein_base_lora": {
        "id": "klein_base_lora",
        "name": "FLUX.2 Klein Base + LoRA",
        "file": "flux-2-klein-base-4b-Q4_0.gguf",
        "lora": "darklight_pixel_art.safetensors",
        "steps": 20,
        "cfg_scale": 4.0,
        "sampler": "euler",
        "measured_s_512": None,
        "role": "Pixel art estilizada com adapter",
    },
    "darklight_artist": {
        "id": "darklight_artist",
        "name": "DARKLIGHT Artist (LoRA Exclusiva)",
        "file": "flux-2-klein-base-4b-Q4_0.gguf",
        "lora": "darklight_style_v1.safetensors",
        "steps": 20,
        "cfg_scale": 4.0,
        "sampler": "euler",
        "measured_s_512": None,
        "role": "Estilo exclusivo DARKLIGHT (requer treinamento piloto)",
    },
    "procedural_vfx": {
        "id": "procedural_vfx",
        "name": "Procedural VFX Engine (Linhas Temporais v2)",
        "file": None,
        "steps": 0,
        "cfg_scale": 0.0,
        "sampler": "deterministic",
        "measured_s_512": None,
        "role": "Efeitos mágicos orgânicos, projéteis e terrenos",
    },
}


class ModelManager:
    def list_models(self) -> List[Dict[str, Any]]:
        out = []
        for mid, spec in MODEL_REGISTRY.items():
            item = dict(spec)
            if spec["file"] is None:
                item["installed"] = True
            else:
                f_ok = os.path.isfile(os.path.join(LOCAL_SD_MODELS, spec["file"]))
                l_ok = True if "lora" not in spec else os.path.isfile(os.path.join(LOCAL_SD_LORAS, spec["lora"]))
                item["installed"] = f_ok and l_ok
            out.append(item)
        return out

    def select_for_task(self, task_type: str, prefer_speed: bool = False) -> Dict[str, Any]:
        if task_type in ("vfx", "projectile", "terrain"):
            return MODEL_REGISTRY["procedural_vfx"]
        if prefer_speed or task_type in ("prototype", "concept", "turbo_grid"):
            if os.path.isfile(os.path.join(LOCAL_SD_MODELS, MODEL_REGISTRY["klein_distilled"]["file"])):
                return MODEL_REGISTRY["klein_distilled"]
        return MODEL_REGISTRY["klein_base"]
