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

    def test_canonical_pipeline_regressions(self):
        # New exact-direction, identity-gated pipeline tests live in test_dna_next.
        from test_dna_next import TestDNA
        TestDNA("test_identity_retry_and_complete_sheet").test_identity_retry_and_complete_sheet()
        TestDNA("test_failed_frames_never_export").test_failed_frames_never_export()

if __name__=="__main__":unittest.main()
