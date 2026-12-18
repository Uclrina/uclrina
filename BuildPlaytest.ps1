# Build in a fresh directory, keeping editor state and previous builds intact.
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$Unity="C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Unity.exe",
    [string]$DotnetRoot="C:\Program Files\dotnet"
)
$ErrorActionPreference='Stop'
$root=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if(Test-Path -LiteralPath $root){throw "Use a new output directory: $root"}
$net=Join-Path $DotnetRoot 'dotnet.exe'
$version=Get-ChildItem "$DotnetRoot/shared/Microsoft.NETCore.App" -Directory |
    Where-Object {$_.Name -match '^10\.0\.\d+$' -and (Test-Path "$DotnetRoot/host/fxr/$($_.Name)/hostfxr.dll")} |
    Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1 -ExpandProperty Name
if(!$version -or !(Test-Path $Unity)){throw 'Unity 6 and .NET 10 SDK with matching runtime are required'}
$stage="$root/Unity"
$player="$root/Player"
$server="$player/Server"
New-Item -ItemType Directory $stage,$player | Out-Null
foreach($tree in 'Assets','Packages','ProjectSettings'){
    Copy-Item -LiteralPath "$PSScriptRoot/ShiftInspection/$tree" -Destination $stage -Recurse
}
if(Test-Path "$stage/Assets/ShiftRun.cs"){throw 'Unexpected QA driver'}
$arguments='-batchmode -quit -projectPath "{0}" -buildTarget Win64 -executeMethod BuildShift.Windows -shiftOutput "{1}/LastShift.exe" -logFile "{2}/build.log"' -f $stage,$player,$root
$editor=Start-Process $Unity -WindowStyle Hidden -PassThru -Wait -ArgumentList $arguments
if($editor.ExitCode -ne 0 -or !(Select-String 'SHIFT BUILD Succeeded' "$root/build.log" -Quiet)){throw "See $root/build.log"}
& $net build "$PSScriptRoot/server/LastShift.Server.csproj" -c Release -o "$root/ServerBuild"
if($LASTEXITCODE){throw 'Server build failed'}
New-Item -ItemType Directory "$server/Runtime/host/fxr/$version","$server/Runtime/shared/Microsoft.NETCore.App/$version" | Out-Null
Copy-Item $net,"$DotnetRoot/LICENSE.txt","$DotnetRoot/ThirdPartyNotices.txt" "$server/Runtime"
foreach($part in 'host/fxr','shared/Microsoft.NETCore.App'){
    Copy-Item "$DotnetRoot/$part/$version/*" "$server/Runtime/$part/$version" -Recurse
}
Copy-Item "$root/ServerBuild/LastShift.Server.dll","$root/ServerBuild/LastShift.Server.*json" $server
Copy-Item "$PSScriptRoot/ShiftInspection/ThirdParty/Concentus-LICENSE.txt" $player
Copy-Item "$PSScriptRoot/ShiftInspection/ThirdParty/OFL.txt","$PSScriptRoot/ShiftInspection/Docs/先读我.txt" $player
$docs="$PSScriptRoot/ShiftInspection/Docs"
Copy-Item -LiteralPath "$docs/七层异客.html" -Destination $player
New-Item -ItemType Directory "$player/FieldGuide" | Out-Null
$guideFiles=@("lineup.jpg","Soundtrack.wav","Chime.wav")
$guideFiles+=@("Technician.mp4","Rescue.mp4")
$guideFiles+=@("Hold.wav","Advance.wav","Retreat.wav")
$guideFiles+=@("FoleyChalk.wav","walker-0-before-ui.jpg","guide-0-warning-ui.jpg","walker-0-detour-ui.jpg","walker-0-clear-ui.jpg")
$guideFiles+=@("ShadowLeft.wav","ShadowRight.wav","ShadowTurn.wav","ShadowStairs.wav","ShadowHall.wav","ShadowField.jpg","ShadowDesk.jpg")
$guideFiles+=@("Out.jpg","Back.jpg","Escort.jpg","Recall.wav","Bell.wav")
foreach($stageName in "call","wait","proceed","retreat") {
    $guideFiles+="caller-$stageName.jpg"
    $guideFiles+="lookout-$stageName.jpg"
}
foreach($floor in 1,4,7){$guideFiles+="follow$floor.jpg"}
foreach($i in 0,1,2,3,4,5,6,7,9){$guideFiles+="Boot$i.wav"}
foreach($scene in 0..3) {
    foreach($step in 0..2) {
        $guideFiles+=@("watch$scene-$step-desk.jpg","watch$scene-$step-field.jpg")
    }
}
foreach($i in 1..7) {
    $guideFiles+=@("floor$i.mp4","floor$i.wav","${i}eye.jpg","${i}feed.jpg","${i}portrait.jpg")
}
foreach($name in $guideFiles) {
    Copy-Item -LiteralPath "$docs/FieldGuide/$name" -Destination "$player/FieldGuide"
}
& "$server/Runtime/dotnet.exe" "$server/LastShift.Server.dll" --help
if($LASTEXITCODE){throw 'Bundled server failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($player,"$root/LastShift-Win64.zip")
Get-FileHash "$root/LastShift-Win64.zip"
