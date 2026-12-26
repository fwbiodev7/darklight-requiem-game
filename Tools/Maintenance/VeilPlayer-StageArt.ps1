[CmdletBinding()]
param([Parameter(Mandatory)][string]$Stage,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
if($Folder -notmatch '^build-0\.6\.5-art-[a-z0-9-]+$'){throw 'Fresh art build name required.'}
$dest=Join-Path (Resolve-Path ..).Path "$Folder/Windows"
& ./Tools/Maintenance/VeilPlayer-StageIncremental.ps1 -BaseWindows ../build-0.6.4-pre/Windows -Stage $Stage -OutputWindows $dest
$bundle='DarklightRequiem_Data/StreamingAssets/darklight-requiem-content'
$receipt=Get-Content (Join-Path $dest 'build-065.json') -Raw|ConvertFrom-Json
if($receipt.content -ne (Get-FileHash (Join-Path $dest $bundle)).Hash){throw 'Mismatched content bundle.'}
foreach($key in 'darklight/storiesmagic/arcana065flight','darklight/storiesmagic/storiesrunes065'){
 if($key -notin $receipt.assets){throw "Missing $key"}
}
@(
    '@echo off'
    'cd /d "%~dp0"'
    'start "" "DarklightRequiem.exe" -force-d3d11 -screen-width 1920 -screen-height 1080 -disable-audio -darklightSilent --darklight-isolated-session "%~dp0..\Perfil-QA"'
) |Set-Content (Join-Path $dest 'Jogar-065-D3D11.cmd') -Encoding ascii
Get-Item (Join-Path $dest 'DarklightRequiem.exe') |Select-Object FullName,Length
