param([ValidateRange(1,10)][int]$Cycles=5,[string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port=8180,[switch]$NetworkConditions,[switch]$SessionTrace)
$ErrorActionPreference='Stop'
$taskArguments=@{RehostCycles=$Cycles;Port=$Port;NetworkConditions=$NetworkConditions}
if($SessionTrace){$taskArguments.SessionTrace=$true}
if($PlayerPath){$taskArguments.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArguments
