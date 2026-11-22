# Monster attack and visibility

Current room protocol: **FACILITY-v42**. Attacks now apply injury/capture using these same visibility rules. Use `CaptureTestGuide.md` for the current human walkthrough. The earlier ATTACK-v12 feedback-only evidence remains historical; physical attack controls/readability have not yet been accepted.

## Rules approved 2026-10-23

- Left-click once to attack; holding the button does not repeat. The click used to capture the pointer does not attack.
- Reach is 2 metres measured eye to eye. Aim at the survivor's body with the crosshair. The first non-trigger collider must belong to a survivor; a wall blocks the attack. A miss also consumes the 1-second cooldown.
- A survivor sees the monster inside a fixed 100-degree full cone: 50 degrees from the viewing direction, horizontally or vertically, with clear line of sight to the monster's eye. Cosmetic camera FOV is separate. No flashlight or visibility hold time is required for this type.
- The server evaluates at request processing, using authoritative positions and the survivor's latest accepted look. There is no rewind or lag compensation. This rule does not infer whether a human actually noticed the monster.
- The monster sees **Miss**, **SEEN** or **UNSEEN**. A hit survivor receives the same seen/unseen result. Other players receive no attack feedback. Messages expire after 3 seconds and clear on round changes.
- Settings are centralized on the existing player component: Attack Reach, Attack Cooldown, Survivor View Angle. Defaults need no Inspector edits. Change the source prefab consistently before a future tuning test; do not tune only a client's live instance.

The user proposed a future flashlight-only monster type. It is recorded for later; the current character stays visible and the flashlight does not affect attack evaluation. Seen hits now injure or capture; unseen hits capture immediately. A captured target must be rescued, or the host must start a new round, before repeating that case.

## Quick Editor check, alone

1. Exit Play mode if necessary, wait for compilation, then choose **BackroomsPvP > Checks > Run Attack Geometry Checks**. The Console should report **PASS checks=39**.
2. Choose **BackroomsPvP > Open Room Greybox**, press Play and select **Host PvP**. Press Esc if necessary. The symbol pad and recent-symbol feed should be absent; microphone controls remain. With one player, Start stays disabled.
3. Stop hosting and choose ordinary **Host**. The technical symbol pad is still available; clicking in the world does not enable attacks in this mode.

These are UI/configuration checks. Attacking a survivor needs a running four-player role test. No second physical computer or Mac build is required.

## Manual visibility check

Follow the multiplayer setup in `CaptureTestGuide.md`. Check that facing the monster causes injury on the first hit, while facing away causes capture. Attacks through walls, beyond 2 m or aimed away must miss. Holding left-click must not repeat; the first pointer-capture click must not attack. The current monster does not depend on the flashlight. Repeat geometry cases with healthy survivors or a fresh round.

Human input, feedback readability, turning fairness and Internet latency remain separate from scripted checks.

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

The attack fixture now resets life before each geometry phase. Capture persistence, rescue and elimination are tested separately by `Test-Capture.ps1`; this reset exists only in the opt-in development fixture.
