[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Executable,
    [Parameter(Mandatory)][string]$OutputPath,
    [string]$Revision='unlabelled',
    [ValidateRange(10,120)][int]$SampleSeconds=30,
    [ValidateRange(2,120)][int]$WarmupSeconds=5,
    [ValidateRange(60,7200)][int]$TimeoutSeconds=5400,
    [ValidateRange(1,3999999999)][long]$EstimatedPeakGrowthBytes=1000000000,
    [switch]$CheckOnly
)
$ErrorActionPreference='Stop'
$exe=(Get-Item -LiteralPath $Executable).FullName
if([IO.Path]::GetExtension($exe) -ne '.exe'){throw 'Executable must be a Windows player.'}
$out=[IO.Path]::GetFullPath($OutputPath)
if(Test-Path -LiteralPath $out){throw 'Select a new output directory.'}
if($exe.Contains('"') -or $out.Contains('"') -or $Revision.Contains('"')){throw 'Arguments cannot contain quotes.'}
$real=Join-Path $env:USERPROFILE 'AppData/LocalLow/Fabio/DARKLIGHT REQUIEM'
if($out.TrimEnd('\').Equals($real.TrimEnd('\'),[StringComparison]::OrdinalIgnoreCase) -or $out.StartsWith($real.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Output must be outside personal saves.'}
if(Get-Process Unity -ErrorAction SilentlyContinue){throw 'An Editor is running. Complete that measurement first.'}
$drive=[IO.DriveInfo]::new([IO.Path]::GetPathRoot($out))
$before=$drive.AvailableFreeSpace
if($before -lt ($EstimatedPeakGrowthBytes+5000000000L)){throw 'Insufficient disk headroom.'}
if($CheckOnly){[pscustomobject]@{Executable=$exe;Output=$out;FreeBytes=$before;ExpectedGrowthBytes=$EstimatedPeakGrowthBytes;StopAtGrowthBytes=4000000000L};return}
New-Item -ItemType Directory -Path $out|Out-Null
$initialSaves=@{}
if(Test-Path -LiteralPath $real){Get-ChildItem -LiteralPath $real -File -Filter 'requiem-campaign*'|ForEach-Object {$initialSaves[$_.FullName]=(Get-FileHash -LiteralPath $_.FullName).Hash}}
$args=@('-darklightSilent','-disable-audio','-force-d3d11','-screen-width','1920','-screen-height','1080','-screen-fullscreen','0','--darklight-isolated-session',('"'+(Join-Path $out 'profile')+'"'),'--veil-player-benchmark',('"'+$out+'"'),'--veil-revision',('"'+$Revision+'"'),'--veil-sample-seconds',[string]$SampleSeconds,'--veil-warmup-seconds',[string]$WarmupSeconds,'-logFile',('"'+(Join-Path $out 'player.log')+'"'))
$player=Start-Process -FilePath $exe -ArgumentList $args -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru
$watch=[Diagnostics.Stopwatch]::StartNew()
$measurements=[Collections.Generic.List[object]]::new()
$counterStatus='No sample yet'
$peakGrowth=0L
$interruption=$null
$processPeakRam=0L
try{
    while(-not $player.WaitForExit(1000)){
        $peakGrowth=[Math]::Max($peakGrowth,$before-$drive.AvailableFreeSpace)
        if($peakGrowth -ge 4000000000L){$interruption='Disk growth reached 4 GB';break}
        if($watch.Elapsed.TotalSeconds -ge $TimeoutSeconds){$interruption='Wall clock timeout';break}
        $player.Refresh()
        $processPeakRam=[Math]::Max($processPeakRam,$player.WorkingSet64)
        try{
            # Windows PDH GPU Process Memory counter. Localization/provider support is reported explicitly.
            $samples=(Get-Counter '\GPU Process Memory(*)\Dedicated Usage' -MaxSamples 1 -ErrorAction Stop).CounterSamples
            $own=@($samples|Where-Object {$_.InstanceName -match ('^pid_'+$player.Id+'_') -and $_.Status -eq 0})
            if($own.Count){
                $bytes=($own|Measure-Object CookedValue -Sum).Sum
                $measurements.Add([pscustomobject]@{Utc=[DateTime]::UtcNow.ToString('O');ElapsedSeconds=$watch.Elapsed.TotalSeconds;ProcessId=$player.Id;DedicatedBytes=[long]$bytes;CounterInstances=$own.Count;WorkingSetBytes=$player.WorkingSet64})
                $counterStatus='Available through Windows PDH GPU Process Memory Dedicated Usage, aggregate across this PID GPU nodes'
            }else{$counterStatus='Unavailable, provider returned no valid GPU memory instances for the player PID'}
        }catch{$counterStatus='Unavailable, '+$_.Exception.Message}
    }
}finally{
    if(!$player.HasExited){if(!$interruption){$interruption='Runner interrupted'};Stop-Process -Id $player.Id -Force -ErrorAction SilentlyContinue;$player.WaitForExit()}
    $watch.Stop()
    $preserved=$true
    foreach($file in $initialSaves.Keys){if(!(Test-Path -LiteralPath $file) -or (Get-FileHash -LiteralPath $file).Hash -ne $initialSaves[$file]){$preserved=$false}}
    $measurements|Export-Csv -LiteralPath (Join-Path $out 'windows-process-memory.csv') -NoTypeInformation -Encoding utf8
    $peakDedicated=$null
    if($measurements.Count){$peakDedicated=($measurements|Measure-Object DedicatedBytes -Maximum).Maximum}
    [ordered]@{Executable=$exe;ExecutableSha256=(Get-FileHash -LiteralPath $exe).Hash;Revision=$Revision;ProcessId=$player.Id;ExitCode=$player.ExitCode;ElapsedSeconds=$watch.Elapsed.TotalSeconds;Interruption=$interruption;PeakGrowthBytes=$peakGrowth;ProcessPeakWorkingSetBytes=$processPeakRam;DedicatedProcessGpuMemoryPeakBytes=$peakDedicated;GpuCounterStatus=$counterStatus;GpuCounterSamples=$measurements.Count;PersonalCampaignSavesPreserved=$preserved;FinishedUtc=[DateTime]::UtcNow.ToString('O')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $out 'run.json') -Encoding utf8
}
if($interruption){throw $interruption}
if(!$preserved){throw 'Personal campaign save verification failed.'}
if($player.ExitCode -ne 0){throw "Player exited with $($player.ExitCode). Inspect player.log and benchmark.json."}
$report=Get-Content -LiteralPath (Join-Path $out 'benchmark.json') -Raw|ConvertFrom-Json
if(!$report.success -or $report.rows.Count -ne 20){throw 'Incomplete benchmark receipt.'}
[pscustomobject]@{Success=$report.success;Scenarios=$report.rows.Count;Output=$out;GpuCounterStatus=$counterStatus;DedicatedGpuPeakBytes=$peakDedicated}
