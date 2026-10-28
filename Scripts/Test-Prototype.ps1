param(
    [ValidateSet('Symbols','Run','Exit','Code','Interaction','Rooms','Flashlight','Movement','Voice','All')][string]$Suite = 'Flashlight',
    [string]$PlayerPath,
    [switch]$NetworkConditions,
    [ValidateRange(1024,65532)][int]$BasePort = 7790
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$PlayerPath) {
    $PlayerPath = Join-Path $projectRoot $(if ($Suite -in @('Symbols','Run','Exit','Code','Interaction','Rooms')) { 'Builds\Rooms\BackroomsPvP.exe' } else { 'Builds\Windows\BackroomsPvP.exe' })
}
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
$resultFolder = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
$results = @()
$suites = if ($Suite -eq 'Symbols') {
    @(@{Name='Symbols';Flag='-symbolSmoke';Offset=0;Delay=2;Marker='[BPVP-SYMBOL-SMOKE] PASS'})
} elseif ($Suite -eq 'Run') {
    @(@{Name='Run';Flag='-runSmoke';Offset=0;Delay=2;Marker='[BPVP-RUN-SMOKE] PASS'})
} elseif ($Suite -eq 'Exit') {
    @(@{Name='Exit';Flag='-exitSmoke';Offset=0;Delay=2;Marker='[BPVP-EXIT-SMOKE] PASS'})
} elseif ($Suite -eq 'Code') {
    @(@{Name='Code';Flag='-codeSmoke';Offset=0;Delay=2;Marker='[BPVP-CODE-SMOKE] PASS'})
} elseif ($Suite -eq 'Interaction') {
    @(@{Name='Interaction';Flag='-interactionSmoke';Offset=0;Delay=6;Marker='[BPVP-INTERACTION-SMOKE] PASS'})
} elseif ($Suite -eq 'Rooms') {
    @(@{Name='Rooms';Flag='-roomSmoke';Offset=0;Delay=2;Marker='[BPVP-ROOM-SMOKE] PASS'})
} else { @(
    @{Name='Flashlight';Flag='-flashlightSmoke';Offset=0;Delay=6;Marker='[BPVP-LIGHT-SMOKE] PASS'},
    @{Name='Movement';Flag='-lanSmoke';Offset=1;Delay=2;Marker='[BPVP-SMOKE] PASS'},
    @{Name='Voice';Flag='-voiceSmoke';Offset=2;Delay=2;Marker='[BPVP-VOICE-SMOKE] PASS'}) }
foreach ($test in $suites) {
    if ($Suite -ne 'All' -and $Suite -ne $test.Name) { continue }
    $port = [string]($BasePort + $test.Offset)
    $logName = $(if ($NetworkConditions) { 'Network-' } else { '' }) + $test.Name
    $hostLog = Join-Path $resultFolder ($logName + '-host.log')
    $clientLog = Join-Path $resultFolder ($logName + '-client.log')
    $hostArgs = @('-batchmode','-screen-fullscreen','0','-lanHost',$test.Flag,'-lanPort',$port,
        '-logFile',('"' + $hostLog + '"'))
    if ($test.Name -eq 'Flashlight') {
        $hostArgs += @('-flashlightRenderOutput',('"' + (Join-Path $resultFolder 'renders') + '"'))
    }
    if ($test.Name -eq 'Run') { $hostArgs += @('-puzzleId','0') }
    if ($test.Name -eq 'Rooms') {
        $hostArgs += @('-roomsRenderOutput',('"' + (Join-Path $resultFolder 'rooms-renders') + '"'))
    }
    if ($test.Name -eq 'Interaction') {
        $hostArgs += @('-interactionRenderOutput',('"' + (Join-Path $resultFolder 'interaction-renders') + '"'))
    }
    $clientArgs = @('-batchmode','-screen-fullscreen','0','-lanJoin','127.0.0.1',$test.Flag,
        '-lanPort',$port,'-logFile',('"' + $clientLog + '"'))
    if ($test.Name -eq 'Voice') {
        $voiceFolder = Join-Path $resultFolder ('VoiceSmoke/' + [Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $voiceFolder -Force | Out-Null
        $hostArgs += @('-voiceSmokeFolder',('"' + $voiceFolder + '"'))
        $clientArgs += @('-voiceSmokeFolder',('"' + $voiceFolder + '"'))
        Write-Output ('Voice coordination folder: ' + $voiceFolder)
    }
    if ($NetworkConditions) { $hostArgs += '-lanSim'; $clientArgs += '-lanSim' }
    $hostProcess = Start-Process -FilePath $PlayerPath -ArgumentList $hostArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
    $clientProcess = $null
    try {
        Start-Sleep -Seconds $test.Delay
        $clientProcess = Start-Process -FilePath $PlayerPath -ArgumentList $clientArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
        if (!$clientProcess.WaitForExit($(if ($NetworkConditions) { 100000 } else { 60000 }))) { throw "$($test.Name) client timeout" }
        if (!$hostProcess.WaitForExit(15000)) { throw "$($test.Name) host timeout" }
        foreach ($entry in @(@{Process=$hostProcess;Log=$hostLog;Role='host'},@{Process=$clientProcess;Log=$clientLog;Role='client'})) {
            $entry.Process.Refresh()
            $results += "$($test.Name) $($entry.Role) exit=$($entry.Process.ExitCode)"
            Write-Output $results[-1]
            Select-String -LiteralPath $entry.Log -Pattern '\[BPVP-(SYMBOL-SMOKE|RUN-SMOKE|EXIT-SMOKE|CODE-SMOKE|INTERACTION-SMOKE|ROOM-SMOKE|LIGHT-SMOKE|VOICE-SMOKE|SMOKE)\]' | ForEach-Object Line
            if ($entry.Process.ExitCode -ne 0 -or !(Select-String -LiteralPath $entry.Log -SimpleMatch $test.Marker -Quiet)) {
                throw "$($test.Name) $($entry.Role) failed. See $($entry.Log)"
            }
            if ($NetworkConditions -and !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-NET-CONDITIONS] DRIVER configured' -Quiet)) {
                throw "$($test.Name) $($entry.Role) did not configure network simulation"
            }
        }
    }
    finally {
        if (!$hostProcess.HasExited) { $hostProcess.Kill() }
        if ($null -ne $clientProcess -and !$clientProcess.HasExited) { $clientProcess.Kill() }
        $results | Set-Content -LiteralPath (Join-Path $resultFolder 'process-results.txt') -Encoding UTF8
    }
}
