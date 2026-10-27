param()
$ErrorActionPreference='Stop'
$taskChecks=0
function Check([bool]$Condition,[string]$Message){
    if(!$Condition){throw $Message};$script:taskChecks++
}
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskFolder=Join-Path $taskRoot ('TestResults/JoinEvidenceChecks/'+[Guid]::NewGuid().ToString('N')+'/fixture with spaces')
New-Item -ItemType Directory -Path $taskFolder -Force | Out-Null
$taskReader=Join-Path $PSScriptRoot 'Read-LifecycleEvidence.ps1'
function Put([string]$Name,[string]$Text){[IO.File]::WriteAllText((Join-Path $taskFolder $Name),$Text)}
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($taskReport.observation -eq 'Incomplete') 'Empty evidence cannot pass.'
Check ($null -eq $taskReport.command.step -and $taskReport.peers.Count -eq 4) 'Missing command/peer domain.'
Check (@($taskReport.peers | Where-Object exists).Count -eq 0) 'Missing logs must stay missing.'
Check ($taskReport.acknowledgements.missingSlots.Count -eq 0) 'Unknown command has no inferred missing barriers.'
Put 'command.txt' ''
Put 'results.txt' ''
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($taskReport.observation -eq 'Incomplete' -and $null -eq $taskReport.command.step) 'Empty logs/command must not throw or imply pass.'
Put 'command.txt' '42|join-all'
Put '42-0.ok' 'ok'
Put '42-2.ok' 'ok'
Put 'peer-0.log' @'
[BPVP] Connected client=0 local=0
[BPVP-NET-CONDITIONS] DRIVER configured delay=100 jitter=20 sendLoss=1 driver=2
[BPVP] Connected client=5 local=0
[BPVP] Connected client=7 local=0
[BPVP] Disconnected client=6
'@
Put 'peer-1.log' "[BPVP] Connected client=18446744073709551614 local=18446744073709551614`n"
Put 'network-sim-0.txt' '[BPVP-NET-CONDITIONS] VERIFIED slot=0 drivers=2'
$taskBefore=@(Get-ChildItem -LiteralPath $taskFolder -File | ForEach-Object {(Get-FileHash -LiteralPath $_.FullName).Hash}) -join '|'
$taskReport=& $taskReader -EvidenceFolder $taskFolder
$taskAfter=@(Get-ChildItem -LiteralPath $taskFolder -File | ForEach-Object {(Get-FileHash -LiteralPath $_.FullName).Hash}) -join '|'
Check ($taskBefore -eq $taskAfter) 'Default inspection must not modify/create evidence files.'
Check ($taskReport.command.step -eq 42 -and $taskReport.command.name -eq 'join-all') 'Command parser.'
Check (($taskReport.acknowledgements.presentSlots -join ',') -eq '0,2') 'Acknowledged process slots.'
Check (($taskReport.acknowledgements.missingSlots -join ',') -eq '1,3') 'Unacknowledged process slots.'
Check ($taskReport.peers[0].events.Count -eq 5 -and $taskReport.peers[0].events[4].line -eq 5) 'Event ordering/source line preservation.'
Check ($taskReport.peers[0].lastConnection.clientId -eq '7' -and $taskReport.peers[0].lastConnection.localId -eq '0') 'Host connection IDs differ from process slots.'
Check ($taskReport.peers[1].lastConnection.localId -ceq '18446744073709551614') '64-bit IDs must remain exact strings.'
Check ($taskReport.peers[0].networkSummary.Contains('drivers=2')) 'Preserve recorded driver data.'
Check ($taskReport.peers[0].sha256 -eq (Get-FileHash -LiteralPath (Join-Path $taskFolder 'peer-0.log')).Hash) 'Raw log hash.'
Check ($taskReport.peers[0].sessionEvents.Count -eq 0) 'Historical logs do not imply a session trace.'
Put 'peer-3.log' @'
[BPVP-SESSION] seq=10 attempt=2 time=12.500 event=snapshot id=18446744073709551615 detail=- listening=True stopping=False server=True connected=True local=0 localPlayer=1 pending=6:PendingConnection peers=0,5,7 players=0:1,5:4,7:6 slots=3 ready=3 runSpawned=True lobby=3 drivers=2
[BPVP-SESSION] seq=11 attempt=2 time=13.100 event=disconnected id=6 detail=reason%20with%20spaces%0Aescaped listening=True pending=-
[BPVP-SESSION] observer-disabled; networking continues unchanged.
'@
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($taskReport.peers[3].sessionEvents.Count -eq 3) 'Trace events are independent of connected callbacks.'
Check ($taskReport.peers[3].sessionEvents[0].state.pending -eq '6:PendingConnection') 'Preserve pending stage as observed.'
Check ($taskReport.peers[3].sessionEvents[0].id -ceq '18446744073709551615') 'Trace IDs stay exact strings.'
Check ($taskReport.peers[3].sessionEvents[0].attempt -eq '2' -and $taskReport.peers[3].sessionEvents[0].sequence -eq '10') 'Keep attempt and local event order.'
Check ($taskReport.peers[3].sessionEvents[1].detail -ceq "reason with spaces`nescaped") 'Decode escaped detail without splitting source events.'
Check (!$taskReport.peers[3].sessionEvents[2].parsed -and $taskReport.peers[3].sessionEvents[2].line -eq 3) 'Retain malformed/disabled trace lines without throwing or inventing fields.'
Put 'peer-2.log' "[BPVP-CCTV-LIFECYCLE] FAIL step=42 slot=2 join-all: command timeout`n[BPVP] Disconnected client=7`n"
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($taskReport.observation -eq 'FailureObserved' -and $taskReport.failureLines.Count -eq 1) 'Failure observed without a results file.'
Check ($taskReport.peers[2].events[1].kind -eq 'Disconnected' -and $taskReport.failureLines[0].line -eq 1) 'Retain cleanup events after failure without assigning cause.'
Put 'results.txt' 'PASS commands=33 cases=repeated-start-end-stop-rehost-join'
$taskReport=& $taskReader -EvidenceFolder $taskFolder -RunnerOutcome Passed
Check ($taskReport.observation -eq 'FailureObserved') 'Explicit failure takes priority over a pass marker.'
Put 'peer-2.log' ''
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($taskReport.observation -eq 'RunnerPassRecorded') 'Preserve recorded runner outcome, not new gameplay acceptance.'
$taskReport=& $taskReader -EvidenceFolder $taskFolder -RunnerOutcome Failed -RunnerFailure 'Coordinator timeout while waiting for a peer'
Check ($taskReport.observation -eq 'FailureObserved' -and $taskReport.runner.failure.Contains('Coordinator timeout')) 'Runner-only failures must be recorded.'
Put 'command.txt' 'not a valid command'
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($null -eq $taskReport.command.step -and $taskReport.command.raw -eq 'not a valid command') 'Malformed command remains raw, with no invented step.'
Put 'command.txt' '999999999999999999999999999999|join-all'
$taskReport=& $taskReader -EvidenceFolder $taskFolder
Check ($null -eq $taskReport.command.step) 'Out-of-range command index must not break collection.'
Put 'command.txt' '0|ready'
Put '0-3.ok' 'ok'
$taskPath=Join-Path $taskFolder 'snapshot.json'
$taskReport=& $taskReader -EvidenceFolder $taskFolder -OutputPath $taskPath
$taskRoundtrip=Get-Content -LiteralPath $taskPath -Raw | ConvertFrom-Json
Check ($taskRoundtrip.schema -eq 1 -and $taskRoundtrip.command.step -eq 0) 'JSON roundtrip and valid zero step.'
Check ($taskRoundtrip.peers.Count -eq 4 -and $taskRoundtrip.peers[1].lastConnection.localId -ceq '18446744073709551614') 'JSON array and exact identity roundtrip.'
Check (($taskRoundtrip.acknowledgements.presentSlots -join ',') -eq '3') 'Single-element arrays remain arrays.'
Check ($taskRoundtrip.limits.Contains('No root cause or fix inferred')) 'Keep evidence limits explicit.'
$taskRejected=$false
try { & $taskReader -EvidenceFolder (Join-Path $taskFolder 'missing') | Out-Null }
catch {$taskRejected=$true}
Check $taskRejected 'Missing evidence directory must fail clearly.'

# Exercise the real runner's catch/finally with mock processes only. No executable is launched.
$taskFakePlayer=Join-Path $taskFolder 'fixture.exe'
[IO.File]::WriteAllText($taskFakePlayer,'Never executed: Start-Process is mocked below.')
foreach($taskBlockCollector in @($false,$true)){
    $taskState=[pscustomobject]@{processes=@();folder=$null;failure=$null;warnings=@();blocked=$taskBlockCollector;traceFlags=@()}
    & {
        param($State,$Player,$Runner)
        function Start-Sleep {param([int]$Seconds,[int]$Milliseconds)}
        function Start-Process {
            param($FilePath,$ArgumentList,$WorkingDirectory,[switch]$PassThru,$WindowStyle)
            $taskLogIndex=[Array]::IndexOf($ArgumentList,'-logFile')
            $taskLogPath=$ArgumentList[$taskLogIndex+1].Trim('"')
            $State.folder=Split-Path -Parent $taskLogPath
            $State.traceFlags+=,($ArgumentList -contains '-lanTrace')
            [IO.File]::WriteAllText($taskLogPath,'')
            if($State.blocked -and $State.processes.Count -eq 0){
                New-Item -ItemType Directory -Path (Join-Path $State.folder 'join-evidence.json') | Out-Null
            }
            $taskMock=[pscustomobject]@{HasExited=($State.processes.Count -eq 0);killed=$false;disposed=$false}
            $taskMock | Add-Member ScriptMethod Refresh {}
            $taskMock | Add-Member ScriptMethod Kill {$this.killed=$true;$this.HasExited=$true}
            $taskMock | Add-Member ScriptMethod WaitForExit {param([int]$Timeout) return $true}
            $taskMock | Add-Member ScriptMethod Dispose {$this.disposed=$true}
            $State.processes+=,$taskMock
            return $taskMock
        }
        try {
            & $Runner -PlayerPath $Player -RehostCycles 1 -SessionTrace:$State.blocked 3>&1 | ForEach-Object {
                if($_ -is [System.Management.Automation.WarningRecord]){$State.warnings+=,$_.ToString()}
            }
        }
        catch {$State.failure=$_.Exception.Message}
    } $taskState $taskFakePlayer (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1')
    Check ($taskState.failure -like 'Lifecycle slot 0 exited before completion.*') 'Collector must preserve the original runner failure.'
    Check ($taskState.processes.Count -eq 4 -and @($taskState.processes | Where-Object disposed).Count -eq 4) 'Original fixture-owned cleanup must dispose all mock processes.'
    Check (@($taskState.processes | Where-Object killed).Count -eq 3) 'Cleanup must stop only remaining mock processes.'
    Check (@($taskState.traceFlags | Where-Object {$_ -eq $taskState.blocked}).Count -eq 4) 'Trace argument is opt-in for all four peers.'
    if($taskBlockCollector){
        Check (($taskState.warnings -join '|') -like '*Could not write the diagnostic snapshot*') 'Collector failure must warn without replacing the original failure.'
    } else {
        $taskCaptured=Get-Content -LiteralPath (Join-Path $taskState.folder 'join-evidence.json') -Raw | ConvertFrom-Json
        Check ($taskCaptured.runner.outcome -eq 'Failed' -and $taskCaptured.observation -eq 'FailureObserved') 'Real runner finally must save its failure outcome.'
        Check ($taskCaptured.runner.failure -eq $taskState.failure) 'Save the original coordinator failure verbatim.'
    }
}
Write-Output "PASS lifecycle evidence checks=$taskChecks; parser fixtures only, no Unity/microphone/process/network action"
Write-Output "Evidence folder: $taskFolder"
