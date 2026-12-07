"""Local job supervisor. Only actual saved frames and decoded native previews are displayed."""
import copy
import json
import os
import shutil
import threading
import time
import uuid
from pathlib import Path
from PIL import Image
from pixel_engine import run_pixel_engine, compile_sheet, split_grid, integer, CLASSIC_CELLS
from sprite_quality import checked_image, prepare_reference, strip_white_border, QUALITY, DIRECTIONS
from local_sd_runner import generate_local_flux_klein, get_local_sd_status
import zipfile

class LiveJobs:
    def __init__(self,root,data):
        self.root=Path(root).resolve()
        self.data=Path(data).resolve()
        self.lock=threading.RLock()
        self.jobs={}
        self.active=None
        self._load_persisted_jobs()

    def _job_state_file(self, job):
        return self.data / "live_jobs" / job / "job_state.json"

    def _persist(self, job):
        try:
            st = self.jobs.get(job)
            if not st:
                return
            p = self._job_state_file(job)
            p.parent.mkdir(parents=True, exist_ok=True)
            tmp = p.with_suffix(".tmp")
            tmp.write_text(json.dumps(st, indent=2, ensure_ascii=False), encoding="utf-8")
            os.replace(tmp, p)
        except OSError:
            pass

    def _load_persisted_jobs(self):
        jobs_root = self.data / "live_jobs"
        if not jobs_root.is_dir():
            return
        for sub in jobs_root.iterdir():
            sf = sub / "job_state.json"
            if sf.is_file():
                try:
                    st = json.loads(sf.read_text(encoding="utf-8"))
                    if st.get("status") == "running":
                        st["status"] = "interrupted"
                        st["phase"] = "Interrompido por reinicialização; pronto para retomada"
                    self.jobs[sub.name] = st
                except (OSError, ValueError):
                    pass

    def update(self,job,**values):
        with self.lock:
            self.jobs[job].update(values)
            self._persist(job)

    def start(self,body):
        if not isinstance(body,dict):raise ValueError("Configuração inválida.")
        cols=integer(body.get("columns",4),"Colunas",1,16)
        rows=integer(body.get("rows",2),"Linhas",1,16)
        if cols*rows>64:raise ValueError("Máximo de 64 quadros.")
        op=body.get("operation","compile")
        if op not in ("compile","generate","sequential","hybrid"):raise ValueError("Operação inválida.")
        if op!="compile" and (not str(body.get("description","")).strip() or (cols,rows)!=(4,2)):
            raise ValueError("Descreva o asset e utilize 4x2 para geração.")
        if op in ("sequential","hybrid") and body.get("profile")!="classic":raise ValueError("Modo quadro a quadro disponível em Classic.")
        with self.lock:
            if self.active:raise ValueError("Já existe uma produção ativa no Pixel Engine.")
            jid=uuid.uuid4().hex
            folder=self.data/"live_jobs"/jid
            folder.mkdir(parents=True)
            self.jobs[jid]={"id":jid,"status":"running","phase":"Preparando arquivos","columns":cols,"rows":rows,"total":cols*rows,"frames":[],"current":None,"started":time.time(),"result":None,"cancelRequested":False,"operation":op}
            self.active=jid
        threading.Thread(target=self.work,args=(jid,copy.deepcopy(body),folder),daemon=True).start()
        return self.status(jid)

    def status(self,jid):
        with self.lock:
            if jid not in self.jobs:raise ValueError("Trabalho não encontrado nesta sessão.")
            state=copy.deepcopy(self.jobs[jid])
        folder=self.data/"live_jobs"/jid
        preview=folder/"native.png"
        # The CLI may be writing the file; only serve a verified snapshot.
        if state["status"]=="running" and preview.is_file():
            try:
                revision=preview.stat().st_mtime_ns
                if state.get("previewRevision")==revision and (folder/"native_verified.png").is_file():
                    state["elapsedSeconds"]=round(time.time()-state["started"],1)
                    return state
                with Image.open(preview) as im:
                    im.load()
                    p=folder/"native_verified.png";tmp=folder/("preview_"+uuid.uuid4().hex+".png")
                    try:
                        im.save(tmp);os.replace(tmp,p)
                    finally:
                        if tmp.exists():tmp.unlink()
                state["nativePreview"]=p.relative_to(self.root).as_posix()
                state["previewRevision"]=revision
                self.update(jid,nativePreview=state["nativePreview"],previewRevision=revision)
            except (OSError,ValueError):pass
        if state["status"]!="running":state["nativePreview"]=None
        state["elapsedSeconds"]=round((state.get("ended") or time.time())-state["started"],1)
        return state

    def cancel(self,jid):
        with self.lock:
            if jid not in self.jobs:raise ValueError("Trabalho inexistente.")
            if self.jobs[jid]["status"]=="running":
                self.jobs[jid]["cancelRequested"]=True
                self.jobs[jid]["phase"]="Parando após a etapa atual"
        return self.status(jid)

    def cancelled(self,jid):
        with self.lock:return self.jobs[jid]["cancelRequested"]

    def work(self,jid,body,folder):
        try:
            if shutil.disk_usage(self.data).free<8*1024**3:raise ValueError("Margem de disco inferior a 8 GiB.")
            op=body.get("operation","compile")
            if op in ("sequential","hybrid"):
                result=self.sequential(jid,body,folder,hybrid=op=="hybrid")
            else:
                self.update(jid,phase="Gerando folha no FLUX" if op=="generate" else "Compilando folha importada")
                result=run_pixel_engine(self.root,self.data,body,preview_path=str(folder/"native.png") if body.get("nativePreview",True) else None)
            if self.cancelled(jid):
                self.update(jid,status="cancelled",phase="Interrompido; arquivos produzidos preservados",result=result,ended=time.time())
            else:self.update(jid,status="done",phase="Folha pronta para revisão",result=result,ended=time.time(),current=None)
        except Exception as exc:
            self.update(jid,status="error",phase="Produção interrompida",error=str(exc),ended=time.time())
        finally:
            with self.lock:self.active=None

    def sequential(self,jid,body,folder,hybrid=False):
        desc=str(body["description"]).strip()
        if len(desc)>3000:raise ValueError("Descrição excede 3000 caracteres.")
        direction=body.get("direction","E")
        quality=body.get("quality","balanced")
        if direction not in DIRECTIONS or quality not in QUALITY:raise ValueError("Direção ou qualidade inválida.")
        cell=body.get("cell",64)
        if cell not in CLASSIC_CELLS:raise ValueError("Célula inválida.")
        labels=body.get("rowLabels") or ["Idle","Walk"]
        if len(labels)!=2 or any(not isinstance(x,str) or len(x)>100 for x in labels):raise ValueError("Duas ações válidas são necessárias.")
        refs=[]
        for i,rel in enumerate((body.get("references") or [])[:2]):
            p=folder/f"reference_{i}.png"
            prepare_reference(checked_image(self.root,rel)).save(p);refs.append(str(p))
        phases=body.get("phases") or ["ready pose","anticipation","preparation","start of action","active action","follow-through","recovery","return"]
        if not isinstance(phases,list) or len(phases)!=8 or any(not isinstance(p,str) or len(p)>200 for p in phases):raise ValueError("Oito fases de movimento válidas são necessárias.")
        raw_cell=256 if hybrid else 512
        source=Image.new("RGBA",(raw_cell*4,raw_cell*2))
        frame_records=[]
        batches=[list(range(4)),list(range(4,8))] if hybrid else [[i] for i in range(8)]
        for batch_index,indices in enumerate(batches):
            if self.cancelled(jid):return None
            first=indices[0]
            self.update(jid,current=first,currentBatch=indices,nativePreview=None,previewRevision=None,phase=f"Gerando F{first}–F{indices[-1]}" if hybrid else f"Gerando F{first} de F7")
            native=folder/"native.png"
            if native.exists():native.unlink()
            raw=folder/f"raw_{batch_index}.png"
            if hybrid:
                prompt=(f"Create exactly four complete game sprites arranged in a 2 by 2 square grid on a pure white background, one pose per quadrant, row-major. "
                        f"Direction: {DIRECTIONS[direction]}. Animation: {labels[first//4]}. "
                        + " ".join(f"Quadrant {k+1}: {phases[i]}." for k,i in enumerate(indices))+
                        " Preserve identical character, scale, anchor, silhouette proportions, equipment and palette. Leave clear margins between complete figures. "+desc)
            else:
                prompt=(f"Generate ONE complete full-body 2D pixel art game sprite, one pose only, on a pure white background. "
                        f"Direction: {DIRECTIONS[direction]}. Motion: {labels[first//4]}. Frame {first+1} of 8, phase: {phases[first]}. "
                        "Same character design, proportions, scale, colors, lighting and ground anchor across frames. "
                        "Preserve identity from references. Clear margins and entire equipment visible. "
                        f"Project description for context: {desc}. Output only this single pose, not a sheet.")
            conditioning=refs[:]
            if batch_index:conditioning=[str(folder/"anchor.png")]+refs[:1]
            res=generate_local_flux_klein(prompt,str(raw),ref_images=conditioning,width=512,height=512,steps=QUALITY[quality],seed=int(body.get("seed",404))+batch_index,preview_path=str(native) if body.get("nativePreview",True) else None)
            if not res.get("ok"):raise ValueError(res.get("error","Inferência falhou."))
            with Image.open(raw) as im:parts=split_grid(im,2,2) if hybrid else [im.convert("RGBA")]
            for i,part in zip(indices,parts):
                clean=strip_white_border(part)
                b=clean.getchannel("A").getbbox()
                if not b or b==(0,0,raw_cell,raw_cell):raise ValueError(f"F{i}: fundo não separado ou figura vazia; original preservado.")
                if not i:prepare_reference(clean).save(folder/"anchor.png")
                source.paste(clean,(i%4*raw_cell,i//4*raw_cell))
                dest=folder/f"candidate_{i}.png";clean.save(dest)
                frame_records.append({"index":i,"path":dest.relative_to(self.root).as_posix(),"phase":phases[i],"seed":res.get("seed"),"elapsed":res.get("elapsed_s"),"batch":batch_index})
                self.update(jid,frames=copy.deepcopy(frame_records),phase=f"F{i} salvo — candidato bruto")
        self.update(jid,phase="Normalizando paleta compartilhada e exportando",current=None,currentBatch=[])
        out=folder/"compiled"
        manifest=compile_sheet(source,out,"classic",4,2,cell,body.get("colors",16),body.get("padding",2),duration=body.get("duration",100),row_labels=labels,experimental=True)
        manifest["generationMode"]="hybrid" if hybrid else "sequential";manifest["inferenceCalls"]=len(batches);manifest["frameCandidates"]=frame_records
        (out/"manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
        package=folder/"package.zip"
        with zipfile.ZipFile(package,"w",zipfile.ZIP_DEFLATED) as z:
            for p in out.iterdir():z.write(p,p.name)
            for p in folder.glob("raw_*.png"):z.write(p,"raw/"+p.name)
        rel=lambda p:p.relative_to(self.root).as_posix()
        return {"ok":True,"manifest":manifest,"sheet":rel(out/"sheet.png"),"preview":rel(out/"preview.gif"),"apng":rel(out/"preview.png"),"zip":rel(package),"raw":None,"rowPreviews":[{**clip,"url":rel(out/clip["preview"])} for clip in manifest["rowPreviews"]]}
