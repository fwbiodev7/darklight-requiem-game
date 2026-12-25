# Auditoria de identidade · 25/12/2026

0.6.4-pre a6a9beab com handoff 6003cfd3 de origin/main. Inspeção estática e visual de amostras. Impactos estimados.

|Prioridade e gravidade|Evidência|Impacto visual / técnico|Critério de correção|
|---|---|---|---|
|P0 crítica|Bits 0–9 dependem dos capítulos|Árvore incorreta / perda de histórico|Separar chaves, testar legado completo, parcial e recarga idempotente. [Sistemas](../Darklight065/Sistemas.md)|
|P1 alta|Nova falha no teste de música de Lucius|Nenhum / possível regressão|Isolar NullReferenceException antes de atribuir ao áudio|
|P1 alta|Map8Review procura objetos antigos|Oclusão incerta / quatro falhas|Validar ApprovedMaps e travessia nas pontes|
|P1 alta|08 e 10 compartilham eixo, abismo e eclipse vermelho|Confusão regional / baixo|Separar vento transversal de pulsação do altar. [Regiões](../Darklight065/Regioes.md)|
|P1 alta|Carga Sul mostra oito poses, sem prova de sincronismo|Origem flutuante / colisão defasada|Filmar mão, emissão e contato por direção. Rever bloqueio, inimigos e recuperação em movimento|
|P1 alta|Na captura mapa08-depth-063 a instrução cobre o piso|Legibilidade / interação E|Testar alvos próximos e contraste sobre brasas, preservando HUD|
|P1 alta|Site abre com HD e contadores, download dividido aponta para 0.4.2. README inicia com histórico técnico|Expectativa incorreta / suporte|Separar versão pública e desenvolvimento, abrir com jogo e história|
|P2 média|Santuário da Raposa no laboratório e piadas em Multiverse|Quebra de tom / baixo|Testar leitura sem conhecer a homenagem|
|P2 média|24 cenas InitTestScene no checkout|Nenhum / manutenção|Rastrear produtores antes de qualquer remoção|
|P2 média|CS0252 em DarklightIntegrationFixesCheck.cs L192, CS0618 e pow em RemasterSpriteLit.shader L192|Possível alteração especular / compatibilidade|Rever tipo UnityEngine.Object, APIs obsoletas e domínio após quantização. Comparar DX11/12|

## Evidência herdada em ../hd-pixel-064

- editmode-full-064.xml tem 652 sucessos, 25 falhas e 3 ignorados em 680. Três falhas gráficas sem dispositivo, 21 não gráficas também em 063. Investigar DarklightLuciusMusicTests.ActualEventPriorityMutesBothSkinsAndAllFormsAndPauseKeepsTheBossSample.
- editmode-gpu-064.xml contém 7/7. Handoff cita 9/9. playmode-064.xml contém 7/11.
- build-064-hd20.log registra 8 avisos e zero erros. 294 PNG em NormalMaps e UseBc5Compression ativo. Formato na GPU não verificado.
- Pendente revisão integral de animações, inimigos, menus, iluminação dinâmica e campanha. Sem medição comparável de 1% low e p95.
