param([Parameter(Mandatory=$true)][string]$LegacyPlayer,[string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8164)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
if(!$PlayerPath){$PlayerPath=Join-Path $taskRoot 'Builds/Rooms/BackroomsPvP.exe'}
$PlayerPath=(Resolve-Path -LiteralPath $PlayerPath).Path;$LegacyPlayer=(Resolve-Path -LiteralPath $LegacyPlayer).Path
if($PlayerPath -eq $LegacyPlayer){throw 'Use two distinct checked room versions.'}
$taskCurrent=Get-Content -LiteralPath ([IO.Path]::ChangeExtension($PlayerPath,'.build.json')) -Raw|ConvertFrom-Json
$taskLegacy=Get-Content -LiteralPath ([IO.Path]::ChangeExtension($LegacyPlayer,'.build.json')) -Raw|ConvertFrom-Json
if($taskCurrent.protocol -eq $taskLegacy.protocol){throw 'Expected distinct room protocol markers.'}
foreach($taskVersion in @(@{Path=$PlayerPath;Receipt=$taskCurrent},@{Path=$LegacyPlayer;Receipt=$taskLegacy})){
    foreach($taskName in @('Assembly-CSharp.dll','BackroomsPvP.Rules.dll')){
        $taskManaged=Join-Path (Split-Path -Parent $taskVersion.Path) ('BackroomsPvP_Data/Managed/'+$taskName)
        $taskDigest=(Get-FileHash -LiteralPath $taskManaged -Algorithm SHA256).Hash
        if(@($taskVersion.Receipt.assemblies) -notcontains ($taskName+'|'+$taskDigest)){throw ('Unchecked library: '+$taskManaged)}
    }
}
$taskFolder=Join-Path $taskRoot ('TestResults/RoomVersion/'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskFolder -Force|Out-Null
$taskProcesses=@()
function Read-Log([string]$Path){if(Test-Path -LiteralPath $Path){return [string](Get-Content -LiteralPath $Path -Raw)};return ''}
function Start-Peer([string]$Path,[string]$Name,[bool]$HostPeer){
    $taskLog=Join-Path $taskFolder ($Name+'.log')
    $taskArguments=@('-batchmode','-screen-fullscreen','0','-screen-width','640','-screen-height','400','-lanPort',[string]$Port,'-logFile',('"'+$taskLog+'"'))
    if($HostPeer){$taskArguments+=@('-lanHost','-pvpLobby')}else{$taskArguments+=@('-lanJoin','127.0.0.1')}
    $taskPeer=Start-Process -FilePath $Path -ArgumentList $taskArguments -WindowStyle Hidden -PassThru -WorkingDirectory (Split-Path -Parent $Path)
    return @{Process=$taskPeer;Log=$taskLog}
}
function Wait-Condition([scriptblock]$Check){
    $taskDeadline=[DateTime]::UtcNow.AddSeconds(30)
    do{
        foreach($taskEntry in $script:taskProcesses){
            $taskEntry.Process.Refresh();if($taskEntry.Process.HasExited){throw ('Unexpected exit '+$taskEntry.Log)}
            if((Read-Log $taskEntry.Log) -match '\w+Exception:|\[BPVP[^\]]*\] FAIL'){throw ('Error in '+$taskEntry.Log)}
        }
        if(& $Check){return}
        if([DateTime]::UtcNow -gt $taskDeadline){throw 'Room version observation timed out.'}
        Start-Sleep -Milliseconds 200
    }while($true)
}
try{
    $taskHost=Start-Peer $PlayerPath 'current-host' $true;$taskProcesses+=,$taskHost
    Wait-Condition {(Read-Log $taskHost.Log).Contains('[BPVP] Connected client=0 local=0')}
    $taskOld=Start-Peer $LegacyPlayer 'legacy-client' $false;$taskProcesses+=,$taskOld
    Wait-Condition {(Read-Log $taskOld.Log).Contains('[BPVP] Disconnected client=')}
    if((Read-Log $taskOld.Log).Contains('[BPVP] Connected client=') -or (Read-Log $taskHost.Log) -match '\[BPVP\] Connected client=[1-9]'){
        throw 'Legacy client was admitted.'
    }
    $taskNew=Start-Peer $PlayerPath 'current-client' $false;$taskProcesses+=,$taskNew
    Wait-Condition {(Read-Log $taskNew.Log) -match '\[BPVP\] Connected client=([1-9]\d*) local=\1' -and
        (Read-Log $taskHost.Log) -match '\[BPVP\] Connected client=[1-9]\d* local=0'}
    $taskRows=@('PASS legacy rejected: '+$taskLegacy.protocol,'PASS current admitted: '+$taskCurrent.protocol,
        'Observation only; fixture-owned processes deliberately terminated after checks. Not a full-round or exit-0 test.')
    $taskRows|Set-Content -LiteralPath (Join-Path $taskFolder 'results.txt') -Encoding UTF8;$taskRows|Write-Output
    Write-Output ('Evidence folder: '+$taskFolder)
}
finally{
    foreach($taskEntry in $taskProcesses){
        if(!$taskEntry.Process.HasExited){$taskEntry.Process.Kill();$taskEntry.Process.WaitForExit(5000)|Out-Null}
        $taskEntry.Process.Dispose()
    }
}
