# First timed escape test

Current room protocol: **COMM-DEFINITION-v37**. Matching local Windows clients are supplied for the Editor launcher. No Inspector setup, scene regeneration, download or Mac build is needed. This check involves PvP round outcomes, so use the Editor plus three local clients on one PC. Ordinary **Host** keeps its untimed solo technical test.

1. Open **Room Greybox**, enter Play mode, choose **Host PvP**, then **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start at 4/4. The timer should be absent before the puzzle is solved. Keep a free survivor outside the exit while testing timeout.
2. Solve the normal symbol/key puzzle and enter the correct code at Room 3. All windows should show **ESCAPE: 60 s** counting down at the bottom of the upper-left connection panel. Two red lights beside the exit flash once per second. The gate opens as before. A wrong code must not start it; the solved terminal cannot restart or extend it. There is no siren or speed boost; existing electrical slowing still applies.
3. For a survivor win, gather **every currently free survivor** on the landing before time runs out. Prisoners/eliminated teammates do not need to arrive. Existing capture/escape rules continue during the countdown; arriving does not grant protection or bank an individual escape. The server accepts arrival exactly at the deadline, but this frame-precise boundary is covered automatically rather than requested as a manual timing trick.
4. Start another round, solve again, and leave at least one free survivor outside the landing until expiry. Everyone should return to the connected lobby with **EVERYONE DEFEATED: escape time expired**. The monster must not receive a win. The countdown and red flashing stop. The automated fixture already waits the full minute; this is the optional manual UI/outcome repeat.
5. Start again: players/life/puzzle/door/wall/defense reset normally, with no old clock. A fresh correct code starts a fresh 60 seconds. Ending a round or disconnecting during escape still stops play with the existing clear reason; it must not award a winner. Rehost also starts clean.

Only this new timer/warning/result experience needs fresh human confirmation. Earlier wall, spectator smoothness, mic, launcher, defense and lamp acceptance remains recorded. Siren audio, elevator, next floors, possible prisoner revival and additional wall triggers remain later; see `DeferredFeatures.md`.

## Automated checks

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-EscapeFinale.ps1
.\Scripts\Test-Escape.ps1
.\Scripts\Test-Defense.ps1
.\Scripts\Test-Prototype.ps1 -Suite Run
.\Scripts\Test-ShiftingWall.ps1
.\Scripts\Test-CctvStation.ps1
```

Use a closed project or isolated validation copy for batch builds. **Run Escape Finale Checks** covers 87 exact deadline/count/flash/reset/serialization cases. The four-process finale fixture uses actual owner code RPCs, waits a real production 60-second timeout, checks shared defeat and normal monster movement before/after, renders the red beacons on/off, wins on time in a new round, and checks disconnect/rejoin/rehost. Exact equality and just-late arrival are deterministic rule checks, not fabricated network frame timing. Regression fixtures use silent synthetic voice and never open a microphone. The defense fixture solves later in its long sequence so its repair/cooldown checks finish within the real escape deadline; production duration is not shortened. See `Verification/EscapeFinaleEvidence.txt` for actual results and handoff hashes.
