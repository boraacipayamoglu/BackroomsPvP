param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port=8270,
    [switch]$NetworkConditions,
    [switch]$SessionTrace
)
$ErrorActionPreference='Stop'
$taskArgs=@{PvpEntry=$true;Port=$Port;NetworkConditions=$NetworkConditions;SessionTrace=$SessionTrace}
if($PlayerPath){$taskArgs.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArgs
