# BackroomsPvP: first LAN connection test

This is a development build for a technical movement test, available for Windows x64 and Apple Silicon macOS. The intended game remains four total players: one human-controlled monster and three survivors. The two-computer check does not establish a two-player game mode. This slice has no roles, puzzles, combat, flashlight, Steam or voice.

**For the current Windows + Mac test, start with `MacTestGuide.md`.** It covers transferring and launching the Apple Silicon client, then uses the same acceptance checklist below. Unity is not needed on the Mac when using the prepared app.

## Use the prepared build on two computers

1. Copy the complete `BackroomsPvP-LAN` build folder to both Windows computers, or extract the supplied ZIP on each. Keep `BackroomsPvP.exe`, `BackroomsPvP_Data`, `MonoBleedingEdge`, and the supplied DLLs together. Unity is not needed on the second computer.
2. Connect both computers to the same local network. On computer A, open Windows Terminal and run `ipconfig`. Find the **IPv4 Address** of the active Wi-Fi or Ethernet adapter, for example `192.168.1.20`. Use that address on computer B; `127.0.0.1` refers to the computer running the client and is only suitable for a same-computer test.
3. Start `BackroomsPvP.exe` on both computers. If Windows asks about network access, allow this test on your trusted **private** network. The host listens on UDP port **7777** by default. Do not disable the firewall or configure router port forwarding for this LAN test.
4. On computer A, keep port `7777` and click **Host**. On computer B, enter A's IPv4 address, keep the same port and click **Join**. A should show two total connected players, including its local player. Both players spawn as cyan capsules in the same walled test area, at different positions.
5. Click in the world outside the top-left session panel to capture the mouse. Use **WASD** to walk and the **mouse** to look. **Esc** releases the mouse so you can use the panel. Move A while B stays idle, then reverse. Look around to locate the other player; from the starting positions they are to the side of each other. Check that only the character on the computer receiving input moves and that the other computer sees that movement. There is no jumping in this slice.
6. On B press Esc and **Disconnect / Stop host**. Check that B's character disappears from A. Join again using the same address. Then stop the host on A and confirm B shows a disconnection message. Host on A again, rejoin from B, and repeat movement in both directions. Finally swap which computer hosts and repeat once.
7. Record the checklist below, including any error text. Keep voice work paused until every required check passes on these two physical computers.

## Acceptance record

2026-10-19: the user confirmed Windows-Mac joining, independent input, movement visible both ways and disconnect/rejoin/rehost all passed. Builds: the supplied Windows LAN and Apple Silicon LAN ZIPs. This is user-reported physical acceptance, separate from the automated local evidence in `Progress.md`.

| Check on separate computers | Result / observation |
| --- | --- |
| B joins A; both are in the same scene | Passed: user confirmed Mac joins; host log records remote client 1 |
| A's input moves only A; B sees A move | Passed: user confirmation |
| B's input moves only B; A sees B move | Passed: user confirmation |
| Both move at once without controlling each other | Not specifically reported as a separate scenario |
| Client disconnect/rejoin works | Passed: user confirmation |
| Host shutdown gives B a clear disconnection message | Host restart/rejoin passed; exact message wording not separately reported |
| Rehost/rejoin and repeat movement successfully | Passed: user confirmation |
| Swap host and repeat | Not specifically reported; supplemental Mac-host coverage |

Client movement waits for server updates and interpolation; no movement prediction is implemented. Record noticeable latency or camera issues rather than treating smooth Internet movement as verified.

## Unity Editor actions

The existing project is `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`. Its product name is now **BackroomsPvP**; there is no need to rename or move that directory.

1. In Unity Hub, use **Add project from disk** if needed and select that directory. Open it with **6000.6.6f1**. Let package resolution and import finish. Do not upgrade the Editor for this test.
2. Open **Window > General > Console**. Confirm there are no red compilation errors. The manifest already pins **Netcode for GameObjects 2.13.3** and **Unity Transport 2.6.0**; do not install a second networking framework.
3. Choose **BackroomsPvP > Open LAN Test Scene**. This opens `Assets/BackroomsPvP/Scenes/LanConnectionTest.unity`. The scene and player prefab are already generated; no manual component dragging is required.
4. Optional inspection: select **LAN Session**. Its NetworkManager references UnityTransport and the **LanPlayer** prefab; LanSession references **Overview Camera**. The player prefab has NetworkObject, a server-authoritative NetworkTransform, CharacterController and LanPlayer. Its local camera and body renderer are assigned; its camera/listener and controller start disabled and are enabled by network role at runtime. Leave those prefab defaults intact.
5. Enter Play mode. Click **Host** to test the Editor against a standalone client. For a client on this same computer, use `127.0.0.1`; for a second computer, use the Editor computer's LAN IPv4. Do not start two hosts on the same UDP port on one computer.
6. For a fresh standalone build, exit Play mode and choose **BackroomsPvP > Build Windows LAN Test**. The menu builds only the test scene to `Builds/LanPrototype/BackroomsPvP.exe` inside the project. Copy the entire generated folder to the other computer. Both computers must run the same build.
7. Stop Play mode, enter it again, host and reconnect. This project disables domain reload when entering Play, so this manual repeat is included in the outstanding Editor checks. The original `Assets/Scenes/SampleScene.unity` remains available.

## If connection fails

- Confirm A actually clicked Host, the host and client ports match, and B uses A's active LAN IPv4. The host's own address text box is ignored when hosting.
- Ensure both run matching platform builds from the same source. An incompatible protocol payload is rejected, and four total players is the admission limit. Steam account login is irrelevant to this LAN build.
- Check Windows Firewall allows the build/Editor on the intended private network. Guest Wi-Fi, client isolation and a VPN can prevent peers on apparently the same network from communicating.
- Use two local processes with `127.0.0.1` to distinguish a machine/network issue from a build issue. A successful local test does not prove the LAN works.
- In the Editor, capture the first red Console error. With the current settings, standalone players write `Player.log` under `%USERPROFILE%\AppData\LocalLow\DefaultCompany\BackroomsPvP\`. Preserve separate host/client logs by launching with an explicit `-logFile` path if needed.

## Automated local smoke check

The development-only `LanSmokeProbe` runs only with `-lanSmoke`. It sends synthetic inputs; do not use that flag for the manual acceptance test. Start the host, then the client within a few seconds:

```powershell
.\BackroomsPvP.exe -batchmode -nographics -lanHost -lanSmoke -lanPort 7777 -logFile host-smoke.log
.\BackroomsPvP.exe -batchmode -nographics -lanJoin 127.0.0.1 -lanSmoke -lanPort 7777 -logFile client-smoke.log
```

Use separate terminal windows (or launch the client immediately after the host). Both processes quit automatically in about 30 seconds. Each log must contain `[BPVP-SMOKE] PASS` and no `[BPVP-SMOKE] FAIL`. This checks actual two-process transport, replication, input gating, speed clamping, camera/listener activation, rejection of direct client transform requests and host shutdown. It does not check real keyboard/mouse interaction, rendered visuals, physical LAN connectivity, rehosting, four-player admission, Steam or voice.

After manual acceptance, the next small task is a sender/receiver permission table and a basic voice-routing experiment. No further roadmap stage is authorized by passing this technical test alone.
