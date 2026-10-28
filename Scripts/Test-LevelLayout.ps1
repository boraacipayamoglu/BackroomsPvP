param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port=8170,
    [switch]$NetworkConditions,
    [switch]$SessionTrace
)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -LevelLayout -PlayerPath $PlayerPath -Port $Port -NetworkConditions:$NetworkConditions -SessionTrace:$SessionTrace
