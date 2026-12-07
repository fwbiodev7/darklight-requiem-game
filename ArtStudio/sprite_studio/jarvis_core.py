import os
from typing import Dict, Any, List

from knowledge_rules import retrieve_rules_for_task
from model_manager import ModelManager
from anatomical_engine import AnatomicalEngine
from persistent_engine import PersistentServerEngine
from jarvis_vision import JarvisVisionEngine
from jarvis_intelligent_gen import select_strategy, estimate_production_time
from darklight_visual_dna import DarklightVisualDNA
from darklight_motion_db import DarklightMotionDB


MANDATORY_PROTOCOL_STEPS: List[str] = [
    "1. Interpretar o pedido",
    "2. Identificar o personagem e sua forma (skin vs transformação)",
    "3. Consultar DARKLIGHT Visual DNA",
    "4. Recuperar as referências canônicas corretas",
    "5. Consultar DARKLIGHT Motion Database",
    "6. Analisar a mecânica correspondente no jogo",
    "7. Planejar as poses individualmente (8 quadros)",
    "8. Selecionar o modelo apropriado",
    "9. Gerar os quadros",
    "10. Comparar cada resultado com as referências",
    "11. Identificar problemas anatômicos e artísticos",
    "12. Regenerar seletivamente os quadros problemáticos",
    "13. Validar a sequência completa",
    "14. Normalizar e exportar os assets (aprovação humana obrigatória)",
]


class JarvisCore:
    """
    P6 — Central JARVIS CORE Orchestrator connecting:
      VisualDNA, MotionDB, KnowledgeEngine, ProductionPlanner, ModelManager,
      PersistentEngine, AnatomicalEngine, VisionEngine, QualityEngine, ExportEngine.
    """
    def __init__(self, work_dir: str):
        self.work_dir = work_dir
        self.models = ModelManager()
        self.anatomy = AnatomicalEngine()
        self.persistent = PersistentServerEngine()
        self.vision = JarvisVisionEngine()
        self.visual_dna = DarklightVisualDNA()
        self.motion_db = DarklightMotionDB()

    def plan_production(self, character_id: str, action: str, direction: str, arsenal: str = "PunhosArcanos", prefer_speed: bool = False) -> Dict[str, Any]:
        # Steps 1-8 of mandatory protocol
        dna = self.visual_dna.query(character_id, action, direction, arsenal)
        motion = self.motion_db.query(action, arsenal, direction)
        kc = retrieve_rules_for_task(character_id, action, direction, "sprite_gen")
        if action not in ("ArcaneWalk","RajadaArcana","KatanaAttack"):
            raise ValueError("ACTION_PLAN_NOT_VALIDATED: "+action)
        strategy = "precision"
        model = self.models.select_for_task(action, prefer_speed=prefer_speed)
        anatomy_plan = self.anatomy.plan_animation(action, direction, arsenal)
        seconds=model.get("measured_s_512")
        time_est={"strategy":strategy,"estimated_seconds":round(seconds*8,2) if seconds else None,"basis":"Reported RTX benchmark per individual frame; excludes retries and processing."}

        return {
            "controller": "JARVIS_CORE_5.0",
            "protocol_steps": MANDATORY_PROTOCOL_STEPS,
            "character_id": dna["character"]["id"],
            "is_transformation": dna["character"].get("is_transformation", False),
            "visual_dna": dna,
            "motion_db": motion,
            "strategy": strategy,
            "selected_model": model,
            "time_estimate": time_est,
            "anatomy_plan": anatomy_plan,
            "knowledge_rules": kc,
            "server_healthy": self.persistent.is_healthy(),
            "human_approval_required": True,
        }

    def audit_candidate_identity(self, candidate_path: str, character_id: str, direction: str = "E") -> Dict[str, Any]:
        return self.visual_dna.audit_identity_vs_canonical(candidate_path, character_id, direction)
