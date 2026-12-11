# DARKLIGHT: REQUIEM — retomada pelo AI Game Dev • 11/12/2026

**Prioridade absoluta: Lady 2.0 como arqueira aliada de Fabius.** O usuário transferiu ao AI Game Dev a implementação restante, os testes e a nova build Windows. A última build jogável continua sendo a 0.1 pré-oficial. A solicitação de aliada substitui o conceito inicial de inimiga.

## Retomada segura

- Trabalhe em `C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/tech-stab-20261201` com a Library aquecida. Leia o histórico local em `Docs/Darklight/HANDOFF-CODEX-GPT63-20261211.md` e o pedido completo em `C:/Users/Usuario/.codex/attachments/4fae6c6e-7b24-457e-9fa4-a57c5e1eb62d/Texto colado.txt`.
- Base pública do jogo `fb1a10de`. A cópia aquecida está em `antigravity/tech-stabilization-20261201` sobre `60bcb6bc`, com trabalho local do Freebuff e outros agentes. Segurança local `codex/lady2` em `845a3190019d78395da170b41997fee62348ff8b`. Preserve também `checkpoint/techstab-20261211` em `b823bdec`, `checkpoint/main-20261211` em `02a6e486`, `checkpoint/aliancas-20261211` em `5a55002b`, `checkpoint/forge-20261211` em `b6a075e1` e `checkpoint/mapremaster-20261211` em `f37c4f92`.
- Confira `git worktree list`, `git status -sb` e `git log --left-right --oneline origin/main...codex/lady2`. As histórias divergiram. Preserve o índice e os arquivos locais. Evite reset, clean, troca de branch na cópia suja e push forçado. Registre incrementos da Lady e reconcilie seletivamente com a main atualizada, verificando o diff final para impedir exclusões e regressões de conteúdo posterior. O snapshot e os caminhos de trabalho são locais.

## Arte disponível e estado real

Há uma folha candidata de idle. Revisão quadro a quadro, importação, integração e validação da nova Lady estão pendentes. Nesta etapa o código do jogo e o executável continuam na versão anterior. Fontes locais com SHA-256 para conferência:

- Identidade, proporções e equipamento — `C:/Users/Usuario/Downloads/WhatsApp Image 2026-12-11 at 12.04.51 PM.jpeg` — `51E1D3EB1036428E63D0B488BEBA9C835A4FBDC768CF1FF262B005B6E55BECC5`.
- Oito poses do disparo — `C:/Users/Usuario/Downloads/WhatsApp Image 2026-12-11 at 12.14.51 PM.jpeg` — `457C00C5E1C7E7D8E290F7B8A2452CE2439D0208D1AB38D10059CDECDFF05166`.
- Idle candidato — `C:/Users/Usuario/.codex/generated_images/01a2607e-d8ca-7410-96cc-bddfa9947f3c/exec-d749d8c9-2592-4d78-bd0d-79a34994d904.png` — `7E7F243C02EC4B6A84D136B823F3CD26FA922BC197F9A8B831094B2D39BB2B45`. Grade pretendida 4 × 2, S, SO, O, NO, N, NE, L, SE. Confirme a orientação visual antes de mapear.

## Ordem de execução

1. Rastreie a entrada da Lady já existente em `Assets/Darklight/Runtime/Campaign/` por `DarklightCampaignAllies.cs`, `DarklightCampaignAlly.cs` e `DarklightBloodAlliance.cs`. Valide recrutamento, acompanhamento, progressão, salvamento e recarga nas formas de Fabius. Evite duplicar entidades.
2. Integre primeiro um ciclo jogável da aliada. Ela acompanha e protege Fabius, seleciona inimigos, mantém distância, busca linha de visão, recua e esquiva respeitando colisões. Sincronize aviso, preparação, tensão, lançamento em um único quadro, trajetória, impacto, recuperação e intervalo. Interrompa a ação em dano ou morte conforme as regras do jogo. Verifique alvos, obstáculos e fogo amigo. Reutilize `Character/DarklightCharacterView.cs`, `World/DarklightProjectilePresentation.cs` e `DarklightCombatFX.cs` para apresentação e efeitos, com áudio existente e testes silenciosos.
3. Complete a matriz de oito direções para idle, caminhada, preparação, tensão, disparo, recuperação, dano, esquiva/reposicionamento e morte. Use o gerador integrado solicitado. Revise figuras inteiras, rosto, cabelo, capa, arco, aljava, escala ligeiramente abaixo de Ultimate Loki, densidade de pixels, pivôs de pé, anatomia, transparência e bordas. Preserve o equipamento no quadro inteiro. Mantenha candidatas fora de Assets até a revisão. Confirme a seleção real dos sprites em movimento e o vínculo com as ações no jogo.
4. Rode testes direcionados e PlayMode silencioso com saves isolados. Cubra direções, alvo bloqueado, reposicionamento, interrupções, impacto único, dano, morte e persistência. Registre evidências e exceções. Reserve tempo para empacotar e testar. Ultimate Sylvie é etapa posterior à Lady validada, condicionada à margem disponível, com transformação automática em Deus das Histórias e retorno seguro à forma normal.

## Resultados finais da rodada anterior

Em `../playtest-0.1-20261211/`, `captures/combat-art.json` passou com 32 caminhadas e 16 casos de Time Severance. Esses resultados são da 0.1. `e2e/receipt.json` falhou no checkpoint 3 perto de (-17.05, -16.89). `perf/ready.txt` registra bloqueio por foco. Investigue especificamente esses pontos antes de repetir suítes.

`integration/gothic-lighting.json` reportou zero luzes, apesar da cena iluminada na captura. Diagnóstico pendente. Compare a cena ativa, o instante da coleta e os tipos de luz contados em `Assets/Darklight/Runtime/Campaign/DarklightIntegrationFixesCheck.cs` com a iluminação usada na cena e a captura do mesmo quadro. Verifique se falha o efeito ou a checagem antes de alterar o jogo.

## Build e entrega a cargo do AI Game Dev

Preserve `../build-0.1-pre-oficial-20261211/Windows/DarklightRequiem.exe`. Referência anterior LZ4HC de cerca de 2,7 GB e 1.344 s. Última leitura de disco de cerca de 37 GiB livres. Confira novamente antes de executar, mantenha 20 GB livres, estime temporários e saída abaixo de 5 GB por operação, use o monitor de crescimento de 4 GB e uma Unity por vez. Depois de integrar e testar, execute na cópia aquecida em um destino novo:

```powershell
$dir = Join-Path (Resolve-Path ..) 'build-lady2-20261211'
if (Test-Path $dir) { throw 'Escolha outro destino para preservar a build existente' }
New-Item -ItemType Directory -Path $dir
& ./Tools/maintenance/Invoke-UnityDiskBudget.ps1 -ProjectPath . -EditorPath 'C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe' -LogFile "$dir/build.log" -EditorArguments @('-nographics','-quit','-executeMethod','Darklight.Editor.DarklightLuciusTestBuild.Build','-darklightCompressHigh','-darklightLuciusOutput',"$dir/Windows")
```

Confirme sucesso no log e abra o novo executável com renderização, áudio silenciado e `--darklight-isolated-session <pasta-de-save-nova> --darklight-integration-check <pasta-de-evidencias-nova>`. Observe a Lady na campanha, confira cada ação e direção, colisões, progressão e logs. Valide o conteúdo exato a publicar, faça commit e push na main e confirme o hash remoto. Exclua builds, caches, saves, projetos externos e artes reprovadas do Git. Capture GIFs in-game após garantir a build e os commits. Informe caminho do executável, hash, evidências e lacunas. Respeite a reserva semanal de 5% do Codex.
