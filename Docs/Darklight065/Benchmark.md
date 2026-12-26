# Benchmark comparativo 0.6.4 e 0.6.5

A ferramenta está preparada para diagnóstico gráfico em PlayMode do Editor. O relatório da rodada distingue execuções completas e parciais. A execução em Editor inclui seu custo e não certifica 120 FPS da build Windows. Para certificação final, repetir a matriz em players com a mesma instrumentação, RTX 3050, 1920×1080 e captura externa de VRAM dedicada.

## Matriz e estímulos

A fixture `Darklight.Tests.Veil065BenchmarkTests.TenMapsExplorationAndCombat` percorre os dez mapas reais com `PreviewChapter`. Cada mapa tem exploração e combate, totalizando 20 cenários. São cinco segundos de aquecimento e trinta segundos de amostragem por cenário, configuráveis no runner. Carregamentos e o aquecimento ficam fora das amostras. A semente é fixa por mapa.

Na exploração, o jogador percorre um caminho real calculado pela navegação entre spawn e aliado, nos dois sentidos, com `DarklightNavigation.SafeStep`. No combate, seis inimigos reais atacam o jogador, que alterna ataques leves e pesados autorais ao entrar em Neutral. O estímulo usa `TriggerAttack` do modelo e não simula um playtest humano ou controles. Os participantes recebem vida elevada para sustentar o cenário. O cenário é uma carga padronizada e não reproduz cada encontro de campanha ou bossfight.

O probe registra FPS médio, 1% low como o inverso da média dos 1% frames mais lentos, frame time médio e p95 pelo nearest rank, CPU/GPU por `FrameTimingManager` quando disponíveis, RAM do processo Editor, memória reservada Unity e estimativa de memória alocada pelo driver gráfico. A estimativa de driver não equivale a VRAM física dedicada. `cpuSamples`/`gpuSamples` mostram a cobertura dos timers. Valor `-1` identifica timer indisponível. Só timestamps distintos entram nas médias de CPU/GPU. A RAM e a estimativa gráfica são amostradas a cada segundo. Dados crus de frame time não são exportados nesta versão.

## Preparação e execução sequencial

Usar Unity 6000.6.0f1 e o cache Library já aquecido. Manter uma Unity por vez. O alvo de composição do HUD e mundo usa resolução fixa 1920×1080 antes de fechar o Editor. Os argumentos de tela não garantem a resolução interna do Game view, por isso a fixture a verifica e falha se divergir.

A resolução, API D3D11, qualidade, máquina, versão Unity, semente, duração, vSync desativado e alvo sem limite devem coincidir. Fechar aplicações que competem por CPU/GPU e manter as mesmas preferências gráficas de Darklight em ambas as execuções. O código não altera PlayerPrefs. Registrar a revisão e todas as modificações do baseline, incluindo a instrumentação adicionada.

Exemplo de execução a partir desta worktree, ajustando os caminhos do Editor e do monitor existente. O monitor deve ser `Tools/maintenance/Invoke-UnityDiskBudget.ps1` da cópia canônica aquecida.

```powershell
$monitor='C:/Users/Usuario/Documents/Codex/2026-10-10/f/darklight-requiem-main/Tools/maintenance/Invoke-UnityDiskBudget.ps1'
$editor='C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe'
$runner='./Tools/maintenance/Veil065-RunBenchmark.ps1'
& $runner -ProjectPath '../hd-pixel-064' -EditorPath $editor -MonitorPath $monitor -RevisionLabel '064' -OutputPath '../benchmark-064-run01' -InstallFixture -CheckOnly
& $runner -ProjectPath '../hd-pixel-064' -EditorPath $editor -MonitorPath $monitor -RevisionLabel '064' -OutputPath '../benchmark-064-run01' -InstallFixture
& $runner -ProjectPath '.' -EditorPath $editor -MonitorPath $monitor -RevisionLabel '065' -OutputPath '../benchmark-065-run01'
& './Tools/maintenance/Veil065-CompareBenchmark.ps1' -Baseline '../benchmark-064-run01/benchmark.json' -Candidate '../benchmark-065-run01/benchmark.json' -OutputCsv '../benchmark-065-vs064-run01.csv'
```

`-InstallFixture` adiciona somente esta fixture e sua meta ao baseline se estiverem ausentes. Um arquivo existente com hash diferente bloqueia a comparação. Nenhum comando acima foi executado durante a preparação. O runner exige saída nova e usa o monitor de disco para interromper a Unity lançada ao alcançar o limite monitorado de crescimento de 4 GB. A estimativa padrão é 500 MB para compilação incremental e logs. Reavaliar a estimativa se o cache ou as configurações divergirem. A checagem exige 5 GB de reserva além da estimativa e recusa importação integral sem cache aquecido.

O filtro executa apenas a fixture do benchmark. Não incluir a suíte inteira nesse comando. A duração padrão da matriz é aproximadamente doze minutos, além de carregamentos e compilação. Fazer pelo menos três pares intercalados baseline/candidata com as mesmas condições para avaliar variação. O CSV conserva os valores de cada cenário e o delta de p95, sem aprovar automaticamente regressões.

## Silêncio, saves e MP3

`DarklightAutomation.Silent` e `AudioListener.pause` são definidos antes da cena. A fixture verifica que nenhuma AudioSource está tocando. Os valores anteriores são restaurados. O volume do sistema e `AudioListener.volume` permanecem intactos.

Os saves usam `DarklightProgress.IsolateStorageForTests` em `work/veil065-benchmark/<sessão>/campaign.json`. A proteção `Darklight.Tests.Output` também é ativada antes da cena. Os dados isolados ficam preservados como evidência. Atlas já bloqueia gravação em sessões Silent/protegidas. A cena é descarregada antes de liberar o isolamento.

A ausência de MP3 não impede este benchmark. Ele não acessa arquivos de áudio, não importa músicas e não inclui o teste `SuppliedPrivateMp3DecodesWithoutCreatingAnAudioSource`. As verificações EditMode que exigem um MP3 privado continuam sendo verificações distintas e não podem ser declaradas aprovadas por este filtro. A cópia atual de `TodaySkinMusic.Awake` não carrega trilhas legadas. Os sons sintéticos existentes da inicialização permanecem silenciosos.

## Lacunas de validação

A ferramenta precisa compilar e rodar no Editor antes de produzir números confiáveis. CPU/GPU podem ficar indisponíveis se os timers de frame não forem suportados ou habilitados. Não habilitar opções de projeto apenas em uma revisão. VRAM dedicada, percentis CPU/GPU, ensaio de player e carga específica de cada bossfight permanecem pendentes. Não preencher métricas ausentes com estimativas apresentadas como medição.
