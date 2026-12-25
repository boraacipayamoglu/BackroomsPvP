# Chase plan

Status as of 2026-12-16: **approved by Bora, with footsteps ([decision 097](Decisions.md)), and built** on branch `chase` as CHASE-SPEED-v68, SPRINT-v69, LUNGE-v70 and FOOTSTEPS-v71. All four slices are automatically verified on the Mac. The Windows checks and Bora's tries are pending. [Chase guide](ChaseTestGuide.md) This is step 3 of the order in [section 8 of the game plan](GamePlan.md#8-what-happens-next).

## Problem

Everyone moves at 4 m/s in every direction. A monster cannot catch a survivor who has a head start. A survivor who turns and runs within 2 m is captured by one unseen hit. Walking backwards is just as fast and costs only an injury, so it is the better move.

A good chase ends. The survivor has time to use the maze, and the monster has a reason to commit.

## Decision

Bora chose three things together on 2026-12-15: a faster monster, a survivor sprint and a monster lunge. Claude proposed the rules and numbers below, and Bora approved them with footsteps on the same day. The numbers are starting points for the playtest.

### Movement

| Rule | Proposal |
| --- | --- |
| Survivor walking | 4 m/s, as today. |
| Monster walking | 4.8 m/s. The host can choose 5.0 m/s in the lobby ([decision 137](Decisions.md)). |
| Backwards | 60% speed for everyone, also diagonally backwards. |
| Sprint | Hold **Shift** while moving forward. 5.5 m/s for up to 3 seconds. |
| Stamina | It starts to refill 1 second after the sprint ends. An empty bar takes 12 seconds to fill. After it runs empty, the survivor needs 1 second of stamina to sprint again. Only its owner sees the bar. |
| Injury | It does not slow the survivor, does not heal and does not change stamina ([decision 018](Decisions.md)). |

### Lunge

| Rule | Proposal |
| --- | --- |
| Use | The monster presses the **right mouse button**. |
| Warning | 0.3 seconds with a short growl that nearby players hear. The monster keeps walking. |
| Dash | Straight ahead for 0.44 seconds at 11 m/s, about 4.8 m ([decision 098](Decisions.md); it was 3.6 m at 9 m/s). The direction is fixed when the dash starts, so a sidestep or a corner beats it. Walls stop it. |
| Hit | The first survivor within the normal 2 m reach is hit. The seen and unseen rules are the same as for a normal attack. |
| Miss | The monster stands still for 1.5 seconds. A hit on a protected survivor counts as a miss. |
| Cooldown | 8 seconds, after a hit or a miss. |

The dash still catches a walking survivor who is 4 m ahead, and a sprinting survivor who is 3.4 m ahead, when it starts.

### After a hit

A hit that only injures stops the monster for 2 seconds. It can look around. It cannot move, attack or lunge. The normal attack keeps its 2 m reach and its 1-second cooldown after a miss.

### Slowing zone

The electrical defense halves every monster speed, including the dash.

### Footsteps

Bora approved footsteps. They are the last slice, and the rest works without them.

- A walking survivor and the monster make the same sound, heard within 12 m. Listeners know that someone is near and do not know who.
- A sprint is louder and is heard within 18 m. Only survivors sprint, so it also gives the runner away.
- Someone who stands still is silent, so an ambush still works.

This softens one line of the game plan, "Nothing shows survivors where the monster is." Bora accepted that.

## What the numbers do

A simulation ran straight chases at the game's 50 Hz. The survivor sprints whenever possible, and the monster lunges as soon as a walking target is in range. It has no corners, doors, slowing zone, lost sight or human mistakes. It leaves out the 0.3-second warning.

| Chase | 5 m lead | 10 m lead | 20 m lead | After an injury |
| --- | --- | --- | --- | --- |
| Today | Never caught | Never caught | Never caught | Never caught |
| Monster 4.6 with sprint and lunge | 12 s, 55 m | 26 s, 111 m | 55 s, 237 m | 19–29 s |
| **Monster 4.8 with sprint and lunge** | **7 s, 34 m** | **17 s, 77 m** | **36 s, 155 m** | **13–19 s** |
| Monster 5.0 with sprint and lunge | 6 s, 28 m | 12 s, 56 m | 26 s, 111 m | 9–14 s |

The table uses the first lunge (3.6 m). With the longer lunge of decision 098, the 4.8 m/s monster needs 6.7 s, 16.8 s and 35.0 s for the three leads, and 13–18 s after an injury. The simulated monster now lunges only from where even a sprint cannot escape the dash.

Each cell shows the time and the distance that the survivor runs before the hit. After an injury, the low value is for an empty stamina bar and the high value is for a full one.

Sprint makes a chase longer, so the 4.6 m/s from the first proposal is too slow. For comparison, the direct route past the Floor 2 fans is 52.5 m and the west loop is 124.5 m. At 4.8 m/s, a 10 m lead lasts past the fans but not around the loop. A survivor has to break the line of sight, reach the slowing zone or get help.

## Approaches considered

| Approach | Trade-off |
| --- | --- |
| Faster monster only | No new buttons. Long corridors are dangerous. |
| Survivor sprint only | The survivor controls the escape. The monster never closes the distance on a rested runner. |
| Monster lunge only | Favors waiting in ambush. There is less chasing. |
| **All three (chosen by Bora)** | Both sides make a timed choice. There are more numbers to balance, so they are tested together. |

## How it is built

- The host decides speed, stamina, the dash and every hit. Clients only send that **Shift** is held and that a lunge was requested.
- All numbers live in one settings asset. The host's numbers count for everyone.
- The network protocol changes, so every player needs the new build.
- There is no movement prediction. A client sees its own sprint and dash after the host answers, as it does with walking today.

Four slices, each playable on its own:

1. **Speeds.** The faster monster, slower backward movement and the stop after an injury.
2. **Sprint.** **Shift**, stamina and the bar.
3. **Lunge.** The warning, the dash, the miss and the cooldown.
4. **Footsteps.**

## How to verify

- Rule checks in the room build: every speed, the stamina limits, the lunge timing, and the simulation above with the saved numbers.
- A four-player chase test: a sprint that empties and refills, a lunge that hits, a lunge that a wall stops, a miss, the stop after an injury, the halved speeds in the slowing zone, and refused requests from the wrong role. It can be started from the Editor, so that it runs on both the Mac and Windows.
- The existing attack, capture, defense, escape, level and journey tests run again. They need Windows and stay pending until then.
- Bora tries each slice with the local clients. The balance needs the four-friend playtest.

## Not included

Crouching, quiet walking, stamina items, new monster types, a slower injured survivor and a capture scene.
