# Security access checkpoint

2026-11-09. Room **SECURITY-CARD-v55** and arena **LIGHT-v13**. The host chooses when to end the shared-voice intermission and start Floor 2. The monster has no flashlight. Structural labyrinth walls are 0.45 m thick, camera bodies and mounts are simpler, and the fuse label explains how to cut or restore slow-zone power.

The first security card is a pickup in far northwest Sector A. A free survivor can carry it, unlock three optional shortcuts, and hold **T** at the CCTV station to speak from the selected camera. Right-drag adjusts the view by up to five degrees. Camera announcements reach living players in the nearby acoustic area, including the monster. The card drops on capture, elimination or disconnect and resets on the next floor. [Security access guide](SecurityAccessGuide.md)

The development and release builds compiled in the isolated validation project. The 32-step security suite and 37-step journey suite each passed with normal and simulated network conditions. The 63-step CCTV regression and 26-phase defense regression passed on four local players. Geometry checks covered the shortcuts, all ten camera sightlines, the static map and existing capsule routes. Four isolated Editor Play cycles passed 108 assertions and logged three Unity Search errors. [Verification evidence](Verification/SecurityAccessEvidence.txt)

The local Editor launcher is ready with the matching v55 room build. The launcher accepted the build receipt and passed client startup and cleanup checks. The two refreshed Windows builds match the checked gameplay libraries.

## Next play check

Check live microphone audio from the active camera, the feel of right-drag aim and the fuse sign in play. Discuss textures and broader map layouts after this play check. [Journey test guide](JourneyTestGuide.md) · [Security access guide](SecurityAccessGuide.md) · [Deferred features](DeferredFeatures.md)
