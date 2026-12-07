"""Portable, versioned candidate packages. No Unity project writes."""
import hashlib,json,os,zipfile
from pathlib import Path
from PIL import Image

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()

def atomic_json(path,data):
    p=Path(path);tmp=p.with_suffix(".tmp")
    tmp.write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding="utf-8")
    os.replace(tmp,p)

def package_clip(folder,report,character,action,direction):
    folder=Path(folder)
    if not report.get("ok") or report.get("unresolved_frames"):raise ValueError("INCOMPLETE_CLIP")
    files=[folder/f"frame_F{i}.png" for i in range(8)]
    sheet=folder/"jarvis_intelligent_4x2.png"
    with Image.open(sheet) as im:
        if im.size!=(1952,976) or im.mode!="RGBA":raise ValueError("INVALID_SHEET")
        atlas=im.copy()
    frames={}
    records=[]
    for i,p in enumerate(files):
        x,y=i%4*488,i//4*488
        with Image.open(p) as im:
            if im.size!=(488,488) or im.mode!="RGBA" or not im.getchannel("A").getbbox():raise ValueError("INVALID_FRAME")
            if im.tobytes()!=atlas.crop((x,y,x+488,y+488)).tobytes():raise ValueError("SHEET_FRAME_MISMATCH")
        frames[p.name]={"frame":{"x":x,"y":y,"w":488,"h":488},"rotated":False,"trimmed":False,
            "spriteSourceSize":{"x":0,"y":0,"w":488,"h":488},"sourceSize":{"w":488,"h":488},"duration":100}
        records.append({"index":i,"file":p.name,"sha256":sha(p),"rect_top_left":[x,y,488,488],
            "rect_unity_bottom_left":[x,976-y-488,488,488],"pivot":[0.5,0.139344],"preview_duration_ms":100})
    meta={"app":"DARKLIGHT FORGE","version":"1","image":sheet.name,"format":"RGBA8888","size":{"w":1952,"h":976},"scale":"1",
          "frameTags":[{"name":action,"from":0,"to":7,"direction":"forward"}]}
    atomic_json(folder/"spritesheet.json",{"frames":frames,"meta":meta})
    manifest={"schema_version":1,"status":"candidate_review_required","character":character,"action":action,"direction":direction,
        "reference_sha256":report.get("reference_sha256"),"model_variant":report.get("model_variant"),
        "sheet":sheet.name,"sheet_sha256":sha(sheet),"frames":records,
        "unity":{"ppu":136,"filter":"Point","mipmaps":False,"compression":"None","pivot":[.5,.139344]},
        "timing_status":"preview_only","runtime_events_verified":False,"alignment_verified":False,"human_approval_required":True}
    atomic_json(folder/"manifest.json",manifest)
    # APNG preserves full RGBA, unlike indexed GIF.
    images=[]
    for p in files:
        with Image.open(p) as im:images.append(im.copy())
    images[0].save(folder/"preview.apng",format="PNG",save_all=True,append_images=images[1:],duration=100,loop=0,disposal=1,blend=0)
    bundle=folder/"candidate.zip"
    with zipfile.ZipFile(bundle,"w",compression=zipfile.ZIP_DEFLATED) as z:
        for p in [sheet,*files,folder/"spritesheet.json",folder/"manifest.json",folder/"preview.apng",folder/"preview.gif"]:
            z.write(p,p.name)
    return {"package":str(bundle),"manifest":str(folder/"manifest.json"),"apng":str(folder/"preview.apng")}
