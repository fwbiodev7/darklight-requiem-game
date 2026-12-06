"""Prepare a PRIVATE, curated DARKLIGHT style/identity LoRA dataset. No training or downloads by default."""
import argparse
import hashlib
import json
import random
import shutil
import subprocess
from pathlib import Path
from PIL import Image

TRIGGERS={"style":"DRKLT_STYLE","fabius":"DRKLT_FABIUS","ultimate_loki":"DRKLT_LOKI","lucius":"DRKLT_LUCIUS"}
def hardware():
    try:
        p=subprocess.run(["nvidia-smi","--query-gpu=name,memory.total,memory.free","--format=csv,noheader,nounits"],capture_output=True,text=True,timeout=10,check=True)
        gpus=[{"name":a.strip(),"totalMiB":int(b),"freeMiB":int(c)} for a,b,c in (line.split(",") for line in p.stdout.splitlines())]
    except (OSError,ValueError,subprocess.SubprocessError):
        gpus=[]
    return gpus

def prepare(root, manifest, output, kind):
    root=Path(root).resolve(); output=Path(output).resolve()
    if output.exists(): raise ValueError("Use uma pasta de saída nova; nunca sobrescreva dataset.")
    if shutil.disk_usage(output.parent).free<8*1024**3+1024**3:
        raise ValueError("Margem de armazenamento insuficiente.")
    rows=json.loads(Path(manifest).read_text(encoding="utf-8"))
    items=[]; seen=set()
    for row in rows:
        if row.get("approved") is not True or row.get("rights_cleared") is not True or row.get("kind")!=kind: continue
        p=(root/row["path"]).resolve()
        if not p.is_relative_to(root) or not p.is_file(): raise ValueError("Fonte inválida.")
        caption=row.get("caption","").strip(); group=row.get("group","").strip()
        if not caption or not group: raise ValueError("Legenda e grupo de origem obrigatórios.")
        with Image.open(p) as im:
            im=im.convert("RGBA")
            if "rect" in row:
                x,y,w,h=map(int,row["rect"])
                if min(x,y)<0 or min(w,h)<=0 or x+w>im.width or y+h>im.height: raise ValueError("Retângulo fora da fonte.")
                im=im.crop((x,y,x+w,y+h))
            if im.width!=im.height or im.width not in (488,976):
                raise ValueError("Use quadros inteiros canônicos, 488 ou 976.")
            if not im.getchannel("A").getbbox(): raise ValueError("Quadro vazio.")
            digest=hashlib.sha256(im.tobytes()).hexdigest()
            if digest in seen: continue
            seen.add(digest)
            bg=Image.new("RGBA",im.size,(255,255,255,255)); bg.alpha_composite(im)
            items.append((group,caption,bg.convert("RGB"),digest,row))
    groups=sorted({i[0] for i in items})
    if len(items)<15 or len(groups)<3: raise ValueError("Mínimo inicial: 15 imagens únicas de 3 grupos aprovados.")
    random.Random(108).shuffle(groups); val=set(groups[:max(1,len(groups)//5)])
    output.mkdir()
    for split in ("train","validation"): (output/split).mkdir()
    log=[]
    for i,(group,caption,im,digest,row) in enumerate(items):
        split="validation" if group in val else "train"; stem=output/split/f"{i:04d}"
        im.save(stem.with_suffix(".png"))
        stem.with_suffix(".txt").write_text(TRIGGERS[kind]+". "+caption,encoding="utf-8")
        log.append({"split":split,"source":row["path"],"rect":row.get("rect"),"group":group,"pixelSha256":digest})
    (output/"dataset_manifest.json").write_text(json.dumps(log,indent=2,ensure_ascii=False),encoding="utf-8")
    # JSON is YAML-compatible. Starting profile, not a claim of VRAM compatibility.
    config={"job":"extension","config":{"name":"darklight_"+kind+"_pilot","process":[{"type":"sd_trainer","training_folder":str(output/"checkpoints"),"device":"cuda:0","network":{"type":"lora","linear":8,"linear_alpha":8},"save":{"dtype":"float16","save_every":50,"max_step_saves_to_keep":2},"datasets":[{"folder_path":str(output/"train"),"caption_ext":"txt","caption_dropout_rate":0.0,"cache_latents_to_disk":True,"resolution":[512]}],"train":{"batch_size":1,"steps":100,"gradient_checkpointing":True,"noise_scheduler":"flowmatch","timestep_type":"weighted","optimizer":"adamw8bit","lr":0.0001,"dtype":"bf16"},"model":{"name_or_path":"black-forest-labs/FLUX.2-klein-base-4B","arch":"flux2_klein_4b","quantize":True,"quantize_te":True,"qtype":"qfloat8","low_vram":True},"sample":{"sampler":"flowmatch","sample_every":50,"width":512,"height":512,"guidance_scale":4,"sample_steps":20,"prompts":[TRIGGERS[kind]+". A complete adult character holding a sword, facing right, plain background."]}}]}}
    (output/"pilot.yaml").write_text(json.dumps(config,indent=2),encoding="utf-8")
    return {"status":"DATASET_PREPARED_NOT_TRAINED","train":sum(x["split"]=="train" for x in log),"validation":sum(x["split"]=="validation" for x in log),"gpu":hardware(),"config":str(output/"pilot.yaml")}

if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("--root",required=True); p.add_argument("--manifest",required=True); p.add_argument("--output",required=True); p.add_argument("--kind",choices=TRIGGERS,default="style")
    a=p.parse_args(); print(json.dumps(prepare(a.root,a.manifest,a.output,a.kind),indent=2,ensure_ascii=False))
