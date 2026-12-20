---
name: darklight-gothic-eclipse
description: Melhorar e validar a atmosfera Gothic Eclipse do DARKLIGHT nos mapas existentes, com luar, chuva, névoa, profundidade e efeitos reversíveis. Use para direção visual e integração atmosférica, preservando pixel art e leitura do combate.
---

# Gothic Eclipse

Leia `Docs/Darklight/SKILLS-CONTEXTO-20261104.md` a partir da raiz. Consulte `Docs/Darklight/GOTHIC-ECLIPSE-REFERENCIAS-20261102.md` para localizar a referência aprovada e `GOTHIC-ECLIPSE-ESCOPO-ENXUTO-20261102.md` para limites ainda compatíveis com a ordem atual. Inspecione a imagem inteira antes de julgar semelhança.

## Reutilizar infraestrutura

Inspecione `Assets/Darklight/Runtime/Campaign/DarklightAtmosphereController.cs`, shader/atlas, câmera e render pipeline assets realmente usados por Graphics/Quality Settings. URP no manifesto não comprova Renderer2D ativo em toda qualidade. Não recrie o controlador nem instale outra pipeline por conveniência.

Pacotes Antigravity são insumos: conferir relatório, manifesto, hashes, bases e conflitos antes de integrar somente o necessário. Patch com preflight falho não é implementação validada. Evite Attach, materiais e renderizadores duplicados.

## Comparação visual

Capture região 0 no mesmo enquadramento com efeitos desligados/ligados. Trabalhe luar azul-prateado, sombras/profundidade, névoa rasteira/em camadas, chuva em planos e iluminação dramática; reflexos molhados e partículas devem servir à referência. Relâmpagos controlados não podem ocultar telegráficos de combate. Use camadas/máscaras que preservem pele, olhos, personagens e HUD.

Não refaça mapas, geometria, colisores ou enquadramento aprovado. Não aplique tint global que transforme o personagem. Preserve contornos, clusters e resolução; não copie defaults de câmera externos. No caminho URP, verifique seu PixelPerfectCamera antes de cogitar pacote standalone.

## Integração

Compare referência e cena anterior na resolução de jogo. Valide desligar, intensidade/qualidade zero, pausa, mudança de região, load e reentrada: restauração de cores, sem renderizadores órfãos/componentes acumulados. Confira teto existente de 88 renderizadores de chuva antes de alterar orçamento; documente eventual necessidade de mudança.

Meça custo informando hardware, cena, duração e condições; não declare 60 FPS por estimativa. Só estenda para regiões 1–9 após revisão autônoma e correção da região 0. Entregue comparação visual, parâmetros, reversibilidade, medições e lacunas. Código compilado ou preset criado não certifica atmosfera aprovada.

## Graphic Evolution 4.0 — piloto da Rua das Cinzas (0.5.1)

A ordem de 20/12/2026 substitui a expansão autônoma. Manter o piloto na região 0. Apresentar evidências e aguardar observações e aprovação explícita do usuário antes de aplicar aos mapas 2–10.

1. Conferir Renderer2D da qualidade ativa e origem de cada shader e material carregado. Em player incremental, conferir também o conteúdo de StreamingAssets. Um shader alterado em Assets pode continuar antigo no executável.
2. Usar o relógio e a intensidade do Gothic Eclipse. Ancorar reflexos no mundo, aproveitar a luz real e limitar a superfícies molhadas. Preservar detalhes de pedras, silhuetas, olhos e pistas de combate. Distinguir normais de textura e normais derivadas da luminância. Identificar o que reflete de fato e não chamar brilho de reflexão de cena.
3. Verificar níveis 0–3, intensidade zero, pausa, flashes reduzidos, desativação, saída e retorno. Limpar parâmetros globais ao sair. Evitar alocação por quadro, materiais por instância e outra câmera sem medição.
4. No player com save isolado, usar o mesmo enquadramento, preset, resolução, limite de FPS e hardware em A/B/B/A. Guardar originais de 1920×1080. Aquecer antes, excluir PNG e carregamento da amostra, registrar quadros, duração, FPS, p95 e pico de memória dedicada pelo PID. Diferenciar VRAM de RAM residente. Para 120 FPS o orçamento é 8,33 ms por quadro. Reportar variação e falhas.
5. Conferir em movimento na chuva e ao trocar de direção. Registrar separadamente evidência visual, testes funcionais e custo. Uma comparação de exploração não valida chefes nem combate. Uma aprovação técnica não substitui a aprovação visual solicitada.
