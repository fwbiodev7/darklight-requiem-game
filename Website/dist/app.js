"use strict";
document.documentElement.classList.add("js");
const nav=document.getElementById("nav"),menu=document.getElementById("menu-toggle");
const closeMenu=()=>{nav.classList.remove("open");menu.setAttribute("aria-expanded","false")};
menu.addEventListener("click",()=>{const open=nav.classList.toggle("open");menu.setAttribute("aria-expanded",String(open))});
nav.querySelectorAll("a").forEach(a=>a.addEventListener("click",closeMenu));
document.addEventListener("keydown",e=>{if(e.key==="Escape"){if(nav.classList.contains("open"))menu.focus();closeMenu()}});
const reduced=matchMedia("(prefers-reduced-motion: reduce)");
document.querySelectorAll("[data-stage]").forEach(stage=>{
 const buttons=[...stage.querySelectorAll("[data-select]")],panels=[...stage.querySelectorAll("[data-panel]")];
 if(!buttons.length||buttons.length!==panels.length)return;
 let selected=0,timeout;
 const select=(index,animate)=>{
  if(index<0||index>=panels.length)return;
  clearTimeout(timeout);
  selected=index;
  panels.forEach((p,i)=>{p.hidden=i!==index;p.classList.remove("is-entering")});
  buttons.forEach((b,i)=>b.setAttribute("aria-pressed",String(i===index)));
  stage.style.setProperty("--energy",panels[index].classList.contains("nero")?"#78a6e8":panels[index].classList.contains("arconte")?"#78c69b":"#e45c58");
  if(animate&&!reduced.matches){panels[index].classList.add("is-entering");timeout=setTimeout(()=>panels[index].classList.remove("is-entering"),600)}
 };
 buttons.forEach((b,i)=>{
  b.addEventListener("click",()=>select(i,true));
  b.addEventListener("keydown",e=>{let next;if(e.key==="ArrowRight")next=(selected+1)%buttons.length;else if(e.key==="ArrowLeft")next=(selected+buttons.length-1)%buttons.length;else if(e.key==="Home")next=0;else if(e.key==="End")next=buttons.length-1;else return;e.preventDefault();select(next,true);buttons[next].focus()});
 });
 select(0,false);
});
const modal=document.getElementById("lightbox"),modalImage=document.getElementById("lightbox-image"),modalTitle=document.getElementById("lightbox-title");let previousFocus=null;
document.querySelectorAll("[data-zoom]").forEach(btn=>btn.addEventListener("click",()=>{const img=btn.querySelector("img");if(!img)return;previousFocus=btn;modalImage.src=img.currentSrc||img.src;modalImage.alt=img.alt;modalTitle.textContent=btn.dataset.caption||img.alt;modal.classList.toggle("poster-view",img.hasAttribute("data-poster"));if(typeof modal.showModal==="function")modal.showModal()}));
document.getElementById("lightbox-close").addEventListener("click",()=>modal.close());
modal.addEventListener("click",e=>{if(e.target===modal)modal.close()});
modal.addEventListener("close",()=>{modalImage.removeAttribute("src");previousFocus?.focus()});
const fabius=document.getElementById("fabius-normal-oficial");
if(fabius)fabius.addEventListener("error",()=>{if(fabius.dataset.fallbackAttempted)return;fabius.dataset.fallbackAttempted="1";fabius.src="https://raw.githubusercontent.com/fwbiodev7/darklight-requiem-game/main/Website/dist/assets/fabius-normal-oficial-20261116.webp"});
if("IntersectionObserver" in window){
 const links=[...document.querySelectorAll('.header nav a,.chapter-nav a')];
 const chapters=[...document.querySelectorAll("main section[id]")];
 const observer=new IntersectionObserver(entries=>{for(const entry of entries){if(!entry.isIntersecting)continue;for(const link of links){if(link.hash==="#"+entry.target.id)link.setAttribute("aria-current","location");else link.removeAttribute("aria-current")}}},{rootMargin:"-25% 0px -50% 0px"});
 chapters.forEach(s=>observer.observe(s));
}
const canvas=document.getElementById("embers"),hero=document.getElementById("inicio");
const ctx=canvas?.getContext("2d");
if(ctx&&hero){
 let w=0,h=0,points=[],frame=0,visible=true,last=0;
 const resize=()=>{w=hero.clientWidth;h=hero.clientHeight;const ratio=Math.min(devicePixelRatio||1,1.5);canvas.width=Math.round(w*ratio);canvas.height=Math.round(h*ratio);ctx.setTransform(ratio,0,0,ratio,0,0);points=Array.from({length:Math.min(55,Math.max(18,Math.floor(w/22)))},()=>({x:Math.random()*w,y:Math.random()*h,s:Math.random()*1.7+.8,v:Math.random()*18+6,a:Math.random()*.5+.15}))};
 const tick=t=>{frame=0;if(!visible||document.hidden||reduced.matches)return;const dt=Math.min((t-(last||t))/1000,.05);last=t;ctx.clearRect(0,0,w,h);for(const p of points){p.y-=p.v*dt;p.x+=Math.sin(p.y*.015)*dt*8;if(p.y<0){p.y=h;p.x=Math.random()*w}ctx.fillStyle="rgba(239,161,94,"+p.a+")";ctx.fillRect(Math.round(p.x),Math.round(p.y),p.s,p.s)}frame=requestAnimationFrame(tick)};
 const sync=()=>{if(frame)cancelAnimationFrame(frame);frame=0;last=0;ctx.clearRect(0,0,w,h);if(visible&&!document.hidden&&!reduced.matches)frame=requestAnimationFrame(tick)};
 resize();window.addEventListener("resize",resize,{passive:true});document.addEventListener("visibilitychange",sync);reduced.addEventListener?.("change",sync);
 if("IntersectionObserver" in window)new IntersectionObserver(([entry])=>{visible=entry.isIntersecting;sync()}).observe(hero);
 sync();
}
