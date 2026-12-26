[CmdletBinding()]
param([Parameter(Mandatory)][string]$Baseline,[Parameter(Mandatory)][string]$Candidate,[Parameter(Mandatory)][string]$OutputCsv)
$ErrorActionPreference='Stop'
$a=Get-Content -LiteralPath $Baseline -Raw|ConvertFrom-Json
$b=Get-Content -LiteralPath $Candidate -Raw|ConvertFrom-Json
foreach($key in @('schema','fixtureSha256','environment','unity','graphicsApi','gpu','cpu','width','height','quality','vSync','targetFrameRate','sampleSeconds','warmupSeconds','fixedDeltaTime','particleDensity','antiAliasing','textureMipmapLimit','cosmeticSkin','seed','silent','isolatedSave')){
    if($a.$key -ne $b.$key){throw "Incomparable condition $key. Baseline=$($a.$key), candidate=$($b.$key)"}
}
if($a.rows.Count -ne 20 -or $b.rows.Count -ne 20){throw 'Both runs must contain all 20 scenarios.'}
$rows=foreach($old in $a.rows){
    $new=@($b.rows|Where-Object {$_.map -eq $old.map -and $_.phase -eq $old.phase})
    if($new.Count -ne 1){throw 'Missing or duplicated scenario.'};$new=$new[0]
    [pscustomobject]@{Map=$old.map;Phase=$old.phase;Baseline=$a.revision;Candidate=$b.revision;BaselineFps=$old.fpsMean;CandidateFps=$new.fpsMean;BaselineOnePercentLow=$old.fpsOnePercentLow;CandidateOnePercentLow=$new.fpsOnePercentLow;BaselineFrameMeanMs=$old.frameMeanMs;CandidateFrameMeanMs=$new.frameMeanMs;BaselineP95Ms=$old.frameP95Ms;CandidateP95Ms=$new.frameP95Ms;P95ChangePercent=100*($new.frameP95Ms/$old.frameP95Ms-1);BaselineCpuMs=$old.cpuMeanMs;CandidateCpuMs=$new.cpuMeanMs;BaselineGpuMs=$old.gpuMeanMs;CandidateGpuMs=$new.gpuMeanMs;BaselineRamBytes=$old.processRamPeakBytes;CandidateRamBytes=$new.processRamPeakBytes;BaselineGraphicsEstimateBytes=$old.graphicsDriverEstimatePeakBytes;CandidateGraphicsEstimateBytes=$new.graphicsDriverEstimatePeakBytes}
}
if(Test-Path -LiteralPath $OutputCsv){throw 'Choose a new OutputCsv to preserve earlier comparisons.'}
$rows|Export-Csv -LiteralPath $OutputCsv -NoTypeInformation -Encoding utf8
[pscustomobject]@{Scenarios=$rows.Count;Output=$OutputCsv;Environment=$a.environment;UnavailableTimingValue=-1}
