# Handoff Antigravity — Interface Evolution 3.1 / Fechamento 0.6

- **Data:** 21/12/2026
- **Worktree:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-wt-0.3.7.1-20261215`
- **Commit base preservado:** `a8d65e27` (`Interface 3.1: reagrupar HUD, integrar medalhões e medir contato na arena`)
- **Builds preservadas:** `build-06-impact-v3` e `build-06-interface31` (não apagadas, não publicadas).
- **Status do processo:** `DarklightRequiem.exe` (PID 25064) estava aberto manualmente pelo usuário em 21/12/2026 às 14:55:46 (sem flags de QA). Nenhuma Unity foi executada em paralelo e nenhum arquivo da build aberta foi sobrescrito.
- **Disco livre em C:** ~13,4 GB (limite de crescimento monitorado: 4 GB).

## 1. Alterações aplicadas (ainda sem build incremental A4 / sem commit)

1. **Combat Impact Evolution (`Assets/Darklight/Runtime/Combat/DarklightStrikeResolver.cs`)**
   - **Causa raiz do impacto baixo em `contact3/hit03.png` e `hit04.png`:** no caminho sem segmento explícito de lâmina (`!blade`), o código usava `Vector2.Perpendicular(axis)` sem escala de profundidade para golpes laterais e multiplicava `h` pela altura do *alvo* em vez da altura do *atacante* (`origin + up * height * h`). Em golpes horizontais (`axis = Vector2.right`), a perpendicular empurrava o início do arco para baixo do chão.
   - **Correção aplicada (apenas apresentação, sem alterar dano/alcance/janela):**
     - Passou a ancorar a origem do arco em `new Vector2(origin.x, attackerFloor)` com `attackerHeight` medido do `SpriteRenderer` do atacante.
     - Reduziu a componente vertical (`sweepPerp *= Math.Sign(axis.x) * 0.2f`) em ataques laterais para projetar a varredura no plano de profundidade correto.
     - Ajustou levemente a faixa vertical `h` por `DarklightRuinStrike` (`Punch`, `SideKick`, `SpinKick/Cyclone`, `Uppercut`, `GroundSlam/AerialSlam`) e para cortes leves/pesados.

2. **PixelFX Evolution (`Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs`)**
   - Antes, o pool de 6 `SpriteRenderer` com `Metal06.png` (único spritesheet PixelFX integrado no commit `e9abc185`) só disparava em `!stories && !fists && form==0`.
   - Agora o mesmo pool fixo (zero alocação em runtime) dispara para **todas as armas e formas** (`Normal`, `Ruptura`, `Eclipse Absoluto`, `Punhos`, `Deus das Histórias`, `Bloqueio`) e para **`LuciusStrike`** (Normal/Arconte/Parry), aplicando cor e escala contextuais por arma/forma.
   - Mantida licença MIT em `Docs/Darklight/ThirdParty/PixelFX-MIT.txt`.

3. **Interface Evolution & Auditoria de Conquistas (`Assets/Darklight/Runtime/Campaign/DarklightAchievements.cs`)**
   - **Auditoria da árvore (24 conquistas + 1 Suprema = 25 nós):**
     - `0–9`: `stageResults[0..9].completed` (definido em `DarklightStageStatistics.Finish`). Coerente com os 10 capítulos.
     - `10–19`: `relics[0..9]` (definido em `DarklightCampaignInteractions.cs:143`). Coerente com as 10 relíquias.
     - `20` (`Memória ancestral`): `expansionFlags` bit 1 (`chapter==6 && step==1`, 7º capítulo). Descrição atualizada para indicar `(capítulo 7)`.
     - `21` (`Sobreviventes`): `expansionFlags` bit 2 (`chapter==7 && step==0`, 8º capítulo). Descrição atualizada para indicar `(capítulo 8)`.
     - `22` (`Purificação`): **inconsistência encontrada e corrigida** — o texto dizia `"Purifique Kael."`, mas o jogo exibe `"PURIFICAR NERO"` em `DarklightCampaignNarrative.cs:92` e grava `RecordNeroSurvival()`. Atualizado para `"Purifique Nero no capítulo 9."`.
     - `23` (`Domínio das armas`): `expansionFlags` bit 8 (`chapter==9 && encounter==2` exigindo Katana e Punhos). Descrição atualizada para `"Domine Katana e Punhos no capítulo final."`.
     - `24` (`Além da Eternidade`): **falha de notificação corrigida** — `ObserveAwards()` não enfileirava o toast do nó 24 ao atingir `current == 0xffffff`. Adicionado `if(current==0xffffff && observed!=0xffffff)newlyUnlocked|=1<<24;`.
   - Adicionados brotos/folhas góticas nos ramos laterais em `AwardTree.OnPopulateMesh`, diferenciando visualmente nós iluminados vs bloqueados sem alterar progressão ou criar requisitos falsos.

4. **Benchmark focado (`Assets/Darklight/Runtime/Campaign/DarklightHudPerformanceCapture.cs` + `interface31/run-focused.ps1`)**
   - `fps3/result.json` registrou `focusedRatio: 0.0`, `onePercentLow: 0.0` e contadores CPU/GPU/GC/draw calls zerados porque rodou com `-WindowStyle Hidden`.
   - Adicionado cálculo real de `onePercentLow` no fluxo principal de `DarklightHudPerformanceCapture.cs`.
   - Criado `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\interface31\run-focused.ps1` com `-WindowStyle Normal` e `AppActivate` para garantir `Application.isFocused == true`, mantendo limite de 4 GB de crescimento de disco e suporte a `-exePath` para comparar `build-06-interface31` vs `build-06-impact-v3`.

## 2. Próximos passos (executar após fechar `DarklightRequiem.exe`)

1. Gerar build incremental A4 com orçamento de disco usando `C:\Users\Usuario\Documents\Codex\2026-10-10\f\darklight-requiem-main\Tools\Maintenance\Invoke-UnityDiskBudget.ps1` (modelo em `interface31/build.ps1`), definindo `$d = 'C:/Users/Usuario/Documents/Codex/2026-10-10/f/work/interface31'` e `$r = 'C:/Users/Usuario/Documents/Codex/2026-10-10/f/darklight-requiem-main'`.
2. Atualizar **somente** `Darklight.Runtime.dll` e `darklight-surfaces` em `build-06-interface31` (preservando `build-06-impact-v3`).
3. Rodar QA com foco real:
   - `interface31/run-focused.ps1 -label contact4 -mode contact` (validar altura da centelha em `hit03.png` / `hit04.png`).
   - `interface31/run-focused.ps1 -label gold2 -mode gold` (validar folhas/hierarquia da árvore e texto `"Purifique Nero no capítulo 9."`).
   - `interface31/run-focused.ps1 -label fps4 -mode fps` (confirmar `focusedRatio > 0.99` e `onePercentLow > 0`, comparar com `build-06-impact-v3`).
4. **Pendências de escopo maior:**
   - Importar novos spritesheets curados do catálogo `patch-gg/pixelfx` (MIT) além de `Metal06.png` — ex.: `double-slash`/`heavy-cleave`, `zap-hit`, `magic-circle-cast`, `dark-explosion`, `brazier`/`torch`, `heal`/`achievement` (requer download/exportação local via Node + revisão visual em jogo).
   - Auditar e resolver licença de `ObsidianReward.mp3` antes de qualquer distribuição.
   - Revalidar EditMode/PlayMode completos, 1440p/ultrawide e campanha ponta a ponta após A4.
