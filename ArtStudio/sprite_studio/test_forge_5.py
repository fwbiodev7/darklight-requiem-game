import json
import os
import tempfile
import threading
import unittest
import urllib.request
from PIL import Image, ImageDraw

from http.server import ThreadingHTTPServer
from model_manager import ModelManager
from anatomical_engine import AnatomicalEngine
from jarvis_vision import JarvisVisionEngine
from darklight_artist_lora import build_darklight_style_dataset
from jarvis_core import JarvisCore
from live_jobs import LiveJobs
from server import SpriteStudioHandler


class TestForge5Core(unittest.TestCase):
    def test_model_manager_and_jarvis_core(self):
        mm = ModelManager()
        models = mm.list_models()
        ids = {m["id"]: m for m in models}
        self.assertTrue(ids["klein_distilled"]["installed"])
        self.assertTrue(ids["klein_base"]["installed"])

        core = JarvisCore(tempfile.gettempdir())
        plan = core.plan_production("ultimate_loki", "RajadaArcana", "E", "PunhosArcanos", prefer_speed=True)
        self.assertEqual(plan["selected_model"]["id"], "klein_distilled")
        self.assertEqual(len(plan["anatomy_plan"]["phases"]), 8)
        self.assertEqual(len(plan["protocol_steps"]), 14)
        self.assertFalse(plan["is_transformation"])
        self.assertIn("Fair peach-ivory", plan["visual_dna"]["character"]["skin_tone"])
        self.assertEqual(plan["motion_db"]["hit_shape"], "Thrust")
        # Transformation vs Skin distinction
        rup = core.visual_dna.get_profile("fabius_ruptura")
        self.assertTrue(rup["is_transformation"])
        # Layered conditioning & identity audit
        self.assertIn("weapon_layer", plan["visual_dna"]["layered_conditioning"])
        self.assertIn("vfx_layer", plan["visual_dna"]["layered_conditioning"])
        canon_ref = plan["visual_dna"]["canonical_refs"][0]
        id_ok = core.audit_candidate_identity(canon_ref, "ultimate_loki", "E")
        self.assertFalse(id_ok["rejected"])
        self.assertGreaterEqual(id_ok["identity_score"], 75.0)
        with tempfile.TemporaryDirectory() as tmp_id:
            bad_p = os.path.join(tmp_id, "bad_red.png")
            im = Image.new("RGBA", (128, 128), (255, 255, 255, 255))
            ImageDraw.Draw(im).rectangle([10, 80, 118, 120], fill=(220, 30, 30, 255))
            im.save(bad_p)
            id_bad = core.audit_candidate_identity(bad_p, "ultimate_loki", "E")
            self.assertTrue(id_bad["rejected"])

    def test_vision_and_lora_dataset(self):
        with tempfile.TemporaryDirectory() as tmp:
            p1 = os.path.join(tmp, "a.png")
            p2 = os.path.join(tmp, "b.png")
            im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
            ImageDraw.Draw(im).rectangle([32, 16, 96, 112], fill=(40, 200, 90, 255))
            im.save(p1)
            im.save(p2)  # duplicate hash should be deduplicated!

            vis = JarvisVisionEngine().inspect_frame(p1, p1)
            self.assertEqual(vis["mathematical_metrics"]["height_delta_vs_ref_pct"], 0.0)
            self.assertFalse(vis["semantic_vlm"]["available"])
            self.assertTrue(vis["human_approval_required"])

            ds = build_darklight_style_dataset([tmp], os.path.join(tmp, "out"))
            self.assertEqual(ds["total_unique_approved"], 1)

    def test_live_jobs_restart_recovery(self):
        with tempfile.TemporaryDirectory() as tmp:
            jdir = os.path.join(tmp, "live_jobs", "j1")
            os.makedirs(jdir, exist_ok=True)
            state_path = os.path.join(jdir, "job_state.json")
            with open(state_path, "w", encoding="utf-8") as f:
                json.dump({"id": "j1", "kind": "prod", "status": "running", "started": 1700000000.0, "ended": 1700000005.0, "log": ["started"]}, f)
            lj = LiveJobs(tmp, tmp)
            st = lj.status("j1")
            self.assertIsNotNone(st)
            self.assertEqual(st["status"], "interrupted")

    def test_server_forge5_endpoints(self):
        httpd = ThreadingHTTPServer(("127.0.0.1", 0), SpriteStudioHandler)
        port = httpd.server_address[1]
        t = threading.Thread(target=httpd.serve_forever, daemon=True)
        t.start()
        try:
            with urllib.request.urlopen(f"http://127.0.0.1:{port}/api/models", timeout=5) as r:
                mods = json.loads(r.read().decode("utf-8"))
                self.assertIn("models", mods)
            with urllib.request.urlopen(f"http://127.0.0.1:{port}/api/visual_dna?character=ultimate_loki&direction=E", timeout=5) as r:
                dna = json.loads(r.read().decode("utf-8"))
                self.assertEqual(dna["character"]["id"], "ultimate_loki")
            with urllib.request.urlopen(f"http://127.0.0.1:{port}/api/motion_db?action=RajadaArcana&direction=E", timeout=5) as r:
                mdb = json.loads(r.read().decode("utf-8"))
                self.assertEqual(mdb["frame_count"], 8)
            req = urllib.request.Request(
                f"http://127.0.0.1:{port}/api/jarvis/plan",
                data=json.dumps({"character": "ultimate_loki", "anim": "RajadaArcana", "direction": "E", "prefer_speed": True}).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urllib.request.urlopen(req, timeout=5) as r:
                plan = json.loads(r.read().decode("utf-8"))
                self.assertEqual(plan["selected_model"]["id"], "klein_distilled")
            req2 = urllib.request.Request(
                f"http://127.0.0.1:{port}/api/lora/prepare_dataset",
                data=b"{}",
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urllib.request.urlopen(req2, timeout=10) as r:
                ds = json.loads(r.read().decode("utf-8"))
                self.assertTrue(ds["ok"])
        finally:
            httpd.shutdown()
            httpd.server_close()


if __name__ == "__main__":
    unittest.main()
