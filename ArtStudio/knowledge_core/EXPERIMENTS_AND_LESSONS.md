# DARKLIGHT Knowledge Core — Experiments & Lessons (`EXPERIMENTS_AND_LESSONS.md`)

> **Última atualização:** 2026-12-06 | Registro cumulativo de hipóteses, testes reais, erros e correções validadas.

| Data | Experimento | Resultado | Erro / Limitação Observada | Solução Validada |
|---|---|---|---|---|
| 06/12/2026 | **B01 — Abordagem B (Esqueleto colorido 4×2 + `image-generator`)** | 8 poses inéditas geradas | Cores vermelho/azul do esqueleto tingiram calças/botas; cota `image-generator` esgotou (`429`) | Usar esqueleto monocromático; na Abordagem C, remapeamento restrito à região inferior |
| 06/12/2026 | **B01 — Revisão ChatGPT (78/100 → v2)** | Aderência `99.98%`, `0 px` tremor pés, `12 px` *bob* natural | Manchas brancas entre capa/pernas (`F1,F2,F6`) e halos de borda no JPEG | `clean_background_and_interior_pockets` + remoção seletiva de halo em 2 passagens |
| 06/12/2026 | **B02 — Magia Linhas Temporais v2** | Aprovado conceitualmente | Linhas retas iniciais pareciam geométricas | Substituídas por 4 fios orgânicos ramificados, núcleo branco-esverdeado em 3 camadas e dissipação gradual na cauda |
| 06/12/2026 | **Engine 2.0 — `FLUX.1-Kontext-Dev` (HF ZeroGPU anônimo)** | **SUCESSO REAL** em `F4` sem API key | Primeira seed (`42`) inverteu direção para Oeste (esquerda) | Segunda seed (`108`) com direção explícita `facing RIGHT / East` |
