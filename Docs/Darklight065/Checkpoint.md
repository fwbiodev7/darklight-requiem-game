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
