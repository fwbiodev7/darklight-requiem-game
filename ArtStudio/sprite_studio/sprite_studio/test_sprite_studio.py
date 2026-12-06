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
        self.assertIn("ultimate_loki|RajadaArcana|E|F4", st["cache"])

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
            self.assertFalse(res["manifest"]["autoIntegrateUnity"])


if __name__ == "__main__":
    unittest.main()
