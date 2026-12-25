param(
    [string]$PlayerPath,
    [ValidateRange(1024,65534)][int]$Port = 7970,
    [Alias('Warnings')][switch]$Station,
    [switch]$SpectatorPerformance,
    [switch]$Wall,
    [switch]$AutomaticWall,
    [switch]$InputOrdering,
    [switch]$ExitBinding,
    [switch]$SpawnBinding,
    [switch]$RoundLifecycle,
    [switch]$VoiceContinuity,
    [switch]$DefensePresentation,
    [switch]$DefenseBinding,
    [switch]$PvpPanel,
    [switch]$CctvPoseBinding,
    [switch]$PartyVoice,
    [switch]$CaptureBinding,
    [switch]$ClueBinding,
    [switch]$VoiceBounds,
    [switch]$SameSectorRadio,
    [switch]$PvpEntry,
    [switch]$FloorContent,
    [switch]$FloorProgress,
    [switch]$ParticipantIdentity,
    [switch]$JourneyRoster,
    [switch]$SpectatorRejoin,
    [switch]$JourneyProgression,
    [switch]$SecurityAccess,
    [switch]$JourneyCard,
    [switch]$FieldMap,
    [switch]$WallPresentation,
    [switch]$NavigationTrials,
    [switch]$Chase,
    [switch]$LayoutChoice,
    [switch]$NewFloorRound,
    [switch]$NewFloorMoving,
    [switch]$NewFloorFinds,
    [switch]$NewFloorHand,
    [switch]$LevelLayout,
    [ValidateRange(0,10)][int]$RehostCycles=0,
    [switch]$Finale,
    [switch]$NetworkConditions,
    [switch]$SessionTrace,
    [switch]$Baseline
)
$ErrorActionPreference = 'Stop'
if ($FloorContent -or $VoiceBounds) { $SessionTrace = $true } # Correlate host approval denials even if the client misses the reason.
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$PlayerPath) { $PlayerPath = Join-Path $projectRoot 'Builds\Rooms\BackroomsPvP.exe' }
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
# Each run has its own barriers; stale files cannot make a later run pass.
if ($Station -and !$PSBoundParameters.ContainsKey('Port')) { $Port = 7980 }
$kind = if ($Finale) { 'EscapeFinale' } elseif ($Wall) { 'ShiftingWall' } elseif ($SpectatorPerformance) { if ($Baseline) { 'SpectatorBaseline' } else { 'SpectatorPerformance' } } elseif ($Station) { 'CctvStation' } else { 'CctvLifecycle' }
if ($NetworkConditions) { $kind += '-NetworkConditions' }
if ($AutomaticWall) { $kind = 'AutomaticWall' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($InputOrdering) { $kind = 'InputOrdering' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($ExitBinding) { $kind = 'ExitBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($SpawnBinding) { $kind = 'SpawnBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($RoundLifecycle) { $kind = 'RoundLifecycle' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($VoiceContinuity) { $kind = 'VoiceContinuity' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($DefensePresentation) { $kind = 'DefensePresentation' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($DefenseBinding) { $kind = 'DefenseBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($PvpPanel) { $kind = 'PvpPanel' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($CctvPoseBinding) { $kind = 'CctvPoseBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($PartyVoice) { $kind = 'PartyVoice' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($CaptureBinding) { $kind = 'CaptureBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($ClueBinding) { $kind = 'ClueBinding' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($VoiceBounds) { $kind = 'VoiceBounds' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($WallPresentation) { $kind = 'WallPresentation' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($NavigationTrials) { $kind = 'NavigationTrials' }
if ($Chase) { $kind = 'Chase' }
if ($LayoutChoice) { $kind = 'LayoutChoice'; $SessionTrace=$true }
if ($NewFloorRound) { $kind = 'NewFloorRound'; $SessionTrace=$true }
if ($NewFloorMoving) { $kind = 'NewFloorMoving'; $SessionTrace=$true }
if ($NewFloorFinds) { $kind = 'NewFloorFinds'; $SessionTrace=$true }
if ($NewFloorHand) { $kind = 'NewFloorHand'; $SessionTrace=$true }
if ($LevelLayout) { $kind = 'LevelLayout' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($SameSectorRadio) { $kind = 'SameSectorRadio' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($PvpEntry) { $kind = 'PvpEntry' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($FloorProgress) { $kind = 'FloorProgress' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($FloorContent) { $kind = 'FloorContent' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
if ($ParticipantIdentity) { $kind = 'ParticipantIdentity' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }); $SessionTrace=$true }
if ($JourneyRoster) { $kind = 'JourneyRoster' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }); $SessionTrace=$true }
if ($SpectatorRejoin) { $kind = 'SpectatorRejoin' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }); $SessionTrace=$true }
if ($JourneyProgression) { $kind = 'JourneyProgression' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }); $SessionTrace=$true }
if ($FieldMap) { $kind = 'FieldMap' }
if ($JourneyCard) { $kind = 'JourneyCard' }
if ($SecurityAccess) { $kind = 'SecurityAccess' + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }); $SessionTrace=$true }
if ($RehostCycles -gt 0) { $kind = 'RehostSoak' + $RehostCycles + $(if ($NetworkConditions) { '-NetworkConditions' } else { '' }) }
$resultFolder = Join-Path $projectRoot ('TestResults\' + $kind + '\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
$players = @()
$results = @()
$hostKilled = $false
$taskRunnerOutcome = 'Unrecorded'
$taskRunnerFailure = ''
function Assert-Players([bool]$AllowCompleted = $false) {
    foreach ($entry in $players) {
        if ((Test-Path -LiteralPath $entry.Log) -and
            (Select-String -LiteralPath $entry.Log -Pattern '\[BPVP-(?:CCTV-LIFECYCLE|NET-CONDITIONS)\] FAIL|\w+Exception:' -Quiet)) {
            throw "Lifecycle slot $($entry.Slot) failed. See $($entry.Log)"
        }
        $entry.Process.Refresh()
        if ($entry.Process.HasExited -and !($hostKilled -and $entry.Slot -eq 0) -and !$AllowCompleted) {
            throw "Lifecycle slot $($entry.Slot) exited before completion. See $($entry.Log)"
        }
    }
}
try {
    foreach ($slot in 0..3) {
        $log = Join-Path $resultFolder "peer-$slot.log"
        $launchArgs = @('-screen-fullscreen','0','-screen-width','960','-screen-height','600',
            '-cctvLifecycleSlot',[string]$slot,'-cctvLifecycleFolder',('"' + $resultFolder + '"'),
            '-lanPort',[string]$Port,'-logFile',('"' + $log + '"'))
        if ($SpectatorPerformance) { $launchArgs += '-spectatorPerformance' } else { $launchArgs += '-batchmode' }
        if ($NetworkConditions) { $launchArgs += @('-lanSim','-lanSimCheck') }
        if ($SessionTrace) { $launchArgs += '-lanTrace' }
        if ($slot -eq 0) { $launchArgs += @('-lanHost','-pvpLobby') }
        else { $launchArgs += @('-lanJoin','127.0.0.1') }
        $process = Start-Process -FilePath $PlayerPath -ArgumentList $launchArgs -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
        $players += @{Process=$process;Log=$log;Slot=$slot;Arguments=$launchArgs}
        Start-Sleep -Seconds 1
    }
    $capture = @('place-attack','capture','place-rescue','rescue','protection-expired','place-attack','eliminate')
    $commands = @('ready','start-client') + $capture + @('leave-client','rejoin-client','ready','start-host') +
        $capture + @('stop-host','rehost','join-all','ready','start-client') + $capture + @('await-host-loss','finish')
    if ($ParticipantIdentity) {
        $commands=@('ready','identity-baseline','start-client','leave-client','identity-departed','identity-duplicate',
            'rejoin-client','ready','identity-returned','start-host','identity-returned','leave-client','identity-departed',
            'identity-restart-client','ready','identity-returned','start-host','identity-returned','stop-host','identity-cleared',
            'rehost','join-all','ready','identity-baseline','start-client','stop-host','identity-cleared','finish')
    }
    if ($JourneyRoster) {
        $commands=@('ready','roster-idle','roster-guard','start-client','roster-running',
            'place-attack','capture','roster-same','place-rescue','rescue','protection-expired','roster-same',
            'place-attack','eliminate','roster-same','end-round','roster-stopped','roster-guard',
            'start-client','roster-running','leave-client','roster-departed','rejoin-client','ready','roster-departed',
            'start-host','roster-running','leave-client','roster-departed','rejoin-client','ready','roster-departed',
            'start-client','roster-running','stop-host','roster-cleared','rehost','join-all','ready','roster-idle',
            'start-host','roster-running','end-round','roster-stopped','stop-host','roster-cleared','finish')
    }
    if ($SpectatorRejoin) {
        $commands=@('ready','start-client','finale-place','finale-solve','station-place','station-enter1','return-snapshot',
            'return-leave1','return-deny-new','return-deny-active','return-join1','return-blocked','return-listen',
            'return-leave1','return-join1','return-leave2','return-join2','return-leave3','return-join3','ready',
            'start-host','leave-client','rejoin-client','ready','stop-host','finish')
    }
    if ($JourneyProgression) {
        # flashlight-first: the first F press after round start, after a rescue and after the elevator ride.
        # The Editor runner (BackroomsPvP.Editor.JourneyProgressionFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\JourneyProgressionFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($SecurityAccess) {
        $commands = @('ready','start-client','security-initial','security-monster-light','security-deny-door',
            'station-place','station-enter1','security-voice-place','security-voice-denied','station-exit1',
            'security-pickup','security-door1','security-door2','security-door3',
            'station-place','station-enter1','security-voice-place','security-voice-live','security-aim',
            'security-switch-feed','security-voice-stale','station-exit1','place-attack','capture','security-capture-drop',
            'end-round','start-client','security-reset','security-pickup','security-disconnect','stop-host','finish')
    }
    if ($Station) {
        $commands = @('ready','station-denied','start-client','station-reset','station-place','station-layout','station-denied',
            'station-far','station-wall','station-place','station-enter1','station-blocked',
            'station-camera1','station-camera2','station-camera3','station-camera4','station-camera5','station-camera6','station-camera7','station-camera8','station-camera9','station-camera10','station-warning1','station-exit1',
            'station-enter2','station-shared-block','station-wait-ready','station-warning10','station-exit2',
            'station-enter1','station-injury','station-place','station-enter1','station-capture','station-denied',
            'place-rescue','rescue','protection-expired','place-attack','eliminate',
            'station-spectate-survivor','station-spectate-monster','station-place-peer2','station-enter2',
            'station-spectate-operator','station-chat','station-exit2','end-round','start-client','station-reset',
            'station-place','station-enter1','station-exit1','station-enter1','station-stale-self',
            'stop-host','rehost','join-all','ready','start-client','station-reset','stop-host','finish')
    }
    if ($SpectatorPerformance) {
        $commands = @('ready','start-host') + $capture + @('target-client3') + $capture +
            @('perf-client-walk','perf-client-pitch','perf-client-yaw','perf-monster-walk','perf-monster-pitch','perf-monster-yaw','stop-host','finish')
    }
    if ($Wall) {
        $commands = @('ready','wall-denied','start-host','wall-reset','wall-walk-a','wall-block-a',
            'wall-occupy','wall-queue','wall-clear','wall-walk-b','wall-block-b','wall-return',
            'wall-host-occupy','wall-queue','end-round','wall-cancelled','start-client','wall-reset',
            'wall-apply','wall-occupy','wall-queue','leave-client','rejoin-client','ready','wall-snapshot-b',
            'start-host','wall-reset','stop-host','rehost','join-all','ready','wall-reset','stop-host','finish')
    }
    if ($Finale) {
        $commands = @('ready','finale-idle','start-client','finale-reset','finale-place','finale-move-before',
            'finale-wrong','finale-solve','finale-repeat','finale-move-after','finale-views','finale-wait-timeout','finale-ended',
            'start-host','finale-reset','finale-place','finale-solve','finale-win','start-client','finale-reset',
            'finale-place','finale-solve','leave-client','rejoin-client','ready','finale-lobby-snapshot',
            'start-client','finale-reset','stop-host','rehost','join-all','ready','finale-reset','stop-host','finish')
    }
    if ($AutomaticWall) {
        $commands = @('ready','auto-reset','start-client','auto-reset',
            'auto-place-forward','auto-walk-forward','auto-place-back','auto-walk-cooldown','auto-idle',
            'auto-place-back','auto-walk-back','auto-ready','auto-place-hold','auto-hold-client',
            'auto-still-wait','auto-clear-client','auto-ready','auto-teleport-left','auto-teleport-right',
            'auto-place-monster','auto-monster-walk','auto-store',
            'leave-client','rejoin-client','ready','auto-retained','start-host','auto-reset',
            'auto-place-host','auto-walk-host','auto-ready','auto-place-host-back','auto-hold-host-back',
            'end-round','auto-lobby-snapshot','start-client','auto-reset','stop-host','rehost',
            'join-all','ready','auto-reset','stop-host','finish')
    }
    if ($InputOrdering) {
        $ordering = @('input-prepare','input-newer-stop','input-replay','input-invalid','input-resume')
        $commands = @('ready','start-client') + $ordering + @('place-attack','capture','place-rescue',
            'input-hold-begin','input-hold-release','input-held-replay','input-resume-hold',
            'rescue','protection-expired','place-attack','eliminate','end-round','start-host') + $ordering +
            @('leave-client','rejoin-client','ready','start-client') + $ordering +
            @('stop-host','rehost','join-all','ready','start-client') + $ordering + @('stop-host','finish')
    }
    if ($ExitBinding) {
        $commands = @('ready','binding-invalid','start-client','binding-shift','binding-locked',
            'binding-code-place','binding-code','binding-old','binding-approach','binding-walk',
            'start-client','binding-retained','end-round','binding-restore','start-client','binding-default',
            'stop-host','rehost','join-all','ready','binding-default','stop-host','finish')
    }
    if ($SpawnBinding) {
        $commands = @('ready','spawn-default','spawn-invalid','spawn-shift','start-client','spawn-positions',
            'leave-client','rejoin-client','ready','spawn-positions','start-host','spawn-positions',
            'stop-host','spawn-invalid-host','rehost','join-all','ready','spawn-positions',
            'start-client','spawn-positions','end-round','spawn-restore','start-client','spawn-default','stop-host','finish')
    }
    if ($RoundLifecycle) {
        $commands = @('ready','round-idle','round-invalid','start-client','round-running','end-round','round-ended','round-repeat-end',
            'start-host','round-running','leave-client','rejoin-client','ready','round-disconnected','round-retained',
            'start-client','round-running','end-round','round-ended','stop-host','rehost','join-all','ready','round-idle',
            'start-host','round-running','round-reentrant-end','round-ended','stop-host','finish')
    }
    if ($VoiceContinuity) {
        $commands = @('ready','start-client','voice-place','voice-prime','voice-invalid-state','voice-invalid-profiles','voice-move-third','voice-unaffected',
            'voice-reject-third','voice-current-third','voice-mute-third','voice-unmute-third','voice-local-change','voice-old-down',
            'voice-return','voice-radio-place','voice-prime','voice-move-third','voice-unaffected','voice-place','voice-prime',
            'target-client3','place-attack','capture','voice-life-unaffected',
            'place-rescue','rescue','protection-expired','place-attack','eliminate','voice-eliminated',
            'end-round','voice-stopped','start-client','voice-place','voice-prime','end-round','voice-stopped',
            'stop-host','rehost','join-all','ready','start-client','voice-place','voice-prime','voice-invalid-profiles','end-round','voice-stopped','stop-host','finish')
    }
    if ($DefensePresentation) {
        $commands = @('ready','defview-waiting','defview-invalid','start-client','defview-ready','defview-active','defview-broken','defview-repaired',
            'end-round','defview-lobby','start-host','defview-ready','stop-host','rehost','join-all','ready','defview-waiting',
            'start-client','defview-ready','stop-host','finish')
    }
    if ($DefenseBinding) {
        $commands = @('ready','zone-invalid','zone-shift','start-client','zone-retained',
            'zone-place-switch','zone-activate','zone-place-inside','zone-walk-inside',
            'zone-place-fuse','zone-break','zone-place-repair','zone-repair','zone-ready',
            'zone-place-switch','zone-activate','zone-place-old','zone-walk-old',
            'end-round','start-client','zone-retained','stop-host','rehost','join-all','ready','zone-default',
            'start-client','zone-default','stop-host','finish')
    }
    if ($PvpPanel) {
        $commands=@('ready','panel-lobby','start-client','panel-pvp','panel-move','panel-pvp',
            'panel-injury-place','panel-injury-hit','panel-injured','place-attack','capture','panel-captured',
            'place-rescue','rescue','panel-rescued','protection-expired','place-attack','eliminate','panel-eliminated',
            'end-round','panel-lobby','start-host','panel-pvp','leave-client','rejoin-client','ready','panel-lobby',
            'start-client','panel-pvp','stop-host','rehost','join-all','ready','panel-lobby','start-client','panel-pvp','stop-host','finish')
    }
    if ($CctvPoseBinding) {
        $commands=@('ready','feed-default','start-client','station-place','station-enter1',
            'feed-camera1','feed-camera2','feed-camera3','feed-camera4','feed-camera5','feed-camera6','feed-camera7','feed-camera8','feed-camera9','feed-camera10','feed-shift','feed-camera1','feed-camera2','feed-camera3','feed-camera4','feed-camera5','feed-camera6','feed-camera7','feed-camera8','feed-camera9','feed-camera10',
            'feed-invalid','feed-restore','station-enter1','feed-invalid-signal','feed-restore','station-enter1','feed-camera3','station-warning1','station-exit1',
            'place-attack','capture','place-rescue','rescue','protection-expired','place-attack','eliminate',
            'feed-spectator','feed-spectator-invalid','feed-restore','feed-spectator','end-round','start-host','feed-retained',
            'leave-client','rejoin-client','ready','feed-retained','start-client','station-place','station-enter1','feed-camera2',
            'stop-host','rehost','join-all','ready','feed-retained','start-client','station-place','station-enter1','feed-camera1',
            'station-exit1','feed-restore-default','feed-default','stop-host','finish')
    }
    if ($SameSectorRadio) {
        $commands=@('ready','start-client','radio-security-place','radio-check',
            'station-enter1','feed-camera10','radio-check','station-exit1',
            'radio-mute-peer','radio-unmute-peer','radio-mute-all','radio-unmute-all',
            'radio-central-place','radio-check','radio-east-place','radio-check','radio-outside-place','radio-check',
            'target-client3','place-attack','capture','radio-life-place','radio-prison-check',
            'place-rescue','rescue','protection-expired','place-attack','eliminate','radio-life-place','radio-eliminated-check',
            'end-round','start-host','radio-central-place','radio-check','end-round','start-client','radio-security-place','radio-check',
            'leave-client','rejoin-client','ready','start-client','radio-central-place','radio-check',
            'stop-host','rehost','join-all','ready','start-client','radio-east-place','radio-check','stop-host','finish')
    }
    if ($PvpEntry) {
        $commands=@('ready','entry-invalid','start-client','entry-check','entry-map','place-attack','capture','end-round','entry-invalid',
            'start-host','entry-check','end-round','entry-start-monster2','entry-check','end-round','entry-start-monster3','entry-check',
            'leave-client','rejoin-client','ready','start-client','entry-check',
            'stop-host','rehost','join-all','ready','entry-invalid','start-host','entry-check','end-round','stop-host','finish')
    }
    if ($FloorContent) {
        $commands=@('ready','content-default','content-invalid-reset','start-client','content-snapshot','place-attack','capture',
            'content-edit-running','end-round','content-result-host','party-results','content-invalid-reset','content-retained','content-restore',
            'start-host','content-snapshot','content-remove-running','leave-client',
            'content-deny-missing','content-deny-invalid','content-deny-floor','content-deny-layout','content-restore',
            'rejoin-client','ready','content-result-left','content-retained','start-client','content-snapshot','content-edit-running',
            'end-round','content-result-host','party-results','content-restore','stop-host','content-invalid-host',
            'rehost','join-all','ready','content-default','start-host','content-snapshot','content-edit-running',
            'end-round','content-result-host','party-results','content-restore','stop-host','finish')
    }
    if ($RehostCycles -gt 0) {
        $commands=@('ready')
        for($cycle=0;$cycle -lt $RehostCycles;$cycle++) {
            $commands+=@('start-client','end-round','stop-host','rehost','join-all','ready')
        }
        $commands+=@('stop-host','finish')
    }
    if ($PartyVoice) {
        $commands=@('ready','party-place-lobby','party-lobby','party-move','party-malformed',
            'party-mute-peer3','party-unmute-peer3','party-mute-all','party-unmute-all','party-save-session',
            'start-client','party-no-party','party-round-place','party-round-free',
            'place-attack','capture','party-round-place','party-round-prisoner','place-rescue','rescue','protection-expired',
            'place-attack','eliminate','party-round-place','party-round-eliminated','end-round','party-results',
            'start-client','party-round-place','party-reject-old-round','party-reject-future-round','party-round-free',
            'leave-client','party-three','rejoin-client','ready','party-after-join',
            'stop-host','rehost','join-all','ready','party-after-rehost','party-reject-old-session','party-after-rehost',
            'start-host','party-round-place','party-round-free','end-round','party-results','stop-host','finish')
    }
    if ($CaptureBinding) {
        $commands=@('ready','cap-default','cap-invalid-reset','cap-relocate','start-client','cap-assigned',
            'station-place','station-enter1','cap-invalidate','cap-invalid-hit','cap-restore','station-capture','cap-captured',
            'place-rescue','rescue','cap-rescued','protection-expired','place-attack','eliminate','cap-eliminated','end-round','cap-retained',
            'start-host','cap-assigned','place-attack','capture','cap-captured','place-rescue','rescue','cap-rescued',
            'protection-expired','place-attack','eliminate','cap-eliminated','leave-client','rejoin-client','ready','cap-retained',
            'stop-host','rehost','join-all','ready','cap-retained','cap-default-reset','start-client','cap-assigned',
            'place-attack','capture','cap-default-captured','stop-host','finish')
    }
    if ($ClueBinding) {
        $commands=@('ready','clue-default','start-client','station-place','station-enter1','clue-camera1','clue-camera2','clue-camera3',
            'station-exit1','clue-rename','station-enter1','clue-camera1','clue-camera2','clue-camera3','station-exit1',
            'place-attack','capture','place-rescue','rescue','protection-expired','place-attack','eliminate',
            'clue-spectate-survivor','clue-spectate-monster','end-round','clue-retained','start-client',
            'leave-client','rejoin-client','ready','clue-retained','stop-host','rehost','join-all','ready','clue-retained',
            'start-client','station-place','station-enter1','clue-camera2','station-exit1','stop-host','finish')
    }
    if ($VoiceBounds) {
        $commands=@('ready','bounds-invalid-reset','bounds-comm-invalid-reset','start-client',
            'leave-client','bounds-comm-deny-admission','rejoin-client','ready','start-client','bounds-default','bounds-place','bounds-proximity','bounds-radio',
            'bounds-custom','bounds-proximity','bounds-radio','bounds-custom-restore',
            'bounds-boundaries','bounds-outside','bounds-place','bounds-shift','bounds-place','bounds-proximity','bounds-radio',
            'bounds-invalidate','bounds-denied','bounds-denied-radio','bounds-restore','bounds-place','bounds-proximity','bounds-mute','bounds-unmute',
            'bounds-comm-invalidate','bounds-denied','bounds-denied-radio','bounds-comm-restore','bounds-proximity','bounds-radio',
            'bounds-comm-unsupported','bounds-denied','bounds-denied-radio','bounds-comm-restore','bounds-proximity','bounds-radio',
            'bounds-default','bounds-place','place-attack','capture','bounds-place','bounds-proximity','place-rescue','rescue','protection-expired',
            'place-attack','eliminate','bounds-place','bounds-proximity','end-round','bounds-invalidate','bounds-comm-invalidate','bounds-party','bounds-comm-restore','bounds-restore',
            'start-client','bounds-place','bounds-proximity','stop-host','bounds-invalid-host','bounds-comm-invalid-host',
            'rehost','join-all','ready','start-host','bounds-default','bounds-place','bounds-proximity','bounds-radio','stop-host','finish')
    }
    if ($WallPresentation) {
        $commands=@('ready','wv-default','wv-invalid-reset','start-host','wall-reset','wv-check-a','wall-walk-a','wall-block-a',
            'wall-occupy','wall-queue','wv-pending','wall-clear','wv-check-b','wall-walk-b','wall-block-b','wall-return','wv-check-a',
            'wv-invalidate','wv-denied','wv-restore','wall-host-occupy','wall-queue','end-round','wall-cancelled',
            'start-client','wall-reset','wall-apply','wall-occupy','wall-queue','leave-client','rejoin-client','ready','wall-snapshot-b',
            'wv-check-b','start-host','wall-reset','stop-host','rehost','join-all','ready','wv-default','start-client','wall-reset',
            'wv-check-a','stop-host','wa-alternate','rehost','join-all','ready','start-host',
            'wa-prepare','wa-cross','wa-occupy','wa-clear','wa-drift','wa-restore','stop-host','wa-default-anchor','finish')
    }
    if ($LevelLayout) {
        $walk = @('level-place','level-main','level-north-place','level-north')
        $rear=@('level-service-place','level-service','level-archive-place','level-archive',
            'level-utility-place','level-utility','level-generator-place','level-generator')
        $facility=@();foreach($index in 0..7){$facility+=@(('facility-place-'+$index),('facility-walk-'+$index))}
        $commands = @('ready','start-client','level-audit') + $walk + $rear + $facility +
            @('bounds-annex-place','bounds-proximity','bounds-radio') +
            @('level-code-place','level-solve','level-exit-place','level-exit','end-round','start-client',
              'station-place','station-enter1','station-camera1','station-camera2','station-camera3','station-camera4','station-camera5','station-camera6','station-camera7','station-camera8','station-camera9','station-camera10','station-exit1',
              'end-round','start-host') + $walk + $rear + $facility + @('stop-host','rehost','join-all','ready','start-client','level-audit','stop-host','finish')
    }
    if ($FloorProgress) {
        $commands=@('ready','progress-guard','start-client','progress-pending','progress-hint-true','progress-place','progress-solve',
            'progress-complete','progress-repeat','progress-hint-false','progress-source-wrong','progress-source-restore','progress-slot-missing','progress-slot-restore','progress-presentation','progress-missing','progress-restore','progress-missing','progress-terminal-missing','progress-end-invalid',
            'progress-restore','progress-retained','progress-guard','start-host','progress-pending','progress-place','progress-solve',
            'progress-complete','progress-retained','leave-client','rejoin-client','ready','progress-retained',
            'start-client','progress-pending','progress-source-wrong','stop-host','progress-source-cleanup','rehost','join-all','ready','progress-pending','stop-host','finish')
    }
    if ($JourneyCard) {
        $board = @('journey-code-position','journey-solve','journey-land')
        $commands = @('ready','journey-start','security-initial','security-pickup','security-door1') + $board +
            @('security-ride','security-carried','security-deny-door','security-door1','end-round','journey-start','security-reset') + $board +
            @('security-ride','security-lost') + $board +
            @('journey-final-result','journey-start','security-reset','security-pickup') + $board +
            @('journey-ready-except-one','journey-last-rider-leaves','stop-host','finish')
    }
    if ($FieldMap) {
        # Each floor's sheet saves four check points. The carrier stands on each one with the map raised.
        $dots = @('map-dot-0','map-dot-1','map-dot-2','map-dot-3')
        $commands = @('ready','start-client','map-home','map-contest','end-round','start-client','map-home','map-pickup1','map-read','map-move') + $dots +
            @('security-pickup','place-attack','capture','map-dropped','map-pickup2','end-round','journey-start','map-home','map-pickup1',
            'journey-code-position','journey-solve','journey-land','security-ride','map-new-floor','map-pickup1','map-read') + $dots +
            @('map-carrier-leaves','stop-host','finish')
    }
    if ($LayoutChoice) {
        # The Editor runner (BackroomsPvP.Editor.LayoutChoiceFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\LayoutChoiceFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($NewFloorRound) {
        # The Editor runner (BackroomsPvP.Editor.NewFloorRoundFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\NewFloorRoundFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($NewFloorMoving) {
        # The Editor runner (BackroomsPvP.Editor.NewFloorMovingFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\NewFloorMovingFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($NewFloorFinds) {
        # The Editor runner (BackroomsPvP.Editor.NewFloorFindsFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\NewFloorFindsFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($NewFloorHand) {
        # The Editor runner (BackroomsPvP.Editor.NewFloorHandFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\NewFloorHandFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($Chase) {
        # The Editor runner (BackroomsPvP.Editor.ChaseFixture.Run) reads the same list, also on the Mac.
        $commands = @(Get-Content -LiteralPath (Join-Path $projectRoot 'Scripts\ChaseFixtureCommands.txt') | Where-Object { $_.Trim() } | ForEach-Object { $_.Trim() })
    }
    if ($NavigationTrials) {
        $commands = @('ready','trial-holding','end-round','trial-holding-alternate','end-round',
            'trial-fan','end-round','trial-fan-alternate','end-round','trial-fan-alternate-swap','end-round',
            'trial-holding','end-round','start-client','end-round','stop-host','finish')
    }
    for ($step = 0; $step -lt $commands.Count; $step++) {
        $command = $commands[$step]
        $temporary = Join-Path $resultFolder 'command.tmp'
        [IO.File]::WriteAllText($temporary, "$step|$command")
        $commandPath = Join-Path $resultFolder 'command.txt'
        $publishDeadline = [DateTime]::UtcNow.AddSeconds(5)
        do {
            try {
                # Atomic replacement; readers can briefly hold this tiny file open on Windows.
                if ([IO.File]::Exists($commandPath)) { [IO.File]::Replace($temporary, $commandPath, [NullString]::Value) }
                else { [IO.File]::Move($temporary, $commandPath) }
                break
            }
            catch [IO.IOException] {
                if ([DateTime]::UtcNow -gt $publishDeadline) { throw }
                Start-Sleep -Milliseconds 20
            }
        } while ($true)
        if ($ParticipantIdentity -and $command -eq 'identity-restart-client') {
            # The preceding leave/departed barriers proved this runner's client is offline.
            # Restart only that owned process, preserving its profile files and exact launch arguments.
            $entry = $players[1]
            $entry.Process.Kill()
            if (!$entry.Process.WaitForExit(5000)) { throw 'Owned identity fixture client did not terminate' }
            $results += 'slot=1 expected offline client process termination before relaunch'
            [IO.File]::Move($entry.Log, (Join-Path $resultFolder 'peer-1-before-restart.log'))
            $newLog = Join-Path $resultFolder 'peer-1.log'
            $newArguments = @($entry.Arguments)
            $logFlag = [Array]::IndexOf($newArguments, '-logFile')
            $newArguments[$logFlag + 1] = '"' + $newLog + '"'
            $entry.Process = Start-Process -FilePath $PlayerPath -ArgumentList $newArguments -WorkingDirectory (Split-Path -Parent $PlayerPath) -PassThru -WindowStyle Hidden
            $entry.Log = $newLog
        }
        $deadline = [DateTime]::UtcNow.AddSeconds($(if($command -eq 'finale-wait-timeout'){150}else{60}))
        do {
            Assert-Players ($command -eq 'finish')
            if ($command -eq 'await-host-loss' -and !$hostKilled -and
                (Test-Path -LiteralPath (Join-Path $resultFolder "$step-0.ok"))) {
                # Intentional crash simulation, scoped to this runner's own host Process object.
                $players[0].Process.Kill()
                if (!$players[0].Process.WaitForExit(5000)) { throw 'Fixture host did not terminate' }
                $hostKilled = $true
            }
            $waiting = @($players | Where-Object {
                !($hostKilled -and $_.Slot -eq 0) -and
                !(Test-Path -LiteralPath (Join-Path $resultFolder "$step-$($_.Slot).ok"))
            })
            if ($waiting.Count -eq 0) { break }
            if ([DateTime]::UtcNow -gt $deadline) { throw "Lifecycle command $step ($command) timed out. See $resultFolder" }
            Start-Sleep -Milliseconds 100
        } while ($true)
        Write-Output "CCTV lifecycle step=$step $command passed"
    }
    foreach ($entry in $players) {
        if (!$entry.Process.WaitForExit(10000)) { throw "Slot $($entry.Slot) did not exit" }
        $entry.Process.Refresh()
        if ($entry.Slot -eq 0 -and $commands -contains 'await-host-loss') {
            if (!$hostKilled) { throw 'Abrupt host-loss case was skipped' }
            $results += "slot=0 expected fixture host termination exit=$($entry.Process.ExitCode)"
        } else {
            if ($entry.Process.ExitCode -ne 0 -or
                !(Select-String -LiteralPath $entry.Log -SimpleMatch '[BPVP-CCTV-LIFECYCLE] PASS' -Quiet)) {
                throw "Slot $($entry.Slot) failed. See $($entry.Log)"
            }
            $results += "slot=$($entry.Slot) exit=0"
        }
    }
    Assert-Players $true
    if ($NetworkConditions) {
        foreach ($slot in 0..3) {
            $report = Join-Path $resultFolder "network-sim-$slot.txt"
            if (!(Test-Path -LiteralPath $report) -or !(Select-String -LiteralPath $report -SimpleMatch '[BPVP-NET-CONDITIONS] VERIFIED' -Quiet)) {
                throw "Slot $slot did not verify the simulated transport/delayed RTT. See $resultFolder"
            }
            $results += Get-Content -LiteralPath $report
            if ($RehostCycles -gt 0 -and ((Get-Content -LiteralPath $report -Raw) -notmatch 'drivers=(\d+)' -or [int]$Matches[1] -lt $RehostCycles+1)) {
                throw "Slot $slot did not exercise every recreated simulated driver. See $resultFolder"
            }
        }
    }
    $cases = if ($Finale) { 'wrong-repeat-code,120-second-timeout,everyone-defeated,no-speed-boost,warning-render,on-time-win,reset,disconnect-rejoin,rehost' } elseif ($Wall) { 'host-only,two-clear-passages,solid-wall,occupied-queue,round-cancel-reset,disconnect-cancel,rejoin-snapshot,rehost-cleanup' } elseif ($SpectatorPerformance) { 'rendered-host-and-client-spectators,translation,pitch,yaw,frame-pacing' } elseif ($Station) { 'station-ownership,range-and-sight,physical-audio,shared-warning,hit-release,first-person-spectating,lease-reset,rehost' } else { 'client-leave-rejoin,eliminated-host-stop-rehost,abrupt-host-loss' }
    if ($SpectatorRejoin) { $cases='survivor-continuation,retained-puzzle-and-timer,released-CCTV,profile-denial,original-identity-repeat-return,teammate-only-auto-follow,gameplay-and-voice-isolation,last-free-loss,monster-interruption,fresh-round' }
    if ($JourneyProgression) { $cases='partial-boarding,unready-survivor-departure,unanimous-elevator-ready,looping-shaft,disconnected-vote-removed,shared-voice,prisoner-return,elimination-retained,stable-monster,fresh-puzzle,stale-code,final-escape,spectator-rejoin-during-intermission,intermission-monster-interruption,four-sector-radio,junction-sign-visibility,floor-two-cctv-and-warning,floor-two-switch-fuse-repair' }
    if ($SecurityAccess) { $cases='monster-flashlight-denied,card-pickup,three-locked-shortcuts,card-gated-camera-voice,spatial-audio,limited-aim,feed-replay-denied,capture-and-disconnect-drop,reset' }
    if ($JourneyRoster) { $cases='server-only-original-identity-role-roster,missing-mapping-start-atomicity,life-state-separation,closed-result-retention,survivor-monster-departure,lobby-rejoin-does-not-resume,new-round-rebind,despawn-rehost-cleanup' }
    if ($ParticipantIdentity) { $cases = 'stable-profile-claim,four-distinct-participants,duplicate-active-denial,connection-release,rejoin-retains-participant,round-stability,rehost-clears' }
    if ($FloorProgress) { $cases = 'one-puzzle-source-contract,seven-atomic-start-guards,owner-code,untrusted-notification-payload,wrong-source-close-and-restore,single-subscription,cached-publisher-despawn-cleanup,duplicate-no-extra-award,no-clock-restart,late-result-retention,reset-rejoin-rehost' }
    if ($AutomaticWall) { $cases = 'automatic-bidirectional,client-and-host-survivor,occupied-wait,shared-cooldown,no-delayed-replay,monster-exclusion,teleport-fences,puzzle-preservation,rejoin-reset-rehost' }
    if ($InputOrdering) { $cases = 'old-duplicate-stop-aim-hold-freshness,invalid-context-no-poison,normal-movement,held-release-replay,rescue-elimination,new-round,rejoin,rehost' }
    if ($ExitBinding) { $cases = 'missing-binding-start-denied,relocated-exit,locked-no-win,owner-code,old-location-no-win,new-location-owner-walk-win,round-reset-preserves-placement,warning-parent,rehost' }
    if ($SpawnBinding) { $cases = 'default-spawns,invalid-reset-atomicity,relocated-reset,relocated-rejoin,host-start-guard,rehost-preserves-authoring,slot-reuse,fixed-heading,restore' }
    if ($RoundLifecycle) { $cases = 'invalid-reset-atomicity,host-start-end,duplicate-start-end,client-denial,disconnect-rejoin,reason-context-retention,rehost' }
    if ($VoiceContinuity) { $cases = 'unrelated-proximity-radio-stream-continuity,malformed-floor-profile-atomicity,old-source-rejected,fresh-radio,speaker-mute-scope,recipient-context-fence,capture-rescue-elimination,round-rehost' }
    if ($DefensePresentation) { $cases = 'waiting-ready-active-broken-repaired,geometry-label-color-snapshots,body-renders,round-reset,rehost-cleanup' }
    if ($DefenseBinding) { $cases = 'missing-area-reset-atomicity,shared-authored-placement,owner-switch,relocated-monster-slow-survivor-normal,owner-fuse-repair,old-region-normal,round-reset,rehost' }
    if ($PvpPanel) { $cases='own-status-and-mute-identity,other-details-hidden,lobby-round-results,room-change,injury-capture-rescue-elimination,role-swap,rejoin,rehost' }
    if ($CctvPoseBinding) { $cases='legacy-and-authored-poses,translated-rotated-renamed-set,actual-owner-view,rendered-redaction,invalid-whole-set-no-fallback,station-release,independent-masked-spectating,warning,round-rejoin-rehost' }
    if ($PartyVoice) { $cases='all-joined-party,2D-playback,no-self-echo,movement-continuity,malformed-state-atomicity,mute,existing-round-permissions,prisoner-eliminated-results,old-future-round-and-session-fences,partial-roster,rejoin,rehost,host-client-role-swap' }
    if ($CaptureBinding) { $cases='default-and-relocated-anchors,invalid-reset-atomicity,station-capture-denial,owner-capture-rescue-elimination,marker-model,host-client-role-swap,rejoin-rehost,restored-default' }
    if ($ClueBinding) { $cases='explicit-private-root,old-name-decoy,renamed-root-GPU-redaction,station-and-spectator,layer-shadow-ownership,rejoin-rehost' }
    if ($VoiceBounds) { $cases='authored-server-footprint,saved-communication-asset,exact-boundaries,outside-unassigned,server-only-relocation,missing-unsupported-topology-denial,party-sharing,role-life-mute,failed-reset-host,invalid-admission,rejoin-rehost' }
    if ($WallPresentation) { $cases='owned-prefab,original-GPU-render,exact-solid-geometry,occupied-queue,both-passages,invalid-reset-shift,round-cancel,rejoin-rehost-cleanup,translated-rotated-anchor' }
    if ($RehostCycles -gt 0) { $cases="repeated-start-end-stop-rehost-join; cycles=$RehostCycles; no automatic join retry or timeout change" }
    if ($SameSectorRadio) { $cases='same-sector-only,three-sectors,long-range,adjacent-and-nonadjacent-denial,station-physical-radio,speaker-and-listener-mute,monster-denied,prisoner-allowed,eliminated-denied,outside-denied,host-client-role-swap,round-rejoin-rehost' }
    if ($PvpEntry) { $cases='accepted-roster-role-spawns,all-four-monster-identities,healthy-reset,prisoner-reset,invalid-start-atomicity,unchanged-admission,round-rejoin-rehost' }
    if ($FloorContent) { $cases='explicit-current-identity,malformed-missing-unsupported-start-atomicity,immutable-running-and-completed-identity,actual-admission-denial-no-slot-loss,host-start-guard,capture-reset,host-client-role-swap,round-rejoin-rehost' }
    if ($LevelLayout) { $cases='integrated-world-devices,client-owned-survivor-and-monster-main-service-and-eight-facility-walks,two-holding-approaches,replicated-location-profiles,rear-proximity-radio,no-rear-wall-trigger,relocated-code-and-CCTV,physical-exit,three-private-feeds,rendered-level,rehost' }
    if ($FieldMap) { $cases='single-owner-map,carrier-marker,printed-walls-and-dot-at-eight-check-points,capture-drop-both,recovery,floor-local-reset' }
    if ($JourneyCard) { $cases='elevator-carrier-retained,arrival-lock-reset,owner-unlock,left-behind-unavailable,journey-restart,carrier-departure' }
    if ($Chase) { $cases = 'chase-rules-in-four-players' }
    if ($LayoutChoice) { $cases = 'layout-round-start,layout-round-end,base-round,monster-departure,journey-after-layout' }
    if ($NewFloorRound) { $cases = 'no-wall-no-panel,new-map,no-card-no-code,host-jumps,doorways,cameras-station,slow-zone,capture-rescue,spectator-return,host-ends,base-round-wall-and-panel' }
    if ($NewFloorMoving) { $cases = 'locked-gates-keys-breaking-crouch-and-jump' }
    if ($NewFloorFinds) { $cases = 'finds-belt-drink-bandage-wedge-stun-gun-and-monster-speed' }
    if ($NewFloorHand) { $cases = 'survivor-bar-mouse-wheel-and-thing-in-the-hand' }
    if ($NavigationTrials) { $cases = 'four-peer-trial-placement,capture,guard-position,reverse-route,monster-swap,repeat,ordinary-round' }
    $results += "PASS commands=$($commands.Count) cases=$cases"
    if ($AutomaticWall) { $results += 'Automatic wall: client/host survivors, both directions, pending occupancy, cooldown/ignored crossings, monster exclusion, teleport fences, puzzle preservation, reset/rejoin/rehost.' }
    $results | Write-Output
    Write-Output "Evidence folder: $resultFolder"
    $taskRunnerOutcome = 'Passed'
}
catch {
    $taskRunnerOutcome = 'Failed'
    $taskRunnerFailure = $_.Exception.Message
    throw
}
finally {
    foreach ($entry in $players) {
        if (!$entry.Process.HasExited) { $entry.Process.Kill(); $entry.Process.WaitForExit(5000) | Out-Null }
        $entry.Process.Dispose()
    }
    $results | Set-Content -LiteralPath (Join-Path $resultFolder 'results.txt') -Encoding UTF8
    try {
        $taskEvidencePath = Join-Path $resultFolder 'join-evidence.json'
        & (Join-Path $PSScriptRoot 'Read-LifecycleEvidence.ps1') -EvidenceFolder $resultFolder `
            -RunnerOutcome $taskRunnerOutcome -RunnerFailure $taskRunnerFailure -OutputPath $taskEvidencePath | Out-Null
        Write-Output "Diagnostic snapshot: $taskEvidencePath"
    }
    catch { Write-Warning "Could not write the diagnostic snapshot: $($_.Exception.Message)" }
}
