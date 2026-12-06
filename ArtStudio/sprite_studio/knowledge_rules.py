import os
from typing import Dict, Any, List


def retrieve_rules_for_task(character_id: str, action: str, direction: str, task_type: str = "sprite_gen") -> Dict[str, Any]:
    """
    Knowledge Core 2.0: Active rule & prompt retrieval engine.
    Automatically pulls validated rules from Art Bible, Animation Study, and Experiments.
    """
    rules: List[str] = [
        "PIXEL ART: FilterMode.Point, mipmapCount=1, contornos escuros definidos (#120E0B-#28201C), sem blur global.",
        "IDENTIDADE: Rosto, cabelo, idade, altura e proporções (~4.5-5 cabeças) permanecem constantes.",
        "DIREÇÃO: 8 direções reais (S, SW, W, NW, N, NE, E, SE). Nunca espelhar assimetrias.",
        "NORMALIZAÇÃO: Usar UMA escala uniforme por folha (preservar oscilação natural de quadril/cabeça) e travar apenas plano do pé (y=420/840).",
        "PROMPTING FLUX.1-KONTEXT: Usar apenas formulações POSITIVAS ('empty bare hands, open palm'). Nunca escrever 'NO sword' ou 'NO magic'.",
    ]

    if "loki" in character_id.lower():
        rules.append("ULTIMATE LOKI: Chifres dourados grandes no diadema, olhos verdes, capa preta/verde-escura com veios dourados, braceletes com runas, calça cargo carvão.")
        if "arcane" in action.lower() or "rajada" in action.lower():
            rules.append("PUNHOS ARCANOS: Mãos vazias sem arma física. Separar Corpo (A), FX da Mão (B) e Projétil Linhas Temporais (C).")
            rules.append("VFX LINHAS TEMPORAIS: 4 filamentos orgânicos ramificados, núcleo branco-esverdeado em 3 camadas e dissipação gradual na cauda.")

    if task_type == "skin_transfer":
        rules.append("SKIN TRANSFER: Preservar zona de cabeça/rosto/cabelo/altura do Fabius; transferir apenas vestimenta, capa, acessórios e paleta.")
        rules.append("ANTI-RECOLORAÇÃO: Não usar simples recoloração RGB como substituto de redesign de roupas/acessórios.")

    positive_prompt_prefix = (
        f"Keep the character strictly facing {direction} direction. "
        "Preserve exact face, hair volume, proportions and height in crisp dark-outlined 2D pixel art on a pure solid white background. "
    )
    if "arcane" in action.lower() or "rajada" in action.lower():
        positive_prompt_prefix += "Empty bare hands, open conjuring palm. "

    return {
        "character_id": character_id,
        "action": action,
        "direction": direction,
        "task_type": task_type,
        "applied_rules": rules,
        "recommended_prompt_prefix": positive_prompt_prefix,
        "unity_contract": {"cell1x": 488, "ppu1x": 136, "cell2x": 976, "ppu2x": 272, "pivot": [0.5, 0.139344]},
    }
