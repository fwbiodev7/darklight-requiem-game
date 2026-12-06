import tempfile,time,unittest
from pathlib import Path
from unittest.mock import patch
from types import SimpleNamespace
from PIL import Image,ImageDraw
from live_jobs import LiveJobs
class TestLiveJobs(unittest.TestCase):
    def wait(self,jobs,id):
        end=time.monotonic()+15
        while time.monotonic()<end:
            s=jobs.status(id)
            if s["status"]!="running":return s
            time.sleep(.02)
        self.fail("job did not finish")
    @patch("live_jobs.shutil.disk_usage",return_value=SimpleNamespace(free=20*1024**3))
    @patch("live_jobs.generate_local_flux_klein")
    def test_hybrid_real_files_and_calls(self,gen,disk):
        def fake(prompt,out_path,**kw):
            im=Image.new("RGBA",(512,512),"white")
            for i in range(4):
                x=i%2*256;y=i//2*256
                ImageDraw.Draw(im).rectangle((x+55+i,y+40,x+160,y+210),fill=(20,60+i*20,40,255))
            im.save(out_path)
            return {"ok":True,"seed":kw["seed"],"elapsed_s":1}
        gen.side_effect=fake
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);jobs=LiveJobs(root,root)
            s=jobs.start({"operation":"hybrid","profile":"classic","description":"warrior","cell":64,"nativePreview":False})
            s=self.wait(jobs,s["id"])
            self.assertEqual(s["status"],"done",s)
            self.assertEqual(gen.call_count,2)
            self.assertEqual(len(s["frames"]),8)
            self.assertTrue(all((root/f["path"]).is_file() for f in s["frames"]))
            self.assertTrue((root/s["result"]["zip"]).is_file())
            self.assertEqual(s["result"]["manifest"]["inferenceCalls"],2)
    @patch("live_jobs.shutil.disk_usage",return_value=SimpleNamespace(free=20*1024**3))
    @patch("live_jobs.run_pixel_engine")
    def test_no_fake_frames_on_failure(self,run,disk):
        run.side_effect=ValueError("test error")
        with tempfile.TemporaryDirectory() as t:
            jobs=LiveJobs(t,t);s=jobs.start({"operation":"compile"})
            s=self.wait(jobs,s["id"])
            self.assertEqual(s["status"],"error");self.assertEqual(s["frames"],[])
            self.assertIsNone(s["result"])
if __name__=="__main__":unittest.main()
