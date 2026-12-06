"""Optional public pixel-art adapter setup; no account, API token or paid calls."""
import hashlib
import shutil
import urllib.request
from pathlib import Path
from local_sd_runner import LOCAL_SD_ROOT

URL = "https://huggingface.co/Limbicnation/pixel-art-lora/resolve/main/pytorch_lora_weights.comfyui.safetensors"
SHA256 = "24e938f510f5dd0c890ac8b1078f4abb87a50c9c053b2e85c44821c0f30011ad"
LIMIT = 400 * 1024**2

def digest(path):
    h=hashlib.sha256()
    with open(path,"rb") as f:
        for chunk in iter(lambda:f.read(1024**2),b""): h.update(chunk)
    return h.hexdigest()

def install():
    folder=Path(LOCAL_SD_ROOT)/"loras"
    folder.mkdir(parents=True,exist_ok=True)
    target=folder/"darklight_pixel_art.safetensors"
    if target.exists():
        if digest(target)==SHA256: return target
        raise RuntimeError("Adapter existente com hash diferente; não será sobrescrito.")
    if shutil.disk_usage(folder).free < 8*1024**3+LIMIT:
        raise RuntimeError("Margem de 8 GiB insuficiente.")
    temp=folder/"darklight_pixel_art.download"
    try:
        count=0
        with urllib.request.urlopen(URL,timeout=60) as r, temp.open("wb") as f:
            while True:
                chunk=r.read(1024**2)
                if not chunk: break
                count+=len(chunk)
                if count>LIMIT: raise RuntimeError("Tamanho inesperado.")
                f.write(chunk)
        if digest(temp)!=SHA256: raise RuntimeError("SHA256 divergente.")
        temp.replace(target)
    finally:
        if temp.exists(): temp.unlink()
    return target

if __name__=="__main__":
    print(install())
