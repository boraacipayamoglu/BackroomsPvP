# Optional local network-condition test

This is a development test on **one PC**. The normal game starts with simulation **off**. Room protocol remains **COMM-DEFINITION-v37** and the original arena remains **LIGHT-v11**. Matching local Windows clients are supplied; no download, Inspector change, package install or Mac build is needed.

The preset adds **100 ms outbound delay**, **+/-20 ms jitter** and **1% configured outbound packet loss** on each participating process. Transport RTT is measured separately and can exceed twice the configured send delay because of scheduling/reliable delivery. Randomized loss/jitter is not a deterministic replay. Steam/internet/platform quality and human voice sound quality are outside this local check.

1. Open **Room Greybox** and enter Play mode. Stay on the connection screen before hosting. Choose **BackroomsPvP > Local PvP > Simulate Network (100 ms, 20 jitter, 1% loss)** so the menu is checked.
2. Click **Host PvP**, then use the usual **Launch 3 Local Clients** button. It automatically gives those clients the matching simulation flag. Each window should show **NET SIM** in the FPS panel. Start at 4/4.
3. Optional manual observation: move both roles, capture/rescue and solve the puzzle. Network input/replication delay is intentional during this preset. The existing server-owned rules still apply: sixty-second escape, everyone defeat on expiry and no monster speed boost. The automatic test covers these rules; this does not request another physical two-computer test.
4. Stop Play mode. The menu returns to off and launched clients close normally. Repeat your normal Host PvP setup to return to ordinary LAN delivery. If you want to toggle while staying in Play mode, first choose **Disconnect / Stop host** and wait for shutdown to finish; the menu is disabled during an active transport.

The new timed-escape human UI check remains pending from `EscapeFinaleTestGuide.md`; permission to continue was not recorded as testing it. Earlier accepted wall/spectator/mic/defense checks remain accepted. The simulation menu's manual click/domain-reload experience is a separate optional UI check.

## Automatic repeat

Use a closed project or an isolated validation copy for batch builds:

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Build-Windows.ps1 -Scene Lan
.\Scripts\Test-NetworkConditions.ps1
```

The wrapper checks two-player movement/ownership, then four-player capture/rescue/elimination/disconnect/rehost/host loss, followed by the real sixty-second escape. Use `-Suite Movement`, `Lifecycle` or `Finale` to repeat just one. Only fixture-owned processes are closed. The simulator config is asserted by the native driver factory, and delayed client RTT is required by the lifecycle/finale runner. Reports record configured loss, not an observed count of dropped packets. Synthetic fixture voice does not open the microphone.

Host shutdown under a send-delay simulation may lose its last queued disconnect notice; clients can then wait for the existing **30-second transport disconnect timeout**. The diagnostic allows that wait. Gameplay disconnect settings were not changed. The normal default-off finale and movement regressions are also run for the handoff. Filtered actual results, limits and build/source receipts are in `Verification/NetworkConditionsEvidence.txt`.
