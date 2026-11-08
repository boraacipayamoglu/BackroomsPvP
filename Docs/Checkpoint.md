# Security access checkpoint — paused

2026-11-08. Room **SECURITY-CARD-v55** and arena **LIGHT-v13**. The host chooses when to end the shared-voice intermission and start Floor 2. The monster has no flashlight. Structural labyrinth walls are 0.45 m thick, camera bodies and mounts are simpler, and the fuse label explains how to cut or restore slow-zone power.

The first security card is a pickup in far northwest Sector A. A free survivor can carry it, unlock three optional shortcuts, and hold **T** at the CCTV station to speak from the selected camera. Right-drag adjusts the view by up to five degrees. Camera announcements reach living players in the nearby acoustic area, including the monster. The card drops on capture, elimination or disconnect and resets on the next floor. [Security access guide](SecurityAccessGuide.md)

The development and release builds compiled in the isolated validation project. The 32-step security suite and 37-step journey suite each passed with normal and simulated network conditions. Geometry checks covered both closed and open shortcuts, all ten camera sightlines, the static map and existing capsule routes. Four isolated Editor Play cycles passed 108 assertions and logged three Unity Search errors. [Checkpoint evidence](Verification/SecurityAccessEvidence.txt)

Work paused at Bora's request. The station regression was stopped after the first warning check passed, and the defense play regression is pending. The project launcher still points to the previous v54 Windows handoff. The v55 builds are in the isolated validation project. GitHub was at `b35dd42` at the pause.

## Resume

1. In the isolated validation project, repeat `Scripts/Test-CctvLifecycle.ps1 -Station -Port 8459` and then run `Scripts/Test-Defense.ps1 -Port 8460`. Save the reports as `TestResults/security55-Station.txt` and `TestResults/security55-Defense.txt`.
2. Run the saved `../work/finish-security55.py` helper from the main project to check the reports and build receipts and refresh the local Windows launcher. Publish the verified checkpoint after the remaining checks.
3. Check live microphone audio from the active camera, the feel of right-drag aim and the fuse sign in play. Discuss textures and broader map layouts after the current gameplay work. [Journey test guide](JourneyTestGuide.md) · [Security access guide](SecurityAccessGuide.md) · [Deferred features](DeferredFeatures.md)
