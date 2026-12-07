"""Read-only canonical frame extraction from actual Unity metadata. Never mirror or guess."""
import os,json,hashlib
from pathlib import Path
from PIL import Image
DIRECTIONS=("S","SW","W","NW","N","NE","E","SE")
HERE=Path(__file__).resolve().parent
def resources_root():
    return Path(os.environ.get("DARKLIGHT_RESOURCES_ROOT",r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\darklight-requiem-main\Assets\Darklight\Resources\Darklight"))

def extract_frame(image_path,metadata_path,direction,pose,layout,output_dir):
    if direction not in DIRECTIONS: raise ValueError("Invalid direction")
    image_path,metadata_path=Path(image_path),Path(metadata_path)
    if not image_path.is_file() or not metadata_path.is_file(): return None
    data=json.loads(metadata_path.read_text(encoding="utf-8-sig"))
    sha=hashlib.sha256(image_path.read_bytes()).hexdigest()
    if data.get("imageSha256") and data["imageSha256"].lower()!=sha: raise ValueError("Canonical image hash mismatch")
    hits=[]
    for f in data["frames"]:
        if layout=="stories":
            if f.get("pose")==pose and f.get("direction")==DIRECTIONS.index(direction):hits.append(f)
        elif f.get("action")==pose and f.get("direction")==direction and f.get("index",0)==0:hits.append(f)
    if len(hits)!=1:return None
    frame=hits[0]; rect=frame["rect"]
    with Image.open(image_path) as source:
        if layout=="stories":
            x,y,w,h=(rect[k] for k in ("x","y","width","height"))
            y=source.height-y-h # Unity bottom-left rect
        else:
            x,y,w,h=rect # Lucius metadata uses top-left atlas coordinates
        if not (w>0 and h>0 and x>=0 and y>=0 and x+w<=source.width and y+h<=source.height):
            raise ValueError("Canonical frame rect outside atlas")
        cropped=source.crop((x,y,x+w,y+h)).convert("RGBA")
    if not cropped.getchannel("A").getbbox():raise ValueError("Empty canonical reference")
    fingerprint=hashlib.sha256((sha+str((x,y,w,h))+direction+pose).encode()).hexdigest()[:16]
    out=Path(output_dir);out.mkdir(parents=True,exist_ok=True)
    p=out/f"{layout}_{pose}_{direction}_{fingerprint}.png"
    if not p.exists():cropped.save(p)
    p.with_suffix(".json").write_text(json.dumps({"source":str(image_path),"source_sha256":sha,"metadata":str(metadata_path),"direction":direction,"pose":pose,"rect_top_left":[x,y,w,h],"pivot":frame.get("pivot"),"ppu":data.get("ppu",data.get("pixelsPerUnit"))},indent=2),encoding="utf-8")
    return str(p)

def lookup(character,direction,action="Idle"):
    r=resources_root();out=HERE/"data"/"visual_dna_frames"
    if character=="fabius_normal":
        base=r/"FabiusStories"/"FabiusStories"
        poses=["Idle8"]
        if "walk" in action.lower():poses+=["Walk8","WalkB8","WalkPass8"]
        elif any(x in action.lower() for x in ("attack","katana","cut")):poses+=["CutWindup8","Cut8","CutRecover8"]
        return [p for pose in poses if (p:=extract_frame(base.with_suffix(".png"),base.with_suffix(".json"),direction,pose,"stories",out))]
    if character=="lucius_normal":
        base=r/"LuciusNormal20261109"/"LuciusNormalIdle8V1"
        p=extract_frame(base.with_suffix(".png"),base.with_suffix(".json"),direction,"Idle","lucius",out)
        return [p] if p else []
    return []
