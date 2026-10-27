# Four-player lobby and random roles

Current room protocol: **COMM-DEFINITION-v37**. The user accepted the lobby walkthrough on 2026-10-23. This is the lobby/role foundation for PvP. Attack, injury, capture, held rescue and a no-free-survivors monster win are now available; see `CaptureTestGuide.md`. Survivor-team escape is now available; see `EscapeTestGuide.md`. All characters still use the test capsule and movement controller.

## Quick Editor check, alone

1. Open the project in Unity 6000.6.6f1, wait for compilation, then choose **BackroomsPvP > Open Room Greybox** and enter Play mode. No scene or Inspector edits are needed.
2. Click **Host PvP**. The centered panel should show **PVP LOBBY | 1/4 players ready**, with your player listed. **Start PvP test** must be disabled. Movement, puzzle input and normal in-game voice/symbol messages are paused in the lobby.
3. Click **Disconnect / Stop host**, then **Host PvP** again. It should return to a fresh 1/4 lobby, without a previous role or round result.
4. Stop hosting and click the original **Host** button. This opens the existing solo technical mode: movement, puzzles, completion/restart and the accepted technical symbol-pad checklist remain available there. Exit Play mode when finished.

This checks the new controls and readability without needing three other humans or another computer. The actual four-player behavior is covered by the automated local test below. The subsequent user UI acceptance is recorded separately from those automated results.

## Optional four-window walkthrough

Use the Editor as Host PvP and three matching Windows room players as clients. All four must use FINALE-v21. Older room builds cannot connect. On this PC, clients join **127.0.0.1** with the same UDP port (default 7777). A new Mac build is not needed for this check.

1. Join each client. The ready count should reach 4/4 after scene synchronization. Only the host can start. A fifth connection is rejected with a full-session reason.
2. Click **Start PvP test** on the host. Each window should show its assigned role. Exactly one player is the monster and three are survivors; the host can be either. Selection is random on every start, so the same player may be selected consecutively.
3. Click the world to move. Survivors can operate the existing panel/terminal. The monster cannot submit codes or toggle that survivor panel. Both roles retain the current flashlight behavior. Attacks now cause injury/capture; avoid attacking while isolating the lobby checks. Movement speeds and capsule art remain unchanged.
4. In the right-hand panel, roles follow the round and cannot be changed with diagnostic profile buttons. Survivors use the existing Nearby/Radio rules for microphone voice. The symbol pad and feed are now hidden in PvP, following the user's friend-group microphone direction. The monster only receives nearby survivor communication and cannot transmit or use radio. Life states follow actual capture/rescue gameplay. Prisoners can communicate under the same routing rules; eliminated players cannot.
5. Press Esc on the host and click **End test / return to lobby**. Movement and communication pause, roles clear, and the explanation is visible. Puzzle state stays until the host explicitly starts the next round; a new start resets players/panel/puzzle/door and selects a new random monster. The chosen monster is allowed to repeat.
6. During a running role test, disconnect one client. The remaining players must return to the lobby and see which player disconnected. No one wins because of this interruption. Rejoin, wait for 4/4, then start again. A player cannot join a running role test; joining is available in the lobby.
7. Stop the host. The LAN session ends and clients return to their connection screen with a disconnect explanation. There is no host migration.

The host-end button deliberately ends the test without a winner. Capture gameplay can now return everyone to this lobby with a monster win when no survivor remains free. The survivor team wins when every remaining free survivor is on the unlocked landing. Imprisoned/eliminated teammates do not block that win; zero free survivors still means a monster win. The original **Host** technical mode keeps its accepted first-player landing completion and restart behavior. Role names are visible in the prototype UI; hidden identity is not part of this slice.

## Reproduce automated verification

With Unity closed, run from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Lobby.ps1 -Port 7880
./Scripts/Test-Prototype.ps1 -Suite Run -BasePort 7881
./Scripts/Test-Prototype.ps1 -Suite Symbols -BasePort 7882
```

`Test-Lobby.ps1` launches four real Windows network processes, then two extra rejection probes. No AI, keyboard automation or microphone capture is used. The 12 phases cover waiting permissions, synchronized random roles, owner movement, Nearby/Radio permissions with assigned roles, rejected diagnostic overrides, monster code rejection, survivor solving, host ending, stale requests after restart, disconnect/rejoin, a third start and host-stop cleanup. Separate probes verify full-lobby and running-round rejection. Results go to ignored `TestResults/Lobby-*.log` and `lobby-process-results.txt`.

The build also runs 34 roster/serialization checks, including every possible monster index, exact 1+3 membership, invalid/duplicate rosters and state reset. These checks do not prove randomness quality or human four-player playability. See `Progress.md` and `Verification/PvpLobbyEvidence.txt` for actual results and limits.
