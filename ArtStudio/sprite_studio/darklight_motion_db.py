import json
import os
from typing import Any, Dict, List

FABIUS_STORIES_JSON = r"C:\Users\Usuario\Documents\Codex\2026-10-10\f\darklight-requiem-main\Assets\Darklight\Resources\Darklight\FabiusStories\FabiusStories.json"

# Exact Unity combat & animation contracts extracted from:
# CombatModel.cs, AttackDefinition.cs, DarklightCharacterView.cs, DarklightStoriesBank.cs, DarklightEnemyLucius.cs
MOTION_DATABASE: Dict[str, Dict[str, Any]] = {
    "Idle": {
        "action": "Idle",
        "combat_state": "Neutral",
        "frame_count": 8,
        "duration_ms_per_frame": 350,
        "pivot": [0.5, 0.139344],
        "ground_plane_contract": "Both boots planted on canonical sole line (y_pivot=0.139344)",
        "ppu_options": [136, 272],
        "world_visual_scale": 1.325,
        "biomechanical_phases": [
            "F0-F1: Neutral grounded stance, subtle chest breath rise",
            "F2-F3: Weight settles slightly on back heel, cloak hem sways",
            "F4-F5: Peak breath expansion, shoulders steady, head level",
            "F6-F7: Smooth return to F0 idle loop without foot slide",
        ],
    },
    "Walk": {
        "action": "Walk",
        "combat_state": "Neutral",
        "frame_count": 8,
        "stories_stride_length": 1.4,
        "lucius_ref_speed": 2.3,
        "pivot": [0.5, 0.139344],
        "ground_plane_contract": "Stance foot locked on ground plane; 10-14px natural vertical head bob",
        "biomechanical_phases": [
            "F0: Contact - front heel touches ground, back toe pushes off",
            "F1: Down/Absorb - knee bends, hips drop, cloak trails",
            "F2: Passing - trailing leg swings past planted leg",
            "F3: High/Up - body rises on ball of planted foot",
            "F4: Opposite Contact - other heel strikes forward",
            "F5: Opposite Down - weight transfers cleanly",
            "F6: Opposite Passing - arms swing counter to legs",
            "F7: Opposite High - prepares seamless loop into F0",
        ],
    },
    "StartBrake": {
        "action": "StartBrake",
        "combat_state": "Neutral",
        "frame_count": 8,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F2: Forward torso lean, front knee drive, push-off impulse",
            "F3-F5: Mid-stride acceleration with trailing cloak",
            "F6-F7: Heel-plant deceleration, torso upright, knee absorb",
        ],
    },
    "Turn": {
        "action": "Turn",
        "combat_state": "Neutral",
        "frame_count": 8,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Anticipation hip/shoulder counter-twist",
            "F2-F5: Pivot on ball of lead foot through intermediate facing",
            "F6-F7: Settle into target direction with asymmetric gear preserved",
        ],
    },
    "Dodge": {
        "action": "Dodge",
        "combat_state": "Dodge",
        "frame_count": 8,
        "duration_s": 0.23,
        "cooldown_s": 0.38,
        "invulnerable_window_s": [0.02, 0.19],
        "echo_interval_s": 0.05,
        "vfx_emission_y": 0.12,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0: Low crouch coil before dash",
            "F1-F4: Explosive low-profile horizontal burst (i-frames active 0.02..0.19s)",
            "F5-F6: Front-foot skid deceleration + cloak whip",
            "F7: Recover to balanced combat stance",
        ],
    },
    "Defense": {
        "action": "Defense",
        "combat_state": "Parry",
        "frame_count": 8,
        "guard_duration_s": 0.35,
        "vfx_emission_y": 0.85,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Raise guard arm/blade across chest",
            "F2-F5: Braced wide stance, shoulder angled toward incoming arc",
            "F6-F7: Absorb impact or lower guard cleanly",
        ],
    },
    "Parry": {
        "action": "Parry",
        "combat_state": "Parry",
        "frame_count": 8,
        "duration_s": 0.26,
        "perfect_parry_window_s": 0.14,
        "parry_half_angle_deg": 70.0,
        "counter_window_s": 0.80,
        "vfx_emission_y": 0.85,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Snap-deflect wrist/forearm outward (perfect parry < 0.14s)",
            "F2-F4: Impact shockwave open-chest recoil, spark anchor at chest/guard",
            "F5-F7: Coiled counter-ready posture (counter window 0.80s)",
        ],
    },
    "Hurt": {
        "action": "Hurt",
        "combat_state": "Hurt",
        "frame_count": 8,
        "duration_s": 0.18,
        "post_hit_invincibility_s": 0.28,
        "vfx_emission_y": 0.85,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F2: Sharp upper-torso snap back from hit normal",
            "F3-F5: Back-foot brace, arms flung slightly wide for balance",
            "F6-F7: Chin tucks back, recover guard",
        ],
    },
    "Dead": {
        "action": "Dead",
        "combat_state": "Dead",
        "frame_count": 8,
        "vfx_emission_y": 0.40,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F2: Stagger backward, knees buckle",
            "F3-F5: Collapse to one knee then torso drop",
            "F6-F7: Grounded fallen silhouette on canonical floor plane",
        ],
    },
    "LightAttack": {
        "action": "LightAttack",
        "combat_state": "Attack",
        "strike_kind": "Light",
        "hit_shape": "Sector",
        "frame_count": 8,
        "startup_s": 0.12,
        "active_s": 0.10,
        "recovery_s": 0.22,
        "range": 1.6,
        "angle_deg": 110.0,
        "hitstop_s": 0.035,
        "vfx_emission_offset": "facing * 0.45f",
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Startup (0.12s) — shoulder coil, weapon/fist draws back",
            "F2-F3: Active snap (0.10s) — hip rotates into fast forward slash/jab",
            "F4-F5: Peak extension + contact burst (y=0.65f)",
            "F6-F7: Recovery (0.22s, chainable after 35%) — return to ready stance",
        ],
    },
    "HeavyAttack": {
        "action": "HeavyAttack",
        "combat_state": "Attack",
        "strike_kind": "Heavy",
        "hit_shape": "Sweep",
        "frame_count": 8,
        "startup_s": 0.16,
        "active_s": 0.14,
        "recovery_s": 0.24,
        "charge_s": 0.45,
        "vfx_emission_offset": "facing * 0.45f",
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F2: Deep anticipation windup, rear weight load",
            "F3-F4: Heavy torso torque + wide sweeping arc",
            "F5: Grounded impact follow-through",
            "F6-F7: Deliberate recovery back to stance",
        ],
    },
    "Combo": {
        "action": "Combo",
        "combat_state": "Attack",
        "strike_kind": "Light->Heavy",
        "frame_count": 8,
        "combo_window_s": 0.55,
        "pause_branch_window_s": [0.18, 0.55],
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Cross-body follow-up from previous recovery",
            "F2-F4: Reverse-angle slash/strike stepping forward",
            "F5-F7: High-momentum finisher + stance reset",
        ],
    },
    "AerialAttack": {
        "action": "AerialAttack",
        "combat_state": "Attack",
        "strike_kind": "Aerial",
        "frame_count": 8,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Jump tuck / airborne windup",
            "F2-F4: Downward/forward airborne cleave",
            "F5-F7: Landing knee absorb on canonical ground line",
        ],
    },
    "RajadaArcana": {
        "action": "RajadaArcana",
        "combat_state": "Attack",
        "strike_kind": "Skill",
        "hit_shape": "Thrust",
        "frame_count": 8,
        "startup_s": 0.12,
        "active_s": 0.10,
        "recovery_s": 0.22,
        "emission_anchor": "hand_open_palm + facing * 0.45f",
        "vfx_contract": "Separate Linhas Temporais emerald projectile/beam; bare open palm without weapon",
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0: Ready idle-combat stance facing direction, bare open hands, both boots planted",
            "F1: Anticipation — rear foot plants, torso twists back slightly, right palm gathers energy near hip",
            "F2: Charge — front knee bends, chest opens, right elbow draws back",
            "F3: Launch start — hip snaps forward, right arm begins thrusting toward direction",
            "F4: Peak emission — right arm fully extended forward, open bare palm aimed at target, front foot planted",
            "F5: Recoil/Follow-through — cloak billows backward from arcane impulse, arm steady",
            "F6: Arm retraction — elbow bends back toward guard, weight centers",
            "F7: Recovery — upright balanced stance matching F0 for clean loop",
        ],
    },
    "Transformation": {
        "action": "Transformation",
        "combat_state": "Skill",
        "frame_count": 8,
        "lucius_duration_s": 4.2,
        "release_progress": 0.52,
        "pivot": [0.5, 0.139344],
        "biomechanical_phases": [
            "F0-F1: Head bows / eyes close, initial energy tendrils rise",
            "F2-F3: Surge — cloak flares, ground sigil ignites",
            "F4-F5: Peak release (progress >= 0.52) — levitation or planted-blade eruption, eye/hair shift",
            "F6-F7: Landing / stabilization in transformed form",
        ],
    },
}


class DarklightMotionDB:
    """
    Specialized DARKLIGHT: REQUIEM Motion Database built from Unity C# contracts
    and canonical animation manifests.
    """

    def __init__(self):
        self.motions = MOTION_DATABASE

    def query(self, action: str, weapon: str = "PunhosArcanos", direction: str = "E") -> Dict[str, Any]:
        key = (action or "Idle").strip()
        # fuzzy match common aliases
        aliases = {
            "walk": "Walk",
            "idle": "Idle",
            "rajada": "RajadaArcana",
            "rajadaarcana": "RajadaArcana",
            "arcane": "RajadaArcana",
            "parry": "Parry",
            "dodge": "Dodge",
            "esquiva": "Dodge",
            "defesa": "Defense",
            "light": "LightAttack",
            "heavy": "HeavyAttack",
            "katana": "LightAttack",
            "combo": "Combo",
            "hurt": "Hurt",
            "dead": "Dead",
            "transform": "Transformation",
        }
        norm = aliases.get(key.lower(), key)
        entry = self.motions.get(norm, self.motions["LightAttack"])
        return {
            **entry,
            "requested_action": action,
            "weapon": weapon,
            "direction": direction,
            "fabius_stories_manifest_exists": os.path.exists(FABIUS_STORIES_JSON),
        }
