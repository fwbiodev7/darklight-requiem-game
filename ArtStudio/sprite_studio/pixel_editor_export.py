"""Manual editor exports are review candidates, never changes to canonical assets."""
import base64,io,json,uuid,zipfile,shutil
from pathlib import Path
from PIL import Image
from production_artifacts import atomic_json
def export_editor(root,data,body):
    size=body.get("size")
    if type(size)!=int or not 8<=size<=976:raise ValueError("INVALID_CELL")
    entries=body.get("frames")
    if not isinstance(entries,list) or len(entries)!=8:raise ValueError("EXACTLY_EIGHT_FRAMES")
    if shutil.disk_usage(data).free<8*1024**3:raise ValueError("LOW_DISK_SPACE")
    images=[];durations=[]
    for e in entries:
        duration=e.get("duration")
        if type(duration)!=int or not 20<=duration<=2000:raise ValueError("INVALID_DURATION")
        s=e.get("png","")
        if not isinstance(s,str) or not s.startswith("data:image/png;base64,") or len(s)>9*1024**2:raise ValueError("INVALID_PNG")
        with Image.open(io.BytesIO(base64.b64decode(s.split(",",1)[1],validate=True))) as im:
            if im.format!="PNG" or im.size!=(size,size) or getattr(im,"n_frames",1)!=1:raise ValueError("INVALID_FRAME")
            images.append(im.convert("RGBA"))
        durations.append(duration)
    out=Path(data)/"editor_exports"/uuid.uuid4().hex;out.mkdir(parents=True)
    sheet=Image.new("RGBA",(size*4,size*2))
    records=[]
    for i,im in enumerate(images):
        x,y=i%4*size,i//4*size
        sheet.paste(im,(x,y));im.save(out/f"F{i}.png")
        records.append({"index":i,"file":f"F{i}.png","duration_ms":durations[i],"rect":[x,y,size,size],"empty":not bool(im.getchannel("A").getbbox())})
    sheet.save(out/"sheet.png")
    images[0].save(out/"preview.apng",format="PNG",save_all=True,append_images=images[1:],duration=durations,loop=0,disposal=1,blend=0)
    images[0].save(out/"preview.gif",save_all=True,append_images=images[1:],duration=durations,loop=0,disposal=2)
    atomic_json(out/"manifest.json",{"schema":1,"status":"manual_draft","human_approval_required":True,"runtime_verified":False,"tag":str(body.get("tag","Attack"))[:60],"cell":size,"columns":4,"rows":2,"frames":records})
    z=out/"edited.zip"
    with zipfile.ZipFile(z,"w",zipfile.ZIP_DEFLATED) as f:
        for p in out.iterdir():
            if p!=z:f.write(p,p.name)
    return {"ok":True,"zip":z.relative_to(root).as_posix(),"empty_frames":[r["index"] for r in records if r["empty"]]}
