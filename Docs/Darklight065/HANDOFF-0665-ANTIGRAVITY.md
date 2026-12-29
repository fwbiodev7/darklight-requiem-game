# DARKLIGHT SEVERANCE • 0.6.6.5-pre

Trabalhar em work/severance0662, branch codex/severance-0662. Base f8774f84. Uma Unity, Library compartilhada. Preservar builds anteriores, perfis reais, fontes e alterações locais de terceiros.

## Evidência em ../qa0665

- cinema5.xml aprovado. O teste DecodeAllAndRestore decodificou CS01–08 no VideoPlayer e verificou legenda presente nas cinco cenas narrativas, marcadores e retorno da pausa. Esc, botão sul e toque simulados em CS01–03. CS04–08 chegaram ao final. Faltam escuta, celular físico e percorrer pessoalmente os oito gatilhos. A CS03 ainda gera aviso de primárias de cor no Windows Media Foundation.
- Masters em Videos/Gravações de Tela/cutscenesdarklight. Inventário em inventory.json. CS01–02 são cópias. Para CS03–08, FFmpeg com -vf setpts=PTS-STARTPTS -c:v libx264 -preset veryfast -crf 15 -profile:v baseline -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:a copy -movflags +faststart. Total integrado 109.866.319 bytes. Manter Assets/StreamingAssets/Severance/CS01.mp4 até CS08.mp4 localmente. Repositório público, confirmar direitos comerciais antes de publicar vídeos ou pacotes.
- Winter/Walk.gif, Winter/*.txt, Typography, Brand, Mobile e HUD_Isolation contêm capturas da Unity. Duas interrupções de disco transitórias de ~8 GB em execuções combinadas. Sem XML final para esses testes. Rodar separadamente após retornar a Win64, com o monitor, saves isolados e sem captura móvel longa. Usar test.ps1 <nome novo> PlayMode <classe> para DarklightBrand0663Tests, DarklightWinterOfficial0663Tests, DarklightHUDIsolation1080Tests e DarklightTouchOverlayTests. O XML e o UnityExitCode no .log.disk.json determinam sucesso.
- Monitor PS 5.1 testado com árvore descartável. O teto padrão é 4 GB. Builds têm 22 GB e reserva de 10 GB. Não repetir uma etapa ativa.

## Fila de entrega

O processo powershell.exe -NoProfile -ExecutionPolicy Bypass -File ../qa0665/release.ps1 -Run r1 iniciou Windows. Conferir processos e últimos logs de ../qa0665. A sequência é pc-r1.log, verify-pc.ps1, snow-r1.log, import-r1.log, apk-r1.log, Test-DarklightApk.ps1 -Cinema0665 e verify-apk.ps1. Windows em ../build-0.6.6.5-pre/Windows e Android em ../build-0.6.6.5-pre/Android/110. Nunca sobrepor uma saída. Para retomar somente Android após fechar o Editor, usar release.ps1 -AndroidOnly -Run r2. Se a importação terminou, executar build-android.ps1 -Operation AndroidBuild -Run apk-r2 e os dois verificadores. Validar assinatura v2 do 109, ARM64, pacote com.darklight.requiem.inspection e oito vídeos.

Verificar benchmark.json em performance-visible, pc-verified.json, build-receipt.json e apk-verification.json. Se o player de benchmark falhar, revisar log e não reportar 120 FPS sem amostra. O APK exige homologação física. Registrar resultado final no Checkpoint.md. Não publicar binários ou masters no histórico Git.
