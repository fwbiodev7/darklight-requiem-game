# Pré-Oficial 0.2 · 13/12/2026

Worktree f/work/consolidate-20261212, base 35a26d5e. Build preservada em ../build-art-integration-20261213/Windows. Sem push.

- dfa12861 altera CampaignAlly, CampaignAllies, CampaignSkins, LadyPresentation, LadySkins, CastArtContract, ArtContractValidator e LadySkinTests. Histerese de direção em caminhada, associação derivada do cosmético salvo sem recriar a aliada, Sylvie sem esquiva, repouso em Walk 0. Desbloqueio condicionado a revisão e contrato. Não ativar SylvieReviewed antes de validar.
- 48/232 quadros integrados. Walk S N SW, Shot E SE S. Faltam 5 Walk, 5 Shot, 8 Hurt (8 quadros cada) e 8 Defeat (5 cada). Candidatas em ../art-integration-20261212/sylvie02/{Walk,Shot,Reactions}. Conferir mãos, chifre esquerdo quebrado, anatomia e alfa. Sem idle ou esquiva adicionais.
- Vídeo 0–12 s mostra acompanhamento da Lady, 14–24 s outra forma de Fabius. TimeSeverance nas oito direções usa 4/1/3 e colisão do perfil intencional. Não importar Leve1. Falta observar especial e pesado em execução.
- Roslyn com rsp da Unity compilou Runtime, Editor e EditModeTests. git diff --check limpo. EditMode interrompido pelo monitor, pico 442187776 bytes, sem veredito. Logs e QA em ../art-integration-20261212. Sem PlayMode ou build 0.2.
- Disco inicial 17,85 GB. Removidos 2070 PNGs de capturas intermediárias de outubro após conferir exportações e quatro ZIPs duplicados com SHA-256 igual. Cerca de 20,45 GB disponíveis. Voltar a executar Unity apenas com folga. Preservar 20 GB e build anterior.
- Prioridade atual gerar lotes em três frentes. Após revisão, importar com ferramentas existentes, revalidar no Editor e só então gerar uma única build e jogar cinco minutos isolados.

## Estado final que substitui a contagem inicial
5f1d8981 integrou 25 folhas, 232 nomes únicos via git grep HEAD (usar -Force para metas ocultas). SylvieSupportBow8 tem Walk, Hurt e Shot 8x8, Defeat 8x5. Caminhadas, dano e morte aprovados pelo usuário. Disparos N v3, SW v3 e W inicial aprovado. Nova W_tiara-edit fora do jogo, avaliar antes de substituir. Verificar artefato dourado Hurt NW quadro 1, tiros, pivôs e enquadramento. Importador ../art-integration-20261212/sylvie02/import02.py. Bloqueio visual permanece até inspeção real, depois definir SylvieReviewed e validar associação após carregar, trocar mapa e reiniciar.
Correção adicional de Ultimate Loki mantém idle místico direcional durante Charging sem folha própria. Não resolve por si só o especial. Priorizar reprodução e validação das duas falhas, medir jitter Lady e checar 8 direções. Compilação Roslyn anterior à última mudança passou. Unity interrompida por disco. Último saldo 4% janela e 23% semanal. Disco ~20,2 GB, obter folga antes da Unity. Não publicar nem classificar 0.2.
