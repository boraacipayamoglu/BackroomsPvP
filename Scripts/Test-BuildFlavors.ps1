param(
    [string]$DevelopmentPath,
    [string]$ReleasePath,
    [ValidateRange(1024,65532)][int]$Port=8140
)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
if(!$DevelopmentPath){$DevelopmentPath=Join-Path $taskRoot 'Builds/Rooms/BackroomsPvP.exe'}
if(!$ReleasePath){$ReleasePath=Join-Path $taskRoot 'Builds/BuildFlavorValidation/Rooms/BackroomsPvP.exe'}
$DevelopmentPath=(Resolve-Path -LiteralPath $DevelopmentPath).Path
$ReleasePath=(Resolve-Path -LiteralPath $ReleasePath).Path
$taskMetadata=Join-Path $taskRoot 'TestResults/BuildFlavors/metadata.txt'
if(!(Test-Path -LiteralPath $taskMetadata)){throw 'Run BackroomsPvP > Checks > Validate Windows Build Flavors first.'}
$taskMetadataText=[IO.File]::ReadAllText($taskMetadata)
foreach($taskFlavor in @(@{Name='Development';Path=$DevelopmentPath},@{Name='Release';Path=$ReleasePath})){
    $taskAssembly=Join-Path (Split-Path -Parent $taskFlavor.Path) 'BackroomsPvP_Data/Managed/Assembly-CSharp.dll'
    $taskHash=(Get-FileHash -LiteralPath $taskAssembly -Algorithm SHA256).Hash
    if(!$taskMetadataText.Contains($taskFlavor.Name+' runtime SHA256 '+$taskHash)){throw ('Binary differs from inspected '+$taskFlavor.Name+' metadata; repeat the build validation.')}
    $taskRules=Join-Path (Split-Path -Parent $taskAssembly) 'BackroomsPvP.Rules.dll'
    $taskRulesHash=(Get-FileHash -LiteralPath $taskRules -Algorithm SHA256).Hash
    if(!$taskMetadataText.Contains($taskFlavor.Name+' rules SHA256 '+$taskRulesHash)){throw ('Rules library differs from inspected '+$taskFlavor.Name+' metadata; repeat the build validation.')}
}
$taskFolder=Join-Path $taskRoot ('TestResults/BuildFlavors/'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskFolder -Force | Out-Null
$taskResults=@()
function Read-LiveLog([string]$Path){
    if(!(Test-Path -LiteralPath $Path)){return ''}
    $taskStream=$null;$taskReader=$null
    try{
        $taskStream=[IO.File]::Open($Path,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $taskReader=[IO.StreamReader]::new($taskStream)
        return $taskReader.ReadToEnd()
    }
    catch [IO.IOException]{return ''} # Retry a brief writer lock within the bounded observation period.
    finally{if($null -ne $taskReader){$taskReader.Dispose()}elseif($null -ne $taskStream){$taskStream.Dispose()}}
}
$taskPairs=@(
    @{Name='release-release';Host=$ReleasePath;Client=$ReleasePath;HostRelease=$true;ClientRelease=$true},
    @{Name='release-development';Host=$ReleasePath;Client=$DevelopmentPath;HostRelease=$true;ClientRelease=$false},
    @{Name='development-release';Host=$DevelopmentPath;Client=$ReleasePath;HostRelease=$false;ClientRelease=$true}
)
$taskIndex=0
foreach($taskPair in $taskPairs){
    $taskProcesses=@();$taskPairFolder=Join-Path $taskFolder $taskPair.Name
    New-Item -ItemType Directory -Path $taskPairFolder -Force | Out-Null
    try{
        foreach($taskSlot in 0..1){
            $taskLog=Join-Path $taskPairFolder ('peer-'+$taskSlot+'.log')
            $taskPath=if($taskSlot -eq 0){$taskPair.Host}else{$taskPair.Client}
            $taskRelease=if($taskSlot -eq 0){$taskPair.HostRelease}else{$taskPair.ClientRelease}
            $taskArguments=@('-batchmode','-screen-fullscreen','0','-screen-width','640','-screen-height','400',
                '-lanPort',[string]($Port+$taskIndex),'-logFile',('"'+$taskLog+'"'))
            if($taskSlot -eq 0){$taskArguments+=@('-lanHost','-pvpLobby')}else{$taskArguments+=@('-lanJoin','127.0.0.1')}
            if($taskRelease){
                $taskSentinel=Join-Path $taskPairFolder ('sentinel-'+$taskSlot)
                New-Item -ItemType Directory -Path $taskSentinel -Force | Out-Null
                [IO.File]::WriteAllText((Join-Path $taskSentinel 'command.txt'),'0|invalid-build-flavor-sentinel')
                # Any functional lifecycle probe would read this invalid command and fail.
                $taskArguments+=@('-lanSmoke','-lanSim','-lanTrace','-defenseSlot',[string]$taskSlot,
                    '-cctvLifecycleSlot',[string]$taskSlot,'-cctvLifecycleFolder',('"'+$taskSentinel+'"'))
            }
            $taskProcess=Start-Process -FilePath $taskPath -ArgumentList $taskArguments -WorkingDirectory (Split-Path -Parent $taskPath) -WindowStyle Hidden -PassThru
            $taskProcesses+=@{Process=$taskProcess;Log=$taskLog;Release=$taskRelease}
            if($taskSlot -eq 0){Start-Sleep -Seconds 3}
        }
        $taskDeadline=[DateTime]::UtcNow.AddSeconds(35);$taskConnectedAt=$null
        do{
            $taskTexts=@()
            foreach($taskEntry in $taskProcesses){
                $taskEntry.Process.Refresh()
                if($taskEntry.Process.HasExited){throw ('Unexpected exit: '+$taskEntry.Log)}
                $taskText=Read-LiveLog $taskEntry.Log
                if($taskText -match '\w+Exception:|\[BPVP[^\]]*\] FAIL|\[BPVP-CCTV-LIFECYCLE\]|\[BPVP-DEFENSE-SMOKE\]|\[BPVP-SMOKE\]|\[BPVP\] Disconnected client='){
                    throw ('Unexpected failure/probe activity: '+$taskEntry.Log)
                }
                if($taskEntry.Release -and $taskText.Contains('[BPVP-NET-CONDITIONS] DRIVER')){throw ('Release enabled network simulation: '+$taskEntry.Log)}
                if($taskEntry.Release -and $taskText.Contains('[BPVP-SESSION]')){throw ('Release enabled session diagnostics: '+$taskEntry.Log)}
                $taskTexts+=,$taskText
            }
            $taskConnected=$taskTexts[0].Contains('[BPVP] Connected client=1 local=0') -and $taskTexts[1].Contains('[BPVP] Connected client=1 local=1')
            if($taskConnected -and $null -eq $taskConnectedAt){$taskConnectedAt=[DateTime]::UtcNow}
            if(!$taskConnected){$taskConnectedAt=$null}
            if($null -ne $taskConnectedAt -and ([DateTime]::UtcNow-$taskConnectedAt).TotalSeconds -ge 4){break}
            if([DateTime]::UtcNow -gt $taskDeadline){throw ('Join timeout: '+$taskPair.Name)}
            Start-Sleep -Milliseconds 200
        }while($true)
        $taskRow='PASS '+$taskPair.Name+' join; release ignored fixture/simulation flags; stable 4s after connection'
        $taskResults+=$taskRow;Write-Output $taskRow
    }
    finally{
        foreach($taskEntry in $taskProcesses){
            if(!$taskEntry.Process.HasExited){$taskEntry.Process.Kill();$taskEntry.Process.WaitForExit(5000)|Out-Null}
            $taskEntry.Process.Dispose()
        }
    }
    $taskIndex++
}
$taskResults+='PASS pairs=3; fixture processes deliberately terminated after observation; no full-round/input/audio/FPS acceptance'
$taskResults|Set-Content -LiteralPath (Join-Path $taskFolder 'results.txt') -Encoding UTF8
$taskResults[-1]|Write-Output
Write-Output ('Evidence folder: '+$taskFolder)
