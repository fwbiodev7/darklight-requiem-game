"""JARVIS: deterministic whole-pixel diagnostics. No semantic claims or network calls."""
import hashlib
import math
import statistics
from collections import Counter
from pathlib import Path
from PIL import Image
from autonomous_tools import asset_path

MAX_PIXELS = 8_000_000

def load_rgba(path):
    with Image.open(path) as im:
        if im.width*im.height>MAX_PIXELS: raise ValueError("Imagem grande demais para auditoria.")
        return im.convert("RGBA")

def pixels(im):
    # Ignore hidden RGB beneath zero alpha; alpha is still meaningful.
    return [(r,g,b,a) if a else (0,0,0,0) for r,g,b,a in im.getdata()]

def inspect_frame(im):
    w,h=im.size
    data=pixels(im)
    visible=[p for p in data if p[3]]
    n=len(visible)
    colors=Counter(p[:3] for p in visible)
    bbox=im.getchannel("A").getbbox()
    partial=sum(0<p[3]<255 for p in data)
    bright=sum(max(p[:3])>=245 and min(p[:3])>=230 for p in visible)
    green=sum(g>r*1.25 and g>b*1.1 and g>80 for r,g,b,a in visible)
    mass=sum(p[3] for p in data)
    cx=sum((i%w)*p[3] for i,p in enumerate(data))/mass if mass else None
    cy=sum((i//w)*p[3] for i,p in enumerate(data))/mass if mass else None
    isolated=0
    for i,p in enumerate(data):
        if not p[3]: continue
        x,y=i%w,i//w
        if not any(data[yy*w+xx][3] for yy in range(max(0,y-1),min(h,y+2)) for xx in range(max(0,x-1),min(w,x+2)) if (xx,yy)!=(x,y)):
            isolated+=1
    warnings=[]
    if not n: warnings.append("Quadro vazio.")
    if bbox and (bbox[0]==0 or bbox[1]==0 or bbox[2]==w or bbox[3]==h): warnings.append("Silhueta toca a borda: verificar recorte.")
    if partial: warnings.append("Alpha parcial presente: verificar se intencional (VFX/antialias).")
    if isolated: warnings.append("Pixels isolados: podem ser partículas ou resíduos.")
    return {"size":[w,h],"visiblePixels":n,"transparentPixels":w*h-n,"partialAlphaPixels":partial,"uniqueColors":len(colors),"palette":[{"rgb":list(c),"count":v} for c,v in colors.most_common(24)],"bbox":list(bbox) if bbox else None,"alphaCentroid":[round(cx,2),round(cy,2)] if mass else None,"bottomVisibleY":bbox[3]-1 if bbox else None,"brightFraction":round(bright/max(1,n),4),"greenFraction":round(green/max(1,n),4),"isolatedPixels":isolated,"alphaMass":mass,"sha256":hashlib.sha256(bytes(im.tobytes())).hexdigest(),"warnings":warnings}

def difference(a,b,heatmap=False):
    if a.size!=b.size: raise ValueError("Comparação requer células de tamanho idêntico; sem redimensionamento.")
    aa,bb=pixels(a),pixels(b)
    union=sum(x[3]>0 or y[3]>0 for x,y in zip(aa,bb))
    overlap=sum(x[3]>0 and y[3]>0 for x,y in zip(aa,bb))
    diff=sum(x!=y for x,y in zip(aa,bb))
    common=sum(x!=y and x[3]>0 and y[3]>0 for x,y in zip(aa,bb))
    out={"changedPixels":diff,"changedFractionOfUnion":round(diff/max(1,union),4),"silhouetteIoU":round(overlap/max(1,union),4),"overlapColorOrAlphaChanges":common}
    if heatmap:
        hm=Image.new("RGBA",a.size)
        hm.putdata([(0,0,0,0) if x==y else (255,72,94,255) if x[3] and not y[3] else (70,225,170,255) if y[3] and not x[3] else (255,190,56,255) for x,y in zip(aa,bb)])
        out["heatmap"]=hm
    return out

def analyze(path,mode="sprite",reference=None,cell=None,durations=None,anchors=None,output_dir=None):
    im=load_rgba(path)
    if mode not in ("sprite","sheet","vfx"): raise ValueError("Modo inválido.")
    if mode in ("sheet","vfx"):
        if not cell: cell=im.width//4
        cell=int(cell)
        if not 1<=cell<=976 or im.size!=(cell*4,cell*2): raise ValueError("Folha esperada: 4x2 com células quadradas.")
        frames=[im.crop((i%4*cell,i//4*cell,(i%4+1)*cell,(i//4+1)*cell)) for i in range(8)]
    else: frames=[im]
    info=[inspect_frame(f) for f in frames]
    ref=load_rgba(reference) if reference else None
    warnings=[]
    if ref and ref.size!=frames[0].size: raise ValueError("Referência deve ser um único quadro com a mesma célula.")
    if durations is not None and (len(durations)!=len(frames) or any(not isinstance(t,int) or not 20<=t<=5000 for t in durations)): raise ValueError("Durações inválidas.")
    times=durations if durations is not None else [100]*len(frames)
    transitions=[difference(frames[i],frames[(i+1)%len(frames)]) for i in range(len(frames))] if len(frames)>1 else []
    hashes=[x["sha256"] for x in info]
    if len(set(hashes))<len(hashes): warnings.append("Quadros idênticos detectados; podem ser holds intencionais.")
    bottoms=[f["bottomVisibleY"] for f in info if f["bottomVisibleY"] is not None]
    if mode=="sheet" and bottoms and max(bottoms)-min(bottoms)>2: warnings.append("Variação da borda inferior; conferir pés, arma/capa e fase aérea manualmente.")
    if mode=="sheet" and cell not in (488,976): warnings.append("Célula fora do padrão canônico de personagem.")
    if any(not f["visiblePixels"] for f in info) and mode!="vfx": warnings.append("Há quadro vazio.")
    if mode=="vfx" and info[-1]["alphaMass"]>info[0]["alphaMass"] and len(info)>1: warnings.append("Energia final superior à inicial; conferir se o efeito deve dissipar ou acumular.")
    anchor_checks=[]
    if anchors is not None:
        if len(anchors)!=len(frames): raise ValueError("Uma âncora por quadro.")
        for i,xy in enumerate(anchors):
            if not isinstance(xy,list) or len(xy)!=2 or any(not isinstance(v,int) for v in xy): raise ValueError("Âncora inválida.")
            x,y=xy
            inside=0<=x<frames[i].width and 0<=y<frames[i].height
            anchor_checks.append({"frame":i,"xy":xy,"insideCell":inside,"alphaAtAnchor":frames[i].getpixel((x,y))[3] if inside else None})
    comparisons=[]
    if ref:
        for i,f in enumerate(frames):
            d=difference(ref,f,heatmap=output_dir is not None)
            if output_dir is not None:
                hm=d.pop("heatmap")
                hm.save(Path(output_dir)/f"diff_F{i}.png")
                d["heatmapFile"]=f"diff_F{i}.png"
            comparisons.append(d)
    return {"mode":mode,"status":"diagnostic_only","frames":info,"transitionsIncludingLoop":transitions,"referenceComparisons":comparisons,"duplicateFrames":len(hashes)-len(set(hashes)),"visibleBottomRangePx":max(bottoms)-min(bottoms) if bottoms else None,"cycleMs":sum(times),"durationsMs":times,"timingSource":"provided" if durations else "preview_default_not_gameplay","anchorChecks":anchor_checks,"warnings":warnings,"manualReview":["Rosto, mãos, direção e anatomia","Alternância real dos pés e contato com o solo","Movimento secundário da capa e cabelos","Coerência do estilo e da arma","Timing, hitbox e âncora confirmados no consumidor Unity"],"limits":"Métricas de pixels não certificam identidade, anatomia, pés, qualidade artística ou mecânicas. Centróide alfa inclui equipamentos e VFX. Sem aprovação automática."}

def run_inspection(root,data_dir,body):
    import uuid,json
    p=asset_path(root,body["source"])
    ref=asset_path(root,body["reference"]) if body.get("reference") else None
    out=Path(data_dir)/"jarvis"/uuid.uuid4().hex
    out.mkdir(parents=True)
    report=analyze(p,body.get("mode","sprite"),ref,body.get("cell"),body.get("durations"),body.get("anchors"),out)
    for comp in report["referenceComparisons"]:
        if "heatmapFile" in comp: comp["heatmapRel"]=(out/comp["heatmapFile"]).relative_to(root).as_posix()
    (out/"report.json").write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding="utf-8")
    return {"ok":True,"report":report,"reportRel":(out/"report.json").relative_to(root).as_posix(),"source":p.relative_to(Path(root).resolve()).as_posix()}
