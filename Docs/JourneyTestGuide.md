# Test a two-floor journey

Use the Room Greybox scene and matching **TWO-FLOOR-v54** clients. The test uses the same labyrinth twice. Each floor has its own symbol mapping, exit and 120-second escape timer.

1. Open **Room Greybox**, enter Play mode and click **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Wait for **4/4**, then click **Start two-floor journey**. Use Alt+Tab and Esc to switch windows. [Local client setup](LocalPvpTestGuide.md)
3. Solve the code and gather the free survivors on the landing. Leave one teammate imprisoned to check that they can return on the next floor. The landing should open a countdown for Floor 2.
4. During the 10-second break, enable the microphone and hold **V** to speak with everyone. Check that the monster can participate. An eliminated or returning spectator can join this conversation too. Check that the countdown runs on all windows and that gameplay resumes automatically.
5. On Floor 2, verify the same player is the monster, the former prisoner starts with the other survivors at full health and zero captures, and an eliminated or rejoined survivor still spectates. Confirm the party conversation has switched back to normal round routing.
6. Solve the fresh code and gather the remaining free survivors on the landing again. The survivor win now returns everyone to the lobby. Exit Play mode to stop the local clients.

**Start PvP test** still runs the one-floor test. A timeout or the loss of all free survivors ends either mode. A monster departure interrupts the journey without a winner, including during intermission. Returning survivors use their saved LAN profile and resume spectator-only access when gameplay resumes. [Spectator rejoin guide](SpectatorRejoinGuide.md)

The automated four-process fixture uses owner attack, rescue and code requests, synthetic voice, and controlled placement at the exit. Run `Scripts/Test-CctvLifecycle.ps1 -JourneyProgression` or add `-NetworkConditions` to enable the transport preset. Physical microphone listening and the pacing of the 10-second break require a human check.
