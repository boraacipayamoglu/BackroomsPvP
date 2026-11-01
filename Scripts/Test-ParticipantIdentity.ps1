param([string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8370,[switch]$NetworkConditions)
$ErrorActionPreference='Stop'
$taskArguments=@{ParticipantIdentity=$true;Port=$Port;NetworkConditions=$NetworkConditions;SessionTrace=$true}
if($PlayerPath){$taskArguments.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArguments
