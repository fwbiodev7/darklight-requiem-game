import os
import hashlib
from pathlib import Path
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

    rules.extend([
        "SKILL Sprite Sheet Master: preservar figuras inteiras, fontes e quadros aprovados; jamais montar cabeça, membros ou armas por partes.",
        "SKILL Pixel Perfect QA: PNG RGBA, Point, mipmaps desativados, compressão None; nunca instalar o pacote Pixel Perfect legado na URP.",
        "APRENDIZADO: clusters intencionais, rampas coerentes, silhueta legível, sem suavização global; revisar na escala real.",
        "ANIMAÇÃO: distinguir antecipação, ação ativa, continuação e recuperação; validar identidade e transferência de peso visualmente.",
        "MECÂNICA: separar eventos de gameplay da aparência; não inferir alcance, dano ou hitbox definitiva da imagem.",
        "CÂMERA/CUTSCENE: manter câmera de gameplay e estados; propostas de impacto e sinais não alteram runtime automaticamente.",
        "ESTADOS: candidato, revisado visualmente, importado e validado em runtime são distintos."
    ])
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

    a = action.casefold()
    if any(x in a for x in ("caminh", "walk")):
        phases = ["foot A contact", "weight acceptance on A", "passing pose A", "heel lift A", "foot B contact", "weight acceptance on B", "passing pose B", "heel lift B"]
    elif any(x in a for x in ("ataque", "attack", "rajada", "arcana", "combo", "strike")):
        phases = ["ready stance", "anticipation and weight shift", "wind-up", "pre-release", "active strike or release", "follow-through", "recovery", "return to ready stance"]
    elif any(x in a for x in ("idle", "repouso")):
        phases = ["relaxed ready stance with subtle natural breathing, phase " + str(i+1) for i in range(8)]
    else:
        phases = []
    skill_root = Path(__file__).resolve().parents[2] / "Tools" / "Skills"
    skill_names = ["pixel-art-sprite-sheet-master", "darklight-pixel-perfect-qa", "darklight-cinematic-camera", "darklight-cutscene-engineering"]
    skill_sources = []
    for name in skill_names:
        p = skill_root / name / "SKILL.md"
        if p.is_file():
            skill_sources.append({"name":name,"path":"Tools/Skills/"+name+"/SKILL.md","sha256":hashlib.sha256(p.read_bytes()).hexdigest()})
    positive_prompt_prefix += "Complete intact figure, intentional pixel clusters, consistent lighting and silhouette. "
    return {
        "skill_sources": skill_sources,
        "frame_phases": phases,
        "learning_sources": ["https://learn-anything.xyz/art", "https://learn-anything.xyz/design", "https://learn-anything.xyz/programming", "https://lospec.com/pixel-art-tutorials", "https://gameprogrammingpatterns.com/", "https://docs.unity.cn/6000.6/Documentation/Manual/texture-type-sprite.html"],
        "character_id": character_id,
        "action": action,
        "direction": direction,
        "task_type": task_type,
        "applied_rules": rules,
        "recommended_prompt_prefix": positive_prompt_prefix,
        "unity_contract": {"cell1x": 488, "ppu1x": 136, "cell2x": 976, "ppu2x": 272, "pivot": [0.5, 0.139344]},
    }
