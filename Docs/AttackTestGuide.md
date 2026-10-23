# Monster attack feedback

Current room protocol: **ATTACK-v12**. This is a hit-detection and visibility test, with no damage, injury, capture, jumpscare or rescue. It runs only during the existing four-player **Host PvP** role test. Ordinary **Host** remains the solo puzzle/diagnostic mode.

## Rules approved 2026-10-23

- Left-click once to attack; holding the button does not repeat. The click used to capture the pointer does not attack.
- Reach is 2 metres measured eye to eye. Aim at the survivor's body with the crosshair. The first non-trigger collider must belong to a survivor; a wall blocks the attack. A miss also consumes the 1-second cooldown.
- A survivor sees the monster inside a fixed 100-degree full cone: 50 degrees from the viewing direction, horizontally or vertically, with clear line of sight to the monster's eye. Cosmetic camera FOV is separate. No flashlight or visibility hold time is required for this type.
- The server evaluates at request processing, using authoritative positions and the survivor's latest accepted look. There is no rewind or lag compensation. This rule does not infer whether a human actually noticed the monster.
- The monster sees **Miss**, **SEEN** or **UNSEEN**. A hit survivor receives the same seen/unseen result. Other players receive no attack feedback. Messages expire after 3 seconds and clear on round changes.
- Settings are centralized on the existing player component: Attack Reach, Attack Cooldown, Survivor View Angle. Defaults need no Inspector edits. Change the source prefab consistently before a future tuning test; do not tune only a client's live instance.

The user proposed a future flashlight-only monster type. It is recorded for later; the current character stays visible and the flashlight does not affect attack evaluation. Everyone remains Free after every hit. Repeat attacks do not secretly accumulate damage.

## Quick Editor check, alone

1. Exit Play mode if necessary, wait for compilation, then choose **BackroomsPvP > Run Attack Geometry Checks**. The Console should report **PASS checks=39**.
2. Choose **BackroomsPvP > Open Room Greybox**, press Play and select **Host PvP**. Press Esc if necessary. The symbol pad and recent-symbol feed should be absent; microphone controls remain. With one player, Start stays disabled.
3. Stop hosting and choose ordinary **Host**. The technical symbol pad is still available; clicking in the world does not enable attacks in this mode.

These are UI/configuration checks. Attacking a survivor needs a running four-player role test. No second physical computer or Mac build is required.

## Optional manual attack check on this PC

1. Exit Play mode and choose **BackroomsPvP > Build Windows Room Test** once to produce a matching local player. No download or Inspector setup is needed. Old LOBBY-v11 players cannot join ATTACK-v12.
2. Enter Editor Play mode and select **Host PvP**. Open `Builds/Rooms/BackroomsPvP.exe` three times; each client joins **127.0.0.1**, port **7777**. Wait for 4/4 and use **Start role test** on the host. The monster is random; read each window's role.
3. In a survivor window, stand in an open part of Room 1 facing the monster. In the monster window, move within about 1.5 metres, aim at the survivor's torso, and left-click. Read the bottom-left **SEEN (no damage)** feedback on both involved windows.
4. Turn the survivor away, then repeat: expect **UNSEEN**. Looking far upward should also change the result. Switching the flashlight on/off should not affect a straight-ahead seen result.
5. Try from more than 2 metres, aim away, and try through a solid partition: expect **Miss** only on the monster. Rapid clicks should produce at most one evaluation per second, and holding should not repeat. Esc/UI clicks and the first mouse-capture click must not attack.
6. On the host, press Esc and **End role test / return to lobby**, then start another role test. Old hit feedback must be gone and the first valid attack should work immediately. Everyone can still move and use their existing role's controls after hits.

Physical clicking, feedback readability, human turning fairness and Internet latency are separate from scripted network tests. They are not claimed passed until checked.

## Reproduce automated verification

With this project's Unity Editor closed, run from its root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Attack.ps1
./Scripts/Test-Lobby.ps1
./Scripts/Test-Prototype.ps1 -Suite Run
./Scripts/Test-Prototype.ps1 -Suite Symbols
```

Alternatively build/test a separate source copy to keep an existing Editor session open. Copy Assets, Packages, ProjectSettings and Scripts; do not share Library/Temp between Editors. Run the commands sequentially. The attack suite is silent and does not activate the microphone. Its opt-in development fixture uses deterministic host/remote monster assignments to cover both RPC paths; normal UI starts remain random and require four ready players.

The attack fixture has 19 phases across four real network processes, plus a fifth ordinary-Host rejection check. It covers seen/unseen with lights off/on, 49/51-degree boundaries independent of a 20/140-degree camera FOV, vertical look, reach, walls, misses, a burst during cooldown and a later accepted hit, forbidden roles, malformed aim, lobby/technical-mode rejection, stale requests/feedback, and role/round reset. This fixture does not test human keyboard/mouse events, public-Internet conditions or a full PvP match.

Actual results and limits are recorded in `Progress.md` and `Verification/AttackEvidence.txt`.
