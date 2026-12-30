"use strict";
const header = document.querySelector("header");
const nav = document.getElementById("nav"), menu = document.getElementById("menu-toggle");
const closeMenu = (restoreFocus = false) => {
  const wasOpen = nav.classList.contains("open");
  nav.classList.remove("open"); menu.setAttribute("aria-expanded", "false");
  if (wasOpen && restoreFocus) menu.focus();
};
menu.addEventListener("click", () => { const isOpen = nav.classList.toggle("open"); menu.setAttribute("aria-expanded", String(isOpen)); });
nav.querySelectorAll("a").forEach(a => a.addEventListener("click", () => closeMenu()));
document.addEventListener("click", e => { if (!header.contains(e.target)) closeMenu(); });
window.matchMedia("(min-width: 961px)").addEventListener("change", () => closeMenu());
window.addEventListener("scroll", () => { header.classList.toggle("scrolled", window.scrollY > 24); }, { passive: true });

const modal = document.getElementById("lightbox"), modalImage = document.getElementById("lightbox-image"), modalTitle = document.getElementById("lightbox-title");
let previousFocus = null;
document.querySelectorAll("[data-zoom]").forEach(btn => btn.addEventListener("click", () => {
  previousFocus = btn;
  const img = btn.querySelector("img");
  modalImage.src = img.currentSrc || img.src;
  modalImage.alt = img.alt;
  modalTitle.textContent = btn.dataset.caption || img.alt;
  modal.classList.toggle("poster-view", img.hasAttribute("data-poster"));
  if (typeof modal.showModal === "function") modal.showModal();
}));
document.getElementById("lightbox-close").addEventListener("click", () => modal.close());
modal.addEventListener("click", e => { if (e.target === modal) modal.close(); });
modal.addEventListener("close", () => { modalImage.removeAttribute("src"); previousFocus?.focus(); });
document.addEventListener("keydown", e => { if (e.key === "Escape") closeMenu(true); });

if ("IntersectionObserver" in window && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
  const io = new IntersectionObserver(entries => {
    entries.forEach(en => { if (en.isIntersecting) { en.target.classList.add("in"); io.unobserve(en.target); } });
  }, { threshold: 0.12 });
  document.querySelectorAll(".reveal").forEach(el => io.observe(el));
} else {
  document.querySelectorAll(".reveal").forEach(el => el.classList.add("in"));
}
