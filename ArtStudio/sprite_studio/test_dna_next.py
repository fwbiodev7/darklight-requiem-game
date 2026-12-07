import json,tempfile,unittest
from pathlib import Path
from unittest.mock import patch
from PIL import Image,ImageDraw
from dna_reference_bank import extract_frame,DIRECTIONS
from darklight_visual_dna import DarklightVisualDNA
from jarvis_intelligent_gen import JarvisIntelligentGenerator

def sprite(path,index=0,bad=False):
    im=Image.new("RGBA",(512,512),"white")
    d=ImageDraw.Draw(im)
    d.rectangle((210,95,290,175),fill=(230,180,140,255))
    d.rectangle((195,175,305,370),fill=(28,44,32,255))
    d.rectangle((190,370,240,435),fill=(30,30,35,255))
    d.rectangle((260,370,310,435),fill=(30,30,35,255))
    d.rectangle((310,200+index*5,345,220+index*5),fill=(220,180,50,255))
    im.save(path)

class TestDNA(unittest.TestCase):
    def test_directional_extraction_without_mirroring(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t);im=Image.new("RGBA",(32,16))
            frames=[]
            for i,d in enumerate(DIRECTIONS):
                x,y=i%4*8,i//4*8
                im.putpixel((x+2,y+3),(i*30,30,40,255))
                frames.append({"direction":i,"pose":"Idle8","rect":{"x":x,"y":16-y-8,"width":8,"height":8}})
            im.save(p/"atlas.png");(p/"atlas.json").write_text(json.dumps({"frames":frames}))
            for i,d in enumerate(DIRECTIONS):
                path=extract_frame(p/"atlas.png",p/"atlas.json",d,"Idle8","stories",p/"out")
                with Image.open(path) as f:self.assertEqual(f.getpixel((2,3)),(i*30,30,40,255))
    def test_unknown_profile_and_no_direction_fallback(self):
        dna=DarklightVisualDNA()
        with self.assertRaises(ValueError):dna.get_profile("not_a_character")
        with patch("darklight_visual_dna.ARTSTUDIO_REFS",tempfile.gettempdir()):
            self.assertEqual(dna.find_canonical_refs("ultimate_loki","W"),[])
        self.assertTrue(dna.get_profile("ultimate_loki")["is_transformation"])
        self.assertFalse(dna.get_profile("fabius_deus_historias")["is_transformation"])
    def test_identity_retry_and_complete_sheet(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t);sprite(p/"loki_idle_e_976.png")
            calls=[]
            def gen(prompt,out,**kwargs):
                calls.append(kwargs);sprite(out,kwargs["seed"]//10%10);return {"ok":True,"elapsed_s":.1}
            count=[0]
            def audit(*args):
                count[0]+=1
                return {"ok":count[0]!=1,"rejected":count[0]==1,"identity_score":70}
            with patch("darklight_visual_dna.ARTSTUDIO_REFS",str(p)),patch.object(DarklightVisualDNA,"audit_identity_vs_canonical",side_effect=audit):
                report=JarvisIntelligentGenerator(str(p),gen).run("job","arcane",[ ] or None,[f"phase {i}" for i in range(8)],seed_base=100)
            self.assertTrue(report["ok"],report)
            self.assertEqual(len(calls),9)
            self.assertEqual(calls[0]["cfg_scale"],1.0)
            self.assertEqual(report["selective_regeneration"][0]["reason"],"IDENTITY_PROXY_REJECTED")
            with Image.open(report["final_sheet"]) as im:self.assertEqual(im.size,(1952,976))
            self.assertFalse(report["semantic_identity_verified"])
    def test_failed_frames_never_export(self):
        with tempfile.TemporaryDirectory() as t:
            p=Path(t);sprite(p/"loki_idle_e_976.png")
            def gen(prompt,out,**kwargs):sprite(out);return {"ok":True}
            with patch("darklight_visual_dna.ARTSTUDIO_REFS",str(p)),patch.object(DarklightVisualDNA,"audit_identity_vs_canonical",return_value={"ok":False,"rejected":True}):
                r=JarvisIntelligentGenerator(str(p),gen).run("job","",None,["phase"]*8,max_retries_per_frame=1)
            self.assertFalse(r["ok"]);self.assertIsNone(r["final_sheet"]);self.assertEqual(r["unresolved_frames"],list(range(8)))
if __name__=="__main__":unittest.main()
