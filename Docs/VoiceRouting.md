# First voice routing slice

Current voice behavior is in [CurrentRules.md](CurrentRules.md) and [LobbyVoiceGuide.md](LobbyVoiceGuide.md). PvP lobby/results now allow all joined participants to use opt-in V; active rounds retain the restrictions below. This dated first-slice record preserves historical evidence and is not the current wire/life/UI specification. Current packet/context verification is in [PartyVoiceEvidence.txt](Verification/PartyVoiceEvidence.txt).

Updated 2026-10-21. The user confirmed the Windows-Mac connection, ownership, movement and reconnect/rehost checks passed, then approved the rules below for the prototype. The physical voice-routing, mute and repeat checklist was accepted on 2026-10-20; see `VoiceAcceptance.md`. Four-player gameplay remains one human monster and three survivors.

## Approved prototype permissions

| Sender | Proximity recipients | Radio recipients |
| --- | --- | --- |
| Free/living survivor | Free or imprisoned survivors, and the monster, in the same acoustic area and within range | Free or imprisoned survivors in an adjacent numbered room |
| Imprisoned survivor | Same as a free survivor | Same as a free survivor |
| Eliminated survivor | None | None |
| Monster | None; the monster can listen to nearby survivor speech | None; the monster cannot receive radio either |

Eliminated survivors receive neither normal channel. Injured survivors remain living/free for voice purposes; injury gameplay is not implemented. Radio links are `1 <-> 2 <-> 3`, with no direct `1 <-> 3` link. The filter does not automatically forward a room-1 packet through room 2 to room 3. A room-2 player can speak independently to their adjacent rooms.

Same-room speech uses proximity in this first slice; the radio filter accepts adjacent rooms only. Local microphone loopback is excluded. Self, unknown role/life/channel, invalid radio rooms, unassigned acoustic areas and invalid numeric proximity inputs are rejected.

## Provisional technical settings

- Proximity range defaults to **8 Unity units** and can be supplied to the policy call. This is a test value, not a settled gameplay balance value.
- Proximity uses full 3D distance, including the exact range boundary, plus equality of nonnegative acoustic-area IDs. Different acoustic areas block proximity even at short range. The original test scene uses manually selected areas. The Room Greybox scene assigns one acoustic area per room from server position; crossing a doorway center plane changes it. This is not a wall-occlusion simulation.
- Radio requires room IDs 1, 2 or 3 with an absolute difference of 1. Physical distance and acoustic-area IDs do not restrict radio.
- These rules apply to normal speech only. Explicit microphone activation, push-to-talk and local listening preferences additionally restrict capture/transmission/playback.

## Implementation boundary

`Assets/BackroomsPvP/Runtime/VoiceRoutingPolicy.cs` contains the participant snapshot and stateless `CanReceive` filter. `LanVoice.cs` applies it on the host for every audio chunk before sending to each permitted recipient, including the host listener. The speaker ID comes from the NGO connection; position comes from the server-simulated player. Role/life values remain host-only diagnostics. Room/area values are manual in the original test scene, and derived automatically from server position in Room Greybox. Its room refresh runs before packet routing as well as each frame; manual room arguments are ignored in that scene. Missing/unspawned or outside players get room 0 and area -1, which block normal voice. These controls do not implement gameplay roles or capture systems.

`LanVoiceInput.cs` captures only after **Enable microphone**. V sends proximity and B sends radio while the application is focused and the pointer captured. Changing to a forbidden sender profile, disconnecting, losing focus or disabling the mic stops capture. Re-enable it after returning. B takes priority when both keys are held. No microphone samples are stored in files; capture uses a one-second volatile ring and playback a bounded 250 ms ring with 60 ms initial buffering. There is no voice replay/deception feature.

For this LAN test, Unity Microphone captures and resamples to **16 kHz mono PCM16, 20 ms / 640-byte frames**. NGO named messages carry unreliable audio. No new package, Steam account or cloud voice service is needed. PCM uses about 32 kB/s payload per continuously transmitting player before recipient fan-out and network overhead. This is a prototype format; compression, echo cancellation, noise suppression and Internet quality remain future decisions.

The host checks payload size, channel, connection/profile, state revision, packet sequence and a 50-frame/s token bucket with a six-frame burst allowance. Clients accept playback messages only from the server. Profile changes reliably advance a revision and clear queued playback; old-revision chunks are discarded. Local mute clears queued playback but permitted packets may still arrive. The host is trusted: restricted client speech necessarily reaches the host relay, even when its local player is not an allowed listener. This is not protection against a modified host or LAN packet interception.

`VoiceAudioBuffer.cs` and `VoicePlayback.cs` feed the audio callback at the output device's rate. Proximity is spatialized at the speaker, while radio is nonspatial. Audio already accepted before movement crossed the distance boundary may finish within the short playback queue; profile changes and local mutes explicitly flush it. In Room Greybox, crossing an acoustic boundary also advances the state revision and flushes queued playback. The change reaches remote peers over the network, so this does not claim instantaneous acoustic isolation or zero transition latency. Walls inside a room do not independently block speech.

The physically accepted voice builds use `BackroomsPvP-LAN-VOICE-v2`; the original scene with flashlight uses LIGHT-v3, and the new automatic-room scene uses ROOMS-v4. Only matching scenes/builds can connect. See `VoiceTestGuide.md` for physical Windows/Mac microphone acceptance and `Progress.md` for actual execution evidence. [Unity Microphone.Start](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Microphone.Start.html) and [macOS microphone purpose setting](https://docs.unity3d.com/6000.6/Documentation/Manual/PlayerSettings-macOS.html), checked 2026-10-19. NGO named-message framing was also verified against the installed 2.13.3 package source.

## Repeat the policy checks in Unity

1. Open the existing project with **Unity 6000.6.6f1** and wait for compilation.
2. Open **Window > General > Console**.
3. Choose **BackroomsPvP > Checks > Run Voice Routing Policy Checks**. No scene or Inspector changes are needed.
4. The Console must show `[BPVP-VOICE-POLICY] PASS checks=165`. A failure throws an error with the scenario name and expected/actual result. These are Editor checks of the permission rules, not microphone or two-computer audio tests.

The checks use an explicit role/life permission matrix, all room pairs, proximity boundaries, separate acoustic areas, self exclusion, malformed state, configurable range and nonfinite/overflowing numbers. The runner is `Assets/BackroomsPvP/Editor/VoiceRoutingChecks.cs`; it can also run using `-executeMethod BackroomsPvP.Editor.VoiceRoutingChecks.Run` in Unity batch mode. Actual execution results belong in `Progress.md`.

## Next small step

The basic Windows/Mac voice checklist is accepted based on the user's report. Device-switching, permission-denial recovery, focus-loss handling and measured quality/latency remain supplemental checks, not claimed results. The flashlight F toggle has been accepted, and the new ROOMS-v4 scene now assigns rooms automatically; see `RoomTestGuide.md` for its one-instance navigation check. The accepted VOICE-v2 builds remain unchanged; their packaged guides retain the original handoff status. A new Mac build is deferred until a Mac test is planned.
