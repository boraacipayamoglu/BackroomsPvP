# Run local PvP tests from the Editor

The local launcher opens the three Windows clients needed to join your Editor host. You choose **Start PvP test** normally at 4/4; roles remain random.

The current JOURNEY-ROSTER-v52 launcher automatically assigns saved LAN profiles Local 1, 2 and 3. Keep those profiles when reconnecting; manually opened clients on the same PC need different profile selections. One Editor host and one standalone client may both use Default. These anonymous profile IDs are a foundation for future spectator rejoining; active rounds still reject joins and end on disconnect. [LAN profile details](LanIdentityGuide.md).

1. Open **Room Greybox**, enter Play mode and click **Host PvP**. Wait for the lobby to show **1/4**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. The clients open and automatically join **127.0.0.1** using your host's current UDP port. You do not need to enter the address in each window.
3. Once the Editor shows **4/4**, click **Start PvP test**. Use Alt+Tab and Esc to switch between players. The first world click captures the pointer; a separate click attacks.
4. Choose **Local PvP > Stop Launched Clients** to close these three clients. They also close when Play mode ends, scripts reload or the Editor exits. The launcher does not close the Editor or game windows it did not launch.

No new Inspector setup, download or Mac build is needed. The matching local Windows client and build receipt are supplied for this handoff. The launcher requires Windows Editor and an otherwise empty PvP lobby; it will refuse a second batch if clients are already present or still starting. Manually opened clients can still join normally.

## When a client needs rebuilding

The room build writes `Builds/Rooms/BackroomsPvP.build.json`. The launcher checks the Unity version, room protocol, a fingerprint of saved runtime/assets/settings, and both built gameplay libraries: `Assembly-CSharp.dll` and `BackroomsPvP.Rules.dll` (receipt schema 3). A missing or stale receipt produces an actionable Console message instead of launching an old client.

If that happens, stop Play mode, save your source/assets and choose **BackroomsPvP > Build Windows Room Test** once. Then return to step 1. You do not rebuild for every Play session. Editor-only script edits do not invalidate the client; saved gameplay/asset changes can. Unsaved live Inspector changes are not covered by the disk fingerprint and should not be used as a replacement for consistently saved test settings. Keep the receipt alongside the client when copying a local build.

Launch logs go to ignored `TestResults/EditorClients`. Only the processes started by this launcher are tracked for cleanup. The helper intentionally uses three real clients rather than AI or virtual players.

## Automated validation

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-EditorClients.ps1
```

These batch commands need the project closed in the Editor, or an isolated validation copy. The check runs eighteen cases against the actual receipt/binary, including stale source/protocol/Unity/hash, malformed/missing data and an actual temporary file change. It also detects a corrupt/missing rules DLL using a receipt-only copy; installed clients are not modified. It runs in a fresh Editor session after build callbacks restore temporary settings. The launcher smoke uses the same executable/argument/process path for three clients, plus a standalone test host, and checks the real twelve-phase lobby/role/movement/permission/reconnect/restart fixture. Two additional fixture-owned processes check that cleanup stops a managed client while leaving an untracked sentinel alive; the fixture then closes its sentinel itself.

Bora accepted the Launch 3 Local Clients button with the Editor host on 2026-10-24. That reported UI result is separate from the automated compilation, receipt and process-cleanup checks. The main development session uses an isolated copy and does not close your Editor. Results are recorded in `Progress.md` and `Verification/LocalPvpLauncherEvidence.txt`.

## Reported checks and current follow-up

Bora reported the local microphone setup, electrical defense and the three-client launcher working on 2026-10-24. The earlier one-time reminder was already delivered; these functional checks are no longer pending. Group camping/balance and exact unreported lifecycle details remain separate from that acceptance.

Use `CctvStationTestGuide.md` for the new survivor station and first-person spectating checks. Jumpscares remain deferred. Later ideas are collected in `DeferredFeatures.md`.

The current SERVICE-LOOP-v41 clients also include spectator smoothing and mouse/player-list selection. Use `SpectatorViewTestGuide.md` for the short check; the CCTV console is now on Room 1's west wall, away from the symbols.

In the PvP lobby/results, explicitly enable a microphone and hold **V** to talk to everyone, including with the menu open. Active rounds keep existing restrictions. [LobbyVoiceGuide.md](LobbyVoiceGuide.md) explains the pending listening check. Older v31 local clients need one rebuild; subsequent Play sessions reuse a matching receipt.

## Optional network simulation

Before hosting, **Local PvP > Simulate Network (100 ms, 20 jitter, 1% loss)** enables the development preset. The normal Launch 3 Local Clients button gives those clients the matching flag. Toggling is blocked while a transport is listening/shutting down; exiting Play mode returns it to off. A NET SIM label replaces the focus line in the FPS panel while enabled. Use `NetworkConditionsTestGuide.md` for the exact sequence and limitations. This tool does not mark the pending timed-escape manual check as passed.
