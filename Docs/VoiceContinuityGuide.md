# Voice continuity and the next listening check

## Voice across floors

Round voice uses the floor/layout identity, its journey position, and the communication graph. Changing the room or acoustic membership, changing radio links, or moving to another journey floor produces a different voice context. The order of graph entries and the direction used to author an undirected link do not affect its identity.

The host rejects uploads from an old context. Clients reject old forwarded frames and clear playback and captured-audio buffers on a context change. Shared intermission voice uses a separate party context. The journey fixture first plays Floor 1 audio, then replays the old topology on Floor 2 using Floor 2's current stamp and voice revision, before checking fresh Floor 2 audio.

Use the current **FOUR-SECTORS-v59** room build or **LIGHT-v14** arena build with matching clients. The automated checks use synthetic audio. Live listening is a separate check. [Floor voice evidence](Verification/VoiceFloorEvidence.txt)

## Earlier continuity checkpoint

Current room protocol: **FACILITY-v42**; original arena: **LIGHT-v11**. Matching local Windows builds are supplied. Steam, a new codec and Mac packaging are outside this slice. Earlier microphone setup acceptance remains recorded; the updated end-to-end voice path needs the short listening check below.

## What changed

Each participant now has a server-assigned minimum revision for their current role/life/room/acoustic/run context. A full state update still has a global revision, but an update about C no longer clears A and B's unchanged streams. Changing a sender clears that sender's streams; changing the local listener clears all of that listener's streams. Disconnects remove the departed speaker. Round boundaries, shutdown and global mute still clear all relevant audio. Muting one speaker clears only that speaker.

The server accepts upstream audio only between that sender's minimum context revision and the current revision, then applies the unchanged current role/life/acoustic/distance/radio policy, sequence gate and rate limit. Former-context frames and client-claimed future revisions are rejected.

Downstream frames must come from NGO's server connection and name known participants. They must satisfy both observed endpoint minima. A newer frame from the server may arrive before its separate state message; it can be accepted for known unchanged endpoints because the server already evaluated its current recipient policy. Requiring the client's global revision to equal that frame would reintroduce gaps in unrelated conversations. After a changed endpoint's state arrives, its old frames are rejected and queued audio is flushed. This is the existing trusted friend-host model, not encrypted voice, platform authentication or protection from a malicious host. Audio already delivered to hardware cannot be revoked.

State parsing validates the complete replacement before changing live profiles. Old/duplicate state snapshots, malformed counts, duplicate participants and invalid revision/context values are ignored. PCM format, microphone capture controls, explicit enable, background capture stop, proximity/radio rules, station physical listening and eliminated-player restrictions stay as before. No microphone is auto-enabled.

## Automated checks

```powershell
.\Scripts\Test-VoiceContinuity.ps1
.\Scripts\Test-VoiceContinuity.ps1 -NetworkConditions -Port 8111
```

The opt-in four-process fixture uses silent generated PCM, never microphones. It checks unchanged stream identity and ongoing packet delivery while a third participant changes room or is captured/rescued/eliminated. It separately exercises same-room proximity and adjacent-room radio; radio in the same room remains disallowed. It also tests a partially malformed state update, old-source rejection, old-recipient rejection, scoped mute/unmute, new-context recovery, round restart and rehost. Pure revision checks cover both endpoint fences, client-future rejection and serial wrap. Selected results/failed attempts and limits are in [verification](Verification/VoiceContinuityEvidence.txt).

These checks verify transport, authorization and buffer lifecycle. They do not establish the sound of your actual microphone, output device, clipping or perceived interruptions.

## Pending short listening check — one Windows PC

No second computer, download or new Mac build is required. Use headphones so the local playback does not feed back into the microphone. Use ordinary **Host**, which permits this two-player diagnostic check.

1. In Unity, exit Play mode, choose **BackroomsPvP > Open Room Greybox**, enter Play and click **Host**. Open the supplied local `Builds/Rooms/BackroomsPvP.exe` from this project folder and join `127.0.0.1`. Keep both players near their Room 1 spawns. Enable the microphone only in the Editor; leave the standalone client's mic off.
2. Return to the Editor, click **Enable microphone**, then click the game world to capture the pointer. Hold **V** and speak. You should hear your voice from the standalone client with no severe clipping, delay or repeated dropouts. Release V; playback should stop. The meter alone is not sufficient.
3. Release the pointer with Escape and move the standalone client through the doorway into Room 2. Return to the Editor and **enable the microphone again**: changing application focus deliberately stops capture. Click the world. V should no longer reach that client; **B** should transmit to the adjacent room.
4. Check the client's listening mute, then unmute it. After each application switch, re-enable the Editor microphone before speaking. Muted playback should be silent; unmuted B speech should resume normally. Stop both sessions when done.

Report whether nearby V, adjacent-room B and mute/unmute sound normal, plus any clipping/dropouts. A fresh two-computer voice quality/latency check can follow when planned; the earlier Windows–Mac acceptance does not certify this updated protocol. Four-friend balance and the previously deferred gameplay feel checks remain separate.

This listening acceptance remains pending. Bora explicitly directed on 2026-10-26 to continue work even when a manual check is needed, so it is no longer a stop/approval gate. Preserve its status and the separate audio-quality uncertainty while progressing through resolved work. It does not mark pending gameplay tests complete or require testing every nonmultiplayer feature on two computers.
