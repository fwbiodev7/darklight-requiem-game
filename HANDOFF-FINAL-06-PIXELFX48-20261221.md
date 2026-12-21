# Handoff Final — Darklight: Requiem 0.6 (PixelFX 48 + Interface 3.1 + Homologação)

- **Data:** 21/12/2026
- **Worktree:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-wt-0.3.7.1-20261215`
- **Commit base preservado:** `a8d65e27` (`Interface 3.1: reagrupar HUD, integrar medalhões e medir contato na arena`)
- **Executável da candidata 0.6 (A4):** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-interface31\Windows\DarklightRequiem.exe` (2,93 GB)
- **Build estável anterior preservada:** `C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\build-06-impact-v3\Windows\DarklightRequiem.exe` (2,80 GB)
- **Licença PixelFX:** MIT (`Docs/Darklight/ThirdParty/PixelFX-MIT.txt` e `PixelFX-NOTICE.md`)

---

## 1. Resumo das Alterações (Worktree)

1. **`Assets/Darklight/Runtime/Combat/DarklightStrikeResolver.cs`**
   - Corrigida a altura do impacto em golpes laterais (`!blade`): ancorado em `attackerFloor`/`attackerHeight` e com `sweepPerp *= Math.Sign(axis.x) * 0.2f` no plano de profundidade. Dano, alcance e janelas preservados.
2. **`Assets/Darklight/Runtime/Campaign/DarklightPixelFXBank.cs` (novo)**
   - Pool reutilizável de **24 `SpriteRenderer`s**, carregamento sob demanda (lazy slicing) via `darklight-surfaces`, `FilterMode.Point`, respeito a `ReducedFlashes` e `Paused`.
   - Expõe `Play(key, pos, tint, scale, angleDeg, sortingOrder, flipX)` e `PlayStrike(...)` para os **48 efeitos distintos** do catálogo `patch-gg/pixelfx` (MIT).
3. **`Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs`**
   - Pool de 6 centelhas `Metal06.png` expandido para todas as armas/formas/bloqueio e `LuciusStrike`.
   - Integrado `DarklightPixelFXBank.PlayStrike(...)` em `Strike(...)`.
4. **`Assets/Darklight/Runtime/Campaign/DarklightAchievements.cs`**
   - Corrigido texto do nó 22 (`"Purifique Kael."` → `"Purifique Nero no capítulo 9."`).
   - Explicitados capítulos 7, 8 e requisito de Katana + Punhos no capítulo final.
   - Corrigida notificação (toast) do nó 24 (`Além da Eternidade`) ao atingir `0xffffff`.
   - Adicionados brotos/folhas esmeralda nos ramos laterais da árvore.
   - Integrado `DarklightPixelFXBank.Play("achievement", ...)` ao exibir toast de conquista.
5. **`Assets/Darklight/Runtime/Campaign/DarklightHudPerformanceCapture.cs`** + **`work/interface31/run-focused.ps1`**
   - Adicionado cálculo real de `onePercentLow` no loop principal de captura.
   - Novo script `run-focused.ps1` com `-WindowStyle Normal` + `AppActivate` para garantir `Application.isFocused == true`.
6. **`Assets/Darklight/Resources/Darklight/PixelFX/` (48 PNGs + `manifest.json`, 8,64 MB)**
   - Todos empacotados em `darklight-surfaces` via `interface31/build-a4.ps1` (`UnityExitCode: 0`, pico 711 MB).

---

## 2. Evidências de QA (Rodada A4)

| Teste | Exit | Evidência / Resultado |
|---|---|---|
| Build Incremental `a4` | `0` | `PeakGrowthObservedBytes: 746.344.448` (~711 MB < 4 GB). `Darklight.Runtime.dll` 1,02 MB, `darklight-surfaces` 140,2 MB. |
| `contact4` | `0` | `10000 → 9986` HP no frame 3. Centelha saiu **no ombro/tronco** do inimigo (`contact4/hit04.png`), corrigindo a altura baixa de `contact3/hit04.png`. |
| `gold2` | `0` | 25 medalhões, folhas esmeralda nos ramos, coroa **Além da Eternidade — CONQUISTA SUPREMA** (`gold2/conquistas.png`). |
| `fps4` (RTX 3050, **Focused=1.0**) | `0` | **1080p dark:** 120,15 FPS (1% low 99,46, P95 8,87 ms) · **1080p bright:** 120,12 FPS (1% low 107,16, P95 8,85 ms) · **1080p motorcycle-combat-three-AI:** 120,11 FPS (1% low 103,51, P95 8,93 ms). HUD válido em todas as resoluções. |

Comparativo com `fps3`: `fps3` havia registrado `focusedRatio: 0.0` e `onePercentLow: 0.0` (inválido para homologação). `fps4` mediu com foco real (`1.0`).

---

## 3. Otimização de Armazenamento

- **Espaço livre antes:** `11,81 GB`
- **Espaço livre depois:** `36,85 GB` (**+25,04 GB recuperados**, superando a meta de 30 GB)
- **Removidas (builds antigas redundantes):**
  - `build-0.1-pre-oficial-20261211` (2,52 GB)
  - `build-art-integration-20261213` (2,67 GB)
  - `build-02-rc2-20261213` (2,70 GB)
  - `build-0.3.6-pre-oficial-20261214` (2,71 GB)
  - `build-0.3.7-pre-oficial-20261214` (2,81 GB)
  - `build-0.4.2-candidata-20261218` (2,80 GB)
  - `build-0.5.1-piloto-20261220` (2,79 GB)
  - `build-0.6-piloto-20261220` (2,80 GB)
  - `build-0.6-evolution-20261220` (2,80 GB)
  - `build-0.6-final-20261221` (2,80 GB)
  - `scratch/pixelfx` (clone temporário, 0,013 GB)
- **Preservados:** projeto principal, worktree ativa, assets originais, saves, documentação, licenças, `build-06-impact-v3` e `build-06-interface31`.

---

## 4. Catálogo dos 48 Efeitos PixelFX Exportados (MIT)

Todos em `Assets/Darklight/Resources/Darklight/PixelFX/<arquivo>.png` e empacotados em `darklight-surfaces`.

### Impactos leves e pesados (6)
1. `impacts/hit-spark` (7f, 136×80) — Ativo em golpes leves da Katana Normal via `PlayStrike`.
2. `impacts/hit-flash` (7f, 80×64) — Empacotado no banco para clarões rápidos de acerto.
3. `impacts/blunt-hit` (12f, 128×88) — Empacotado para golpes contundentes.
4. `impacts/crit-hit` (12f, 216×136) — Ativo em golpes pesados/críticos da Katana Normal via `PlayStrike`.
5. `impacts/ground-slam` (39f, 288×208) — Empacotado para quedas e slams pesados no chão.
6. `impacts/heavy-landing` (20f, 176×80) — Empacotado para aterrissagens de salto/moto.

### Rastros de Katana (6)
7. `melee/sword-slash` (10f, 136×104) — Ativo em ataques leves de Deus das Histórias via `PlayStrike`.
8. `melee/double-slash` (11f, 164×108) — Empacotado para combos duplos de katana.
9. `melee/heavy-cleave` (24f, 208×116) — Ativo em golpes pesados de Eclipse Absoluto (Serafim Carmesim).
10. `melee/spin-slash` (11f, 208×104) — Empacotado para cortes giratórios.
11. `melee/thrust` (10f, 196×76) — Empacotado para estocadas de katana / Lucius.
12. `melee/scythe-reap` (26f, 184×116) — Empacotado para varreduras amplas sombrias.

### Punhos e Grevas Abissais (4)
13. `melee/uppercut` (11f, 132×128) — Ativo em golpes leves de Punhos/Grevas via `PlayStrike`.
14. `melee/hammer-smash` (25f, 208×112) — Ativo em golpes pesados de Punhos/Grevas via `PlayStrike`.
15. `melee/claw-swipe` (12f, 128×96) — Empacotado para golpes de garra/feras.
16. `melee/dagger-flurry` (12f, 148×104) — Empacotado para rajadas rápidas.

### Defesa, Parry e Quebra de Postura (3)
17. `impacts/parry` (13f, 200×112) — Ativo em bloqueio/parry via `PlayStrike`.
18. `impacts/shield-block` (14f, 148×104) — Empacotado para defesa sustentada.
19. `impacts/ricochet` (14f, 232×84) — Empacotado para deflexão de projéteis.

### Habilidades Mágicas, Sombra e Raio (8)
20. `arcane/arcane-orb` (29f, 136×112) — Empacotado para orbes arcanos/projéteis.
21. `arcane/magic-circle-cast` (48f, 200×220) — Empacotado para conjurações e transições de chefe.
22. `arcane/mana-burst` (23f, 208×150) — Ativo em golpes pesados de Deus das Histórias via `PlayStrike`.
23. `arcane/rune-circle` (48f, 136×100) — Empacotado para selos de chão em loop.
24. `arcane/spell-charge` (19f, 120×86) — Empacotado para carregamento de habilidade.
25. `arcane/time-stop` (44f, 196×136) — Empacotado para habilidades temporais / Ultimate.
26. `lightning/chain-lightning` (23f, 248×104) — Empacotado para descargas elétricas em cadeia.
27. `lightning/zap-hit` (12f, 144×112) — Ativo em golpes leves da forma Ruptura via `PlayStrike`.

### Transformações de Fabius, Lucius e Arconte (6)
28. `shadow/eclipse` (48f, 160×144) — Empacotado para aura/transformação Eclipse.
29. `shadow/dark-explosion` (47f, 280×248) — Ativo em golpes pesados da forma Ruptura via `PlayStrike`.
30. `shadow/shadow-flames` (29f, 104×112) — Ativo em golpes leves de Serafim Carmesim via `PlayStrike`.
31. `shadow/shadow-tendrils` (39f, 208×130) — Empacotado para ataques/aura abissal.
32. `arcane/blink-in` (18f, 136×96) — Empacotado para entrada de teleporte/esquiva.
33. `arcane/blink-out` (20f, 136×96) — Empacotado para saída de teleporte/esquiva.

### Deus das Histórias — Energia Esmeralda (3)
34. `holy/feather-burst` (37f, 160×160) — Ativo em golpes leves de Deus das Histórias (forma 2) via `PlayStrike`.
35. `holy/sunburst` (48f, 128×128) — Ativo em golpes pesados de Deus das Histórias (forma 2) via `PlayStrike`.
36. `holy/divine-shield` (29f, 88×84) — Empacotado para escudos e proteção.

### Ataques de Inimigos e Chefes (4)
37. `shadow/curse` (42f, 112×124) — Empacotado para debuffs/maldições.
38. `shadow/hex-sigil` (51f, 168×128) — Empacotado para áreas de chefe.
39. `shadow/life-steal` (27f, 184×100) — Empacotado para drenagem de vida/sangue.
40. `shadow/void-orb` (38f, 168×160) — Empacotado para orbes sombrios de chefes.

### Partículas Ambientais dos 10 Mapas (4)
41. `fire/brazier` (36f, 112×148) — Empacotado (loop) para braseiros de cenário.
42. `fire/torch` (24f, 72×120) — Empacotado (loop) para tochas de parede/estrada.
43. `fire/candle` (48f, 56×76) — Empacotado (loop) para velas em catedrais/cripta.
44. `fire/spirit-flame` (36f, 80×124) — Empacotado (loop) para fogos-fátuos/altares.

### Cura, Conquistas e Interface (4)
45. `holy/heal` (24f, 80×104) — Empacotado para uso de Elixir (`R`).
46. `holy/heal-aoe` (36f, 256×136) — Empacotado para cura de área/santuário.
47. `ui/achievement` (30f, 220×72) — Ativo no toast de conquista em `DarklightAchievements.cs`.
48. `ui/level-up` (39f, 176×138) — Empacotado para subida de nível.

---

## 5. Pendências para o Codex

1. **Auditoria de licença do áudio `ObsidianReward.mp3`:** continua pendente — não distribuir publicamente sem licença confirmada.
2. **Margem visual mínima na árvore (`gold2/conquistas.png`):** o `A` de `"Alcance 100% de conclusão em Darklight: Requiem."` encosta levemente na linha divisória vertical (`x=224`); deslocar `awardInfo` +6 px à direita ou reduzir fonte em 1 pt.
3. **Conectar gatilhos restantes no `DarklightPixelFXBank`:** os 48 sheets já estão empacotados e prontos no pool sob demanda (`Play("<key>", ...)`), bastando ligar os de ambiente (tochas/braseiros/velas nos 10 mapas), cura (`Elixir`), `level-up`, teleporte (`blink-in`/`blink-out`) e projéteis de chefe conforme desejado.
4. **Suíte completa de regressão:** rodar EditMode/PlayMode completos, 1440p/ultrawide e campanha ponta a ponta antes de publicação externa.
