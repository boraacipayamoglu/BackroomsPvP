# Spectator smoothness and clear symbols

Current room protocol: **COMM-DEFINITION-v37**. Matching local Windows clients are supplied for the Editor launcher. No download, Mac build, Inspector change or scene regeneration is needed. Bora generally accepted the earlier station/spectating functionality; this checks the reported stutter and blocked symbols.

1. Choose **BackroomsPvP > Open Room Greybox**, enter Play mode and choose **Host** for a quick solo layout check. Room 1's symbol board should be readable from its normal south-wall approach. The **CCTV STATION** is now on the **west wall**, facing into Room 1. Press Esc, choose **Disconnect / Stop host**, and wait for the Host buttons to return before the PvP check.
2. Enter **Host PvP**, choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**, then start at 4/4. Keep one survivor free. Capture another survivor, rescue them with a two-second E hold, wait for protection to expire, then capture again to eliminate them.
3. In the eliminated player's window, use **left/right mouse buttons outside the UI**, **left/right arrows**, **Previous/Next**, or click a player in the list. Watch both a survivor and the monster. Switching should cut directly to their eyes; their own capsule should not fill the camera. Invalid/eliminated/disconnected targets are skipped.
4. Move the watched player with WASD, then turn left/right and look up/down. Compare walking and turning separately. In the spectator window, **F9** toggles smoothing OFF/ON for comparison (Editor/development build only). Keep **ON** afterward. The FPS panel helps distinguish render FPS from a choppy camera; no numerical FPS target is promised across hardware.
5. If practical, also eliminate a survivor hosted by the Editor and repeat step 4 there: the host previously showed raw physics steps. A client already uses NGO movement interpolation. No second physical computer is needed for this check.
6. End/restart and stop/rehost once. Normal camera/audio and capsule rendering should restore. Free survivors still enter the west-wall console with **E** within 2.5 m while facing its screen, and leave with E/Esc. Eliminated players retain no station/warning controls or normal voice/game audio; puzzle displays stay hidden from remote views.

Bora reported all supplied tests passed on 2026-10-25 and explicitly said spectator smoothness is good. This walkthrough is retained for repetition, not a request to repeat accepted checks. No new numerical FPS, physical audio quality or four-friend performance/balance measurement is implied.

## Automated measurements

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-SpectatorView.ps1
.\Scripts\Test-CctvStation.ps1
.\Scripts\Test-Cctv.ps1
.\Scripts\Test-CctvLifecycle.ps1
```

Use a closed project or an isolated validation copy for batch builds. The spectator suite launches four real rendered development players, eliminates two through the existing capture/rescue flow, and measures host/client cameras watching survivor/monster translation, pitch and yaw. Spectators target 144 FPS; actors target 30 FPS to expose discrete network/physics updates. CSV data and frame/camera timings are written under ignored `TestResults/SpectatorPerformance/<run>`. No microphone is opened. `-Baseline` labels a run; it does not revert code or turn smoothing off automatically. The recorded baseline was built from the previous gameplay implementation with the measurement fixture added.

The 248 **Run Spectator View Checks** cover render-rate response, yaw wrap, snapping/reset and avoiding duplicate client yaw smoothing. The station suite checks the new clue sightlines and produces `room1-symbol-clear.png`. Results, limitations and handoff hashes are in `Verification/SpectatorViewEvidence.txt`.
