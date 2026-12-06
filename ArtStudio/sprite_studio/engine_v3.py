import os
import json
import time
import tempfile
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


class ResilientEngineV3:
    def __init__(self, data_dir: str):
        self.data_dir = data_dir
        os.makedirs(data_dir, exist_ok=True)
        self.free_only_mode = True
        self.min_disk_margin_gb = 8.0
        self.projects_data_dir = os.path.join(data_dir, "project_states")
        os.makedirs(self.projects_data_dir, exist_ok=True)
        self.history_path = os.path.join(data_dir, "generation_history.json")
        self.probe_path = os.path.join(data_dir, "engine_probe.json")
        self.core = DarklightArtEngine(self.probe_path)

    def _read_json(self, path: str, default):
        if os.path.exists(path):
            with open(path, "r", encoding="utf-8") as f:
                return json.load(f)
        return default

    def _write_json(self, path: str, data):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        fd, temp = tempfile.mkstemp(prefix=".queue-", suffix=".tmp", dir=os.path.dirname(path))
        try:
            with os.fdopen(fd, "w", encoding="utf-8") as f:
                json.dump(data, f, indent=2, ensure_ascii=False)
            os.replace(temp, path)
        finally:
            if os.path.exists(temp):
                os.unlink(temp)

    def _project_dir(self, project_id: str) -> str:
        safe = "".join(c for c in (project_id or "default") if c.isalnum() or c in "_-")
        pdir = os.path.join(self.projects_data_dir, safe)
        os.makedirs(pdir, exist_ok=True)
        return pdir

    def get_project_queue(self, project_id: str) -> List[Dict[str, Any]]:
        return self._read_json(os.path.join(self._project_dir(project_id), "queue.json"), [])

    def save_project_queue(self, project_id: str, queue: List[Dict[str, Any]]):
        self._write_json(os.path.join(self._project_dir(project_id), "queue.json"), queue)

    def get_project_cache(self, project_id: str) -> Dict[str, Any]:
        return self._read_json(os.path.join(self._project_dir(project_id), "cache.json"), {})

    def save_project_cache(self, project_id: str, cache: Dict[str, Any]):
        self._write_json(os.path.join(self._project_dir(project_id), "cache.json"), cache)

    # Backward-compatible aliases scoped to default/explicit project
    def get_queue(self, project_id: str = "proj_loki_rajada") -> List[Dict[str, Any]]:
        return self.get_project_queue(project_id)

    def get_cache(self, project_id: str = "proj_loki_rajada") -> Dict[str, Any]:
        return self.get_project_cache(project_id)

    def get_history(self) -> List[Dict[str, Any]]:
        return self._read_json(self.history_path, [])

    def append_history(self, entry: Dict[str, Any]):
        hist = self.get_history()
        hist.insert(0, entry)
        self._write_json(self.history_path, hist[:200])

    def seed_benchmark02_state(self, base_studio_dir: str):
        """Seed ONLY proj_loki_rajada (Benchmark 02) — never leaks into other projects!"""
        pid = "proj_loki_rajada"
        cache = self.get_project_cache(pid)
        f4_key = f"{pid}|ultimate_loki|RajadaArcana|E|F4"
        f4_path = os.path.join(base_studio_dir, "benchmark_02_f4_tests", "f4_real_processed_1x.png")
        if f4_key not in cache and os.path.exists(f4_path):
            cache[f4_key] = {
                "project_id": pid,
                "frame": "F4",
                "seed": 108,
                "provider": "PublicGradioProvider(FLUX.1-Kontext-Dev)",
                "path": f4_path,
                "rel": "benchmark_02_f4_tests/f4_real_processed_1x.png",
                "status": "approved_experimental",
                "quality_score": 84,
                "timestamp": "2026-12-06 18:02:50",
            }
            self.save_project_cache(pid, cache)

        q = self.get_project_queue(pid)
        if not q:
            for f_id, seed, desc in [
                ("F0", 101, "Guarda arcana Leste"), ("F1", 102, "Antecipacao corporal"),
                ("F2", 103, "Concentracao de magia"), ("F3", 104, "Preparacao do disparo"),
                ("F5", 106, "Continuacao"), ("F6", 107, "Recuperacao"), ("F7", 109, "Retorno"),
            ]:
                q.append({
                    "id": f"{pid}_E_{f_id}",
                    "project_id": pid,
                    "character": "ultimate_loki",
                    "action": "RajadaArcana",
                    "direction": "E",
                    "frame": f_id,
                    "seed": seed,
                    "description": desc,
                    "status": "PENDING_QUOTA",
                    "attempts": 1 if f_id == "F0" else 0,
                    "last_error": "QUOTA_EXHAUSTED (ZeroGPU)" if f_id == "F0" else "",
                })
            self.save_project_queue(pid, q)

        if not os.path.exists(self.history_path):
            self._write_json(self.history_path, [
                {"id": "h2", "project_id": pid, "benchmark": "B02", "frame": "F4", "seed": 108, "provider": "FLUX.1-Kontext-Dev", "status": "APPROVED_BASE (84/100)", "note": "Leste (+X), maos vazias"},
            ])

    def build_project_queue(self, project: Dict[str, Any]) -> Dict[str, Any]:
        """Build an isolated queue strictly for this project's animations, directions, weapon, and refs."""
        pid = project["id"]
        cache = self.get_project_cache(pid)
        anims = project.get("animations") or ["Idle"]
        dirs = project.get("directions") or ["E"]
        char_id = project.get("character", "ultimate_loki")
        weapon = (project.get("custom") or {}).get("weapons", "")
        desc = project.get("description", "")
        refs = project.get("references") or []

        new_q = []
        seed_base = 300
        for act in anims:
            for dr in dirs:
                for fi in range(8):
                    f_id = f"F{fi}"
                    key = f"{pid}|{char_id}|{act}|{dr}|{f_id}"
                    if key in cache:
                        continue
                    new_q.append({
                        "id": f"{pid}_{act}_{dr}_{f_id}",
                        "project_id": pid,
                        "character": char_id,
                        "weapon": weapon,
                        "action": act,
                        "direction": dr,
                        "frame": f_id,
                        "seed": seed_base + len(new_q),
                        "description": desc,
                        "references": refs,
                        "status": "QUEUED",
                        "attempts": 0,
                        "last_error": "",
                    })
        self.save_project_queue(pid, new_q)
        return {"project_id": pid, "cached_count": len(cache), "queued_count": len(new_q), "queue": new_q, "cache": cache}

    def enqueue_job(self, project_id: str, character: str, action: str, direction: str, frame: str, prompt: str, seed: Optional[int] = None):
        key = f"{project_id}|{character}|{action}|{direction}|{frame}"
        cache = self.get_project_cache(project_id)
        if key in cache:
            return {"skipped": True, "reason": "Frame already in this project's cache", "cached": cache[key]}
        q = self.get_project_queue(project_id)
        job = {
            "id": f"{project_id}_{action}_{direction}_{frame}_{int(time.time())}",
            "project_id": project_id,
            "character": character,
            "action": action,
            "direction": direction,
            "frame": frame,
            "prompt": prompt,
            "seed": seed or 301,
            "status": "QUEUED",
            "attempts": 0,
            "last_error": "",
        }
        q.append(job)
        self.save_project_queue(project_id, q)
        return {"skipped": False, "job": job}

    def check_storage_ok(self) -> Dict[str, Any]:
        free_gb = SystemMonitor.get_disk_free_gb(self.data_dir)
        return {"free_gb": free_gb, "min_margin_gb": self.min_disk_margin_gb, "ok": free_gb >= self.min_disk_margin_gb}

    def probe_providers(self) -> Dict[str, Any]:
        rep = self.core.probe_all()
        for p in rep["providers"]:
            p["free_only_allowed"] = ("$0" in p.get("cost", ""))
        return rep
