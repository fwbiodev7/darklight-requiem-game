# DARKLIGHT Knowledge Core — Animation & Biomechanics (`ANIMATION_KNOWLEDGE.md`)

> **Última atualização:** 2026-12-06 | **Fontes:** `ANIMATION_STUDY.md`, `DarklightCharacterView.cs`, `DarklightStoriesBank.cs`, `Lady-Caminhada-S-E-N.png`.

## 1. Biomecânica Essencial
- **Centro de Gravidade (CoG) e Oscilação Natural:**
  - Numa caminhada de 8 quadros, o quadril e a cabeça oscilam naturalmente (~2–4% da altura corporal, ~`12 px` em `976×976` 2x): mais baixos no *Contact/Down* (`F0/F1`, `F4/F5`) e mais altos no *Passing/High* (`F2/F3`, `F6/F7`).
  - **Regra crítica validada:** Estabilizar pivôs significa travar o **plano do chão do pé apoiado (`y = 840` em 2x, `420` em 1x)** e o **centro horizontal da pelve**, **nunca** congelar a altura do personagem esticando quadros.
- **Alternância Real de Passadas:**
  - Os dois semiciclos (`F0..F3` e `F4..F7`) devem alternar perna esquerda e direita à frente. Medida objetiva: comparar `IoU` da metade inferior entre `F0` e `F4` e inspecionar cruzamento no *Passing* (`F2` vs `F6`).
- **Contra-rotação e Linha de Ação (Ataques):**
  - Em ataques à distância (*Rajada Arcana*), a energia nasce da rotação de quadril → tronco → ombro → cotovelo → palma aberta (`F1` recuo/antecipação → `F2–F3` compressão → `F4` extensão total → `F5–F7` *follow-through* da capa e recuperação).
- **Referências de Ritmo:** *Devil May Cry 5*, *Ghost of Tsushima*, *Phantom Blade Zero*, *Dead Cells*, *Hades* e *Hyper Light Drifter*.
