[CmdletBinding()]
param([Parameter(Mandatory)][string]$BaseWindows,[Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][string]$OutputWindows)
$ErrorActionPreference='Stop'
$base=(Resolve-Path -LiteralPath $BaseWindows).Path
$source=(Resolve-Path -LiteralPath $Stage).Path
$out=[IO.Path]::GetFullPath($OutputWindows)
if(Test-Path -LiteralPath $out){throw 'Use a fresh Windows output path.'}
if($out.StartsWith($base+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Reference directory is protected.'}
$runtime='DarklightRequiem_Data/Managed/Darklight.Runtime.dll'
$bundle='darklight-requiem-content'
$dll=Get-Item -LiteralPath (Join-Path $source 'Managed/Darklight.Runtime.dll')
$content=Get-Item -LiteralPath (Join-Path $source "BundleStage/$bundle")
$files=Get-ChildItem -LiteralPath $base -Force|Where-Object Name -notmatch 'BackUpThisFolder|BurstDebug'
$bytes=($files|ForEach-Object {if($_.PSIsContainer){Get-ChildItem -LiteralPath $_.FullName -Recurse -File}else{$_}}|Measure-Object Length -Sum).Sum+$content.Length+$dll.Length
$drive=[IO.DriveInfo]::new([IO.Path]::GetPathRoot($out))
if($bytes -ge 3800000000 -or $drive.AvailableFreeSpace -lt 5000000000+$bytes){throw 'Staging exceeds disk budget.'}
$original=(Get-FileHash -LiteralPath (Join-Path $base $runtime)).Hash
New-Item -ItemType Directory -Path $out|Out-Null
foreach($item in $files){Copy-Item -LiteralPath $item.FullName -Destination $out -Recurse}
Copy-Item -LiteralPath $dll.FullName -Destination (Join-Path $out $runtime) -Force
$stream=Join-Path $out 'DarklightRequiem_Data/StreamingAssets'
New-Item -ItemType Directory -Force -Path $stream|Out-Null
Copy-Item -LiteralPath $content.FullName -Destination $stream
if((Get-FileHash (Join-Path $base $runtime)).Hash -ne $original){throw 'Reference changed'}
if((Get-FileHash (Join-Path $out $runtime)).Hash -ne (Get-FileHash $dll.FullName).Hash){throw 'DLL copy error'}
@{version='0.6.5-pre incremental';baseVersion='0.6.4-pre';runtime=(Get-FileHash $dll.FullName).Hash;content=(Get-FileHash $content.FullName).Hash;estimatedBytes=$bytes;assets=Get-Content (Join-Path $source 'resources.txt')}|ConvertTo-Json|Set-Content (Join-Path $out 'build-065.json')
