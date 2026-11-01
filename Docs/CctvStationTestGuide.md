# Survivor station and first-person spectating

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current continuous labyrinth, neutral labels and server-selected red camera blink: [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). The yellow warning remains separate.

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Current room protocol: **LABYRINTH-CCTV-v47**. Original arena: **LIGHT-v12**. Matching local Windows players and the room receipt are supplied for the Editor launcher. The station is created at runtime; no Inspector setup or scene regeneration is needed.

## Station check in the Editor and local clients

1. Open **Room Greybox**, enter Play mode and choose **Host PvP**. At 1/4 choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**, then start at 4/4.
2. As a healthy or injured survivor, go to the blue **CCTV STATION** in **Security** on its west wall; the symbol board is now in the separate Records room. Click the world, face the monitor within **2.5 m**, then press **E**.
3. Select cameras with **1–9, then 0 for camera 10** or the buttons. The survivor stays at the console and cannot walk or use puzzle/rescue controls while viewing. Other players still see and can attack their body. Another survivor cannot take the occupied station.
4. Enable your microphone explicitly if needed. Hold **V** for nearby voice or **B** for radio while viewing; your voice and hearing use the physical station position, rather than the remote feed. There is one active local listener. The normal microphone focus-loss rule still applies.
5. Press **R** or the warning button. The selected feed's yellow bulb flashes for **three seconds**; the **45-second team cooldown** survives leaving the station and another survivor using it. Both clue boards and the terminal remain hidden from feeds.
6. Press **E**, **Esc**, or **Leave station**. The normal camera, field of view, listener and controls return. Repeat with another survivor. A successful hit releases the station immediately; injury, capture, disconnect and round end must not strand the operator or leave the console occupied.

The basic console requires no card. Security-card access, remote doors and traps are recorded in `DeferredFeatures.md` for later.

## Eliminated-player spectating

1. Keep another survivor free so the round continues. Capture a survivor once, rescue with a two-second E hold, wait for three-second protection, then capture again to eliminate them.
2. Their screen follows another character's **physical eye position and replicated look**. Use **left/right mouse buttons** outside the UI, **left/right arrows**, **Previous/Next**, or the player-list buttons to watch a survivor or the monster. Imprisoned survivors are also valid targets; eliminated/disconnected players are skipped.
3. Check that the watched capsule is hidden only on the spectator's screen, avoiding a view inside its mesh. Changing targets, ending the round or disconnecting restores the previous rendering flags.
4. The eliminated player cannot use CCTV cameras, enter/leave the station, trigger warning lamps, move or use normal voice/radio. Normal game audio is muted and puzzle displays/location diagnostics stay hidden. Following a station operator shows their physical viewpoint; station controls remain with that operator.
5. End/restart the round and stop/rehost once. Normal camera/audio and healthy life states return; the console is available again. A target becoming unavailable selects another valid target automatically.

Use one PC with local clients. Bora already accepted the earlier microphone setup, launcher, electrical defense, fixed CCTV views and lamp behavior. Bora generally accepted station/spectator functionality on 2026-10-25, then reported spectator stutter and the console blocking the symbols. Bora subsequently reported all supplied tests passed, explicitly accepting walls and spectator smoothness. See [SpectatorViewTestGuide.md](SpectatorViewTestGuide.md) for repeat steps. This general functional acceptance is not a quantitative physical audio or four-human balance measurement.

## Automated validation

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-CctvStation.ps1
.\Scripts\Test-Cctv.ps1
.\Scripts\Test-CctvLifecycle.ps1
```

Run batch builds with the project closed or an isolated validation copy. The station suite checks real owner requests, distance/sight, exclusive use, body immobility, listener position, shared warning cooldown, hit/capture release, stale lease rejection, survivor/monster first-person targets, synthetic physical-location voice, new-round and rehost cleanup. It produces actual station feed/redaction renders and spectator images. `Test-Cctv.ps1` observes capture states and spectator cleanup; the lifecycle suite covers eliminated-player disconnect/rejoin, host stop/rehost and abrupt host loss. Tests use silent PCM and do not open a microphone or add AI players.

The ten-feed placement table and current verification are in [CctvCoverageGuide.md](CctvCoverageGuide.md). Earlier three-view acceptance remains historical; new human coverage usefulness is pending.
