# CCTV prototype

Current room protocol: **WARNING-v17**. Use the updated local client and receipt. Older room clients cannot join. The original arena remains LIGHT-v7. No Mac build, download ZIP, scene regeneration or manual Inspector setup is required.

## Current rules

- Only an **eliminated survivor during a running PvP round** receives CCTV. Healthy, injured, imprisoned and monster players cannot select these views. First capture still uses the normal holding-spot view and rescue flow.
- Three **fixed doorway cameras** are selected with **1–3** or the camera buttons in the left PvP panel. They do not pan, zoom or follow players. Each uses a 50-degree vertical view and a 12 m far plane. The player's networked body stays at its authoritative position.
- Both clue boards and the code terminal's display/body/status are excluded from the feeds. The voice panel also hides its diagnostic room/area readouts while viewing CCTV. There are no tracking markers or map overview.
- Normal microphone, radio and game audio are unavailable while viewing. The previous local audio volume and normal camera settings return when the round ends, a new round starts or the player despawns.
- The first warning interaction is now implemented: **R** or the warning button flashes the selected room lamp for three seconds, with one shared 45-second cooldown. See `CctvWarningTestGuide.md`. Sound interactions and final spectator art remain later work; jumpscares and next-floor revival remain deferred.

## Numbered Editor/local-client check

1. Open Room Greybox, enter Play mode and click **Host PvP**. At 1/4 choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**, then start at 4/4. See `LocalPvpTestGuide.md` if it reports a stale build.
2. As a living survivor, check that the clue boards and terminal are still visible and usable. Pressing 1–3 must not switch to CCTV. Monsters also cannot use it.
3. Keep at least one other survivor free so the round can continue. Capture the test survivor once with an unseen hit. They should be imprisoned with their normal holding-spot view, permitted voice and no CCTV.
4. Rescue that survivor with a teammate's two-second E hold. Wait for the three-second protection to expire, then capture them again. They should be eliminated and switch automatically to **Doorway camera 1**.
5. In that player's window, use 1, 2, 3 and the camera buttons. Expect three stable doorway views, no normal mouse-look/movement, no clue/terminal contents in the feeds, no voice-panel location readout and no normal voice/game audio. Switching feeds must not move the player's body. Other players keep their normal view and audio.
6. End the round on the host. CCTV should stop and the lobby should appear; previous local audio volume should return. Start again: everyone is healthy and the normal camera, field of view and clue visibility should return. Repeat with the Editor host as the eliminated survivor when random roles permit it.
7. Stop the session while a player is viewing CCTV and rehost. Check the normal camera/audio and clear feed state. The lifecycle fixture now covers active-CCTV disconnect/rejoin, an eliminated host stopping/rehosting, and abrupt host loss. Using the Editor controls and hearing the restored output remain manual checks.

Use one PC with the Editor and local clients; a second physical computer is not required for this check. Keyboard/button feel, feed framing and actual audible restoration remain human checks. Earlier deferred microphone/defense tests are still pending; this guide does not mark them accepted.

## Repeatable automated checks

```powershell
.\Scripts\Test-Cctv.ps1
.\Scripts\Test-CctvLifecycle.ps1
```

The development fixture runs the actual 24-phase capture/rescue test on four networked players and observes CCTV alongside it. It uses real owner attacks/rescue to produce client and host elimination, then checks camera ownership, selection, fixed poses, unchanged body position, muted/restored local volume, hidden room readouts and camera settings after round end/reset. Test-only volume is 0.37 before elimination, so restoring an arbitrary prior value is checked instead of assuming volume 1.

Three actual feeds and nine redaction images are saved to ignored `TestResults/CCTV`. For each private display, the fixture renders its normal appearance, its CCTV-filtered appearance and a reference with all private renderers disabled. The filtered frame must match that reference. These are controlled development renders, not evidence of a human using the UI.

The separate lifecycle script coordinates four real local Windows processes through 34 acknowledged steps, using a fresh folder under `TestResults/CctvLifecycle` for every run. It produces elimination through actual owner attacks, a two-second rescue hold and expiration of rescue protection. It then checks:

- An eliminated client leaving and joining again with a new identity; the remaining players return to the lobby with `PlayerLeft`, not a win.
- An eliminated host stopping the session, then using the normal Host PvP start path again in the same process; all three clients join and another round starts.
- The runner deliberately terminating **only its own host process** while a remote survivor is viewing CCTV; all remaining clients reach the disconnected overview after the transport detects the loss.

Each player starts with a different non-default local volume (0.37, 0.47, 0.57 or 0.67). Checks cover the restored volume, camera settings, exactly one active camera/listener, cleared voice/diagnostic state, removed player objects and restored clue renderer layers/shadow settings. The host's forced exit is expected; the other three processes must exit 0 with PASS markers. The fixture uses no microphone and requires no physical second computer. It does not measure Internet reliability, audible hardware output or Editor button usability. A build without the explicit lifecycle arguments never runs this fixture.

Choose **BackroomsPvP > Run CCTV Checks** for the 109 policy/pose/layer checks. The Windows room build also validates the seven private renderers. Results and regression coverage are recorded in `Progress.md` and `Verification/CctvEvidence.txt`.

The project reserves **layer 30, CCTVHidden**. Runtime preparation assigns the puzzle renderers to it, prevents their shadows disclosing text and restores their prior layer/shadow settings on scene despawn. Normal player cameras still include that layer; CCTV excludes it. Physics raycasts retain it. If the privacy layer or expected clue references are missing, CCTV shows no scene instead of an unfiltered feed. This is render/UI redaction in the normal client, not a claim that replicated puzzle data is secret from a modified client.
