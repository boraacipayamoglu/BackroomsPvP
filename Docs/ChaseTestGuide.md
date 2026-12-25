# Chase test

Updated 2026-12-16 for build **FOOTSTEPS-v71**. The chase has four slices: speeds, sprint, lunge and footsteps (decision 097). All numbers come from `Assets/BackroomsPvP/Settings/ChaseSettings.asset`. They are starting points for the four-friend playtest.

**Problem:** Everyone moved at 4 m/s in every direction. A monster could not catch a survivor with a head start, and walking backwards was the best escape.

**Decision:** The monster walks faster, survivors can sprint for a short time, the monster can lunge, and everyone hears nearby footsteps.

| Slice | Build | What you should see or hear |
| --- | --- | --- |
| Speeds | CHASE-SPEED-v68 | The monster walks at 4.8 m/s and survivors at 4 m/s. Moving backwards or sideways-back is 60% speed. A seen hit that injures stops the monster for 2 seconds. |
| Sprint | SPRINT-v69 | A survivor holds **Shift** to move forward at 5.5 m/s for up to 3 seconds. A bar at the bottom of the screen shows stamina. It refills in 12 seconds after a 1-second pause. Once empty, the survivor needs 1 second of stamina back before sprinting again. |
| Lunge | LUNGE-v70 | The monster presses the **right mouse button**. Players within 12 m hear a growl. After 0.3 seconds the monster dashes about 4.8 m (0.44 seconds at 11 m/s) and strikes along the way. A hit starts an 8-second cooldown. A miss, a wall or a protected survivor leaves the monster standing for 1.5 seconds. In the electrical zone the dash is half as fast. The monster's text shows **RMB: lunge \| ready** or the seconds left. |
| Footsteps | FOOTSTEPS-v71 | A survivor steps every 1.6 m and the monster every 1.92 m, so walking sounds the same for both: 2.5 steps a second. A sprint steps faster. Other players hear it through walls within 12 m, or 18 m while the walker sprints. You hear your own steps at half volume. Eliminated players hear no steps and no growl. |

## How to try it on one computer

1. Build the room client: on Windows `.\Scripts\Build-Windows.ps1 -Scene Rooms`; on the Mac **BackroomsPvP > Build Mac Room Test**.
2. Open **Room Greybox**, enter Play mode and click **Host PvP**.
3. Run **BackroomsPvP > Local PvP > Launch 3 Local Clients**. At 4/4, click **Start PvP test**.
4. Use the Editor window as the player you want to try. If the Editor is a survivor, click the monster button in the lobby to swap roles before starting.

**Speeds.** As the monster, follow a survivor down a corridor: you close the gap slowly. Walk backwards with **S**: it is clearly slower. Hit a survivor who faces you: you stand still for 2 seconds.

**Both speeds.** In the lobby the host clicks **Monster speed: 4.8 m/s (click: 5.0)** before a round. The other players read the choice. It counts for every floor and stays until the host changes it. A new session starts at 4.8. The monster's steps get longer with it, so a walk still sounds the same.

**Sprint.** As a survivor, hold **Shift** and **W**. Watch the bar empty in 3 seconds and refill. Keep **Shift** held after it empties: you walk until it has refilled a little. **Shift** does nothing while moving backwards.

**Lunge.** As the monster:

- Lunge at a survivor from behind (captured) and from the front (injured, and you stop).
- Lunge into empty space and into a wall: you stand for 1.5 seconds and cannot attack.
- Lunge again at once: nothing happens until the cooldown ends.
- After a rescue, lunge at the rescued survivor: they are protected, and it counts as a miss.
- Lunge inside the electrical zone while it is on: the dash is short.

As a survivor, judge whether the growl warns you in time to turn or sprint.

**Footsteps.** Listen with speakers or headphones. As a survivor, stand still behind a wall while another survivor walks past: you hear steps within about 12 m, and a sprint from further away. Turn your head: the steps come from the walker's side. A walking survivor and the walking monster should sound alike. Get eliminated: the steps and the growl stop.

Bora's hands-on tries of each slice are pending in the [Checklist](Checklist.md).

## Automated check

The chase test starts four hidden game copies, runs 28 steps and prints `[BPVP-CHASE-FIXTURE] PASS commands=28`. The game copies play no growl or step sound. Close Unity first, or use **BackroomsPvP > Local PvP > Run Chase Test** in the Editor.

On the Mac:

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.ChaseFixture.Run -logFile TestResults/chase-fixture.log
```

On Windows:

```powershell
.\Scripts\Test-CctvLifecycle.ps1 -Chase
```

Each run writes `peer-0..3.log` under `TestResults/Chase/<guid>/`. The `[BPVP-CHASE]` lines give the measured speeds, distances and counts.

[Chase plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt)
