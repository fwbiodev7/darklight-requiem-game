import unittest
import json
import threading
import urllib.request
from http.server import ThreadingHTTPServer

import sys, os
sys.path.append(os.path.dirname(__file__))
from server import SpriteStudioHandler


class TestSpriteStudioAPI(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.srv = ThreadingHTTPServer(("127.0.0.1", 0), SpriteStudioHandler)
        cls.port = cls.srv.server_address[1]
        cls.thread = threading.Thread(target=cls.srv.serve_forever, daemon=True)
        cls.thread.start()

    @classmethod
    def tearDownClass(cls):
        cls.srv.shutdown()

    def _get_json(self, path):
        with urllib.request.urlopen(f"http://127.0.0.1:{self.port}{path}", timeout=15) as r:
            self.assertEqual(r.status, 200)
            return json.loads(r.read())

    def test_state_and_profiles(self):
        st = self._get_json("/api/state")
        self.assertTrue(st["freeOnlyMode"])
        names = [c["id"] for c in st["characters"]]
        for req_id in ["fabius_normal", "fabius_ruptura", "serafim_carmesim", "ultimate_loki", "lucius_normal", "lucius_arconte"]:
            self.assertIn(req_id, names)
        self.assertIn("proj_loki_rajada|ultimate_loki|RajadaArcana|E|F4", st["cache"])

    def test_audit_endpoint(self):
        rep = self._get_json("/api/audit")
        self.assertEqual(rep["foot_vertical_jitter_px"], 0)
        self.assertGreater(rep["avg_palette_adherence"], 0.99)

    def test_knowledge_and_export(self):
        doc = self._get_json("/api/knowledge/read?id=ART_KNOWLEDGE.md")
        self.assertIn("DARKLIGHT", doc["content"])
        rules = self._get_json("/api/knowledge/rules?character=ultimate_loki&action=RajadaArcana&direction=E&task_type=skin_transfer")
        self.assertGreaterEqual(len(rules["applied_rules"]), 5)
        skin = self._get_json("/api/skin/benchmark")
        self.assertGreater(len(skin["extracted_palette"]), 3)
        req = urllib.request.Request(
            f"http://127.0.0.1:{self.port}/api/export",
            data=json.dumps({"character": "ultimate_loki", "action": "RajadaArcana", "direction": "E"}).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req, timeout=10) as r:
            res = json.loads(r.read())
            self.assertTrue(res["ok"])
            self.assertTrue(res["zipFile"].endswith(".zip"))
            self.assertFalse(res["manifest"]["autoIntegrateUnity"])

    def test_v3_assistant_projects_and_upload(self):
        # 1. Creative Assistant structured parser
        req_a = urllib.request.Request(
            f"http://127.0.0.1:{self.port}/api/assistant/parse",
            data=json.dumps({"text": "Crie uma skin inspirada em Herobrine mantendo o rosto e o corpo do Fabius"}).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req_a, timeout=10) as r:
            pa = json.loads(r.read())
            self.assertEqual(pa["character"], "fabius_normal")
            self.assertTrue(pa["isSkinCreation"])
            self.assertTrue(pa["preserve"]["face"])

        # 2. Save project & verify persistence
        req_p = urllib.request.Request(
            f"http://127.0.0.1:{self.port}/api/projects",
            data=json.dumps({"id": "proj_test_v3", "name": "Skin Teste", "character": "ultimate_loki", "step": 3}).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req_p, timeout=10) as r:
            pr = json.loads(r.read())
            self.assertTrue(pr["ok"])
        projs = self._get_json("/api/projects")
        self.assertTrue(any(p["id"] == "proj_test_v3" for p in projs))

        # 3. Reference image upload (1x1 transparent PNG)
        b64_1x1 = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="
        req_u = urllib.request.Request(
            f"http://127.0.0.1:{self.port}/api/references/upload",
            data=json.dumps({"filename": "test_ref.png", "dataUrl": b64_1x1}).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        # 4. Isolated per-project queue & cache (never leaks Benchmark 02 into new projects!)
        req_q = urllib.request.Request(
            f"http://127.0.0.1:{self.port}/api/projects/build_queue",
            data=json.dumps({
                "id": "proj_loki_sword_isolated",
                "name": "Loki Espada",
                "character": "ultimate_loki",
                "animations": ["Idle"],
                "directions": ["E"],
            }).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req_q, timeout=10) as r:
            qr = json.loads(r.read())
            self.assertEqual(qr["cached_count"], 0)
            self.assertEqual(qr["queued_count"], 8)


if __name__ == "__main__":
    unittest.main()
