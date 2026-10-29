# Exit, test completion and restart

**Current FACILITY-v42 layout:** The code terminal is now in Control; the original exit landing remains at the southern entrance rooms. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Use one Unity Editor instance. No download, standalone build, microphone or second computer is needed for this manual check.

The user accepted the exit/completion/restart walkthrough on 2026-10-22. The current PUZZLE-v9 scene adds changing mappings; use [the new puzzle checklist](PuzzleMappingTestGuide.md) to check that addition. The temporary rule remains: **the first neutral test player to reach the landing finishes the test for everyone**. This is not the final four-player PvP victory rule; gameplay roles, defeat, rescue and an elevator remain future work.

## Editor checklist

1. Open Unity 6000.6.6f1 and wait for compilation. Exit Play mode, choose **BackroomsPvP > Open Room Greybox**, then **Play > Host**. Choose **Yes** if Unity asks to register the scene. The controls should show **PUZZLE-v9**. No Inspector wiring is needed.
2. Click the world to capture the mouse. Turn Room 1's test panel **ON** with E. Choose a flashlight setting with F so you can check that it survives the restart.
3. Walk to Room 3's far exit. **EXIT - LOCKED** should block you. Submit **0000** at the code terminal: the exit stays locked.
4. Translate Room 1's symbols using Room 2's current key and submit those four digits. The answer is no longer always 7427. The terminal should show **SOLVED**, the exit should show **OPEN**, and its blue barrier should disappear automatically.
5. Walk through the exit and about 1.5 metres onto the landing. **TEST COMPLETE** should appear, movement should stop, and the mouse should become available. The first player to reach this point finishes the test for every connected player.
6. Click **Restart test**. You should return to Room 1 in the same session, with the panel **OFF** and your flashlight choice preserved. Click the world again to resume movement. Walk to Room 3: the terminal should be **AWAITING CODE** and the exit **LOCKED** and solid again.
7. Read the new Room 2 mapping, solve and finish once more, then restart again. The preceding answer must be rejected before the new puzzle is solved. You should be able to repeat this without disconnecting or pressing Host again. **Disconnect / Stop host** still ends the session when you are done.

Report a locked door you can walk through, an invisible barrier after solving, a missing/unreadable result screen, movement continuing after completion, or a restart that leaves the puzzle solved or places players incorrectly. A new hosted session also starts with an unsolved terminal, OFF panel and locked exit.

The host owns the restart button; clients see a waiting message. Restart keeps existing player connections, ownership, flashlight choices and voice diagnostic profiles/mutes. It clears unfinished code input and feedback, returns everyone to their Room 1 spawn slots and restores room-based voice routing. There is no need to repeat microphone tests for this check. The landing remains outside the three-room voice map.

## Automated reproduction

These commands are for local development verification, not prerequisites for the Editor checklist. With Unity closed, run from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Run -BasePort 7840
./Scripts/Test-Prototype.ps1 -Suite Exit -BasePort 7841
./Scripts/Test-Prototype.ps1 -Suite Code -BasePort 7842
```

The **Run** fixture uses two local processes and the real automatic completion path. It checks first-player completion, frozen gameplay, host-only restart, preserved identities/ownership, puzzle resets, old-request rejection, fresh input and a reconnect during completion. These are synthetic input checks; they do not establish human UI or keyboard acceptance. See `Progress.md` for actual recorded results.

The older **Exit** fixture passes `-exitSmoke`, which intentionally suppresses automatic completion in Editor/development builds only. That lets its collision regression walk to the landing's end wall and back. Normal Play mode and the Run fixture do not use this exception. Passing Exit alone does not verify the result screen or in-session restart.

PUZZLE-v9 rejects older room clients. Use matching current code for an optional Editor-plus-standalone check. No Mac build is required for this slice.
