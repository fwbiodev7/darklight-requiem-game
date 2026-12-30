(() => {
'use strict';
const $ = (s, node=document) => node.querySelector(s);
const $$ = (s, node=document) => [...node.querySelectorAll(s)];
const strings = $$('[data-en]').map(el => ({el, pt:el.innerHTML, en:el.dataset.en}));
let lang = 'pt';
try { if (localStorage.getItem('darklight-language') === 'en') lang='en'; } catch {}
const tr = (pt,en) => lang === 'en' ? en : pt;
const menu = $('.menu-toggle'), nav = $('#nav');
const closeMenu = () => { nav.classList.remove('open');menu.setAttribute('aria-expanded','false');};
menu.addEventListener('click',()=>{const open=nav.classList.toggle('open');menu.setAttribute('aria-expanded',String(open));});
$$('#nav a').forEach(a=>a.addEventListener('click',closeMenu));
document.addEventListener('keydown',e=>{if(e.key==='Escape')closeMenu();});
const forms = {
 ruptura:{img:'fabius-ruptura-limpo.webp',tone:'red',title:['Ruptura','Rupture'],kind:['FABIUS · FORMA','FABIUS · FORM'],desc:['O poder da ruptura irrompe em uma nova identidade de combate.','The power of rupture erupts into a new combat identity.'],evidence:['Arte oficial do personagem','Official character art']},
 serafim:{img:'fabius-serafim-site.webp',tone:'red',title:['Serafim Carmesim','Crimson Seraph'],kind:['FABIUS · FORMA','FABIUS · FORM'],desc:['Uma transformação marcada por asas, energia carmesim e uma identidade visual singular.','A transformation defined by wings, crimson energy and a distinct visual identity.'],evidence:['Arte oficial do personagem','Official character art']},
 temporal:{img:'fabius-temporal-site.webp',gameplay:'ultimate-loki-064.gif',tone:'green',title:['Deus das Linhas Temporais','God of Timelines'],kind:['FABIUS · LEGADO DIVINO','FABIUS · DIVINE LEGACY'],desc:['Fios temporais, aura esmeralda e golpes arcanos em oito direções.','Temporal threads, emerald aura and arcane strikes in eight directions.'],evidence:['Arte promocional em pixel art','Promotional pixel art']},
 trovoada:{img:'fabius-trovoada-site.webp',gameplay:'divine066/after-dodge-east.gif',tone:'gold',title:['Deus da Trovoada','God of Thunder'],kind:['FABIUS · LEGADO DIVINO','FABIUS · DIVINE LEGACY'],desc:['Martelo rúnico, descargas douradas no impacto e esquiva elétrica.','Runic hammer, golden discharges on impact and electric dodge.'],evidence:['Arte promocional em pixel art','Promotional pixel art']},
 arconte:{img:'lucius-arconte-site.webp',tone:'blue',title:['Arconte','Archon'],kind:['LUCIUS · FORMA','LUCIUS · FORM'],desc:['A ascensão de Lucius revela o poder do Arconte.','Lucius’s ascension reveals the power of the Archon.'],evidence:['Arte oficial do personagem','Official character art']}
};
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
let form='ruptura', map='winter', mode='thunder';
const choose=(selector, key, value) => $$(selector).forEach(el=>{let selected=el.dataset[key]===value;el.classList.toggle('active',selected);el.setAttribute('aria-pressed',String(selected));});
function renderForm(){const f=forms[form];let img=$('#legacy-img'), file=reduced.matches && f.still?f.still:f.img; if(img.getAttribute('src')!=='assets/'+file)img.src='assets/'+file;img.alt=tr(...f.title);$('.legacy-display').dataset.tone=f.tone;$('#legacy-title').textContent=tr(...f.title);$('#legacy-kind').textContent=tr(...f.kind);$('#legacy-description').textContent=tr(...f.desc);$('#legacy-evidence').textContent=tr(...f.evidence);const gameplay=$('#legacy-gameplay');gameplay.hidden=!f.gameplay;if(f.gameplay){gameplay.href='assets/'+f.gameplay;gameplay.textContent=tr('Ver gameplay real ↗','View actual gameplay ↗');}choose('.legacy-tab','form',form);}
$$('.legacy-tab').forEach(b=>b.addEventListener('click',()=>{form=b.dataset.form;renderForm()}));
const maps={winter:'vale-de-inverno.png',1:'map1.png',2:'map2.png',3:'map3.png',4:'map4.png',5:'map5.png',6:'map6.png',7:'divine066/map-7.png',8:'mapa08-depth-063.png'};
function renderMap(){let b=$(`.atlas-tab[data-map="${map}"]`), title=$('b',b).textContent, file='assets/'+maps[map];let img=$('#atlas-image');if(img.getAttribute('src')!==file)img.src=file;img.alt=title;$('#atlas-shot').dataset.zoom=file;$('#atlas-shot').dataset.caption=title+' · '+tr('Captura real','Actual capture');$('#atlas-caption').textContent=title+' · '+tr('Gameplay real ↗','Actual gameplay ↗');choose('.atlas-tab','map',map);}
$$('.atlas-tab').forEach(b=>b.addEventListener('click',()=>{map=b.dataset.map;renderMap()}));
const comparisons={thunder:{files:['before-east.gif','after-east-lights-on.gif'],still:['before-east-still.webp','after-east-lights-on-still.webp'],labels:[['Divine 1.0','Divine 1.0'],['Trovoada 2.0','Thunder 2.0']]},lights:{files:['after-east-lights-off.gif','after-east-lights-on.gif'],still:['after-east-lights-off-still.webp','after-east-lights-on-still.webp'],labels:[['Luzes desligadas','Lights off'],['Luzes ligadas','Lights on']]},hud:{files:['mobile-wide-107.png','mobile-wide-108.png'],labels:[['HUD 107','HUD 107'],['HUD 108','HUD 108']]}};
function renderCompare(){let c=comparisons[mode],files=reduced.matches&&c.still?c.still:c.files;[ $('.compare-before'),$('.compare-after') ].forEach((img,i)=>{let src='assets/divine066/'+files[i];if(img.getAttribute('src')!==src)img.src=src;img.alt=tr(...c.labels[i]);});$('#before-label').textContent=tr(...c.labels[0]);$('#after-label').textContent=tr(...c.labels[1]);choose('[data-mode]','mode',mode);}
$$('[data-mode]').forEach(b=>b.addEventListener('click',()=>{mode=b.dataset.mode;renderCompare();}));
let range=$('#compare-range'),stage=$('.compare-stage');
const setCut=()=>{stage.style.setProperty('--cut',range.value+'%');};range.addEventListener('input',setCut);
range.addEventListener('pointerdown',e=>{if(e.pointerType==='mouse'){let r=stage.getBoundingClientRect();range.value=Math.max(9,Math.min(91,(e.clientX-r.left)/r.width*100));setCut();}});
if(reduced.addEventListener)reduced.addEventListener('change',()=>{renderForm();renderCompare()});
function renderLang(){document.documentElement.lang=lang==='en'?'en':'pt-BR';strings.forEach(({el,pt,en})=>{if(lang==='pt')el.innerHTML=pt;else el.textContent=en;});$('#language').textContent=tr('EN','PT');$('#language').setAttribute('aria-label',tr('Switch to English','Mudar para português'));menu.setAttribute('aria-label',tr('Abrir menu','Open menu'));nav.setAttribute('aria-label',tr('Navegação','Navigation'));range.setAttribute('aria-label',tr('Posição da lâmina','Blade position'));$('#close-lightbox').setAttribute('aria-label',tr('Fechar','Close'));renderForm();renderMap();renderCompare();}
$('#language').addEventListener('click',()=>{lang=lang==='pt'?'en':'pt';try{localStorage.setItem('darklight-language',lang)}catch{}renderLang()});
const lightbox=$('#lightbox');
$$('[data-zoom]').forEach(b=>b.addEventListener('click',()=>{let img=$('img',lightbox);img.src=b.dataset.zoom;img.alt=$('img',b).alt;$('#lightbox-caption').textContent=b=== $('#atlas-shot')?b.dataset.caption:tr('Gameplay real · Combate','Actual gameplay · Combat');lightbox.showModal()}));
$('#close-lightbox').addEventListener('click',()=>lightbox.close());
lightbox.addEventListener('click',e=>{if(e.target===lightbox)lightbox.close()});
lightbox.addEventListener('close',()=>{$('img',lightbox).removeAttribute('src')});
let timer;
function toast(msg){let el=$('#toast');el.textContent=msg;el.classList.add('visible');clearTimeout(timer);timer=setTimeout(()=>el.classList.remove('visible'),4000);}
$$('[data-hash]').forEach(b=>b.addEventListener('click',async()=>{try{await navigator.clipboard.writeText(b.dataset.hash);toast(tr('SHA-256 copiado.','SHA-256 copied.'));}catch{const txt=document.createElement('textarea');txt.value=b.dataset.hash;txt.style.position='fixed';txt.style.top='-200px';document.body.append(txt);txt.select();let copied=false;try{copied=document.execCommand('copy')}catch{}txt.remove();if(copied)toast(tr('SHA-256 copiado.','SHA-256 copied.'));else prompt(tr('Copie o hash:','Copy the hash:'),b.dataset.hash);}}));
renderLang();
})();
