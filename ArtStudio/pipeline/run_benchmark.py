import os
import json
import shutil
from PIL import Image

from postprocess_and_normalize import normalize_sheet
from approach_c_hybrid import reorder_and_clean_approach_b_for_c
from art_studio_audit import audit_spritesheet
from preview_generator import build_approach_previews

BASE = r"C:\Users\Usuario\.gemini\antigravity\scratch\darklight_art_studio"
ARTIFACTS = r"C:\Users\Usuario\.gemini\antigravity\brain\80236741-3ce0-4ba1-85b5-3811696c77da"
TECH_STAB = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\tech-stab-20261201"
ART_WT = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\art-studio-benchmark\ArtStudio"

RAW_B_JPG = os.path.join(ARTIFACTS, "approach_b_raw_1796588234953.jpg")
REF_IDLE_976 = os.path.join(BASE, "references", "loki_idle_e_976.png")
CODEX_WALK_E = os.path.join(TECH_STAB, r"Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStoriesV3_UltimateLoki_Walk_E.png")
MAP_BG = os.path.join(BASE, "references", "darklight_map01_bg.png")

os.makedirs(os.path.join(BASE, "raw"), exist_ok=True)
os.makedirs(os.path.join(BASE, "outputs"), exist_ok=True)
os.makedirs(os.path.join(BASE, "previews"), exist_ok=True)
os.makedirs(os.path.join(BASE, "audit"), exist_ok=True)

# 1. Process Approach B (Raw Pose-Guided, normalized cleanly without recoloring)
b_dir = os.path.join(BASE, "outputs", "approach_b")
b_paths = normalize_sheet(RAW_B_JPG, b_dir, "approach_b", target_idle_h_2x=581, add_magic=False)
b_audit = audit_spritesheet(b_paths["2x_nomagic"], REF_IDLE_976, os.path.join(BASE, "audit", "audit_approach_b.json"))
build_approach_previews(b_paths["2x_nomagic"], REF_IDLE_976, CODEX_WALK_E, MAP_BG, os.path.join(BASE, "previews", "approach_b"), "Approach_B")

# 2. Process Approach C (Hybrid Studio Pipeline: tint-corrected + normalized + no-magic & with-magic)
raw_c_png = os.path.join(BASE, "raw", "approach_c_clean_raw.png")
reorder_and_clean_approach_b_for_c(RAW_B_JPG, raw_c_png)
c_dir = os.path.join(BASE, "outputs", "approach_c")
c_paths = normalize_sheet(raw_c_png, c_dir, "FabiusStoriesV3_UltimateLoki_ArcaneWalk_E", target_idle_h_2x=581, add_magic=True)

c_audit_nomagic = audit_spritesheet(c_paths["2x_nomagic"], REF_IDLE_976, os.path.join(BASE, "audit", "audit_approach_c_nomagic.json"))
c_audit_magic = audit_spritesheet(c_paths["2x_magic"], REF_IDLE_976, os.path.join(BASE, "audit", "audit_approach_c_magic.json"))

build_approach_previews(c_paths["2x_nomagic"], REF_IDLE_976, CODEX_WALK_E, MAP_BG, os.path.join(BASE, "previews", "approach_c_nomagic"), "Approach_C_NoMagic")
build_approach_previews(c_paths["2x_magic"], REF_IDLE_976, CODEX_WALK_E, MAP_BG, os.path.join(BASE, "previews", "approach_c_magic"), "Approach_C_Magic")

# 3. Also audit Codex Walk_E (sword walk) for objective numerical comparison
codex_audit = audit_spritesheet(CODEX_WALK_E, REF_IDLE_976, os.path.join(BASE, "audit", "audit_codex_walk_e.json"))

# 4. Copy key deliverables into Artifact Directory & Isolated Worktree
deliverables_to_artifacts = [
    (b_paths["1x_nomagic"], "approach_b_spritesheet_1x.png"),
    (os.path.join(BASE, "previews", "approach_b", "Approach_B_loop_game_scale.gif"), "approach_b_loop_game.gif"),
    (os.path.join(BASE, "previews", "approach_b", "Approach_B_vs_codex_side_by_side.gif"), "approach_b_vs_codex.gif"),
    (c_paths["1x_nomagic"], "approach_c_nomagic_spritesheet_1x.png"),
    (c_paths["1x_magic"], "approach_c_magic_spritesheet_1x.png"),
    (os.path.join(BASE, "previews", "approach_c_magic", "Approach_C_Magic_loop_game_scale.gif"), "approach_c_magic_loop_game.gif"),
    (os.path.join(BASE, "previews", "approach_c_magic", "Approach_C_Magic_zoom_anatomy.gif"), "approach_c_magic_zoom_anatomy.gif"),
    (os.path.join(BASE, "previews", "approach_c_magic", "Approach_C_Magic_on_darklight_map.gif"), "approach_c_magic_on_map.gif"),
    (os.path.join(BASE, "previews", "approach_c_magic", "Approach_C_Magic_horizontal_scroll_test.gif"), "approach_c_magic_scroll_test.gif"),
    (os.path.join(BASE, "previews", "approach_c_magic", "Approach_C_Magic_vs_codex_side_by_side.gif"), "approach_c_magic_vs_codex.gif"),
    (os.path.join(BASE, "previews", "approach_c_nomagic", "Approach_C_NoMagic_loop_1x_488.gif"), "approach_c_nomagic_loop_1x.gif"),
]
for src, dst_name in deliverables_to_artifacts:
    shutil.copy2(src, os.path.join(ARTIFACTS, dst_name))

# Sync scripts, outputs, previews, and audits into isolated git worktree ArtStudio/
if os.path.exists(ART_WT):
    for sub in ["pipeline", "benchmark_01_loki_arcane_walk_e/approach_b", "benchmark_01_loki_arcane_walk_e/approach_c", "benchmark_01_loki_arcane_walk_e/previews", "benchmark_01_loki_arcane_walk_e/audit"]:
        os.makedirs(os.path.join(ART_WT, sub), exist_ok=True)
    for pyf in ["extract_references.py", "pose_guide_generator.py", "postprocess_and_normalize.py", "approach_c_hybrid.py", "art_studio_audit.py", "preview_generator.py", "run_benchmark.py"]:
        shutil.copy2(os.path.join(BASE, pyf), os.path.join(ART_WT, "pipeline", pyf))
    shutil.copytree(b_dir, os.path.join(ART_WT, "benchmark_01_loki_arcane_walk_e", "approach_b"), dirs_exist_ok=True)
    shutil.copytree(c_dir, os.path.join(ART_WT, "benchmark_01_loki_arcane_walk_e", "approach_c"), dirs_exist_ok=True)
    shutil.copytree(os.path.join(BASE, "previews"), os.path.join(ART_WT, "benchmark_01_loki_arcane_walk_e", "previews"), dirs_exist_ok=True)
    shutil.copytree(os.path.join(BASE, "audit"), os.path.join(ART_WT, "benchmark_01_loki_arcane_walk_e", "audit"), dirs_exist_ok=True)

summary = {
    "codex_walk_e": {k: codex_audit[k] for k in ["height_min", "height_max", "height_delta_vs_idle_pct", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence", "half_cycle_lower_body_iou"]},
    "approach_b": {k: b_audit[k] for k in ["height_min", "height_max", "height_delta_vs_idle_pct", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence", "half_cycle_lower_body_iou"]},
    "approach_c_nomagic": {k: c_audit_nomagic[k] for k in ["height_min", "height_max", "height_delta_vs_idle_pct", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence", "half_cycle_lower_body_iou"]},
    "approach_c_magic": {k: c_audit_magic[k] for k in ["height_min", "height_max", "height_delta_vs_idle_pct", "natural_bob_range_px", "foot_vertical_jitter_px", "pelvis_x_jitter_px", "avg_semi_transparent_ratio", "avg_palette_adherence", "half_cycle_lower_body_iou"]},
}
print(json.dumps(summary, indent=2))
