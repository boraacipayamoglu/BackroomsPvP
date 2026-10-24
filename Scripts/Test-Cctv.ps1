param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 7960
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
    foreach ($slot in 0..3) {
        $log = Join-Path $resultFolder "Cctv-$slot.log"
        $launchArgs = @('-batchmode','-screen-fullscreen','0','-screen-width','960','-screen-height','600',
            '-captureSlot',[string]$slot,'-cctvSlot',[string]$slot,'-cctvRenderPath',('"' + (Join-Path $resultFolder 'CCTV') + '"'),'-lanPort',[string]$Port,'-logFile',('"' + $log + '"'))
        if ($slot -eq 0) { $launchArgs += @('-lanHost','-pvpLobby') }
        else { $launchArgs += @('-lanJoin','127.0.0.1') }
        $process = Start-Process -FilePath $PlayerPath -ArgumentList $launchArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
        $players += @{Process=$process;Log=$log;Slot=$slot}
        Start-Sleep -Seconds 1
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(125)
    while (@($players | Where-Object { !$_.Process.HasExited }).Count -gt 0) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Capture fixture timeout' }
        foreach ($entry in $players) {
            if ((Test-Path -LiteralPath $entry.Log) -and (Select-String -LiteralPath $entry.Log -Pattern '\[BPVP-(?:CAPTURE|CCTV)-SMOKE\] FAIL' -Quiet))
            { throw "Capture slot $($entry.Slot) failed. See $($entry.Log)" }
        }
        Start-Sleep -Milliseconds 300
    }
    foreach ($entry in $players) {
        $entry.Process.Refresh()
        $results += "CCTV slot=$($entry.Slot) exit=$($entry.Process.ExitCode)"
        Write-Output $results[-1]
        Select-String -LiteralPath $entry.Log -Pattern '^\[BPVP-(?:CAPTURE|CCTV)' | ForEach-Object Line
        if ($entry.Process.ExitCode -ne 0 -or !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-CAPTURE-SMOKE] PASS' -Quiet) -or !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-CCTV-SMOKE] PASS' -Quiet))
        { throw "Capture slot $($entry.Slot) failed. See $($entry.Log)" }
    }
}
finally {
    foreach ($entry in $players) { if (!$entry.Process.HasExited) { $entry.Process.Kill() } }
    $results | Set-Content -LiteralPath (Join-Path $resultFolder 'cctv-process-results.txt') -Encoding UTF8
}
