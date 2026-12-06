import tempfile
import unittest
import zipfile
import json
import time
import threading
from pathlib import Path
from unittest.mock import patch
from PIL import Image
from jarvis_inspector import inspect_frame, difference, analyze
from project_export import export_project
from local_sd_runner import generate_local_flux_klein
from production_controller import ProductionController

class TestJarvis(unittest.TestCase):
    def test_pixel_alpha_and_palette(self):
        a=Image.new("RGBA",(16,16))
        a.putpixel((2,2),(0,200,40,255))
        a.putpixel((12,12),(250,250,250,120))
        d=inspect_frame(a)
        self.assertEqual(d["visiblePixels"],2)
        self.assertEqual(d["partialAlphaPixels"],1)
        self.assertEqual(d["isolatedPixels"],2)
        self.assertEqual(d["uniqueColors"],2)
        self.assertEqual(d["bottomVisibleY"],12)
        self.assertEqual(d["greenFraction"],0.5)

    def test_exact_difference(self):
        a=Image.new("RGBA",(8,8))
        b=a.copy()
        a.putpixel((1,1),(255,0,0,255))
        b.putpixel((2,2),(0,255,0,255))
        b.putpixel((0,0),(255,0,0,0))
        d=difference(a,b,True)
        self.assertEqual(d["changedPixels"],2)
        self.assertEqual(d["silhouetteIoU"],0)
        self.assertEqual(d["heatmap"].getpixel((1,1)),(255,72,94,255))
        self.assertEqual(d["heatmap"].getpixel((2,2)),(70,225,170,255))

    def test_animation_and_vfx(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t)/"sheet.png"
            a=Image.new("RGBA",(64,32))
            for i in range(7):
                a.putpixel(((i%4)*16+2,(i//4)*16+8),(0,200,40,255))
            a.save(p)
            r=analyze(p,"sheet",cell=16,durations=[100]*8)
            self.assertEqual(r["cycleMs"],800)
            self.assertEqual(len(r["transitionsIncludingLoop"]),8)
            self.assertEqual(r["duplicateFrames"],6)
            self.assertEqual(r["frames"][7]["visiblePixels"],0)
            self.assertTrue(any("vazio" in w for w in r["warnings"]))
            v=analyze(p,"vfx",cell=16,anchors=[[2,8]]*8)
            self.assertEqual(v["anchorChecks"][0]["alphaAtAnchor"],255)
            self.assertEqual(v["anchorChecks"][7]["alphaAtAnchor"],0)
            self.assertEqual(v["frames"][7]["alphaMass"],0)
            self.assertEqual(v["status"],"diagnostic_only")

    def test_reference_comparison(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t)/"a.png"; q=Path(t)/"b.png"
            a=Image.new("RGBA",(16,16))
            a.putpixel((1,1),(100,50,40,255)); a.save(p)
            a.putpixel((1,1),(200,50,40,255)); a.save(q)
            d=analyze(p,reference=q,output_dir=t)
            self.assertEqual(d["referenceComparisons"][0]["changedPixels"],1)
            self.assertTrue((Path(t)/"diff_F0.png").is_file())

    def test_project_export_refuses_unrelated_and_incomplete(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t)
            frames=root/"projects"/"p1"/"frames";frames.mkdir(parents=True)
            project={"id":"p1","character":"fabius_normal","animations":["Idle"],"directions":["E"]}
            cache={}
            for i in range(8):
                p=frames/f"F{i}.png"
                im=Image.new("RGBA",(488,488))
                im.putpixel((100+i,200),(200,30,40,255));im.save(p)
                cache[f"p1|fabius_normal|Idle|E|F{i}"]={"project_id":"p1","rel":p.relative_to(root).as_posix()}
            export=export_project(root/"exports",root,project,cache,frames.parent)
            with zipfile.ZipFile(root/"exports"/export["zipFile"]) as z:
                self.assertIn("clip_000_E/sheet.png",z.namelist())
                self.assertNotIn("f4_real_processed_1x.png",z.namelist())
                self.assertEqual(json.loads(z.read("manifest.json"))["project_id"],"p1")
            cache["p1|fabius_normal|Idle|E|F0"]["project_id"]="other"
            with self.assertRaises(ValueError): export_project(root/"exports",root,project,cache,frames.parent)

    @patch("local_sd_runner.shutil.disk_usage")
    @patch("local_sd_runner.get_local_sd_status")
    @patch("local_sd_runner.subprocess.run")
    def test_stale_inference_cannot_succeed(self,run,status,disk):
        from types import SimpleNamespace
        disk.return_value=SimpleNamespace(free=20*1024**3)
        status.return_value={"ready":True,"sd_cli":"fake"}
        run.return_value=SimpleNamespace(returncode=0,stdout="",stderr="")
        with tempfile.TemporaryDirectory() as t:
            p=Path(t)/"old.png"
            Image.new("RGBA",(512,512)).save(p)
            before=p.read_bytes()
            r=generate_local_flux_klein("test",str(p))
            self.assertFalse(r["ok"])
            self.assertEqual(before,p.read_bytes())

    def test_batch_sequence_and_pause(self):
        calls=[]; entered=threading.Event(); release=threading.Event()
        def next_frame(pid):
            calls.append(pid)
            if len(calls)==1:
                entered.set(); release.wait(2)
            if len(calls)==3: return {"finished":True,"ok":True}
            return {"ok":True,"job":{"frame":"F"+str(len(calls))}}
        c=ProductionController(next_frame)
        c.start("p1")
        self.assertTrue(entered.wait(2))
        with self.assertRaises(ValueError): c.start("p2")
        c.pause("p1");release.set()
        deadline=time.monotonic()+2
        while c.running and time.monotonic()<deadline:time.sleep(.01)
        self.assertEqual(c.snapshot()["status"],"paused")
        self.assertEqual(c.snapshot()["completed"],1)
        c.start("p1")
        deadline=time.monotonic()+2
        while c.running and time.monotonic()<deadline:time.sleep(.01)
        self.assertEqual(c.snapshot()["status"],"finished")
        self.assertEqual(c.snapshot()["completed"],1)
        self.assertEqual(calls,["p1"]*3)

    def test_batch_stops_on_error(self):
        calls=[]
        def fail(pid):
            calls.append(pid)
            return {"ok":False,"error":"Synthetic error"}
        c=ProductionController(fail);c.start("p1")
        deadline=time.monotonic()+2
        while c.running and time.monotonic()<deadline:time.sleep(.01)
        self.assertEqual(c.snapshot()["status"],"error")
        self.assertEqual(calls,["p1"])

if __name__=="__main__": unittest.main()
