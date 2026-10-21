param(
    [string]$PlayerPath,
    [ValidateRange(1024,65535)][int]$Port = 7795
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$PlayerPath) { $PlayerPath = Join-Path $projectRoot 'Builds\Rooms\BackroomsPvP.exe' }
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
$results = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $results -Force | Out-Null
$log = Join-Path $results 'View-host.log'
$arguments = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
    '-lanHost','-lanPort',[string]$Port,'-viewSmoke','-logFile',('"' + $log + '"'))
$playerProcess = Start-Process -FilePath $PlayerPath -ArgumentList $arguments -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
try {
    if (!$playerProcess.WaitForExit(45000)) { throw 'Host view check timed out' }
    $playerProcess.Refresh()
    "View host exit=$($playerProcess.ExitCode)" | Tee-Object -FilePath (Join-Path $results 'view-process-result.txt')
    Select-String -LiteralPath $log -Pattern '\[BPVP-VIEW-SMOKE\]' | ForEach-Object Line
    if ($playerProcess.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[BPVP-VIEW-SMOKE] PASS' -Quiet)) {
        throw "Host view check failed. See $log"
    }
}
finally { if (!$playerProcess.HasExited) { $playerProcess.Kill() } }
