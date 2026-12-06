import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from PIL import Image,ImageDraw
from sprite_quality import (strip_white_border,whole_frame,prepare_reference,process_candidate,character_prompt,prepare_inputs)
from ruflo_bridge import plan,coordinate
from local_sd_runner import generate_local_flux_klein

class QualityTests(unittest.TestCase):
    def test_white_border_keeps_internal_white(self):
        im=Image.new("RGBA",(64,64),"white")
        ImageDraw.Draw(im).rectangle((20,10,43,53),fill=(10,20,30,255))
        im.putpixel((30,30),(255,255,255,255))
        out=strip_white_border(im)
        self.assertEqual(out.getpixel((0,0))[3],0)
        self.assertEqual(out.getpixel((30,30)),(255,255,255,255))
    def test_uniform_scale_and_foot_approximation(self):
        ref=Image.new("RGBA",(488,488))
        ImageDraw.Draw(ref).rectangle((200,130,280,419),fill=(1,2,3,255))
        raw=Image.new("RGBA",(512,512),"white")
        ImageDraw.Draw(raw).rectangle((100,60,299,459),fill=(12,40,60,255))
        out,meta=process_candidate(raw,ref)
        b=out.getchannel("A").getbbox()
        self.assertEqual(out.size,(488,488))
        self.assertEqual(b[3],420)
        self.assertEqual(b[3]-b[1],290)
        self.assertEqual(b[2]-b[0],145)
        self.assertFalse(meta["alignmentVerified"])
        self.assertEqual(prepare_reference(ref).size,(512,512))
    def test_reference_and_direction(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp);(root/"references").mkdir()
            im=Image.new("RGBA",(976,976));ImageDraw.Draw(im).rectangle((300,260,600,839),fill=(15,25,35,255));im.save(root/"references/loki_idle_e_976.png")
            base,refs,meta=prepare_inputs(root,root,"ultimate_loki","W",[])
            self.assertEqual(base.size,(976,976));self.assertEqual(len(refs),1)
            self.assertFalse(meta["directionReferenceMatched"])
            self.assertIn("left profile",character_prompt("ultimate_loki","Idle","W","",weapon="sword"))
            self.assertIn("right profile",character_prompt("ultimate_loki","Idle","E",""))
    def test_invalid_sheet(self):
        with self.assertRaises(ValueError):whole_frame(Image.new("RGBA",(600,300)))
    def test_ruflo_plan(self):
        p=plan("whole-project")
        self.assertEqual(p["gpuConcurrency"],1)
        self.assertEqual(len(p["roles"]),5)
        self.assertEqual(p["execution"],"plan_only")
    def test_ruflo_bridge_uses_actual_command_contract(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp);cli=root/"fake.js";cli.write_text("")
            with patch("ruflo_bridge.command",side_effect=lambda c,w,a:{"args":a,"returncode":0,"stdout":"fixture","stderr":""}) as run:
                r=coordinate(cli,root/"work")
                self.assertEqual(r["status"],"CLI_COORDINATION_COMPLETED")
                self.assertFalse(r["modelInferenceExecuted"])
                self.assertEqual(run.call_count,9)
    @patch("local_sd_runner.shutil.disk_usage")
    @patch("local_sd_runner.get_local_sd_status")
    @patch("local_sd_runner.subprocess.run")
    def test_base_profile(self,run,status,disk):
        from types import SimpleNamespace
        disk.return_value=SimpleNamespace(free=20*1024**3)
        status.return_value={"ready":True,"sd_cli":"fake"}
        def fake(cmd,**kwargs):
            Image.new("RGB",(512,512),"white").save(cmd[cmd.index("-o")+1])
            return SimpleNamespace(returncode=0,stdout="",stderr="")
        run.side_effect=fake
        with tempfile.TemporaryDirectory() as t:
            r=generate_local_flux_klein("test",str(Path(t)/"result.png"))
            self.assertTrue(r["ok"])
            cmd=run.call_args.args[0]
            self.assertEqual(cmd[cmd.index("--cfg-scale")+1],"4.0")
            self.assertEqual(cmd[cmd.index("--steps")+1],"28")
            self.assertEqual(r["steps"],28)
if __name__=="__main__":unittest.main()
