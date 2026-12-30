[CmdletBinding()]
param([Parameter(Mandatory)][string]$Apk,
    [switch]$Cinema0665,
    [switch]$Cinema0666,
    [string]$AndroidPlayer='C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Data/PlaybackEngines/AndroidPlayer')
$ErrorActionPreference='Stop'
$file=Get-Item -LiteralPath $Apk
$dest=$file.DirectoryName
$tools=Join-Path $AndroidPlayer 'SDK/build-tools/36.0.0'
if($Cinema0665 -or $Cinema0666){
    if($Cinema0665 -and $Cinema0666){throw 'Select only one release'}
    $version = if($Cinema0666){'0.6.6.6-pre'}else{'0.6.6.5-pre'}
    $code = if($Cinema0666){111}else{110}
    $expectedVersion=[regex]::Escape("versionName='$version'")
}else{$expectedVersion="versionName='0[.]6[.]6'"}
$badging=& "$tools/aapt.exe" dump badging $file.FullName
if($LASTEXITCODE -ne 0){throw "Unreadable manifest"}
$badging|Set-Content "$dest/manifest-summary.txt" -Encoding utf8
$native=$badging|Where-Object{$_ -like 'native-code:*'}
if(($badging[0] -notmatch "name='com.darklight.requiem.inspection'") -or ($badging[0] -notmatch $expectedVersion) -or $native.Trim() -ne "native-code: 'arm64-v8a'"){throw "Unexpected identity: $($badging[0]) $native"}
if(!($badging -match '^launchable-activity:') -or !($badging -match '^application-icon-')){throw 'Missing application resources'}
$signature=& "$AndroidPlayer/OpenJDK/bin/java.exe" -jar "$tools/lib/apksigner.jar" verify --verbose --print-certs $file.FullName
if($LASTEXITCODE -ne 0){throw "Invalid APK signature"}
$signature|Set-Content "$dest/signature.txt" -Encoding utf8
& "$tools/zipalign.exe" -c -P 16 4 $file.FullName
if($LASTEXITCODE -ne 0){throw "Unaligned APK"}
if($Cinema0665 -or $Cinema0666){
    if($badging[0] -notmatch "versionCode='$code'" -or !($signature -match 'Verified using v2 scheme .*: true') -or !($signature -match 'certificate SHA-256 digest: bc31d27be8f31fd29f1949e50f7cb0a16decfce07fca89746916ddfa80b2fad5')){throw 'Unexpected APK version or signer'}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
    if($Cinema0665 -or $Cinema0666){
        foreach($id in 1..8){
            $entry=$zip.GetEntry(('assets/Severance/CS{0:00}.mp4' -f $id))
            if(!$entry -or $entry.Length -lt 1000000){throw "Missing CS$id"}
        }
    }
    foreach($required in 'AndroidManifest.xml','lib/arm64-v8a/libil2cpp.so','lib/arm64-v8a/libunity.so','classes.dex'){
        if(!$zip.GetEntry($required)){throw "Missing $required"}
    }
    if($zip.Entries.FullName -match '\.(jks|keystore|pem|pfx|pdb|apk|aab)$'){throw "Unexpected packaged file"}
    $unityData=$zip.Entries|Where-Object FullName -like 'assets/bin/Data/*'|Measure-Object Length -Sum
    if($unityData.Sum -lt 50000000){throw 'Missing Unity offline content'}
} finally { $zip.Dispose() }
$sha=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
"$sha  $($file.Name)"|Set-Content "$dest/SHA256.txt" -Encoding ascii
[pscustomobject]@{Bytes=$file.Length;Sha256=$sha;ABI=$native;Data=$unityData.Sum;Verified=$true}|ConvertTo-Json|Tee-Object "$dest/apk-verification.json"
