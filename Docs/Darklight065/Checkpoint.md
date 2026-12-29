## 27/12/2026 • Retomada 2

Ver [relatório de inspeção e pendências](RETOMADA-2-20261227.md). Branch codex/divine-identity-10, commits cc1af230 e c7a498f3. EditMode 64/64, PlayMode 11/11 e Windows smoke3 aprovado. APK pendente de provisionamento, aceite e teste. Sem nova retomada automática.

# Checkpoint técnico · 25/12/2026

Branch local codex/veil065 em ../work/veil065. Base origin/main 6003cfd3, diferença para a6a9beab restrita ao handoff. Sem publicação. Checkout seletivo com Assets, Packages, ProjectSettings, Website, documentação e manutenção. Library é junction compartilhada. Não abrir dois editores. Builds 063 e 064 preservadas. Unity 6000.6.0f1, URP 17.6.0. Reserva semanal não mensurável nesta interface.

## Alterações verificadas
- d6e6ba7d acessa MicroartTexture em vez de refletir activeMicroart, preserva busca sem ordenação em seis chamadas e protege o domínio de pow no shader. Nenhuma alteração de sprite, pivô, encontro, velocidade de ataque ou save.
- e99afd27 ajusta testes ao relógio de combate, último tick de contato, recuperação, segundo pulso, Journal e hooks musicais retirados em bc8a0541. O teste antigo de prioridade foi substituído por preservação do evento. Revisão do mapa 08 adaptada a ApprovedMaps, com armazenamento isolado. PlayMode ainda não executado.
- Subagentes audit, systems e world revisaram respectivamente histórico e janelas, controles e sistemas, regiões e mapa 08. A coordenação integrou e executou uma Unity por vez.

|Execução focada EditMode|XML em ../work a partir do checkout original|Resultado|
|---|---|---|
|HD, shader, Lucius e íris|veil-tech065.xml|11/11|
|Combate, formas e controle lógico|veil-combat065.xml|34/34|
|Renderização de pele, aura e íris|veil-gpu065b.xml|3/3|

48 nomes distintos aprovados. Entre as 25 falhas do XML 064, 22 passaram pelo mesmo nome e uma foi substituída após retirada da funcionalidade. Duas dependem de áudio ausente (RockTheme, RequiemTheme e metal-in-the-night-def-lev). Não baixar nem enfraquecer as verificações. Sem reprodução, teste físico de controle ou certificação da suíte inteira. Primeira tentativa de GPU interrompida por ILPPTrigger sem pipe, repetição bem-sucedida. Monitor Invoke-UnityDiskBudget com corte em 4 GB. Pico observado na primeira execução de 824209408 bytes. Metadados gerados separados em ../work/qa-veil065/unity-generated.

294 caminhos de normal maps distintos, dimensões dos 588 PNG e prefixos SHA-256 de 16 hexadecimais das 294 fontes conferidos contra manifest.json. Sem prova do formato residente em GPU. Comparador local testado no Chrome com 1280 e 375 px, dez fundos, inversão e demonstração. Os scripts auxiliares estão em ../work/qa-veil065. O site candidato usa caminhos relativos da worktree. Não publicar essa pasta diretamente.

## Próxima etapa técnica
1. Após autorização de Play, executar somente DarklightMap8ReviewTests com armazenamento isolado, monitor, silêncio e sem áudio. Validar rotas, colisão, pausa, limites de partículas, checkpoint e concorrência da tecla E. Conferir também os avisos FindFirstObjectByType onde a seleção depende da ordem. Recompilar o shader no player DX11/12 antes de declarar o aviso eliminado.
2. Seguir [plano dos sistemas](Sistemas.md) para migração versionada e desafios. Não alterar a contagem antes de testar saves antigos e Obsidiana. Medir base 064 em condições iguais antes de comparar custos. Ainda faltam campanha E2E, build, benchmark e teste humano.
3. Só depois das correções técnicas, obter capturas reais das dez regiões e iniciar conceitos e movimentos. O piloto proposto é 06. Rajada, defesa, ascensão, santuário, partículas, reorganização das homenagens, GIFs e trailer seguem pendentes. O comparador atual mostra fundos de origem. Não houve geração ou importação de arte.

## Roteiro de teste humano
Em perfil descartável, orientar um jogador novo a chegar ao primeiro checkpoint sem instruções verbais. Registrar tempo, desvios e confusão de ícones. No observatório, pedir que descubra o peregrino e use o checkpoint em sequência. Registrar qual interação esperava e qual recebeu. Em combate, pedir para apontar preparação, contato e defesa e repetir com densidade mínima. Comparar teclado e controle. Registrar resolução, dispositivo, versão, mapa, tempo, relato literal e evidência consentida. Não registrar resultado antes da sessão.

## 27/12 • 17h • 0.6.6 em andamento
[Prioridade APK na retomada de 22h27](RETOMADA-066-ANDROID.md). Alterações locais em validação, não publicadas.
## Entrega local 0.6.6 • 27–28/12/2026
Prioridade atual do dono atendida em ../build-0.6.6-pre. PC Windows/Jogar-066.cmd completo D3D11, pc4.log exit 0, 294 BC5, 1 aviso opcional com.unity.pipeline sem RuntimePipelineConfig. Android/Darklight-Requiem-0.6.6-pre.apk verificado, assinatura v2, 698444165 bytes, ARM64 IL2CPP. apk2.log saiu -1 pelo limite após cópia, hash idêntico ao Gradle, CRC íntegro. Sem aparelho ADB. Guias e SHA256 por plataforma. Trovoada/after-east-lights-on.gif, comparação e esquiva geradas da Unity. Teste capture2.xml passou após corrigir ciclo das luzes no capturador. BC7 temporário em 1213 folhas de cor no PC, restauradas por ../qa066/pc-bc7.py restore. Para reproduzir, usar cópia do script e novo diretório de backup. Trabalho local não publicado. Ver ../qa066/performance e relatórios. Não repetir builds sem necessidade. Recuperados 4,98 GB na compactação dos intermediários Android. Exclusão bloqueada pela revisão de segurança. Meta de 40 GB não atingida. Roteiro-campanha-066.md aprovado como direção, produção definitiva somente após consolidação. Não agendar duplicata.
 
## 28/12/2026 • 0.6.6.1-pre • entrega local

codex/divine-identity-10, base 28dee365 e mudanças locais preservadas. Windows integral validado em ../build-0.6.6.1-pre/Windows. APK 107 gerado e verificado em ../build-0.6.6.1-pre/Android, teste de aparelho pendente. Trovoada 2.0, HUD touch simplificado e seis retratos. Benchmark visível em 1080p na RTX 3050, 25/25 no orçamento de p95, pior 5,65 ms. Preservados os 294 mapas normais e restauradas 1.213 opções BC7 temporárias. Sem publicação. Documentos em ../qa0661/Relatorio.md, ../qa0661/Benchmark.md e ../qa0661/HANDOFF-ANTIGRAVITY-0661.md. Consultar o handoff antes de assumir a revisão Android 108 de tela larga.

## 28/12/2026 • DARKLIGHT: SEVERANCE (Branding Evolution 1.0 + Website Evolution 2.0 Polish)

- **Marca definitiva:** `DARKLIGHT: REQUIEM → DARKLIGHT: SEVERANCE` (versão `0.6.6.1-pre`), preservando `applicationId` (`com.darklight.requiem.inspection`), assinatura Android v2 e migração idempotente e não destrutiva de saves (`DarklightProgress.MigrateLegacyDirectory`).
- **Testes:** `androidWide.xml` (5/5), `severance-edit4.xml` (2/2 — migração de relíquias, skins `.visual`, conquistas, Obsidiana, Legados Divinos, idempotência e proteção contra sobrescrita).
- **Android 108 (fallback Requiem):** `../build-0.6.6.1-pre/Android/108/Darklight-Requiem-0.6.6.1-pre.apk`, 708.052.981 bytes, SHA-256 `5c79e58411ba38e23d16c0783f78ccc74ae83703d29cdc6802ab023d64aa4e16`.
- **Android 109 (Severance):** `../build-0.6.6.1-pre/Android/109/Darklight-Severance-0.6.6.1-pre.apk`, 704.784.689 bytes, SHA-256 `439fb0ed8e0557a06184155e4d1e8319795ca105e70217d1e27e0b31aedabc22`. Status: **GERADA — AGUARDANDO HOMOLOGAÇÃO FÍSICA** (sem aparelho ADB).
- **Windows x64 (Severance):** `../build-0.6.6.1-pre/Windows-Severance/DarklightSeverance.exe` + `Jogar-Severance-0661.cmd`, 3.059.954.424 bytes (233 arquivos), 0 erros, 294 normal maps BC5, EXE SHA-256 `3c586ab2da13b49fd8a98895d82065f39771aafb11a91c7f06ecad06a0b49810`.
- **Site oficial:** Website Evolution 2.0 Polish (`A Fenda da Ruptura`) em `Website/dist/` com comparador diagonal isolado, cenário original `Vespera.png` (WebP lossless), áudio CC0 opcional sem autoplay, Branding Kit 1.0 e SEO/OG/favicons.
- **Próxima sessão:** `Darklight: Severance 0.6.6.2-pre — Mobile Evolution 2.0`.

## 29/12/2026 • 0.6.6.2-pre • retomada 01h34

- Base f8774f84, worktree ../work/severance0662, branch codex/severance-0662. Baseline local de divine10 registrada em ../qa0662/baseline-copy.json. Não limpar outras worktrees.
- checks03.xml 65/74 → checks04.xml 74/74 EditMode, 0 ignorados. Correções de margem subpixel e importação PCM mono do áudio. Monitor com reserva e saves isolados. Evidências externas em ../qa0662.
- winter01 falhou pela pasta de teste. winter02.xml 1/1 PlayMode passou com o save sob work/. Mapa e martelo aprovados. winter/Exploracao.gif é a prévia isolada de câmera a 3 fps. Corrigir minimapa antigo, prompt e recorte dos módulos no runtime oficial.
- Em andamento: prólogo oficial com interações de neve, depois oclusão dinâmica, testes de configurações e controles, builds 110 e Windows. Não publicados. Somente depois preparar pré-produção do Último Alicerce.

## 29/12/2026 • 0.6.6.3-pre • 07h24

A pedido do proprietário, a entrega de inverno e controles passou a 0.6.6.3-pre. O Último Alicerce continua no roteiro, sem troca de chefe neste pacote. A tentativa win0662a interrompeu com erro de transporte do worker, sem recibo nem EXE. A pasta anterior ficou separada.

- EditMode da rodada anterior confirmou 74/74 em checks04.xml e 23/23 em compile05.xml, com sobreposição. Prévia winter02.xml anterior ao mapa oficial. touch01 teve 5/6 com falha na captura da preparação sonora do martelo. Corrigido o disparo em DarklightThunderPresentation.
- Novo escopo de teste silencioso com perfil isolado em ../qa0663. Congelados os ajustes do abrigo central, áudio da região, HUD de metal e esmeralda, compensação da área segura, crédito, telas de carregamento e opções.
- APK anterior verificado localmente com versão 109, com.darklight.requiem.inspection, impressão SHA-256 do certificado bc31d27be8f31fd29f1949e50f7cb0a16decfce07fca89746916ddfa80b2fad5. Destino novo 110. Nenhum aparelho conectado ao ADB.

## 29/12/2026 • 0.6.6.3-pre • build Windows entregue

- **Executável:** `../build-0.6.6.3-pre/Windows/DarklightSeverance.exe` (launcher `Jogar-Severance-0663.cmd`, `-force-d3d11`).
- **Integridade (`../qa0663/pc-verified.json`):** `version=0.6.6.3-pre`, `result=Succeeded`, `errors=0`, `normalMaps=294`, `235` arquivos, `3.068.475.787` bytes (~2,86 GiB), `Darklight.Runtime.dll` validado (`StartWinterPrologue`, `DarklightWinterPrologue`, `DarklightDynamicOcclusion`, `HammerIcon`, `DarklightSettings0662`, `DarklightTouchOverlay`). SHA-256 EXE: `3C586AB2DA13B49FD8A98895D82065F39771AAFB11A91C7F06ECAD06A0B49810`. Executável não aberto após build (inspeção manual pelo proprietário).
- **Correções aplicadas:**
  - `Assets/Darklight/Runtime/World/DarklightWinterPrologue.cs`: removido `MaterialPropertyBlock` redundante de `Create()` (mantido binding nativo `[PerRendererData] _MainTex` do `WinterUnlit.shader`, eliminando risco de corrupção de textura/atlas retangular na neve e habilitando batching); escala dos pinheiros aumentada de `2.9f / 3.1f / 2.6f` para `4.4f / 4.7f / 4.2f` (proporção coerente ao Fabius e ao fundo sem bloquear o caminho ou causar ocultação excessiva).
  - `Assets/Darklight/Runtime/Campaign/DarklightCampaignUI.cs`: adicionada proteção `if(b.rect!=null)` em `ClearButtons()` (corrige `MissingReferenceException` ao sair do prólogo de inverno para o menu principal).
  - `Assets/Darklight/Tests/PlayMode/DarklightWinterOfficial0663Tests.cs`: removida espera extra (`yield return null`) durante captura com movimento ativo em `Walk()`, que causava overshoot de `0.22455f` (limite `0.22f`) no waypoint do guincho `(-7.67, -1.10)`.
- **Evidências visuais:** `../qa0663/WinterBefore/` (`02-winch-before.png`, `walk-030-before.png`) vs `../qa0663/Winter/` (`00-entry.png`, `01-refuge.png`, `02-winch.png`, `03-lift.png`, `05-monastery.png`). Retângulos de ruído na neve e sprites `Modules.png` achatados eliminados; rotas principal, guincho, elevador e mosteiro percorridas.
- **Espaço livre final:** ~37,89 GB (`40.681.639.936` bytes).
- **Pendências para o Codex:** APK Android 110 (não tocado nesta sessão), revisão de HUD mobile, texto de aviso inferior sem fundo escuro sobre a neve e reposicionamento opcional da caixa de prompt de interação (`E`).

## 29/12/2026 • 0.6.6.4-pre • Winter Evolution 2.0 + HUD Evolution 4.0

- **Executável:** `../build-0.6.6.4-pre/Windows/DarklightSeverance.exe` (launcher `Jogar-Severance-0664.cmd`, `-force-d3d11`). `build-0.6.6.3-pre` preservada intacta.
- **Winter Evolution 2.0 (`DarklightWinterPrologue.cs`, `DarklightRemaster.cs`):**
  - Colisão aberta com estradas largas, praça central, terraço do guincho, escadaria inferior, plataforma do elevador, pátio do mosteiro e duas clareiras opcionais fora da estrada. Colisores elípticos apenas na base/tronco das árvores e props. Exportação de `collision-diagnostic.png`.
  - 5 pinheiros reposicionados fora das estradas com variação (`3.3f–4.5f`), `flipX`, bancos de neve na base e sombras de contato em azul-ardósia suave (sem ovais brancos).
  - Sombra projetada do Fabius compactada no inverno (`away.y * .36f`, comprimento `.38f–.54f`, tom frio suave) para não escorrer pelos penhascos/escadas.
  - PixelFX 2.0: 3 camadas de neve com texturas distintas por profundidade (`2x2`, `3x3`, `5x5`), 18 rajadas rasantes sincronizadas com o vento, 8 sprites direcionais de pegadas alternando L/R (fortes na neve, sutis na pedra) e puffs de neve deslocada com pooling.
- **HUD Evolution 4.0 (`DarklightHUD4Bank.cs`, `DarklightCampaignMinimalHUD.cs`, `DarklightCampaignInteractions.cs`, `DarklightCampaignWinter.cs`, `DarklightCampaignUI.cs`):**
  - Novos assets lossless em `Assets/Darklight/Resources/Darklight/HUD4/` (`PanelFrame`, `BarFrameHealth`, `BarFillHealth`, `BarFrameBlood`, `BarFillBlood`, `CrownRuby`, `VestigeGemOn`, `VestigeGemOff`, `WaveVortex`, `KeyChip`, `KeyGold`).
  - Causa raiz da tipografia borrada comprovada por teste de isolamento nativo `1920×1080` (`../qa0664/HUD_Isolation/`): `HUD640x360` criava `Text` em `5–9px` com `FilterMode.Point` no atlas dinâmico da fonte e escalava 3×. Solução: `DarklightHUD4Bank.SharpenAllTexts(uiRoot, 3)` com `PixelifySans.ttf` (`FilterMode.Bilinear`, `localScale / 3`), mantendo a `RenderTexture` do cenário em `640×360` para preservar a meta de 120 FPS.
  - Polimentos aplicados: `LimiarTransformacao` contido na barra de sangue (`y=2, h=5`), chip escuro `ApoioLadyFundo` para `CHAMAR LADY`, `PanelFrame` mais opaco (`alpha 246/255`) + texto marfim claro nos avisos, `VestigeGemOff` mais legível, `weaponIcon` com `FilterMode.Point` e `material = null`, espaçamento vertical refinado na linha `ONDA DO VÉU`.
- **Evidências:** `../qa0664/HUD_Isolation/` (`01-hud-before-1920x1080.png`, `02-isolation-native-1920x1080.png`, `03-hud-after-1920x1080.png`, recortes `2×` nearest-neighbor) e `../qa0664/Winter/` (`collision-diagnostic.png`, `free-behind-pine.png`, `free-offroad.png`, `WinterEvolution2_HUD4_Final.gif`).
- **Pendências para o Codex:** incorporar `HUD4` + oversampling `3×` + `Winter Evolution 2.0` ao APK Android 110. Ver handoff completo em [HANDOFF_0664_ANTIGRAVITY_TO_CODEX.md](HANDOFF_0664_ANTIGRAVITY_TO_CODEX.md) (prioridades P0–P4, auditoria global de tipografia e referências pesquisadas).

## 0.6.6.5-pre · Cinematic Evolution
- Base f8774f84, worktree severance0662. Referências 0663/0664 verificadas por SHA256. Monitor PS 5.1 validado em árvore descartável.
- CS01–08 em StreamingAssets/Severance. Inventário, hashes e níveis em ../qa0665/{inventory.json,sound.txt}. Controlador SeveranceCinema, legendas externas, indicadores de conclusão cinema-v1 ao lado do save. HUD, Pixelify, pegadas 8×6 e efeitos de inverno em validação.
- Primeiro PlayMode em ../qa0665/focused.log. Conferir XML e capturas antes de build-windows.ps1 -Operation Windows -Run pc01, depois Android versionCode 110. Limite de 22 GB e reserva de 10 GB nas builds.

### Cinematic Evolution · validação e empacotamento
- cinema5.xml aprovado em 75,21 s. CS01–08 decodificadas, salto simulado por três dispositivos, retorno e anti-repetição. CS03–08 passaram a H.264 Baseline, áudio copiado, total distribuído localmente 109.866.319 bytes. A CS03 mantém aviso de cor.
- Capturas das seis telas em duas resoluções, rota de inverno e testes de toque parciais. Os testes combinados foram interrompidos pelo teto de disco. Build PC iniciada na fila r1, Android a seguir. Próximos comandos e critérios em [handoff](HANDOFF-0665-ANTIGRAVITY.md).
