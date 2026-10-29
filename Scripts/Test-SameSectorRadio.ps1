param([string]$PlayerPath,[ValidateRange(1024,65534)][int]$Port=8250,[switch]$NetworkConditions)
$ErrorActionPreference='Stop'
$taskArgs=@{SameSectorRadio=$true;Port=$Port;NetworkConditions=$NetworkConditions}
if($PlayerPath){$taskArgs.PlayerPath=$PlayerPath}
& (Join-Path $PSScriptRoot 'Test-CctvLifecycle.ps1') @taskArgs
