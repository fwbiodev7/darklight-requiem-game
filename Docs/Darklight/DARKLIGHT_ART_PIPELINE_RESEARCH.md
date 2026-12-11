# Pesquisa da produção artística de DARKLIGHT: REQUIEM

10/12/2026. O Higgsfield com Nano Banana 3 é a fonte principal para personagens. A primeira alternativa de geração para Ultimate Loki é o ImageGen com referência rigorosa. O ensaio local com FLUX.2 Klein ainda não atingiu o mesmo padrão de identidade, arma e passada.

## Avaliação de 0 a 10

A escala vai de 0 a 10, com 10 favorável em todos os itens, inclusive custo baixo. As notas para ferramentas auxiliares refletem o desempenho na tarefa correspondente. Marcas `D`, `I` e `T` indicam documentação, inspeção ou teste direto. No complemento técnico há distinção entre teste de transporte, teste de código e geração.

| Ferramenta | Evidência | Arte | Ref. | Quadros | Pixel | Anatomia | Animação | Codex | Unity | Custo | Uso de contexto | Local/grátis | Licença comercial |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Higgsfield / Nano Banana 3 | T | 9 | 9 | 8 | 7 | 8 | 7 | 9 | 7 | 6 | 8 | 3 | 6 |
| Codex ImageGen | T | 8 | 8 | 7 | 7 | 7 | 7 | 10 | 7 | 7 | 8 | 3 | 7 |
| PixelLab | D | 8 | 7 | 8 | 9 | 7 | 8 | 8 | 8 | 8 | 8 | 7 | 8 |
| Sprite Forge | I/T | 7 | 7 | 7 | 9 | 7 | 8 | 9 | 8 | 9 | 8 | 6 | 7 |
| ComfyUI + Comfy MCP | I/T | 7 | 8 | 7 | 7 | 8 | 8 | 9 | 8 | 9 | 8 | 7 | 7 |
| FLUX.2 Klein 4B local | T | 6 | 5 | 4 | 5 | 5 | 4 | 8 | 6 | 10 | 5 | 9 | 8 |
| SpriteKiln | I/T | 7 | 7 | 7 | 8 | 7 | 8 | 7 | 8 | 8 | 7 | 4 | 7 |
| AI-Sprite-Animation | I | 6 | 7 | 8 | 6 | 7 | 7 | 5 | 9 | 8 | 6 | 5 | 8 |
| puretty-sprites | I/T | 7 | 8 | 7 | 9 | 7 | 7 | 8 | 8 | 9 | 8 | 8 | 8 |
| pixelart-mcp | I/T | 5 | 5 | 7 | 9 | 4 | 5 | 8 | 7 | 9 | 8 | 9 | 2 |
| Ludo.ai | D | 7 | 6 | 6 | 7 | 6 | 7 | 8 | 7 | 6 | 7 | 5 | 7 |
| Scenario | D | 8 | 8 | 7 | 7 | 7 | 7 | 7 | 7 | 4 | 7 | 3 | 7 |
| Stable Diffusion + ControlNet | D | 7 | 8 | 6 | 6 | 8 | 6 | 7 | 7 | 9 | 6 | 8 | 5 |
| Aseprite | D | 9 | 10 | 9 | 10 | 8 | 9 | 8 | 9 | 6 | 9 | 7 | 8 |
| Pixelorama | D | 8 | 10 | 9 | 10 | 8 | 9 | 6 | 9 | 10 | 9 | 10 | 10 |

As notas são estimativas de adequação ao DARKLIGHT. Em particular, anatomia nos editores manuais depende da arte do operador. Qualidade comercial depende dos termos do serviço, do modelo, dos pesos e das referências. Licença do código e direitos sobre uma sprite são avaliações distintas.

## Ferramentas por etapa

1. **Personagens e movimentos principais** — Higgsfield, uma folha por job, mesmo modelo nas direções do lote. Preserve o idle como referência de corpo, a arma aprovada como referência de equipamento e a caminhada boa para escala, densidade de pixels e cadência. O ImageGen produziu as diagonais Nordeste e Noroeste aprovadas com esse método. [Higgsfield MCP](https://higgsfield.ai/mcp)
2. **Pixel art nativa, sprites pequenos e tiles** — PixelLab é o primeiro candidato para tiles, visual top-down e atlas com pixel nativo. A referência oficial anuncia ferramenta de animação e tilesets. O plano gratuito é limitado e exige chave para teste autenticado. Ludo serve para conceitos, mapas e iteração rápida. Scenario serve para famílias de cenários ou interface com ajuste de estilo quando houver verba e direitos conferidos. [PixelLab MCP](https://www.pixellab.ai/mcp) · [Ludo API e MCP](https://ludo.ai/docs/api-mcp) · [Scenario](https://help.scenario.com/articles/4280773511-train-a-consistent-character-model)
3. **VFX e pose controlada** — ComfyUI serve para fluxos com pose, profundidade e bordas via ControlNet e processamento de imagens. Sprite Forge e SpriteKiln são candidatos para mapas normais, partículas e folhas auxiliares. Comparar cada fluxo no hardware antes de aprovar personagens. [ComfyUI](https://github.com/comfyanonymous/ComfyUI) · [ControlNet](https://github.com/lllyasviel/ControlNet) · [Sprite Forge](https://github.com/Noamcelermajer/comfyui-text-to-sprite-mcp) · [SpriteKiln](https://github.com/brunocpf/spritekiln)
4. **Retouches de pixel, ícones e HUD** — Pixelorama é gratuito. Aseprite traz automação em CLI e scripts, com licença própria. Para animação, preferir quadros-chave, temporização e retoque de quadros inteiros. Interpolação de vídeo pode borrar pixels ou deformar armas. Validar na resolução nativa, com nearest-neighbor e pivô fixo. [Pixelorama MIT](https://github.com/Orama-Interactive/Pixelorama/blob/master/LICENSE) · [Aseprite CLI](https://www.aseprite.org/docs/cli/) · [Aseprite EULA](https://github.com/aseprite/aseprite/blob/main/EULA.txt)
5. **Recorte e Unity** — Medir separação entre quadros, remover só o fundo conectado às bordas e aplicar alpha. Conferir silhueta, caixa de recorte, escala corporal, raízes e transição de idle em folha e GIF. Importar com filtragem Point e sem mipmaps. Os scripts de auditoria e o monitor de disco fazem parte da validação.
 
## Catálogo, integração e custos

O Higgsfield está disponível como plugin conectado. A consulta ao catálogo no chat retornou sem correspondências para os candidatos prioritários. Sprite Forge e Comfy MCP estão configurados como MCPs locais do Codex, com ferramentas limitadas conforme o relatório de instalação. O endpoint PixelLab respondeu à inicialização HTTP. A entrada `darklight_pixellab` está configurada e desativada até existir uma chave e acesso verificado às ferramentas. Ferramentas em GitHub ou com URL MCP usam instalação/configuração própria. [Codex MCP](https://learn.chatgpt.com/docs/extend/mcp?surface=cli)

Para o ChatGPT, um app personalizado pode consumir um MCP aprovado via HTTPS ou Secure MCP Tunnel, conforme o plano e as permissões. Manter as credenciais fora do projeto e expor somente ferramentas de geração, consulta e resultados autorizadas. Para o Darklight Forge, usar um adaptador que registre ID do job, modelo, versão, custo estimado, hashes de referências e estado da auditoria. O aplicativo local poderia reaproveitar o fluxo de recorte e exportação antes de oferecer alterações na Unity. [Apps personalizados com MCP](https://developers.openai.com/api/docs/guides/custom-mcp-server)

Na conta testada, Nano Banana 3 estimou 0,75 crédito por folha. A fila foi de 3,25 para 1,75 crédito, uma diferença de 1,50 para dois resultados concluídos. Sem assinatura nova. Os recursos locais existentes evitaram baixar pesos adicionais. Veja a licença de saída de cada serviço antes de distribuição. [Termos do Higgsfield](https://higgsfield.ai/terms-of-use) · [Termos do Scenario](https://www.scenario.com/terms-and-conditions) · [Ludo FAQ](https://ludo.ai/docs/faq)

## Ganho operacional

No lote de oito direções, produzir folhas de oito quadros aciona oito jobs em vez de 64 jobs independentes por quadro, uma redução de 87,5% no número de envios sob essa hipótese. Tempo humano estimado de preparação passa de 64 decisões de enquadramento de cerca de 1,5 minuto para oito verificações por folha de 5–8 minutos, ou de 96 para 40–64 minutos antes de retrabalho. O total real depende do índice de aceitação e dos falsos positivos. A cota de tokens não foi medida por metodologia comparável. Reuso de prompts, saídas compactas e recorte automatizado diminuem intervenções.

[Instalação, benchmark e auditoria das alternativas gratuitas](DARKLIGHT_FREE_ART_PIPELINE.md)

