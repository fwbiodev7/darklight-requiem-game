import os
import json
import mimetypes
import urllib.parse
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from typing import Dict, Any

import sys
STUDIO_DIR = os.path.dirname(os.path.abspath(__file__))
BASE_DIR = os.path.abspath(os.path.join(STUDIO_DIR, ".."))
ART_WT = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\art-studio-benchmark\ArtStudio"
DATA_DIR = os.path.join(STUDIO_DIR, "data")
WEB_DIR = os.path.join(STUDIO_DIR, "web")
EXPORTS_DIR = os.path.join(STUDIO_DIR, "exports")

sys.path.append(BASE_DIR)
from character_profiles import load_or_init_profiles
from engine_v3 import ResilientEngineV3
from art_studio_audit import audit_spritesheet
from knowledge_rules import retrieve_rules_for_task
from skin_engine import run_skin_transfer_benchmark, extract_palette

os.makedirs(DATA_DIR, exist_ok=True)
os.makedirs(WEB_DIR, exist_ok=True)
os.makedirs(EXPORTS_DIR, exist_ok=True)

PROFILES_PATH = os.path.join(DATA_DIR, "character_profiles.json")
ENGINE = ResilientEngineV3(DATA_DIR)
ENGINE.seed_benchmark02_state(BASE_DIR)


def list_knowledge_docs():
    docs = []
    kc_dir = os.path.join(ART_WT, "knowledge_core")
    if os.path.exists(kc_dir):
        for fn in sorted(os.listdir(kc_dir)):
            if fn.endswith(".md"):
                docs.append({"id": fn, "group": "Knowledge Core", "path": os.path.join(kc_dir, fn)})
    docs_dir = os.path.join(ART_WT, "docs")
    if os.path.exists(docs_dir):
        for fn in sorted(os.listdir(docs_dir)):
            if fn.endswith(".md"):
                docs.append({"id": fn, "group": "Art Studio Docs", "path": os.path.join(docs_dir, fn)})
    return docs


def list_references():
    refs = []
    candidates = [
        ("Ultimate Loki Idle8 (E) 2x", os.path.join(BASE_DIR, "references", "loki_idle_e_976.png")),
        ("Ultimate Loki Arcane Hand (E)", os.path.join(BASE_DIR, "references", "loki_arcane_hand_e_256.png")),
        ("Codex Walk E (Espada)", os.path.join(BASE_DIR, "references", "codex_loki_walk_e_2048.png")),
        ("B02 F4 Real (FLUX.1-Kontext seed 108)", os.path.join(BASE_DIR, "benchmark_02_f4_tests", "f4_real_processed_1x.png")),
        ("B02 Hand FX Linhas Temporais v2", os.path.join(BASE_DIR, "benchmark_02_rajada_arcana_v2", "b02_v2_hand_fx_spritesheet.png")),
        ("B02 Projetil Linhas Temporais v2", os.path.join(BASE_DIR, "benchmark_02_rajada_arcana_v2", "b02_v2_projectile_spritesheet.png")),
        ("B01 Walk E v2 (Com Magia)", os.path.join(BASE_DIR, "outputs", "approach_c_v2", "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_1x.png")),
        ("Mapa Real DARKLIGHT (ApprovedMaps/01)", os.path.join(BASE_DIR, "references", "darklight_map01_bg.png")),
    ]
    for title, p in candidates:
        if os.path.exists(p):
            refs.append({"title": title, "rel": os.path.relpath(p, BASE_DIR).replace("\\", "/"), "abs": p})
    return refs


class SpriteStudioHandler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def _send_json(self, obj: Any, status: int = 200):
        raw = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)

    def _send_file(self, path: str):
        if not os.path.exists(path) or not os.path.isfile(path):
            self.send_error(404, "Not found")
            return
        mime, _ = mimetypes.guess_type(path)
        with open(path, "rb") as f:
            data = f.read()
        self.send_response(200)
        self.send_header("Content-Type", mime or "application/octet-stream")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def _read_body_json(self) -> Dict[str, Any]:
        length = int(self.headers.get("Content-Length", "0"))
        if length <= 0:
            return {}
        return json.loads(self.rfile.read(length).decode("utf-8"))

    def do_GET(self):
        parsed = urllib.parse.urlparse(self.path)
        p = parsed.path

        if p == "/" or p == "/index.html":
            return self._send_file(os.path.join(WEB_DIR, "index.html"))

        if p == "/api/state":
            return self._send_json({
                "app": "DARKLIGHT SPRITE STUDIO 2.0",
                "freeOnlyMode": ENGINE.free_only_mode,
                "storage": ENGINE.check_storage_ok(),
                "characters": load_or_init_profiles(PROFILES_PATH),
                "references": list_references(),
                "queue": ENGINE.get_queue(),
                "cache": ENGINE.get_cache(),
                "history": ENGINE.get_history(),
                "knowledge_docs": [{"id": d["id"], "group": d["group"]} for d in list_knowledge_docs()],
            })

        if p == "/api/knowledge/rules":
            qs = urllib.parse.parse_qs(parsed.query)
            cid = (qs.get("character") or ["ultimate_loki"])[0]
            act = (qs.get("action") or ["RajadaArcana"])[0]
            dr = (qs.get("direction") or ["E"])[0]
            tt = (qs.get("task_type") or ["sprite_gen"])[0]
            return self._send_json(retrieve_rules_for_task(cid, act, dr, tt))

        if p == "/api/skin/benchmark":
            out_dir = os.path.join(BASE_DIR, "skin_transfer_benchmark")
            manifest = run_skin_transfer_benchmark(BASE_DIR, out_dir)
            manifest["board_rel"] = os.path.relpath(manifest["board_preview"], BASE_DIR).replace("\\", "/")
            return self._send_json(manifest)

        if p == "/api/providers/probe":
            return self._send_json(ENGINE.probe_providers())

        if p == "/api/audit":
            b01_p = os.path.join(BASE_DIR, "outputs", "approach_c_v2", "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_2x.png")
            ref_p = os.path.join(BASE_DIR, "references", "loki_idle_e_976.png")
            out_j = os.path.join(DATA_DIR, "live_audit.json")
            if os.path.exists(b01_p) and os.path.exists(ref_p):
                rep = audit_spritesheet(b01_p, ref_p, out_j)
                return self._send_json(rep)
            return self._send_json({"error": "No target spritesheet found"}, 404)

        if p == "/api/knowledge/read":
            qs = urllib.parse.parse_qs(parsed.query)
            doc_id = (qs.get("id") or [""])[0]
            for d in list_knowledge_docs():
                if d["id"] == doc_id:
                    with open(d["path"], "r", encoding="utf-8") as f:
                        return self._send_json({"id": doc_id, "group": d["group"], "content": f.read()})
            return self._send_json({"error": "Doc not found"}, 404)

        if p.startswith("/studio_asset/"):
            rel = urllib.parse.unquote(p[len("/studio_asset/"):]).lstrip("/")
            full = os.path.abspath(os.path.join(BASE_DIR, rel))
            if not full.startswith(os.path.abspath(BASE_DIR)):
                return self.send_error(403)
            return self._send_file(full)

        return self.send_error(404)

    def do_POST(self):
        p = urllib.parse.urlparse(self.path).path
        body = self._read_body_json()

        if p == "/api/characters":
            profiles = load_or_init_profiles(PROFILES_PATH)
            new_p = {
                "id": body.get("id") or f"custom_{len(profiles)+1}",
                "name": body.get("name", "Novo Personagem"),
                "category": body.get("category", "Inimigo / Skin"),
                "skin": body.get("skin", "Custom"),
                "form": body.get("form", "Normal"),
                "arsenal": body.get("arsenal", ["Custom"]),
                "palette": body.get("palette", {"primary": "#2EE664"}),
                "ppu1x": int(body.get("ppu1x", 136)),
                "ppu2x": int(body.get("ppu2x", 272)),
                "cell1x": int(body.get("cell1x", 488)),
                "cell2x": int(body.get("cell2x", 976)),
                "pivot": body.get("pivot", [0.5, 0.139344]),
                "magicIdentity": body.get("magicIdentity", ""),
                "anatomyRules": body.get("anatomyRules", ""),
            }
            profiles.append(new_p)
            with open(PROFILES_PATH, "w", encoding="utf-8") as f:
                json.dump(profiles, f, indent=2, ensure_ascii=False)
            return self._send_json({"ok": True, "profile": new_p})

        if p == "/api/queue/enqueue":
            res = ENGINE.enqueue_job(
                character=body.get("character", "ultimate_loki"),
                action=body.get("action", "RajadaArcana"),
                direction=body.get("direction", "E"),
                frame=body.get("frame", "F0"),
                prompt=body.get("prompt", ""),
                seed=body.get("seed"),
            )
            return self._send_json(res)

        if p == "/api/export":
            # Export isolated package (never touches Unity main Assets!)
            char_id = body.get("character", "ultimate_loki")
            action = body.get("action", "RajadaArcana")
            direction = body.get("direction", "E")
            pkg_dir = os.path.join(EXPORTS_DIR, f"{char_id}_{action}_{direction}")
            os.makedirs(pkg_dir, exist_ok=True)
            manifest = {
                "exportedAt": "2026-12-06",
                "character": char_id,
                "action": action,
                "direction": direction,
                "unityTarget": f"FabiusStoriesV3_{char_id}_{action}_{direction}",
                "cell1x": 488, "ppu1x": 136, "cell2x": 976, "ppu2x": 272,
                "pivot": body.get("pivot", [0.5, 0.139344]),
                "handEmitXY": body.get("handEmitXY", [350, 267]),
                "hitboxSuggestion": body.get("hitboxSuggestion", {"x": 280, "y": 210, "w": 160, "h": 110}),
                "autoIntegrateUnity": False,
                "note": "Exportado isoladamente. Integrar somente apos aprovacao humana.",
            }
            m_path = os.path.join(pkg_dir, "export_manifest.json")
            with open(m_path, "w", encoding="utf-8") as f:
                json.dump(manifest, f, indent=2, ensure_ascii=False)
            return self._send_json({"ok": True, "exportDir": pkg_dir, "manifest": manifest})

        return self.send_error(404)


def run_server(port: int = 8765):
    srv = ThreadingHTTPServer(("127.0.0.1", port), SpriteStudioHandler)
    print(f"DARKLIGHT SPRITE STUDIO 1.0 running at http://127.0.0.1:{port}")
    srv.serve_forever()


if __name__ == "__main__":
    run_server()
