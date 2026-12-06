# DARKLIGHT: REQUIEM — Art Bible Oficial (Estúdio Antigravity)

> **Fontes de verdade consultadas:** `AGENTS.md`, `Docs/Darklight/ESCOPO-CANONICO-20261026.md`, `Docs/Darklight/CONTRATO-VISUAL-20261025.md`, `Docs/Darklight/IDENTIDADE-CANONICA-PLAYER-20261024.md`, `Docs/Darklight/HANDOFF-ANTIGRAVITY-ESTABILIDADE-20261110.md`, `Docs/Darklight/FEEDBACK-CRIADOR-20261028.md`, `Assets/Darklight/Runtime/Character/DarklightStoriesBank.cs`, `Tools/Darklight/repack_skin_2x.py` e sprites aprovados em `Resources/Darklight/`.

---

## 1. Identidade Visual e Padrão Técnico Global

- **Estilo:** Pixel art de alta densidade / semi-chibi maduro (~4.5 a 5 cabeças de proporção), com contorno escuro definido, sombreamento em múltiplos tons (sem *pillow shading*), iluminação consistente vinda do alto e foco em silhueta legível.
- **8 Direções Reais (Ordem Canônica):**
  - `0: S` (frente) | `1: SW` (frente-esquerda) | `2: W` (esquerda) | `3: NW` (costas-esquerda) | `4: N` (costas) | `5: NE` (costas-direita) | `6: E` (direita) | `7: SE` (frente-direita).
  - **Regra absoluta:** Nunca espelhar assimetrias (armas, correntes, franja, livros, coldres) para preencher outra direção.
- **Quadros Inteiros (`wholeFigures: true`):** Cabeça, corpo, capa e equipamento permanecem sempre no mesmo quadro inteiro. Nunca recortar ou transplantar membros/rostos.
- **Parâmetros Unity:**
  - `WorldVisualScale` consistente; importação sempre com `FilterMode.Point` e `mipmapCount = 1` (sem *blur* bilinear).
  - Para `FabiusStories` (`DarklightStoriesBank.cs`):
    - Grade V3: **4 colunas × 2 linhas = 8 quadros**.
    - Célula base `1x = 488×488 px` (`ppu = 136`) | Célula `2x = 976×976 px` (`ppu = 272`, atlas `3904×1952 px`).
    - **Pivô padrão:** `(0.5, 0.139344)` -> pé apoiado a **68 px da base** (em 488px) ou **136 px da base** (em 976px, ou seja, `y_pé = 840`).

---

## 2. Personagens e Transformações Estudados

### 2.1 Fabius (Proporção Adulta / Réquiem)
- **Identidade facial:** Rosto maduro (nunca infantilizado), pele base `[246, 174, 130]` com luz/sombra limpas. Olhos vermelho-escuros (`#C40814` base, `#5A0000` sombra) nas formas canônicas de Réquiem.
- **Cabelo canônico:** Castanho escuro volumoso e repicado; transformações adicionam mechas ou alterações próprias sem infantilizar a silhueta.
- **Formas ativas atuais:** **Normal**, **Ruptura**, **Serafim Carmesim** e **Ultimate Loki** *(Eclipse Absoluto foi descartado)*.
- **Arsenal convencional atual:** **Katana** e **Punhos/Grevas Abissais** *(Moto e serras duplas foram removidas)*.

### 2.2 Lucius
- **Identidade:** Mesmo porte adulto de Fabius (~1.98 unidades), semelhança facial inspirada em traços góticos (Ville Valo), olhos azuis, cabelo prateado curto (inspirado em Mirai Trunks), sobretudo preto/azul e espada grande nas costas.
- **Formas ativas atuais:** **Normal** e **Arconte**.

### 2.3 Lady (`OfficialCast/LadySupport`)
- **Referência de qualidade de locomoção:** Cabelo castanho-avermelhado volumoso, olhos vermelhos, brincos de cruz dourada, sobretudo vinho com bordas/cruzes douradas, livro azul na mão esquerda e pistola prateada na mão direita.
- **Lição técnica:** Sua folha `Lady-Caminhada-S-E-N.png` demonstra excelente estabilidade de cabeça, altura uniforme, alternância real de pernas (sem repetir o mesmo passo) e balanço natural do sobretudo.

### 2.4 Skin Especial: Deus das Histórias (`FabiusStories`)
Diferenciação rigorosa entre o design **cosplay base** e a **transformação Ultimate Loki**:
1. **Base / Cosplay (Deus das Histórias Normal):** Design inspirado no cosplay real — capa verde lisa com borda dourada simples (sem veios/fissuras douradas brilhantes), olhos vermelhos, chifres dourados menores/tiara leve, cabelo castanho escuro.
2. **Ruptura Arcana (`RupturaArcana`):** Capa verde-esmeralda com **árvore Yggdrasil dourada** nas costas, ombreiras/broches dourados, tiara com gema verde, olhos verdes, nova espada mística verde aprovada.
3. **Ultimate Loki (`UltimateLoki`) — FOCO DO BENCHMARK:**
   - **Cabeça/Rosto:** Cabelo castanho escuro bagunçado/repicado na altura da nuca, **chifres dourados grandes curvados para cima** presos a um elmo/diadema dourado ornamentado com gema central. Olhos **verde-esmeralda brilhantes**, expressão confiante e determinada.
   - **Vestimenta:** Gola/cachecol escuro drapeado sobre os ombros; traje tático/gótico preto-carvão (`#1F1B20`–`#3A3238`) com cinto e fivela metálica, bolsos cargo laterais e botas altas pretas/marrom-escuras com tiras e fivelas.
   - **Braceletes:** Braceletes dourados ornamentados com runas/nós nórdicos nos dois antebraços.
   - **Capa:** Capa longa preta/verde-escura (`#1B241E`–`#2B382D`) com **borda dourada** e **veios/fissuras douradas luminosas** percorrendo o tecido (diferente da capa verde do cosplay base).
   - **Armas:**
     - *Modo Espada:* Nova espada mística aprovada de lâmina verde luminescente com filamentos orgânicos (conforme referências recentes `Idle8`).
     - *Modo Punhos Arcanos:* **Sem arma física.** Combate mágico à distância com as mãos em postura de conjuração e energia verde discreta nos dedos/palmas (não confundir com os Punhos/Grevas Abissais convencionais).

---

## 3. Identidade Visual das Magias (Ultimate Loki)

- **Paleta da Magia Verde:**
  - Núcleo: Branco-esverdeado intenso (`#FFFFFF` -> `#E6FFE8` -> `#8CFF9E`).
  - Corpo dos filamentos: Verde esmeralda/neon (`#2EE664` -> `#14993B`).
  - Borda/Sombra orgânica: Verde musgo escuro (`#084D1D`).
- **Forma:** Filamentos orgânicos ramificados (como raízes/raios vivos entrelaçados), brilho translúcido controlado e pequenas partículas circulares/estreladas ao redor.
- **Regra para Caminhada:** Energia **discreta** ao redor dos dedos e palmas em postura de prontidão; **não** disparar rajadas durante a locomoção.

---

## 4. Problemas Históricos, Exemplos Rejeitados e Critérios de Qualidade

| Problema Histórico | Causa Raiz | Regra de Prevenção |
|---|---|---|
| **Tremor vertical/horizontal (Fabius Normal)** | Pivôs JSON calculados por heurística de bounding box (saltos de 13–144 px quando efeito/braço mudava) | Ancorar `pivot.x` pelo centro pélvico/torso e `pivot.y` pelo contato real dos pés no chão |
| **Repetição de perna (`ArcaneWalk_W`, `Punhos Walk S`)** | Quadros 4–7 repetiam o mesmo semiciclo dos quadros 0–3 | Exigir alternância real: `f0..f3` = passo perna A; `f4..f7` = passo perna B |
| **Pescoço ao contrário (Punhos NW)** | Corpo de costas com rosto frontal | Validar orientação coerente de cabeça, ombros, quadril e pés por direção |
| **Crescimento indevido de cabelo/escala** | Geração sem trava de altura pela `Idle8` | Normalizar altura pela coroa/corpo da `Idle8` na mesma direção (`h ≈ 581 px` em `976×976`) |
| **Deslizamento de pés (*ice skating*)** | Pés não acompanham o avanço do ciclo ou mudam de apoio sem contato | Verificar contato firme na linha do chão (`y=840`) e gerar prévia de deslocamento horizontal |
