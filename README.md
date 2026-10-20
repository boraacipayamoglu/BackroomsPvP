# BackroomsPvP

Unity/URP prototype for a four-player asymmetric horror-puzzle game: **one human-controlled monster and three survivors**. AI monsters and PvE are outside the current scope.

The current scene is a technical prototype, not a complete playable PvP match.

## Open the project

1. Clone this repository.
2. In Unity Hub, add the repository root (the folder containing `Assets`, `Packages` and `ProjectSettings`).
3. Open it with **Unity 6000.6.6f1** (`d20c9ac777da`) and let packages/imports finish.
4. Choose **BackroomsPvP > Open LAN Test Scene**, enter Play mode and click **Host**.
5. Click the world to capture the pointer. Use WASD/mouse, F for the flashlight, V for proximity voice, B for radio, and Esc to release the pointer. Voice additionally requires **Enable microphone**.

Pinned packages include URP **17.6.0**, Input System **1.20.0**, Netcode for GameObjects **2.13.3** and Unity Transport **2.6.0**. The manifest and lockfile are committed. Unity-generated caches and built players are not.

## Implemented and verified

| Feature | State |
| --- | --- |
| LAN host/join and server-simulated owned movement | User accepted Windows–Apple Silicon Mac connection, movement and repeat tests |
| Proximity/radio voice with server-filtered recipients | User accepted distance, areas, radio chain, role/life restrictions, mute and repeat tests |
| Networked flashlight | Windows build and six local host/client phases passed; user confirmed F toggle; later lighting design/behavior deferred |
| Four-player match, puzzles, combat, captures, rescue and victory | Planned; not implemented |
| Steam identity/lobbies/transport | Proposed integration; not installed or verified |

Voice and flashlight role/room controls are diagnostic inputs, not gameplay role assignment. The product scope remains four participants even though initial networking checks use two instances.

The latest code uses protocol **BackroomsPvP-LAN-LIGHT-v3**. Both network peers must use matching builds. Older VOICE-v2 builds are incompatible.

## Build and test

No custom Inspector setup is required. The scene and prefab are included.

- **Windows:** exit Play mode and choose **BackroomsPvP > Build Windows LAN Test**.
- **Mac only when a Mac test is planned:** install the matching Mac Mono module and use **Build Apple Silicon LAN Test**. This is not part of every step's build process.
- **Editor checks:** choose **Run Voice Audio Checks** for the 165 permission checks plus 7 PCM/buffer checks.

Portable Windows helpers:

```powershell
.\Scripts\Build-Windows.ps1
.\Scripts\Test-Prototype.ps1 -Suite Flashlight
# Optional regressions:
.\Scripts\Test-Prototype.ps1 -Suite All
```

The build helper expects the standard Unity Hub path; pass `-UnityPath` if yours differs. Close the Editor before using the batch helper. It writes to `Builds/Windows` and `TestResults`, both ignored by Git.

Use one instance for local controls and visual checks. Use two local instances for appropriate networking checks. Two physical computers are only needed for relevant multiplayer/network/platform validation; Mac builds are made only when the user plans a Mac test.

## Project documentation

- [Specification](Docs/Specification.md), [design](Docs/Design.md), [plan](Docs/Plan.md), [decisions](Docs/Decisions.md)
- [Progress and verification boundaries](Docs/Progress.md)
- [Flashlight test](Docs/FlashlightTestGuide.md), [voice routing](Docs/VoiceRouting.md), [voice acceptance](Docs/VoiceAcceptance.md)
- [LAN test](Docs/TestGuide.md), [voice test](Docs/VoiceTestGuide.md), [Mac test](Docs/MacTestGuide.md)
- [Filtered test evidence](Docs/Verification/README.md)

Some historical documents reference local handoff folders from development. Those machine-specific folders and ZIPs are not required to open or build this repository. Use the menus or portable scripts above on a fresh clone.
