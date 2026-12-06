# Benchmark 02 — Ultimate Loki: Rajada Arcana ("Linhas Temporais") — Progresso Parcial (F4 Real Gerado; F0–F3 e F5–F7 Aguardando Cota ZeroGPU)

> **Status Oficial:** **PARCIALMENTE CONCLUÍDO (NÃO FINALIZADO)**  
> - **F4 Real (Corpo):** Gerado via `FLUX.1-Kontext-Dev` (`seed=108`), processado em RGBA `488×488` (`ppu 136`) e combinado com **FX da Mão v2** + **Projétil Linhas Temporais v2**.  
> - **F0–F3 e F5–F7 (Corpo):** **Bloqueados pela cota diária anônima do Hugging Face ZeroGPU** (~2 min/dia por IP, atingida após 3 execuções reais: `seed=42`, `seed=108`, `seed=202`; na tentativa do `F0` `seed=101`, retornou `error: 'null'` em `0.85s`).  
> - **Componentes B e C ("Linhas Temporais" v2):** Concluídos em 8 quadros independentes.

---

## 1. Explicação da Redução de Disco (`15,0 GB → 9,20 GB`)
- A verificação direta em disco (`Get-ChildItem`) confirmou que a criação da branch isolada `art-studio-benchmark` (checkout completo de 10.816 arquivos do repositório Unity) consumiu **`4,67 GB`**, somados aos arquivos gerados no `ArtStudio` e temporários do sistema (~`1,1 GB`). Nenhum arquivo pessoal ou asset foi removido.

## 2. Descobertas no Refinamento do F4 (`FLUX.1-Kontext-Dev`)
- `seed=108` (`f4_flux_kontext_east_raw.png`): manteve direção **Leste (+X)**, mãos vazias (sem espada) e identidade fiel do Ultimate Loki.
- `seed=202` (`f4_v2_refined_raw.png`): ao incluir `"NO sword, NO magic"` no prompt negativo, o modelo interpretou as palavras `"sword/magic"` positivamente e desenhou um feixe verde na mão invertendo para Oeste. **Regra aprendida:** usar apenas descrição positiva (`"empty bare hands, open palm"`).

## 3. Entregáveis Reais Disponíveis Agora
- **F4 Real Processado (`488×488`, sem magia):** [f4_real_processed_1x.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/f4_real_processed_1x.png)
- **Comparação (`Idle8` vs Raw `FLUX.1-Kontext` vs Processado vs `F4 + FX`):** [f4_real_comparison.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/f4_real_comparison.png)
- **Prévia no Mapa Real (`F4` + FX + Projétil Linhas Temporais v2):** [f4_real_on_darklight_map.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/f4_real_on_darklight_map.gif)
- **FX da Mão v2 (8 quadros):** [b02_v2_hand_fx_spritesheet.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_hand_fx_spritesheet.png) | [b02_v2_hand_fx_loop.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_hand_fx_loop.gif)
- **Projétil Linhas Temporais v2 (8 quadros):** [b02_v2_projectile_spritesheet.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_spritesheet.png) | [b02_v2_projectile_loop.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_loop.gif) | [b02_v2_projectile_travel.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_travel.gif)

---

## 4. Como Concluir F0–F3 e F5–F7
- O script `ArtStudio/pipeline/generate_b02_8frames.py` já está pronto com cache por quadro (`skip` automático dos já gerados) e prompts positivos ancorados sempre na `Idle8` Leste original. Basta executá-lo após o reset diário do ZeroGPU (ou com `HF_TOKEN` gratuito / `PIXELLAB_API_KEY`).

---

## 1. Declaração Honesta de Bloqueio (Componente A)

- O esqueleto biomecânico 4×2 (`b02_storyboard_numbered_sheet.png`) é exclusivamente um **guia de pose/coreografia** (referência estrutural para o gerador), **não** um sprite final do personagem.
- Como a cota do `image-generator` nativo está esgotada (`HTTP 429 RESOURCE_EXHAUSTED`), não há nenhuma ferramenta gratuita autenticada disponível no ambiente atual, e o disco `C:\` possui apenas ~15 GB livres (inviabilizando instalar ComfyUI + modelos locais sem autorização), **o Benchmark 02 fica oficialmente declarado como BLOQUEADO na renderização corporal do Ultimate Loki** — sem simular animação final com boneco de palito.

---

## 2. Componentes Mágicos Refinados ("Linhas Temporais do Loki" — v2)

### Componente B — FX da Mão (Concentração, Liberação e Recuperação Distintas)
- **Concentração (`F1–F3`):** Filamentos orgânicos espiralando para dentro, convergindo na singularidade branco-esverdeada da palma.
- **Liberação (`F4–F5`):** Cone direcional de disparo para Leste + onda de choque em arco + feixes fluidos.
- **Recuperação (`F6–F7`):** Fios residuais subindo e se dissipando suavemente com partículas discretas.
- **Arquivos:** [b02_v2_hand_fx_spritesheet.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_hand_fx_spritesheet.png) | [b02_v2_hand_fx_loop.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_hand_fx_loop.gif)

### Componente C — Projétil Independente ("Linhas Temporais" v2)
- **4 linhas temporais entrelaçadas e ramificadas**, mais orgânicas e fluidas.
- **Núcleo branco-esverdeado em 3 camadas** (`#FFFFFF` → `#8CFFAF` → `#18C352`) na ponta da rajada.
- **Dissipação gradual na cauda** (afinamento + redução progressiva de opacidade) e partículas de rastro, com dissolução nos quadros `F5–F7`.
- **Arquivos:** [b02_v2_projectile_spritesheet.png](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_spritesheet.png) | [b02_v2_projectile_loop.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_loop.gif) | [b02_v2_projectile_travel.gif](file:///C:/Users/Usuario/.gemini/antigravity/brain/80236741-3ce0-4ba1-85b5-3811696c77da/b02_v2_projectile_travel.gif)

---

## 3. Como Desbloquear a Renderização Corporal (Componente A)
1. **Opção 1 (Zero custo, melhor aderência à pose):** Criar conta gratuita no **PixelLab** (`pixellab.ai` — 40 gerações rápidas gratuitas + 5/dia, sem cartão, com API) e fornecer o `PIXELLAB_API_KEY` para gerarmos os 8 quadros a partir da `Idle8` Leste + guia de pose.
2. **Opção 2 (Aguardar reset da cota nativa):** Após o reset do `image-generator` (~168h), rodar o guia `b02_storyboard_body_8frames.png` + `loki_idle_e_tight512.png` + `loki_arcane_hand_e_256.png`.
3. **Opção 3 (Local 6 GB VRAM):** Caso libere ~20 GB no disco `C:\` (ou indique um disco externo/secundário), instalar **ComfyUI + SD 1.5 + ControlNet OpenPose** (compatível com os 6144 MiB da RTX 3050).
