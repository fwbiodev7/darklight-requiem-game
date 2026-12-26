# Ecos de outros mundos · 0.6.5

As 12 descobertas mantêm os índices de arte, leitura e recompensa persistidos. O texto liga cada objeto às oficinas, arquivos, jardins, criptas e pontes reais. Santuário da Raposa passa ao Jardim dos Ecos. A faixa ocupa uma vitrine do Laboratório Eclipse. O Último Peregrino permanece no Observatório, com fogo e espada originais e figura inteira AshRonin já existente no projeto. Essa reutilização é uma decisão desta rodada e requer revisão visual no mapa.

A colocação busca candidatos navegáveis ao redor da memória, afastando os centros dos checkpoints em 5,2 unidades e aliados, memória e portal em 3,2. As descobertas usam alcance 1,75 para interação. As posições anteriores são penalizadas para separar descobertas entre si. Quando o mapa não oferece candidato com toda a folga, escolhe a maior folga disponível. A validação runtime deve confirmar os afastamentos e a seleção real da tecla E nos dez mapas.

O peregrino usa DarklightNPCView e o movimento de repouso Quiet existente. Sem novos quadros, deformação ou alterações no sprite original. A chama e a espada continuam no mesmo quadro original. Nenhuma nova reprodução sonora.

Experiência das primeiras leituras e da memória usa AwardExperience, acionando o efeito real de nível. ClaimVisitor conserva contrato persistido e recompensa única. O fluxo de recompensa compara o nível antes/depois do Award interno para exibir ascensão sem repetir XP ou alterar a recompensa única.

Filtro EditMode DarklightEchoes065Tests. Verificação estática diff --check aprovada. Unity não executada pelo subagente. Falta validar posição, anatomia/escala e repouso no quadro real, luz da fogueira e interação em PlayMode.
