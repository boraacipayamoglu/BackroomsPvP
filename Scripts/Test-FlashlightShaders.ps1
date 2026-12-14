param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe',
    # Also run without the warm-up, to show the placeholder the warm-up removes.
    [switch]$Control
)
# Opens a windowed Editor (asynchronous shader compilation needs one) with a cold shader cache.
# The project's Library\ShaderCache is moved aside for the run and put back afterwards. Unity must be closed.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw "Unity executable not found: $UnityPath" }
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Close the Unity Editor first.' }
$library = Join-Path $projectRoot 'Library'
$cache = Join-Path $library 'ShaderCache'; $cacheDb = Join-Path $library 'ShaderCache.db'
$backup = Join-Path $library ('ShaderCache-backup-' + [Guid]::NewGuid().ToString('N'))
$resultFolder = Join-Path $projectRoot ('TestResults\FlashlightShaders\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
New-Item -ItemType Directory -Path $backup -Force | Out-Null
if (Test-Path -LiteralPath $cache) { Move-Item -LiteralPath $cache -Destination (Join-Path $backup 'ShaderCache') }
if (Test-Path -LiteralPath $cacheDb) { Move-Item -LiteralPath $cacheDb -Destination (Join-Path $backup 'ShaderCache.db') }
$failed = $false
try {
    $cases = @('warm'); if ($Control) { $cases = @('control') + $cases }
    foreach ($case in $cases) {
        if (Test-Path -LiteralPath $cache) { Remove-Item -LiteralPath $cache -Recurse -Force }
        if (Test-Path -LiteralPath $cacheDb) { Remove-Item -LiteralPath $cacheDb -Force }
        $out = Join-Path $resultFolder $case
        $log = Join-Path $resultFolder "$case.log"
        $launchArgs = @('-projectPath',('"' + $projectRoot + '"'),'-executeMethod','BackroomsPvP.Editor.FlashlightFirstFrameViews.CaptureLive',
            '-flashlightViewsOut',('"' + $out + '"'),'-logFile',('"' + $log + '"'))
        if ($case -eq 'warm') { $launchArgs += '-flashlightViewsWarm' }
        $process = Start-Process -FilePath $UnityPath -ArgumentList $launchArgs -PassThru
        if (!$process.WaitForExit(600000)) { Stop-Process -Id $process.Id -Force; throw "$case Editor timed out. See $log" }
        Select-String -LiteralPath $log -Pattern '\[BPVP-FLASHLIGHT-VIEWS\] (?:device|DONE|FAIL)|error CS|Exception' | ForEach-Object Line
        if ($process.ExitCode -ne 0) { $failed = $true; Write-Output "$case exit=$($process.ExitCode)" }
    }
}
finally {
    if (Test-Path -LiteralPath $cache) { Remove-Item -LiteralPath $cache -Recurse -Force }
    if (Test-Path -LiteralPath $cacheDb) { Remove-Item -LiteralPath $cacheDb -Force }
    if (Test-Path -LiteralPath (Join-Path $backup 'ShaderCache')) { Move-Item -LiteralPath (Join-Path $backup 'ShaderCache') -Destination $cache }
    if (Test-Path -LiteralPath (Join-Path $backup 'ShaderCache.db')) { Move-Item -LiteralPath (Join-Path $backup 'ShaderCache.db') -Destination $cacheDb }
    Remove-Item -LiteralPath $backup -Recurse -Force
}
if ($failed) { throw "Flashlight shader check failed. See $resultFolder" }
Write-Output "Flashlight shader check passed. Evidence: $resultFolder"
