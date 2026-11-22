# Survivor-team escape check

The current PvP test adds a **60-second countdown after the correct code**, with no monster speed boost. All currently free survivors must arrive at or before the server deadline; expiry defeats everyone. This guide retains the landing/life-state walkthrough; use [EscapeFinaleTestGuide.md](EscapeFinaleTestGuide.md) for the timer and red warning check. Ordinary neutral Host retains its untimed technical completion.

Current room protocol: **FACILITY-v42**. Use the Editor and matching local Windows clients. Original arena protocol remains **LIGHT-v11**. No Mac build or download ZIP is required.

## Rule being tested

- Solve the puzzle and open the gate. Every **currently free** survivor must be on the landing **beyond the gate**, not merely inside Room 3.
- Healthy and injured survivors both count. Imprisoned and eliminated teammates do not block the team win.
- If the last survivor still travelling is captured or eliminated while every other free survivor waits on the landing, the survivors win immediately. If another free survivor remains outside, play continues.
- At least one free survivor must remain. If none remain, the monster wins.
- Players at the landing remain vulnerable and can leave until the team wins. A previous visit does not count after leaving.
- A disconnect interrupts the round without a winner. Both team outcomes return everyone still connected to the lobby. A new host start resets life, captures, puzzle, panel and door.

## Editor setup and quick check

1. Stop Play mode, let Unity compile, and choose **BackroomsPvP > Checks > Run Escape Checks**. Expect **PASS checks=154** in the Console.
2. Choose **BackroomsPvP > Open Room Greybox**, enter Play mode and click **Host PvP**. No scene regeneration or Inspector edits are needed.
3. Open the locally updated `Builds/Rooms/BackroomsPvP.exe` three times. In each window, join **127.0.0.1**, port **7777**. Click **Start PvP test** on the host at **4/4**. One random player becomes the monster.
4. Use the existing Room 1 symbols and Room 2 key to solve Room 3's code. Leave the monster away from the exit for the first check. Move two survivors onto the landing: the round must continue while the third is free outside. Move the third onto the landing: all windows should show **SURVIVORS WIN** in the lobby.
5. Start again without reconnecting. Check healthy players, zero captures, a new puzzle and closed door. Capture one survivor and solve the puzzle with the other two. One survivor at the landing must wait for the other; when both arrive, the team wins even though the third is imprisoned.
6. Check the en-route death case: in a fresh round, capture one survivor, rescue them with a two-second E hold and let the three-second protection expire. Solve the puzzle and leave that survivor outside while the other two wait on the landing. An unseen second capture eliminates the traveller: all connected windows should show **SURVIVORS WIN**. If another free survivor is still outside, there must be no win yet.
7. In another round, leave everyone away from the landing and capture all free survivors. Expect **MONSTER WINS**. Start again to check repeatability. Disconnecting a client during a running round should show the departure reason, never award an escape shortcut.

Use Esc to release the pointer when switching windows. The first click back into a window captures the pointer; a separate click attacks. Ordinary **Host** retains the accepted solo puzzle and first-arrival **TEST COMPLETE** flow. This PvP result check needs four participants, but they can all run on this PC; a second physical computer is unnecessary.

The current local player is supplied for this handoff. After future source changes, build matching clients through **BackroomsPvP > Build Windows Room Test** outside Play mode. Never mix older room builds with FINALE-v21.

## Repeatable automated check

```powershell
.\Scripts\Test-Escape.ps1
```

This development fixture starts four actual networked Windows processes. Its 26 phases check a locked exit, monster-only arrival, incomplete arrivals, leaving the landing, all-three arrival, a host survivor/client monster, injury, prison and elimination, real held rescue, death en route, zero-free defeat, connected restart, stale requests and disconnect interruption. It uses server teleports and terminal setup to arrange scenarios, then actual owner movement/attack/rescue paths. It does not use AI or capture microphone input. Logs and process results are written to ignored `TestResults`.

See `Progress.md` and `Verification/EscapeEvidence.txt` for compilation and automated results. The user generally reported that the escape test works on 2026-10-24 and explicitly retained the prisoner-exclusion rule. The exact prisoner case is automated; it was not separately reported as a manual pass. Earlier attack/puzzle/monster-finish reports do not establish every rescue, microphone or restart check. Elevator behavior, timer, alarms, speed boosts and jumpscares remain later work.

Possible revival on a later floor is recorded as a future idea. No next floor is implemented; the existing host new-round start restores all players for the next test.
