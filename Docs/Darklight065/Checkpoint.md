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
