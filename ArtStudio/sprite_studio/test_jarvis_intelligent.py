import os
import tempfile
import unittest
from PIL import Image, ImageDraw

from jarvis_intelligent_gen import (
    select_strategy,
    estimate_production_time,
    evaluate_individual_frames,
    JarvisIntelligentGenerator,
)


class TestJarvisIntelligentGeneration(unittest.TestCase):
    def test_strategy_selection_and_estimates(self):
        self.assertEqual(select_strategy("prototype"), "turbo")
        self.assertEqual(select_strategy("attack_keyframe"), "precision")
        self.assertEqual(select_strategy("walk_cycle"), "jarvis_intelligent")
        est = estimate_production_time("jarvis_intelligent", 8, expected_regen=3)
        self.assertGreater(est["estimated_seconds"], 200)

    def test_selective_regeneration_and_cache(self):
        with tempfile.TemporaryDirectory() as tmp:
            ref_p = os.path.join(tmp, "ref.png")
            ref_im = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
            ImageDraw.Draw(ref_im).rectangle([88, 40, 168, 220], fill=(40, 200, 90, 255))
            ref_im.save(ref_p)

            calls = []

            def fake_gen(prompt, out_path, ref_images=None, width=512, height=512, steps=20, seed=108):
                calls.append((width, height, len(ref_images or [])))
                if width == 1024:
                    # 4x2 sheet: make F0..F2 identical (triggers stagnant detection on F1/F2) and F3..F7 distinct
                    sh = Image.new("RGBA", (1024, 512), (255, 255, 255, 255))
                    d = ImageDraw.Draw(sh)
                    for i in range(8):
                        ox, oy = (i % 4) * 256, (i // 4) * 256
                        shift = 0 if i < 3 else i * 8
                        d.rectangle([ox + 88 + shift, oy + 40, ox + 168 + shift, oy + 220], fill=(30, 180, 80, 255))
                    sh.save(out_path)
                else:
                    # Precision 512x512 replacement frame
                    fr = Image.new("RGBA", (512, 512), (255, 255, 255, 255))
                    ImageDraw.Draw(fr).rectangle([160, 80, 340, 440], fill=(30, 180, 80, 255))
                    fr.save(out_path)
                return {"ok": True, "out_path": out_path}

            gen = JarvisIntelligentGenerator(tmp, generator_fn=fake_gen)
            rep = gen.run(
                job_id="test_job",
                prompt_base="Ultimate Loki East walk",
                canonical_ref_path=ref_p,
                max_retries_per_frame=2,
                seed_base=108,
            )
            self.assertTrue(rep["ok"])
            self.assertFalse(rep["turbo_cached"])
            self.assertTrue(os.path.exists(rep["final_sheet"]))
            self.assertTrue(os.path.exists(rep["before_after_board"]))
            # Verify selective regen happened only for stagnant frames (not all 8!)
            regen_frames = [r for r in rep["selective_regeneration"] if r["action"] == "REGENERATED_PRECISION"]
            preserved_frames = [r for r in rep["selective_regeneration"] if r["action"] == "PRESERVED_FROM_TURBO"]
            self.assertGreater(len(regen_frames), 0)
            self.assertGreater(len(preserved_frames), 0)

            # Second run should hit Turbo cache
            rep2 = gen.run(job_id="test_job_2", prompt_base="Ultimate Loki East walk", canonical_ref_path=ref_p, seed_base=108)
            self.assertTrue(rep2["turbo_cached"])


if __name__ == "__main__":
    unittest.main()
