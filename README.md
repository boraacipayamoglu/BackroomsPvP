# BackroomsPvP

BackroomsPvP is a four-player LAN horror prototype built in Unity. One player hunts as the monster while three survivors use proximity voice and radio to share clues, rescue captured teammates, and solve puzzles to escape a two-floor industrial maze. The lobby offers a one-floor match and a two-floor journey. [Game rules](Docs/GamePlan.md#3-rules-and-numbers) · [Journey walkthrough](Docs/JourneyTestGuide.md)

## Engineering decision: check client compatibility before launch

**Problem.** The Unity Editor runs the current project, but the three local PvP clients run from a saved Windows build. After a gameplay or scene change, those clients can be stale. A version mismatch can look like a connection problem if it only surfaces after the clients open.

**Decision.** Each Windows room build writes a JSON receipt with the Unity version, room protocol, and SHA-256 fingerprints of selected saved project files and the two gameplay assemblies. The launcher validates the receipt before starting any clients. For a changed project file, it reports the differing file when it can identify one. It offers to leave Play mode and rebuild, then uses the matching clients on the next launch. [Build step](Assets/BackroomsPvP/Editor/RoomPrototypeBuilder.cs) · [Launcher and receipt checks](Assets/BackroomsPvP/Editor/LocalPvpClients.cs)

**How to verify.** On Windows, close Unity and run these commands from the repository root. Pass `-UnityPath` to each script if Unity is installed outside the standard Hub location.

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-EditorClients.ps1
```

The test checks that a current receipt passes and that stale receipts or changed gameplay files are rejected. It also starts a host and three real clients and checks that all four reach the lobby, pass the role, restart and reconnect checks, and exit successfully. Expect `[BPVP-LOCAL-CLIENT-CHECKS] PASS` and four `[BPVP-LOCAL-CLIENT-SMOKE] PASS` lines in `TestResults/editor-clients.log`. [Test implementation](Assets/BackroomsPvP/Editor/LocalPvpClientChecks.cs) · [Test runner](Scripts/Test-EditorClients.ps1) · [Recorded results](Docs/Verification/LocalPvpLauncherEvidence.txt)

## Open the project

1. Clone this repository.
2. In Unity Hub, add the repository root, which contains `Assets`, `Packages`, and `ProjectSettings`.
3. Open it with **Unity 6000.6.6f1** (`d20c9ac777da`) and wait for packages and assets to import.
4. Choose **BackroomsPvP > Open Room Greybox**, enter Play mode, and click **Host** for a solo technical check or **Host PvP** for a four-player lobby. Separate clients use **Join**. Use **Open LAN Test Scene** to open the original diagnostic scene.
5. Click the game view to capture the mouse. Move with **WASD** and look with the mouse. Press **E** to interact, **F** to toggle the survivor flashlight, and **Esc** to release the mouse. Enable the microphone before holding **V** for proximity voice during a round or shared voice in the lobby and results, and **B** for same-sector radio during a round. The new Floor 1 has no radio; there **V** also goes through two pipes. The monster attacks with left-click. A free survivor holds **E** for two seconds to rescue a teammate.

The project uses URP **17.6.0**, Input System **1.20.0**, Netcode for GameObjects **2.13.3**, and the resolved Unity Transport **6.6.0**. [Unity version](ProjectSettings/ProjectVersion.txt) · [Package lockfile](Packages/packages-lock.json)

## Build and play locally

- **Solo check:** Use **Host** in the Editor. The scene and its setup are included. Press **Esc** to access the diagnostic symbol pad in this mode.
- **Four players on one Windows PC:** In Edit mode, choose **BackroomsPvP > Build Windows Room Test** to make the local clients. Enter Play mode and click **Host PvP**. At **1/4**, choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. The three clients join the Editor host automatically. At **4/4**, choose **Start PvP test** or **Start two-floor journey**. [Local PvP setup](Docs/LocalPvpTestGuide.md)
- **Four players on one Mac (Apple Silicon):** Follow the same steps, but choose **BackroomsPvP > Build Mac Room Test** to make the local clients.
- **Separate Windows PCs on the same LAN:** Copy the complete Windows room build folder to each PC. One player selects **Host PvP**. The others enter the host's LAN address and port and click **Join**. [Four-player LAN walkthrough](Docs/JourneyTestGuide.md#playtest-navigation-and-chases-on-the-shared-layout)
- **Original diagnostic arena:** Use **Build Windows LAN Test** or **Build Apple Silicon LAN Test**. The Apple Silicon command builds the original arena. [Mac setup](Docs/MacTestGuide.md)

The build and test scripts write to the Git-ignored `Builds` and `TestResults` folders. [Build script](Scripts/Build-Windows.ps1)

## Project documentation

- [Current prototype checklist](Docs/Checklist.md) and [development plan](Docs/Plan.md)
- [Local PvP test guide](Docs/LocalPvpTestGuide.md) and [verification index](Docs/Verification/README.md)
- [Game plan](Docs/GamePlan.md) and [design decisions](Docs/Decisions.md)
