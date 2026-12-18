# The isolated QA player and packaged Server directory must be side by side.
param(
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [ValidateRange(1024,65535)][int]$Port=25244,
    [ValidateRange(0,7200)][int]$Seconds=0
)
$ErrorActionPreference="Stop"
$exe=(Resolve-Path -LiteralPath $Player).Path
$dir=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if(Test-Path -LiteralPath $dir){throw "Choose a fresh evidence directory."}
$root=Split-Path $exe
if(!(Test-Path "$root/Server/LastShift.Server.dll") -or !(Test-Path "$root/Server/Runtime/dotnet.exe")){throw "Missing bundled server."}
New-Item -ItemType Directory -Path $dir|Out-Null
foreach($seat in "owner","guest"){
    $options='-batchmode -force-d3d11 -wayfinding -profileShift -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -soakSeconds {0} -operator {1} -tcp {2} -evidence "{3}" -logFile "{3}/{1}.log"' -f $Seconds,$seat,$Port,$dir
    $process=Start-Process $exe -WindowStyle Hidden -ArgumentList $options -PassThru
    $process.Id|Set-Content "$dir/$seat.pid"
    "$seat $($process.Id)"
}
