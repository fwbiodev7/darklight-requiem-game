"use strict";
(() => {
  const left = document.getElementById("compare-left"), right = document.getElementById("compare-right");
  if (!left || !right) return;
  function select(mode) {
    const lights = mode === "lights";
    document.querySelectorAll("[data-compare-mode]").forEach(button => {
      const active = button.dataset.compareMode === mode;
      button.classList.toggle("active", active);
      button.setAttribute("aria-pressed", String(active));
    });
    left.src = "assets/divine066/" + (lights ? "after-east-lights-off.gif" : "before-east.gif");
    right.src = "assets/divine066/after-east-lights-on.gif";
    left.alt = lights ? "Trovoada 2.0 com luzes desligadas" : "Ataque original Divine 1.0 capturado na Unity";
    right.alt = "Trovoada 2.0 com luzes ligadas, capturada na Unity";
    document.getElementById("left-label").textContent = lights ? "Luzes desligadas · Trovoada 2.0" : "Antes · Divine 1.0";
    document.getElementById("right-label").textContent = lights ? "Luzes ligadas · Trovoada 2.0" : "Depois · Trovoada 2.0";
    document.getElementById("left-status").textContent = lights ? "Captura Unity 0.6.6 · 30 Hz" : "Gameplay Unity · 28 quadros · 30 Hz";
    document.getElementById("right-status").textContent = "Captura Unity 0.6.6 · 30 Hz";
  }
  document.querySelectorAll("[data-compare-mode]").forEach(button => button.addEventListener("click", () => select(button.dataset.compareMode)));
  select("before");
})();
