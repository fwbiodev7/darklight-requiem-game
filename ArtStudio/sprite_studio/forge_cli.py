"""Codex-compatible local CLI. No Unity mutation, no network services beyond loopback."""
import argparse,json,sys
from urllib.request import Request,urlopen
from urllib.error import HTTPError

def call(port,path,body):
    req=Request(f"http://127.0.0.1:{port}"+path,data=json.dumps(body).encode(),headers={"Content-Type":"application/json"},method="POST")
    try:
        with urlopen(req,timeout=3600) as r:return json.load(r)
    except HTTPError as exc:
        try:return json.load(exc)
        except ValueError:return {"ok":False,"error":str(exc)}

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("command",choices=["plan","generate"])
    p.add_argument("--port",type=int,default=8765)
    p.add_argument("--character",default="ultimate_loki")
    p.add_argument("--action",choices=["RajadaArcana","ArcaneWalk","KatanaAttack"],required=True)
    p.add_argument("--direction",choices=["S","SW","W","NW","N","NE","E","SE"],required=True)
    p.add_argument("--description",default="")
    p.add_argument("--seed",type=int,default=108)
    p.add_argument("--base",action="store_true")
    p.add_argument("--max-retries",type=int,choices=[1,2,3],default=2)
    a=p.parse_args()
    body={"character":a.character,"action":a.action,"anim":a.action,"direction":a.direction,"arsenal":"Katana" if a.action=="KatanaAttack" else "PunhosArcanos","description":a.description,"seed":a.seed,"prefer_speed":not a.base,"max_retries":a.max_retries}
    try:r=call(a.port,"/api/jarvis/plan" if a.command=="plan" else "/api/jarvis/intelligent_run",body)
    except OSError as e:r={"ok":False,"error":str(e)}
    print(json.dumps(r,ensure_ascii=True,indent=2))
    return 1 if r.get("ok") is False else 0

if __name__=="__main__":sys.exit(main())
