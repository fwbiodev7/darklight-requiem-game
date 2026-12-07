"""Single-pose structural guard, not a semantic anatomy detector."""
import re
from collections import deque
import numpy as np
from PIL import Image,ImageFilter

PHASE=re.compile(r"^\s*(?:[-*]\s*)?F([0-7])\s*[:—–-]\s*(.*)$",re.I)
# These are packaging instructions, never instructions to an image model.
PACK=re.compile(r"\b(?:sprite\s*sheet|sprite\s*sheets|contact sheet|sheet|grid|atlas|8\s*frames?|eight[- ]frames?|eight\s+poses?|8\s+poses?|4\s*[x×]\s*2|3\s*[x×]\s*2|quadros|folha|spritesheets?|assemble|export contract)\b",re.I)
def phase_prompt(description,index,default_phase):
    common=[];specific={}
    for line in str(description).splitlines():
        m=PHASE.match(line)
        if m:
            specific[int(m.group(1))]=m.group(2).strip()
            continue
        for sentence in re.split(r"(?<=[.!?])\s+",line):
            if sentence.strip() and not PACK.search(sentence):common.append(sentence.strip())
    extra=specific.get(index,"")
    if PACK.search(extra):extra=""
    return " ".join(common)[:1500], " ".join(x for x in (str(default_phase),extra) if x)

def inspect_single_pose(im):
    """Reject separated large figures/rows. Small disconnected weapon pixels are allowed.
    Operates on alpha after removal of the background; cannot certify anatomy.
    """
    rgba=im.convert("RGBA")
    alpha=rgba.getchannel("A")
    bbox=alpha.getbbox()
    if not bbox:return {"ok":False,"reason":"EMPTY_POSE"}
    # Downsample with max pooling so thin outlines survive. Close tiny pixel gaps.
    mask=alpha.point(lambda x:255 if x>32 else 0).filter(ImageFilter.MaxFilter(3))
    mask=mask.resize((128,128),Image.Resampling.BOX)
    a=np.asarray(mask)>48
    seen=np.zeros(a.shape,dtype=bool)
    components=[]
    for y,x in zip(*np.nonzero(a)):
        if seen[y,x]:continue
        q=deque([(int(y),int(x))]);seen[y,x]=True
        count=0;x0=x1=int(x);y0=y1=int(y)
        while q:
            yy,xx=q.popleft();count+=1;x0=min(x0,xx);x1=max(x1,xx);y0=min(y0,yy);y1=max(y1,yy)
            for ny,nx in ((yy-1,xx),(yy+1,xx),(yy,xx-1),(yy,xx+1)):
                if 0<=ny<128 and 0<=nx<128 and a[ny,nx] and not seen[ny,nx]:
                    seen[ny,nx]=True;q.append((ny,nx))
        components.append((count,x0,y0,x1,y1))
    components.sort(reverse=True)
    if not components:return {"ok":False,"reason":"EMPTY_POSE"}
    largest=components[0][0]
    bodies=[c for c in components if c[0]>=max(70,largest*.30) and c[3]-c[1]>=7 and c[4]-c[2]>=13]
    if len(bodies)>1:return {"ok":False,"reason":"MULTIPLE_LARGE_FIGURES","large_components":len(bodies)}
    # Distinct horizontal bands catch sprite sheets even when narrow VFX bridge columns.
    row=a.sum(axis=1);bands=[];start=None
    for i,v in enumerate(list(row)+[0]):
        if v>=4 and start is None:start=i
        elif v<4 and start is not None:
            if i-start>=15:bands.append((start,i,int(row[start:i].sum())))
            start=None
    if len(bands)>=2:
        for i,b in enumerate(bands):
            for c in bands[i+1:]:
                if c[0]-b[1]>=5 and min(b[2],c[2])>=max(b[2],c[2])*.35:
                    return {"ok":False,"reason":"MULTIPLE_FIGURE_ROWS","bands":bands}
    return {"ok":True,"reason":"STRUCTURAL_CANDIDATE","large_components":len(bodies),"semantic_verified":False}
