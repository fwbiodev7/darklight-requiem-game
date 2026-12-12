# Handoff — Art Integration e build Windows

12/12/2026. Worktree `f/work/consolidate-20261212`, branch `codex/evolution-3-20261213`. Base local da Evolution 3.0 `c58ddc08`. Entrega exclusivamente local.

## Alterações preparadas

- `ac25921e` integra as reações da Espada Mística e remove o ataque leve da forma com espada. A remoção cobre entrada, buffer, execução direta, encadeamento aéreo, fallback, treinamento, guia, arsenal e HUD. O Time Severance e o especial da arma continuam nas oito direções. O restante do combate mantém suas ações.
- `852498ee` integra Lady Arqueira e Sylvie. Caminhada e disparo da Lady cobrem oito direções. Cinco idles foram recebidos, quatro passaram. Das seis esquivas recebidas, cinco passaram. Dano Sul usa os quadros novos. A saída da flecha preserva preparação, facções, trajetória, colisão e dano único. Sylvie recebeu três caminhadas e três disparos sob o gate de skin incompleta.
- 58 folhas e 464 quadros verificados pela integridade do ZIP e SHA-256. 56 folhas e 448 quadros no catálogo de assets, incluindo 24 Loki, 26 Lady Arqueira e seis Sylvie. O atlas idle de Loki contém oito poses estáticas à parte.
- Quarentena fora de Assets em `f/work/art-integration-20261212/quarantine`. Idle Oeste da Lady tem fundo opaco e a esquiva Leste tem corte no quadro inicial. As animações existentes resolvem as lacunas.

## Cobertura que precisa de arte

- Loki. As esquivas aprovadas antigas continuam disponíveis. Dano místico E/S, morte mística E/NE/NW/S/SE e parry místico S. As demais direções desses estados e carregamento místico seguem pendentes.
- Lady Arqueira. Idle W/NW/SE/SW, esquiva E/SE/SW, dano nas sete direções além de S e morte com arco nas oito direções.
- Sylvie. Caminhada S/N/SW e disparo S/E/SE são os disponíveis no pacote. Demais direções e artes obrigatórias de mestre/derrota permanecem pendentes. A variante permanece indisponível na seleção de produção.

## Validação e retomada

- Aponte Unity 6000.6.0f1 para a worktree aquecida, com saves isolados. Operação em `f/work/art-integration-20261212`, com os logs, XMLs, recibos de arte e o runner. Renderização usa Direct3D 11 nos testes. Reserve 20 GB livres, execute uma instância pesada por vez e confira o conteúdo dos XMLs.
- As primeiras duas tentativas EditMode foram interrompidas pelo monitor de disco antes do XML. A primeira usava GPU nula e o log mostrou falhas de RenderTexture. A segunda usava Direct3D 11. A terceira foi iniciada após liberar RAM de três instâncias ociosas do Sprite Forge.
- Confira o anexo de resultados abaixo. Quando uma nova build existir, valide `build-result.json`, o bundle sem temporários, os screenshots em runtime e os logs dos probes `--darklight-integration-check`, `--requiem-combat-art-capture` e `--requiem-campaign-e2e` com `--darklight-isolated-session`. O E2E precisa passar pelo checkpoint 3 e terminar a campanha.
- A build de referência da Evolution continua em `f/work/build-evolution-20261213/Windows/DarklightRequiem.exe`. Não publique a branch antes da aprovação.

## Estado dos recibos

- EditMode completo foi tentado em três processos e o EditMode focado em mais um. Todos pararam no monitor de disco antes de gravar XML. PlayMode, screenshots da integração, E2E do checkpoint 3 e performance da nova versão seguem pendentes.
- Build Windows x64 com LZ4 interrompida durante a preparação do player. O monitor mediu pico de 6.109.437.952 bytes de crescimento. Sem executável novo e sem `build-result.json`. O log e o recibo de disco estão em `f/work/art-integration-20261212/build-final.log` e `build-final.log.disk.json`.
- Disco livre ao encerrar. 26,22 GB. Limpeza restrita a cache regenerável, cópia de cache de player com hash idêntico à build Evolution e pacotes temporários do instalador. A tentativa de limpeza recursiva foi bloqueada pela política automática e substituída por limpeza de arquivos identificados.
- Retome com folga de armazenamento e uma estratégia que mantenha os picos dentro do orçamento de disco. Valide os XMLs antes de promover a build. O runner de runtime Windows está em `f/work/art-integration-20261212/Run-ArtIntegrationWindows.ps1`.
