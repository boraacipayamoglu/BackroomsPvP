param([string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8230,[switch]$NetworkConditions,[switch]$SessionTrace)
$ErrorActionPreference='Stop'
$taskArguments=@{WallPresentation=$true;Port=$Port;NetworkConditions=$NetworkConditions;SessionTrace=$SessionTrace}
if($PlayerPath){$taskArguments.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArguments
