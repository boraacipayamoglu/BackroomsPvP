# Terminal-controlled exit check

**Current scene: RUN-v8.** The user deferred the manual exit walkthrough on 2026-10-22 and authorized adding a shared test result and host restart. Manual gate/result acceptance remains pending. Use the numbered [combined Editor checklist](TestRunGuide.md); one Editor instance is enough, with no download or second computer.

The gate still opens automatically when the terminal is solved with **7427**; **0000** leaves it locked. In current normal play, walking about 1.5 metres beyond the gate finishes the test for everyone and freezes movement. You cannot continue the old landing-and-back walkthrough after crossing that point. The host's **Restart test** button returns existing players to Room 1, resets the panel/terminal/gate, and keeps the connections open. Click the world after restarting to resume movement. Flashlight choices and voice profiles/mutes are preserved.

Report unreadable signs, an invisible barrier after solving, walking through while locked, falling off the landing, or a reset that leaves it open. This is a simple instant-opening greybox gate; door animation and sound come later.

The landing is outside the original three-room acoustic map, so normal voice/radio is unavailable there. Restart returns players to Room 1 and restores its existing voice rules. Landing voice and final PvP victory are separate future decisions. All current neutral avatars can finish this test; diagnostic voice roles do not implement access permissions. There is no round timer or elevator.

## Automated reproduction

With Unity closed, run from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Run -BasePort 7829
./Scripts/Test-Prototype.ps1 -Suite Exit -BasePort 7830
./Scripts/Test-Prototype.ps1 -Suite Code -BasePort 7831
```

The Exit fixture uses two local processes and the normal movement/code RPC paths. It checks blocked movement before/after a wrong code, both peers' open state after a valid code, walking onto the landing, containment, reconnect and stopping/rehosting. Its `-exitSmoke` flag intentionally suppresses automatic completion in Editor/development builds only so it can check the landing's end wall. Normal Play mode does not have this exception. **Run** exercises real completion and restart without disconnecting. Physical keyboard input and human visual acceptance are separate. See `Progress.md` for performed checks and remaining limits.

RUN-v8 rejects older room clients. Use matching current code if doing an optional Editor-plus-standalone check. The original EXIT-v7 handoff is historical; no new downloadable package is required for the current Editor check.
