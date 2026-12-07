"""Forge workshop: editable combat design documents, never runtime authority."""
from pathlib import Path
import json,math,uuid,zipfile
from production_artifacts import atomic_json
from darklight_motion_db import MOTION_DATABASE

def number(v,name,lo,hi):
    if isinstance(v,bool):raise ValueError(name)
    n=float(v)
    if not math.isfinite(n) or not lo<=n<=hi:raise ValueError(name)
    return n

def combat_plan(root,data,body):
    action=body.get("action","LightAttack")
    if action not in MOTION_DATABASE:raise ValueError("Ação desconhecida.")
    direction=body.get("direction","E")
    if direction not in ("S","SW","W","NW","N","NE","E","SE"):raise ValueError("Direção inválida.")
    original=MOTION_DATABASE[action]
    startup=number(body.get("startup",original.get("startup_s",.12)),"startup",.01,10)
    active=number(body.get("active",original.get("active_s",.10)),"active",.01,10)
    recovery=number(body.get("recovery",original.get("recovery_s",.22)),"recovery",.01,10)
    radius=number(body.get("range",1.6),"range",.1,20)
    angle=number(body.get("angle",110),"angle",1,360)
    total=startup+active+recovery
    # Editable proposal, not verified runtime timings or collisions.
    record={"schema_version":1,"status":"design_proposal","action":action,"direction":direction,
            "startup_s":startup,"active_s":active,"recovery_s":recovery,"total_s":round(total,4),
            "hitbox_proposal":{"shape":"sector","range_world_units":radius,"angle_deg":angle},
            "phase_reference":original.get("biomechanical_phases",[]),
            "source":"Motion Database; user-editable draft values","runtime_verified":False,"auto_integrate_unity":False}
    out=Path(data)/"combat_designs"/uuid.uuid4().hex;out.mkdir(parents=True)
    atomic_json(out/"combat_plan.json",record)
    with zipfile.ZipFile(out/"combat_plan.zip","w",zipfile.ZIP_DEFLATED) as z:z.write(out/"combat_plan.json","combat_plan.json")
    return {"ok":True,"plan":record,"zip":(out/"combat_plan.zip").relative_to(root).as_posix()}

def telemetry(data_dir,local_status):
    import shutil,subprocess
    disk=shutil.disk_usage(data_dir)
    gpu=None
    try:
        p=subprocess.run(["nvidia-smi","--query-gpu=name,memory.total,memory.used,utilization.gpu,temperature.gpu","--format=csv,noheader,nounits"],capture_output=True,text=True,timeout=2)
        if p.returncode==0:
            name,total,used,util,temp=[v.strip() for v in p.stdout.splitlines()[0].split(",")]
            gpu={"name":name,"vram_total_mib":int(total),"vram_used_mib":int(used),"util_percent":int(util),"temperature_c":int(temp)}
    except (OSError,ValueError,IndexError,subprocess.SubprocessError):pass
    return {"gpu":gpu,"disk_free_gib":round(disk.free/1024**3,2),"engine_ready":bool(local_status.get("ready"))}
