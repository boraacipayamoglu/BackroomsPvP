param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe',
    [ValidateSet('Lan','Rooms')][string]$Scene = 'Lan'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw "Unity executable not found: $UnityPath" }
$resultFolder = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
$buildOutput = Join-Path $projectRoot $(if ($Scene -eq 'Rooms') { 'Builds\Rooms\BackroomsPvP.exe' } else { 'Builds\Windows\BackroomsPvP.exe' })
$buildLog = Join-Path $resultFolder ('build-windows-' + $Scene + '.log')
$buildMethod = if ($Scene -eq 'Rooms') { 'BackroomsPvP.Editor.RoomPrototypeBuilder.BuildWindows' } else { 'BackroomsPvP.Editor.VoiceAudioChecks.BuildWindows' }
$buildArguments = @('-batchmode','-quit','-projectPath',('"' + $projectRoot + '"'),'-buildTarget','Win64',
    '-executeMethod',$buildMethod,
    '-lanBuildOutput',('"' + $buildOutput + '"'),'-logFile',('"' + $buildLog + '"'))
$buildProcess = Start-Process -FilePath $UnityPath -ArgumentList $buildArguments -PassThru -WindowStyle Hidden
$buildProcess.WaitForExit()
Select-String -LiteralPath $buildLog -Pattern '\[BPVP|error CS|warning CS|Aborting batchmode' | ForEach-Object Line
if ($buildProcess.ExitCode -ne 0) { throw "Build failed (exit $($buildProcess.ExitCode)). See $buildLog" }
Write-Output "Built: $buildOutput"
