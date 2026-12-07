"""Local production supervisor, persisted on disk; one GPU production at a time."""
import json,threading,time,uuid,re
from pathlib import Path
from production_artifacts import atomic_json
class CanonicalJobs:
    def __init__(self,root,run,can_start=lambda:True):
        self.root=Path(root);self.root.mkdir(parents=True,exist_ok=True)
        self.run=run;self.can_start=can_start;self.lock=threading.RLock();self.active=None
        self.jobs={}
        for p in self.root.glob("*/state.json"):
            try:
                s=json.loads(p.read_text(encoding="utf-8"))
                if s["status"]=="running":s["status"]="interrupted";atomic_json(p,s)
                self.jobs[p.parent.name]=s
            except (OSError,ValueError,KeyError):continue
    def _write(self,jid,**updates):
        with self.lock:
            self.jobs[jid].update(updates)
            atomic_json(self.root/jid/"state.json",self.jobs[jid])
    def status(self,jid):
        with self.lock:
            if jid not in self.jobs:raise ValueError("JOB_NOT_FOUND")
            return json.loads(json.dumps(self.jobs[jid]))
    def list(self):
        with self.lock:return [self.status(k) for k in sorted(self.jobs,key=lambda k:self.jobs[k]["created"],reverse=True)][:50]
    def start(self,body,resume=None):
        with self.lock:
            if self.active or not self.can_start():raise ValueError("PRODUCTION_BUSY")
            if resume:
                state=self.status(resume)
                if state["status"] not in ("interrupted","incomplete","cancelled","error") or not state.get("artifact_dir"):raise ValueError("JOB_NOT_RESUMABLE")
                jid=resume
                self._write(jid,status="running",cancel_requested=False,error=None,result=None)
            else:
                jid=uuid.uuid4().hex
                (self.root/jid).mkdir()
                self.jobs[jid]={"id":jid,"body":body,"created":time.time(),"status":"running","completed":[],"total":8,"cancel_requested":False,"artifact_dir":None,"result":None}
                self._write(jid)
            self.active=jid
            threading.Thread(target=self._worker,args=(jid,),daemon=True).start()
            return self.status(jid)
    def cancel(self,jid):
        with self.lock:
            if self.status(jid)["status"]=="running":self._write(jid,cancel_requested=True)
            return self.status(jid)
    def _worker(self,jid):
        try:
            state=self.status(jid)
            result=self.run(jid,state["body"],state.get("artifact_dir"),lambda p:self._write(jid,**p),lambda:self.status(jid)["cancel_requested"])
            status="candidate_review_required" if result.get("ok") else "cancelled" if self.status(jid)["cancel_requested"] else "incomplete"
            self._write(jid,status=status,result=result,error=result.get("error"))
        except Exception as exc:
            self._write(jid,status="error",error=str(exc))
        finally:
            with self.lock:self.active=None
