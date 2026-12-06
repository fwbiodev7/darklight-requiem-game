import os
import json
import uuid
import time
import urllib.request
from PIL import Image

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
OUT_DIR = os.path.join(BASE, "benchmark_02_f4_tests")
os.makedirs(OUT_DIR, exist_ok=True)


def prepare_white_bg_ref(rgba_path: str, out_path: str):
    im = Image.open(rgba_path).convert("RGBA")
    bg = Image.new("RGBA", im.size, (255, 255, 255, 255))
    comp = Image.alpha_composite(bg, im).convert("RGB")
    comp.save(out_path)
    return out_path


def upload_to_gradio(space_host: str, local_path: str) -> str:
    boundary = uuid.uuid4().hex
    fname = os.path.basename(local_path)
    with open(local_path, "rb") as f:
        file_bytes = f.read()
    body = (
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="files"; filename="{fname}"\r\n'
        f"Content-Type: image/png\r\n\r\n"
    ).encode("utf-8") + file_bytes + f"\r\n--{boundary}--\r\n".encode("utf-8")

    req = urllib.request.Request(
        f"https://{space_host}/gradio_api/upload",
        data=body,
        headers={
            "Content-Type": f"multipart/form-data; boundary={boundary}",
            "User-Agent": "Mozilla/5.0",
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=30) as r:
        res = json.loads(r.read())
    return res[0]


def call_gradio_infer(space_host: str, payload_data: list, out_path: str):
    req = urllib.request.Request(
        f"https://{space_host}/gradio_api/call/infer",
        data=json.dumps({"data": payload_data}).encode("utf-8"),
        headers={"Content-Type": "application/json", "User-Agent": "Mozilla/5.0"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=30) as r:
        event_id = json.loads(r.read())["event_id"]

    # Poll SSE stream
    sse_url = f"https://{space_host}/gradio_api/call/infer/{event_id}"
    req2 = urllib.request.Request(sse_url, headers={"User-Agent": "Mozilla/5.0"})
    with urllib.request.urlopen(req2, timeout=120) as r:
        raw_sse = r.read().decode("utf-8", errors="replace")

    lines = raw_sse.splitlines()
    event_type = None
    for line in lines:
        if line.startswith("event:"):
            event_type = line.split(":", 1)[1].strip()
        elif line.startswith("data:") and event_type == "complete":
            data = json.loads(line.split(":", 1)[1].strip())
            img_info = data[0]
            if isinstance(img_info, dict) and img_info.get("url"):
                img_url = img_info["url"]
                urllib.request.urlretrieve(img_url, out_path)
                return {"ok": True, "out_path": out_path, "url": img_url}
            return {"ok": False, "error": f"Unexpected complete data: {data}"}
        elif line.startswith("data:") and event_type == "error":
            return {"ok": False, "error": line.split(":", 1)[1].strip()}
    return {"ok": False, "error": f"No complete event in SSE: {raw_sse[:400]}"}


def test_f4_on_spaces():
    ref_white = prepare_white_bg_ref(
        os.path.join(BASE, "references", "loki_idle_e_tight512.png"),
        os.path.join(OUT_DIR, "loki_idle_e_white512.png"),
    )
    prompt = (
        "Edit this exact 2D pixel-art character facing right (East) into a dynamic arcane spell-casting attack pose: "
        "he leans forward with his front leg bent and back leg extended behind him, his right arm fully extended forward "
        "with an open palm aimed to the right casting magic, his left arm pulled back for balance, and his dark green-black "
        "gold-veined cape billowing backward. Completely remove the green sword so his hands are empty. "
        "Preserve 100% of his exact face, green eyes, messy dark brown hair, large curved golden horns, ornate golden circlet, "
        "dark scarf, dark charcoal cargo pants, strapped boots, golden rune bracers, crisp dark-outlined 2D pixel art style, "
        "and pure solid white background."
    )

    # 1. Try FLUX.1-Kontext-Dev
    try:
        host = "black-forest-labs-flux-1-kontext-dev.hf.space"
        remote_p = upload_to_gradio(host, ref_white)
        file_obj = {"path": remote_p, "meta": {"_type": "gradio.FileData"}}
        res = call_gradio_infer(
            host,
            [file_obj, prompt, 42, False, 2.5, 28],
            os.path.join(OUT_DIR, "f4_flux_kontext_raw.png"),
        )
        print("FLUX.1-Kontext result:", res)
    except Exception as e:
        print("FLUX.1-Kontext exception:", repr(e))

    # 2. Try Qwen-Image-Edit
    try:
        host = "qwen-qwen-image-edit.hf.space"
        remote_p = upload_to_gradio(host, ref_white)
        file_obj = {"path": remote_p, "meta": {"_type": "gradio.FileData"}}
        res = call_gradio_infer(
            host,
            [file_obj, prompt, 42, False, 4.0, 28, False],
            os.path.join(OUT_DIR, "f4_qwen_edit_raw.png"),
        )
        print("Qwen-Image-Edit result:", res)
    except Exception as e:
        print("Qwen-Image-Edit exception:", repr(e))


if __name__ == "__main__":
    test_f4_on_spaces()
