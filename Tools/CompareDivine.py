"""Build an offline, standalone visual review from unchanged whole-frame sources."""
import argparse
import base64
import json
from pathlib import Path
from PIL import Image

DIRECTIONS = ['S', 'SW', 'W', 'NW', 'N', 'NE', 'E', 'SE']

def image_data(path):
    return 'data:image/png;base64,' + base64.b64encode(path.read_bytes()).decode('ascii')

def whole_frame(path, rect=None):
    with Image.open(path) as image:
        rect = rect or (0, 0, *image.size)
        bounds = image.getchannel('A').crop(rect).getbbox()
        if bounds is None:
            raise ValueError(f'Empty whole frame: {path} {rect}')
        left, top, right, bottom = rect
        x0, y0, x1, y1 = bounds
        return [left+x0, top+y0, left+x1, top+y1, left+(x0+x1)/2, top+y1, y1-y0]

def build(project, qa):
    frame_path = qa/'frames.json'
    if not frame_path.exists():
        raise SystemExit(f'Awaiting reviewed whole-frame rectangles: {frame_path}')
    frames = json.loads(frame_path.read_text(encoding='utf-8-sig'))
    sources = project/'Assets/Darklight/Resources/Darklight/FabiusStories'
    data = {'directions': DIRECTIONS, 'thunder': {}, 'base': {}, 'timeline': {}}
    temporal = sources/'FabiusStoriesV3_UltimateLoki_Idle8.png'
    with Image.open(temporal) as image:
        cell = image.width//4
        if image.height != cell*2:
            raise ValueError('Temporal idle atlas must contain 4 × 2 whole frames')
    data['timelineImage'] = image_data(temporal)
    for index, direction in enumerate(DIRECTIONS):
        thunder = qa/'source'/f'{direction}.png'
        with Image.open(thunder) as image:
            width, height = image.size
        reviewed = frames.get(direction)
        if not reviewed or len(reviewed) != 12:
            raise ValueError(f'{direction}: expected 12 reviewed whole-frame rectangles')
        for frame in reviewed:
            if len(frame) != 7 or not (0 <= frame[0] < frame[2] <= width and 0 <= frame[1] < frame[3] <= height and frame[6] > 0):
                raise ValueError(f'{direction}: invalid frame {frame}')
        data['thunder'][direction] = {'image': image_data(thunder), 'frames': reviewed}
        base = sources/f'FabiusStoriesV3_Idle_{direction}.png'
        data['base'][direction] = {'image': image_data(base), 'frame': whole_frame(base)}
        x, y = index%4*cell, index//4*cell
        data['timeline'][direction] = whole_frame(temporal, (x, y, x+cell, y+cell))
    data['legacyImage'] = image_data(qa/'source/Legacy.png')
    html = TEMPLATE.replace('__DATA__', json.dumps(data, separators=(',', ':')))
    output = qa/'Comparador.html'
    output.write_text(html, encoding='utf-8')
    print(f'{output} ({output.stat().st_size/1024/1024:.1f} MiB); 8 directions, 96 reviewed thunder frames')

TEMPLATE = r'''<!doctype html>
<html lang="pt-BR"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>DARKLIGHT · Divine Identity Evolution</title>
<style>
:root{color-scheme:dark;--bg:#111312;--ink:#e8e4d9;--muted:#979c94;--gold:#e3b961;--line:#33382f}*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:15px/1.6 system-ui,sans-serif}main{max-width:1400px;margin:auto;padding:40px 5vw 70px}header{border-bottom:1px solid var(--line);padding:12px 0 32px}.eyebrow{letter-spacing:.22em;font-size:11px;color:var(--gold);text-transform:uppercase}h1{font:clamp(36px,5vw,70px)/1.06 Georgia,serif;font-weight:400;max-width:850px;margin:22px 0}h1 em{color:var(--gold);font-weight:400}p{color:var(--muted);max-width:800px}h2{font:30px/1.2 Georgia,serif;font-weight:400;margin:0 0 12px}h3{font-size:15px;line-height:1.3;margin:10px 0 0;font-weight:500}.status{display:flex;gap:20px;flex-wrap:wrap;font-size:12px;color:var(--muted)}.status span:before{content:'• ';color:var(--gold)}.toolbar{position:sticky;top:0;z-index:3;display:flex;align-items:center;gap:16px;flex-wrap:wrap;padding:18px 0;background:#111312f5;border-bottom:1px solid var(--line)}label{font-size:12px;color:var(--muted);display:flex;align-items:center;gap:9px}select,button{font:inherit;color:var(--ink);background:#1d211d;border:1px solid #484c41;border-radius:3px;padding:8px 12px}button{cursor:pointer}button:hover,button.active{border-color:var(--gold);color:var(--gold)}button:focus-visible,select:focus-visible{outline:2px solid var(--gold);outline-offset:3px}.directions{display:flex;gap:5px;flex-wrap:wrap}.directions button{font-size:12px;padding:7px 10px}section{padding-top:38px}.intro{display:flex;justify-content:space-between;align-items:end;gap:30px}.intro p{font-size:13px;max-width:500px;margin:0 0 12px}.cards{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:18px;margin-top:23px}.card{border:1px solid var(--line);background:#171b17;min-width:0}.card header{padding:22px 22px 0;border:0;height:104px}.card .eyebrow{font-size:10px;letter-spacing:.13em}.card.temporal{border-top:2px solid #61b795}.card.thunder{border-top:2px solid var(--gold)}canvas{display:block;width:100%;height:auto;image-rendering:pixelated}.caption{padding:13px 22px 20px;border-top:1px solid var(--line);font-size:12px;color:var(--muted);min-height:76px}.gallery{display:grid;grid-template-columns:repeat(8,minmax(0,1fr));gap:9px;margin:20px 0}.mini{border:1px solid var(--line);background:#171b17;cursor:pointer}.mini strong{display:block;text-align:center;font-size:11px;font-weight:500;padding:8px;border-bottom:1px solid var(--line);letter-spacing:.1em}.mini.active{border-color:var(--gold)}.note{font-size:12px;border-left:2px solid var(--gold);padding:0 0 0 15px;max-width:1000px}.legacy{display:grid;grid-template-columns:1fr 2fr;gap:40px;align-items:center;padding:35px;border:1px solid var(--line);margin-top:45px}.legacy img{display:block;width:100%;image-rendering:pixelated}.legacy p{font-size:13px}footer{margin-top:45px;font-size:11px;color:var(--muted);border-top:1px solid var(--line);padding-top:20px}.error{color:#ffb1a4;white-space:pre-wrap}input[type=range]{accent-color:var(--gold);width:100px}@media(max-width:850px){.cards{grid-template-columns:1fr}.card{max-width:540px;width:100%;margin:auto}.gallery{grid-template-columns:repeat(4,1fr)}.intro{display:block}.legacy{grid-template-columns:1fr;padding:24px}.toolbar{position:static}main{padding:25px 5vw 50px}}
</style>
<main><header><div class="eyebrow">DARKLIGHT: REQUIEM / revisão local</div><h1>Duas identidades.<br>Uma <em>linhagem divina.</em></h1><p>Divine Identity Evolution 1.0 — comparação da base preservada com a nova identidade de Fabius e a forma temporal existente. Fontes originais, figuras inteiras e alinhamento pelos pés.</p><div class="status"><span>Prévia visual offline</span><span>8 direções · 12 quadros por direção</span><span>Sem comprovação de gameplay</span></div></header>
<div class="toolbar"><div class="directions" id="directions" aria-label="Direção"></div><label>Ação <select id="action"><option value="idle">Parado</option><option value="walk" selected>Andar</option><option value="attack">Ataque</option><option value="dodge">Esquiva</option><option value="guard">Guarda</option><option value="hurt">Dano</option><option value="death">Morte</option><option value="all">Todos os quadros</option></select></label><button id="pause">Pausar</button><label>Ritmo <input id="speed" type="range" min="2" max="12" value="6"><output id="rate">6 q/s</output></label><label><input id="grid" type="checkbox" checked>Grade</label></div>
<section><div class="intro"><h2>Antes &amp; nova identidade</h2><p>A base e a identidade temporal são poses paradas de referência. A animação reproduz somente os quadros fornecidos da Trovoada.</p></div><div class="cards"><article class="card"><header><div class="eyebrow">Antes / base preservada</div><h3>Fabius · manto temporal</h3></header><canvas id="base" width="420" height="430" aria-label="Figura inteira da base Fabius"></canvas><div class="caption">Referência original de identidade e proporção. Nenhum pixel da fonte foi alterado.</div></article><article class="card temporal"><header><div class="eyebrow">Identidade existente / novo nome</div><h3>Deus das Linhas Temporais</h3></header><canvas id="timeline" width="420" height="430" aria-label="Figura inteira Deus das Linhas Temporais"></canvas><div class="caption">God of Timelines · esmeralda, dourado e magia temporal. Pose parada na direção selecionada.</div></article><article class="card thunder"><header><div class="eyebrow">Depois / nova identidade</div><h3>Deus da Trovoada</h3></header><canvas id="thunder" width="420" height="430" aria-label="Prévia animada Deus da Trovoada"></canvas><div class="caption" id="frameLabel">God of Thunderstorms · eletricidade dourada e martelo.</div></article></div></section>
<section><div class="intro"><h2>Oito direções, lado a lado</h2><p>Selecione uma direção abaixo. Todas seguem o mesmo relógio de prévia e a mesma ação.</p></div><div class="gallery" id="gallery"></div><p class="note">Escala constante por direção: a altura do quadro parado orienta os outros onze quadros. Esquiva, guarda, dano e morte possuem um quadro fornecido cada; sua exibição não representa uma animação completa. A leitura de quadros inteiros usa os retângulos revisados de <code>frames.json</code>.</p></section>
<section class="legacy"><div><div class="eyebrow">Preparação / próxima etapa</div><h2>Legados Divinos</h2><p>Atlas de santuários, relíquias e símbolos apresentado integralmente para inspeção. Esta prévia não afirma que a expansão narrativa está concluída.</p></div><img id="legacy" alt="Atlas completo de santuários, relíquias e símbolos dos Legados Divinos"></section>
<footer>Comparador local · fontes embutidas · sem publicação · fontes e personagens preservados. A validação em Unity, combate, desempenho e qualidade de animação deve ser registrada separadamente.</footer><p id="error" class="error" role="alert"></p></main>
<script>
const DATA=__DATA__;
const clips={idle:[0],walk:[1,2,3,2],attack:[4,5,6,7],dodge:[8],guard:[9],hurt:[10],death:[11],all:Array.from({length:12},(_,i)=>i)};
let direction='S',paused=false,elapsed=0,last=0,ready=false;const images={base:{},thunder:{}};const gallery={};
const $=id=>document.getElementById(id);function load(src){return new Promise((resolve,reject)=>{const im=new Image();im.onload=()=>resolve(im);im.onerror=()=>reject(new Error('Não foi possível abrir uma fonte embutida.'));im.src=src;});}
function select(dir){direction=dir;document.querySelectorAll('[data-dir]').forEach(e=>{e.classList.toggle('active',e.dataset.dir===dir);e.setAttribute('aria-pressed',e.dataset.dir===dir);});}
for(const dir of DATA.directions){const b=document.createElement('button');b.textContent=dir;b.dataset.dir=dir;b.onclick=()=>select(dir);$('directions').append(b);const tile=document.createElement('button');tile.className='mini';tile.dataset.dir=dir;tile.setAttribute('aria-label','Ver direção '+dir);tile.innerHTML='<strong>'+dir+'</strong><canvas width="200" height="245"></canvas>';tile.onclick=()=>select(dir);$('gallery').append(tile);gallery[dir]=tile.querySelector('canvas');}
select('S');$('pause').onclick=()=>{paused=!paused;$('pause').textContent=paused?'Reproduzir':'Pausar';};$('speed').oninput=()=>{$('rate').textContent=$('speed').value+' q/s';};$('action').onchange=()=>elapsed=0;
function draw(canvas,image,frame,small=false,group=null){const c=canvas.getContext('2d'),w=canvas.width,h=canvas.height;const [l,t,r,b,ax,fy,ih]=frame;c.clearRect(0,0,w,h);c.fillStyle='#171b17';c.fillRect(0,0,w,h);if($('grid').checked){c.strokeStyle='#222820';c.lineWidth=1;for(let x=0;x<w;x+=small?25:35){c.beginPath();c.moveTo(x,0);c.lineTo(x,h);c.stroke();}for(let y=0;y<h;y+=small?25:35){c.beginPath();c.moveTo(0,y);c.lineTo(w,y);c.stroke();}}
const floor=h-(small?25:40);c.strokeStyle='#484c3d';c.beginPath();c.moveTo(12,floor+.5);c.lineTo(w-12,floor+.5);c.stroke();let scale=(small?158:288)/ih;/* One constant safety scale for the full directional clip. */for(const f of group||[frame]){const left=f[4]-f[0],right=f[2]-f[4],up=f[5]-f[1],down=f[3]-f[5];scale=Math.min(scale,(w/2-9)/Math.max(1,left,right),(floor-10)/Math.max(1,up),(h-floor-4)/Math.max(1,down));}c.imageSmoothingEnabled=false;c.drawImage(image,l,t,r-l,b-t,w/2-(ax-l)*scale,floor-(fy-t)*scale,(r-l)*scale,(b-t)*scale);}
function animate(now){if(!last)last=now;if(!paused)elapsed+=(now-last)/1000;last=now;if(ready){const action=$('action').value,clip=clips[action],index=clip[Math.floor(elapsed*Number($('speed').value))%clip.length];draw($('base'),images.base[direction],DATA.base[direction].frame);draw($('timeline'),images.timeline,DATA.timeline[direction]);draw($('thunder'),images.thunder[direction],DATA.thunder[direction].frames[index],false,DATA.thunder[direction].frames);for(const dir of DATA.directions)draw(gallery[dir],images.thunder[dir],DATA.thunder[dir].frames[index],true,DATA.thunder[dir].frames);$('frameLabel').textContent='God of Thunderstorms · '+direction+' · quadro '+String(index+1).padStart(2,'0')+'/12 · '+$('action').selectedOptions[0].textContent;}requestAnimationFrame(animate);}
Promise.all(DATA.directions.map(async dir=>{images.base[dir]=await load(DATA.base[dir].image);images.thunder[dir]=await load(DATA.thunder[dir].image);})).then(async()=>{images.timeline=await load(DATA.timelineImage);$('legacy').src=DATA.legacyImage;ready=true;}).catch(e=>$('error').textContent=e.message);requestAnimationFrame(animate);
</script></html>'''

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument('--qa', type=Path)
    args = parser.parse_args()
    build(args.project, args.qa or args.project.parent/'qa-divine10')
