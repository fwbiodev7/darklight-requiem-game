from typing import Dict, Any, List

COMBAT_PHASES = {
    "RajadaArcana": [
        "F0: arcane guard stance, balanced weight, open hands poised",
        "F1: body anticipation recoiling slightly back, weight shifted to rear leg",
        "F2: gathering energy near chest, bent knees, fingers curved",
        "F3: torso and hip twisting forward, elbow cocked beside ribs",
        "F4: deep forward lunge on bent front leg, right arm fully extended forward with splayed open palm aimed at target, cape billowing back",
        "F5: follow-through recoil leaning forward, cape swept high",
        "F6: stepping back to recovery, arm drawing halfway back",
        "F7: returning smoothly to balanced arcane combat guard",
    ],
    "ArcaneWalk": [
        "F0: left leg forward heel contact, right leg back push-off, front hand raised in arcane guard",
        "F1: left leg planted absorbing weight (low pelvis), right leg lifting",
        "F2: passing pose, left leg straight support, right knee bent swinging forward",
        "F3: high point, left leg pushing off, right leg reaching forward",
        "F4: right leg forward heel contact, left leg back push-off (alternating stride)",
        "F5: right leg planted absorbing weight (low pelvis), left leg lifting",
        "F6: passing pose, right leg straight support, left knee bent swinging forward",
        "F7: high point, right leg pushing off, left leg reaching forward",
    ],
    "KatanaAttack": [
        "F0: katana ready guard, two-handed grip",
        "F1: windup twisting shoulders back, katana chambered",
        "F2: forward step initiating diagonal slash",
        "F3: active slash arc across target, full weight transfer",
        "F4: impact extension, front knee bent, back leg braced",
        "F5: follow-through blade sweep, cape trailing",
        "F6: recovery pulling blade back toward guard",
        "F7: return to balanced katana stance",
    ],
}


class AnatomicalEngine:
    def plan_animation(self, action: str, direction: str, arsenal: str = "PunhosArcanos") -> Dict[str, Any]:
        phases = COMBAT_PHASES.get(action) or COMBAT_PHASES["RajadaArcana"]
        hand_rule = (
            "empty bare hands, no sword or held weapon"
            if "arcano" in arsenal.lower() or "punho" in arsenal.lower()
            else f"firm anatomical grip on {arsenal}"
        )
        return {
            "action": action,
            "direction": direction,
            "arsenal": arsenal,
            "hand_rule": hand_rule,
            "ground_plane_1x_y": 420,
            "ground_plane_2x_y": 840,
            "preserve_natural_bob": True,
            "whole_figures_only": True,
            "phases": phases,
        }
