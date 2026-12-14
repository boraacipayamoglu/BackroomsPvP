# Wall fix plan

Status as of 2026-12-14 — Implemented and automatically verified as **WALL-FIX-v66**. The player walkthrough is pending. This is step 1 of the [wall, flashlight, and handheld map plan](WallFlashlightMapPlan.md).

## Problem

Bora's four playtest screenshots showed Floor 1 walls with steps in straight faces, thin posts beside walls, slits that look like passages, and rows of staggered fins. The industrial wings (ROUTE-STUDY-v62) traced their outlines with 314 short wall pieces on a 1 m grid, and the older labyrinth walls were never removed. Floor 1 had 405 wall colliders in three thicknesses (0.25, 0.42 and 0.45 m):

- Diagonal wing edges were built as 1 m staircases: 94 side-by-side jogs and 32 corner slits.
- 66 older walls stood 0.1 m off a wing wall.
- 233 openings were narrower than the 0.7 m player.
- 47 wall ends stuck about 0.5 m into a corridor.

Floor 2 was already clean: 74 straight 0.42 m walls. Its fan approach screen ran 1.5 cm through the corridor wall it joins.

## Decision

Bora chose to close every narrow gap, to merge fins into flat walls, to use one thickness everywhere, and to allow small route changes ([decision 092](Decisions.md)).

- Floor 1 walls are an explicit list of 237 walls in `LabyrinthWallFixAssets`. Each wall is 0.42 m thick and lies on a half-metre line, and the walls meet at square corners. Wall ends overlap the wall they join, so no corner has a slit.
- Any opening a player can see is at least 1.2 m wide. Pockets that only a 0.7 m capsule could reach are closed.
- Staircases are straight walls. Each straightening takes the smallest move, so some corners gained floor and others lost it. Floor 1's walkable area fell from 2,344 m² to 2,232 m² (−4.8 %).
- Walls that stood in places players can't reach were removed.
- Security doors stay 0.45 m. The moving shifting-wall panel keeps its tested size. Its two fixed jambs and the central sightline baffle become 0.42 m.
- Mounted items follow their wall face: boards, terminal, devices, CCTV mounts and feeds, sector signs, the Security map and the three yellow risers. Most moved 1.5–8.5 cm. The risers moved 0.99 m back to the new wall. The **SECTOR C** sign lost its wall and moves to the nearest wall that faces the corridor, at x = 35, z = 36.8.
- Two ceiling strips that crossed new walls moved off them: strip 0 0 by +0.43 m and strip 3 2 by −0.45 m.
- The 0.5 m route samples (`Cells`) keep only reachable points.
- On Floor 2, the fan approach screen now ends flush with its wall. The 1.08 m gap reported next to it lies inside that wall's thickness, so it isn't an opening.

The builder replaces the walls, re-bakes both joined wall meshes, regenerates the authored walks and the Security map, then runs the level checks. Running it again changes nothing.

## Route changes

Capsule-grid walks from the landing (the `facility-travel.txt` method):

| Target | Before | After |
| --- | --- | --- |
| Code standing feet | 104.5 m | 102.0 m |
| Fuse standing feet | 150.5 m | 148.5 m |
| Switch standing feet | 131.0 m | 131.5 m |
| Translation standing feet | 160.5 m | 159.5 m |
| Monster Loading entry | 52.5 m | 49.5 m |
| Security, Symbols, Holding rescue, Panel, Exit | unchanged | unchanged |

Both long sightlines stay blocked. Holding stays closed to the north and south, and both side entrances stay open. The floor area behind the three locked shortcuts fell from 20.5 m² to 16.5 m².

## How to verify

Automated:

- **BackroomsPvP > Checks > Run Floor 1 Wall Checks**, which the room build also runs. It checks the wall list, one thickness, no duplicate collision, the Floor 2 screen and no pocket larger than 1 m² that only a narrow capsule reaches.
- `.\Scripts\Build-Windows.ps1 -Scene Rooms`, then the fixtures listed in the [verification record](Verification/WallFixEvidence.txt).
- To repeat the before/after renders, run `BackroomsPvP.Editor.LabyrinthWallViews.Capture` in batch mode with graphics and pass `-wallViewsOut <folder> -wallViewsTag <name>`.

By hand (pending):

1. Build the room test, enter Play mode, click **Host PvP** and start a solo round.
2. Walk the wings at eye height. Look for steps in straight faces, slits, posts beside walls and wall ends in corridors.
3. Check the Holding approaches, the Security doors, the card stand and the yellow risers.
4. Check that the signs, boards, terminal and CCTV housings sit flat on their walls.
5. Start a two-floor journey and look at the fan approach screen on Floor 2.

[Before and after views](Verification/WallFix-3-east-wing-before.jpg) · [Floor 1 plan before](Verification/WallFix-floor-1-plan-before.jpg) · [Floor 1 plan after](Verification/WallFix-floor-1-plan-after.jpg) · [Verification](Verification/WallFixEvidence.txt)
