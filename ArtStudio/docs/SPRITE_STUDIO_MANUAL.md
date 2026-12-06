# DARKLIGHT SPRITE STUDIO 1.0 — Manual, Pesquisa de APIs e Arquitetura

> **Aplicação local:** `ArtStudio/sprite_studio/server.py` | **Inicializador:** `Start-SpriteStudio.ps1` (`http://127.0.0.1:8765`)  
> **Branch isolada:** `antigravity/art-studio-benchmark` (custo zero, `FreeOnlyMode = True`, zero integração automática ao Unity).

---

## 1. Pesquisa de Projetos Open-Source e APIs Gratuitas

### Projetos Open-Source Estudados
- **`alanfrigo/pixel-studio`:** Editor multiplataforma em camadas e frames com exportação de spritesheets.
- **`daybun.com/pixel-engine`:** Geração de pixel art retrô open-source (MIT).
- **`brunocpf/spritekiln`:** Node pack ComfyUI (FLUX.2 Klein requer 12–24 GB VRAM; inviável localmente na RTX 3050 de 6144 MiB).
- **`leejet/stable-diffusion.cpp`:** Binário CUDA Windows (~130–140 MB) com `--ref-image`, `--offload-to-cpu` e `--vae-tiling` (MIT).
- **`wuciqiang/awesome-ai-sprite-tools` & `yir-ai/free-image-generation-apis`:** Catálogos de ferramentas de sprites e roteadores de APIs.
- **`learn-anything.xyz`:** Plataforma open-source (`colinhacks/learn-anything.xyz`) verificada ao vivo (`HTTP 200`).

### APIs Gratuitas Testadas ao Vivo (06/12/2026)
| Provedor | Auth / Token | Estado Real Testado | Observações |
|---|---|---|---|
| **Hugging Face `FLUX.1-Kontext-Dev`** | Não (ZeroGPU anônimo) | **OPERACIONAL** (até cota ~2 min/dia IP) | Gerou `F4 seed=108` real do Ultimate Loki com preservação de identidade |
| **Pollinations (`image.pollinations.ai`)** | Não | **OPERACIONAL** (HTTP 200 `image/jpeg`) | *Text-to-image* apenas; útil para cenários/conceitos, sem trava de personagem |
| **OVHcloud AI Endpoints (SDXL)** | Não | **`HTTP 429 Too Many Requests`** | Endpoint `stable-diffusion-xl-base-v10` legado/limitado no catálogo OVH |
| **Hugging Face `Qwen-Image-Edit`** | Não (ZeroGPU) | Compartilha cota ZeroGPU (`error: null` após limite) | Mesmo pool de cota anônima por IP |
| **PixelLab / Agnes / Zhipu CogView / SpriteCanvas** | **Exigem conta/token** | Não usados (regra de zero contas/tokens) | PixelLab oferece 40 rápidas + 5/dia grátis (até 200×200) se o criador fornecer token |

---

## 2. Otimização de Armazenamento (Estimativa Segura)
- A worktree `art-studio-benchmark` ocupa **`4,67 GB`** (`Assets/` sozinho = **`1,93 GB`**, enquanto `ArtStudio/` inteiro ocupa apenas **`31,74 MB`**).
- **Solução recomendada (não executada automaticamente):** habilitar `git sparse-checkout set --cone ArtStudio Docs Tools` na worktree experimental `art-studio-benchmark` economizaria **~`4,5 GB`**, mantendo `Assets/` apenas em leitura no checkout principal sem excluir nenhum arquivo original.

---

## 3. Como Iniciar e Usar (Para Criador e Codex)
1. Executar `ArtStudio/sprite_studio/Start-SpriteStudio.ps1` (abre `http://127.0.0.1:8765`).
2. **12 Módulos Integrados:** Personagens (6 perfis canônicos + cadastro de skins/inimigos), Referências, Editor de Poses, Gerador de Sprites (`FreeOnlyMode`), Gerador de Spritesheets (`4×2`, `488×488`/`976×976`), Editor de Animações (Timeline, Loop, Onion Skin, Mapa Real, Pivô, Âncora de Emissão, Hitbox), Estúdio de VFX (*Linhas Temporais v2*), Provedores, Auditoria, Knowledge Core, Histórico/Fila Persistente (`F4 seed=108` já em cache) e Exportação Isolada para Unity.
3. **Testes Automatizados:** `python -m unittest ArtStudio/sprite_studio/test_sprite_studio.py -v`.
