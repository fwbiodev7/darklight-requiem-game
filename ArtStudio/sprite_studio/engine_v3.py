import os
import json
import time
import shutil
from typing import Dict, Any, List, Optional

import sys
sys.path.append(os.path.join(os.path.dirname(__file__), "..", "engine"))
from art_engine import DarklightArtEngine, SystemMonitor


class ErrorClass:
    OK = "OK"
    QUOTA_EXHAUSTED = "QUOTA_EXHAUSTED"
    AUTH_REQUIRED = "AUTH_REQUIRED"
    TIMEOUT = "TIMEOUT"
    STORAGE_INSUFFICIENT = "STORAGE_INSUFFICIENT"
    UNSUPPORTED_CAPABILITY = "UNSUPPORTED_CAPABILITY"
    UNKNOWN = "UNKNOWN"


def classify_error(err_msg: str) -> str:
    low = (err_msg or "").lower()
    if "429" in low or "quota" in low or "resource_exhausted" in low or low == "null":
        return ErrorClass.QUOTA_EXHAUSTED
    if "401" in low or "403" in low or "auth" in low or "token" in low:
        return ErrorClass.AUTH_REQUIRED
    if "timeout" in low or "timed out" in low:
        return ErrorClass.TIMEOUT
    if "disk" in low or "space" in low or "storage" in low:
        return ErrorClass.STORAGE_INSUFFICIENT
    return ErrorClass.UNKNOWN


class ResilientEngineV3:
    def __init__(self, data_dir: str):
        self.data_dir = data_dir
        os.makedirs(data_dir, exist_ok=True)
        self.free_only_mode = True
        self.min_disk_margin_gb = 6.0
        self.queue_path = os.path.join(data_dir, "queue.json")
        self.cache_path = os.path.join(data_dir, "approved_cache.json")
        self.history_path = os.path.join(data_dir, "generation_history.json")
        self.state_path = os.path.join(data_dir, "provider_state.json")
        self.probe_path = os.path.join(data_dir, "engine_probe.json")
        self.core = DarklightArtEngine(self.probe_path)

    def _read_json(self, path: str, default):
        if os.path.exists(path):
            with open(path, "r", encoding="utf-8") as f:
                return json.load(f)
        return default

    def _write_json(self, path: str, data):
        with open(path, "w", encoding="utf-8") as f:
            json.dump(data, f, indent=2, ensure_ascii=False)

    def get_queue(self) -> List[Dict[str, Any]]:
        return self._read_json(self.queue_path, [])

    def get_cache(self) -> Dict[str, Any]:
        return self._read_json(self.cache_path, {})

    def get_history(self) -> List[Dict[str, Any]]:
        return self._read_json(self.history_path, [])

    def get_provider_state(self) -> Dict[str, Any]:
        return self._read_json(self.state_path, {})

    def seed_benchmark02_state(self, base_studio_dir: str):
        """Pre-populate cache & history with real verified Benchmark 02 F4 (seed 108) & queued F0-F3, F5-F7."""
        cache = self.get_cache()
        f4_key = "ultimate_loki|RajadaArcana|E|F4"
        f4_path = os.path.join(base_studio_dir, "benchmark_02_f4_tests", "f4_real_processed_1x.png")
        if f4_key not in cache and os.path.exists(f4_path):
            cache[f4_key] = {
                "frame": "F4",
                "seed": 108,
                "provider": "PublicGradioProvider(black-forest-labs-flux-1-kontext-dev.hf.space)",
                "path": f4_path,
                "status": "approved_experimental",
                "quality_score": 84,
                "timestamp": "2026-12-06 18:02:50",
            }
            self._write_json(self.cache_path, cache)

        queue = self.get_queue()
        if not queue:
            frames = [
                ("F0", 101, "Guarda arcana Leste"),
                ("F1", 102, "Antecipacao corporal"),
                ("F2", 103, "Concentracao de magia"),
                ("F3", 104, "Preparacao do disparo"),
                ("F5", 106, "Continuacao e follow-through"),
                ("F6", 107, "Recuperacao"),
                ("F7", 109, "Retorno a guarda"),
            ]
            for f_id, seed, desc in frames:
                queue.append({
                    "id": f"b02_loki_e_{f_id}",
                    "character": "ultimate_loki",
                    "action": "RajadaArcana",
                    "direction": "E",
                    "frame": f_id,
                    "seed": seed,
                    "description": desc,
                    "status": "PENDING_QUOTA",
                    "attempts": 1 if f_id == "F0" else 0,
                    "last_error": "QUOTA_EXHAUSTED (ZeroGPU anonymous daily limit)" if f_id == "F0" else "",
                })
            self._write_json(self.queue_path, queue)

        hist = self.get_history()
        if not hist:
            hist = [
                {"id": "h1", "benchmark": "B02", "frame": "F4", "seed": 42, "provider": "FLUX.1-Kontext-Dev", "status": "REJECTED", "note": "Inverteu para Oeste"},
                {"id": "h2", "benchmark": "B02", "frame": "F4", "seed": 108, "provider": "FLUX.1-Kontext-Dev", "status": "APPROVED_BASE (84/100)", "note": "Leste (+X), maos vazias, identidade fiel"},
                {"id": "h3", "benchmark": "B02", "frame": "F4", "seed": 202, "provider": "FLUX.1-Kontext-Dev", "status": "REJECTED", "note": "Negacao 'NO sword/magic' gerou feixe verde"},
                {"id": "h4", "benchmark": "B02", "frame": "F0", "seed": 101, "provider": "FLUX.1-Kontext-Dev", "status": "BLOCKED_QUOTA", "note": "ZeroGPU limite diario anonimo (error: null)"},
            ]
            self._write_json(self.history_path, hist)

    def enqueue_job(self, character: str, action: str, direction: str, frame: str, prompt: str, seed: Optional[int] = None):
        key = f"{character}|{action}|{direction}|{frame}"
        cache = self.get_cache()
        if key in cache:
            return {"skipped": True, "reason": "Frame already in approved cache", "cached": cache[key]}
        queue = self.get_queue()
        job = {
            "id": f"{character}_{action}_{direction}_{frame}_{int(time.time())}",
            "character": character,
            "action": action,
            "direction": direction,
            "frame": frame,
            "prompt": prompt,
            "seed": seed or 101,
            "status": "QUEUED",
            "attempts": 0,
            "last_error": "",
        }
        queue.append(job)
        self._write_json(self.queue_path, queue)
        return {"skipped": False, "job": job}

    def check_storage_ok(self) -> Dict[str, Any]:
        free_gb = SystemMonitor.get_disk_free_gb("C:\\")
        return {"free_gb": free_gb, "min_margin_gb": self.min_disk_margin_gb, "ok": free_gb >= self.min_disk_margin_gb}

    def probe_providers(self) -> Dict[str, Any]:
        rep = self.core.probe_all()
        # Enforce FreeOnlyMode filter
        for p in rep["providers"]:
            p["free_only_allowed"] = ("$0" in p.get("cost", ""))
        return rep
