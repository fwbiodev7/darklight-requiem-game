"""Optional Ruflo CLI coordination; no API key, remote model, daemon or auto-install.
Use a preinstalled CLI and an isolated coordination workspace. Local Studio remains independent.
"""
import argparse
import json
import os
import re
import shutil
import subprocess
from pathlib import Path

ROLES={
    "coordinator":"Coordinate scope, evidence, dependencies and approval boundaries.",
    "researcher":"Review canonical skills and sources; return cited experiments, not unverified claims.",
    "coder":"Implement isolated tooling and preserve original assets.",
    "tester":"Run deterministic QA and browser checks; distinguish GPU tests.",
    "reviewer":"Review pixels, animation, reference consistency and changes; no automatic approval.",
}
RULES=[
    "ArtStudio only; never main, Unity integration or build without authorization.",
    "One GPU inference at a time. No paid API or required account.",
    "Keep complete original sprites, new candidate versions, source hashes and separate visual review.",
    "Use current canon, Pixel Art Sprite Sheet Master, Pixel Perfect QA, cinematic and cutscene skills.",
    "Record actual test output and failures. No agent or model success without evidence.",
]
def plan(scope="art"):
    return {"scope":scope,"roles":[{"type":k,"name":"darklight-"+k,"mission":v} for k,v in ROLES.items()],"rules":RULES,"gpuConcurrency":1,"execution":"plan_only","sources":["https://github.com/ruvnet/ruflo/wiki/Quick-Start","https://github.com/ruvnet/ruflo/wiki/CLI-Reference","https://learn-anything.xyz/","https://lospec.com/pixel-art-tutorials"]}

def command(cli,workspace,args):
    # No shell evaluation, no downloads, no inherited provider keys.
    env={k:v for k,v in os.environ.items() if not any(t in k.upper() for t in ("API_KEY","TOKEN","SECRET","PASSWORD"))}
    env.update({"CI":"true","NO_COLOR":"1","DO_NOT_TRACK":"1"})
    # On Windows npm exposes a .cmd launcher; use explicit node executable + actual JS entry instead.
    if str(cli).lower().endswith((".cmd",".bat")):
        raise ValueError("Use o caminho do entry point JavaScript do Ruflo (--cli) em vez do .cmd.")
    argv=[str(cli)]
    if str(cli).lower().endswith((".js",".mjs",".cjs")):
        node=shutil.which("node")
        if not node: raise ValueError("Node.js não encontrado.")
        argv=[node,str(cli)]
    p=subprocess.run(argv+args,cwd=workspace,env=env,capture_output=True,text=True,timeout=90)
    return {"args":args,"returncode":p.returncode,"stdout":p.stdout[-12000:],"stderr":p.stderr[-4000:]}

def coordinate(cli,workspace,scope="art"):
    workspace=Path(workspace).resolve();workspace.mkdir(parents=True,exist_ok=True)
    cli=Path(cli).resolve() if cli else Path(shutil.which("ruflo") or "")
    if not cli.is_file():raise ValueError("Ruflo não instalado; o Studio continua funcionando sem ele.")
    spec=plan(scope)
    results=[]
    calls=[["--version"],["swarm","init","--topology","hierarchical","--max-agents","5","--strategy","specialized"]]
    for role in spec["roles"]:
        calls.append(["agent","spawn","-t",role["type"],"--name",role["name"]])
    calls.append(["agent","list"])
    calls.append(["memory","store","--key","darklight-contract","--value",json.dumps(spec,ensure_ascii=False),"--namespace","darklight"])
    for args in calls:
        r=command(cli,workspace,args);results.append(r)
        if r["returncode"]!=0:break
    report={"spec":spec,"commands":results,"status":"CLI_COORDINATION_COMPLETED" if len(results)==len(calls) and all(r["returncode"]==0 for r in results) else "CLI_INCOMPLETE","modelInferenceExecuted":False,"note":"Registration/memory only. No claim that agents performed research, generated sprites, or modified project."}
    (workspace/"ruflo-report.json").write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding="utf-8")
    return report
if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("--scope",choices=["art","whole-project"],default="art")
    p.add_argument("--cli")
    p.add_argument("--workspace",default=str(Path(__file__).resolve().parent/"data"/"ruflo_workspace"))
    p.add_argument("--execute",action="store_true")
    a=p.parse_args()
    print(json.dumps(coordinate(a.cli,a.workspace,a.scope) if a.execute else plan(a.scope),ensure_ascii=False,indent=2))
