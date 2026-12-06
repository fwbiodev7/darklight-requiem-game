import os
import sys
import json
import time

sys.path.append(r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio\engine")
from gradio_infer import upload_to_gradio, call_gradio_infer

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
OUT_DIR = os.path.join(BASE, "benchmark_02_8frames_raw")
os.makedirs(OUT_DIR, exist_ok=True)

REF_WHITE = os.path.join(BASE, "benchmark_02_f4_tests", "loki_idle_e_white512.png")
HOST = "black-forest-labs-flux-1-kontext-dev.hf.space"

BASE_IDENTITY = (
    "Keep the character strictly facing RIGHT (East profile, looking toward the right edge of the image). "
    "Preserve 100% of his exact face, green eyes, messy dark brown hair, large curved golden horns, ornate golden circlet, "
    "dark scarf, dark charcoal cargo pants with belt, strapped boots, golden rune bracers, and dark green-black gold-veined cape "
    "in crisp dark-outlined 2D pixel art on a pure solid white background. Empty bare hands holding nothing. "
)

FRAMES = [
    (0, 101, "Edit pose to an arcane combat-ready stance facing right: knees slightly bent, feet shoulder-width apart planted on the ground, front right hand raised chest-high with open palm facing forward, left hand poised near waist, cape resting naturally."),
    (1, 102, "Edit pose to combat anticipation facing right: weight shifted back onto the rear left leg, torso coiled slightly back, right arm drawn back near the shoulder with open hand, cape swinging slightly forward from recoil."),
    (2, 103, "Edit pose to energy concentration facing right: low grounded stance, knees bent, right hand brought near the chest with fingers slightly curved inward gathering energy, left hand steadying nearby, cape draped low."),
    (3, 104, "Edit pose to pre-launch windup facing right: torso and hips twisting forward toward the right, front leg stepping forward, right elbow cocked back beside the ribs ready to thrust forward, cape beginning to flare behind."),
    (4, 112, "Edit pose to full forward blast release facing right: deep forward lunge with weight on bent front leg planted flat on the ground, back leg extended behind, right arm FULLY EXTENDED straight horizontally toward the right edge with flat open palm facing right, left arm pulled back, cape billowing dramatically to the left."),
    (5, 106, "Edit pose to follow-through recoil facing right: strong forward lunge settling, right arm still extended forward slightly relaxed after release, torso leaning forward, cape swept high and billowing behind to the left."),
    (6, 107, "Edit pose to combat recovery facing right: stepping back to upright balance, front knee straightening, right arm drawing halfway back toward chest, cape settling downward behind him."),
    (7, 109, "Edit pose to returning to combat guard facing right: balanced upright stance, feet grounded, right hand lowering smoothly back to ready guard position, cape hanging naturally."),
]

def main():
    rp = upload_to_gradio(HOST, REF_WHITE)
    file_obj = {"path": rp, "meta": {"_type": "gradio.FileData"}}
    logs = []
    for idx, seed, pose_desc in FRAMES:
        out_p = os.path.join(OUT_DIR, f"b02_f{idx}_raw.png")
        if os.path.exists(out_p) and os.path.getsize(out_p) > 5000:
            print(f"F{idx}: already exists, skipping")
            logs.append({"frame": idx, "status": "cached", "path": out_p})
            continue
        prompt = BASE_IDENTITY + pose_desc
        t0 = time.time()
        try:
            res = call_gradio_infer(HOST, [file_obj, prompt, seed, False, 2.5, 18], out_p)
            elapsed = round(time.time() - t0, 2)
            print(f"F{idx} (seed={seed}, {elapsed}s):", res)
            logs.append({"frame": idx, "seed": seed, "elapsed_s": elapsed, "result": res})
            if not res.get("ok"):
                print(f"Stopping at F{idx} due to error/quota.")
                break
        except Exception as e:
            print(f"F{idx} exception:", repr(e))
            logs.append({"frame": idx, "seed": seed, "error": repr(e)})
            break

    with open(os.path.join(OUT_DIR, "generation_log.json"), "w", encoding="utf-8") as f:
        json.dump(logs, f, indent=2)

if __name__ == "__main__":
    main()
