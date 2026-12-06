"""Reference preparation and conservative candidate processing for game sprites.
No semantic pose/face verification; original images are never modified.
"""
import hashlib
import json
from collections import deque
from pathlib import Path
from PIL import Image
from knowledge_rules import retrieve_rules_for_task

DIRECTIONS={
"S":"front view, looking toward the viewer",
"SW":"front three-quarter view facing screen left",
"W":"left profile, face and torso facing screen left",
"NW":"rear three-quarter view facing screen left",
"N":"back view, facing away from the viewer",
"NE":"rear three-quarter view facing screen right",
"E":"right profile, face and torso facing screen right",
"SE":"front three-quarter view facing screen right",
}
QUALITY={"draft":20,"balanced":28,"quality":50}

def checked_image(root,relative):
    root=Path(root).resolve()
    p=(root/str(relative)).resolve()
    if not p.is_relative_to(root) or not p.is_file(): raise ValueError("Referência não encontrada: "+str(relative))
    with Image.open(p) as im:
        if im.width*im.height>16_000_000: raise ValueError("Referência grande demais.")
        return im.convert("RGBA")

def strip_white_border(im, threshold=245):
    """Remove only near-white pixels connected to exterior. Preserve enclosed highlights."""
    im=im.convert("RGBA")
    alpha=im.getchannel("A")
    if alpha.getextrema()[0]<128:
        return im.copy()
    w,h=im.size
    px=im.load()
    seen=bytearray(w*h)
    q=deque()
    def push(x,y):
        i=y*w+x
        if seen[i]: return
        seen[i]=1
        r,g,b,a=px[x,y]
        if min(r,g,b)>=threshold and max(r,g,b)-min(r,g,b)<=12:
            q.append((x,y))
    for x in range(w):push(x,0);push(x,h-1)
    for y in range(h):push(0,y);push(w-1,y)
    while q:
        x,y=q.popleft();px[x,y]=(0,0,0,0)
        for nx,ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
            if 0<=nx<w and 0<=ny<h:push(nx,ny)
    return im

def whole_frame(im,index=0):
    """Only cut exact known canonical grids, never separate body parts."""
    if im.size in ((1952,976),(3904,1952)):
        c=im.width//4
        if not 0<=index<8:raise ValueError("Quadro de referência inválido.")
        x=index%4*c;y=index//4*c
        return im.crop((x,y,x+c,y+c))
    if im.width==2*im.height:
        raise ValueError("Referência parece uma folha 4×2 não canônica; recorte um quadro inteiro primeiro.")
    return im.copy()

def canonical_reference(root,character,direction):
    root=Path(root)
    if character=="ultimate_loki" and (root/"references/loki_idle_e_976.png").is_file():
        return "references/loki_idle_e_976.png",direction=="E"
    p=f"references/chars/{character}.png"
    checked_image(root,p)
    return p,False

def prepare_reference(im,target=512):
    im=strip_white_border(im)
    box=im.getchannel("A").getbbox()
    if not box:raise ValueError("Referência vazia.")
    im=im.crop(box)
    # Equal x/y scale, full sprite remains intact, avoid blur.
    scale=min(target*.86/im.width,target*.86/im.height)
    im=im.resize((max(1,round(im.width*scale)),max(1,round(im.height*scale))),Image.Resampling.NEAREST)
    canvas=Image.new("RGBA",(target,target),"white")
    canvas.alpha_composite(im,((target-im.width)//2,(target-im.height)//2))
    return canvas.convert("RGB")

def prepare_inputs(root,out,character,direction,refs,concept=None):
    if direction not in DIRECTIONS:raise ValueError("Direção inválida.")
    identity,matched=canonical_reference(root,character,direction)
    base=whole_frame(checked_image(root,identity))
    if min(base.size)<488:
        if not concept and not refs:
            raise ValueError("Perfil possui apenas miniatura. Importe um quadro inteiro canônico de alta resolução como primeira referência.")
        identity=concept or refs[0]
        base=whole_frame(checked_image(root,identity))
        if min(base.size)<400:
            raise ValueError("Referência de identidade pequena demais. Use um quadro original de 488 ou 976 px.")
        matched=False
    prepared=[];meta=[]
    inputs=[(identity,"identity")]
    if concept and concept!=identity:inputs.insert(0,(concept,"approved_concept"))
    for r in refs:
        if r and all(r!=x[0] for x in inputs):inputs.append((r,"user_reference"))
    if len(inputs)>3:raise ValueError("São permitidas até três imagens no total, incluindo identidade e conceito.")
    for i,(rel,role) in enumerate(inputs):
        im=whole_frame(checked_image(root,rel))
        p=Path(out)/f"ref_{i}.png"
        prepare_reference(im).save(p)
        prepared.append(str(p));meta.append({"source":rel,"role":role,"sha256":hashlib.sha256(p.read_bytes()).hexdigest()})
    return base,prepared,{"references":meta,"directionReferenceMatched":matched,"direction":direction,"identitySource":identity}

def character_prompt(character,action,direction,description,weapon="",magic="",phase=None,ref_count=1,task_type="sprite_gen"):
    if direction not in DIRECTIONS:raise ValueError("Direção inválida.")
    rules=retrieve_rules_for_task(character,action,direction,task_type)
    phases=rules.get("frame_phases",[])
    movement=phase if phase is not None else ("balanced natural ready stance" if action.lower()=="idle" else phases[4] if len(phases)>4 else action)
    if character=="ultimate_loki":
        identity="Preserve the exact adult face, layered brown hair, golden horned diadem, green eyes, rune bracelets, dark cargo pants, boots, and dark green-black cloak with fine golden veins, unless an authorized clothing change is requested."
    else:identity="Preserve the exact face, hair silhouette, adult anatomy, costume identity and body proportions from the first reference, except requested outfit changes."
    instructions=[
        "Edit the first reference into one complete full-body 2D game sprite.",
        f"Camera and facing: {DIRECTIONS[direction]}. Pose: {movement}.",
        identity,
        "Use clean, deliberate square pixel clusters, coherent color ramps, readable silhouette and crisp selective outlines matching the reference.",
        "Show the entire figure including feet, head, cloak and weapon on an even pure white background with clear margins.",
        f"Weapon: {weapon}." if weapon else "",
        f"Magic: {magic}." if magic else "",
        "Use additional reference images only for the requested design or equipment." if ref_count>1 else "",
        str(description).strip(),
    ]
    return " ".join(x for x in instructions if x)

def process_candidate(im,reference,uniform_scale=None,ground=True):
    """Fit a whole candidate with one scale. For a sequence reuse scale from approved concept.
    Visible bounds are only an approximate calibration, not an anatomical foot/pelvis detector.
    """
    clean=strip_white_border(im)
    bbox=clean.getchannel("A").getbbox()
    if not bbox:raise ValueError("Geração vazia após remoção de fundo.")
    if bbox==(0,0,clean.width,clean.height):
        raise ValueError("Fundo não separado ou sprite cortado. Revise a imagem bruta.")
    cropped=clean.crop(bbox)
    ref=strip_white_border(reference)
    rb=ref.getchannel("A").getbbox()
    if not rb:raise ValueError("Referência canônica vazia.")
    # Canonical cell: scale the reference bounding height in its own cell. For tight/unknown thumbnails use documented E idle height.
    target_h=round((rb[3]-rb[1])*488/ref.height) if ref.size in ((488,488),(976,976)) else 290
    if not 140<=target_h<=365:target_h=290
    scale=float(uniform_scale) if uniform_scale is not None else target_h/cropped.height
    if not 0.05<=scale<=4:raise ValueError("Escala fora do intervalo seguro.")
    nw,nh=max(1,round(cropped.width*scale)),max(1,round(cropped.height*scale))
    if nw>468 or nh>410:raise ValueError("Candidato não cabe na célula com a escala uniforme; revise pose/referência.")
    resized=cropped.resize((nw,nh),Image.Resampling.NEAREST)
    canvas=Image.new("RGBA",(488,488))
    # Approximation only; weapon may affect extent. Do not claim actual pelvis/feet are tracked.
    x=(488-nw)//2;y=420-nh if ground else round((488-nh)/2)
    canvas.alpha_composite(resized,(x,y))
    return canvas,{"scale":scale,"rawBBox":list(bbox),"targetVisibleHeight":target_h,"placement":[x,y],"groundApproximation":ground,"anatomyVerified":False,"alignmentVerified":False,"status":"candidate"}
