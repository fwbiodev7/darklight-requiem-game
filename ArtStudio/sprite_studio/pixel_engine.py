"""Pixel Engine: strict grid compiler + experimental local sheet generation.
No AI result is automatically approved. Classic mode limits visible RGB across the whole clip.
"""
import json
import hashlib
import math
import shutil
import uuid
import zipfile
from pathlib import Path
from collections import Counter
from PIL import Image, ImageOps
import numpy as np
from sprite_quality import strip_white_border, checked_image, prepare_reference, QUALITY, DIRECTIONS
from local_sd_runner import generate_local_flux_klein, get_local_sd_status

CLASSIC_CELLS=(16,24,32,48,64,96,128,256)
MAX_PIXELS=16_000_000

def integer(value,name,lo,hi):
    if isinstance(value,bool) or not isinstance(value,int) or not lo<=value<=hi:
        raise ValueError(f"{name}: inteiro entre {lo} e {hi}.")
    return value

def split_grid(image,cols,rows,padding=0,margin=0):
    cols=integer(cols,"Colunas",1,16);rows=integer(rows,"Linhas",1,16)
    padding=integer(padding,"Espaçamento",0,64);margin=integer(margin,"Margem",0,64)
    if cols*rows>64:raise ValueError("Máximo de 64 quadros por folha.")
    w=image.width-2*margin-(cols-1)*padding;h=image.height-2*margin-(rows-1)*padding
    if w<=0 or h<=0 or w%cols or h%rows:raise ValueError("Grade não divide a imagem exatamente. Confira colunas, linhas, margem e espaçamento.")
    cw,ch=w//cols,h//rows
    return [image.crop((margin+x*(cw+padding),margin+y*(ch+padding),margin+x*(cw+padding)+cw,margin+y*(ch+padding)+ch)).convert("RGBA") for y in range(rows) for x in range(cols)]

def downsample_grid(frame,size,alpha_threshold):
    """Integer block reconstruction: vote among visible source colors, preserve thin clusters.
    Noninteger transforms use nearest sampling. This is not automatic grid detection.
    """
    w,h=frame.size;tw,th=size
    if w<=tw or h<=th or w%tw or h%th:
        return frame.resize(size,Image.Resampling.NEAREST)
    bx=w//tw;by=h//th
    a=np.asarray(frame).reshape(th,by,tw,bx,4).transpose(0,2,1,3,4).reshape(th,tw,bx*by,4)
    result=np.zeros((th,tw,4),dtype=np.uint8)
    visible=a[:,:,:,3]>=alpha_threshold
    active=np.argwhere(visible.sum(axis=2)>=max(1,math.ceil(bx*by/8)))
    for y,x in active:
        colors=a[y,x,visible[y,x],:3]
        u,n=np.unique(colors,axis=0,return_counts=True)
        result[y,x,:3]=u[np.argmax(n)]
        result[y,x,3]=255
    return Image.fromarray(result,"RGBA")

def prepare_classic(frames,cell,colors=16,alpha_threshold=128):
    if cell not in CLASSIC_CELLS:raise ValueError("Célula clássica inválida.")
    colors=integer(colors,"Cores",2,16);alpha_threshold=integer(alpha_threshold,"Alpha",1,255)
    sizes={f.size for f in frames}
    if len(sizes)!=1:raise ValueError("Quadros de tamanhos diferentes.")
    w,h=frames[0].size
    # Same transform for ALL frames, with no crop-by-content and no stretching.
    scale=min(cell/w,cell/h)
    size=(max(1,round(w*scale)),max(1,round(h*scale)))
    clean=[]
    for f in frames:
        f=downsample_grid(f,size,alpha_threshold)
        im=Image.new("RGBA",(cell,cell))
        im.paste(f,((cell-size[0])//2,(cell-size[1])//2))
        a=np.asarray(im).copy()
        a[a[:,:,3]<alpha_threshold]=0
        a[:,:,3]=np.where(a[:,:,3]>=alpha_threshold,255,0)
        clean.append(a)
    opaque=[a[:,:,:3][a[:,:,3]>0] for a in clean]
    all_rgb=np.concatenate(opaque,axis=0)
    if len(all_rgb)==0:raise ValueError("Todos os quadros estão vazios.")
    # Quantize only visible pixels; transparency never consumes a color slot.
    unique,counts=np.unique(all_rgb,axis=0,return_counts=True)
    if len(unique)<=colors:
        order=sorted(range(len(unique)),key=lambda i:(-int(counts[i]),tuple(unique[i])))
        palette=unique[order]
    else:
        sample=all_rgb
        if len(sample)>262144:sample=sample[np.linspace(0,len(sample)-1,262144,dtype=int)]
        pal_image=Image.fromarray(sample.reshape(1,-1,3),"RGB").quantize(colors=colors,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
        p=pal_image.getpalette()
        palette=np.array([p[i*3:i*3+3] for n,i in sorted(pal_image.getcolors(),key=lambda v:(-v[0],v[1]))],dtype=np.uint8)
    # Weighted RGB nearest, deterministic tie break. No per-frame palette flicker/dithering.
    out=[]
    for a in clean:
        mask=a[:,:,3]>0
        rgb=a[:,:,:3][mask].astype(np.int32)
        if len(rgb):
            dist=((rgb[:,None,:]-palette.astype(np.int32)[None,:,:])**2*np.array([2,4,1])).sum(axis=2)
            a[:,:,:3][mask]=palette[np.argmin(dist,axis=1)]
        out.append(Image.fromarray(a,"RGBA"))
    return out,[list(map(int,c)) for c in palette]

def metrics(frames):
    out=[];warnings=[];hashes=[]
    for i,f in enumerate(frames):
        a=np.asarray(f);mask=a[:,:,3]>0;b=f.getchannel("A").getbbox()
        h=hashlib.sha256(f.tobytes()).hexdigest();hashes.append(h)
        border=bool(mask[0,:].any() or mask[-1,:].any() or mask[:,0].any() or mask[:,-1].any())
        row={"frame":i,"bbox":list(b) if b else None,"opaquePixels":int(mask.sum()),"partialAlphaPixels":int(((a[:,:,3]>0)&(a[:,:,3]<255)).sum()),"touchesEdge":border,"sha256":h}
        out.append(row)
        if not b:warnings.append(f"F{i}: vazio.")
        if border:warnings.append(f"F{i}: toca a borda; verificar corte ou cruzamento de células.")
    if len(set(hashes))<len(hashes):warnings.append("Quadros repetidos: verificar se pausas são intencionais.")
    transitions=[]
    if len(frames)>1:
        for i,f in enumerate(frames):
            a=np.asarray(f);b=np.asarray(frames[(i+1)%len(frames)])
            union=(a[:,:,3]>0)|(b[:,:,3]>0)
            changed=(a!=b).any(axis=2)&union
            transitions.append(round(float(changed.sum()/max(1,union.sum())),4))
    bottoms=[r["bbox"][3] for r in out if r["bbox"]]
    return {"frames":out,"warnings":warnings,"loopChanges":transitions,"visibleBottomRange":max(bottoms)-min(bottoms) if bottoms else None,"duplicateFrames":len(hashes)-len(set(hashes)),"structuralPass":all(r["bbox"] and not r["touchesEdge"] for r in out),"artisticApproval":False}

def compile_sheet(source,out,mode="classic",cols=4,rows=2,cell=64,colors=16,padding=2,source_padding=0,source_margin=0,duration=100,row_labels=None,remove_white=False,experimental=False):
    if mode not in ("classic","darklight"):raise ValueError("Perfil inválido.")
    duration=integer(duration,"Duração",20,2000)
    padding=integer(padding,"Padding",0,16)
    if source.width*source.height>MAX_PIXELS:raise ValueError("Imagem excede limite.")
    frames=split_grid(source,cols,rows,source_padding,source_margin)
    # Only explicit background removal. Do it before resampling, preserve interior whites.
    if remove_white:frames=[strip_white_border(f) for f in frames]
    raw_metrics=metrics(frames)
    if mode=="classic":
        frames,palette=prepare_classic(frames,cell,colors)
    else:
        if (cols,rows)!=(4,2) or cell not in (488,976):raise ValueError("DARKLIGHT exige grade 4x2 e célula 488 ou 976.")
        if any(f.size!=(cell,cell) for f in frames):
            raise ValueError("DARKLIGHT exige células de origem exatas. Não ampliar geração pequena fingindo detalhe canônico.")
        padding=0;palette=None
    if cell*cell*len(frames)>MAX_PIXELS:raise ValueError("Folha excede limite.")
    report=metrics(frames)
    # Structural defects from source cannot be hidden by resizing/padding.
    report["structuralPass"]=report["structuralPass"] and raw_metrics["structuralPass"]
    out=Path(out);out.mkdir(parents=True,exist_ok=False)
    width=cols*cell+(cols-1)*padding;height=rows*cell+(rows-1)*padding
    sheet=Image.new("RGBA",(width,height))
    labels=row_labels or (["Animação"]*rows if mode=="darklight" else [f"Linha {i+1}" for i in range(rows)])
    if len(labels)!=rows or any(not isinstance(x,str) or len(x)>100 for x in labels):raise ValueError("Informe um nome por linha.")
    if mode=="darklight" and len(set(labels))!=1:raise ValueError("DARKLIGHT: as duas linhas pertencem à mesma animação de oito quadros.")
    entries=[]
    for i,f in enumerate(frames):
        x=i%cols*(cell+padding);y=i//cols*(cell+padding)
        sheet.paste(f,(x,y))
        f.save(out/f"F{i:03}.png")
        entries.append({"filename":f"F{i:03}.png","frame":{"x":x,"y":y,"w":cell,"h":cell},"duration":duration,"animation":labels[i//cols],"sourceSize":{"w":cell,"h":cell},"rotated":False,"trimmed":False})
    sheet.save(out/"sheet.png")
    # APNG is lossless RGBA; GIF is only preview (can quantize/lose partial alpha).
    frames[0].save(out/"preview.png",save_all=True,append_images=frames[1:],duration=duration,loop=0,disposal=1,blend=0)
    frames[0].save(out/"preview.gif",save_all=True,append_images=frames[1:],duration=duration,loop=0,disposal=2)
    clips=[]
    groups=[(labels[0],0,len(frames))] if mode=="darklight" else [(label,row*cols,(row+1)*cols) for row,label in enumerate(labels)]
    for row,(label,start,end) in enumerate(groups):
        sequence=frames[start:end]
        name=f"row_{row+1:02}.gif"
        sequence[0].save(out/name,save_all=True,append_images=sequence[1:],duration=duration,loop=0,disposal=2)
        clips.append({"name":label,"preview":name,"from":start,"to":end-1,"durationMs":len(sequence)*duration})
    if palette is not None:
        (out/"palette.gpl").write_text("GIMP Palette\nName: DARKLIGHT Classic\nColumns: 8\n#\n"+"\n".join(f"{r} {g} {b} Color {i}" for i,(r,g,b) in enumerate(palette))+"\n",encoding="utf-8")
    manifest={"profile":mode,"status":"candidate" if report["structuralPass"] else "needs_review","experimentalGeneration":experimental,"grid":{"columns":cols,"rows":rows,"cellWidth":cell,"cellHeight":cell,"padding":padding,"width":width,"height":height},"frames":entries,"rowOrder":labels,"rowPreviews":clips,"sharedPalette":palette,"maxVisibleColors":colors if mode=="classic" else None,"sourceDiagnostics":raw_metrics,"diagnostics":report,"autoIntegrateUnity":False,"reviewRequired":True,"timingSource":"preview_default","unity":{"ppu":136 if cell==488 else 272,"pivot":[.5,.139344],"filterMode":"Point","mipmapCount":1,"compression":"None"} if mode=="darklight" else None}
    (out/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
    (out/"README.txt").write_text(f"Perfil: {mode}\nCélula: {cell}x{cell}\nGrade: {cols}x{rows}\nPadding: {padding}\nOrdem: "+", ".join(labels)+"\nCandidato: revisão artística obrigatória; sem integração automática.\n",encoding="utf-8")
    return manifest

def run_pixel_engine(root,data_dir,body,preview_path=None):
    root=Path(root).resolve();data_dir=Path(data_dir).resolve()
    if shutil.disk_usage(data_dir).free<8*1024**3:raise ValueError("Margem mínima de 8 GiB.")
    work=data_dir/"pixel_engine"/uuid.uuid4().hex;work.mkdir(parents=True)
    mode=body.get("profile","classic");operation=body.get("operation","compile")
    cols=integer(body.get("columns",4),"Colunas",1,16);rows=integer(body.get("rows",2),"Linhas",1,16)
    labels=body.get("rowLabels") or (["Animação"]*rows if mode=="darklight" else [f"Linha {i+1}" for i in range(rows)])
    if len(labels)!=rows or any(not isinstance(x,str) or len(x)>100 for x in labels):raise ValueError("Uma ação por linha.")
    remove_white=bool(body.get("removeWhite",False))
    if operation=="generate":
        if mode!="classic" or (cols,rows)!=(4,2):raise ValueError("Geração em uma chamada é experimental, disponível em Classic 4x2. Use produção por quadro para DARKLIGHT.")
        desc=str(body.get("description","")).strip()
        if not desc or len(desc)>3000:raise ValueError("Descreva o personagem ou objeto.")
        direction=body.get("direction","E")
        if direction not in DIRECTIONS:raise ValueError("Direção inválida.")
        quality=body.get("quality","balanced")
        if quality not in QUALITY:raise ValueError("Qualidade inválida.")
        refs=[]
        for i,rel in enumerate((body.get("references") or [])[:2]):
            p=work/f"reference_{i}.png";prepare_reference(checked_image(root,rel)).save(p);refs.append(str(p))
        prompt=("Create one 2D pixel-art game animation sprite sheet, exactly four columns and two rows, eight separate complete sprites in equal square cells, row-major temporal order. "
                "Each sprite is centered with clear empty margins, identical character design, consistent scale and anchor, crisp pixel clusters, limited shared palette of sixteen colors, flat pure white background. "
                f"Facing: {DIRECTIONS[direction]}. Top row: {labels[0]}. Bottom row: {labels[1]}. "
                "Each cell contains exactly one complete figure. "+desc)
        raw=work/"raw.png"
        result=generate_local_flux_klein(prompt,str(raw),ref_images=refs,width=1024,height=512,steps=QUALITY[quality],seed=int(body.get("seed",404)),pixel_adapter=bool(body.get("pixelAdapter",False)),preview_path=preview_path)
        if not result.get("ok"):raise ValueError(result.get("error","Falha de inferência local."))
        with Image.open(raw) as im:source=im.convert("RGBA")
        remove_white=True
    elif operation=="compile":
        source=checked_image(root,body["source"])
    else:raise ValueError("Operação inválida.")
    out=work/"compiled"
    manifest=compile_sheet(source,out,mode,cols,rows,body.get("cell",64),body.get("colors",16),body.get("padding",2),body.get("sourcePadding",0),body.get("sourceMargin",0),body.get("duration",100),labels,remove_white,operation=="generate")
    if operation=="generate":
        manifest["inference"]={k:result.get(k) for k in ("provider","steps","cfg_scale","seed","elapsed_s")}
        manifest["prompt"]=prompt
        (out/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
    package=work/"package.zip"
    with zipfile.ZipFile(package,"w",zipfile.ZIP_DEFLATED) as z:
        for p in sorted(out.iterdir()):z.write(p,p.name)
        if (work/"raw.png").is_file():z.write(work/"raw.png","raw_generation.png")
    return {"ok":True,"manifest":manifest,"sheet":(out/"sheet.png").relative_to(root).as_posix(),"preview":(out/"preview.gif").relative_to(root).as_posix(),"apng":(out/"preview.png").relative_to(root).as_posix(),"zip":package.relative_to(root).as_posix(),"raw":(work/"raw.png").relative_to(root).as_posix() if (work/"raw.png").is_file() else None,"rowPreviews":[{**clip,"url":(out/clip["preview"]).relative_to(root).as_posix()} for clip in manifest["rowPreviews"]]}
