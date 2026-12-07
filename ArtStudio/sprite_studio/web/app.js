let STATE = null;
let TAB = 'home';
let ADV_MODE = false;
let WIZ_STEP = 1;
let WIZ = {
  id: 'proj_loki_rajada',
  name: 'Nova Skin DARKLIGHT',
  character: 'ultimate_loki',
  description: '',
  references: [],
  custom: { clothes: 'Traje gótico DARKLIGHT', cape: 'Capa com veios dourados', helm: 'Preservar original', weapons: 'Punhos Arcanos (sem espada)', magic: 'Linhas Temporais verdes' },
  preserve: { face: true, hair: true, proportions: true, anatomy: true, movements: true },
  animations: ['Idle', 'Caminhada', 'Conjuração'],
  directions: ['E'],
};
let ANIM_TIMER = null;
let ANIM_FRAME = 0;
let ANIM_SPEED = 115;
let ANIM_ZOOM = 1;
let ANIM_IMGS = {};

function toast(msg) {
  const t = document.getElementById('toast');
  t.textContent = msg;
  t.classList.remove('hidden');
  setTimeout(() => t.classList.add('hidden'), 3200);
}

async function init() {
  const r = await fetch('/api/state');
  STATE = await r.json();
  document.getElementById('diskPill').textContent = `Espaço Livre: ${STATE.storage.free_gb} GB`;
  if (!localStorage.getItem('dl_tutorial_seen')) {
    document.getElementById('tutorialModal').classList.remove('hidden');
  }
  const requestedProject = new URLSearchParams(location.search).get("project");
  if (requestedProject && (STATE.projects || []).some(p=>p.id===requestedProject)) resumeProject(requestedProject); else render();
}

function openTutorial() { document.getElementById('tutorialModal').classList.remove('hidden'); }
function closeTutorial() {
  localStorage.setItem('dl_tutorial_seen', '1');
  document.getElementById('tutorialModal').classList.add('hidden');
}

function toggleMode() {
  ADV_MODE = !ADV_MODE;
  document.getElementById('modeToggleBtn').textContent = ADV_MODE ? 'Modo: Avançado' : 'Modo: Simples';
  document.getElementById('advNavGroup').classList.toggle('hidden', !ADV_MODE);
  toast(ADV_MODE ? 'Modo Avançado ativado (provedores e parâmetros técnicos visíveis)' : 'Modo Simples ativado');
  render();
}

function nav(tab, btn) {
  TAB = tab;
  if (ANIM_TIMER) { clearInterval(ANIM_TIMER); ANIM_TIMER = null; }
  document.querySelectorAll('.nav-btn').forEach(b => b.classList.remove('active'));
  if (btn) btn.classList.add('active');
  const names = {
    home: 'Início', skin_wizard: 'Criar / Nova Skin', anim_editor: 'Estúdio / Editor de Animações',
    characters: 'Biblioteca / Personagens & Skins', references: 'Biblioteca / Referências & Projetos',
    poses: 'Estúdio / Editor de Poses', vfx: 'Criar / Efeito Visual', production: 'Produção / Fila & Revisão',
    exports: 'Produção / Exportações', providers: 'Avançado / Provedores', knowledge: 'Avançado / Knowledge Core', audit: 'Avançado / Diagnóstico'
  };
  document.getElementById('breadcrumbs').innerHTML = `<span>DARKLIGHT Studio</span> / <b>${names[tab] || tab}</b>`;
  render();
}

function charThumb(id) {
  return `/studio_asset/references/chars/${id}.png`;
}

function render() {
  if (!STATE) return;
  const el = document.getElementById('content');
  if (TAB === 'home') renderHome(el);
  else if (TAB === 'skin_wizard') renderWizard(el);
  else if (TAB === 'characters') renderCharacters(el);
  else if (TAB === 'references') renderReferences(el);
  else if (TAB === 'anim_editor') renderAnimEditor(el);
  else if (TAB === 'poses') renderPoses(el);
  else if (TAB === 'vfx') renderVFX(el);
  else if (TAB === 'production') renderProduction(el);
  else if (TAB === 'exports') renderExports(el);
  else if (TAB === 'providers') renderProviders(el);
  else if (TAB === 'knowledge') renderKnowledge(el);
  else if (TAB === 'audit') renderAudit(el);
}

function startNewSkinWizard(charId = 'ultimate_loki') {
  WIZ = {
    id: 'proj_' + Date.now(),
    name: 'Nova Skin ' + charId,
    character: charId,
    description: '',
    references: [],
    conceptImage: '',
    custom: { clothes: 'Traje gótico DARKLIGHT', cape: 'Capa com veios dourados', helm: 'Preservar original', weapons: 'Nova espada mística', magic: 'Linhas Temporais verdes' },
    preserve: { face: true, hair: true, proportions: true, anatomy: true, movements: true },
    animations: ['Idle', 'Caminhada'],
    directions: ['E'],
  };
  WIZ_STEP = 1;
  nav('skin_wizard');
}

function renderHome(el) {
  const projs = (STATE.projects || []).slice(0, 3);
  const chars = (STATE.characters || []).slice(0, 6);
  el.innerHTML = `
    <div class="hero">
      <div>
        <h1>Estúdio Artístico de DARKLIGHT: REQUIEM</h1>
        <p>Crie skins, animações em 8 direções e efeitos mágicos preservando a identidade canônica do jogo — sem precisar configurar APIs ou parâmetros técnicos.</p>
      </div>
      <div style="display:flex;gap:10px;flex-wrap:wrap;">
        <button class="btn primary" onclick="startNewSkinWizard()">✨ Criar Nova Skin</button>
        <button class="btn" onclick="nav('anim_editor')">▶ Criar Animação</button>
        <button class="btn" onclick="nav('characters')">👤 Criar Personagem</button>
        <button class="btn gold" onclick="nav('vfx')">⚡ Criar Efeito Visual</button>
      </div>
    </div>

    <div class="card" style="margin-bottom:20px;">
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;">
        <h3 style="margin:0;color:var(--emerald)">Assistente Criativo</h3>
        <span class="muted">Interpretador estruturado conectado ao Knowledge Core 2.0</span>
      </div>
      <div style="display:flex;gap:10px;">
        <input id="assistInput" type="text" style="margin:0" placeholder='Ex: "Crie uma skin inspirada em Herobrine mantendo o rosto e o corpo do Fabius"' />
        <button class="btn primary" onclick="runAssistant()">Configurar</button>
      </div>
      <div id="assistResult" class="muted" style="margin-top:8px;"></div>
    </div>

    <h3 style="margin:0 0 10px;">Continuar de onde parei</h3>
    <div class="grid-3" style="margin-bottom:22px;">
      ${projs.map(p => `
        <div class="card">
          <div style="display:flex;justify-content:space-between;align-items:center;">
            <b>${p.name}</b>
            <span class="pill">${p.action}</span>
          </div>
          <p class="muted">${p.description}</p>
          <div style="display:flex;justify-content:space-between;align-items:center;margin-top:10px;">
            <span class="muted">Etapa ${p.step || 1}/8 • ${p.updatedAt || ''}</span>
            <button class="btn sm primary" onclick="resumeProject('${p.id}')">Continuar</button>
          </div>
        </div>`).join('')}
    </div>

    <h3 style="margin:0 0 10px;">Biblioteca Visual de Personagens</h3>
    <div class="grid-4">
      ${chars.map(c => `
        <div class="char-card" onclick="WIZ.character='${c.id}';WIZ_STEP=2;nav('skin_wizard')">
          <div class="sprite-box"><img src="${charThumb(c.id)}" onerror="this.style.display='none'"/></div>
          <div><b>${c.name}</b><div class="muted">${c.skin} • ${c.form}</div></div>
        </div>`).join('')}
    </div>`;
}

async function runAssistant() {
  const txt = document.getElementById('assistInput').value;
  if (!txt.trim()) return toast('Digite uma instrução para o Assistente Criativo.');
  const r = await fetch('/api/assistant/parse', {
    method: 'POST', headers: {'Content-Type':'application/json'}, body: JSON.stringify({text: txt})
  });
  const d = await r.json();
  WIZ.character = d.character;
  WIZ.description = txt;
  WIZ.animations = d.animations;
  WIZ.directions = d.directions;
  WIZ.preserve = d.preserve;
  document.getElementById('assistResult').innerHTML =
    `Configurado para <b>${d.character}</b> • Ação: <b>${d.action}</b> • Direções: <b>${d.directions.join(', ')}</b> ` +
    `<button class="btn sm primary" style="margin-left:8px" onclick="WIZ_STEP=2;nav('skin_wizard')">Abrir no Assistente de Skin →</button>`;
  toast('Tarefa configurada pelo Knowledge Core 2.0!');
}

function resumeProject(id) {
  const p = (STATE.projects || []).find(x => x.id === id);
  if (!p) return;
  WIZ = { ...WIZ, ...p };
  WIZ_STEP = p.step || 1;
  nav('skin_wizard');
}

async function autoSaveWizard() {
  const r = await fetch('/api/projects', {
    method: 'POST', headers: {'Content-Type':'application/json'},
    body: JSON.stringify({ ...WIZ, step: WIZ_STEP, name: WIZ.name || `Skin ${WIZ.character}` })
  });
  const d = await r.json();
  if (d.ok) {
    const st = await (await fetch('/api/state')).json();
    STATE = st;
  }
}

function renderWizard(el) {
  const steps = ['1. Personagem','2. Referências','3. Personalizar','4. Conceito','5. Animações','6. Produção','7. Revisão','8. Exportar'];
  let html = `
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px;">
      <h2 style="margin:0">Assistente de Criação de Skin</h2>
      <span class="pill gold">Salvamento automático ativo</span>
    </div>
    <div class="stepper">
      ${steps.map((s, i) => `<div class="step-chip ${WIZ_STEP === i+1 ? 'active' : (WIZ_STEP > i+1 ? 'done' : '')}" onclick="WIZ_STEP=${i+1};render()">${s}</div>`).join('')}
    </div>`;

  if (WIZ_STEP === 1) {
    html += `<div class="card"><h3>Etapa 1 — Escolha o personagem base</h3>
      <div class="grid-4" style="margin-top:12px;">
        ${STATE.characters.map(c => `
          <div class="char-card ${WIZ.character === c.id ? 'selected' : ''}" onclick="WIZ.character='${c.id}';autoSaveWizard();render()">
            <div class="sprite-box"><img src="${charThumb(c.id)}" onerror="this.style.display='none'"/></div>
            <div><b>${c.name}</b><div class="muted">${c.skin} • ${c.form}</div></div>
          </div>`).join('')}
      </div>
      <div style="margin-top:16px;display:flex;justify-content:flex-end;">
        <button class="btn primary" onclick="WIZ_STEP=2;autoSaveWizard();render()">Próximo: Referências →</button>
      </div></div>`;
  } else if (WIZ_STEP === 2) {
    html += `<div class="card"><h3>Etapa 2 — Importe suas referências e descreva a skin</h3>
      <div class="dropzone" id="dropzone" onclick="document.getElementById('fileIn').click()">
        <b>Arraste e solte imagens aqui</b>, clique para escolher arquivos ou pressione <b>Ctrl+V</b> para colar da área de transferência.
        <input id="fileIn" type="file" accept="image/*" multiple class="hidden" onchange="handleFiles(this.files)"/>
      </div>
      <div style="display:flex;gap:10px;flex-wrap:wrap;margin:12px 0;" id="refPreviewList">
        ${(WIZ.references || []).map((r, idx) => `
          <div class="card" style="padding:8px;width:120px;text-align:center;">
            <img src="/studio_asset/${encodeURIComponent(r)}" style="max-width:100px;max-height:90px;image-rendering:pixelated"/>
            <button class="btn sm" style="margin-top:4px" onclick="WIZ.references.splice(${idx},1);render()">Remover</button>
          </div>`).join('')}
      </div>
      <label><b>Descreva como você deseja que sua nova skin fique</b></label>
      <textarea id="wizDesc" rows="4" placeholder="Ex: Capa escura com runas verdes, ombreiras metálicas, mantendo o rosto e cabelo do Fabius...">${WIZ.description || ''}</textarea>
      <div style="display:flex;justify-content:space-between;">
        <button class="btn" onclick="WIZ_STEP=1;render()">← Voltar</button>
        <button class="btn primary" onclick="WIZ.description=document.getElementById('wizDesc').value;WIZ_STEP=3;autoSaveWizard();render()">Próximo: Personalizar →</button>
      </div></div>`;
    setTimeout(bindDropAndPaste, 50);
  } else if (WIZ_STEP === 3) {
    html += `<div class="card"><h3>Etapa 3 — Personalização & Preservação Canônica</h3>
      <div class="grid-2">
        <div>
          <label class="muted">Roupas</label><input id="c_clothes" type="text" value="${WIZ.custom.clothes}"/>
          <label class="muted">Capa</label><input id="c_cape" type="text" value="${WIZ.custom.cape}"/>
          <label class="muted">Elmo / Chifres</label><input id="c_helm" type="text" value="${WIZ.custom.helm}"/>
          <label class="muted">Armas / Arsenal</label><input id="c_weap" type="text" value="${WIZ.custom.weapons}"/>
          <label class="muted">Efeitos Mágicos</label><input id="c_mag" type="text" value="${WIZ.custom.magic}"/>
        </div>
        <div>
          <p><b>Regras de Preservação (ativadas automaticamente):</b></p>
          ${[['face','Manter rosto'],['hair','Manter cabelo'],['proportions','Manter proporções'],['anatomy','Manter anatomia'],['movements','Manter movimentos originais']].map(([k,lbl]) =>
            `<label style="display:block;margin:8px 0;"><input type="checkbox" ${WIZ.preserve[k]?'checked':''} onchange="WIZ.preserve['${k}']=this.checked"> ${lbl}</label>`
          ).join('')}
        </div>
      </div>
      <div style="display:flex;justify-content:space-between;margin-top:12px;">
        <button class="btn" onclick="WIZ_STEP=2;render()">← Voltar</button>
        <button class="btn primary" onclick="saveCustomAndNext()">Gerar Conceito In-Game →</button>
      </div></div>`;
  } else if (WIZ_STEP === 4) {
    const refImg = (WIZ.references && WIZ.references.length) ? `/studio_asset/${encodeURIComponent(WIZ.references[0])}` : '';
    const conceptUrl = WIZ.conceptImage ? `/studio_asset/${encodeURIComponent(WIZ.conceptImage)}` : '';
    html += `<div class="card"><h3>Etapa 4 — Conceito In-Game (Comparação Lado a Lado)</h3>
      <div class="grid-3">
        <div class="card"><b>Personagem Original</b><div class="sprite-box"><img src="${charThumb(WIZ.character)}"/></div></div>
        <div class="card"><b>Referência Enviada</b><div class="sprite-box">${refImg ? `<img src="${refImg}"/>` : `<span class="muted">Nenhuma referência anexada</span>`}</div></div>
        <div class="card"><b>Conceito Gerado (${WIZ.name})</b><div class="sprite-box">${conceptUrl ? `<img src="${conceptUrl}"/>` : `<span class="muted">Aguardando geração local deste projeto</span>`}</div></div>
      </div>
      <p class="muted" id="conceptStatus" style="margin-top:10px;">Gerador Local RTX 3050 (FLUX.2 Klein 4B): ${STATE.localSd && STATE.localSd.ready ? 'Pronto para gerar!' : 'Baixando / configurando pesos...'}</p>
      <div style="display:flex;justify-content:space-between;margin-top:14px;">
        <button class="btn" onclick="WIZ_STEP=3;render()">Editar Instruções</button>
        <div style="display:flex;gap:8px;">
          <button class="btn gold" onclick="generateConceptNow()">✨ Gerar Conceito Agora (Local)</button>
          <button class="btn primary" onclick="WIZ_STEP=5;autoSaveWizard();render()">Aprovar e Escolher Animações →</button>
        </div>
      </div></div>`;
  } else if (WIZ_STEP === 5) {
    const allAnims = ['Idle','Caminhada','Esquiva','Defesa','Parry','Dano','Morte','Ataques leves','Ataques pesados','Combos','Conjuração','Transformações'];
    const dirs = [['NW','N','NE'],['W','','E'],['SW','S','SE']];
    const estFrames = WIZ.animations.length * WIZ.directions.length * 8;
    html += `<div class="card"><h3>Etapa 5 — Escolher Animações & Direções</h3>
      <div class="grid-2">
        <div>
          <p><b>Animações</b> <button class="btn sm" onclick="WIZ.animations=${JSON.stringify(allAnims)};render()">Todas</button></p>
          <div style="display:flex;flex-wrap:wrap;gap:6px;">
            ${allAnims.map(a => `<button class="btn sm ${WIZ.animations.includes(a)?'primary':''}" onclick="toggleArr(WIZ.animations,'${a}');render()">${a}</button>`).join('')}
          </div>
        </div>
        <div>
          <p><b>Bússola de 8 Direções</b> <button class="btn sm" onclick="WIZ.directions=['S','SW','W','NW','N','NE','E','SE'];render()">Todas</button></p>
          <div class="compass">
            ${dirs.flat().map(d => d ? `<button class="dir-btn ${WIZ.directions.includes(d)?'active':''}" onclick="toggleArr(WIZ.directions,'${d}');render()">${d}</button>` : `<div style="display:grid;place-items:center;color:var(--gold)">✦</div>`).join('')}
          </div>
        </div>
      </div>
      <div style="margin-top:14px;" class="pill gold">Estimativa Real: ${estFrames} quadros (${WIZ.animations.length} ações × ${WIZ.directions.length} direções × 8 quadros)</div>
      <div style="display:flex;justify-content:space-between;margin-top:16px;">
        <button class="btn" onclick="WIZ_STEP=4;render()">← Voltar</button>
        <button class="btn primary" onclick="buildProjectQueueAndStart()">Iniciar Produção deste Projeto →</button>
      </div></div>`;
  } else if (WIZ_STEP === 6) {
    html += `<div class="card" id="prodBox"><h3>Etapa 6 — Produção (${WIZ.name})</h3><p class="muted">Carregando fila isolada do projeto...</p></div>`;
    setTimeout(loadIsolatedProduction, 20);
  } else if (WIZ_STEP === 7) {
    html += `<div class="card"><h3>Etapa 7 — Revisão Visual</h3>
      <div class="grid-3">
        <div class="card"><b>F4 Real (Rajada Arcana)</b><div class="sprite-box"><img src="/studio_asset/benchmark_02_f4_tests/f4_real_processed_1x.png"/></div></div>
        <div class="card"><b>Caminhada Leste v2 (8 Quadros)</b><div class="sprite-box"><img src="/studio_asset/outputs/approach_c_v2/FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_1x.png"/></div></div>
        <div class="card"><b>FX Linhas Temporais v2</b><div class="sprite-box"><img src="/studio_asset/benchmark_02_rajada_arcana_v2/b02_v2_projectile_spritesheet.png"/></div></div>
      </div>
      <div style="display:flex;justify-content:space-between;margin-top:14px;">
        <button class="btn" onclick="nav('anim_editor')">Abrir no Editor de Animações</button>
        <button class="btn primary" onclick="WIZ_STEP=8;render()">Ir para Exportação →</button>
      </div></div>`;
  } else if (WIZ_STEP === 8) {
    html += `<div class="card"><h3>Etapa 8 — Exportar Skin para DARKLIGHT</h3>
      <p class="muted">Gera pacote completo (sprites, metadados, instruções para Codex/Antigravity e arquivo ZIP) sem integrar automaticamente ao Unity.</p>
      <div style="display:flex;gap:10px;flex-wrap:wrap;margin:14px 0;">
        <button class="btn primary" onclick="exportZip()">📦 Exportar Skin para DARKLIGHT (.ZIP)</button>
        <button class="btn" onclick="openExportFolder()">📁 Abrir Pasta de Exportação</button>
        <button class="btn" onclick="copyCodexInstructions()">📋 Copiar Instruções para o Codex</button>
      </div>
      <pre id="exportResult" class="muted">Clique em "Exportar Skin para DARKLIGHT" para gerar o pacote.</pre>
    </div>`;
  }
  el.innerHTML = html;
}

function toggleArr(arr, val) {
  const i = arr.indexOf(val);
  if (i >= 0) arr.splice(i, 1); else arr.push(val);
}

function bindDropAndPaste() {
  const dz = document.getElementById('dropzone');
  if (!dz) return;
  dz.ondragover = e => { e.preventDefault(); dz.classList.add('drag'); };
  dz.ondragleave = () => dz.classList.remove('drag');
  dz.ondrop = e => { e.preventDefault(); dz.classList.remove('drag'); handleFiles(e.dataTransfer.files); };
  window.onpaste = e => {
    const items = (e.clipboardData || {}).items || [];
    for (const it of items) {
      if (it.type.indexOf('image') >= 0) handleFiles([it.getAsFile()]);
    }
  };
}

function handleFiles(files) {
  for (const f of files) {
    const rd = new FileReader();
    rd.onload = async () => {
      const r = await fetch('/api/references/upload', {
        method: 'POST', headers: {'Content-Type':'application/json'},
        body: JSON.stringify({ filename: f.name || 'clipboard.png', dataUrl: rd.result })
      });
      const d = await r.json();
      if (d.ok) {
        WIZ.references.push(d.rel);
        autoSaveWizard();
        toast('Referência importada com sucesso!');
        render();
      }
    };
    rd.readAsDataURL(f);
  }
}

async function saveCustomAndNext() {
  WIZ.custom = {
    clothes: document.getElementById('c_clothes').value,
    cape: document.getElementById('c_cape').value,
    helm: document.getElementById('c_helm').value,
    weapons: document.getElementById('c_weap').value,
    magic: document.getElementById('c_mag').value,
  };
  WIZ_STEP = 4;
  await autoSaveWizard();
  render();
}

async function generateConceptNow() {
  const st = document.getElementById('conceptStatus');
  if (st) st.textContent = 'Gerando conceito localmente na RTX 3050 (FLUX.2 Klein 4B)... aguarde (~20-60s).';
  const r = await fetch('/api/generate/concept', {
    method: 'POST', headers: {'Content-Type':'application/json'}, body: JSON.stringify(WIZ)
  });
  const d = await r.json();
  if (d.ok) {
    WIZ.conceptImage = d.conceptImage;
    toast(`Conceito gerado localmente em ${d.elapsed_s}s!`);
    render();
  } else {
    if (st) st.textContent = 'Erro/Status: ' + d.error;
    toast(d.error);
  }
}

async function buildProjectQueueAndStart() {
  const r = await fetch('/api/projects/build_queue', {
    method: 'POST', headers: {'Content-Type':'application/json'}, body: JSON.stringify({ ...WIZ, step: 6 })
  });
  const d = await r.json();
  if (d.ok) {
    WIZ_STEP = 6;
    toast(`Fila isolada criada: ${d.queued_count} quadros pendentes.`);
    render();
  }
}

async function loadIsolatedProduction() {
  const box = document.getElementById('prodBox');
  if (!box) return;
  const d = await (await fetch('/api/project_state?id=' + encodeURIComponent(WIZ.id))).json();
  const q = d.queue || [];
  const cache = d.cache || {};
  const doneCount = Object.keys(cache).length;
  const pending = q.filter(x => x.status !== 'DONE' && x.status !== 'CANCELLED').length;
  const pct = Math.round((doneCount / Math.max(1, doneCount + pending)) * 100);
  const ready = d.localSd && d.localSd.ready;
  box.innerHTML = `<h3>Etapa 6 — Produção Isolada (${WIZ.id})</h3>
    <div style="background:#0a0e0c;border:1px solid var(--border);border-radius:999px;height:14px;overflow:hidden;margin:10px 0;">
      <div style="width:${pct}%;height:100%;background:var(--emerald)"></div>
    </div>
    <p><b>${doneCount}</b> quadros concluídos neste projeto • <b>${pending}</b> quadros pendentes na fila • Motor Local: <span class="pill ${ready?'':'warn'}">${ready?'FLUX.2 Klein 4B PRONTO':'Instalando pesos...'}</span></p>
    <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:12px;">
      <button class="btn primary" onclick="startAutoProduction()">⚡ Produção automática</button>
      <button class="btn gold" onclick="runJarvisIntelligent()" title="Gera em Turbo, audita quadros e regenera apenas os problemáticos">🧠 JARVIS Intelligent Gen</button>
      <button class="btn sm" onclick="pauseAutoProduction()">Pausar após quadro atual</button>
      <button class="btn sm" onclick="generateNextFrame()">Gerar um quadro</button>
      <button class="btn sm" onclick="queueCtrl('pause')">Pausar</button>
      <button class="btn sm" onclick="queueCtrl('resume')">Retomar</button>
      <button class="btn sm" onclick="queueCtrl('cancel')">Cancelar</button>
    </div>
    <div id="prodGenStatus" class="muted" style="margin-bottom:10px;"></div>
    <div id="jarvisIntelResult" class="muted" style="margin-bottom:10px;"></div>
    <div style="display:flex;gap:8px;flex-wrap:wrap;">
      ${Object.values(cache).map(c => `<div class="card" style="padding:8px;width:110px;text-align:center;"><img src="/studio_asset/${encodeURIComponent(c.rel)}" style="max-width:90px;image-rendering:pixelated"/><div class="muted">${c.frame}</div></div>`).join('')}
    </div>
    <div style="display:flex;justify-content:space-between;margin-top:14px;">
      <button class="btn" onclick="WIZ_STEP=5;render()">← Voltar</button>
      <button class="btn primary" onclick="WIZ_STEP=7;render()">Ir para Revisão →</button>
    </div>`;
}

let productionTimer = null;
async function pollAutoProduction(pid) {
  if (WIZ.id !== pid || !document.getElementById('prodBox')) return;
  try {
    const d = await (await fetch('/api/production/status')).json();
    if (d.project_id !== pid) return;
    await loadIsolatedProduction();
    const st = document.getElementById('prodGenStatus');
    if (st) st.textContent = 'JARVIS · ' + ({running:'Produzindo',pausing_after_current_frame:'Pausando após o quadro atual',paused:'Pausado',finished:'Fila concluída',error:'Interrompido por erro'}[d.status] || d.status) + ' · ' + d.completed + ' quadros nesta sessão' + (d.error ? ' · '+d.error : '');
    if (d.status === 'running' || d.status === 'pausing_after_current_frame') {
      clearTimeout(productionTimer);
      productionTimer=setTimeout(()=>pollAutoProduction(pid),1800);
    }
  } catch(e) { toast(e.message); }
}
async function startAutoProduction() {
  try {
    const r=await fetch('/api/production/start',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({project_id:WIZ.id})});
    const d=await r.json();
    if(!d.ok) throw Error(d.error);
    clearTimeout(productionTimer);
    pollAutoProduction(WIZ.id);
  }catch(e){toast(e.message)}
}
async function pauseAutoProduction() {
  try {
    const r=await fetch('/api/production/pause',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({project_id:WIZ.id})});
    const d=await r.json();if(!d.ok)throw Error(d.error);
    clearTimeout(productionTimer);pollAutoProduction(WIZ.id);
  }catch(e){toast(e.message)}
}
async function generateNextFrame() {
  const st = document.getElementById('prodGenStatus');
  if (st) st.textContent = 'Gerando próximo quadro localmente na RTX 3050...';
  const r = await fetch('/api/generate/next', {
    method: 'POST', headers: {'Content-Type':'application/json'}, body: JSON.stringify({ project_id: WIZ.id })
  });
  const d = await r.json();
  if (d.ok) {
    toast(d.finished ? "Não há quadros pendentes." : `Quadro ${d.job.frame} gerado localmente!`);
    loadIsolatedProduction();
  } else {
    if (st) st.textContent = d.error;
    toast(d.error);
  }
}

let jarvisBusy=false;
async function runJarvisIntelligent() {
  if(jarvisBusy)return;
  const st=document.getElementById('prodGenStatus'), box=document.getElementById('jarvisIntelResult');
  if(WIZ.animations.length!==1||WIZ.directions.length!==1){toast('Selecione uma ação e uma direção para este benchmark.');return;}
  const actions={'Caminhada':'ArcaneWalk','Conjuração':'RajadaArcana','RajadaArcana':'RajadaArcana','ArcaneWalk':'ArcaneWalk','KatanaAttack':'KatanaAttack','Ataque':'KatanaAttack','Ataques leves':'KatanaAttack','Ataques pesados':'KatanaAttack'};
  const action=actions[WIZ.animations[0]];
  if(!action){toast('Ação ainda sem plano anatômico validado para este motor.');return;}
  const body={character:WIZ.character,action,anim:action,direction:WIZ.directions[0],arsenal:action==='KatanaAttack'?'Katana':'PunhosArcanos',description:WIZ.description||'',prefer_speed:true,max_retries:2};
  const post=async(path,data)=>{const r=await fetch(path,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)});const d=await r.json();if(!r.ok)throw Error(d.error||'Falha no servidor');return d};
  jarvisBusy=true;
  try{
    if(st)st.textContent='Consultando Visual DNA e Motion Database...';
    const plan=await post('/api/jarvis/plan',body);
    if(!plan.visual_dna?.canonical_refs?.length)throw Error(plan.error||'Referência canônica ausente.');
    if(box){
      box.replaceChildren();
      const title=document.createElement('h3');title.textContent='Visual DNA · '+plan.character_id+' · '+body.direction;box.append(title);
      for(const key of ['identity_layer','pose_layer','weapon_layer','vfx_layer']){
        const p=document.createElement('p');p.textContent=key+': '+(plan.visual_dna.layered_conditioning[key]?.prompt||'Não disponível');box.append(p);
      }
      const p=document.createElement('p');p.textContent='Modelo: '+plan.selected_model.name+' · 8 poses individuais · revisão humana obrigatória.';box.append(p);
    }
    if(st)st.textContent='Gerando e auditando 8 poses individuais; sem progresso fictício.';
    const initial=await post('/api/jarvis/jobs/start',body);
    const d=await watchCanonicalJob(initial.id,st,box,post);
    if(box){
      const summary=document.createElement('p');summary.textContent=d.ok?'8 candidatos gerados. Revisão artística necessária.':'Produção incompleta: '+(d.unresolved_frames||[]).join(', ');box.append(summary);
      for(const ev of d.identity_evaluations||[]){const p=document.createElement('p');p.textContent='F'+ev.frame+' · Similaridade de cor/silhueta: '+ev.identity_score+' / 100 (não é nota artística)';box.append(p);}
      if(d.final_sheet_rel){const im=document.createElement('img');im.src='/studio_asset/'+d.final_sheet_rel.split('/').map(encodeURIComponent).join('/');im.style.cssText='max-width:100%;image-rendering:pixelated';box.append(im)}
      if(d.preview_rel){const im=document.createElement('img');im.src='/studio_asset/'+d.preview_rel.split('/').map(encodeURIComponent).join('/');im.style.cssText='max-width:244px;image-rendering:pixelated';box.append(im)}
    }
    if(st)st.textContent=d.ok?'Candidatos prontos para revisão.':d.error||'Produção incompleta.';
  }catch(e){if(st)st.textContent=e.message;toast(e.message)}
  finally{jarvisBusy=false}
}

async function watchCanonicalJob(id,st,box,post){
  const row=document.createElement('div');row.className='live-controls';
  const bar=document.createElement('progress');bar.max=8;bar.value=0;
  const stop=document.createElement('button');stop.textContent='Pausar após quadro';stop.onclick=async()=>{await post('/api/jarvis/jobs/cancel',{id});stop.disabled=true};
  row.append(bar,stop);if(box)box.append(row);
  const board=document.createElement('div');board.className='liveboard';board.style.setProperty('--cols',4);
  const slots=Array.from({length:8},(_,i)=>{const e=document.createElement('div');e.className='livecell';e.textContent='F'+i;board.append(e);return e});
  if(box)box.append(board);
  localStorage.setItem('forge_active_canonical_job',id);
  for(;;){
    const response=await fetch('/api/jarvis/jobs?id='+encodeURIComponent(id));const s=await response.json();
    if(!response.ok)throw Error(s.error||'Falha ao consultar produção');
    bar.value=(s.completed||[]).length;
    if(st)st.textContent='JARVIS · '+bar.value+'/8 quadros salvos · '+s.status;
    for(const i of s.completed||[]){
      if(slots[i].querySelector('img')||!s.artifact_dir)continue;
      const normalized=s.artifact_dir.replaceAll('\\','/');const marker=normalized.lastIndexOf('/sprite_studio/data/');
      if(marker<0)continue;
      const rel=normalized.slice(marker+1)+'/frame_F'+i+'.png';
      const img=document.createElement('img');img.alt='F'+i;img.src='/studio_asset/'+rel.split('/').map(encodeURIComponent).join('/');slots[i].replaceChildren(img);slots[i].classList.add('done');
    }
    if(s.status!=='running'){
      stop.remove();
      if(s.status!=='candidate_review_required'&&s.artifact_dir){
        const btn=document.createElement('button');btn.textContent='Retomar quadros faltantes';btn.onclick=async()=>{btn.disabled=true;try{await post('/api/jarvis/jobs/resume',{id});await watchCanonicalJob(id,st,box,post)}catch(e){toast(e.message);btn.disabled=false}};row.append(btn);
      }
      const result=s.result||{ok:false,error:s.error||s.status};
      if(result.package_rel&&box){const link=document.createElement('a');link.href='/studio_asset/'+result.package_rel.split('/').map(encodeURIComponent).join('/');link.download='DARKLIGHT-candidate.zip';link.textContent='Baixar pacote candidato ZIP';box.append(link)}
      return result;
    }
    await new Promise(resolve=>setTimeout(resolve,1200));
  }
}

async function queueCtrl(action) {
  const r=await fetch('/api/queue/control', { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({action, project_id: WIZ.id}) });
  const d=await r.json();
  if(!d.ok){toast(d.error);return;}
  toast(`Fila do projeto atualizada: ${action}`);
  loadIsolatedProduction();
}

async function exportZip() {
  const box = document.getElementById('exportResult');
  try {
    const r = await fetch('/api/export/zip', {
      method:'POST', headers:{'Content-Type':'application/json'},
      body: JSON.stringify({project_id: WIZ.id})
    });
    const d = await r.json();
    if (!r.ok || !d.ok) throw new Error(d.error || 'Falha na exportação.');
    box.replaceChildren(document.createTextNode('Pacote candidato: ' + d.zipFile + ' '));
    const a = document.createElement('a');
    a.href = d.downloadUrl; a.textContent = 'Baixar ZIP'; box.append(a);
    const pre = document.createElement('pre');
    pre.textContent = JSON.stringify(d.manifest, null, 2); box.append(pre);
    toast('Pacote do projeto exportado para revisão!');
  } catch (e) { box.textContent = e.message; toast(e.message); }
}

async function openExportFolder() {
  await fetch('/api/export/open', { method:'POST', headers:{'Content-Type':'application/json'}, body:'{}' });
  toast('Pasta de exportação aberta no Windows Explorer.');
}

function copyCodexInstructions() {
  navigator.clipboard.writeText('Integrar pacote em Assets/Darklight/Resources/Darklight/FabiusStories/ com FilterMode.Point e PPU 136/272.');
  toast('Instruções copiadas para a área de transferência!');
}

function renderCharacters(el) {
  el.innerHTML = `<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:14px;">
      <h2 style="margin:0">Biblioteca Visual de Personagens & Skins</h2>
      <button class="btn primary" onclick="document.getElementById('newCharBox').classList.toggle('hidden')">+ Novo Personagem</button>
    </div>
    <div id="newCharBox" class="card hidden" style="margin-bottom:16px;">
      <h3>Cadastrar Novo Personagem / Skin</h3>
      <div class="grid-3">
        <div><label class="muted">Nome</label><input id="nc_name" type="text" placeholder="Ex: Guerreiro Sombrio"/></div>
        <div><label class="muted">Forma</label><input id="nc_form" type="text" value="Normal"/></div>
        <div><label class="muted">Magia</label><input id="nc_mag" type="text" placeholder="Descrição da magia"/></div>
      </div>
      <button class="btn primary" onclick="saveNewChar()">Salvar Personagem</button>
    </div>
    <div class="grid-4">
      ${STATE.characters.map(c => `
        <div class="char-card">
          <div class="sprite-box"><img src="${charThumb(c.id)}" onerror="this.style.display='none'"/></div>
          <div><b>${c.name}</b><div class="muted">${c.skin} • ${c.form}</div></div>
          <div style="display:flex;gap:6px;">
            <button class="btn sm primary" onclick="WIZ.character='${c.id}';WIZ_STEP=2;nav('skin_wizard')">Criar Skin</button>
            <button class="btn sm" onclick="nav('anim_editor')">Editar</button>
          </div>
        </div>`).join('')}
    </div>`;
}

async function saveNewChar() {
  await fetch('/api/characters', {
    method:'POST', headers:{'Content-Type':'application/json'},
    body: JSON.stringify({ name: document.getElementById('nc_name').value, form: document.getElementById('nc_form').value, magicIdentity: document.getElementById('nc_mag').value })
  });
  STATE = await (await fetch('/api/state')).json();
  toast('Personagem salvo na biblioteca!');
  render();
}

function renderReferences(el) {
  el.innerHTML = `<h2>Referências Aprovadas & Projetos</h2>
    <div class="grid-4">
      ${STATE.references.map(r => `<div class="card"><div class="sprite-box"><img src="/studio_asset/${encodeURIComponent(r.rel)}"/></div><b>${r.title}</b></div>`).join('')}
    </div>`;
}

function renderAnimEditor(el) {
  el.innerHTML = `
    <div class="editor-shell">
      <div class="editor-pane">
        <b style="color:var(--emerald)">Quadros (8)</b>
        <div style="display:flex;flex-direction:column;gap:6px;margin-top:10px;">
          ${[0,1,2,3,4,5,6,7].map(i => `<button class="btn sm ${ANIM_FRAME===i?'primary':''}" onclick="ANIM_FRAME=${i};drawEditorCanvas()">Quadro F${i}</button>`).join('')}
        </div>
      </div>
      <div class="editor-canvas-wrap">
        <canvas id="edCanvas" width="488" height="488"></canvas>
      </div>
      <div class="editor-pane">
        <b style="color:var(--emerald)">Propriedades</b>
        <label style="display:block;margin:10px 0;"><input type="checkbox" id="edMap" checked onchange="drawEditorCanvas()"> Mapa DARKLIGHT</label>
        <label style="display:block;margin:8px 0;"><input type="checkbox" id="edVfx" checked onchange="drawEditorCanvas()"> VFX Linhas Temporais</label>
        <label style="display:block;margin:8px 0;"><input type="checkbox" id="edOnion" onchange="drawEditorCanvas()"> Onion Skin</label>
        <label style="display:block;margin:8px 0;"><input type="checkbox" id="edHit" checked onchange="drawEditorCanvas()"> Hitbox & Âncora</label>
        <label class="muted">Velocidade (ms): <span id="spdLbl">${ANIM_SPEED}</span></label>
        <input type="range" min="60" max="240" value="${ANIM_SPEED}" oninput="ANIM_SPEED=+this.value;document.getElementById('spdLbl').textContent=this.value"/>
        <label class="muted">Zoom: <span id="zmLbl">${ANIM_ZOOM}x</span></label>
        <input type="range" min="0.5" max="2" step="0.25" value="${ANIM_ZOOM}" oninput="ANIM_ZOOM=+this.value;document.getElementById('zmLbl').textContent=this.value+'x';drawEditorCanvas()"/>
      </div>
      <div class="editor-timeline">
        <div style="display:flex;align-items:center;gap:10px;">
          <button class="btn sm primary" onclick="toggleEdPlay()">Play / Pause (Espaço)</button>
          <button class="btn sm" onclick="ANIM_FRAME=(ANIM_FRAME+7)%8;drawEditorCanvas()">← Anterior</button>
          <button class="btn sm" onclick="ANIM_FRAME=(ANIM_FRAME+1)%8;drawEditorCanvas()">Próximo →</button>
          <span class="muted" id="edStatus">Quadro F0</span>
        </div>
        <div class="timeline-strip">
          ${[0,1,2,3,4,5,6,7].map(i => `<div class="tl-frame ${ANIM_FRAME===i?'active':''}" onclick="ANIM_FRAME=${i};drawEditorCanvas()">F${i}<br>${ANIM_SPEED}ms</div>`).join('')}
        </div>
      </div>
    </div>`;
  loadEdAssets();
}

function loadEdAssets() {
  const urls = {
    walk: '/studio_asset/outputs/approach_c_v2/FabiusStoriesV3_UltimateLoki_ArcaneWalk_E_v2_magic_1x.png',
    map: '/studio_asset/references/darklight_map01_bg.png',
    fx: '/studio_asset/benchmark_02_rajada_arcana_v2/b02_v2_hand_fx_spritesheet.png',
  };
  let n = 0;
  for (const [k, u] of Object.entries(urls)) {
    const im = new Image();
    im.onload = () => { ANIM_IMGS[k] = im; if (++n === 3) drawEditorCanvas(); };
    im.src = u;
  }
}

function drawEditorCanvas() {
  const cv = document.getElementById('edCanvas');
  if (!cv || !ANIM_IMGS.walk) return;
  const ctx = cv.getContext('2d');
  ctx.imageSmoothingEnabled = false;
  ctx.clearRect(0, 0, 488, 488);
  ctx.save();
  ctx.translate(244, 244); ctx.scale(ANIM_ZOOM, ANIM_ZOOM); ctx.translate(-244, -244);
  if (document.getElementById('edMap').checked && ANIM_IMGS.map) ctx.drawImage(ANIM_IMGS.map, 0, 0, 488, 488);
  const drawF = (f, a) => { ctx.save(); ctx.globalAlpha = a; ctx.drawImage(ANIM_IMGS.walk, (f%4)*488, Math.floor(f/4)*488, 488, 488, 0, 0, 488, 488); ctx.restore(); };
  if (document.getElementById('edOnion').checked) drawF((ANIM_FRAME+7)%8, 0.35);
  drawF(ANIM_FRAME, 1.0);
  if (document.getElementById('edVfx').checked && ANIM_IMGS.fx) ctx.drawImage(ANIM_IMGS.fx, (ANIM_FRAME%4)*256, Math.floor(ANIM_FRAME/4)*256, 256, 256, 325-128, 255-128, 256, 256);
  if (document.getElementById('edHit').checked) {
    ctx.strokeStyle = '#d4a442'; ctx.lineWidth = 2; ctx.strokeRect(195, 145, 115, 275);
    ctx.fillStyle = '#2ee664'; ctx.fillRect(322, 252, 6, 6);
  }
  ctx.restore();
  const st = document.getElementById('edStatus');
  if (st) st.textContent = `Quadro F${ANIM_FRAME} / 7 • ${ANIM_SPEED}ms • Zoom ${ANIM_ZOOM}x`;
}

function toggleEdPlay() {
  if (ANIM_TIMER) { clearInterval(ANIM_TIMER); ANIM_TIMER = null; }
  else { ANIM_TIMER = setInterval(() => { ANIM_FRAME = (ANIM_FRAME + 1) % 8; drawEditorCanvas(); }, ANIM_SPEED); }
}

function renderPoses(el) {
  el.innerHTML = `<h2>Editor de Poses Biomecânicas</h2><div class="card"><img style="max-width:100%" src="/studio_asset/benchmark_02_rajada_arcana/b02_storyboard_numbered_sheet.png"/></div>`;
}
function renderVFX(el) {
  el.innerHTML = `<h2>Estúdio de VFX — Linhas Temporais v2</h2><div class="grid-2">
    <div class="card"><b>FX da Mão</b><div class="sprite-box" style="height:240px"><img style="max-height:220px" src="/studio_asset/benchmark_02_rajada_arcana_v2/b02_v2_hand_fx_spritesheet.png"/></div></div>
    <div class="card"><b>Projétil Independente</b><div class="sprite-box" style="height:240px"><img style="max-height:220px" src="/studio_asset/benchmark_02_rajada_arcana_v2/b02_v2_projectile_spritesheet.png"/></div></div>
  </div>`;
}
function renderProduction(el) { WIZ_STEP = 6; renderWizard(el); }
function renderExports(el) { WIZ_STEP = 8; renderWizard(el); }

async function renderProviders(el) {
  el.innerHTML = `<h2>Provedores de IA, Servidor & LoRA</h2><div class="card">Consultando JARVIS Core...</div>`;
  const [prov, mods] = await Promise.all([
    fetch('/api/providers/probe').then(r => r.json()),
    fetch('/api/models').then(r => r.json()).catch(() => ({}))
  ]);
  el.innerHTML = `<h2>Provedores de IA, Servidor & LoRA</h2>
    <div class="card" style="margin-bottom:12px;">
      <div style="display:flex;gap:8px;flex-wrap:wrap;">
        <button class="btn primary" onclick="toggleSdServer('start')">▶ Iniciar sd-server</button>
        <button class="btn" onclick="toggleSdServer('stop')">⏹ Parar sd-server</button>
        <button class="btn gold" onclick="prepareLoraDataset()">🎨 Preparar Dataset LoRA DARKLIGHT</button>
      </div>
      <div id="advActionOut" class="muted" style="margin-top:8px;"></div>
    </div>
    <div class="card" style="margin-bottom:12px;"><h3 style="margin-top:0">Modelos Locais & Seleção</h3><pre>${JSON.stringify(mods, null, 2)}</pre></div>
    <div class="card"><h3 style="margin-top:0">Provedores</h3><pre>${JSON.stringify(prov, null, 2)}</pre></div>`;
}
async function toggleSdServer(action) {
  const out = document.getElementById('advActionOut');
  if (out) out.textContent = 'Executando ' + action + ' no sd-server...';
  const d = await (await fetch('/api/server/toggle', { method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({action}) })).json();
  if (out) out.textContent = JSON.stringify(d);
  toast(d.ok ? 'sd-server: ' + action : (d.error || 'Erro'));
}
async function prepareLoraDataset() {
  const out = document.getElementById('advActionOut');
  if (out) out.textContent = 'Preparando dataset DARKLIGHT Artist LoRA...';
  const d = await (await fetch('/api/lora/prepare_dataset', { method:'POST', headers:{'Content-Type':'application/json'}, body: '{}' })).json();
  if (out) out.textContent = JSON.stringify(d);
  toast(d.ok ? `Dataset LoRA pronto (${d.total_unique_approved || 0} imagens únicas)!` : (d.error || 'Erro'));
}
async function renderKnowledge(el) {
  const btns = STATE.knowledge_docs.map(d => `<button class="btn sm" onclick="loadKcDoc('${d.id}')">${d.id}</button>`).join(' ');
  el.innerHTML = `<h2>Knowledge Core 2.0</h2><div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:12px;">${btns}</div><div class="card"><pre id="kcPre">Selecione um documento.</pre></div>`;
  if (STATE.knowledge_docs.length) loadKcDoc(STATE.knowledge_docs[0].id);
}
async function loadKcDoc(id) {
  const d = await (await fetch('/api/knowledge/read?id=' + encodeURIComponent(id))).json();
  document.getElementById('kcPre').textContent = d.content;
}
async function renderAudit(el) {
  const d = await (await fetch('/api/audit')).json();
  el.innerHTML = `<h2>Auditoria Artística</h2><div class="card"><pre>${JSON.stringify(d, null, 2)}</pre></div>`;
}

window.addEventListener('keydown', e => {
  if (TAB === 'anim_editor') {
    if (e.code === 'Space') { e.preventDefault(); toggleEdPlay(); }
    if (e.code === 'ArrowRight') { ANIM_FRAME = (ANIM_FRAME + 1) % 8; drawEditorCanvas(); }
    if (e.code === 'ArrowLeft') { ANIM_FRAME = (ANIM_FRAME + 7) % 8; drawEditorCanvas(); }
  }
});

init();
