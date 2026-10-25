param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 8060,
    [switch]$NetworkConditions
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -AutomaticWall -PlayerPath $PlayerPath -Port $Port -NetworkConditions:$NetworkConditions
