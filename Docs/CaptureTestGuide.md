# Injury, capture and held rescue

**Current layout:** capture destinations are in Holding, reached through separate west/east approaches from Security. Rescue timing and capture-count rules are unchanged. See [FacilityLevelGuide.md](FacilityLevelGuide.md).

Current room protocol: **FACILITY-v42**. Original arena: **LIGHT-v11**. Use matching builds for multiplayer. No Mac build is required for this test.

## Implemented rules

- Host PvP still starts with exactly four players and randomly selects one human monster. Ordinary Host keeps the solo puzzle/diagnostic test.
- A seen hit injures a healthy survivor. Injury persists without a movement penalty or automatic healing. Another hit captures them. An unseen hit captures immediately. Existing 2 m / 1 s / 100-degree attack rules remain.
- First capture moves the survivor to their marked HOLD spot along Room 1's north wall. They can look around, use their flashlight and speak/listen under the existing room/radio rules, but cannot walk, work the puzzle or rescue themselves.
- A free survivor must aim at the imprisoned teammate and **hold E continuously for 2 seconds**, within **2.5 m eye to eye**, with a clear first-hit ray. Release, look away, move out of range, lose focus, lose the connection's input stream or become captured: the hold resets. Injury also cancels an in-progress hold; it can then be restarted. Holds from multiple teammates do not combine.
- Rescue restores full health at the holding spot, preserves the capture count and grants **3 seconds of protection** against attacks. The survivor can immediately walk out. The monster sees protection feedback for blocked hits; those swings still consume cooldown.
- Second capture permanently eliminates the survivor for that round. Their body/collider disappear and the view switches to fixed CCTV feeds. Normal movement, interactions, flashlight and voice are unavailable. See `CctvTestGuide.md`.
- When all three survivors are imprisoned or eliminated, the host returns everyone to the connected lobby with **MONSTER WINS**. The host can start a fresh round without reconnecting. A disconnect still ends a round without awarding a win.
- Captures and rescues preserve clues, current puzzle code, solved state, panel and door. A new round resets health, capture counts, protection, positions, puzzle and panel/door.

Jumpscare visuals/audio, advanced spectator interactions, healing, balance, latency compensation and the future flashlight-only monster are outside this slice.

## Quick Editor check

1. Exit Play mode and wait for compilation. Choose **BackroomsPvP > Checks > Run Capture Checks**. The Console should report **PASS checks=25**. These are rule/snapshot checks, not a human playtest.
2. Choose **BackroomsPvP > Open Room Greybox**, press Play and click **Host PvP**. Look for three orange HOLD spots along the north wall of Room 1. One player cannot start a PvP round.
3. Stop hosting, then select ordinary **Host**. Check that the existing solo puzzle works and no capture gameplay starts. No Inspector setup is necessary.

## Manual multiplayer check on this PC

Use the Editor plus three matching local Windows clients, or four local clients. Two physical computers are unnecessary. This test is multiplayer-related, so separate clients are useful even on one PC.

1. The validated FINALE-v21 player has been placed at `Builds/Rooms/BackroomsPvP.exe` locally; no download or new build is needed for this handoff. Enter Play mode, select **Host PvP**, open that executable three times, and join **127.0.0.1:7777** from each client. Start at 4/4. Read the random roles. After future source changes, use **BackroomsPvP > Build Windows Room Test** outside Play mode when a matching client is needed.
2. Stand a survivor facing the monster in clear space. Move the monster to about 1.5 m, aim at the survivor's upper body and click once. Expect **Injured**, normal walking speed and no healing while waiting. Click again after a second: expect **Imprisoned**, capture count **1/2**, and teleport to a HOLD spot. First clicking into an unfocused game only captures the pointer; click again to attack.
3. Try walking and operating the puzzle as the prisoner: these must be blocked. Look around and use V/B voice with microphones explicitly enabled, if you are testing voice with friends. Microphones stop on focus loss; re-enable when returning. Voice is optional for this mechanical walkthrough and already has separate automated routing coverage.
4. As a free teammate, aim at the prisoner from within 2.5 m. Hold E briefly, release, then hold again: the progress must restart. Repeat while looking away or stepping out of range. A solid wall must block rescue. The monster cannot rescue.
5. Hold E steadily for two seconds. Expect **Healthy**, capture count still **1/2**, and a protection countdown. Walk out of the holding spot. During those three seconds a monster hit must be blocked.
6. After protection expires, turn the rescued survivor away from the monster and attack: expect **Eliminated**, **2/2**, no body, and no normal movement, flashlight or voice. An eliminated player cannot be rescued. A fresh healthy survivor facing away should instead be imprisoned on their first unseen hit.
7. Capture the remaining free survivors. Expect the **MONSTER WINS** lobby message. Start again: all players should be healthy, capture counts zero, the puzzle regenerated and door/panel reset. Players stay connected. Repeat with a client as monster and the Editor host as survivor when random assignment permits.

On one PC, each window must be focused for its physical controls. You do not need to move the idle prisoner while holding E in the rescuer window. No real microphone recording, jumpscare or loud test sound is part of the automated fixture.

## Automated reproduction

Close the Editor for this project before using the batch helper; ordinary Play-mode checks do not require closing it.

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Capture.ps1
./Scripts/Test-Attack.ps1
./Scripts/Test-Lobby.ps1
./Scripts/Test-Prototype.ps1 -Suite Run
```

The capture fixture runs four actual processes through host/client monster paths, injury, held rescue interruption, immunity, elimination, input denial, silent voice routing, monster outcome and restart. Test placement uses host teleports, never life resets between capture/rescue assertions. The attack fixture separately resets health before each geometry phase to isolate its original visibility/range coverage. Neither fixture proves human control feel, HUD readability, Internet fairness or four-friend balance.

## Verification status

The original CAPTURE-v13 slice was implemented and compiled in both Windows scenes. All 25 capture checks and all 24 capture phases on four actual processes passed, along with the existing regressions; all 23 test processes exited 0. See `Progress.md` and `Verification/CaptureEvidence.txt`. Human control/readability acceptance remains pending, including the earlier attack walkthrough. These automated results do not claim physical microphone or Mac testing.

User report, 2026-10-23: attacking one player, solving the puzzle and reaching the exit with two survivors did not finish PvP; attacking the remaining survivors did finish it. The monster outcome was observed in manual play. That report was against CAPTURE-v13, which had no survivor-exit outcome. FINALE-v21 now adds the agreed team escape rule; see `EscapeTestGuide.md`. Rescue hold, protection, restart and readability were not separately confirmed by this report.
