param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 8000
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -Wall -PlayerPath $PlayerPath -Port $Port
