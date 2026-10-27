param(
    [Parameter(Mandatory=$true)][string]$ValidationProject,
    [string]$UnityPath='C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe',
    [ValidateRange(1024,65534)][int]$Port=8150,
    [switch]$SessionTrace
)
$ErrorActionPreference='Stop'
$taskSource=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\','/')
$taskProject=(Resolve-Path -LiteralPath $ValidationProject).Path.TrimEnd('\','/')
if($taskProject -eq $taskSource -or (Test-Path -LiteralPath (Join-Path $taskProject '.git'))){throw 'Use an isolated validation copy without .git, never the source checkout.'}
if(!(Test-Path -LiteralPath (Join-Path $taskProject 'ProjectSettings/ProjectVersion.txt'))){throw 'The validation copy is not a Unity project.'}
if(Test-Path -LiteralPath (Join-Path $taskProject 'Temp/UnityLockfile')){throw 'Close the validation Editor before starting this fixture.'}
$taskSettings=[IO.Path]::GetFullPath((Join-Path $taskProject 'ProjectSettings/EditorSettings.asset'))
if(!$taskSettings.StartsWith($taskProject+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Settings target escaped validation project.'}
$taskOriginal=[IO.File]::ReadAllBytes($taskSettings)
$taskOriginalHash=(Get-FileHash -LiteralPath $taskSettings -Algorithm SHA256).Hash
$taskFolder=Join-Path $taskProject ('TestResults/EditorPlayLifecycle/'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskFolder -Force|Out-Null
$taskLog=Join-Path $taskFolder 'editor.log'
$taskArgs=@('-batchmode','-nographics','-projectPath',('"'+$taskProject+'"'),'-executeMethod','BackroomsPvP.Editor.EditorPlayLifecycleChecks.Start',
    '-editorLifecycleChecks','-editorLifecycleFolder',('"'+$taskFolder+'"'),'-lanPort',[string]$Port,'-logFile',('"'+$taskLog+'"'))
$taskProcess=$null;$taskSettingsRestored=$true
if($SessionTrace){$taskArgs+='-lanTrace'}
try{
    $taskProcess=Start-Process -FilePath $UnityPath -ArgumentList $taskArgs -WindowStyle Hidden -PassThru
    $taskDeadline=[DateTime]::UtcNow.AddSeconds(360);$taskSeen=0
    do{
        if($taskProcess.WaitForExit(1000)){break}
        $taskProgress=Join-Path $taskFolder 'cycles.txt'
        if(Test-Path -LiteralPath $taskProgress){
            $taskRows=@(Get-Content -LiteralPath $taskProgress)
            if($taskRows.Count -gt $taskSeen){$taskRows|Select-Object -Skip $taskSeen|Write-Output;$taskSeen=$taskRows.Count}
        }
        if([DateTime]::UtcNow -gt $taskDeadline){throw 'Isolated Editor lifecycle timeout; see evidence folder.'}
    }while($true)
    $taskProcess.Refresh()
    $taskResult=Join-Path $taskFolder 'result.txt'
    if($taskProcess.ExitCode -ne 0 -or !(Test-Path -LiteralPath $taskResult)){
        if(Test-Path -LiteralPath $taskLog){Select-String -LiteralPath $taskLog -Pattern 'error CS|\[BPVP-EDITOR-LIFECYCLE\]|Exception:'|Select-Object -Last 10|ForEach-Object Line}
        throw ('Isolated Editor failed with exit '+$taskProcess.ExitCode+'; see '+$taskFolder)
    }
    $taskText=[IO.File]::ReadAllText($taskResult)
    if(!$taskText.StartsWith('PASS cycles=4 ')){throw ('Incomplete Editor lifecycle report: '+$taskText)}
    if(Select-String -LiteralPath $taskLog -Pattern 'error CS\d|warning CS\d|\[BPVP-EDITOR-LIFECYCLE\] FAIL' -Quiet){throw 'Compiler warning/error or fixture failure in the isolated Editor log.'}
    Write-Output $taskText.Trim()
}
finally{
    if($null -ne $taskProcess){
        if(!$taskProcess.HasExited){$taskProcess.Kill();$taskProcess.WaitForExit(10000)|Out-Null}
        $taskProcess.Dispose()
    }
    $taskManifest=Join-Path $taskFolder 'owned-processes.txt'
    $taskExpectedExe=[IO.Path]::GetFullPath((Join-Path $taskProject 'Builds/Rooms/BackroomsPvP.exe'))
    if(Test-Path -LiteralPath $taskManifest){
        foreach($taskRecord in Get-Content -LiteralPath $taskManifest){
            if(!$taskRecord){continue};$taskParts=$taskRecord.Split('|');$taskOwned=$null
            try{
                $taskOwned=Get-Process -Id ([int]$taskParts[0]) -ErrorAction SilentlyContinue
                if($null -ne $taskOwned -and !$taskOwned.HasExited -and $taskOwned.StartTime.ToUniversalTime().Ticks -eq [long]$taskParts[1] -and
                    [IO.Path]::GetFullPath($taskOwned.Path) -eq $taskExpectedExe){$taskOwned.Kill();$taskOwned.WaitForExit(5000)|Out-Null}
            }
            finally{if($null -ne $taskOwned){$taskOwned.Dispose()}}
        }
    }
    if((Get-FileHash -LiteralPath $taskSettings -Algorithm SHA256).Hash -ne $taskOriginalHash){
        [IO.File]::WriteAllBytes($taskSettings,$taskOriginal);$taskSettingsRestored=$false
    }
    Write-Output ('Evidence folder: '+$taskFolder)
    if(!$taskSettingsRestored){throw 'Watchdog restored changed validation EditorSettings; fixture did not restore them itself.'}
}
Write-Output 'PASS isolated Editor exit=0; original EditorSettings bytes preserved; fixture-owned process cleanup bounded by identity'
