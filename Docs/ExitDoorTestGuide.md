# Terminal-controlled exit check

One Unity Editor instance is enough. No download, microphone or Mac test is needed. This slice connects the accepted code terminal to a physical exit; it does not add a win screen, round timer, elevator or gameplay roles.

1. Open Unity 6000.6.6f1 and wait for compilation. Exit Play mode, choose **BackroomsPvP > Open Room Greybox**, then **Play > Host**. No Inspector wiring is needed. The controls should show **EXIT-v7**.
2. Walk through the three rooms. The new blue exit barrier is in Room 3's far end wall, straight ahead as you come through the doorway. It should say **EXIT - LOCKED** and stop you walking through.
3. At the Room 3 code terminal, submit **0000**. The exit should remain locked.
4. Submit the translated code (**7427** for this fixed test). The terminal should say SOLVED, the exit sign should say **EXIT - OPEN** with a green status light, and the blue barrier should disappear automatically. No extra E press at the door is required.
5. Walk through the exit onto the short enclosed landing, then back into Room 3. The side/end walls should keep you on the floor. Leaving and returning must not relock the door.
6. Stop the host and host again. The terminal should be unsolved and the exit locked/solid again. Solving again should reopen it.

Report unreadable signs, an invisible barrier after solving, walking through while locked, falling off the landing, or a reset that leaves it open. This is a simple instant-opening greybox gate; door animation and sound come later.

The landing is outside the original three-room acoustic map, so normal voice/radio is unavailable there in this slice. Walking back into Room 3 restores its existing voice rules. Landing voice, final escape rules and victory are separate future decisions. All current neutral avatars can walk through an open gate; diagnostic voice roles do not implement access permissions.

## Automated reproduction

With Unity closed, run from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-Prototype.ps1 -Suite Exit -BasePort 7830
./Scripts/Test-Prototype.ps1 -Suite Code -BasePort 7831
```

The Exit fixture uses two local processes and the normal movement/code RPC paths. It checks blocked movement before/after a wrong code, both peers' open state after a valid code, walking onto the landing, containment, reconnect and host restart. Physical keyboard input and human visual acceptance are separate. See `Progress.md` for performed checks and remaining limits.

EXIT-v7 rejects older room clients because their collision geometry differs. Use matching current code if doing an optional Editor-plus-standalone check. No new downloadable package is produced for this step.
