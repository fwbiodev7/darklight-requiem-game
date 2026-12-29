[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ProjectPath,
    [Parameter(Mandatory)][string]$EditorPath,
    [Parameter(Mandatory)][string]$LogFile,
    [string[]]$EditorArguments = @(),
    [ValidateSet("Windows","AndroidModule","AndroidTools","AndroidImport","AndroidBuild")]
    [string]$Operation = "Windows",
    [long]$BudgetBytes = 4000000000L,
    [long]$ReserveBytes = 5000000000L,
    [switch]$Consolidated066Build,
    [switch]$ObserveOnly,
    [switch]$CheckOnly
)

$ErrorActionPreference = 'Stop'
function Stop-MonitoredTree([System.Diagnostics.Process]$Process) {
    if ($Process.HasExited) { return }
    # Windows PowerShell 5.1 has no Process.Kill(entireProcessTree) overload.
    # The process handle stays open while we terminate the editor and its build workers.
    & "$env:SystemRoot\System32\taskkill.exe" /PID $Process.Id /T /F | Out-Null
    if ($LASTEXITCODE -ne 0 -and -not $Process.HasExited) {
        throw "Failed to stop monitored process tree PID $($Process.Id) (exit $LASTEXITCODE)."
    }
    $Process.WaitForExit()
}
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$editor = Get-Item -LiteralPath $EditorPath
$log = [IO.Path]::GetFullPath($LogFile)
$root = [IO.Path]::GetPathRoot($project)
$drive = [IO.DriveInfo]::new($root)
$android = $Operation -ne "Windows"
$install = $Operation -in "AndroidModule","AndroidTools"
if($Consolidated066Build){
    $method = if($Operation -eq 'AndroidBuild'){'Darklight.Editor.DarklightMobileInspection.Build'}else{'Darklight.Editor.DarklightPreOficial065Builder.Consolidated066'}
    $i=[array]::IndexOf($EditorArguments,'-executeMethod')
    if($Operation -notin 'Windows','AndroidBuild' -or $i -lt 0 -or $EditorArguments[$i+1] -cne $method -or $ObserveOnly -or $BudgetBytes -gt 22000000000L){throw 'Invalid 0.6.6 build budget'}
    if($android -and ($EditorArguments -notcontains "Android" -or $EditorArguments -notcontains "-buildTarget")){throw "Android target required"}
    $ReserveBytes=[math]::Max(10000000000L,$ReserveBytes)
} elseif($android){
    $ReserveBytes=[math]::Max(8000000000L,$ReserveBytes)
    if($BudgetBytes -gt 10000000000L -or $ObserveOnly){throw "Android budget violation"}
    if(!$install -and ($EditorArguments -notcontains "Android" -or $EditorArguments -notcontains "-buildTarget")){throw "Android target required"}
} elseif($BudgetBytes -gt 4000000000L){throw "Windows budget is 4 GB"}
$reserve = $ReserveBytes
if ($BudgetBytes -lt 1 -or $reserve -lt 5000000000L) {throw "Invalid limits"}
if ($editor.Name -ne 'Unity.exe') { throw 'Aponte EditorPath para Unity.exe.' }
if ([IO.Path]::GetPathRoot($log) -ne $root) { throw 'O log deve estar no mesmo volume do projeto.' }
if ($EditorArguments -match '^-(projectPath|logFile)$') { throw 'Use ProjectPath e LogFile do monitor.' }
if (Get-Process Unity -ErrorAction SilentlyContinue) { throw 'Já existe uma instância da Unity.' }
if (-not (Test-Path -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt')) -or
    -not (Test-Path -LiteralPath (Join-Path $project 'Assets/Darklight/Scenes/DarklightCampaign.unity'))) {
    throw 'A cópia do projeto está incompleta.'
}
if (-not (Test-Path -LiteralPath (Join-Path $project 'Library/ArtifactDB')) -or
    -not (Test-Path -LiteralPath (Join-Path $project 'Library/DataStore/uds.db'))) {
    throw 'O cache aquecido está ausente. A importação completa deste projeto excedeu 5 GB.'
}
$before = $drive.AvailableFreeSpace
$stopAt = [Math]::Min($BudgetBytes, $before - $reserve)
if (-not $ObserveOnly -and $stopAt -lt 2000000000L) { throw 'O volume precisa de mais espaço livre para manter a reserva de 5 GB.' }
if ($CheckOnly) {
    [pscustomobject]@{ Ready = $true; Project = $project; FreeBytes = $before; ObservedStopAtBytes = $stopAt }
    return
}
if (Test-Path -LiteralPath $log) { throw 'Escolha um caminho novo para o log.' }
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($log)) | Out-Null

$unityArgs = @('-batchmode', '-darklightSilent', '-job-worker-count', '1',
    '-projectPath', ('"{0}"' -f $project), '-logFile', ('"{0}"' -f $log)) + $EditorArguments
if($install){
    $cli=(Get-Command unity.exe -CommandType Application).Source
    if($cli -notlike "*\Unity\bin\unity.exe"){throw "Expected Unity CLI"}
    $unityArgs=@("install-modules","-e","6000.6.0f1","--non-interactive","--accept-eula","--retries","1","-m")
    if($Operation -eq "AndroidModule"){$unityArgs+=@("android","--no-child-modules")}
    else{$unityArgs+=@("android-open-jdk-17.0.18+8","android-sdk-ndk-tools","--child-modules")}
    $unity=Start-Process -FilePath $cli -ArgumentList $unityArgs -WindowStyle Hidden -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
}else{
$unity = Start-Process -FilePath $editor.FullName -ArgumentList $unityArgs -WorkingDirectory $project -WindowStyle Hidden -PassThru
}
$peak = 0L
$budgetStop = $false
do {
    $exited = $unity.WaitForExit(200)
    $peak = [Math]::Max($peak, $before - $drive.AvailableFreeSpace)
    if (-not $ObserveOnly -and $peak -ge $stopAt -and -not $exited) {
        $budgetStop = $true
        Stop-MonitoredTree $unity
        $exited = $true
    }
} until ($exited)

$result = [pscustomobject]@{
    UnityExitCode = $unity.ExitCode
    Operation = $Operation
    ReserveBytes = $reserve
    CutoffBytes = $stopAt
    BudgetBytes = $(if ($ObserveOnly) { $null } else { $BudgetBytes })
    PeakGrowthObservedBytes = $peak
    FreeBeforeBytes = $before
    FreeAfterBytes = $drive.AvailableFreeSpace
    InterruptedForDisk = $budgetStop
    Log = $log
}
[IO.File]::WriteAllText("$log.disk.json", ($result | ConvertTo-Json -Compress))
$result
if (-not $ObserveOnly -and ($budgetStop -or $peak -ge $BudgetBytes)) { exit 88 }
exit $unity.ExitCode
