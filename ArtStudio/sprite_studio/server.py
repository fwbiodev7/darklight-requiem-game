import os
import json
import mimetypes
import threading
import re
import uuid
import urllib.parse
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from typing import Dict, Any

import sys
STUDIO_DIR = os.path.dirname(os.path.abspath(__file__))
BASE_DIR = os.path.abspath(os.path.join(STUDIO_DIR, ".."))
ART_WT = BASE_DIR
DATA_DIR = os.path.join(STUDIO_DIR, "data")
WEB_DIR = os.path.join(STUDIO_DIR, "web")
EXPORTS_DIR = os.path.join(STUDIO_DIR, "exports")

sys.path.append(BASE_DIR)
sys.path.append(os.path.join(BASE_DIR, "pipeline"))
sys.path.append(STUDIO_DIR)
from character_profiles import load_or_init_profiles
from engine_v3 import ResilientEngineV3
from art_studio_audit import audit_spritesheet
from knowledge_rules import retrieve_rules_for_task
from skin_engine import run_skin_transfer_benchmark, extract_palette
from projects_store import load_projects, save_project, save_uploaded_reference, parse_creative_command, create_export_zip
from local_sd_runner import get_local_sd_status, generate_local_flux_klein
from fix_benchmark01_v2 import clean_background_and_interior_pockets
from jarvis_core import JarvisCore
from jarvis_intelligent_gen import JarvisIntelligentGenerator
from darklight_artist_lora import build_darklight_style_dataset
from PIL import Image

JARVIS_CORE = JarvisCore(DATA_DIR)
JARVIS_GEN = JarvisIntelligentGenerator(os.path.join(DATA_DIR, "jarvis_intelligent"))
from autonomous_tools import run_asset, knowledge_plan
from project_export import export_project
from jarvis_inspector import run_inspection, inspect_frame
from production_controller import ProductionController
from sprite_quality import prepare_inputs, character_prompt, process_candidate, QUALITY, DIRECTIONS
from ruflo_bridge import plan as ruflo_plan
from pixel_engine import run_pixel_engine
from live_jobs import LiveJobs

os.makedirs(DATA_DIR, exist_ok=True)
os.makedirs(WEB_DIR, exist_ok=True)
os.makedirs(EXPORTS_DIR, exist_ok=True)

PROFILES_PATH = os.path.join(DATA_DIR, "character_profiles.json")
PROJECTS_PATH = os.path.join(DATA_DIR, "projects.json")
UPLOADS_DIR = os.path.join(DATA_DIR, "uploads")
ENGINE = ResilientEngineV3(DATA_DIR)
ENGINE.seed_benchmark02_state(BASE_DIR)
LIVE=LiveJobs(BASE_DIR,DATA_DIR)



FRAME_LOCK = threading.Lock()

def generate_project_frame(pid):
    q = ENGINE.get_project_queue(pid)
    job = next((j for j in q if j.get("status") in ("QUEUED", "PENDING_QUOTA")), None)
    if not job:
        return {"ok": True, "finished": True, "pending": any(j.get("status") == "PAUSED" for j in q)}
    char_id = job["character"]
    if not all(isinstance(v,str) and v and not any(c in v for c in ("/","\\",":","..")) for v in (char_id,job["action"],job["direction"],job["frame"])):
        return {"ok":False,"error":"Identificador de quadro inválido."}
    kc = retrieve_rules_for_task(char_id, job["action"], job["direction"], "sprite_gen")
    phase_index = int(job["frame"].lstrip("F"))
    phases = kc.get("frame_phases", [])
    phase = phases[phase_index] if 0 <= phase_index < len(phases) else ""
    project = next((x for x in load_projects(PROJECTS_PATH) if x.get("id") == pid), {})
    out_dir = os.path.join(ENGINE._project_dir(pid), "frames")
    os.makedirs(out_dir, exist_ok=True)
    work_dir = os.path.join(out_dir, "attempt_" + uuid.uuid4().hex)
    os.makedirs(work_dir)
    concept = project.get("conceptImage") if project.get("conceptStatus")=="APPROVED_MANUAL" else None
    reference,refs,conditioning=prepare_inputs(BASE_DIR,work_dir,char_id,job["direction"],job.get("references") or [],concept)
    prompt=character_prompt(char_id,job["action"],job["direction"],job.get("description",""),weapon=job.get("weapon",""),phase=phase,ref_count=len(refs))
    raw_out=os.path.join(work_dir,"raw.png")
    clean_out=os.path.join(work_dir,"candidate.png")
    gen=generate_local_flux_klein(prompt,raw_out,ref_images=refs,width=512,height=512,steps=QUALITY["balanced"],seed=job.get("seed",301))
    if gen.get("ok"):
        im = Image.open(raw_out).convert("RGBA")
        concept_scale=(project.get("conceptCalibration") or {}).get("scale")
        clean,calibration=process_candidate(im,reference,uniform_scale=concept_scale)
        audit = inspect_frame(clean)
        if not audit["visiblePixels"]:
            return {"ok":False,"error":"Candidato vazio após processamento; revisão necessária."}
        clean.save(clean_out)
        job["diagnostics"] = {"visiblePixels":audit["visiblePixels"],"warnings":audit["warnings"],"visualReviewRequired":True,"calibration":calibration,"conditioning":conditioning}
        if not concept_scale:
            job["diagnostics"]["warnings"].append("Escala não calibrada por conceito aprovado; não certificar alinhamento do clip.")
        rel = os.path.relpath(clean_out, BASE_DIR).replace("\\", "/")
        job["status"] = "DONE"
        job["rel"] = rel
        ENGINE.save_project_queue(pid, q)
        cache = ENGINE.get_project_cache(pid)
        cache_key = f"{pid}|{char_id}|{job['action']}|{job['direction']}|{job['frame']}"
        cache[cache_key] = {"project_id": pid, "frame": job["frame"], "seed": job["seed"], "provider": gen["provider"], "rel": rel, "status": "generated_local"}
        ENGINE.save_project_cache(pid, cache)
        return {"ok": True, "job": job, "url": f"/studio_asset/{urllib.parse.quote(rel)}"}
    job["attempts"] = job.get("attempts", 0) + 1
    job["last_error"] = gen.get("error", "Local gen error")
    ENGINE.save_project_queue(pid, q)
    return {"ok":False,"error":job["last_error"]}

def guarded_next_frame(pid):
    if not FRAME_LOCK.acquire(blocking=False):
        return {"ok":False,"error":"Já há geração de quadro em execução."}
    try:
        return generate_project_frame(pid)
    except (ValueError,OSError,KeyError,TypeError) as exc:
        return {"ok":False,"error":str(exc)}
    finally:
        FRAME_LOCK.release()

CONTROLLER=ProductionController(guarded_next_frame)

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


from canonical_jobs import CanonicalJobs

def _canonical_run(jid,body,resume_dir=None,progress=None,cancelled=None):
    char_id = body.get("character", "ultimate_loki")
    action = body.get("action", "RajadaArcana")
    direction = body.get("direction", "E")
    arsenal = body.get("arsenal", "PunhosArcanos")
    plan = JARVIS_CORE.plan_production(char_id, action, direction, arsenal, prefer_speed=bool(body.get("prefer_speed", True)))
    model_id = plan["selected_model"]["id"]
    variant = "distilled" if model_id == "klein_distilled" else "base"
    rep = JARVIS_GEN.run(
        job_id=jid,
        prompt_base=str(body.get("description", ""))[:3000],
        canonical_ref_path=plan["visual_dna"]["canonical_refs"][0],
        pose_descriptions=plan["anatomy_plan"]["phases"],
        max_retries_per_frame=int(body.get("max_retries", 2)),
        seed_base=int(body.get("seed", 108)),
        steps=plan["selected_model"]["steps"],
        character_id=char_id, direction=direction, action=action,
        arsenal=arsenal, model_variant=variant, strategy="precision",
        resume_dir=resume_dir,progress=progress,cancelled=cancelled,
    )
    for k in ("final_sheet","preview","artifact_dir","package","manifest","apng"):
        if rep.get(k):
            rep[k+"_rel"]=os.path.relpath(rep[k],BASE_DIR).replace("\\","/")
    return rep

CANONICAL=CanonicalJobs(os.path.join(DATA_DIR,"canonical_jobs"),_canonical_run,lambda:not CONTROLLER.running and not LIVE.active and not FRAME_LOCK.locked())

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

        if p == "/pixel-editor":
            return self._send_file(os.path.join(WEB_DIR,"pixel_editor.html"))
        if p == "/pixel-editor.js":
            return self._send_file(os.path.join(WEB_DIR,"pixel_editor.js"))
        if p == "/workshop":
            return self._send_file(os.path.join(WEB_DIR,"workshop.html"))
        if p == "/api/workshop/status":
            from workshop_tools import telemetry
            return self._send_json(telemetry(DATA_DIR,get_local_sd_status()))
        if p == "/workshop.js":
            return self._send_file(os.path.join(WEB_DIR,"workshop.js"))
        if p == "/" or p == "/index.html":
            return self._send_file(os.path.join(WEB_DIR, "index.html"))
        if p == "/forge-hud.css":
            return self._send_file(os.path.join(WEB_DIR,"forge-hud.css"))
        if p == "/api/pixel-engine/live":
            try:
                return self._send_json(LIVE.status((urllib.parse.parse_qs(parsed.query).get("id") or [""])[0]))
            except ValueError as exc:
                return self._send_json({"ok":False,"error":str(exc)},404)
        if p == "/pixel-engine":
            return self._send_file(os.path.join(WEB_DIR, "pixel_engine.html"))
        if p == "/forge":
            return self._send_file(os.path.join(WEB_DIR, "forge.html"))
        if p == "/jarvis":
            return self._send_file(os.path.join(WEB_DIR, "jarvis.html"))
        if p == "/asset-lab":
            return self._send_file(os.path.join(WEB_DIR, "asset_lab.html"))
        if p == "/studio.css":
            return self._send_file(os.path.join(WEB_DIR, "studio.css"))
        if p == "/app.js":
            return self._send_file(os.path.join(WEB_DIR, "app.js"))

        if p == "/api/state":
            qs = urllib.parse.parse_qs(parsed.query)
            pid = (qs.get("project_id") or ["proj_loki_rajada"])[0]
            return self._send_json({
                "app": "DARKLIGHT SPRITE STUDIO 3.0",
                "freeOnlyMode": ENGINE.free_only_mode,
                "storage": ENGINE.check_storage_ok(),
                "localSd": get_local_sd_status(),
                "characters": load_or_init_profiles(PROFILES_PATH),
                "projects": load_projects(PROJECTS_PATH),
                "references": list_references(),
                "queue": ENGINE.get_project_queue(pid),
                "cache": ENGINE.get_project_cache(pid),
                "history": ENGINE.get_history(),
                "knowledge_docs": [{"id": d["id"], "group": d["group"]} for d in list_knowledge_docs()],
            })

        if p == "/api/ruflo/plan":
            return self._send_json(ruflo_plan("whole-project"))

        if p == "/api/production/status":
            return self._send_json(CONTROLLER.snapshot())

        if p == "/api/project_state":
            qs = urllib.parse.parse_qs(parsed.query)
            pid = (qs.get("id") or ["proj_loki_rajada"])[0]
            return self._send_json({
                "project_id": pid,
                "localSd": get_local_sd_status(),
                "queue": ENGINE.get_project_queue(pid),
                "cache": ENGINE.get_project_cache(pid),
            })

        if p == "/api/projects":
            return self._send_json(load_projects(PROJECTS_PATH))

        if p == "/api/models":
            return self._send_json({
                "models": JARVIS_CORE.models.list_models(),
                "server_healthy": JARVIS_CORE.persistent.is_healthy(),
                "active_server_model": JARVIS_CORE.persistent.active_model,
            })

        if p == "/api/jarvis/jobs":
            try:
                jid=(urllib.parse.parse_qs(parsed.query).get("id") or [None])[0]
                return self._send_json(CANONICAL.status(jid) if jid else {"jobs":CANONICAL.list()})
            except ValueError as exc:return self._send_json({"ok":False,"error":str(exc)},404)

        if p == "/api/visual_dna":
            q = urllib.parse.parse_qs(parsed.query)
            ch = q.get("character", ["ultimate_loki"])[0]
            act = q.get("action", ["Idle"])[0]
            d = q.get("direction", ["E"])[0]
            wp = q.get("weapon", ["PunhosArcanos"])[0]
            try:
                return self._send_json(JARVIS_CORE.visual_dna.query(ch, act, d, wp))
            except (ValueError,OSError,KeyError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)

        if p == "/api/motion_db":
            q = urllib.parse.parse_qs(parsed.query)
            act = q.get("action", ["RajadaArcana"])[0]
            wp = q.get("weapon", ["PunhosArcanos"])[0]
            d = q.get("direction", ["E"])[0]
            return self._send_json(JARVIS_CORE.motion_db.query(act, wp, d))

        if p == "/api/export/download":
            qs = urllib.parse.parse_qs(parsed.query)
            fn = os.path.basename((qs.get("file") or [""])[0])
            return self._send_file(os.path.join(EXPORTS_DIR, fn))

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
            b01_candidates = [
                os.path.join(BASE_DIR, "outputs", "approach_c_v2", "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_2x.png"),
                os.path.join(BASE_DIR, "benchmark_01_loki_arcane_walk_e", "approach_c_v2", "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_2x.png"),
            ]
            b01_p = next((c for c in b01_candidates if os.path.exists(c)), b01_candidates[0])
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
            if os.path.commonpath([os.path.realpath(full), os.path.realpath(BASE_DIR)]) != os.path.realpath(BASE_DIR):
                return self.send_error(403)
            return self._send_file(full)

        return self.send_error(404)

    def do_POST(self):
        p = urllib.parse.urlparse(self.path).path
        if p == "/api/pixel-editor/export" and int(self.headers.get("Content-Length","0"))>64*1024**2:
            return self._send_json({"ok":False,"error":"EDITOR_EXPORT_TOO_LARGE"},413)
        body = self._read_body_json()

        if p == "/api/pixel-editor/export":
            try:
                from pixel_editor_export import export_editor
                return self._send_json(export_editor(BASE_DIR,DATA_DIR,body))
            except (ValueError,OSError,TypeError,KeyError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)
        if p == "/api/workshop/combat":
            try:
                from workshop_tools import combat_plan
                return self._send_json(combat_plan(BASE_DIR,DATA_DIR,body))
            except (ValueError,OSError,TypeError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)
        if p in ("/api/pixel-engine/start","/api/pixel-engine/cancel"):
            if p.endswith("/start") and CANONICAL.active:return self._send_json({"ok":False,"error":"JARVIS ocupado"},409)
            try:
                if p.endswith("/start"):
                    return self._send_json(LIVE.start(body),202)
                return self._send_json(LIVE.cancel(body.get("id")))
            except (ValueError,TypeError,OSError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)
        if p == "/api/pixel-engine/run":
            try:
                return self._send_json(run_pixel_engine(BASE_DIR, DATA_DIR, body))
            except (ValueError,OSError,KeyError,TypeError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)

        if p == "/api/jarvis/inspect":
            try:
                return self._send_json(run_inspection(BASE_DIR, DATA_DIR, body))
            except (ValueError, OSError, KeyError, TypeError) as exc:
                return self._send_json({"ok": False, "error": str(exc)}, 400)

        if p in ("/api/autonomous/plan", "/api/autonomous/generate"):
            try:
                if p.endswith("/plan"):
                    return self._send_json(knowledge_plan(str(body.get("character", "ultimate_loki")), str(body.get("action", "Idle")), str(body.get("direction", "E")), BASE_DIR))
                return self._send_json(run_asset(BASE_DIR, DATA_DIR, body))
            except (ValueError, OSError, TypeError) as exc:
                return self._send_json({"ok": False, "error": str(exc)}, 400)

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
                project_id=body.get("project_id", "proj_loki_rajada"),
                character=body.get("character", "ultimate_loki"),
                action=body.get("action", "RajadaArcana"),
                direction=body.get("direction", "E"),
                frame=body.get("frame", "F0"),
                prompt=body.get("prompt", ""),
                seed=body.get("seed"),
            )
            return self._send_json(res)

        if p == "/api/projects":
            proj = save_project(PROJECTS_PATH, body)
            return self._send_json({"ok": True, "project": proj})

        if p == "/api/projects/build_queue":
            if CONTROLLER.running or FRAME_LOCK.locked():
                return self._send_json({"ok":False,"error":"Pause a produção antes de reconstruir a fila."},409)
            proj = save_project(PROJECTS_PATH, body)
            res = ENGINE.build_project_queue(proj)
            return self._send_json({"ok": True, "project": proj, **res})

        if p == "/api/generate/concept":
            pid=body.get("id")
            if not isinstance(pid,str) or not re.fullmatch(r"[A-Za-z0-9_-]{1,100}",pid):
                return self._send_json({"ok":False,"error":"Projeto inválido."},400)
            char_id=body.get("character","ultimate_loki")
            if not any(c["id"]==char_id for c in load_or_init_profiles(PROFILES_PATH)):
                return self._send_json({"ok":False,"error":"Perfil inválido."},400)
            action=(body.get("animations") or ["Idle"])[0]
            direction=(body.get("directions") or ["E"])[0]
            desc=str(body.get("description","")).strip()
            if not desc:return self._send_json({"ok":False,"error":"Descreva o protótipo."},400)
            if CONTROLLER.running or not FRAME_LOCK.acquire(blocking=False):
                return self._send_json({"ok":False,"error":"Outra produção está em execução."},409)
            try:
                custom=body.get("custom") or {}
                out_dir=os.path.join(ENGINE._project_dir(pid),"frames","concept_"+uuid.uuid4().hex)
                os.makedirs(out_dir,exist_ok=True)
                reference,refs,conditioning=prepare_inputs(BASE_DIR,out_dir,char_id,direction,body.get("references") or [])
                prompt=character_prompt(char_id,action,direction,desc,custom.get("weapons",""),custom.get("magic",""),ref_count=len(refs),task_type="skin_transfer")
                quality=body.get("quality","balanced")
                if quality not in QUALITY:raise ValueError("Modo de qualidade inválido.")
                raw_out=os.path.join(out_dir,"raw.png")
                clean_out=os.path.join(out_dir,"candidate.png")
                gen=generate_local_flux_klein(prompt,raw_out,ref_images=refs,width=512,height=512,steps=QUALITY[quality],seed=int(body.get("seed",404)))
                if not gen.get("ok"):
                    return self._send_json({"ok":False,"error":gen.get("error","Falha na geração local.")},503)
                raw_rel=os.path.relpath(raw_out,BASE_DIR).replace("\\","/")
                try:
                    with Image.open(raw_out) as im:clean,calibration=process_candidate(im,reference)
                except ValueError as exc:
                    return self._send_json({"ok":False,"error":str(exc),"rawImage":raw_rel},422)
                clean.save(clean_out)
                rel=os.path.relpath(clean_out,BASE_DIR).replace("\\","/")
                metadata={"conditioning":conditioning,"calibration":calibration,"prompt":prompt,"steps":gen.get("steps"),"cfg_scale":gen.get("cfg_scale"),"elapsed_s":gen.get("elapsed_s"),"seed":gen.get("seed"),"audit":inspect_frame(clean)}
                with open(os.path.join(out_dir,"diagnostics.json"),"w",encoding="utf-8") as f:json.dump(metadata,f,ensure_ascii=False,indent=2)
                proj=save_project(PROJECTS_PATH,{**body,"conceptImage":rel,"conceptRaw":raw_rel,"conceptCalibration":calibration,"conceptStatus":"GENERATED_LOCAL","conceptDiagnostics":metadata})
                return self._send_json({"ok":True,"conceptImage":rel,"rawImage":raw_rel,"url":"/studio_asset/"+urllib.parse.quote(rel),"elapsed_s":gen.get("elapsed_s"),"diagnostics":metadata,"project":proj})
            except (ValueError,OSError,KeyError,TypeError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)
            finally:
                FRAME_LOCK.release()

        if p == "/api/generate/next":
            pid = body.get("project_id", "proj_loki_rajada")
            if CONTROLLER.running or CANONICAL.active or LIVE.active:
                return self._send_json({"ok":False,"error":"Produção automática em execução."},409)
            res = guarded_next_frame(pid)
            return self._send_json(res,200 if res.get("ok") else 503)

        if p == "/api/production/start":
            if CANONICAL.active or LIVE.active:return self._send_json({"ok":False,"error":"Outro motor ocupado"},409)
            pid=body.get("project_id")
            if not isinstance(pid,str) or not re.fullmatch(r"[A-Za-z0-9_-]{1,100}",pid):
                return self._send_json({"ok":False,"error":"Projeto inválido."},400)
            if not any(x.get("id")==pid for x in load_projects(PROJECTS_PATH)):
                return self._send_json({"ok":False,"error":"Projeto não encontrado."},404)
            try:
                return self._send_json({"ok":True,"production":CONTROLLER.start(pid)})
            except ValueError as exc:
                return self._send_json({"ok":False,"error":str(exc)},409)

        if p == "/api/production/pause":
            return self._send_json({"ok":True,"production":CONTROLLER.pause(body.get("project_id"))})

        if p == "/api/references/upload":
            out_p = save_uploaded_reference(UPLOADS_DIR, body.get("filename", "ref.png"), body.get("dataUrl", ""))
            rel = os.path.relpath(out_p, BASE_DIR).replace("\\", "/")
            return self._send_json({"ok": True, "rel": rel, "url": f"/studio_asset/{urllib.parse.quote(rel)}"})

        if p == "/api/assistant/parse":
            return self._send_json(parse_creative_command(body.get("text", "")))

        if p == "/api/jarvis/plan":
            try:
                return self._send_json(JARVIS_CORE.plan_production(
                    character_id=body.get("character", "ultimate_loki"),
                    action=body.get("action", body.get("anim","RajadaArcana")),
                    direction=body.get("direction", "E"),
                    arsenal=body.get("arsenal", "PunhosArcanos"),
                    prefer_speed=bool(body.get("prefer_speed", True)),
                ))
            except (ValueError,OSError,KeyError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)

        if p in ("/api/jarvis/jobs/start","/api/jarvis/jobs/resume","/api/jarvis/jobs/cancel"):
            try:
                if p.endswith("/cancel"):return self._send_json(CANONICAL.cancel(body.get("id")))
                if p.endswith("/resume"):return self._send_json(CANONICAL.start({},resume=body.get("id")),202)
                JARVIS_CORE.plan_production(body.get("character","ultimate_loki"),body.get("action","RajadaArcana"),body.get("direction","E"),body.get("arsenal","PunhosArcanos"),bool(body.get("prefer_speed",True)))
                return self._send_json(CANONICAL.start(body),202)
            except (ValueError,OSError,KeyError,TypeError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)

        if p == "/api/jarvis/intelligent_run":
            if CANONICAL.active or CONTROLLER.running or LIVE.active or not FRAME_LOCK.acquire(blocking=False):
                return self._send_json({"ok":False,"error":"Outra produção está em execução."},409)
            try:
                import uuid
                return self._send_json(_canonical_run(uuid.uuid4().hex,body))
            except (ValueError,OSError,KeyError,TypeError) as exc:
                return self._send_json({"ok":False,"error":str(exc)},400)
            finally:FRAME_LOCK.release()

        if p == "/api/vision/inspect":
            fp = os.path.abspath(os.path.join(BASE_DIR, body.get("frame_rel", "")))
            rp = os.path.abspath(os.path.join(BASE_DIR, body.get("ref_rel", "references/chars/ultimate_loki.png")))
            if not fp.startswith(os.path.abspath(BASE_DIR)) or not os.path.exists(fp):
                return self._send_json({"error": "Frame not found"}, 404)
            return self._send_json(JARVIS_CORE.vision.inspect_frame(fp, rp))

        if p == "/api/lora/prepare_dataset":
            approved_dirs = [
                os.path.join(BASE_DIR, "references", "chars"),
                os.path.join(BASE_DIR, "benchmark_01_loki_arcane_walk_e", "approach_c_v2"),
                os.path.join(BASE_DIR, "benchmark_02_f4_tests"),
            ]
            manifest = build_darklight_style_dataset(approved_dirs, os.path.join(DATA_DIR, "lora_dataset"))
            return self._send_json({"ok": True, **manifest})

        if p == "/api/server/toggle":
            if body.get("action") == "start":
                return self._send_json(JARVIS_CORE.persistent.start(body.get("model", "distilled")))
            JARVIS_CORE.persistent.stop()
            return self._send_json({"ok": True, "server_healthy": False})

        if p == "/api/queue/control":
            if CONTROLLER.running or FRAME_LOCK.locked():
                return self._send_json({"ok":False,"error":"Pause o lote e aguarde o quadro atual."},409)
            action = body.get("action", "pause")
            pid = body.get("project_id", "proj_loki_rajada")
            job_id = body.get("id")
            q = ENGINE.get_project_queue(pid)
            for j in q:
                if (not job_id or j["id"] == job_id) and j.get("status") not in ("DONE","CANCELLED"):
                    if action == "pause":
                        j["status"] = "PAUSED"
                    elif action == "resume":
                        j["status"] = "QUEUED"
                    elif action == "cancel":
                        j["status"] = "CANCELLED"
            ENGINE.save_project_queue(pid, q)
            return self._send_json({"ok": True, "queue": q})

        if p == "/api/export/zip":
            pid = body.get("project_id")
            project = next((x for x in load_projects(PROJECTS_PATH) if x.get("id") == pid), None)
            if not project:
                return self._send_json({"ok": False, "error": "Selecione um projeto salvo."}, 400)
            try:
                return self._send_json(export_project(EXPORTS_DIR, BASE_DIR, project, ENGINE.get_project_cache(pid), ENGINE._project_dir(pid)))
            except (ValueError, OSError, KeyError, TypeError) as exc:
                return self._send_json({"ok": False, "error": str(exc)}, 409)

        if p == "/api/export/open":
            os.startfile(EXPORTS_DIR)
            return self._send_json({"ok": True, "path": EXPORTS_DIR})

        if p == "/api/export":
            return self._send_json(create_export_zip(EXPORTS_DIR, BASE_DIR, body))

        return self.send_error(404)


def run_server(port: int = 8765):
    srv = ThreadingHTTPServer(("127.0.0.1", port), SpriteStudioHandler)
    print(f"DARKLIGHT SPRITE STUDIO 1.0 running at http://127.0.0.1:{port}")
    srv.serve_forever()


if __name__ == "__main__":
    run_server()
