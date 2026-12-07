import json,tempfile,unittest,zipfile
from pathlib import Path
from workshop_tools import combat_plan
from autonomous_tools import make_fx,make_stone_tile

class TestWorkshop(unittest.TestCase):
    def test_combat_export(self):
        with tempfile.TemporaryDirectory() as t:
            r=combat_plan(t,t,{"action":"LightAttack","startup":.12,"active":.10,"recovery":.22,"range":1.6,"angle":110})
            with zipfile.ZipFile(Path(t)/r["zip"]) as z:
                p=json.loads(z.read("combat_plan.json"))
                self.assertEqual(p["total_s"],.44)
                self.assertFalse(p["runtime_verified"])
                self.assertEqual(p["hitbox_proposal"]["angle_deg"],110)
    def test_invalid_combat(self):
        with tempfile.TemporaryDirectory() as t:
            for body in ({"angle":361},{"range":-2},{"startup":float("nan")},{"action":"unknown"}):
                with self.assertRaises(ValueError):combat_plan(t,t,body)
    def test_supported_effects(self):
        for k in ("arcane","impact","ring","flame"):
            frames=make_fx(k,64,108,(24,195,82))
            self.assertEqual(len(frames),8)
            self.assertTrue(all(f.mode=="RGBA" and f.size==(64,64) for f in frames))
    def test_tile_determinism(self):
        a=make_stone_tile(64,108,(96,103,107))
        self.assertEqual(a.tobytes(),make_stone_tile(64,108,(96,103,107)).tobytes())
if __name__=="__main__":unittest.main()
