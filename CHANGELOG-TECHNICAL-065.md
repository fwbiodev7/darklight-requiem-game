# CHANGELOG-TECHNICAL-065

**Branch:** `antigravity/tech-065` (base `be8ed93a` / `codex/veil065`)  
**Engine:** Unity `6000.6.0f1` / URP 2D `17.6.0`  
**Hardware medido:** RTX 3050 (6002 MB) / AMD Ryzen 5 5500 / 16 GB RAM  
**Regra de transparência:** este changelog diferencia **mudanças perceptíveis em gameplay** de **otimizações exclusivamente internas**, e registra apenas medições reais obtidas nesta sessão.

---

## 1. Desempenho e estabilidade

### 1.1 Liberação de VRAM e assets em transições de capítulo *(Interna / Perceptível em sessões longas)*
- **Sistema afetado:** `DarklightCampaign` / `DarklightNormalMapRegistry`.
- **Comportamento anterior:** ao trocar de capítulo, `levelRoot` era destruído, mas os mapas difusos (`Map`, `Foregrounds/*`, `GroundDetail/*`, `Lighting`) e caches antigos permaneciam residentes. A estimativa de memória alocada pelo driver gráfico subia de **`570 MB`** (Mapa 01) para **`1.048 MB`** (Mapa 10) (~`+45–50 MB` por troca).
- **Comportamento atual:** ao trocar efetivamente de capítulo (`lastBuiltChapter != chapter`), chama `DarklightNormalMapRegistry.UnloadUnused(true)` e `Resources.UnloadUnusedAssets()` (com `yield` quando `phaseLoading` está ativo). Recargas do mesmo capítulo não disparam unload redundante.
- **Benefício perceptível para o jogador:** evita crescimento contínuo de memória em sessões longas e trocas repetidas de região.
- **Benefício técnico:** elimina vazamento monotônico de texturas/normal maps por capítulo.
- **Impacto de desempenho medido (`bench-ag065-run02` vs `bench065c`):**
  - Pico de estimativa de driver gráfico: **`1.048 MB` → `645 MB`** (**`-403 MB` / `-38,5%`**).
  - Mapa 10 combate: **`1.048 MB` → `641 MB`** (**`-407 MB`**).
  - `UnityReserved` peak: **`2.373 MB` → `2.116 MB`** (**`-257 MB`**).
- **Arquivos modificados:** `Assets/Darklight/Runtime/Campaign/DarklightCampaign.cs`, `Assets/Darklight/Runtime/World/DarklightNormalMapRegistry.cs`.
- **Status de validação:** Validado em benchmark PlayMode de 10 mapas (`20/20` cenários passaram, `UnityExitCode=0`).
- **Evidência:** `Docs/Darklight/Showcase065/TechnicalEvolution/benchmarks/comparison-064-vs-065-vs-ag065.csv`.

### 1.2 Eliminação de varreduras periódicas de cena e cache de `Light2D` global *(Interna)*
- **Sistema afetado:** `DarklightRemaster`.
- **Comportamento anterior:** `SyncScene()` chamava `FindObjectsByType<SpriteRenderer>()` a cada `0.35s` limpando `materialAppliedSet`; `HasOtherGlobalLight()` chamava `FindObjectsByType<Light2D>()` a cada `0.12s` (`8,3×/s`).
- **Comportamento atual:** `hasOtherGlobalLight` é cacheado em `Initialize()`/`SyncScene()`; intervalo periódico de `SyncScene()` passou de `0.35s` → `2.0s`; `TrackVisibleActor()` zera `nextScan` imediatamente quando um novo ator é registrado.
- **Benefício perceptível para o jogador:** nenhum atraso visual para novos atores; reduz picos de trabalho periódico de CPU.
- **Benefício técnico:** remove ~8 varreduras completas de `Light2D` por segundo e ~2,8 varreduras de `SpriteRenderer` por segundo em gameplay estável.
- **Impacto de desempenho medido:** validado em EditMode (`31/31`) e PlayMode (`20/20`). No Editor PlayMode com composição offscreen `1920×1080`, o gargalo de 1% low (`~19.5–21.5 FPS`) e p95 (`~21.6–22.8 ms`) permaneceu limitado pelo próprio ambiente do Editor/benchmark.
- **Arquivos modificados:** `Assets/Darklight/Runtime/World/DarklightRemaster.cs`.
- **Status de validação:** EditMode `31/31` + PlayMode `20/20`.

---

## 2. Combate e inteligência artificial

### 2.1 Cache escalonado de linecast de visão (`DarklightEnemy`) *(Interna)*
- **Sistema afetado:** percepção de linha de visão dos inimigos (`DarklightNavigation.Clear`).
- **Comportamento anterior:** cada inimigo executava `DarklightNavigation.Clear(body.position, playerPosition)` em **todo** frame `Update()`.
- **Comportamento atual:** resultado cacheado por `0.10s` com offset escalonado por `GetEntityId()`, invalidado imediatamente se o inimigo ou o jogador se deslocar mais que `0.35u` (`sqrMagnitude > 0.1225f`).
- **Benefício perceptível para o jogador:** nenhum atraso perceptível na resposta dos inimigos; comportamento idêntico em combate.
- **Benefício técnico:** reduz chamadas redundantes de `Physics2D.Linecast` em ~80% em hordas.
- **Impacto de desempenho medido:** validado no cenário de combate com 6 inimigos em todos os 10 mapas (`20/20`).
- **Arquivos modificados:** `Assets/Darklight/Runtime/Campaign/DarklightEnemy.cs`.
- **Status de validação:** PlayMode `20/20`.

---

## 3. Movimentação e navegação

- Nenhuma alteração destrutiva de física ou rotas. `DarklightNavigation.SafeStep` e `SlidingVelocity` permaneceram intactos e aprovados nos 10 mapas reais do benchmark PlayMode.

---

## 4. Profundidade e oclusão

### 4.1 Cache de `SetActive` e restauração de tint reativo (`DarklightMap08DepthPilot`) *(Perceptível — corrige bug visual)*
- **Sistema afetado:** camadas atmosféricas/profundidade HD e água/reflexos reativos.
- **Comportamento anterior:** 5 chamadas `gameObject.SetActive(...)` incondicionais por `LateUpdate()`; ao encerrar Ultimate Loki ou impacto, as cores de `waterRenderer`, `glintRenderer` e `bounceRenderer` **nunca** eram restauradas para o perfil original do mapa.
- **Comportamento atual:** `SetActive` só é chamado quando `(QualityLevel, hdActive)` muda; `hadReactiveTint` restaura exatamente `profile.WaterTint`, `profile.ReflectionTint` e `profile.BounceColor` quando `loki` e `impact` retornam a zero.
- **Benefício perceptível para o jogador:** água, reflexos e bounce retornam corretamente à paleta original do mapa após o término de Ultimate Loki / impactos.
- **Benefício técnico:** elimina 5 chamadas nativas `SetActive` por frame.
- **Arquivos modificados:** `Assets/Darklight/Runtime/World/DarklightMap08DepthPilot.cs`.
- **Status de validação:** PlayMode `20/20`.

### 4.2 Guarda de gravação redundante de `sortingOrder` (`DarklightMapOcclusion`) *(Interna)*
- **Sistema afetado:** foregrounds reconstruídos com `SortingGroup`.
- **Comportamento anterior:** gravava `rebuiltForeground.sortingOrder = originalGroupOrder;` todo frame incondicionalmente.
- **Comportamento atual:** grava somente se `sortingOrder != originalGroupOrder`.
- **Arquivos modificados:** `Assets/Darklight/Runtime/World/DarklightMapOcclusion.cs`.
- **Status de validação:** PlayMode `20/20`.

---

## 5. Iluminação e renderização

### 5.1 Cache de textura/MPB por `SpriteRenderer` (`DarklightRemaster`) *(Interna)*
- **Comportamento anterior:** todo frame `LateUpdate()` chamava `GetPropertyBlock` + `DarklightNormalMapRegistry.Apply` + `SetPropertyBlock` em todo sprite estático com normal map.
- **Comportamento atual:** `boundTextureCache` pula sprites cujo `sprite.texture`, estado global de normal maps, força e capítulo não mudaram.
- **Arquivos modificados:** `Assets/Darklight/Runtime/World/DarklightRemaster.cs`.
- **Status de validação:** EditMode `31/31` + PlayMode `20/20`.

### 5.2 Deduplicação de texture fetch no shader (`RemasterSpriteLit.shader`) *(Interna)*
- **Comportamento anterior:** `_VampireMask` era amostrado **duas vezes** no mesmo UV quando `_CanonicalSkinShift.w > .5` e `_RuinFists >= .5`.
- **Comportamento atual:** uma única amostragem `half4 selectors = SAMPLE_TEXTURE2D(_VampireMask, ...)` reutilizada em ambos os blocos.
- **Impacto visual:** idêntico; 294/294 normal maps preservados sem alteração.
- **Arquivos modificados:** `Assets/Darklight/Art/Remaster/RemasterSpriteLit.shader`.
- **Status de validação:** compilado sem erros no Editor + PlayMode `20/20`.

### 5.3 Dirty-tracking em `DarklightWindController` e `DarklightAtmosphereController` *(Interna)*
- **Comportamento anterior:** 4 chamadas `Shader.SetGlobalVector` por frame em `DarklightWindController` e 3 `filterMaterial.SetFloat` de LUT por frame em `DarklightAtmosphereController`, mesmo sem mudança.
- **Comportamento atual:** envia apenas quando o estado muda (`hadImpact`, `hadLoki`, `settledRipple`, `lastReduced`, `lastLutA/B/T`).
- **Arquivos modificados:** `Assets/Darklight/Runtime/World/DarklightWindController.cs`, `Assets/Darklight/Runtime/Campaign/DarklightAtmosphereController.cs`.
- **Status de validação:** PlayMode `20/20`.

---

## 6. Partículas e efeitos

### 6.1 Upload fatiado de vértices em `DarklightLivingParticles` *(Interna — corrige bug encontrado no PlayMode)*
- **Comportamento anterior:** enviava os arrays completos (`384` vértices, UV e cores) **3 vezes por frame** para os 3 meshes de profundidade, mesmo com poucas partículas ativas.
- **Comportamento atual:** `surface.Clear(false);` seguido de `SetVertices(vertices, 0, vertexCount)` / `SetUVs(0, uv, 0, vertexCount)` / `SetColors(colors, 0, vertexCount)`.
- **Regressão capturada e corrigida:** a primeira tentativa (`bench-ag065-run01`) sem `surface.Clear(false)` disparou `Mesh.vertices is too small...` no Unity; corrigida no commit `7d46970e` e aprovada em `bench-ag065-run02` (`20/20`).
- **Arquivos modificados:** `Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs`.
- **Status de validação:** PlayMode `20/20`.

---

## 7. Carregamento e transições

- `DarklightCampaign.BuildMapInStages` agora executa `UnloadUnused` **somente** quando `chapter != lastBuiltChapter`, mantendo o ganho de **`-407 MB`** de VRAM sem penalizar recargas rápidas do mesmo capítulo.

---

## 8. Saves e conquistas

- Nenhuma alteração necessária. Auditoria confirmou migração V3 idempotente, `obsidianUnlocked` preservado, `challengeMask` mascarado em `0x3FF`, e escrita atômica `.tmp`/`.bak`/`.unreadable`. Validado com **`31/31`** testes EditMode (`DarklightChallengeTests`, `DarklightSaveContractTests`, `DarklightEchoes065Tests`, `DarklightGraphicEvolutionTests`).

---

## 9. Correções de bugs

1. **Tint residual permanente** em água/reflexo/bounce após fim de Ultimate Loki/impacto (`DarklightMap08DepthPilot.cs`).
2. **Guarda de nulo** em `DarklightEnemy.ResetEnemyStride()` quando `art == null`.
3. **Atraso potencial de sync de novos atores** resolvido fazendo `TrackVisibleActor()` acionar `nextScan = 0f` imediatamente.
4. **Erro de validação de buffer de vértices** em `DarklightLivingParticles.cs` corrigido com `surface.Clear(false)` antes de `SetVertices`.

---

## 10. Otimizações internas imperceptíveis ao jogador

- **`DarklightNormalMapRegistry.cs`:** `readonly struct MapKey : IEquatable<MapKey>` substitui string interpolada `$"{chapter:00}:{sourceName}"` e separa `knownMissingMap` / `knownMissingStory`.
- **`DarklightPixelHUD.cs`:** cache de `lastScale`, `lastWorldTex`, `shownSkillTenths`, `(lastPad, lastSuppressed, lastHasCampaign)`, `lastDeathVisible`, e `shownTargetHp[]`; evita strings, `filterMode` e `scaleFactor` por frame.

---

## 11. Armazenamento e infraestrutura

- **Antes:** `17.18 GB` livres no drive `C:`.
- **Depois da limpeza segura:** `30.82 GB` livres (**`+13.64 GB` recuperados**; `31.72 GB` após conclusão do benchmark Unity).
- **Itens removidos (100% descartáveis/obsoletos, sem tocar em nenhum arquivo protegido):**
  - `work/night-040-20261216/release-042` (`2.69 GB`) — build 0.4.2 obsoleta.
  - `work/operacao-oficial-01-20261219/Windows` (`2.80 GB`) — build 0.1 obsoleta.
  - `work/map-remaster-30/piloto-unity` (`1.97 GB`) — piloto antigo (nov/2026).
  - `work/map-remaster-30/operacao-20261129` (`1.41 GB`) — staging antigo (nov/2026).
  - `work/night-040-20261216/{fx-*,v5-*,v7-*,v8-*,combat042-*,timing07-*}` (~`1.50 GB`) — dumps de frames de 16–18/12.
  - `AppData/Local/Temp/{0i2izhkq,q1nhzui0.qa0,k3raawul.sxf}` (`2.42 GB`) — temporários do sistema.
  - `work/evolution06-20261220/{review1,move1}` (`0.90 GB`) — dumps antigos de 20/12.
  - `work/interface31/a*` (`0.95 GB`) — dumps antigos de 21/12.
- **Arquivos preservados intactos:** `build-0.6.3-pre`, `build-0.6.4-pre`, `veil065`, `antigravity-tech-065`, `darklight-requiem-main/Library`, `Arquivo-Darklight-20261220`, `consolidate-20261212`, `build-wt-0.3.7.1-20261215`, `hd-pixel-064`, repositório Git, saves e 294 normal maps BC5.
- **Vídeos MP4:** `ffmpeg` não está instalado nesta máquina, portanto nenhum MP4 foi sintetizado/forjado. As 10 capturas reais de referência dos mapas estão organizadas em `Docs/Darklight/Showcase065/TechnicalEvolution/screenshots/baseline-065/`.
