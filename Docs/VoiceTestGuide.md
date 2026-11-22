# Push-to-talk LAN voice test

Use the matching **BackroomsPvP-Voice-Windows.zip** and **BackroomsPvP-Voice-Mac-AppleSilicon.zip** builds. These use connection protocol `VOICE-v2`; the earlier movement-only builds are intentionally incompatible. No Unity or Steam installation is required on the receiving Mac.

## Start and speak

1. Close the earlier test players on both computers. Extract the new Windows ZIP on Windows and the new Mac ZIP on the Apple Silicon Mac. Preserve the complete app/build folder. Extract the Mac ZIP on the Mac so its executable permissions survive.
2. Connect both computers to the same LAN. Start the Windows player and click **Host**. Run `ipconfig` on Windows and enter its current active IPv4 address on the Mac (previously `192.168.2.33`). Use port **7777**, then **Join**. The host should show two connected players.
3. Use headphones on both computers to avoid feedback. In the right-hand **VOICE TEST** panel, click **Enable microphone**. On the Mac, allow microphone access if prompted. If denied, enable BackroomsPvP under **System Settings > Privacy & Security > Microphone**, then restart the app if macOS requests it. On Windows, check **Settings > Privacy & security > Microphone** if capture does not start. The input button cycles microphones; after changing it, enable the microphone again.
4. Click the world between the panels to capture the pointer. Hold **V** while speaking for proximity, or **B** for radio. Release the key to stop transmitting. B takes priority if both are held. **Esc** releases the pointer and stops transmission. The microphone level updates while transmitting, and **Sent** counts outgoing voice packets. The other computer's **Received** count should increase when the route is allowed.
5. Start with both players as **Survivor / Free / Area 0**, with the host in **Room 1** and client in **Room 2**. These are the default diagnostic profiles. Take turns speaking with V while standing near each other, then with B. Both directions, including hearing on the host, must work.

Microphone capture starts only after Enable microphone. It stops on Disable microphone, disconnect, an ineligible transmitting profile, or application focus loss. **Re-enable it after switching away and returning.** Voice samples stay in short volatile capture/playback buffers and are never written to files. Capturing while enabled is distinct from transmitting: speech is sent only while the selected push-to-talk key is held with the pointer captured and the app focused.

If a macOS trust prompt blocks the development app, attempt opening it and use **System Settings > Privacy & Security > Open Anyway** for this app. Allow Local Network access when prompted. The build is not notarized for public distribution.

## Exercise the recipient rules

Only the host can change diagnostic profiles. In the right panel, **Profile** cycles Free survivor -> Imprisoned survivor -> Eliminated survivor -> Monster -> Free survivor. **Room** cycles 1, 2, 3; **Area** toggles 0 and 1. These buttons simulate voice inputs and do not implement captures, gameplay roles or room geometry. Each change clears queued playback and updates both computers.

1. **Proximity boundary:** keep both profiles free, Area 0. Hold V and move apart toward opposite sides of the 20-unit test floor. Speech must stop beyond 8 Unity units; use B to verify adjacent-room radio still works at a distance. Move close again and retest V.
2. **Acoustic separation:** while nearby, change one player to Area 1. V must be blocked both ways. B must still work when rooms are adjacent. Restore Area 0.
3. **Radio chain:** set rooms 1 and 3. B must be blocked both ways. Set rooms 2 and 3; B must work both ways. Same-room radio is blocked in this test; same-room speech uses V.
4. **Monster:** make the client Monster. The client must hear the free host's V nearby, but the monster cannot transmit and receives no B radio. Switch the monster back to Free when finished, and re-enable its microphone.
5. **Imprisoned:** make one survivor Imprisoned. Proximity and adjacent-room radio must still work both ways under their normal area/range rules.
6. **Eliminated:** make one survivor Eliminated. Neither normal channel may be sent or heard by that player. Repeat with the host eliminated to check host playback restrictions. Restore Free profiles and re-enable microphones.
7. **Mute:** use **Mute all received voice**, then a specific **Mute player** checkbox. The muted audio must stop; Received may still count permitted packets, because these are local listening preferences. Unmute and confirm normal hearing resumes. No voice is routed to players forbidden by the gameplay policy, regardless of these checkboxes.
8. **Repeat:** disable microphones, disconnect/rejoin, enable again, and repeat both channels. Stop and restart the host, rejoin, and repeat. Confirm no old speech replays after reconnect or profile changes. Recheck independent WASD/mouse controls while testing voice.

## Acceptance record

**Accepted 2026-10-20 based on the user's physical Windows/Mac report.** The user confirmed all eight numbered recipient-rule/repeat checks above. These results were reported by the user, not independently observed by the assistant. See `VoiceAcceptance.md`.

| Check on Windows and Apple Silicon Mac | Result |
| --- | --- |
| Both apps launch and reconnect | Passed: user reported working voice and repeat |
| Microphone capture and push-to-talk | Passed in normal use; device switching and permission-denial recovery not separately reported |
| Proximity boundary and acoustic separation | Passed: user confirmed checks 1 and 2 |
| Radio chain | Passed: user confirmed check 3 |
| Monster restrictions | Passed: user confirmed check 4 |
| Imprisoned and eliminated restrictions | Passed: user confirmed checks 5 and 6 |
| Mute | Passed: user confirmed check 7 |
| Rejoin/rehost and repetition | Passed: user confirmed the documented repeat step |
| Focus-loss handling | Not separately reported |

Measured delay, detailed sound quality, device names/OS versions and permission-denial recovery were not reported. These supplemental checks remain separate from the accepted basic routing milestone. Original build ZIPs retain the pending checklist from the 2026-10-19 handoff; this document and `VoiceAcceptance.md` contain the later user result.

## Logs and Unity actions

Windows log: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\BackroomsPvP\Player.log`.
Mac log: `~/Library/Logs/DefaultCompany/BackroomsPvP/Player.log`.
Logs contain connection/state markers, not microphone samples. A custom `-logFile` path keeps runs separate.

No Inspector changes are required. The existing LAN session adds the voice components automatically at runtime.

1. Open this project in **Unity 6000.6.6f1** and let compilation finish.
2. Choose **BackroomsPvP > Checks > Run Voice Audio Checks**. Expect the 165 policy checks and 7 PCM/buffer/resampling checks to pass.
3. Choose **BackroomsPvP > Open LAN Test Scene**, enter Play, and Host or Join. Enable the microphone only when ready to speak.
4. To rebuild, exit Play mode and use **Build Windows LAN Test** or **Build Apple Silicon LAN Test**. Both now include the voice slice. The Mac microphone purpose is configured in Player Settings; verify it in the generated app manifest when changing build settings.

## Automated synthetic transport check

The development-only `-voiceSmoke` option injects a synthetic 400 Hz tone; it never opens a microphone. Launch a Windows host and client a few seconds apart using a spare port:

```powershell
.\BackroomsPvP.exe -batchmode -lanHost -voiceSmoke -lanPort 7788 -logFile voice-host.log
.\BackroomsPvP.exe -batchmode -lanJoin 127.0.0.1 -voiceSmoke -lanPort 7788 -logFile voice-client.log
```

Both processes should exit with code 0 and `[BPVP-VOICE-SMOKE] PASS phases=12`. It checks real packet forwarding, blocked routes, host reception, muted playback admission, profile transitions and verified server distances. It also injects malformed/replay/forged packets and a rate-limit burst. `consumed` reports samples consumed by the audio callback if a device is available; it does not establish that anyone heard the sound. Never use `-voiceSmoke` for the physical microphone acceptance test.

Sources checked 2026-10-19: [Unity Microphone.Start](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Microphone.Start.html), [macOS microphone purpose setting](https://docs.unity3d.com/6000.6/Documentation/Manual/PlayerSettings-macOS.html), [Apple app trust controls](https://support.apple.com/en-us/102445).
