# Changing puzzle mappings

**Current FACILITY-v42 layout:** Read Records symbols, translate in northern Relay and enter in Control. See [FacilityLevelGuide.md](FacilityLevelGuide.md) for current locations and Unity steps; earlier milestone descriptions remain below.

Changing mappings were introduced in **PUZZLE-v9** and accepted by the user on 2026-10-22. The current room scene is **SERVICE-LOOP-v41**; use the ordinary **Host** technical mode for this same solo puzzle walkthrough. Host PvP is a separate four-player role test.

Use one Unity Editor instance. No download, microphone, Mac build or second computer is needed.

1. Wait for compilation, exit Play mode, then choose **BackroomsPvP > Open Room Greybox** and **Play > Host**. Accept scene registration if prompted. No Inspector wiring is needed.
2. Read Room 1's sequence: **+ X = +**. In Room 2, read the current digits for those symbols and write down the resulting four-digit code. Preserve a leading zero if present; repeated symbols give repeated digits.
3. At Room 3's terminal, enter **0000** and press E. It must be rejected and the exit must stay locked. Then enter the code you translated; the terminal should become SOLVED and the exit should open.
4. Walk onto the landing to finish, then click **Restart test**. Click the world to resume controls. Room 1's symbols stay the same, but Room 2's mapping and the resulting code must differ from the previous run.
5. Submit the previous run's code before solving the new run. It must say **Incorrect code** and leave the gate locked. Translate the new key, submit its code and finish again.
6. Stop hosting and host again. A puzzle key should appear and be solvable. During a run, walking away and returning must not change the key. Reconnecting is covered by automated local checks; a second physical computer is not needed for this manual check.

There are 720 mappings of three distinct digits from 0 through 9. Each restart excludes the preceding mapping; older mappings can return in later runs. This tests changing information and synchronization, not puzzle difficulty or replayability. No board or ordinary HUD shows the assembled answer. The host validates submissions; a modified client can still inspect replicated puzzle data, so this is not a secrecy/anti-cheat system.

## Development reproduction

With Unity closed, run these commands sequentially from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Run -BasePort 7860
./Scripts/Test-Prototype.ps1 -Suite Code -BasePort 7861
./Scripts/Test-Prototype.ps1 -Suite Exit -BasePort 7862
```

The build checks all 720 mappings and scene wiring. The Run fixture forces initial puzzle ID 0 on the host (answer 0120), reads the displayed key on each peer, checks changing mappings at two restarts, rejects the old answer with a current-run request, and preserves the mapping through reconnect. Code exercises submission validation and normal rehosting. Exit remains a collision-only fixture with automatic completion suppressed. See `Progress.md` for actual results.

The host Console/log records `[BPVP-PUZZLE] Started puzzle id=N`. To reproduce that initial mapping in a Windows development player:

```powershell
& ./Builds/Rooms/BackroomsPvP.exe -lanHost -puzzleId 0
```

Replace 0 with the reported ID (0â€“719). This debug option affects initial hosting, not in-session restart; a restart still changes the mapping. Invalid options are ignored. Normal Editor Play uses random selection. The ID identifies the mapping, not a whole gameplay replay.
