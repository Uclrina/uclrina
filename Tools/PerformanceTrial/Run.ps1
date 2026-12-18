param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [ValidateSet("Bench","LampTrial","PulseTrial","FoleyTrial","ServiceTrial","BayTrial","CaptureTrial","CameraTrial","ShadowTrial","ResponseTrial","VoiceTrial","MotionTrial","EntryTrial","GripTrial","BeamTrial","PacingTrial","BootTrial","GrainTrial","MonitorTrial","BraceTrial")][string]$Trial="Bench",
    [string]$Unity="C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Unity.exe",
    [switch]$RoofFirst
)
$ErrorActionPreference="Stop"
if($RoofFirst -and $Trial -ne "PacingTrial"){throw "RoofFirst applies only to PacingTrial"}
$root=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if(Test-Path -LiteralPath $root){throw "Choose a new trial directory"}
if(!(Test-Path -LiteralPath $Unity)){throw "Unity 6 editor not found"}
$stage="$root/Unity"
$exe="$root/Player/LastShift.exe"
New-Item -ItemType Directory -Path $stage,"$root/Frames","$root/Player" | Out-Null
foreach($tree in "Assets","Packages","ProjectSettings"){
    Copy-Item -LiteralPath "$PSScriptRoot/../../ShiftInspection/$tree" -Destination $stage -Recurse
}
Copy-Item -LiteralPath "$PSScriptRoot/$Trial.cs" -Destination "$stage/Assets"
$options='-batchmode -quit -projectPath "{0}" -buildTarget Win64 -executeMethod BuildShift.Windows -shiftOutput "{1}" -logFile "{2}/build.log"' -f $stage,$exe,$root
$build=Start-Process $Unity -WindowStyle Hidden -Wait -PassThru -ArgumentList $options
if($build.ExitCode -ne 0 -or !(Select-String -Quiet 'SHIFT BUILD Succeeded' "$root/build.log")){throw "See $root/build.log"}
$server=$null
try {
    $playOptions='-batchmode -force-d3d11 -logFile "{0}/run.log"' -f $root
    if($RoofFirst){$playOptions+=" -roofFirst"}
    if($Trial -eq "VoiceTrial"){
        & dotnet build "$PSScriptRoot/../../server/LastShift.Server.csproj" -c Release -o "$root/Server"
        if($LASTEXITCODE){throw 'Server build failed'}
        $server=Start-Process (Get-Command dotnet.exe).Source -WindowStyle Hidden -PassThru -ArgumentList ('"{0}/Server/LastShift.Server.dll" --port 0 --seed 317493' -f $root) -RedirectStandardOutput "$root/server.log" -RedirectStandardError "$root/server.err"
        $port=0
        for($i=0;$i -lt 80 -and !$server.HasExited;$i++){
            Start-Sleep -Milliseconds 100
            if((Get-Content "$root/server.log" -Raw) -match 'LISTENING 127\.0\.0\.1:(\d+)'){
                $port=[int]$Matches[1]
                break
            }
        }
        if(!$port){throw 'No loopback listener'}
        $playOptions+=" -tcp $port"
    }
    $player=Start-Process $exe -WindowStyle Hidden -PassThru -ArgumentList $playOptions
    if(!$player.WaitForExit(300000)){
        if(!$player.HasExited){$player.Kill()}
        throw "Trial timeout"
    }
} finally {
    if($server -and !$server.HasExited){$server.Kill();$server.WaitForExit()}
}
$log=Get-Content -Raw -Encoding UTF8 -LiteralPath "$root/run.log"
if($player.ExitCode -ne 0 -or $log -match 'Exception:|Shader error|Non-Legacy|MOTION MISMATCH|no audio'){throw "See $root/run.log"}
if($Trial -eq "ShadowTrial"){
    if($log -notmatch 'ACOUSTICS PASS' -or [regex]::Matches($log,'HEAR .* f=').Count -ne 30){throw "Incomplete patrol test"}
    if((Get-ChildItem "$root/Frames" -Filter '*.pcm').Count -ne 10){throw "Missing patrol audio"}
    & py -3.13 "$PSScriptRoot/check_shadow.py" $root
    if($LASTEXITCODE){throw "Shadow audio verification failed"}
} elseif($Trial -eq "CameraTrial"){
    if($log -notmatch 'CAMERAS PASS' -or [regex]::Matches($log,'TALLY [0-9] .* self=0').Count -ne 10){throw "Incomplete camera proof"}
    if((Get-ChildItem "$root/Frames" -Filter '*.jpg').Count -ne 44){throw "Missing CCTV proof frames"}
} elseif($Trial -eq "LampTrial"){
    if($log -notmatch 'LAMP TRIAL PASS' -or (Get-ChildItem "$root/Frames" -Filter '*.png').Count -ne 6){throw "Incomplete lamp test"}
} elseif($Trial -eq "PulseTrial"){
    & py -3.13 "$PSScriptRoot/check_pulse.py" "$root/run.log"
    if($LASTEXITCODE){throw "Heartbeat or call verification failed"}
} elseif($Trial -eq "FoleyTrial"){
    & py -3.13 "$PSScriptRoot/check_foley.py" "$root/run.log"
    if($LASTEXITCODE){throw "Equipment sound verification failed"}
} elseif($Trial -eq "ServiceTrial"){
    if($log -notmatch "SERVICE PASS" -or (Get-ChildItem -LiteralPath "$root/Frames" -Filter "work-*.jpg").Count -ne 291){throw "Incomplete technician animation"}
} elseif($Trial -eq "BayTrial"){
    if($log -notmatch "BAYS PASS" -or (Get-ChildItem -LiteralPath "$root/Frames" -Filter "bay-*.jpg").Count -ne 17){throw "Incomplete bay captures"}
} elseif($Trial -eq "MonitorTrial"){
    if($log -notmatch "MONITOR DONE total=544 narrow=[1-9][0-9]* different=0" -or [regex]::Matches($log,"PAIR seed=").Count -ne 544){throw "Incomplete or changed camera captures"}
} elseif($Trial -eq "VoiceTrial"){
    & py -3.13 "$PSScriptRoot/check_voice.py" "$root/run.log"
    if($LASTEXITCODE){throw "Voice output verification failed"}
} elseif($Trial -eq "BraceTrial"){
    if($log -notmatch "BRACE PASS" -or (Get-ChildItem -LiteralPath "$root/Frames" -Filter "brace-*.jpg").Count -ne 70){throw "Incomplete brace capture"}
} elseif($Trial -eq "BootTrial"){
    if($log -notmatch "BOOTS DONE" -or $log -notmatch "RECORD started=True rate=48000 mode=Stereo" -or $log -notmatch "BOOTS 8 n=0 "){throw "Incomplete footstep recording"}
    & py -3.13 "$PSScriptRoot/check_boots.py" "$root/run.log"
    if($LASTEXITCODE){throw "Footstep check failed"}
} elseif($Trial -eq "GrainTrial"){
    if($log -notmatch "GRAIN DONE" -or [regex]::Matches($log,"RESIDUAL ").Count -ne 14 -or (Get-Content "$root/run.csv").Count -ne 4480){throw "Incomplete material measurements"}
} elseif($Trial -eq "BeamTrial"){
    if($log -notmatch "BEAM COMPLETE maps=0 renders=17" -or $log -notmatch "PARTNER field=1 monitor=1"){throw "Incomplete beam trial"}
    & py -3.13 "$PSScriptRoot/check_light.py" $root
    if($LASTEXITCODE){throw "Beam pixel verification failed"}
} elseif($Trial -eq "ResponseTrial"){
    if($log -notmatch 'REACTION PASS' -or [regex]::Matches($log,'REACTION [56] delta').Count -ne 2){throw "Incomplete camera response trial"}
    foreach($floor in 5,6){
        $images=Get-ChildItem -LiteralPath "$root/Frames" -Filter ("${floor}_*.jpg")
        if($images.Count -ne 240 -or ($images | Where-Object Length -lt 20000)){throw "Missing or blank response frames"}
    }
} elseif($Trial -eq "PacingTrial"){
    if($log -notmatch 'PACING eye=1365 monitor=1365 samples=2100' -or $log -notmatch "PACING DONE" -or (Get-Content "$root/run.csv").Count -ne 2100){throw "Incomplete pacing trial"}
    $order=if($RoofFirst){"7-1"}else{"1-7"}
    if(!$log.Contains("PACING order=$order")){throw "Incorrect pacing trial order"}
} elseif($Trial -eq "GripTrial"){
    if($log -notmatch "GRIP COMPLETE" -or $log -match "GRIP FAILED"){throw "Check grip measurements in $root/run.log"}
    foreach($pitch in 0,22,65){
        if((Get-Item "$root/Player/eye$pitch.jpg").Length -lt 30000){throw "Missing first-person capture at $pitch degrees"}
    }
} elseif($Trial -eq "EntryTrial"){
    if($log -notmatch "ENTRY DONE" -or $log -notmatch "ENTRY wait=150 " -or (Get-Item "$root/Player/entry150.jpg").Length -lt 30000){throw "Incomplete entry trial"}
} elseif($Trial -eq "MotionTrial"){
    if($log -notmatch "MOTION COMPLETE" -or [regex]::Matches($log,"COST [012] ").Count -ne 33){throw "Incomplete pose test"}
    if($log -notmatch "PATROL rigs=8 transforms=(\d+) skins=24 shapes=(\d+)"){throw "Unexpected field model"}
    $expected=11*31*4*(8*[int]$Matches[1]+[int]$Matches[2])
    if((Get-Item "$root/Frames/poses.bin").Length -ne $expected){throw "Incomplete pose recording"}
} elseif($Trial -eq "Bench"){
    if($log -notmatch "BENCH DONE" -or [regex]::Matches($log,"RELEASED \d+ time=").Count -ne 24){throw "Incomplete memory trial"}
} else {
    if($log -match "POSE MISMATCH" -or [regex]::Matches($log,'PLANTED [56] drift=').Count -ne 2){throw "Planted pose verification failed"}
    if($log -notmatch "REEL DONE" -or [regex]::Matches($log,'CHECK \d moving=(\d+)/\1 soundFrame=\d+').Count -ne 7){throw "Animation or sound missing"}
    $images=Get-ChildItem -LiteralPath "$root/Frames" -Filter "*_*.jpg"
    if($images.Count -ne 696 -or ($images | Where-Object Length -lt 20000)){throw "Missing or blank frames"}
    if([regex]::Matches($log,'SOUND \d peak=0\.[1-9]\d* rate=24000').Count -ne 7){throw "Unexpected audio"}
}
"Passed $Trial in $root"
