# Fixed-room prototype test

**Current FACILITY-v42 layout:** The original three-room geometry is now the southern entrance to the larger facility. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Updated 2026-10-21.

The current room is SERVICE-LOOP-v41 and retains the E panel and accepted host smoothing. The first doorway now contains one shifting panel: use its open half (north/ROOM sign side in A, south/symbol side in B). See `ShiftingWallTestGuide.md` for the host button and waiting behavior. The room/area walkthrough below still uses those same doorway boundary planes; historical ROOMS-v4 evidence remains separate.

This slice adds three connected rooms and automatic voice locations. It is still a technical prototype with neutral avatars, not a playable four-player match. There are no puzzles, assigned gameplay roles, capture/rescue, exit or elevator systems yet.

The user reported that the room test works on 2026-10-21, with the host feeling less smooth than the joining client in two standalone windows on one PC. FPS has not been measured. The walkthrough below remains available for repetition; see `Progress.md` for the acceptance scope and ongoing smoothness investigation.

## Quick check on one Windows PC

1. Open the supplied room-test build's `BackroomsPvP.exe` and click **Host**. Keep all files in the extracted build folder together.
2. Click inside the world, away from the panels. Use WASD and the mouse. You start in **Room 1**, facing toward the two connecting doorways.
3. Walk through the first doorway. The voice panel should change from **Room 1 / Area 1** to **Room 2 / Area 2**. Walk through the next doorway: it should show **Room 3 / Area 3**.
4. Walk back through both doorways. The labels should return to 2 and then 1. Walk toward a solid partition beside a doorway: it should block you. Use the doorway to cross.
5. Press **Esc**, click **Disconnect / Stop host**, then **Host** again. Your new player should start in Room 1. F still toggles the existing flashlight; lighting redesign remains deferred.

This is the only manual acceptance check requested for the layout. No microphone, second computer or Mac build is needed. Report a wrong label, blocked doorway, gap in the floor/wall, or awkward navigation if you find one.

## What the rooms do to voice

The host determines each player's room from the position it simulates. You no longer click Room/Area buttons in this scene. The host can still change the diagnostic role/life profile for testing; that is not actual monster/survivor assignment.

| Players' locations | V proximity | B radio |
| --- | --- | --- |
| Same room, within 8 units | Allowed | Blocked: use proximity |
| Same room, more than 8 units apart | Blocked | Blocked |
| Rooms 1 and 2, or 2 and 3 | Blocked | Allowed |
| Rooms 1 and 3 | Blocked | Blocked |
| Outside the assigned map | Blocked | Blocked |

Existing role/life restrictions still apply. For example, the monster can hear permitted nearby survivor speech but cannot transmit or receive radio. Eliminated players have no normal voice access.

Each room is provisionally one acoustic area. Crossing the doorway's center plane switches area immediately, even though the door is open. This is a deliberate simple boundary rule, not realistic sound through walls or doors. It uses the player's feet position; briefly straddling a doorway still assigns exactly one room. A room change clears queued voice and rejects packets using the old room-state revision, so a short audio interruption at the boundary is possible.

## Optional two-window observation

Open the same room build twice on your PC: click **Host** in A, then **Join** in B with **Host IPv4 127.0.0.1** and **UDP port 7777**. Each window represents a different player. Press Esc and Alt+Tab to switch; click the world to control the selected player. Walk B into another room and check that both windows' player lists agree on B's room. The automated test covers room replication and routed synthetic audio; repeating that test manually is optional. Actual microphone conversation needs a suitable separate input setup and is not requested for this step.

Both peers must use **BackroomsPvP-LAN-ROOMS-v4**. Older LIGHT-v3 and VOICE-v2 builds belong to different test scenes and cannot join it. No new Mac build was requested or produced.

## Unity Editor and repeatable commands

1. Open this project with **Unity 6000.6.6f1** and allow compilation/imports to finish.
2. Choose **BackroomsPvP > Open Room Greybox** and enter Play mode.
3. Click **Host** and follow the quick check above. No Inspector assignments are required.
4. Exit Play mode before choosing **BackroomsPvP > Build Windows Room Test** to produce `Builds/Rooms/BackroomsPvP.exe`.

The scene is saved at `Assets/BackroomsPvP/Scenes/RoomGreybox.unity`. The old **Open LAN Test Scene** menu still opens the original diagnostic scene. Room geometry and assignment bounds are fixed in this prototype; moving walls in the Editor requires corresponding code changes in `RoomLayout` and geometry checks. The builder preserves an existing scene rather than overwriting scene edits.

From the repository root, with the Editor closed:

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-Prototype.ps1 -Suite Rooms
```

The room suite runs two game processes with synthetic input and audio, using port 7790. It does not enable microphones. Both logs in `TestResults` must contain `[BPVP-ROOM-SMOKE] PASS phases=10`, and both processes must exit 0. It also writes direct scene renders to `TestResults/rooms-renders`. The render images contain no game UI.

The ten phases check same-room proximity, acoustic separation at a doorway, radio 1-2, blocked radio 1-3, radio 2-3, walking through a doorway, partition collision and ignored room overrides, invalid/outside locations, reconnect state, and restored proximity. Shutdown must clear profiles. Editor checks cover exact boundaries, nonfinite/outside positions, all four spawn locations, door openings and solid walls; existing voice policy/audio checks run during the build.

The original-scene regression commands remain `Build-Windows.ps1 -Scene Lan` and `Test-Prototype.ps1 -Suite All`. Do not run those old movement/voice fixtures against the room build: they intentionally manipulate diagnostic locations in the original open arena.

See `Progress.md` and `Verification/RoomTestEvidence.txt` for recorded results. Automated success does not claim a human walkthrough, microphone hearing, four-player gameplay or physical Windows/Mac acceptance of this new scene.
