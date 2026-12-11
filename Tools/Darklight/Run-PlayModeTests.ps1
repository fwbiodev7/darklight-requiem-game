param(
    [string]$ProjectPath = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path,
    [string]$Filter = "Darklight.Tests",
    [string]$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe"
)
$env:UNITY_MCP_DISABLE = "1"
$xml = Join-Path $ProjectPath "outputs\playmode-results.xml"
$log = Join-Path $ProjectPath "outputs\playmode.log"
New-Item -ItemType Directory -Force -Path (Split-Path $xml) | Out-Null
$p = Start-Process -FilePath $UnityExe -ArgumentList "-batchmode -projectPath `"$ProjectPath`" -runTests -testPlatform PlayMode -testFilter `"$Filter`" -testResults `"$xml`" -logFile `"$log`"" -Wait -PassThru
exit $p.ExitCode
