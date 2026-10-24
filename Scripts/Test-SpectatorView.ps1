param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 7990,
    [switch]$Baseline
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -SpectatorPerformance -Baseline:$Baseline -PlayerPath $PlayerPath -Port $Port
