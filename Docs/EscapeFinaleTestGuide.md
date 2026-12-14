# Timed escape test

This check involves PvP round outcomes, so use the Editor plus three local clients on one PC. Ordinary **Host** keeps its untimed solo technical test. [Local client setup](LocalPvpTestGuide.md)

1. Open **Room Greybox**, enter Play mode, choose **Host PvP**, then **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start at 4/4. The timer should be absent before the puzzle is solved. Keep a free survivor outside the exit while testing timeout.
2. Solve the normal symbol/key puzzle and enter the correct code at the terminal in Sector C. All windows should show **ESCAPE: 120 s** counting down at the bottom of the upper-left connection panel. Two red lights beside the exit flash once per second. The gate opens as before. A wrong code must not start it; the solved terminal cannot restart or extend it. There is no siren or speed boost; existing electrical slowing still applies.
3. For a survivor win, gather **every currently free survivor** on the landing before time runs out. Prisoners/eliminated teammates do not need to arrive. Existing capture/escape rules continue during the countdown; arriving does not grant protection or bank an individual escape. The server accepts arrival exactly at the deadline, but this frame-precise boundary is covered automatically rather than requested as a manual timing trick.
4. Start another round, solve again, and leave at least one free survivor outside the landing until expiry. Everyone should return to the connected lobby with **EVERYONE DEFEATED: escape time expired**. The monster must not receive a win. The countdown and red flashing stop. The automated fixture already waits the full two minutes; this is the optional manual UI/outcome repeat.
5. Start again: players/life/puzzle/door/wall/defense reset normally, with no old clock. A fresh correct code starts a fresh 120 seconds. Ending a round or disconnecting during escape still stops play with the existing clear reason; it must not award a winner. Rehost also starts clean.

This timer, warning and result experience still needs Bora's hands-on check. A siren is an idea for later. See the [game plan](GamePlan.md).

## Automated checks

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-CctvLifecycle.ps1 -Finale
```

Close the project in the Editor for batch builds. **Run Escape Finale Checks** covers 87 exact deadline/count/flash/reset/serialization cases. The four-process finale fixture uses actual owner code RPCs, waits a real production 120-second timeout, checks shared defeat and normal monster movement before/after, renders the red beacons on/off, wins on time in a new round, and checks disconnect/rejoin/rehost. Exact equality and just-late arrival are deterministic rule checks, not fabricated network frame timing. See `Verification/LabyrinthTrialEvidence.txt` for the 120-second result on the labyrinth.
