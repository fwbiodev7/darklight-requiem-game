import os
import json
import time
import base64
import zipfile
from typing import Dict, Any, List

from knowledge_rules import retrieve_rules_for_task


def load_projects(path: str) -> List[Dict[str, Any]]:
    if os.path.exists(path):
        with open(path, "r", encoding="utf-8") as f:
            return json.load(f)
    default = [
        {
            "id": "proj_loki_rajada",
            "name": "Ultimate Loki — Rajada Arcana (Leste)",
            "character": "ultimate_loki",
            "action": "RajadaArcana",
            "directions": ["E"],
            "animations": ["Conjuração", "Ataques pesados"],
            "description": "Ataque de rajada arcana com Linhas Temporais v2 sem arma física.",
            "step": 6,
            "conceptStatus": "APPROVED (F4 seed 108 — 84/100)",
            "references": ["benchmark_02_f4_tests/f4_real_processed_1x.png"],
            "updatedAt": "2026-12-06 18:50",
        },
        {
            "id": "proj_loki_walk",
            "name": "Ultimate Loki — Caminhada Punhos Arcanos",
            "character": "ultimate_loki",
            "action": "ArcaneWalk",
            "directions": ["E"],
            "animations": ["Caminhada"],
            "description": "Ciclo de caminhada em postura de combate mágico com energia verde discreta.",
            "step": 7,
            "conceptStatus": "IN_REVIEW (v2 — 99.98% paleta)",
            "references": ["outputs/approach_c_v2/FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_1x.png"],
            "updatedAt": "2026-12-06 17:40",
        },
    ]
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(default, f, indent=2, ensure_ascii=False)
    return default


def save_project(path: str, proj: Dict[str, Any]) -> Dict[str, Any]:
    projects = load_projects(path)
    proj["updatedAt"] = time.strftime("%Y-%m-%d %H:%M")
    if not proj.get("id"):
        proj["id"] = f"proj_{int(time.time())}"
    idx = next((i for i, p in enumerate(projects) if p["id"] == proj["id"]), None)
    if idx is not None:
        projects[idx] = proj
    else:
        projects.insert(0, proj)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(projects, f, indent=2, ensure_ascii=False)
    return proj


def save_uploaded_reference(uploads_dir: str, filename: str, data_url: str) -> str:
    os.makedirs(uploads_dir, exist_ok=True)
    safe_name = "".join(c for c in (filename or "ref.png") if c.isalnum() or c in "._-")
    if not safe_name:
        safe_name = f"ref_{int(time.time())}.png"
    out_name = f"{int(time.time())}_{safe_name}"
    out_path = os.path.join(uploads_dir, out_name)

    if "," in data_url:
        b64 = data_url.split(",", 1)[1]
    else:
        b64 = data_url
    with open(out_path, "wb") as f:
        f.write(base64.b64decode(b64))
    return out_path


def parse_creative_command(text: str) -> Dict[str, Any]:
    """
    Deterministic structured command parser backed by Knowledge Core 2.0 & Character Profiles.
    (Not a fake conversational LLM — transparently extracts structured parameters.)
    """
    low = (text or "").lower()
    char_id = "fabius_normal"
    if "loki" in low:
        char_id = "ultimate_loki"
    elif "ruptura" in low:
        char_id = "fabius_ruptura"
    elif "serafim" in low:
        char_id = "serafim_carmesim"
    elif "arconte" in low:
        char_id = "lucius_arconte"
    elif "lucius" in low:
        char_id = "lucius_normal"

    action = "Idle"
    anims = ["Idle"]
    if "caminhada" in low or "andar" in low or "walk" in low:
        action = "ArcaneWalk"
        anims = ["Caminhada"]
    elif "rajada" in low or "magia" in low or "arcana" in low:
        action = "RajadaArcana"
        anims = ["Conjuração", "Ataques pesados"]
    elif "ataque pesado" in low or "espada" in low or "katana" in low:
        action = "KatanaHeavy"
        anims = ["Ataques pesados"]
    elif "ataque" in low or "combo" in low:
        action = "KatanaCombo"
        anims = ["Ataques leves", "Combos"]

    dirs = ["E"]
    if "todas as direções" in low or "todas as direcoes" in low or "8 direções" in low:
        dirs = ["S", "SW", "W", "NW", "N", "NE", "E", "SE"]
    elif "oeste" in low or "esquerda" in low:
        dirs = ["W"]
    elif "norte" in low:
        dirs = ["N"]
    elif "sul" in low:
        dirs = ["S"]

    is_skin = ("skin" in low) or ("inspirad" in low)
    kc = retrieve_rules_for_task(char_id, action, dirs[0], "skin_transfer" if is_skin else "sprite_gen")

    return {
        "parserType": "Deterministic Structured Parser (Knowledge Core 2.0)",
        "character": char_id,
        "action": action,
        "animations": anims,
        "directions": dirs,
        "isSkinCreation": is_skin,
        "preserve": {
            "face": True,
            "hair": True,
            "proportions": True,
            "anatomy": True,
            "originalMovements": ("mantendo" in low or "caminhada" in low),
        },
        "recommendedPrompt": kc["recommended_prompt_prefix"] + text.strip(),
        "appliedRules": kc["applied_rules"],
    }


def create_export_zip(exports_dir: str, base_dir: str, payload: Dict[str, Any]) -> Dict[str, Any]:
    char_id = payload.get("character", "ultimate_loki")
    action = payload.get("action", "RajadaArcana")
    direction = payload.get("direction", "E")
    pkg_name = f"DARKLIGHT_{char_id}_{action}_{direction}"
    pkg_dir = os.path.join(exports_dir, pkg_name)
    os.makedirs(pkg_dir, exist_ok=True)

    manifest = {
        "exportedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
        "character": char_id,
        "action": action,
        "direction": direction,
        "unityTarget": f"FabiusStoriesV3_{char_id}_{action}_{direction}",
        "cell1x": 488, "ppu1x": 136, "cell2x": 976, "ppu2x": 272,
        "pivot": payload.get("pivot", [0.5, 0.139344]),
        "handEmitXY": payload.get("handEmitXY", [350, 267]),
        "hitboxSuggestion": payload.get("hitboxSuggestion", {"x": 280, "y": 210, "w": 160, "h": 110}),
        "autoIntegrateUnity": False,
        "instructionsForCodex": (
            f"1. Copiar spritesheet para Assets/Darklight/Resources/Darklight/FabiusStories/\n"
            f"2. Configurar FilterMode.Point, mipmapCount=1, PPU 136 (1x 488px) ou 272 (2x 976px)\n"
            f"3. Usar pivot [0.5, 0.139344] e ancora de emissao [350, 267] em 1x.\n"
            f"4. Nao sobrescrever assets aprovados sem validacao PlayMode."
        ),
    }

    manifest_path = os.path.join(pkg_dir, "export_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2, ensure_ascii=False)

    readme_path = os.path.join(pkg_dir, "README_IMPLEMENTACAO.md")
    with open(readme_path, "w", encoding="utf-8") as f:
        f.write(f"# {pkg_name}\n\n```text\n{manifest['instructionsForCodex']}\n```\n")

    zip_filename = f"{pkg_name}.zip"
    zip_path = os.path.join(exports_dir, zip_filename)
    include_files = [
        (manifest_path, "export_manifest.json"),
        (readme_path, "README_IMPLEMENTACAO.md"),
        (os.path.join(base_dir, "benchmark_02_f4_tests", "f4_real_processed_1x.png"), "f4_real_processed_1x.png"),
        (os.path.join(base_dir, "benchmark_02_rajada_arcana_v2", "b02_v2_hand_fx_spritesheet.png"), "vfx_hand_fx.png"),
        (os.path.join(base_dir, "benchmark_02_rajada_arcana_v2", "b02_v2_projectile_spritesheet.png"), "vfx_projectile.png"),
    ]
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as zf:
        for src, arcname in include_files:
            if os.path.exists(src):
                zf.write(src, arcname=arcname)

    return {
        "ok": True,
        "exportDir": pkg_dir,
        "zipFile": zip_filename,
        "downloadUrl": f"/api/export/download?file={zip_filename}",
        "manifest": manifest,
    }
