# Wall-panel interaction test

Updated 2026-10-21. One Windows PC is enough. The user accepted this panel check. The current scene now uses CODE-v6 and adds a separate Room 3 terminal; see `CodeTerminalTestGuide.md`. INTERACT-v5 references below identify the historical panel build.

This is the first small interaction step toward the room puzzle. It adds one test panel, not puzzle codes, assigned roles, an exit or a playable PvP round. Host smoothing stays ON by default following your acceptance.

## Quick manual check

1. In Unity, choose **BackroomsPvP > Open Room Greybox**, wait for compilation, press **Play**, then click **Host**. If Unity asks to add the scene to Scenes in Build, click **Yes**. Check that the top-left controls include **INTERACT-v5**. No download or standalone build is needed for this check.
2. Click in the world to capture the mouse. In **Room 1**, find the blue **TEST PANEL** beside the first doorway, on the partition facing Room 1. Move within about two metres and aim the centre crosshair at the panel.
3. The prompt should say **E: turn test panel ON**. Press **E** once. The indicator should turn green and the panel text should say **ON**. Release E and press it again: the indicator turns red and the text says **OFF**. Holding E should not repeatedly switch it.
4. Step back until the prompt disappears, or turn away. E should have no effect. From Room 2, the partition should prevent using the panel through the wall.
5. Leave the panel ON, press Esc, stop the host, then host again. It should start OFF. No microphone or Mac build is needed. Report any missing prompt, failed press, unexpected wall interaction or incorrect reset.

For an optional multiplayer check, open a second copy of this same build, join `127.0.0.1` on port `7777`, and watch the same panel from both players. Either player can operate it; both should see the same final state. Joining or reconnecting while it is ON should show ON. These are neutral test avatars: role/life restrictions for real puzzle terminals remain future gameplay rules.

This room build uses **INTERACT-v5** because a networked scene object was added. Older ROOMS-v4 / VIEW-v1 builds cannot join it. Use the new build in both local windows. The original open arena remains LIGHT-v3.

## Behavior and verification limits

- The host owns the indicator state. A request identifies a network object and aim direction; its eye position comes from the server's player position. A ray must hit that panel first within **2.5 units**. Walls and other colliders can block it.
- The host rejects invalid aim values, wrong target types and non-owner requests, and allows at most one interaction per player every **0.35 seconds**. Very rapid presses can therefore be ignored. Each accepted press toggles once; two players pressing together may leave the final state unchanged after two accepted toggles.
- The local prompt uses the rendered camera. Near the exact reach boundary, moving away while pressing may produce a prompt just before the host rejects the request. Step closer for a clear test.
- Every new hosted session starts OFF. Disconnecting a client does not reset the shared panel. Only the temporary test indicator changes; there are no puzzle permissions, rounds, rewards or win conditions yet.

## Unity Editor actions

1. Open the project in Unity **6000.6.6f1** and let scripts compile.
2. Choose **BackroomsPvP > Open Room Greybox**. This adds the panel if it is missing while preserving existing geometry and existing panel edits. No manual Inspector wiring is required.
3. Enter Play, accept **Yes** if prompted to add the scene to Scenes in Build, and click Host. Run the same manual check above.
4. Only when a standalone test is needed, leave Play and choose **BackroomsPvP > Build Windows Room Test**. The Editor uses current project code; an existing EXE must be rebuilt after relevant changes. For optional local multiplayer, use the Editor plus a matching standalone, or two matching standalone windows.

Automated reproduction from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Interaction -BasePort 7810
./Scripts/Test-Prototype.ps1 -Suite Rooms -BasePort 7811
./Scripts/Test-HostView.ps1 -Port 7812
```

The interaction fixture uses two local processes and synthetic requests; it never enables microphones. It checks late join, client/host presses, distance, looking away, walls, invalid/non-owner requests, burst limiting, reconnect and reset after rehosting. Direct panel renders check the world-space label/indicator; they do not prove physical E input or the on-screen prompt. Completed results and limits are in `Progress.md`.
