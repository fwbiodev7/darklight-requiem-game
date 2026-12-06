"""Independent asset production: local diffusion, procedural VFX/tiles, whole-frame export."""
import hashlib
import json
import math
import random
import re
import shutil
import threading
import uuid
import zipfile
from pathlib import Path
from PIL import Image, ImageDraw
from local_sd_runner import generate_local_flux_klein, get_local_sd_status
from knowledge_rules import retrieve_rules_for_task

LOCK = threading.Lock()
KINDS = {
    "character": "single complete full-body character sprite, coherent game perspective, solid white background",
    "enemy": "single complete full-body enemy sprite, readable silhouette, solid white background",
    "weapon": "single complete weapon sprite, entire blade and grip visible, solid white background",
    "icon": "single centered inventory icon, readable silhouette, solid white background",
    "prop": "single game environment object, readable silhouette, solid white background",
    "texture": "square seamless overhead game texture, tileable edge-to-edge pattern",
}
FX = ("arcane", "impact", "flame", "ring")

def contained(root, relative):
    root = Path(root).resolve()
    p = (root / str(relative)).resolve()
    if not p.is_relative_to(root):
        raise ValueError("Caminho fora do estúdio.")
    return p

def asset_path(root, relative):
    p = contained(root, relative)
    if not p.is_file() or p.suffix.lower() not in (".png", ".jpg", ".jpeg", ".webp"):
        raise ValueError("Referência de imagem inválida.")
    return p

def color(value):
    if not re.fullmatch(r"#[0-9a-fA-F]{6}", value):
        raise ValueError("Cor inválida.")
    return tuple(bytes.fromhex(value[1:]))

def make_fx(kind, size, seed, rgb):
    """Original procedural pixel art. Never a substitute for a character pose."""
    frames = []
    for i in range(8):
        im = Image.new("RGBA", (size, size))
        d = ImageDraw.Draw(im)
        rng = random.Random(seed)
        cx = cy = size // 2
        t = i / 7
        if kind == "arcane":
            for k in range(4):
                pts = []
                for j in range(24):
                    u = j / 23
                    x = int(size * (.12 + .76*u))
                    y = int(cy + math.sin(u*10 + k*1.6 + t*5)*size*.12*(1-u))
                    pts.append((x,y))
                alpha = int(255*(1-.7*t))
                d.line(pts, fill=(*rgb,alpha), width=3)
                d.line(pts, fill=(221,255,236,alpha), width=1)
                for j in (5,11,17):
                    x,y=pts[j]
                    d.line([(x,y),(x+5,y+rng.choice((-7,7))),(x+10,y+rng.choice((-10,10)))],fill=(*rgb,alpha))
        elif kind == "flame":
            for k in range(30):
                x = cx+rng.randint(-size//5,size//5)
                y = int(size*.78-rng.random()*size*.55)
                y += int(math.sin(i*.8+k)*3)
                w = max(1,int((y/size)*size*.05))
                d.rectangle((x,y,x+w,y+w*2),fill=(*rgb,220))
                if k%3==0: d.point((x+1,y+1),fill=(255,244,198,255))
        elif kind == "impact":
            for k in range(12):
                a = k*math.tau/12 + rng.uniform(-.15,.15)
                r = size*(.08+.34*t)
                p1=(int(cx+math.cos(a)*r*.35),int(cy+math.sin(a)*r*.35))
                p2=(int(cx+math.cos(a)*r),int(cy+math.sin(a)*r))
                d.line([p1,p2],fill=(*rgb,int(255*(1-t*.85))),width=2)
                d.point(p2,fill=(255,255,230,220))
        elif kind == "ring":
            r = max(2,int(size*(.08+.34*t)))
            d.ellipse((cx-r,cy-r,cx+r,cy+r),outline=(*rgb,int(255*(1-t*.85))),width=2)
        else:
            raise ValueError("Efeito desconhecido.")
        frames.append(im)
    return frames

def make_stone_tile(size, seed, rgb):
    """Periodic masonry texture; no downloaded art. Wrap coordinates on both axes."""
    im = Image.new("RGBA",(size,size),(*tuple(max(0,c-35) for c in rgb),255))
    px=im.load()
    rng=random.Random(seed)
    step=size//4
    shades={(x,y):rng.randint(-18,18) for x in range(4) for y in range(4)}
    for y in range(size):
        row=y//step
        for x in range(size):
            xx=(x+(step//2 if row%2 else 0))%size
            col=xx//step
            if xx%step<1 or y%step<1:
                v=-35
            else:
                v=shades[col,row]+(8 if y%step==1 else -8 if y%step==step-1 else 0)
            px[x,y]=(*tuple(max(0,min(255,c+v)) for c in rgb),255)
    return im

def pack_frames(frames, out, durations=None):
    """Pack only intact RGBA frames. Never stretch or reconstruct anatomy."""
    if len(frames)!=8 or len({im.size for im in frames})!=1:
        raise ValueError("São necessários oito quadros inteiros de tamanho idêntico.")
    w,h=frames[0].size
    if w*h>976*976:
        raise ValueError("Quadro excede o limite.")
    out=Path(out)
    out.mkdir(parents=True,exist_ok=True)
    times=durations or [100]*8
    if len(times)!=8 or any(not isinstance(t,int) or not 20<=t<=2000 for t in times):
        raise ValueError("Duração inválida.")
    sheet=Image.new("RGBA",(w*4,h*2))
    report=[]
    for i,frame in enumerate(frames):
        frame=frame.convert("RGBA")
        rect=[(i%4)*w,(i//4)*h,w,h]
        sheet.paste(frame,tuple(rect[:2]))
        frame.save(out/f"F{i}.png")
        report.append({"frame":i,"rect":rect,"durationMs":times[i],"alpha_bbox":frame.getchannel("A").getbbox(),"sha256":hashlib.sha256((out/f"F{i}.png").read_bytes()).hexdigest()})
    sheet.save(out/"sheet.png")
    frames[0].save(out/"preview.gif",save_all=True,append_images=frames[1:],duration=times,loop=0,disposal=2)
    manifest={"grid":[4,2],"cell":[w,h],"frames":report,"status":"candidate","autoIntegrateUnity":False,"visualReviewRequired":True}
    (out/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
    return manifest

def knowledge_plan(character,action,direction,root):
    """Use canonical rules and local skills, with source attribution and scoped workflows."""
    rules=retrieve_rules_for_task(character,action,direction)
    root=Path(root)
    skills=[]
    for name in ("pixel-art-sprite-sheet-master","darklight-pixel-perfect-qa","darklight-cinematic-camera","darklight-cutscene-engineering"):
        p=root.parent/"Tools"/"Skills"/name/"SKILL.md"
        if p.is_file():
            skills.append({"name":name,"path":str(p.relative_to(root.parent)),"sha256":hashlib.sha256(p.read_bytes()).hexdigest()})
    walk=["contact foot A","weight acceptance A","passing pose A","heel lift A","contact foot B","weight acceptance B","passing pose B","heel lift B"]
    attack=["ready stance","anticipation and weight shift","wind-up","pre-release pose","active strike or release","follow-through","recovery","ready stance recovery"]
    a=action.lower()
    phases=walk if "walk" in a or "caminh" in a else attack if any(x in a for x in ("attack","ataque","rajada","arcana","combo","strike")) else ["subtle breathing pose "+str(i+1) for i in range(8)]
    rules.update({"skills":skills,"phases":phases,"timingNote":"Candidate timing only. Gameplay events and hitbox from actual Unity consumer require separate verification.","learningSources":["https://learn-anything.xyz/","https://lospec.com/pixel-art-tutorials","https://gameprogrammingpatterns.com/","https://docs.unity.cn/6000.6/Documentation/Manual/texture-type-sprite.html"]})
    return rules

def run_asset(root, data_dir, body):
    """Local-only job; sequential calls; unique output directory; no Unity writes."""
    if not LOCK.acquire(blocking=False):
        raise ValueError("Outro trabalho local está em execução.")
    try:
        if shutil.disk_usage(data_dir).free < 8*1024**3:
            raise ValueError("Margem de armazenamento inferior a 8 GiB.")
        out=Path(data_dir)/"asset_lab"/uuid.uuid4().hex
        out.mkdir(parents=True)
        mode=body.get("mode","ai")
        kind=body.get("kind","prop")
        seed=int(body.get("seed",108))
        manifest={"mode":mode,"kind":kind,"seed":seed,"status":"candidate","autoIntegrateUnity":False,"visualReviewRequired":True}
        if mode=="fx":
            size=int(body.get("size",96))
            if size not in (32,64,96,128,256): raise ValueError("Tamanho inválido.")
            manifest.update(pack_frames(make_fx(kind,size,seed,color(body.get("color","#18C352"))),out))
            preview=out/"preview.gif"
        elif mode=="tile":
            size=int(body.get("size",64))
            if size not in (32,64,128,256): raise ValueError("Tamanho inválido.")
            preview=out/"tile.png"
            make_stone_tile(size,seed,color(body.get("color","#60676B"))).save(preview)
            manifest["cell"]=[size,size]
            tiled=Image.new("RGBA",(size*3,size*3))
            with Image.open(preview) as tile:
                for y in range(3):
                    for x in range(3): tiled.paste(tile,(x*size,y*size))
            tiled.save(out/"repeat_preview.png")
        elif mode=="sheet":
            refs=body.get("references") or []
            if len(refs)!=1: raise ValueError("Selecione exatamente uma spritesheet RGBA 4x2 já alinhada.")
            source=asset_path(root,refs[0])
            with Image.open(source) as im:
                if im.mode!="RGBA" or im.size not in ((1952,976),(3904,1952)):
                    raise ValueError("A folha deve ser RGBA, 4x2, com células de 488 ou 976 pixels. Folhas irregulares exigem revisão manual.")
                cell=im.width//4
                frames=[im.crop(((i%4)*cell,(i//4)*cell,(i%4+1)*cell,(i//4+1)*cell)) for i in range(8)]
            if any(f.getchannel("A").getbbox() is None for f in frames):
                raise ValueError("Há pelo menos um quadro vazio.")
            manifest.update(pack_frames(frames,out))
            manifest.update({"sourceSha256":hashlib.sha256(source.read_bytes()).hexdigest(),"unity":{"ppu":136 if cell==488 else 272,"pivot":[0.5,0.139344],"filterMode":"Point","mipmapCount":1,"compression":"None"},"alignmentVerified":False})
            preview=out/"preview.gif"
        elif mode=="ai":
            if kind not in KINDS: raise ValueError("Tipo inválido.")
            desc=str(body.get("description","")).strip()
            if not desc or len(desc)>4000: raise ValueError("Descreva o asset (até 4000 caracteres).")
            from sprite_quality import prepare_inputs, character_prompt, process_candidate, QUALITY, strip_white_border, prepare_reference, checked_image
            quality=body.get("quality","balanced")
            if quality not in QUALITY:raise ValueError("Modo de qualidade inválido.")
            references=body.get("references") or []
            if len(references)>3:raise ValueError("Use até três referências.")
            conditioning={}
            if kind=="character":
                character=str(body.get("character","ultimate_loki"))
                action=str(body.get("action","Idle"))
                direction=str(body.get("direction","E"))
                ref,refs,conditioning=prepare_inputs(root,out,character,direction,references)
                prompt=character_prompt(character,action,direction,desc,ref_count=len(refs))
            else:
                refs=[]
                for i,rel in enumerate(references):
                    p=out/f"ref_{i}.png"
                    prepare_reference(checked_image(root,rel)).save(p)
                    refs.append(str(p))
                prompt=f"Crisp intentional 2D pixel art, coherent clusters and light direction, {KINDS[kind]}. {desc}"
            raw=out/"raw.png"
            result=generate_local_flux_klein(prompt,str(raw),ref_images=refs,width=512,height=512,steps=QUALITY[quality],seed=seed,pixel_adapter=bool(body.get("pixel_adapter",False)))
            if not result.get("ok"):raise ValueError(result.get("error","Geração local falhou."))
            preview=raw
            manifest.update({"prompt":prompt,"conditioning":conditioning,"provider":result.get("provider"),"elapsed_s":result.get("elapsed_s"),"steps":result.get("steps"),"cfg_scale":result.get("cfg_scale"),"rawOnly":True,"pixelAdapterExperimental":bool(body.get("pixel_adapter",False))})
            if kind=="character":
                try:
                    with Image.open(raw) as im:candidate,cal=process_candidate(im,ref)
                    preview=out/"candidate.png";candidate.save(preview)
                    manifest.update({"calibration":cal,"rawOnly":False})
                except ValueError as exc:
                    manifest["warning"]="Imagem bruta preservada: "+str(exc)
            elif kind!="texture":
                with Image.open(raw) as im: candidate=strip_white_border(im)
                if candidate.getchannel("A").getextrema()[0]==0 and candidate.getchannel("A").getbbox():
                    preview=out/"candidate.png";candidate.save(preview);manifest["rawOnly"]=False

        else:
            raise ValueError("Modo desconhecido.")
        (out/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
        with zipfile.ZipFile(out/"package.zip","w",zipfile.ZIP_DEFLATED) as z:
            for p in sorted(out.iterdir()):
                if p.is_file() and p.name!="package.zip": z.write(p,p.name)
        return {"ok":True,"preview":preview.relative_to(root).as_posix(),"zip":(out/"package.zip").relative_to(root).as_posix(),"manifest":manifest}
    finally:
        LOCK.release()
