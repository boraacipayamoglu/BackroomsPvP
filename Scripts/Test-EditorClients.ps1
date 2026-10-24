param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw "Unity executable not found: $UnityPath" }
$resultFolder = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
$log = Join-Path $resultFolder 'editor-clients.log'
$launchArgs = @('-batchmode','-quit','-projectPath',('"' + $projectRoot + '"'),'-executeMethod',
    'BackroomsPvP.Editor.LocalPvpClientChecks.RunSmoke','-logFile',('"' + $log + '"'))
$process = Start-Process -FilePath $UnityPath -ArgumentList $launchArgs -PassThru -WindowStyle Hidden
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '\[BPVP-LOCAL|error CS|warning CS|Aborting batchmode' | ForEach-Object Line
if ($process.ExitCode -ne 0) { throw "Editor client check failed (exit $($process.ExitCode)). See $log" }
Write-Output 'Editor launcher validation exit=0'
