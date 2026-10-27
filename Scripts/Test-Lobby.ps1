param(
    [string]$PlayerPath,
    [ValidateRange(1024,65535)][int]$Port = 7880,
    [switch]$SessionTrace
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$PlayerPath) { $PlayerPath = Join-Path $projectRoot 'Builds/Rooms/BackroomsPvP.exe' }
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
$resultsPath = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $resultsPath -Force | Out-Null
$players = @()
$results = @()

function Start-LobbyPlayer([int]$Slot, [string]$Reject = '') {
    $log = Join-Path $resultsPath ('Lobby-' + $Slot + '.log')
    $launchArgs = @('-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','600',
        '-lobbySlot', [string]$Slot, '-lanPort', [string]$Port, '-logFile', ('"' + $log + '"'))
    if ($Slot -eq 0) { $launchArgs += @('-lanHost','-pvpLobby') } else { $launchArgs += @('-lanJoin','127.0.0.1') }
    if ($Reject) { $launchArgs += @('-expectReject',$Reject) }
    if ($SessionTrace) { $launchArgs += '-lanTrace' }
    $process = Start-Process -FilePath $PlayerPath -ArgumentList $launchArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
    return @{Process=$process;Log=$log;Slot=$Slot}
}

function Wait-LobbyMarker([string]$Marker, [int]$Seconds) {
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    do {
        if (Test-Path -LiteralPath $players[0].Log) {
            if (Select-String -LiteralPath $players[0].Log -SimpleMatch $Marker -Quiet) { return }
            if (Select-String -LiteralPath $players[0].Log -SimpleMatch '[BPVP-LOBBY-SMOKE] FAIL' -Quiet) { throw 'Host fixture failed' }
        }
        if ($players[0].Process.HasExited) { throw 'Host exited before expected marker' }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    throw ('Timed out waiting for ' + $Marker)
}

try {
    $players += Start-LobbyPlayer 0
    Start-Sleep -Seconds 2
    foreach ($slot in 1..3) { $players += Start-LobbyPlayer $slot; Start-Sleep -Seconds 1 }
    Wait-LobbyMarker '[BPVP-LOBBY-SMOKE] READY' 15
    $players += Start-LobbyPlayer 4 'full'
    if (!$players[-1].Process.WaitForExit(8000)) { throw 'Full-lobby rejection timeout' }
    Wait-LobbyMarker '[BPVP-LOBBY-SMOKE] phase=1 ' 20
    $players += Start-LobbyPlayer 5 'running'
    if (!$players[-1].Process.WaitForExit(8000)) { throw 'Running-round rejection timeout' }
    foreach ($entry in $players) {
        if (!$entry.Process.WaitForExit(55000)) { throw "Slot $($entry.Slot) timeout" }
        $entry.Process.Refresh()
        $results += "Lobby slot=$($entry.Slot) exit=$($entry.Process.ExitCode)"
        Write-Output $results[-1]
        Select-String -LiteralPath $entry.Log -Pattern '^\[BPVP-LOBBY-SMOKE\]' | ForEach-Object Line
        if ($entry.Process.ExitCode -ne 0 -or !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-LOBBY-SMOKE] PASS' -Quiet)) {
            throw "Slot $($entry.Slot) failed. See $($entry.Log)"
        }
    }
}
finally {
    foreach ($entry in $players) { if (!$entry.Process.HasExited) { $entry.Process.Kill() } }
    $results | Set-Content -LiteralPath (Join-Path $resultsPath 'lobby-process-results.txt') -Encoding UTF8
}
