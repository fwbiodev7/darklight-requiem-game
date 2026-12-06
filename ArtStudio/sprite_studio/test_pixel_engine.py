import json
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch
from PIL import Image,ImageDraw
from pixel_engine import compile_sheet,split_grid,prepare_classic,run_pixel_engine

def fixture(cell=32,cols=4,rows=2):
    im=Image.new("RGBA",(cols*cell,rows*cell))
    for i in range(cols*rows):
        x=i%cols*cell;y=i//cols*cell
        for j in range(18):
            im.putpixel((x+4+j%6,y+5+j//6+i%2),(j*13,i*29,255-j*11,255))
    return im

class TestPixelEngine(unittest.TestCase):
    def test_classic_shared_palette_and_geometry(self):
        with tempfile.TemporaryDirectory() as t:
            out=Path(t)/"out"
            m=compile_sheet(fixture(),out,cell=32,colors=16,padding=2,row_labels=["Idle","Walk"])
            self.assertEqual(m["grid"]["width"],134)
            self.assertEqual(m["grid"]["height"],66)
            self.assertEqual(m["rowOrder"],["Idle","Walk"])
            self.assertTrue(m["diagnostics"]["structuralPass"])
            self.assertFalse(m["diagnostics"]["artisticApproval"])
            self.assertLessEqual(len(m["sharedPalette"]),16)
            with Image.open(out/"sheet.png") as s:
                visible={p[:3] for p in s.getdata() if p[3]}
                self.assertLessEqual(len(visible),16)
                self.assertEqual(s.getpixel((32,10))[3],0)
            for i in range(8):
                self.assertTrue((out/f"F{i:03}.png").is_file())
            with Image.open(out/"preview.png") as apng:self.assertEqual(apng.n_frames,8)
            with Image.open(out/"row_01.gif") as gif:self.assertEqual(gif.n_frames,4)
            self.assertTrue((out/"palette.gpl").is_file())

    def test_import_grid_with_gutters(self):
        im=Image.new("RGBA",(22,13))
        # 2x1, cell 8x9, padding 2, margin 2
        cells=split_grid(im,2,1,2,2)
        self.assertEqual(cells[0].size,(8,9))
        with self.assertRaises(ValueError):split_grid(im,3,1,2,2)

    def test_darklight_no_color_or_geometry_change(self):
        with tempfile.TemporaryDirectory() as t:
            a=fixture(488)
            m=compile_sheet(a,Path(t)/"out",mode="darklight",cell=488,padding=4)
            self.assertEqual(m["grid"]["padding"],0)
            self.assertEqual(m["unity"]["ppu"],136)
            self.assertIsNone(m["sharedPalette"])
            self.assertEqual(m["rowPreviews"][0]["to"],7)
            self.assertEqual(len(m["rowPreviews"]),1)
            with Image.open(Path(t)/"out"/"sheet.png") as out:self.assertEqual(out.tobytes(),a.tobytes())
            with self.assertRaises(ValueError):compile_sheet(fixture(),Path(t)/"bad",mode="darklight",cell=488)

    def test_structural_errors_not_hidden(self):
        with tempfile.TemporaryDirectory() as t:
            im=fixture();im.paste((0,0,0,0),(0,0,32,32));im.putpixel((63,0),(255,255,0,255))
            m=compile_sheet(im,Path(t)/"out",cell=16)
            self.assertFalse(m["diagnostics"]["structuralPass"])
            self.assertEqual(m["status"],"needs_review")

    @patch("pixel_engine.shutil.disk_usage")
    @patch("pixel_engine.generate_local_flux_klein")
    def test_experimental_generation_contract(self,gen,disk):
        from types import SimpleNamespace
        disk.return_value=SimpleNamespace(free=20*1024**3)
        def fake(prompt,out_path,**kw):
            fixture(256).save(out_path)
            return {"ok":True,"provider":"mock_only","steps":kw["steps"],"seed":kw["seed"]}
        gen.side_effect=fake
        with tempfile.TemporaryDirectory() as t:
            r=run_pixel_engine(t,t,{"operation":"generate","description":"test warrior","cell":32,"rowLabels":["Idle","Walk"]})
            self.assertTrue(r["manifest"]["experimentalGeneration"])
            self.assertEqual(gen.call_args.kwargs["width"],1024)
            self.assertEqual(gen.call_args.kwargs["height"],512)
            with zipfile.ZipFile(Path(t)/r["zip"]) as z:
                self.assertIn("raw_generation.png",z.namelist())
                self.assertIn("manifest.json",z.namelist())

if __name__=="__main__":unittest.main()
