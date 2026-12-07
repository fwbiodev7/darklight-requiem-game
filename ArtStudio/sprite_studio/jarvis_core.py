import os
from typing import Dict, Any

from knowledge_rules import retrieve_rules_for_task
from model_manager import ModelManager
from anatomical_engine import AnatomicalEngine
from persistent_engine import PersistentServerEngine
from jarvis_vision import JarvisVisionEngine
from jarvis_intelligent_gen import select_strategy, estimate_production_time


class JarvisCore:
    """
    P6 — Central JARVIS CORE Orchestrator connecting:
      CreativeIntelligence, KnowledgeEngine, ProductionPlanner, ModelManager,
      PersistentEngine, AnatomicalEngine, VisionEngine, QualityEngine, ExportEngine.
    """
    def __init__(self, work_dir: str):
        self.work_dir = work_dir
        self.models = ModelManager()
        self.anatomy = AnatomicalEngine()
        self.persistent = PersistentServerEngine()
        self.vision = JarvisVisionEngine()

    def plan_production(self, character_id: str, action: str, direction: str, arsenal: str = "PunhosArcanos", prefer_speed: bool = False) -> Dict[str, Any]:
        kc = retrieve_rules_for_task(character_id, action, direction, "sprite_gen")
        strategy = select_strategy(action, speed_priority=prefer_speed)
        model = self.models.select_for_task(action, prefer_speed=prefer_speed)
        anatomy_plan = self.anatomy.plan_animation(action, direction, arsenal)
        time_est = estimate_production_time(strategy, num_frames=8, expected_regen=4)

        return {
            "controller": "JARVIS_CORE_5.0",
            "character_id": character_id,
            "strategy": strategy,
            "selected_model": model,
            "time_estimate": time_est,
            "anatomy_plan": anatomy_plan,
            "knowledge_rules": kc,
            "server_healthy": self.persistent.is_healthy(),
        }
