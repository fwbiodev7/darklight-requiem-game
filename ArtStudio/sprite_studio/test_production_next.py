import json,tempfile,time,unittest,zipfile
from pathlib import Path
from unittest.mock import patch
from PIL import Image
from test_dna_next import sprite
from darklight_visual_dna import DarklightVisualDNA
from jarvis_intelligent_gen import JarvisIntelligentGenerator
from canonical_jobs import CanonicalJobs

class TestProduction(unittest.TestCase):
    def test_pause_resume_and_package(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);sprite(root/"loki_idle_e_976.png")
            calls=[];progress=[]
            def gen(prompt,out,**kw):
                calls.append(kw);sprite(out,kw["seed"]//10%10);return {"ok":True}
            args=dict(job_id="clip",prompt_base="magic",pose_descriptions=[str(i) for i in range(8)],seed_base=100)
            with patch("darklight_visual_dna.ARTSTUDIO_REFS",str(root)),patch.object(DarklightVisualDNA,"audit_identity_vs_canonical",return_value={"ok":True,"rejected":False,"identity_score":75}):
                g=JarvisIntelligentGenerator(str(root),gen)
                a=g.run(**args,progress=progress.append,cancelled=lambda:len(calls)>=3)
                self.assertFalse(a["ok"]);self.assertIsNone(a["final_sheet"])
                original=(Path(a["artifact_dir"])/"frame_F0.png").read_bytes()
                with self.assertRaises(ValueError):g.run(**{**args,"seed_base":101},resume_dir=a["artifact_dir"])
                b=g.run(**args,resume_dir=a["artifact_dir"])
                self.assertTrue(b["ok"],b)
                self.assertEqual(len(calls),8)
                self.assertEqual((Path(b["artifact_dir"])/"frame_F0.png").read_bytes(),original)
                with zipfile.ZipFile(b["package"]) as z:
                    self.assertIn("preview.apng",z.namelist())
                    manifest=json.loads(z.read("manifest.json"))
                    self.assertFalse(manifest["runtime_events_verified"])
                    self.assertEqual(manifest["frames"][4]["rect_unity_bottom_left"],[0,0,488,488])
    def test_restart_job_status(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t)/"job";p.mkdir()
            (p/"state.json").write_text(json.dumps({"id":"job","status":"running","created":1,"completed":[0,1]}))
            jobs=CanonicalJobs(t,lambda *a: {})
            self.assertEqual(jobs.status("job")["status"],"interrupted")
            self.assertEqual(jobs.status("job")["completed"],[0,1])
    def test_job_supervisor(self):
        with tempfile.TemporaryDirectory() as t:
            def run(jid,body,resume,progress,cancelled):
                progress({"completed":[0],"artifact_dir":"fixture"})
                return {"ok":False,"error":"fixture"}
            j=CanonicalJobs(t,run);s=j.start({"test":True})
            for _ in range(100):
                r=j.status(s["id"])
                if r["status"]!="running":break
                time.sleep(.01)
            self.assertEqual(r["status"],"incomplete")
            self.assertEqual(r["completed"],[0])
if __name__=="__main__":unittest.main()
