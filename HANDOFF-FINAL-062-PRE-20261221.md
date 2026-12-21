# Handoff Final — Darklight: Requiem Pré-Oficial 0.6.2 (PixelFX Limpo e Exclusivo)

- **Data:** 21/12/2026
- **Branch:** `codex/piloto-gothic-pixel-06-20261220`
- **Commits do dia (em sequência):**
  - `a8d65e27` — Interface 3.1 (Codex): HUD agrupado, medalhões `Medals31.png`, contato na arena
  - `cb1ab13a` — Pré-Oficial 0.6.1: 48 efeitos PixelFX (MIT), correção da altura de impacto, auditoria/polimento da árvore de conquistas
  - *(este commit)* — Pré-Oficial 0.6.2: substituição exclusiva de impactos/cortes/faíscas pelo PixelFX (fim da sobreposição com emissores legados)
- **Executável 0.6.2-pre:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.2-pre\Windows\DarklightRequiem.exe`
- **Build 0.6.1-pre preservada:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-0.6.1-pre\Windows\DarklightRequiem.exe`
- **Build A4 (0.6) preservada:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-interface31\Windows\DarklightRequiem.exe`
- **Build estável anterior preservada:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-impact-v3\Windows\DarklightRequiem.exe`
- **Espaço livre em C:** ~33,5 GB

## Alterações da 0.6.2-pre
- `DarklightLivingParticles.cs`: `Strike(...)` e `LuciusStrike(...)` agora usam **exclusivamente PixelFX** quando carregado (sem sobrepor `Metal06.png` nem partículas procedurais `Edge`/`Wave`/`Ring`/`Shard`/`Spark`). Chuva, passos, poeira e dissipação preservados.
- `DarklightCombatFX.cs`: `Impact(...)` e `bulletImpact` roteados para PixelFX (mantendo `DarklightRemaster.ContactLight(...)` e `Impulse(...)` de câmera). Corrigida referência `DarklightRuinFistsProfile.WeaponIndex`.
- `DarklightStrikeResolver.cs` e `DarklightEnemyLucius.cs`: `emitVisual: false` ao chamar `DarklightCombatFX.Impact(...)` após emissão em `LivingParticles` (zero emissão dupla).
- `DarklightPixelFXBank.cs`: tabela `EffectProfile(worldSize, speed, maxLife, orientToDir)` para todos os 48 efeitos, PPU baseado em `max(frameWidth, frameHeight)` + escala estritamente uniforme (proporção preservada), e deduplicação por frame/posição.

## Validações (`build-0.6.2-pre` / `a7`)
- `a7`: `UnityExitCode: 0` (pico ~635 MB)
- `contact6`: `0` (centelha única alinhada no ombro/tronco)
- `impact6`: `0` (Normal, Deus das Histórias e Ultimate limpos sem sobreposição)
- `hud6`: `0`
- `fps6` (1080p, RTX 3050, `Focused = 1.0`):
  - `exploration-dark`: **120,14 FPS** · 1% low **100,22** · P95 **8,88 ms**
  - `exploration-bright`: **120,12 FPS** · 1% low **100,58** · P95 **8,91 ms**
  - `motorcycle-combat-three-AI`: **119,73 FPS** · 1% low **81,09** · P95 **9,11 ms**

## Licenças & Exclusões
- **PixelFX:** MIT (`Docs/Darklight/ThirdParty/PixelFX-MIT.txt` e `PixelFX-NOTICE.md`).
- **Excluídos do repositório:** executáveis, builds, caches, temporários e `ObsidianReward.mp3` (licença pendente).
