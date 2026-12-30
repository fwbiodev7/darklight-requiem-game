"use strict";
(() => {
  const base = new URL("assets/divine066/", document.currentScript.src);
  const left = document.getElementById("compare-left"), right = document.getElementById("compare-right");
  if (!left || !right) return;
  let generation = 0;
  const knownBefore = new URL("before-east.gif", base).href;
  const knownReference = new URL("map-7.png", base).href;
  function loadCapture(image, status, file, token) {
    const probe = new Image();
    probe.onload = () => {
      if (token !== generation) return;
      image.src = probe.src;
      image.alt = "Captura real Unity 0.6.6 · " + file;
      status.textContent = "Captura Unity 0.6.6 · 30 Hz";
      status.classList.remove("pending");
    };
    probe.onerror = () => { /* Preserve the identified earlier capture and its pending state. */ };
    probe.src = new URL(file, base).href;
  }
  function select(mode) {
    const token = ++generation;
    const ls = document.getElementById("left-status"), rs = document.getElementById("right-status");
    document.querySelectorAll("[data-compare-mode]").forEach(button => {
      const active = button.dataset.compareMode === mode;
      button.classList.toggle("active", active);
      button.setAttribute("aria-pressed", String(active));
    });
    left.src = knownBefore; right.src = knownReference;
    left.alt = "Referência original: ataque EAST Divine 1.0 capturado na Unity";
    right.alt = "Referência Windows Divine 1.0; nova captura 0.6.6 aguardada";
    document.getElementById("left-label").textContent = mode === "lights" ? "Luzes desligadas · 0.6.6" : "Antes · Divine 1.0";
    document.getElementById("right-label").textContent = mode === "lights" ? "Luzes ligadas · 0.6.6" : "Depois · Polimento 0.6.6";
    ls.textContent = mode === "lights" ? "Nova captura aguardada · referência anterior abaixo" : "Gameplay Unity · 28 quadros · 30 Hz";
    ls.classList.toggle("pending", mode === "lights");
    rs.textContent = "Nova captura aguardada · referência Windows abaixo";rs.classList.add("pending");
    if (mode === "lights") loadCapture(left, ls, "after-east-lights-off.gif", token);
    loadCapture(right, rs, "after-east-lights-on.gif", token);
  }
  document.querySelectorAll("[data-compare-mode]").forEach(button => button.addEventListener("click", () => select(button.dataset.compareMode)));
  document.querySelectorAll("[data-pending-src]").forEach(image => {
    const probe = new Image();
    probe.onload = () => {
      image.src = probe.src;image.alt = "Esquiva EAST · captura real Unity 0.6.6";
      const status = document.getElementById(image.dataset.statusTarget);
      status.textContent = "Captura Unity 0.6.6 · esquiva EAST · 30 Hz";status.classList.remove("pending");
    };
    probe.onerror = () => {};
    probe.src = image.dataset.pendingSrc;
  });
  select("before");
})();
