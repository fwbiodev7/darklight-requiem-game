# DARKLIGHT: REQUIEM — Pesquisa e Viabilidade de Ferramentas Artísticas

> **Hardware medido nesta máquina (`nvidia-smi`):** Windows | `GPU 0: NVIDIA GeForce RTX 3050 (UUID: GPU-f7a24723-a2db-080a-f416-97054d7dcb97)` — `6144 MiB VRAM` (~4092 MiB livres), Driver `610.88` | `Python 3.14.8` | `ImageMagick 7.1.1` | `Node.js` | `Git 2.49.0` | **Espaço livre em `C:\`: ~15.0 GB**  
> **Restrição operacional:** Nenhuma compra, assinatura paga, chamada de API paga ou download massivo realizado sem autorização explícita.

---

## 1. Resumo Executivo de Viabilidade

| Ferramenta / Serviço | Tipo | Custo / Limite Gratuito | VRAM / Disco | Licença Comercial | Automação / API / MCP | Veredito para RTX 3050 (6 GB) + 15 GB Disco |
|---|---|---|---|---|---|---|
| **Antigravity `image-generator` + Python Pipeline** | Nativo (nuvem integrada + local) | Já disponível no ambiente | **0 VRAM local / <50 MB disco** | Uso do projeto | Total (Python + subagente) | **APROVADO IMEDIATAMENTE** — Base do benchmark atual |
| **PixelLab** (`pixellab.ai`) | SaaS + Aseprite + API/MCP | 40 gerações rápidas + 5/dia (pool 20); pago ~$12/mês ou ~$0.04–$0.08/clip | 0 VRAM (nuvem) | Sim (assets são seus) | REST API v1/v2/v3 + MCP | **ALTA PRIORIDADE FUTURA** — Melhor `animate-with-skeleton` (até 256x256); requer conta/API key se passar do gratuito |
| **Retro Diffusion** (`retrodiffusion.ai`) | SaaS + API + Ext. Aseprite | Créditos iniciais gratuitos; ~$0.03–$0.06+/img | 0 VRAM (nuvem) | Sim | HTTP API (`return_spritesheet`) | **VIÁVEL PARA TESTES** — Bom para pixel art pura; pago após trial |
| **SpriteKiln** (`brunocpf/spritekiln`) | Local (ComfyUI + FLUX.2/SD1.5) | Gratuito (open-weight) | **12–24 GB VRAM** (FLUX.2 Klein); 20+ GB disco | Open-source | Nodes ComfyUI | **INVIÁVEL LOCALMENTE** para FLUX.2 (6 GB VRAM e 15 GB disco insuficientes); só workflows SD1.5 caberiam |
| **ComfyUI + SD1.5 + ControlNet OpenPose** | Local (PyTorch CUDA) | Gratuito (open-source) | ~4–5.5 GB VRAM (`--lowvram`, 512x512); **~12–15 GB disco** | Depende do checkpoint | API JSON local / WebSocket | **LIMITADO PELO DISCO (15 GB livres)** — Viável em VRAM (SD1.5 apenas, sem SDXL/Flux), mas arriscado instalar sem liberar espaço |
| **SpriteLab** (`spritelab.dev`) | Web SaaS | Plano web limitado | 0 VRAM | Verificar termos por plano | Web UI | **SECUNDÁRIO** — Menos controle de pivô/referência que PixelLab/ComfyUI |
| **Blender** | Local 3D (poses/OpenPose) | 100% Gratuito (GPL) | ~1–2 GB VRAM / ~1.5 GB disco | Sim (GPL; renders são seus) | Python (`bpy`) headless | **RECOMENDADO** para gerar guias 3D de 8 direções quando liberar ~2 GB |
| **LibreSprite** | Editor Pixel Art Local | 100% Gratuito (GPLv2) | <200 MB RAM / ~50 MB disco | Sim (GPLv2) | CLI básico | **APROVADO** — Substituto gratuito do Aseprite para retoque manual |
| **Pixelorama** | Editor Pixel Art Local (Godot) | 100% Gratuito (MIT) | <300 MB RAM / ~120 MB disco | Sim (MIT) | CLI (`--headless --export --spritesheet`) | **APROVADO** — Excelente CLI headless gratuito |
| **Aseprite** | Editor Pixel Art Local | Pago ($19.99) ou compilar do fonte (uso pessoal) | <200 MB RAM / ~50 MB disco | EULA comercial pago | Melhor CLI + Lua API (`--batch --script`) | **OPCIONAL** — Melhor automação Lua se o usuário adquirir licença |
| **Piskel / Lospec** | Web / Paletas | Gratuito | 0 | MIT / CC | Web / JSON de paletas | **APROVADO** — Lospec excelente para referência de rampas |
| **`proper-pixel-art` / `unfake.py` / `spritefusion-pixel-snapper`** | Pós-processamento de grade | 100% Gratuito (MIT/Apache) | CPU (<200 MB RAM) | Sim | CLI / Python / Rust | **APROVADO** — Essenciais para limpar pixel art gerada por IA |
| **`rembg` (U2Net/BiRefNet) / Chroma-Key** | Remoção de fundo | Gratuito (MIT) | ~1–2 GB VRAM ou CPU / ~180 MB | Sim | Python / CLI | **APROVADO** — Combinado com limpeza de halo em Python |

---

## 2. Análise Detalhada das Categorias

### 2.1 Geração Guiada por Esqueleto e Referência
1. **PixelLab (`api.pixellab.ai/v1/docs`):**
   - Endpoints chave: `estimate-skeleton` (~$0.005/uso) e `animate-with-skeleton` v2/v3 (3 a 15+ quadros, até 256x256, ~$0.04–$0.08/clip).
   - **Limitação para DARKLIGHT:** Célula 1x do `FabiusStories` é `488x488` (personagem ~290 px de altura) e 2x é `976x976` (personagem ~581 px). Como o PixelLab limita a 256x256, exigiria crop justo no personagem (~192x256) e re-centralização, ou uso em personagens menores.
2. **ComfyUI + ControlNet OpenPose + IP-Adapter (Local):**
   - **Fato crítico de hardware:** `nvidia-smi` confirmou **6144 MiB (6 GB)** na RTX 3050 (não 8 GB). Com 6 GB VRAM:
     - **SDXL + ControlNet** e **FLUX / SpriteKiln** causam `CUDA Out of Memory` ou swap extremo.
     - **SD 1.5 + `control_v11p_sd15_openpose` + Pixel Art LoRA** roda em `512x512` com `--lowvram`.
   - **Bloqueio atual:** Restam apenas **15.0 GB livres** no disco `C:\`. Instalar PyTorch CUDA + ComfyUI + modelos SD1.5 consumiria ~12–15 GB, comprometendo a estabilidade do Windows/Unity. Recomendação: só instalar localmente após liberar ao menos 30 GB ou usar disco secundário.

### 2.2 Remoção de Fundo, Grade de Pixels e Consistência
- **Problema histórico em sprites gerados por IA:** pixels semitransparentes na borda (*halos*), grade irregular (*mixels* — pixels de tamanhos diferentes), e variação de altura/pivô entre quadros.
- **Solução adotada no Pipeline Modular:**
  1. Preservar transparência RGBA nativa ou remover fundo sólido via Flood-Fill + Alpha Matting limpo (sem apagar bordas escuras intencionais do contorno).
  2. **Detecção e alinhamento anatômico determinístico** (inspirado no `repack_skin_2x.py` de DARKLIGHT):
     - Medir altura corporal real, altura da coroa/chifres (para poses eretas) e centro pélvico/torso.
     - Travar `foot_from_bottom` no plano do chão (`136 px` em `976x976` / `68 px` em `488x488`), eliminando tremor vertical e mantendo `pivot = (0.5, 0.139344)`.
  3. **Auditoria de paleta e nitidez:** quantização opcional restrita à paleta canônica da forma e inspeção de pixels semitransparentes indesejados.

### 2.3 Conclusão para o Primeiro Benchmark
Para executar as **3 abordagens obrigatórias** agora com **custo zero**, **sem comprometer os 15 GB de disco** e **sem exceder os 6 GB de VRAM**:
- **Abordagem A (Geração Especializada Direta por Referência):** Folha 4x2 (8 quadros) gerada diretamente condicionada nas referências aprovadas de Ultimate Loki (`Idle8` Leste + `Walk_E` + pose de mão arcana).
- **Abordagem B (Geração Guiada por Esqueleto/Poses Biomecânicas):** Construção programática de uma folha-guia de **8 poses esqueléticas/anatômicas** (contato, queda/peso, passagem, ponto alto, alternando perna esquerda/direita e postura conjuradora assimétrica), enviada em conjunto com a referência visual do Ultimate Loki.
- **Abordagem C (Pipeline Híbrido Automatizado):** Seleção/refinamento dos melhores quadros, limpeza de transparência/halos, normalização de escala anatômica pela `Idle8` Leste, travamento de pivô pélvico/pés (`y=840` em `976x976`), estabilização de silhueta/rosto/chifres, e geração das duas variantes finais (**sem efeitos mágicos** e **com energia arcana verde orgânica**).
