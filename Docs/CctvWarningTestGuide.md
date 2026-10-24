# CCTV warning-light prototype

Current room protocol: **WARNING-v17**. Original arena: **LIGHT-v7**. The local Windows clients and matching room receipt are supplied for the Editor launcher. No Inspector setup, scene regeneration or Mac build is needed.

## Approved provisional rules

An eliminated survivor selects camera 1, 2 or 3, then presses **R** or **Warn Room N**. The matching room's yellow doorway lamp flashes twice per second for **three seconds**. Anyone who can see that lamp, including the monster, sees the same warning. Walls still obscure the bulb normally. It is a manually chosen signal; it does not check for a monster or follow one.

All eliminated survivors share **one 45-second cooldown**, starting when the server accepts a warning. Changing camera or using another eliminated teammate does not clear it. Repeated presses cannot extend or queue the effect. A new round clears the warning and cooldown. Ending a round or losing the session turns the lamps off.

Only an eliminated survivor in a running PvP round can activate it. Living, injured, imprisoned and monster players cannot. Normal CCTV voice/audio restrictions and puzzle redaction still apply. The warning itself creates no sound, restores no voice access and affects neither movement nor the electrical fuse/slow zone.

## Numbered Editor/local-client check, when available

1. Open **Room Greybox**, enter Play mode and click **Host PvP**. At 1/4 choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**, then start at 4/4. See `LocalPvpTestGuide.md` if the receipt reports a stale client.
2. Keep another survivor free. Capture the test survivor once, rescue them with a two-second E hold, wait for their three-second protection, then capture again. They enter CCTV. See `CaptureTestGuide.md` for attack/rescue details.
3. Select camera **1**, press **R**, and check the yellow lamp beside Room 1's doorway from a nearby living player's window. It flashes for three seconds, then returns dark. The monster can see it too. The CCTV panel shows the shared cooldown.
4. Change camera and press R again or click the warning button. The button stays unavailable during cooldown; another warning must not start. With two eliminated teammates, both must see the same remaining cooldown.
5. After 45 seconds, select camera **2** and click **Warn Room 2**. Repeat with camera **3** and R after the next cooldown. Only the selected room's bulb flashes. Held R must not repeatedly activate it.
6. End and restart the round on the host. All players return to normal views and health; the new round starts with dark lamps and a ready warning cooldown. Stop/rehost once to check normal session controls too.

One PC with the Editor and local clients is sufficient. Human readability, button/key feel, audible output and usefulness to a group remain pending until reported. Earlier microphone and electrical-defense human checks remain pending. Jumpscares remain deferred.

## Repeatable automated checks

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-CctvLifecycle.ps1 -Warnings
```

These scripts need the project closed in the Editor or an isolated validation copy. The build runs **23 warning timing/geometry/snapshot checks** in addition to existing rule and wiring checks. The four-process fixture uses actual owner attacks and held rescue to create host and remote elimination. It tests all three room destinations, malformed/stale requests while ready, duplicate requests, permission denial, two eliminated teammates sharing real 45-second waits, normal voice/audio restrictions, connected new-round reset and stop/rehost cleanup. It does not open a microphone or implement an AI player.

Each run uses a unique ignored `TestResults/CctvWarnings` folder containing per-peer logs, barrier results and three on/off feed image pairs. Attempted batch HUD captures in this development run were black, so button/key usability remains a manual Editor check. The lifecycle helper without `-Warnings` retains the separate disconnect/abrupt-host-loss test. The warning run expects **all four normal processes to exit 0**. Compilation, automated results, rendered evidence and human acceptance are recorded separately in `Progress.md` and `Verification/CctvWarningEvidence.txt`.
