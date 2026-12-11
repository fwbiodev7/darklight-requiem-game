# Pipeline gratuita de arte DARKLIGHT: REQUIEM

## Máquina e limites observados

O driver NVIDIA registrou RTX 3050 com 6.144 MiB de VRAM total e 4.923 MiB livres no início da auditoria. A máquina tinha 15,8 GiB de RAM instalada e 13,62 GiB de disco livre no primeiro teste. O Windows usa Python 3.14, Node, Git e Codex já instalados. A instalação confinada ficou em `../free-art-pipeline-20261210/mcp-venv`. Nenhum modelo novo foi baixado.

## Auditoria dos candidatos solicitados

| Projeto e revisão | Estado observado | Licença e decisão |
|---|---|---|
| [Sprite Forge](https://github.com/Noamcelermajer/comfyui-text-to-sprite-mcp/tree/3a398aa2da4fde1982061c9d9b5b5ac1aaf799e2) | Código revisado e teste offline passou. Handshake e nove ferramentas. `list_profiles` executado. O perfil de animação parte de 8 GB e o setup recomenda 25 GB livres. | MIT para código. Arquivos de modelos e custom nodes precisam de checagem separada. MCP ativado com três ferramentas de inspeção. |
| [Comfy MCP](https://github.com/Comfy-Org/comfy-mcp/tree/42cf0d1ccec128c9c4c2056b8efa0317d30dc73e) | Wrapper 0.11 e comfy-cli 1.30 instalados em venv. 41 ferramentas no handshake. `server_info` retornou erro de execução sem runtime ativo. | AGPL-3.0-or-later ou licença comercial alternativa para o wrapper. MCP ativado com duas ferramentas de leitura. Interface local na porta 8188. |
| [SpriteKiln](https://github.com/brunocpf/spritekiln/tree/864d188071ed45e6f673029d2bc7eb918e17edd7) | Quatro testes do builder passaram. Suíte completa requer Torch. Setup integral documenta até 73 GB. | GPL-3.0 no repositório. Aproveitar workflow seletivo depois de avaliar dependências. |
| [AI-Sprite-Animation](https://github.com/JatCool/AI-Sprite-Animation/tree/174fc878a8387de1419a6876af1c7dffe79df366) | Inspeção do pacote e documentação. SDPose e demais pesos opcionais ficaram fora da instalação. Rig de membros não atende ao contrato artístico de personagens completos. | MIT para código. Estudar como ferramenta auxiliar e verificar licença de cada componente. |
| [puretty-sprites](https://github.com/Lowkey333/puretty-sprites/tree/5057f8103161e98a3f4627ec68e49b708379f40c) | Suíte do MCP passou com 124 aprovados e 34 ignorados após instalar python-dotenv. 143 ferramentas declaradas. Integrações gráficas externas continuam sem teste. | MIT para código. LibreSprite tem licença própria GPL. Usar funções pontuais antes de ligar o conjunto inteiro. |
| [pixelart-mcp](https://github.com/light-vp/pixelart-mcp/tree/391c5d58465067d072180ca5c4416b278a3a304f) | Inspeção de código. 17 testes passaram em um segundo ambiente leve com `mcp<2`. | Sem LICENSE identificada no commit auditado. Uso/redistribuição em produção pendentes de autorização da fonte. |
| [PixelLab](https://www.pixellab.ai/mcp) | Inicialização HTTP respondeu no endpoint oficial. Sem credencial disponível para execução artística. O site anuncia franquia inicial e geração diária limitada. | Serviço por termos próprios. Confirmar elegibilidade efetiva, atribuição e direito de uso para cada ativo. |

As instalações vieram de repositórios oficiais fixados e wheels de PyPI. A auditoria identificou rotas de instalação de modelos, chamadas de serviços, telemetria e ferramentas de execução no ecossistema Comfy. O Codex limita os MCP locais aos métodos de inspeção neste primeiro estágio. Nenhum servidor de laboratório foi publicado para acesso externo.

## Benchmark de Ultimate Loki

A comparação usa células do idle aprovado e a espada mística canônica. FLUX.2 Klein 4B destilado Q4, quatro passos, 768×384, seed 108, duas referências, execução pelo binário local já existente. Pico informado é o total de VRAM ocupada no dispositivo, incluindo o que estava aberto no início.

| Caso | Tempo / Pico | Resultado |
|---|---:|---|
| Caminhada Leste em 8 quadros | 74,8 s / 4.523 MiB | Arma ausente em vários quadros, apoio repetido e escala irregular. |
| Ataque comum Leste | 30,7 s / 4.499 MiB | Direção muda e lâmina cruza células ou se desconecta do punho. |
| Ataque especial Norte | 36,3 s / 4.360 MiB | Costas reconhecíveis. Sequência repete repouso e efeito amarelo/branco difere da referência verde. |

As oito folhas RGB do ZIP do Higgsfield foram conferidas por CRC e inspecionadas em grade de quatro por duas. O Nano Banana 3 manteve mais detalhes do Loki e o ritmo de antecipação, golpe, impacto e recuperação. Oeste replica o Leste espelhado, com a limitação de lateralidade correspondente. O material recebido contém o especial, portanto a comparação de ataque comum com o ZIP é indireta. O ImageGen reproduziu as diagonais aprovadas pelo usuário e revisou Norte/Sul com o quadro do GIF de referência da espada. O benchmark do gerador integrado não disponibiliza a VRAM do serviço. Nenhum dos três ensaios FLUX foi selecionado para os sprites do jogo.

## Higgsfield e auditoria visual

A série Leste/Oeste existente e as duas novas folhas Sudeste/Sudoeste concluíram. Norte, Sul, Nordeste e Noroeste tiveram status NSFW no Higgsfield. O serviço devolve mensagem genérica. O contraste entre resultados com as mesmas referências aponta para revisão do fornecedor, sem identificação da etapa que acionou o filtro. O rascunho de suporte e os IDs estão em `../free-art-pipeline-20261210/HIGGSFIELD-NSFW-SUPPORT-DRAFT.txt`. [Tratamento de falso positivo](https://higgsfield.ai/creator-hub/help-center/troubleshooting/content-flagged-as-nsfw)

Os atlas de produção são PNG RGBA. Cortes inteiros separados pelo vale entre figuras, fundo escuro conectado à borda removido, pivô fixo por direção, proporção uniforme, transparência conferida nos quatro cantos de cada célula. A face e a roupa escura conservam pixels internos. A revisão preserva as 40 poses do Leve1 e escolhe o golpe existente como origem de dano do especial. Os testes Unity e os hashes registrados determinam o estado da importação.

## Próxima ferramenta por nicho

1. **Higgsfield / ImageGen** — personagem fidelizado e folhas direcionais. Guardar saídas e auditar a arma quadro a quadro.
2. **PixelLab** — próxima comparação de pixel nativo e tileset se uma conta com chave e franquia estiver disponível.
3. **Sprite Forge / ComfyUI** — primeiro ensaio seletivo com workflow leve e pesos já presentes. Medir disco e VRAM antes de ativar execução automática no Codex.
4. **Pixelorama / Aseprite** — correção de pixel, pivôs, ícones, atlas e exportações a partir de fontes versionadas.
5. **Darklight Forge** — fila interna com execução por fornecedor, hashes de insumos, associação de células, transparência e Unity em etapa autorizada.

[Pesquisa e matriz de avaliação](DARKLIGHT_ART_PIPELINE_RESEARCH.md)

