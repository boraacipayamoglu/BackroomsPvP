param([string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8410,[switch]$NetworkConditions)
$ErrorActionPreference='Stop'
$taskArguments=@{SpectatorRejoin=$true;Port=$Port;NetworkConditions=$NetworkConditions}
if($PlayerPath){$taskArguments.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArguments
