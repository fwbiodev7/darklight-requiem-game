import unittest,tempfile,io,base64,zipfile,json
from unittest.mock import patch
from pathlib import Path
from PIL import Image,ImageDraw
from single_pose_guard import inspect_single_pose,phase_prompt
from pixel_editor_export import export_editor

class TestPixelEditorNext(unittest.TestCase):
    def test_phase_isolation(self):
        text="Create eight poses in a 4x2 spritesheet.\nPreserve brown hair.\nF0 — Guard.\nF1 — Raise sword.\nF2 — Slash.\nExport the sheet."
        common,phase=phase_prompt(text,1,"Wind-up")
        self.assertEqual(common,"Preserve brown hair.")
        self.assertIn("Raise sword",phase)
        self.assertNotIn("Slash",phase)
    def test_single_vs_grid(self):
        a=Image.new("RGBA",(512,512))
        d=ImageDraw.Draw(a);d.rectangle((180,80,290,430),fill="#183355")
        self.assertTrue(inspect_single_pose(a)["ok"])
        b=Image.new("RGBA",(512,512))
        d=ImageDraw.Draw(b)
        for y in (30,270):
            for x in (25,195,365):d.rectangle((x,y,x+76,y+174),fill="#183355")
        self.assertFalse(inspect_single_pose(b)["ok"])
    def test_export_pixels(self):
        with tempfile.TemporaryDirectory() as t:
            frames=[]
            for i in range(8):
                im=Image.new("RGBA",(16,16));im.putpixel((i,8),(10,20,30,255))
                b=io.BytesIO();im.save(b,format="PNG")
                frames.append({"duration":80+i*10,"png":"data:image/png;base64,"+base64.b64encode(b.getvalue()).decode()})
            with patch("pixel_editor_export.shutil.disk_usage",return_value=type("D",(),{"free":20*1024**3})()):
                r=export_editor(t,t,{"size":16,"tag":"Attack","frames":frames})
            with zipfile.ZipFile(Path(t)/r["zip"]) as z:
                with Image.open(io.BytesIO(z.read("sheet.png"))) as im:
                    self.assertEqual(im.size,(64,32));self.assertEqual(im.getpixel((16+1,8)),(10,20,30,255))
                m=json.loads(z.read("manifest.json"))
                self.assertEqual(m["status"],"manual_draft")
                self.assertEqual(m["frames"][7]["duration_ms"],150)
                self.assertIn("preview.apng",z.namelist())
if __name__=="__main__":unittest.main()
