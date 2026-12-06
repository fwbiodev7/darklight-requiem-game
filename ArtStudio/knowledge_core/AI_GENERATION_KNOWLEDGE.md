# DARKLIGHT Knowledge Core — AI Generation & Local Engine (`AI_GENERATION_KNOWLEDGE.md`)

> **Última atualização:** 2026-12-06 | **Hardware medido:** `NVIDIA GeForce RTX 3050 (6144 MiB VRAM)`, `C:\` com `~9.21 GB` livres.

## 1. Matriz Real de Provedores (Testados em 06/12/2026)
| Provedor | Autenticação | Custo | Suporte a Referência | Estado Real Medido |
|---|---|---|---|---|
| **PublicGradioProvider (`black-forest-labs-flux-1-kontext-dev.hf.space`)** | Nenhuma | $0 (ZeroGPU anônimo) | **Sim (image-to-image)** | **OPERACIONAL** — Gerou `F4` real preservando identidade do Ultimate Loki |
| **PollinationsProvider (`image.pollinations.ai`)** | Nenhuma | $0 | Não (text-to-image) | **OPERACIONAL** (HTTP 200; útil para conceitos/efeitos/cenários, não para trava exata de personagem) |
| **PublicGradioProvider (`qwen-qwen-image-edit.hf.space`)** | Nenhuma | $0 | Sim | Instável no teste (`error: null` no SSE) |
| **NativeImageGeneratorProvider** | Nativo | $0 | Sim | **BLOQUEADO** (`HTTP 429 RESOURCE_EXHAUSTED`, ~168h) |
| **StableDiffusionCpp + FLUX.2 Klein 4B (`4.98 GB`)** | Nenhuma | $0 | Sim (`--ref-image`) | **BLOQUEADO POR ESPAÇO** (`9.21 GB` livres em `C:\`; requer ~5.1 GB + margem SO) |
| **SD 1.5 + T2I-Adapter OpenPose + IP-Adapter Plus** | Nenhuma | $0 | Sim | **BLOQUEADO POR ESPAÇO** (~6.7–7.5 GB totais com PyTorch CUDA) |
| **PixelLab API / MCP** | Token gratuito | 40 rápidas + 5/dia | Sim (`estimate-skeleton`, `animate-with-skeleton`) | Requer cadastro/token do criador (até 200×200 grátis) |

## 2. Boas Práticas Validadas para Prompts de Edição (`FLUX.1-Kontext`)
- Sempre fornecer a referência sobre **fundo branco sólido** (`#FFFFFF`).
- Especificar direção explícita (`facing RIGHT toward the right edge of the frame`), pés apoiados no chão e ausência de espada (`NO sword, empty hands`).
- Evitar esqueletos coloridos diretamente como entrada de difusão se não houver ControlNet separado, pois cores vivas (vermelho/azul) contaminam a paleta da roupa.
