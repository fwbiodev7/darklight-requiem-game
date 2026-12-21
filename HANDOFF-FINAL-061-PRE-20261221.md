# Handoff Final — Darklight: Requiem Pré-Oficial 0.6.1 (PixelFX Full Integration)

- **Data:** 21/12/2026
- **Branch:** `codex/piloto-gothic-pixel-06-20261220`
- **Commit base preservado:** `a8d65e27`
- **Executável 0.6.1-pre:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.1-pre\Windows\DarklightRequiem.exe` (2,93 GB)
- **Build A4 preservada (rollback):** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-interface31\Windows\DarklightRequiem.exe` (2,93 GB)
- **Build estável anterior preservada:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-impact-v3\Windows\DarklightRequiem.exe` (2,80 GB)
- **Espaço livre em C:** **33,08 GB** (meta ≥ 30 GB atingida)

## 1. Resumo Técnico

- **48/48 efeitos distintos do `patch-gg/pixelfx` (MIT)** exportados (`8,64 MB`), empacotados em `darklight-surfaces`, carregados sob demanda com `FilterMode.Point` e **todos conectados a eventos reais de gameplay** via `DarklightPixelFXBank.cs` (pool de 24 slots de combate + 4 slots ambientais por mapa, zero alocação por hit, respeito a `ReducedFlashes` e `Paused`).
- **Combat Impact Evolution (`DarklightStrikeResolver.cs`):** corrigida projeção lateral/vertical de golpes sem segmento explícito de lâmina (`attackerFloor`/`attackerHeight` + `sweepPerp * 0.2f`).
- **Interface Evolution (`DarklightAchievements.cs`):** auditoria completa das 25 conquistas (corrigido `"Purifique Kael."` → `"Purifique Nero no capítulo 9."`, capítulos 7/8/final explicitados, toast do nó 24 corrigido, brotos/folhas esmeralda adicionados, margem da descrição da conquista suprema corrigida em `x=238`, fonte `5`).
- **Benchmark focado (`DarklightHudPerformanceCapture.cs` + `run-focused.ps1`):** `onePercentLow` real + `-WindowStyle Normal` e `AppActivate` para `focusedRatio = 1.0`.

## 2. QA e Benchmark (RTX 3050, 1080p, `Focused = 1.0`)

| Teste | Exit | Resultado |
|---|---|---|
| Build Incremental `a5` | `0` | Pico de disco ~330 MB (< 4 GB). `Darklight.Runtime.dll` 1,03 MB, `darklight-surfaces` 140,2 MB. |
| `contact5` | `0` | `10000 → 9986` HP no frame 3; centelha alinhada no ombro/tronco (`contact5/hit04.png`). |
| `gold3` | `0` | 25 medalhões, folhas esmeralda, margem do texto `"Alcance 100%..."` corrigida (`gold3/conquistas.png`). |
| `fps5` (0.6.1-pre) | `0` | **Dark:** 120,13 FPS (1% low 94,45, P95 9,11 ms) · **Bright:** 120,13 FPS (1% low 105,39, P95 8,85 ms) · **Moto+3IA:** 120,14 FPS (1% low 104,05, P95 8,99 ms). |
| `fps4` (A4 0.6) | `0` | **Dark:** 120,15 FPS (1% low 99,46, P95 8,87 ms) · **Bright:** 120,12 FPS (1% low 107,16, P95 8,85 ms) · **Moto+3IA:** 120,11 FPS (1% low 103,51, P95 8,93 ms). |

## 3. Licenças & Auditoria Git

- **PixelFX:** Licença MIT confirmada (`Docs/Darklight/ThirdParty/PixelFX-MIT.txt` + `PixelFX-NOTICE.md`).
- **`ObsidianReward.mp3`:** **NÃO rastreado no git e NÃO incluído no commit/push** (licença continua pendente).
- **Executáveis, caches e arquivos temporários:** excluídos do repositório.

## 4. Pendências Reais para o Codex

1. Confirmar ou substituir o áudio local `ObsidianReward.mp3` antes de qualquer distribuição pública.
2. Rodar suíte completa EditMode/PlayMode e regressão manual de campanha ponta a ponta (capítulo 10, final, pós-jogo, save interrompido, ultrawide/1440p).
3. Validar visualmente em sessão longa os gatilhos de transformação/Lucius Arconte/Elixir/level-up em combate real.
