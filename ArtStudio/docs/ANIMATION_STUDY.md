# DARKLIGHT: REQUIEM — Estudo Profissional de Animação e Biomecânica

## 1. Princípios Fundamentais de Movimento Humano

1. **Centro de Gravidade (CoG) e Distribuição de Peso:**
   - Em uma caminhada natural, o CoG (pelve) oscila suavemente em uma **onda senoidal dupla** por ciclo: **mais baixo** nos quadros de *Contato/Queda* (`Contact` / `Down`) e **mais alto** no quadro de *Passagem* (`Passing` / `High Point`), onde a perna de apoio fica quase estendida.
   - Sem essa leve oscilação vertical da pelve (2–4% da altura do corpo, ou ~12–18 px em 2x `976×976`), o personagem parece deslizar sobre trilhos (como observado em `FabiusStoriesV3_ArcaneWalk_W.png`, onde a altura ficou travada em 571 px em todos os quadros).
   - **Atenção:** Os **pés de apoio** permanecem cravados no plano do chão (`y = 840`) enquanto o quadril e a cabeça sobem/descem suavemente; é isso que diferencia **peso natural** de **tremor artificial**.

2. **Contra-rotação de Quadril e Ombros:**
   - Quando a perna esquerda avança (quadril esquerdo gira para frente), o **ombro direito** avança em oposição para equilibrar o momento angular.
   - Em um **conjurador em postura de combate**, essa contra-rotação é controlada: o braço da frente (ou ambos) mantém prontidão mágica sem perder a naturalidade do tronco.

3. **Arcos de Movimento, Antecipação e *Follow-through*:**
   - Pés não se movem em linha reta: descrevem um arco raso durante o balanço (*swing phase*), com flexão real de joelho e tornozelo no *Passing* para que a bota não arraste no chão.
   - **Movimento secundário da capa:** A capa do Ultimate Loki reage com atraso (*drag* e *follow-through*) de 1–2 quadros em relação à subida/descida do tronco e ao vento do avanço para Leste.

---

## 2. Anatomia do Ciclo de 8 Quadros para Leste (Ultimate Loki — Punhos Arcanos)

Direção: **Leste (E)** — personagem deslocando-se para a direita (`+X`), visto de perfil/três-quartos lateral direito.

| Quadro | Fase Biomecânica | Perna Direita (Plano Interno/Traseiro) | Perna Esquerda (Plano Externo/Frontal) | Tronco / Cabeça / Capa | Braços / Mãos (Postura Conjuradora) |
|---|---|---|---|---|---|
| **F0** | **Contato A (Pé Esquerdo à frente)** | Estendida atrás, calcanhar subindo (*toe-off*) | À frente, calcanhar tocando o chão (`y=840`) | Leve inclinação à frente (~5°), pelve baixa | Braço direito/frente semi-erguido à frente do peito, palma aberta com energia verde discreta; braço esquerdo equilibrando atrás/lado |
| **F1** | **Queda / Absorção A (Down)** | Descola do chão iniciando avanço | Planta firme no chão absorvendo o peso, joelho flexionado | Pelve no ponto **mais baixo** (~-10 px vs Idle); capa inicia leve elevação | Mão de conjuração estabilizada; ombros em leve contra-rotação |
| **F2** | **Passagem A (Passing)** | Joelho flexionado passando à frente da perna de apoio | Perna de apoio estendendo sob o CoG | Pelve sobe ao nível médio/alto; cabeça estável olhando para Leste | Mão dianteira mantém foco arcano; braço traseiro cruza próximo ao quadril |
| **F3** | **Ponto Alto / Impulso A (High)** | Avançando para frente, joelho estendendo antes do toque | Empurrando o chão (*push-off*), calcanhar começa a subir | Pelve no ponto **mais alto** (~+4 px); capa flutua suavemente atrás | Postura ereta e imponente de feiticeiro; energia verde pulsa nos dedos |
| **F4** | **Contato B (Pé Direito à frente)** | À frente, calcanhar tocando o chão (`y=840`) | Estendida atrás, ponta do pé empurrando | Simétrico oposto a F0; tronco mantém leitura limpa do perfil Leste | Troca sutil de equilíbrio dos ombros mantendo a mão mágica dominante à frente em guarda |
| **F5** | **Queda / Absorção B (Down)** | Planta firme absorvendo o peso, joelho flexionado | Descola do chão iniciando avanço | Pelve no ponto **mais baixo**; capa acompanha com atraso | Dedos levemente curvados canalizando filamentos verdes |
| **F6** | **Passagem B (Passing)** | Perna de apoio estendendo sob o CoG | Joelho flexionado passando ao lado da perna direita | Pelve sobe; chifres e cabeça sem tremor lateral | Braços em arco natural de compensação |
| **F7** | **Ponto Alto / Impulso B (High)** | Empurrando o chão para fechar o ciclo | Avançando para frente preparando o retorno a **F0** | Pelve alta; capa fecha o ciclo contínuo para F0 | Transição fluida de retorno à posição de F0 |

---

## 3. Referências de Jogos e Aplicação em DARKLIGHT

- **Devil May Cry 5 (V / Dante):** Postura confiante, queixo firme, tronco levemente angulado, movimentação econômica na parte superior do corpo enquanto as pernas sustentam ritmo constante.
- **Ghost of Tsushima & Phantom Blade Zero:** Peso real nos passos (*groundedness*), leitura clara do quadril e ombros em perfil, tecido/capa reagindo ao centro de massa sem poluir a silhueta.
- **Dead Cells & Hades:** Silhueta legível em escala de jogo, contraste entre membros de primeiro e segundo plano (perna mais distante levemente mais escura para evitar confusão visual no cruzamento de *Passing*).
- **Hyper Light Drifter:** Economia de efeitos luminosos durante locomoção — o brilho na mão serve como ponto focal sem ofuscar o personagem.

---

## 4. Regras de Combate e Transições (Visão Geral do Estúdio)

- **Katana / Espada:** Empunhadura firme com antecipação clara (ombro e quadril recuam antes do corte), arco de corte legível em 1–2 quadros ativos (*smear* controlado) e recuperação ancorada no pé dianteiro.
- **Combos, Esquivas e Parry:** Esquiva com achatamento/alongamento postural real (sem distorção de imagem); Parry com bloqueio firme no centro de gravidade.
- **Reações de Dano e Morte:** Impacto no tronco antes dos membros (*overlap*), perda progressiva de apoio até o contato completo no solo.
