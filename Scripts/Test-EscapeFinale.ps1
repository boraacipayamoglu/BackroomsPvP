param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 8010
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -Finale -PlayerPath $PlayerPath -Port $Port
