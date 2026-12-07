import os
import tempfile
import unittest
from PIL import Image, ImageDraw

from model_manager import ModelManager
from anatomical_engine import AnatomicalEngine
from jarvis_vision import JarvisVisionEngine
from darklight_artist_lora import build_darklight_style_dataset
from jarvis_core import JarvisCore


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


if __name__ == "__main__":
    unittest.main()
