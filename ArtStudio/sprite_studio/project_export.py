"""Project-specific export; refuses incomplete sets and never includes unrelated benchmark art."""
import json
import re
import uuid
import zipfile
from pathlib import Path
from tempfile import TemporaryDirectory
from PIL import Image
from autonomous_tools import pack_frames, contained

DIRECTIONS={"S","SW","W","NW","N","NE","E","SE"}

def export_project(exports_dir, base_dir, project, cache, project_dir):
    pid=project["id"]
    if not re.fullmatch(r"[A-Za-z0-9_-]{1,100}",pid): raise ValueError("ID de projeto inválido.")
    character=project["character"]
    actions=list(dict.fromkeys(project.get("animations") or ["Idle"]))
    directions=list(dict.fromkeys(project.get("directions") or ["E"]))
    if any(d not in DIRECTIONS for d in directions): raise ValueError("Direção inválida.")
    root=Path(base_dir).resolve()
    frame_root=Path(project_dir).resolve()/"frames"
    clips=[]; missing=[]
    for a in actions:
        if not isinstance(a,str) or not a or len(a)>100: raise ValueError("Ação inválida.")
        for d in directions:
            frames=[]
            for i in range(8):
                key=f"{pid}|{character}|{a}|{d}|F{i}"
                item=cache.get(key)
                if not item or item.get("project_id")!=pid or not item.get("rel"):
                    missing.append(f"{a}/{d}/F{i}"); continue
                p=contained(root,item["rel"])
                if not p.is_relative_to(frame_root) or not p.is_file():
                    missing.append(f"{a}/{d}/F{i}"); continue
                with Image.open(p) as im:
                    if im.mode!="RGBA" or im.size not in ((488,488),(976,976)) or not im.getchannel("A").getbbox():
                        raise ValueError(f"Quadro inválido: {a}/{d}/F{i}")
                    frames.append(im.copy())
            if len(frames)==8: clips.append((a,d,frames))
    if missing:
        raise ValueError(f"Produção incompleta: {len(missing)} quadros ausentes. Exemplos: "+", ".join(missing[:8]))
    if not clips: raise ValueError("Nenhuma animação completa.")
    exports=Path(exports_dir); exports.mkdir(parents=True,exist_ok=True)
    filename=f"DARKLIGHT_{pid}_{uuid.uuid4().hex[:8]}.zip"
    final=exports/filename
    manifest={"project_id":pid,"character":character,"status":"candidate","visualReviewRequired":True,"autoIntegrateUnity":False,"clips":[]}
    with TemporaryDirectory(dir=exports) as temp:
        tmp=Path(temp)
        for n,(a,d,frames) in enumerate(clips):
            label=f"clip_{n:03d}_{d}"
            cell=frames[0].width
            m=pack_frames(frames,tmp/label)
            m.update({"action":a,"direction":d,"folder":label,"timingVerified":False,"unity":{"ppu":136 if cell==488 else 272,"pivot":[.5,.139344],"filterMode":"Point","mipmapCount":1,"compression":"None"}})
            manifest["clips"].append(m)
        (tmp/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
        (tmp/"README.md").write_text("Candidatos para revisão visual. Verificar identidade, pivôs, escala, duração, eventos e hitboxes com o consumidor Unity. Nenhuma integração automática.",encoding="utf-8")
        ztmp=tmp/"output.zip"
        with zipfile.ZipFile(ztmp,"w",zipfile.ZIP_DEFLATED) as z:
            for p in sorted(tmp.rglob("*")):
                if p.is_file() and p!=ztmp:z.write(p,p.relative_to(tmp).as_posix())
        ztmp.replace(final)
    return {"ok":True,"zipFile":filename,"downloadUrl":"/api/export/download?file="+filename,"manifest":manifest}
