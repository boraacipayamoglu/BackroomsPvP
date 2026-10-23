param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 7890
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$PlayerPath) { $PlayerPath = Join-Path $projectRoot 'Builds\Rooms\BackroomsPvP.exe' }
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
$resultFolder = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
$players = @()
$results = @()
try {
    foreach ($slot in 0..4) {
        $log = Join-Path $resultFolder "Attack-$slot.log"
        $launchArgs = @('-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','600',
            '-attackSlot',[string]$slot,'-lanPort',[string]$(if ($slot -eq 4) { $Port + 1 } else { $Port }),'-logFile',('"' + $log + '"'))
        if ($slot -eq 0) { $launchArgs += @('-lanHost','-pvpLobby') }
        elseif ($slot -eq 4) { $launchArgs += @('-lanHost','-attackTechnical') }
        else { $launchArgs += @('-lanJoin','127.0.0.1') }
        $process = Start-Process -FilePath $PlayerPath -ArgumentList $launchArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
        $players += @{Process=$process;Log=$log;Slot=$slot}
        Start-Sleep -Seconds 1
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(85)
    while (@($players | Where-Object { !$_.Process.HasExited }).Count -gt 0) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Attack fixture timeout' }
        foreach ($entry in $players) {
            if ((Test-Path -LiteralPath $entry.Log) -and (Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-ATTACK-SMOKE] FAIL' -Quiet))
            { throw "Attack slot $($entry.Slot) failed. See $($entry.Log)" }
        }
        Start-Sleep -Milliseconds 300
    }
    foreach ($entry in $players) {
        $entry.Process.Refresh()
        $results += "Attack slot=$($entry.Slot) exit=$($entry.Process.ExitCode)"
        Write-Output $results[-1]
        Select-String -LiteralPath $entry.Log -Pattern '^\[BPVP-ATTACK-SMOKE\]' | ForEach-Object Line
        if ($entry.Process.ExitCode -ne 0 -or !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-ATTACK-SMOKE] PASS' -Quiet))
        { throw "Attack slot $($entry.Slot) failed. See $($entry.Log)" }
    }
}
finally {
    foreach ($entry in $players) { if (!$entry.Process.HasExited) { $entry.Process.Kill() } }
    $results | Set-Content -LiteralPath (Join-Path $resultFolder 'attack-process-results.txt') -Encoding UTF8
}
