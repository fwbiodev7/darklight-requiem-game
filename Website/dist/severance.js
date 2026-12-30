/* DARKLIGHT: SEVERANCE — Website Evolution 2.0 ("A Fenda da Ruptura") */
(() => {
  "use strict";

  const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  // 1. Scroll rift progress bar
  const bar = document.querySelector(".rift-progress > i");
  if (bar) {
    const updateProgress = () => {
      const max = document.documentElement.scrollHeight - window.innerHeight;
      const pct = max > 0 ? Math.min(100, Math.max(0, (window.scrollY / max) * 100)) : 0;
      bar.style.width = pct.toFixed(2) + "%";
    };
    window.addEventListener("scroll", updateProgress, { passive: true });
    window.addEventListener("resize", updateProgress, { passive: true });
    updateProgress();
  }

  // 2. Hero pixel-aligned rain & embers canvas (pauses offscreen, hidden tab, or reduced motion)
  const canvas = document.getElementById("rift-canvas");
  if (canvas && !reduced) {
    const ctx = canvas.getContext("2d");
    let width = 0, height = 0, raf = 0, inView = true, visible = !document.hidden;
    const drops = Array.from({ length: 42 }, (_, i) => ({
      x: (i * 97) % 1000,
      y: (i * 53) % 600,
      speed: 2.2 + (i % 5) * 0.55,
      len: 10 + (i % 4) * 4,
      ember: i % 9 === 0
    }));

    const resize = () => {
      width = canvas.clientWidth;
      height = canvas.clientHeight;
      canvas.width = width;
      canvas.height = height;
    };

    const stop = () => {
      if (raf) {
        cancelAnimationFrame(raf);
        raf = 0;
      }
    };

    const tick = () => {
      if (!inView || !visible || !ctx) {
        raf = 0;
        return;
      }
      ctx.clearRect(0, 0, width, height);
      for (const d of drops) {
        if (d.ember) {
          d.y -= d.speed * 0.25;
          d.x += 0.2;
          if (d.y < -8) { d.y = height + 8; d.x = Math.random() * width; }
          ctx.fillStyle = "rgba(224,66,76,0.55)";
          ctx.fillRect(Math.round(d.x), Math.round(d.y), 2, 2);
        } else {
          d.y += d.speed * 3.1;
          d.x -= d.speed * 0.85;
          if (d.y > height + 16 || d.x < -16) {
            d.y = -12;
            d.x = Math.random() * (width + 180);
          }
          ctx.strokeStyle = "rgba(198,210,228,0.22)";
          ctx.lineWidth = 1;
          ctx.beginPath();
          ctx.moveTo(Math.round(d.x), Math.round(d.y));
          ctx.lineTo(Math.round(d.x - 3), Math.round(d.y + d.len));
          ctx.stroke();
        }
      }
      raf = requestAnimationFrame(tick);
    };

    const sync = () => {
      if (inView && visible && !raf) raf = requestAnimationFrame(tick);
      else if ((!inView || !visible) && raf) stop();
    };

    resize();
    window.addEventListener("resize", resize, { passive: true });
    document.addEventListener("visibilitychange", () => { visible = !document.hidden; sync(); });
    if ("IntersectionObserver" in window) {
      new IntersectionObserver((entries) => {
        inView = entries.some((e) => e.isIntersecting);
        sync();
      }).observe(canvas);
    }
    sync();
  }

  // 3. Signature diagonal blade-cut comparator
  const stage = document.getElementById("blade-stage");
  const slider = document.getElementById("blade-slider");
  const beforeImg = document.getElementById("blade-before");
  const afterImg = document.getElementById("blade-after");
  const leftLabel = document.getElementById("blade-left-label");
  const rightLabel = document.getElementById("blade-right-label");
  const caption = document.getElementById("blade-caption-text");
  const bladeLine = document.getElementById("blade-line-path");

  const modes = {
    thunder: {
      before: "assets/divine066/before-east.gif",
      after: "assets/divine066/after-east-lights-on.gif",
      left: "Antes · Divine 1.0",
      right: "Depois · Trovoada 2.0",
      text: "Captura real da Unity (30 Hz): impacto dourado, luzes de contato e faíscas sincronizadas ao tick de dano."
    },
    lights: {
      before: "assets/divine066/after-east-lights-off.gif",
      after: "assets/divine066/after-east-lights-on.gif",
      left: "Luzes desligadas",
      right: "Luzes ligadas",
      text: "Mesma animação da Trovoada 2.0 comparada com iluminação reativa desligada e ligada."
    },
    hud: {
      before: "assets/divine066/mobile-wide-107.png",
      after: "assets/divine066/mobile-wide-108.png",
      left: "Android 107 · 1600×720",
      right: "Android 108+ · Corrigido",
      text: "Regressão real de tela larga: pausa e mapa alinhados à borda do HUD 16:9, fora do minimapa."
    }
  };

  const applyCut = (val) => {
    const pct = Math.max(4, Math.min(96, Number(val)));
    if (!stage) return;
    stage.style.setProperty("--cut", pct + "%");
    if (bladeLine) {
      const topX = pct + 9;
      const botX = pct - 9;
      bladeLine.setAttribute("x1", topX.toFixed(2));
      bladeLine.setAttribute("x2", botX.toFixed(2));
    }
    if (slider) slider.setAttribute("aria-valuenow", String(Math.round(pct)));
  };

  if (slider) {
    slider.addEventListener("input", (e) => applyCut(e.target.value));
    applyCut(slider.value || 50);
  }

  document.querySelectorAll(".blade-tab").forEach((btn) => {
    btn.addEventListener("click", () => {
      const m = modes[btn.dataset.bladeMode];
      if (!m) return;
      document.querySelectorAll(".blade-tab").forEach((b) => {
        b.classList.toggle("active", b === btn);
        b.setAttribute("aria-pressed", String(b === btn));
      });
      if (beforeImg) { beforeImg.src = m.before; beforeImg.alt = m.left; }
      if (afterImg) { afterImg.src = m.after; afterImg.alt = m.right; }
      if (leftLabel) leftLabel.textContent = m.left;
      if (rightLabel) rightLabel.textContent = m.right;
      if (caption) caption.textContent = m.text;
    });
  });

  // 4. Optional game ambient audio (NO autoplay)
  const audioBtn = document.getElementById("sev-audio-toggle");
  const audioEl = document.getElementById("sev-ambient-audio");
  const film = document.getElementById("severance-film");
  if (film && audioEl && audioBtn) {
    film.addEventListener("play", () => {
      audioEl.pause();
      audioBtn.setAttribute("aria-pressed", "false");
      audioBtn.textContent = "Vento do vale · desligado";
    });
    audioEl.addEventListener("play", () => film.pause());
  }
  if (audioBtn && audioEl) {
    audioEl.volume = 0.28;
    audioBtn.addEventListener("click", async () => {
      if (audioEl.paused) {
        try {
          await audioEl.play();
          audioBtn.setAttribute("aria-pressed", "true");
          audioBtn.textContent = "Vento do vale · ligado";
        } catch {
          audioBtn.textContent = "Áudio indisponível";
        }
      } else {
        audioEl.pause();
        audioBtn.setAttribute("aria-pressed", "false");
        audioBtn.textContent = "Vento do vale · desligado";
      }
    });
  }

  // 5. Press / Branding Kit 1.0 switcher
  const kitImg = document.getElementById("kit-preview-img");
  const kitWrap = document.getElementById("kit-preview-wrap");
  const kitAssets = {
    main: { src: "assets/darklight-logo-pixel.png", alt: "Logo principal Darklight: Severance", light: false },
    compact: { src: "assets/darklight-wordmark-compact.png", alt: "Wordmark compacto Darklight: Severance", light: false },
    emblem: { src: "assets/severance-emblem.png", alt: "Emblema da espada partida Severance", light: false },
    white: { src: "assets/logo-mono-white.png", alt: "Logo monocromática branca", light: false },
    black: { src: "assets/logo-mono-black.png", alt: "Logo monocromática preta", light: true }
  };
  document.querySelectorAll(".kit-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      const a = kitAssets[btn.dataset.kit];
      if (!a || !kitImg || !kitWrap) return;
      document.querySelectorAll(".kit-btn").forEach((b) => {
        b.classList.toggle("active", b === btn);
        b.setAttribute("aria-pressed", String(b === btn));
      });
      kitImg.src = a.src;
      kitImg.alt = a.alt;
      kitWrap.classList.toggle("light", a.light);
    });
  });

  // 6. Copy SHA-256 buttons (active only when a real hash is present)
  document.querySelectorAll(".copy-hash").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const hash = btn.dataset.hash;
      if (!hash) return;
      try {
        await navigator.clipboard.writeText(hash);
        const orig = btn.textContent;
        btn.textContent = "SHA-256 copiado";
        setTimeout(() => { btn.textContent = orig; }, 1600);
      } catch {
        btn.textContent = "Selecione manualmente";
      }
    });
  });
})();
