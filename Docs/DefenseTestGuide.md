# Electrical-defense prototype

Bora reported this functional test working on 2026-10-24. New station microphone behavior and group balance are separate checks.
Current room protocol: **FACILITY-v42**. Use matching current room players; ESCAPE-v14 cannot join. The original arena stays LIGHT-v11. No new Inspector setup, scene regeneration, Mac build or download ZIP is required.

## Approved rules

- A separate **SLOW ZONE** switch in **Auxiliary Power** (sector 1) activates the marked floor area in the original front Power room near the exit approach.
- The zone lasts **8 seconds**, halving only the monster's horizontal walking speed while their feet are inside it. Survivors keep normal speed. Attacks and vision still work. The zone does not block movement or doorways.
- The shared **20-second cooldown starts at activation**. Holding E on the switch does not repeatedly activate it.
- The monster can attack the **DEFENSE FUSE** in **Maintenance** (sector 2) using the current **2 m reach / 1 s attack cooldown**. One valid hit breaks it and immediately ends the effect. A broken fuse blocks activation.
- A free survivor aims at the broken fuse within **2.5 m**, with clear line of sight, and holds **E for 2 seconds**. Release, invalid range/aim, stale input or a life transition cancels that survivor's progress. Holds do not combine.
- Repair restores the fuse. It does not activate the zone or clear the existing cooldown. A new round restores an intact, ready fuse. Capturing a player does not erase puzzle or defense progress.
- The system is active only during Host PvP rounds. Ordinary Host retains the accepted technical puzzle flow. Prisoners still do not block the remaining free survivors winning at the exit.

The marked zone covers x **7.5–12.5**, z **−4.5–−0.5** at floor level. Switch center: **(−23, 1.55, 75.25)**. Fuse center: **(3, 1.55, 35.25)**. Both are separate from the accepted E test panel and clue boards.

## Unity and local-player check

1. Stop Play mode and wait for compilation. Choose **BackroomsPvP > Checks > Run Defense Checks**; expect **PASS checks=18**. These check rules/serialization, not human controls or rendered appearance.
2. Open **Room Greybox**, enter Play mode and select **Host PvP**. Use **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start at 4/4 and read the random roles.
3. Move a survivor to the **SLOW ZONE** switch in Auxiliary Power. Aim and press E once. Expect an eight-second active countdown and a cyan area beside the original front Power exit approach.
4. Walk the monster into/out of the area during activation. Inside should be slower; outside should return to normal. A survivor in the same area should remain at normal speed. When the effect expires, the monster should return to normal everywhere.
5. Try the switch before twenty seconds have elapsed since activation: it should remain on cooldown. After that time it can activate again.
6. Activate again, then aim the monster at the Maintenance fuse and attack from about 1.5 m. Expect a broken fuse, red status and immediate loss of the slow effect. Survivors cannot use the switch while it is broken.
7. Aim a free survivor at the broken fuse and hold E. Release before two seconds: it must stay broken and progress reset. Hold for the full two seconds: it should become online. Check that repair neither auto-activates nor skips any remaining cooldown. Monsters and prisoners cannot repair it.
8. During another repair, capture the repairer before completion: the fuse must stay broken. A different free survivor can start a new independent repair. Check an obstructed/out-of-range attempt also fails.
9. End/start a round: all players stay connected, the fuse becomes intact/ready and the zone is off. Disconnecting a participant during an active effect must return the others to the interrupted lobby with no slowdown.

Use Esc to switch windows; the first click into the world captures the pointer, and a separate click attacks. No second physical computer is needed for this multiplayer check. The local current client is supplied after automated validation; after future source edits use **Build Windows Room Test** outside Play mode for matching clients.

## Automated check and remaining validation

```powershell
.\Scripts\Test-Defense.ps1
```

The development fixture uses four real connections, server teleports for placement, owner movement/interaction/attacks and continuously held repair input. Its 26 phases cover monster-only slowdown, leaving/expiry, actual cooldown timing, fuse break, repair release/retry, walls/range/roles, capture interruption, stale round/fuse epochs, a remote monster, a host repairer and disconnect. No AI or microphone input is used. Logs are ignored under `TestResults`.

Actual build and fixture results are recorded in `Progress.md` and `Verification/DefenseEvidence.txt`. Human placement, labels, click/hold feel, four-friend usefulness and camping/balance remain separate checks. Eight/twenty/two seconds and half speed are provisional. No blindness, hard wall, elevator, next floor, prisoner revival or additional escape finale is included.
