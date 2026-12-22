param([Parameter(Mandatory=$true)][string]$EvidenceRoot,[switch]$BaseScene,[string]$Player="P:/git/DtNP/.scratch-performance/Builds/Probe/Game.exe")
$root=$EvidenceRoot
$exe=$Player
$port=17880
$sceneFlag=if($BaseScene){"-mirror-base"}else{""}
foreach($pair in @(@('santa','santa'),@('santa','dwarf'),@('dwarf','santa'),@('dwarf','dwarf'))){
 $folder=Join-Path $root ($pair[0]+'-'+$pair[1]);New-Item -ItemType Directory -Force $folder|Out-Null
 $hostArgs="-batchmode -nographics -dtnp-host -dtnp-port $port -dtnp-faction $($pair[0]) -mirror-check host $folder $sceneFlag -logFile $folder/host.log"
 $clientArgs="-batchmode -nographics -dtnp-join 127.0.0.1 -dtnp-port $port -dtnp-faction $($pair[1]) -mirror-check client $folder -logFile $folder/client.log"
 $hp=Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList $hostArgs -PassThru
 $cp=Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList $clientArgs -PassThru
 $hp.WaitForExit();$cp.WaitForExit()
 Write-Output "$($pair -join '-') host=$($hp.ExitCode) client=$($cp.ExitCode)"
 $port++
}

