# Test a two-floor journey

Use the Room Greybox scene and matching **ROUTE-STUDY-v62** Windows room clients. Each floor has its own symbol mapping and 120-second escape timer. Floor 1 uses radio sectors A–C. Floor 2 is a ventilation maze with radio sectors A–D. Backed signs mark the sectors at the main junctions. Radio reaches survivors in the same sector.

1. Open **Room Greybox**, enter Play mode and click **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Wait for **4/4**, then click **Start two-floor journey**. Use Alt+Tab and Esc to switch windows. [Local client setup](LocalPvpTestGuide.md)
3. Solve the code and gather the free survivors on the landing. Leave one teammate imprisoned to check that they can return on the next floor. Reaching the landing should open the intermission.
4. Enable the microphone and hold **V** to speak with everyone. The monster and spectators can join this conversation. Take as much time as the group needs, then have the host choose **Continue to Floor 2**.
5. On Floor 2, verify the same player is the monster, the former prisoner starts with the other survivors at full health and zero captures, and an eliminated or rejoined survivor still spectates. Confirm the party conversation has switched back to normal round routing.
6. Follow the loops to find the symbol board, translation key, and terminal. Use the fan bank as a landmark. Find the exit beyond the north turns. Solve the fresh code and gather the remaining free survivors on the landing. The survivor win now returns everyone to the lobby. Exit Play mode to stop the local clients.

For the layout check, walk both rescue approaches on Floor 1. On Floor 2, have one survivor approach the fans from the south and another from the north. Put the monster at the fan junction and let the third survivor use an outer loop. Try the chase from both directions. Check whether the monster must move to keep track of both approaches. [Playable layouts](Verification/PlayableRouteLayouts.jpg)

**Start PvP test** still runs the one-floor test. A timeout or the loss of all free survivors ends either mode. A monster departure interrupts the journey without a winner, including during intermission. Returning survivors use their saved LAN profile and resume spectator-only access when gameplay resumes. [Spectator rejoin guide](SpectatorRejoinGuide.md)

The automated four-process fixture uses owner attack, rescue and code requests, synthetic voice, and controlled placement at the exit. Run `Scripts/Test-CctvLifecycle.ps1 -JourneyProgression` or add `-NetworkConditions` to enable the transport preset. Physical microphone listening requires a human check.
