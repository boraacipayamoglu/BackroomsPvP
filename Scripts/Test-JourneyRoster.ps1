param([string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8390,[switch]$NetworkConditions)
$ErrorActionPreference='Stop'
$taskArguments=@{JourneyRoster=$true;Port=$Port;NetworkConditions=$NetworkConditions;SessionTrace=$true}
if($PlayerPath){$taskArguments.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArguments
