[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [Parameter(Mandatory)][string]$EditorPath,
    [Parameter(Mandatory)][string]$MonitorPath,
    [Parameter(Mandatory)][string]$RevisionLabel,
    [Parameter(Mandatory)][string]$OutputPath,
    [ValidateRange(10,120)][int]$SampleSeconds=30,
    [ValidateRange(2,120)][int]$WarmupSeconds=5,
    [long]$EstimatedPeakGrowthBytes=500000000L,
    [switch]$InstallFixture,
    [switch]$CheckOnly
)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath $ProjectPath).Path
$editor=(Resolve-Path -LiteralPath $EditorPath).Path
$monitor=(Resolve-Path -LiteralPath $MonitorPath).Path
$output=[IO.Path]::GetFullPath($OutputPath)
if(Test-Path -LiteralPath $output){throw 'OutputPath must be a new directory for an independent run.'}
if($EstimatedPeakGrowthBytes -le 0 -or $EstimatedPeakGrowthBytes -ge 4000000000L){throw 'Provide a peak growth estimate below 4 GB.'}
if(Get-Process Unity -ErrorAction SilentlyContinue){throw 'Close the existing Unity instance before this sequential run.'}
$source=Join-Path $PSScriptRoot '../../Assets/Darklight/Tests/PlayMode/Veil065BenchmarkTests.cs'
$target=Join-Path $project 'Assets/Darklight/Tests/PlayMode/Veil065BenchmarkTests.cs'
$sourceHash=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
if(Test-Path -LiteralPath $target){if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $sourceHash){throw 'Target fixture differs. Use the identical reviewed fixture for both revisions.'}}
elseif(-not $InstallFixture){throw 'The baseline needs the identical fixture. Use -InstallFixture to add only the benchmark source and its meta.'}
$check=& $monitor -ProjectPath $project -EditorPath $editor -LogFile (Join-Path $output 'unity.log') -CheckOnly
if($check.FreeBytes -lt ($EstimatedPeakGrowthBytes+5000000000L)){throw 'Insufficient free space for the estimated peak and 5 GB reserve.'}
$revision=(& git -C $project rev-parse HEAD).Trim()
if($CheckOnly){[pscustomobject]@{Ready=$true;Revision=$revision;Label=$RevisionLabel;FixtureSha256=$sourceHash;EstimatedPeakGrowthBytes=$EstimatedPeakGrowthBytes;FreeBytes=$check.FreeBytes;Output=$output};return}
if(-not (Test-Path -LiteralPath $target)){Copy-Item -LiteralPath $source -Destination $target;Copy-Item -LiteralPath ($source+'.meta') -Destination ($target+'.meta')}
[IO.Directory]::CreateDirectory($output)|Out-Null
$vars=@{VEIL065_BENCHMARK_OUTPUT=$output;VEIL065_BENCHMARK_REVISION=($RevisionLabel+'@'+$revision);VEIL065_BENCHMARK_FIXTURE_SHA256=$sourceHash;VEIL065_BENCHMARK_SECONDS=[string]$SampleSeconds;VEIL065_BENCHMARK_WARMUP=[string]$WarmupSeconds}
$previous=@{}
foreach($key in $vars.Keys){$previous[$key]=[Environment]::GetEnvironmentVariable($key,'Process');[Environment]::SetEnvironmentVariable($key,$vars[$key],'Process')}
try{
    & git -C $project diff --stat | Set-Content -LiteralPath (Join-Path $output 'working-tree-diff.txt') -Encoding utf8
    $vars | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'run-environment.json') -Encoding utf8
    # Graphical PlayMode only. No -nographics and no player build or MP3 import.
    & $monitor -ProjectPath $project -EditorPath $editor -LogFile (Join-Path $output 'unity.log') -EditorArguments @('-runTests','-testPlatform','PlayMode','-testFilter','Darklight.Tests.Veil065BenchmarkTests.TenMapsExplorationAndCombat','-testResults',('"'+(Join-Path $output 'results.xml')+'"'),'-screen-width','1920','-screen-height','1080','-force-d3d11')
    if($LASTEXITCODE -ne 0){throw "Unity/monitor failed with exit code $LASTEXITCODE. Inspect unity.log and its disk report."}
    if(-not (Test-Path -LiteralPath (Join-Path $output 'benchmark.json'))){throw 'No benchmark report was produced.'}
    $report=Get-Content -LiteralPath (Join-Path $output 'benchmark.json') -Raw|ConvertFrom-Json
    if($report.rows.Count -ne 20){throw 'The report is incomplete. Preserve it as a partial run.'}
    [xml]$results=Get-Content -LiteralPath (Join-Path $output 'results.xml') -Raw
    if($results.'test-run'.failed -ne '0' -or $results.'test-run'.passed -ne '1'){throw 'The benchmark fixture did not pass.'}
    [pscustomobject]@{Revision=$report.revision;Scenarios=$report.rows.Count;Output=$output;Environment=$report.environment}
}finally{foreach($key in $vars.Keys){[Environment]::SetEnvironmentVariable($key,$previous[$key],'Process')}}
