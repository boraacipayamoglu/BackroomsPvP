param([Parameter(Mandatory=$true)][string]$LegacyPlayer,[string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8164,[switch]$Arena)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
if(!$PlayerPath){$PlayerPath=Join-Path $taskRoot $(if($Arena){'Builds/Windows/BackroomsPvP.exe'}else{'Builds/Rooms/BackroomsPvP.exe'})}
$PlayerPath=(Resolve-Path -LiteralPath $PlayerPath).Path;$LegacyPlayer=(Resolve-Path -LiteralPath $LegacyPlayer).Path
if($PlayerPath -eq $LegacyPlayer){throw 'Use two distinct checked room versions.'}
function Receipt-Path([string]$Player){
    if(!$Arena){return [IO.Path]::ChangeExtension($Player,'.build.json')}
    return Join-Path (Split-Path -Parent (Split-Path -Parent $Player)) 'Rooms/BackroomsPvP.build.json'
}
$taskCurrent=Get-Content -LiteralPath (Receipt-Path $PlayerPath) -Raw|ConvertFrom-Json
$taskLegacy=Get-Content -LiteralPath (Receipt-Path $LegacyPlayer) -Raw|ConvertFrom-Json
foreach($taskVersion in @(@{Path=$PlayerPath;Receipt=$taskCurrent},@{Path=$LegacyPlayer;Receipt=$taskLegacy})){
    foreach($taskName in @('Assembly-CSharp.dll','BackroomsPvP.Rules.dll')){
        $taskManaged=Join-Path (Split-Path -Parent $taskVersion.Path) ('BackroomsPvP_Data/Managed/'+$taskName)
        $taskDigest=(Get-FileHash -LiteralPath $taskManaged -Algorithm SHA256).Hash
        if(@($taskVersion.Receipt.assemblies) -notcontains ($taskName+'|'+$taskDigest)){throw ('Unchecked library: '+$taskManaged)}
    }
}
function Arena-Marker([string]$Player){
    $taskDll=Join-Path (Split-Path -Parent $Player) 'BackroomsPvP_Data/Managed/Assembly-CSharp.dll'
    $taskBytes=[IO.File]::ReadAllBytes($taskDll)
    # Managed strings can start on either byte alignment. Hashes above bind this to the checked room build's identical DLL.
    $taskText=[Text.Encoding]::Unicode.GetString($taskBytes)+[Text.Encoding]::Unicode.GetString($taskBytes,1,$taskBytes.Length-1)
    $taskMarkers=@([regex]::Matches($taskText,'BackroomsPvP-LAN-LIGHT-v\d+') | ForEach-Object Value | Sort-Object -Unique)
    if($taskMarkers.Count -ne 1){throw 'Expected one compiled arena capability marker.'}
    return $taskMarkers[0]
}
$taskCurrentProtocol=if($Arena){Arena-Marker $PlayerPath}else{$taskCurrent.protocol}
$taskLegacyProtocol=if($Arena){Arena-Marker $LegacyPlayer}else{$taskLegacy.protocol}
if($taskCurrentProtocol -eq $taskLegacyProtocol){throw 'Expected distinct capability markers.'}
$taskKind=if($Arena){'ArenaVersion'}else{'RoomVersion'}
$taskFolder=Join-Path $taskRoot ('TestResults/'+$taskKind+'/'+[Guid]::NewGuid().ToString('N'))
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
    Wait-Condition {([string](Read-Log $taskHost.Log)).Contains('[BPVP] Connected client=0 local=0')}
    $taskOld=Start-Peer $LegacyPlayer 'legacy-client' $false;$taskProcesses+=,$taskOld
    Wait-Condition {([string](Read-Log $taskOld.Log)).Contains('[BPVP] Disconnected client=')}
    if(([string](Read-Log $taskOld.Log)).Contains('[BPVP] Connected client=') -or (Read-Log $taskHost.Log) -match '\[BPVP\] Connected client=[1-9]'){
        throw 'Legacy client was admitted.'
    }
    $taskNew=Start-Peer $PlayerPath 'current-client' $false;$taskProcesses+=,$taskNew
    Wait-Condition {(Read-Log $taskNew.Log) -match '\[BPVP\] Connected client=([1-9]\d*) local=\1' -and
        (Read-Log $taskHost.Log) -match '\[BPVP\] Connected client=[1-9]\d* local=0'}
    $taskRows=@(('PASS legacy rejected: '+$taskLegacyProtocol),('PASS current admitted: '+$taskCurrentProtocol),
        'Observation only; fixture-owned processes deliberately terminated after checks. Not a full-round or exit-0 test.')
    if($Arena){$taskRows+='Arena DLLs match both hashes in the corresponding checked room receipts; capability markers are read from the compiled arena branch.'}
    $taskRows|Set-Content -LiteralPath (Join-Path $taskFolder 'results.txt') -Encoding UTF8;$taskRows|Write-Output
    Write-Output ('Evidence folder: '+$taskFolder)
}
finally{
    foreach($taskEntry in $taskProcesses){
        if(!$taskEntry.Process.HasExited){$taskEntry.Process.Kill();$taskEntry.Process.WaitForExit(5000)|Out-Null}
        $taskEntry.Process.Dispose()
    }
}
