# DARKLIGHT Knowledge Core — Experiments & Lessons (`EXPERIMENTS_AND_LESSONS.md`)

> **Última atualização:** 2026-12-06 | Registro cumulativo de hipóteses, testes reais, erros e correções validadas.

| Data | Experimento | Resultado | Erro / Limitação Observada | Solução Validada |
|---|---|---|---|---|
| 06/12/2026 | **B01 — Abordagem B (Esqueleto colorido 4×2 + `image-generator`)** | 8 poses inéditas geradas | Cores vermelho/azul do esqueleto tingiram calças/botas; cota `image-generator` esgotou (`429`) | Usar esqueleto monocromático; na Abordagem C, remapeamento restrito à região inferior |
| 06/12/2026 | **B01 — Revisão ChatGPT (78/100 → v2)** | Aderência `99.98%`, `0 px` tremor pés, `12 px` *bob* natural | Manchas brancas entre capa/pernas (`F1,F2,F6`) e halos de borda no JPEG | `clean_background_and_interior_pockets` + remoção seletiva de halo em 2 passagens |
| 06/12/2026 | **B02 — Magia Linhas Temporais v2** | Aprovado conceitualmente | Linhas retas iniciais pareciam geométricas | Substituídas por 4 fios orgânicos ramificados, núcleo branco-esverdeado em 3 camadas e dissipação gradual na cauda |
| 06/12/2026 | **Engine 2.0 — `FLUX.1-Kontext-Dev` (HF ZeroGPU anônimo)** | **SUCESSO REAL** em `F4` sem API key | Primeira seed (`42`) inverteu direção para Oeste (esquerda) | Segunda seed (`108`) com direção explícita `facing RIGHT / East` |
| 06/12/2026 | **Forge RTX 3050 A/B — `FLUX.2 Klein Base 4B` (`20 passos`, `CFG 4.0`, `euler`)** | **26% mais rápido** (`69,66s → 51,53s` em `512×512`) | Baseline sem flags levava `69,66s` por quadro | `--flash-attn on --cache-mode easycache` no `sd-cli.exe` Vulkan (`da1c031`) mantendo qualidade visual idêntica |
| 06/12/2026 | **Forge RTX 3050 Turbo 4×2 (`1024×512`, `20 passos`)** | Folha completa em `87,66s` (`99,3%` paleta, `0 px` tremor pés) | Alta consistência de identidade, porém baixa variação de passada (`IoU 0.72–0.88`) | Usar **Turbo** para protótipo/silhueta e **Precisão (`512×512`/quadro, `51,53s`)** para poses de ação/ataque |
| 06/12/2026 | **Forge 5.0 — `FLUX.2 Klein Distilled 4B` (`4 passos`, `CFG 1.0`, `--flash-attn on`)** | **`25,09s`** em `512×512` (**2,8× mais rápido que baseline**) | Pequenas faíscas azuis nos dedos; requer limpeza/VFX separado | Adotar `klein_distilled` para prototipagem rápida e `klein_base` para detalhamento final |
| 06/12/2026 | **Forge 5.0 — `sd-server.exe` residente (`127.0.0.1:1234`)** | Inicialização em **`0,58s`**, `/v1/models` `HTTP 200` | Mantém pesos residentes em RAM/VRAM entre chamadas | Integrado em `persistent_engine.py` com fallback automático para `sd-cli.exe` |
