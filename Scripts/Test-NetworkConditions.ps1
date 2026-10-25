param(
    [ValidateSet('Movement','Lifecycle','Finale','All')][string]$Suite = 'All'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($Suite -in @('Movement','All')) {
    & (Join-Path $PSScriptRoot 'Test-Prototype.ps1') -Suite Movement -NetworkConditions -BasePort 8020
    Copy-Item -LiteralPath (Join-Path $root 'TestResults/process-results.txt') -Destination (Join-Path $root 'TestResults/network-movement-results.txt')
}
if ($Suite -in @('Lifecycle','All')) {
    & (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -NetworkConditions -Port 8030
}
if ($Suite -in @('Finale','All')) {
    & (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') -Finale -NetworkConditions -Port 8040
}
