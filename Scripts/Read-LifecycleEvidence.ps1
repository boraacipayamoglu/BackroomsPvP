param(
    [Parameter(Mandatory=$true)][string]$EvidenceFolder,
    [ValidateSet('Unrecorded','Passed','Failed')][string]$RunnerOutcome='Unrecorded',
    [string]$RunnerFailure,
    [string]$OutputPath
)
$ErrorActionPreference='Stop'
$taskFolder=(Resolve-Path -LiteralPath $EvidenceFolder).Path
if(!(Test-Path -LiteralPath $taskFolder -PathType Container)){throw 'EvidenceFolder must be a directory.'}
function Read-EvidenceText([string]$Path) {
    if(Test-Path -LiteralPath $Path -PathType Leaf){return [IO.File]::ReadAllText($Path)}
    return ''
}
$taskRaw=[string](Read-EvidenceText (Join-Path $taskFolder 'command.txt'))
$taskStep=$null;$taskCommand=$null
if($taskRaw.Trim() -match '^(\d+)\|([a-z0-9-]+)$'){
    $taskParsedStep=0
    if([int]::TryParse($Matches[1],[ref]$taskParsedStep)){$taskStep=$taskParsedStep;$taskCommand=$Matches[2]}
}
$taskPresent=@();$taskMissing=@();$taskPeers=@();$taskFailureLines=@()
foreach($taskSlot in 0..3){
    if($null -ne $taskStep){
        if(Test-Path -LiteralPath (Join-Path $taskFolder "$taskStep-$taskSlot.ok")){$taskPresent+=,$taskSlot}
        else{$taskMissing+=,$taskSlot}
    }
    $taskLog=Join-Path $taskFolder "peer-$taskSlot.log"
    $taskExists=Test-Path -LiteralPath $taskLog -PathType Leaf
    $taskEvents=@();$taskSessionEvents=@();$taskLastConnection=$null;$taskPeerFailures=@();$taskPass=$false
    if($taskExists){
        $taskLineNumber=0
        foreach($taskLine in [IO.File]::ReadAllLines($taskLog)){
            $taskLineNumber++
            if($taskLine.StartsWith('[BPVP-SESSION] ')){
                $taskSession=[ordered]@{line=$taskLineNumber;raw=$taskLine;parsed=$false}
                if($taskLine -match '^\[BPVP-SESSION\] seq=(\d+) attempt=(\d+) time=(\d+\.\d+) event=([a-z-]+) id=(\d+) detail=(\S+) (.+)$'){
                    $taskFields=$Matches.Clone();$taskState=[ordered]@{}
                    foreach($taskPair in [regex]::Matches($taskFields[7],'(?:^| )([a-zA-Z]+)=([^ ]+)')){
                        $taskState[$taskPair.Groups[1].Value]=$taskPair.Groups[2].Value
                    }
                    $taskSession.parsed=$true;$taskSession.sequence=$taskFields[1];$taskSession.attempt=$taskFields[2]
                    $taskSession.elapsedSeconds=$taskFields[3];$taskSession.event=$taskFields[4];$taskSession.id=$taskFields[5]
                    $taskSession.detail=[Uri]::UnescapeDataString($taskFields[6]);$taskSession.state=[pscustomobject]$taskState
                }
                $taskSessionEvents+=,[pscustomobject]$taskSession
            }
            $taskKind=$null
            if($taskLine -match '^\[BPVP\] Connected client=(\d+) local=(\d+)$'){
                $taskLastConnection=[pscustomobject]@{clientId=$Matches[1];localId=$Matches[2];line=$taskLineNumber}
                $taskKind='Connected'
            } elseif($taskLine -match '^\[BPVP\] Disconnected client=\d+$'){$taskKind='Disconnected'}
            elseif($taskLine -match '^\[BPVP-NET-CONDITIONS\] DRIVER '){$taskKind='DriverConfigured'}
            elseif($taskLine -match '^\[BPVP-CCTV-LIFECYCLE\] FAIL '){
                $taskKind='FixtureFailure';$taskPeerFailures+=,$taskLine
                $taskFailureLines+=,[pscustomobject]@{slot=$taskSlot;line=$taskLineNumber;text=$taskLine}
            } elseif($taskLine -match '^\[BPVP-CCTV-LIFECYCLE\] PASS '){$taskKind='FixturePass';$taskPass=$true}
            if($taskKind){$taskEvents+=,[pscustomobject]@{line=$taskLineNumber;kind=$taskKind;text=$taskLine}}
        }
    }
    $taskPeers+=,[pscustomobject][ordered]@{
        slot=$taskSlot;log="peer-$taskSlot.log";exists=$taskExists
        sha256=$(if($taskExists){(Get-FileHash -LiteralPath $taskLog -Algorithm SHA256).Hash}else{$null})
        lastConnection=$taskLastConnection;fixturePassObserved=$taskPass;failures=$taskPeerFailures;events=$taskEvents;sessionEvents=$taskSessionEvents
        networkSummary=[string](Read-EvidenceText (Join-Path $taskFolder "network-sim-$taskSlot.txt"))
    }
}
$taskResults=[string](Read-EvidenceText (Join-Path $taskFolder 'results.txt'))
$taskObservation=if($RunnerOutcome -eq 'Failed' -or $taskFailureLines.Count -gt 0){'FailureObserved'}
    elseif($RunnerOutcome -eq 'Passed' -or $taskResults -match '(?m)^PASS commands=\d+ cases='){'RunnerPassRecorded'}
    else{'Incomplete'}
$taskReport=[pscustomobject][ordered]@{
    schema=1;observedUtc=[DateTime]::UtcNow.ToString('o');folder=$taskFolder
    observation=$taskObservation
    runner=[pscustomobject]@{outcome=$RunnerOutcome;failure=$RunnerFailure;results=$taskResults}
    command=[pscustomobject]@{step=$taskStep;name=$taskCommand;raw=$taskRaw}
    acknowledgements=[pscustomobject]@{presentSlots=$taskPresent;missingSlots=$taskMissing}
    failureLines=$taskFailureLines;peers=$taskPeers
    limits='Evidence snapshot only. Client IDs may change after rejoin; slots identify fixture processes. Last connection is historical, not proof of current admission. Events after failure may be cleanup. Missing acknowledgement is not a diagnosis. No root cause or fix inferred; no connection retry, timeout, process or transport changes.'
}
if($OutputPath){
    $taskJson=$taskReport | ConvertTo-Json -Depth 10
    [IO.File]::WriteAllText($OutputPath,$taskJson,[Text.UTF8Encoding]::new($false))
}
$taskReport
