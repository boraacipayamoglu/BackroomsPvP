param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 8070,
    [switch]$NetworkConditions
)
$ErrorActionPreference = 'Stop'
$testArguments = @{ InputOrdering = $true; Port = $Port }
if ($PlayerPath) { $testArguments.PlayerPath = $PlayerPath }
if ($NetworkConditions) { $testArguments.NetworkConditions = $true }
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @testArguments
