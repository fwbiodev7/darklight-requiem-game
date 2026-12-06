"""No GPU/network required. Run with python -m unittest test_autonomous_tools -v."""
import tempfile
import unittest
from pathlib import Path
from PIL import Image
from autonomous_tools import make_fx, make_stone_tile, pack_frames, contained, knowledge_plan, run_asset

class TestOfflineTools(unittest.TestCase):
    def test_fx_determinism_and_alpha(self):
        for kind in ("arcane","impact","flame","ring"):
            a=make_fx(kind,64,108,(24,195,82))
            b=make_fx(kind,64,108,(24,195,82))
            self.assertEqual(len(a),8)
            self.assertTrue(all(im.mode=="RGBA" and im.size==(64,64) for im in a))
            self.assertEqual([x.tobytes() for x in a],[x.tobytes() for x in b])
            self.assertGreater(len({x.tobytes() for x in a}),1)
    def test_tile(self):
        a=make_stone_tile(64,1,(96,103,107))
        self.assertEqual(a.size,(64,64))
        self.assertEqual(a.getchannel("A").getextrema(),(255,255))
        self.assertEqual(a.tobytes(),make_stone_tile(64,1,(96,103,107)).tobytes())
    def test_whole_frame_pack(self):
        with tempfile.TemporaryDirectory() as tmp:
            f=[Image.new("RGBA",(32,32),(i,0,0,255)) for i in range(8)]
            m=pack_frames(f,tmp)
            self.assertEqual(m["grid"],[4,2])
            self.assertFalse(m["autoIntegrateUnity"])
            with Image.open(Path(tmp)/"sheet.png") as s:
                self.assertEqual(s.size,(128,64))
                self.assertEqual(s.getpixel((96,32)),(7,0,0,255))
            self.assertTrue((Path(tmp)/"preview.gif").is_file())
            self.assertEqual(len(m["frames"]),8)
            with self.assertRaises(ValueError): pack_frames(f[:7],tmp)
    def test_path(self):
        with tempfile.TemporaryDirectory() as tmp:
            with self.assertRaises(ValueError): contained(tmp,"../outside.png")
    def test_plan(self):
        root=Path(__file__).resolve().parents[1]
        p=knowledge_plan("ultimate_loki","RajadaArcana","E",root)
        self.assertEqual(len(p["phases"]),8)
        self.assertEqual(p["unity_contract"]["cell1x"],488)
        self.assertTrue(any("SKILL" in r for r in p["applied_rules"]))
        self.assertTrue(any("learn-anything" in r for r in p["learningSources"]))

if __name__=="__main__": unittest.main()
