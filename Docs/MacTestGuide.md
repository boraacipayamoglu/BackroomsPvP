# Windows + Apple Silicon Mac LAN test

Updated 2026-10-19. This is the same small connection/movement test as the Windows build. It has no Steam dependency, voice, roles or other gameplay systems. The Mac client targets **ARM64 only**, with macOS **12.0 or newer** recorded in its build manifest; Intel Macs are not supported by this package. The Mac does not need Unity installed. The user confirmed Windows-Mac joining, independent controls, visible movement and disconnect/rejoin/rehost all passed. Mac hosting was not specifically reported.

## Transfer and connect

1. Copy **BackroomsPvP-Mac-AppleSilicon.zip** to the Mac, for example with a USB drive or file sharing. Double-click the ZIP in Finder. Keep the complete extracted folder and `BackroomsPvP.app` together. Transfer the ZIP rather than unpacking the app on Windows first: the archive preserves executable permissions.
2. Connect the Windows computer and Mac to the same local network. The Windows Wi-Fi address checked for this handoff is **192.168.2.33**; the port is **7777**. If Windows has reconnected to the network, run `ipconfig` there and use its current active IPv4 address.
3. On Windows, run the supplied `BackroomsPvP.exe` and click **Host** if it is not already hosting. Keep exactly one host using port 7777. Allow the app through Windows Firewall for the trusted private network if prompted.
4. On the Mac, double-click **BackroomsPvP.app**. This development build is not notarized for public distribution. If macOS blocks it as an unidentified developer, first attempt opening it, then go to **System Settings > Privacy & Security > Open Anyway**, authenticate if asked, and confirm **Open** for this app.
5. Allow **Local Network** access if macOS asks. If it was denied, enable BackroomsPvP in **System Settings > Privacy & Security > Local Network**, reopen the app and retry. On versions with this setting, denying it can prevent LAN connections.
6. In the Mac's session panel, replace `127.0.0.1` with **192.168.2.33**, keep port **7777**, and click **Join**. The Windows host should show **2** connected players. Both machines should show the same walled scene and a cyan remote player.
7. Click in the world outside the top-left panel to capture the pointer. Use **WASD** and the **mouse/trackpad**; **Esc** releases the pointer. Move Windows while Mac stays idle, then reverse, then move both simultaneously. Verify each computer controls only its own player and sees the other's movement.
8. On the Mac, disconnect and rejoin. Stop the Windows host and confirm the Mac receives a disconnection message. Host again, rejoin and repeat movement. Finally swap host/client: host on the Mac and enter the Mac's current LAN IP on Windows. Find that IP under the Mac's **System Settings > Network > active connection > Details > TCP/IP**. Record all results using the acceptance table in `TestGuide.md`.

The expected connection on the first pass is **Windows host 192.168.2.33:7777 <-> Mac client**. Do not use `127.0.0.1` between computers. Guest Wi-Fi or client isolation can block the test even when both machines share an SSID. Client motion has network/interpolation delay because prediction is not implemented.

## If the app will not open

If macOS specifically reports a missing executable permission, open Terminal, type `chmod +x ` (including the trailing space), then drag `BackroomsPvP.app/Contents/MacOS/BackroomsPvP` into Terminal and press Return. To locate that executable in Finder, right-click the app, choose **Show Package Contents**, then open `Contents/MacOS`. Retry opening the app. The ZIP already marks this file executable, so this should only be needed if transfer/extraction removed permissions.

Use the per-app **Open Anyway** flow above for a Gatekeeper prompt. No global security-setting changes are needed. If macOS reports the app is damaged or closes immediately, record the exact message and preserve the log rather than changing the app bundle or attempting ad hoc signing.

Mac player log: `~/Library/Logs/DefaultCompany/BackroomsPvP/Player.log`. In Finder use **Go > Go to Folder** and paste that path. For a connection failure, report the status text on both machines and whether the host player count ever reached 2.

## Rebuild in Unity (optional)

No Editor actions are required to use the prepared app. To rebuild it:

1. Open this project with **Unity 6000.6.6f1** and wait for imports to finish. Use the matching **Mac Build Support (Mono)** module; it is now installed for the Windows Editor used for this build.
2. Exit Play mode. Choose **BackroomsPvP > Build Apple Silicon LAN Test**. The build method selects ARM64 and Mono, builds only `LanConnectionTest.unity`, then restores the previous architecture/backend settings. Default output: `Builds/LanPrototypeMac/BackroomsPvP.app` inside the project.
3. Wait for `[BPVP] MAC BUILD SUCCEEDED` in the Console. A build success is not a Mac runtime pass. Preserve executable permissions when archiving the app and repeat the physical test after gameplay/networking code changes.

Sources checked 2026-10-19: [Unity macOS builds from Windows](https://docs.unity3d.com/6000.6/Documentation/Manual/macos-building.html), [Unity architecture API](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/osxstandalone/userbuildsettings/architecture), [Apple opening a trusted app](https://support.apple.com/en-us/102445), [Apple local network privacy](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy).
