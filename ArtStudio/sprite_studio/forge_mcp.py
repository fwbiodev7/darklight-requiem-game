"""Optional MCP bridge for locally running FORGE; does not modify game files."""
import os,json
from urllib.request import Request,build_opener,ProxyHandler,HTTPRedirectHandler
from urllib.error import HTTPError
from typing import Literal
from mcp.server.fastmcp import FastMCP

mcp=FastMCP("Darklight Forge")
class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*a,**kw):return None

def api(path,body=None):
    port=int(os.environ.get("FORGE_PORT","8765"))
    req=Request(f"http://127.0.0.1:{port}"+path,data=None if body is None else json.dumps(body).encode(),headers={"Content-Type":"application/json"})
    try:
        with build_opener(ProxyHandler({}),NoRedirect()).open(req,timeout=30) as r:return json.load(r)
    except HTTPError as e:
        try:return json.load(e)
        except ValueError:return {"ok":False,"error":str(e)}
    except OSError as e:return {"ok":False,"error":str(e)}

Direction=Literal["S","SW","W","NW","N","NE","E","SE"]
Action=Literal["RajadaArcana","ArcaneWalk","KatanaAttack"]
def config(character,action,direction,description="",seed=108):
    return {"character":character,"action":action,"direction":direction,"description":description,"seed":seed,
            "arsenal":"Katana" if action=="KatanaAttack" else "PunhosArcanos","prefer_speed":True,"max_retries":2}
@mcp.tool()
def plan_clip(character:str,action:Action,direction:Direction)->dict:
    """Retrieve canonical reference and animation plan without GPU inference."""
    return api("/api/jarvis/plan",config(character,action,direction))
@mcp.tool()
def start_clip(character:str,action:Action,direction:Direction,description:str="",seed:int=108)->dict:
    """Start a local GPU candidate production. No Unity integration; returns a job ID."""
    return api("/api/jarvis/jobs/start",config(character,action,direction,description,seed))
@mcp.tool()
def list_jobs()->dict:
    """List local persisted production jobs."""
    return api("/api/jarvis/jobs")
@mcp.tool()
def job_status(job_id:str)->dict:
    """Read real completed frame count, report and candidate package."""
    from urllib.parse import quote
    return api("/api/jarvis/jobs?id="+quote(job_id,safe=""))
@mcp.tool()
def pause_job(job_id:str)->dict:
    """Request stopping after the current inference; preserves finished candidates."""
    return api("/api/jarvis/jobs/cancel",{"id":job_id})
@mcp.tool()
def resume_job(job_id:str)->dict:
    """Resume missing frames from matching, verified checkpoints."""
    return api("/api/jarvis/jobs/resume",{"id":job_id})
if __name__=="__main__":mcp.run(transport="stdio")
