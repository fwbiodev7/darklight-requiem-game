"""One local worker, explicit user start, no external services."""
import threading
import time
from copy import deepcopy

class ProductionController:
    def __init__(self, next_frame):
        self.next_frame=next_frame
        self.lock=threading.Lock()
        self.state={"project_id":None,"status":"idle","completed":0,"error":None}
        self.stop_requested=False
        self.running=False

    def snapshot(self):
        with self.lock: return deepcopy(self.state)

    def start(self, project_id):
        with self.lock:
            if self.running: raise ValueError("Já existe um lote em execução.")
            self.stop_requested=False
            self.running=True
            self.state={"project_id":project_id,"status":"running","completed":0,"error":None,"startedAt":time.time()}
        threading.Thread(target=self._run,args=(project_id,),daemon=True).start()
        return self.snapshot()

    def pause(self,project_id):
        with self.lock:
            if self.running and self.state["project_id"]==project_id:
                self.stop_requested=True
                self.state["status"]="pausing_after_current_frame"
            return deepcopy(self.state)

    def _run(self,pid):
        try:
            while True:
                with self.lock:
                    if self.stop_requested:
                        self.state["status"]="paused"
                        return
                result=self.next_frame(pid)
                with self.lock:
                    if result.get("finished"):
                        self.state["status"]="finished" if not result.get("pending") else "paused"
                        return
                    if not result.get("ok"):
                        self.state.update(status="error",error=result.get("error","Falha local."))
                        return
                    self.state["completed"]+=1
                    self.state["lastFrame"]=result.get("job",{}).get("frame")
        except Exception as exc:
            with self.lock:self.state.update(status="error",error=str(exc))
        finally:
            with self.lock:self.running=False
