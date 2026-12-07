import json
import os
from typing import Any, Dict, List, Optional

DARKLIGHT_RESOURCES = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\darklight-requiem-main\Assets\Darklight\Resources\Darklight"
ARTSTUDIO_REFS = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "references"))
RAW_DNA_PATH = os.path.abspath(os.path.join(os.path.dirname(__file__), "data", "darklight_visual_dna_raw.json"))

# True DARKLIGHT: REQUIEM Character, Skin & Transformation Profiles
# Observed directly from canonical spritesheets and Unity C# contracts.
CHARACTER_PROFILES: Dict[str, Dict[str, Any]] = {
    "fabius_normal": {
        "id": "fabius_normal",
        "name": "Fabius (Normal)",
        "category": "base_character",
        "is_transformation": False,
        "facial_identity": "Young gothic protagonist, fair/peach skin, determined brow, intense crimson-red eyes, tousled dark auburn-brown hair.",
        "hair": "Layered spiky/tousled dark auburn-brown hair framing the face.",
        "skin_tone": "Fair peach-ivory",
        "proportions": {"head_ratio": "1:3.3 chibi-gothic", "world_visual_scale": 1.325, "fallback_bounds_h": 2.63},
        "silhouette": "Fitted dark gothic trench coat with flared split hem, spiked shoulder pads, buckled knee-high boots, katana in right hand.",
        "palette_core": ["#140f12", "#2b1d21", "#5a2a2a", "#a61c24", "#d9c2b2", "#c8ccd4"],
        "weapons": ["Katana", "PunhosArcanos", "MotoAbissal"],
        "magic_fx": "Subtle crimson sparks on heavy/skill strikes; no permanent aura.",
        "perspective_rules": "8 directions (S, SW, W, NW, N, NE, E, SE). Katana held in right hand; never mirror asymmetrically between E and W.",
        "canonical_folder": "FabiusForms20261111",
        "color_mode": "high_detail_darklight",
    },
    "fabius_ruptura": {
        "id": "fabius_ruptura",
        "name": "Fabius — Ruptura",
        "category": "transformation",
        "base_character": "fabius_normal",
        "is_transformation": True,
        "facial_identity": "Same Fabius facial structure; glowing crimson eyes, hair tips ignited in bright crimson-red.",
        "hair": "Dark auburn hair with glowing crimson-red tips.",
        "skin_tone": "Fair peach-ivory lit by crimson rim light",
        "proportions": {"head_ratio": "1:3.3", "world_visual_scale": 1.325, "levitation_in_transition": True},
        "silhouette": "Black gothic coat with glowing crimson X-lacing on chest, red-tipped flared coat hem, spiked crimson shoulder guards, surging black-crimson flame aura and ground magic ring.",
        "palette_core": ["#0d080a", "#3d0c14", "#b81424", "#ff2a3c", "#f2d6c9"],
        "weapons": ["Katana (crimson-infused blade)", "PunhosArcanos"],
        "magic_fx": "Dark smoke + crimson lightning/flame tendrils + glowing crimson ground circle.",
        "perspective_rules": "8 directions; crimson aura wraps behind torso without occluding face or foot ground contact.",
        "canonical_folder": "OfficialTransitions20261114/FabiusRupturaOfficial20261114.png",
        "color_mode": "high_detail_darklight",
    },
    "fabius_serafim_carmesim": {
        "id": "fabius_serafim_carmesim",
        "name": "Fabius — Serafim Carmesim",
        "category": "transformation",
        "base_character": "fabius_normal",
        "is_transformation": True,
        "facial_identity": "Same Fabius face; fierce glowing crimson eyes, crimson-tipped hair.",
        "silhouette": "Ruptura coat + massive twin bat/seraphic crimson-veined membranous wings spanning behind shoulders, glowing crimson katana.",
        "palette_core": ["#0c0608", "#5c0b16", "#d4172b", "#ff5e6c", "#f5dcd0"],
        "weapons": ["Katana (crimson energy edge)"],
        "magic_fx": "Twin crimson veined wings + crimson ground sigil + vertical light pillars on activation.",
        "perspective_rules": "Wings attach symmetrically behind scapulae, angled per 8 directions without hiding arm/sword silhouette.",
        "canonical_folder": "OfficialTransitions20261114/FabiusSerafimOfficial20261114.png",
        "color_mode": "high_detail_darklight",
    },
    "fabius_deus_historias": {
        "id": "fabius_deus_historias",
        "name": "Fabius — Deus das Histórias",
        "category": "transformation",
        "base_character": "fabius_normal",
        "is_transformation": True,
        "facial_identity": "Same Fabius face; radiant emerald-gold temporal eyes, sovereign calm expression.",
        "proportions": {"head_ratio": "1:3.3", "world_visual_scale": 1.325, "stories_stride_length": 1.4},
        "silhouette": "Sovereign dark-emerald and gold-trimmed coat with temporal timeline threads and 24-pose 8-direction blade/aura bank (FabiusStories.png 3904x2928, 488x488 cells).",
        "palette_core": ["#0b1410", "#14452f", "#2ecc71", "#d4af37", "#f0e2d0"],
        "weapons": ["Katana (bladeTip anchored in FabiusStories.json)"],
        "magic_fx": "Emerald-white temporal threads (Linhas Temporais) + afterimage echoes.",
        "perspective_rules": "8 directions, 24 canonical poses (Idle8, Walk8, CutWindup8, Cut8, CutRecover8, Guard8, Charge, etc.).",
        "canonical_folder": "FabiusStories/FabiusStories.png",
        "color_mode": "high_detail_darklight",
    },
    "fabius_ruptura_arcana": {
        "id": "fabius_ruptura_arcana",
        "name": "Fabius — Ruptura Arcana",
        "category": "transformation",
        "base_character": "fabius_normal",
        "is_transformation": True,
        "facial_identity": "Fabius facial identity with arcane crimson-violet intensity.",
        "silhouette": "Ruptura coat infused with arcane runes and fast-dodge afterimage silhouettes.",
        "palette_core": ["#100914", "#4a1230", "#c41e3a", "#9b59b6", "#f2d6c9"],
        "weapons": ["Katana", "PunhosArcanos"],
        "magic_fx": "Arcane rupture bursts + combat echoes.",
        "canonical_folder": "FabiusForms20261111",
        "color_mode": "high_detail_darklight",
    },
    "ultimate_loki": {
        "id": "ultimate_loki",
        "name": "Ultimate Loki (Skin Canônica de Fabius)",
        "category": "skin",
        "base_character": "fabius_normal",
        "is_transformation": False,
        "skin_rule": "Skin modifies authorized outfit/horns/cloak/FX while strictly preserving Fabius's facial identity and anatomical proportions.",
        "facial_identity": "Fabius's fair peach face, sharp focused emerald-green eyes, tousled dark brown hair.",
        "hair": "Dark brown layered hair tucked under golden horned circlet.",
        "skin_tone": "Fair peach-ivory (NOT green skin!)",
        "proportions": {"head_ratio": "1:3.3", "world_visual_scale": 1.325, "cell_options": [488, 976], "ppu_options": [136, 272], "pivot": [0.5, 0.139344]},
        "silhouette": "Curved golden Loki horns on ornate gold headband, dark forest-green & black cloak with glowing golden geometric rune lines, black/gold bracers, dark buckled boots.",
        "palette_core": ["#121413", "#1e2e24", "#d4a838", "#f5d76e", "#28b463", "#f0ccb8"],
        "weapons": ["PunhosArcanos (bare hands / open palm)", "LaminaRunica (green-edged katana)"],
        "magic_fx": "Linhas Temporais: organic branching emerald-green energy threads with white-green 3-layer core and gradual tail dissipation, emitted independently from bare open palm.",
        "perspective_rules": "8 directions (S, SW, W, NW, N, NE, E, SE). Cloak drapes behind shoulders; golden horns curve symmetrically; never mirror asymmetric sword/hand poses.",
        "canonical_folder": ARTSTUDIO_REFS,
        "color_mode": "high_detail_darklight",
    },
    "lucius_normal": {
        "id": "lucius_normal",
        "name": "Lucius (Normal)",
        "category": "boss_character",
        "is_transformation": False,
        "facial_identity": "Pale fair skin, sharp determined brow, piercing bright azure-blue eyes, spiky windswept silver-white hair.",
        "hair": "Spiky silver-ash white hair.",
        "skin_tone": "Pale ivory",
        "proportions": {"head_ratio": "1:3.3", "world_visual_scale": 1.325, "ppu": 214.9709, "walk_ref_speed": 2.3},
        "silhouette": "Black leather gothic trench coat with silver buckles, tattered deep-blue-tipped hem, silver crosses/chains on trousers, strapped boots, greatsword slung diagonally on back with blue ribbon.",
        "palette_core": ["#0f1014", "#262833", "#1438a6", "#2979ff", "#d8dce6", "#e8d8ce"],
        "weapons": ["Sword (SwordHorizontal Sweep 85°, SwordVertical Sector 60°, SwordThrust 35°)"],
        "magic_fx": "Cold abyssal blue sword trails.",
        "perspective_rules": "8 directions (1536x1024, 384x512 cells). Scabbard stays diagonal on back across all 8 views without mirroring.",
        "canonical_folder": "LuciusNormal20261109",
        "color_mode": "high_detail_darklight",
    },
    "lucius_arconte": {
        "id": "lucius_arconte",
        "name": "Lucius — Arconte (Fase 2 <= 60% HP)",
        "category": "transformation",
        "base_character": "lucius_normal",
        "is_transformation": True,
        "facial_identity": "Same Lucius silver hair with neon lime-emerald front streak; eyes shift from blue to glowing emerald-green/white.",
        "silhouette": "Black trench coat with glowing emerald geometric runes on tattered hem, silver crosses, greatsword charged with emerald-black abyssal flames (Color(0.24, 1.0, 0.38, 1.0)).",
        "palette_core": ["#080d0a", "#0f3d1e", "#1fd655", "#7dff8a", "#e2e6ec"],
        "weapons": ["Sword (Arconte emerald-flame greatsword)"],
        "magic_fx": "Blazing green-black abyssal flame aura + emerald ground shockwaves; transformation duration 4.2s.",
        "perspective_rules": "8 directions; Phase 2 speed 2.85 vs 2.30 normal.",
        "canonical_folder": "LuciusArconte20261111",
        "color_mode": "high_detail_darklight",
    },
}


class DarklightVisualDNA:
    """
    Structured Visual DNA library indexing canonical DARKLIGHT: REQUIEM references,
    character/skin/transformation profiles, real color palettes, and perspective rules.
    """

    def __init__(self):
        self.profiles = CHARACTER_PROFILES
        self.raw_catalog: Dict[str, Any] = {}
        if os.path.exists(RAW_DNA_PATH):
            with open(RAW_DNA_PATH, "r", encoding="utf-8") as f:
                self.raw_catalog = json.load(f)

    def get_profile(self, character_id: str) -> Dict[str, Any]:
        cid = (character_id or "ultimate_loki").lower().strip()
        if cid in self.profiles:
            return self.profiles[cid]
        for k, v in self.profiles.items():
            if cid in k or k in cid:
                return v
        return self.profiles["fabius_normal"]

    def find_canonical_refs(self, character_id: str, direction: str = "E", action: str = "Idle", weapon: str = "PunhosArcanos") -> List[str]:
        prof = self.get_profile(character_id)
        refs: List[str] = []
        cid = prof["id"]
        frames_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), "data", "visual_dna_frames"))
        act_low = (action or "idle").lower()
        wp_low = (weapon or "").lower()

        # 1. Individual high-res canonical character ref (never whole sheets)
        if cid == "ultimate_loki" and os.path.isdir(ARTSTUDIO_REFS):
            for fn in ("loki_idle_e_tight512.png", "loki_idle_e_976.png"):
                p = os.path.join(ARTSTUDIO_REFS, fn)
                if os.path.exists(p):
                    refs.append(p)
                    break
            if "katana" in wp_low or "lamina" in wp_low or "espada" in wp_low:
                for fn in ("fabius_stories_CutWindup8_E.png", "fabius_stories_Cut8_E.png"):
                    kp = os.path.join(frames_dir, fn)
                    if os.path.exists(kp):
                        refs.append(kp)
            fx_p = os.path.join(ARTSTUDIO_REFS, "loki_magic_fx_ref.png")
            if ("rajada" in act_low or "magic" in act_low or "arcane" in act_low) and os.path.exists(fx_p):
                refs.append(fx_p)
            return refs

        if cid.startswith("lucius"):
            lp = os.path.join(frames_dir, f"lucius_normal_Idle_{direction.upper()}.png")
            if not os.path.exists(lp):
                lp = os.path.join(frames_dir, "lucius_normal_Idle_E.png")
            if os.path.exists(lp):
                refs.append(lp)

        if cid.startswith("fabius") and os.path.isdir(frames_dir):
            for pose in ("Cut8", "CutWindup8", "Walk8", "Guard8", "Idle8"):
                if pose.lower()[:3] in act_low or pose == "Idle8":
                    fp = os.path.join(frames_dir, f"fabius_stories_{pose}_E.png")
                    if os.path.exists(fp) and fp not in refs:
                        refs.append(fp)

        folder = prof.get("canonical_folder", "")
        if not refs and folder and not os.path.isabs(folder):
            cand = os.path.join(DARKLIGHT_RESOURCES, folder)
            if os.path.isfile(cand):
                refs.append(cand)
            elif os.path.isdir(cand):
                for fn in sorted(os.listdir(cand)):
                    if fn.lower().endswith(".png") and (act_low in fn.lower() or "idle" in fn.lower()):
                        refs.append(os.path.join(cand, fn))
                        if len(refs) >= 3:
                            break
        return refs

    def query(self, character_id: str, action: str = "Idle", direction: str = "E", weapon: str = "PunhosArcanos") -> Dict[str, Any]:
        prof = self.get_profile(character_id)
        refs = self.find_canonical_refs(character_id, direction, action, weapon)
        return {
            "character": prof,
            "direction": direction,
            "action": action,
            "weapon": weapon,
            "canonical_refs": refs,
            "art_style_contract": {
                "style": "High-detail gothic pixel-painted DARKLIGHT style (NOT 16-color Classic limit)",
                "proportions": prof.get("proportions", {}),
                "no_asymmetric_mirroring": True,
                "separate_magic_vfx": True,
                "whole_figures_only": True,
            },
            "prompt_anchor": (
                f"DARKLIGHT: REQUIEM style, {prof['facial_identity']} "
                f"{prof['silhouette']} Facing {direction}. {prof['magic_fx']}"
            ),
        }
