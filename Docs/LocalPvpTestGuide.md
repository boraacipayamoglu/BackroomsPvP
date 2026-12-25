# Run local PvP tests from the Editor

The local launcher opens the three clients needed to join your Editor host. It works in the Windows Editor and in the Mac Editor (Apple Silicon). At 4/4, choose **Start PvP test** or **Start two-floor journey**. Both assign roles randomly. [Journey test guide](JourneyTestGuide.md)

Use **BackroomsPvP > Open Room Greybox** to open the saved level. **Local PvP** contains the launch, stop and network simulation controls. Development diagnostics are under **Checks**.

The launcher automatically assigns saved LAN profiles Local 1, 2 and 3. Keep your profile when reconnecting. Manually opened clients on the same PC need different selections. One Editor host and one standalone client may both use Default. Use the saved profile with **Join** to return as a spectator. [Spectator rejoin guide](SpectatorRejoinGuide.md)

1. Open **Room Greybox**, enter Play mode and click **Host PvP**. Wait for the lobby to show **1/4**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. The clients open and automatically join **127.0.0.1** using your host's current UDP port. You do not need to enter the address in each window.
3. Once the Editor shows **4/4**, click **Start PvP test**. Use Alt+Tab and Esc to switch between players. The first world click captures the pointer; a separate click attacks.
4. Choose **Local PvP > Stop Launched Clients** to close these three clients. They also close when Play mode ends, scripts reload or the Editor exits. The launcher does not close the Editor or game windows it did not launch.

In a round, the host has test keys that jump to the places a round uses (**1** to **8** and **0**: seat, switch, slow zone, fuse, Holding, paper map, exit, next camera, start). On the new Floor 1 there are three more: **9** goes through the places of the stone puzzle, **P** shows its answer, and **L** puts the host and a friend at the two ends of a pipe. The host's panel lists them. See the [Floor 1 test guide](FloorOneTestGuide.md#the-new-floor-in-the-game-steps-1b-to-3).

The launcher requires an otherwise empty PvP lobby; it will refuse a second batch if clients are already present or still starting. Manually opened clients can still join normally.

## On a Mac

1. In Edit mode, choose **BackroomsPvP > Build Mac Room Test**. The first build takes the longest. It writes `Builds/RoomsMac/BackroomsPvP.app` and its receipt.
2. Follow the four steps above. Use Cmd+Tab and Esc to switch between players.

Build the client on the Mac itself. Git does not carry builds between the computers, and macOS can block an app that was copied from Windows. If macOS asks for **Microphone** access, allow it only when you want to test voice. If it asks for **Local Network** access, allow it when another computer joins. The four players on one Mac use `127.0.0.1`.

## Limit the frame rate

Every game window draws as many frames as it can. Four windows together take most of the computer's power. With four windows open, Bora's MacBook drew 81 W without the limit and 22 W with it. The button **Limit to 120 FPS** at the top of the top-left panel turns the limit on.

1. Click **Limit to 120 FPS: OFF** in any game window. In a round, press **Esc** first to release the mouse.
2. The button reads **ON**. Within a second, every game window on this computer stays near 120 FPS, the Editor's Game view included. The bottom-left panel says **limited to 120 FPS**. In a round that panel is one short row, so that the row of keys above it can be read, and says **limit**.
3. Click the button again to turn the limit off.

The computer remembers the choice, so the next windows start with it. It counts for this computer only: each player on the LAN has their own. The new Floor 1's test floor shows no button, but it follows the choice too. Automated tests ignore it.

## When a client needs rebuilding

If the saved scene or its meshes change after a build, **Launch 3 Local Clients** shows which file changed. Choose **Stop Play and build** to update the client for the computer you are using. When the build finishes, enter Play mode, click **Host PvP**, and launch the clients again. **Stay in Play** keeps the current session open.

On Windows you can also choose **BackroomsPvP > Build Windows Room Test** in Edit mode. The build writes `Builds/Rooms/BackroomsPvP.build.json`. Keep it with the client when copying a build. The launcher uses this receipt to check the Unity version, room protocol, saved gameplay inputs, and both gameplay libraries.

Launch logs go to ignored `TestResults/EditorClients`. Only the processes started by this launcher are tracked for cleanup. The helper intentionally uses three real clients rather than AI or virtual players.

## Automated validation

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-EditorClients.ps1
```

These batch commands need the project closed in the Editor, or an isolated validation copy. The check runs twenty-two cases against the actual receipt/binary, including stale source/protocol/Unity/hash, malformed/missing data and an actual temporary file change. It also detects a corrupt/missing rules DLL using a receipt-only copy; installed clients are not modified. The last case names any material, also one inside an `.asset` file, that Unity would save again on this computer because of color rounding. On the Mac it also names any that Windows would save again. Change that material's color slightly until the check passes on Windows and on the Mac. It runs in a fresh Editor session after build callbacks restore temporary settings. The launcher smoke uses the same executable/argument/process path for three clients, plus a standalone test host, and checks the real twelve-phase lobby/role/movement/permission/reconnect/restart fixture. Two additional fixture-owned processes check that cleanup stops a managed client while leaving an untracked sentinel alive; the fixture then closes its sentinel itself.

Bora accepted the Launch 3 Local Clients button with the Editor host on Windows on 2026-10-24 and on the Mac on 2026-12-15. That reported UI result is separate from the automated compilation, receipt and process-cleanup checks. Results are recorded in `Verification/LocalPvpLauncherEvidence.txt`.

The Mac commands for the same two checks are in the "Working on Mac" section of [CLAUDE.md](../CLAUDE.md).

## Lobby voice

In the PvP lobby/results, explicitly enable a microphone and hold **V** to talk to everyone, including with the menu open. Active rounds keep existing restrictions. [LobbyVoiceGuide.md](LobbyVoiceGuide.md) explains the pending listening check.

## Optional network simulation

Before hosting, **Local PvP > Simulate Network (100 ms, 20 jitter, 1% loss)** enables the development preset. The normal Launch 3 Local Clients button gives those clients the matching flag. Toggling is blocked while a transport is listening/shutting down; exiting Play mode returns it to off. A NET SIM label replaces the focus line in the FPS panel while enabled. The preset adds a 100 ms send delay, 20 ms of jitter and 1% send loss on each process.
