param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 7980,
    [switch]$NetworkConditions
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -Station -PlayerPath $PlayerPath -Port $Port -NetworkConditions:$NetworkConditions
