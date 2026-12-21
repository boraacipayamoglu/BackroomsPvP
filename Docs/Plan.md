# Current development plan

The [game plan](GamePlan.md) says what the game is, what is built, what Bora chose for later and what is still open. This file tracks the work in progress.

Current work follows the [wall, flashlight, and handheld map plan](WallFlashlightMapPlan.md), in that order. Save new implementation plans in this `Docs` folder and link them here.

Step 1, the wall correction, follows the [wall fix plan](WallFixPlan.md). It is implemented and automatically verified. The player walkthrough is pending.

Step 2, the flashlight's first press, is done. Bora accepted it hands-on on 2026-12-14.

Step 3, the handheld map, is implemented and automatically verified as build **PAPER-MAP-v67**. Each floor's paper map is drawn from its wall collision. Bora's readability check is pending.

Next is the [chase plan](ChasePlan.md): a faster monster, a survivor sprint, a monster lunge and footsteps. Bora approved it on 2026-12-15 (decision 097). The [chase build plan](ChaseBuildPlan.md) lists the steps. Slice 1, speeds (**CHASE-SPEED-v68**), slice 2, sprint (**SPRINT-v69**), slice 3, lunge (**LUNGE-v70**), and slice 4, footsteps (**FOOTSTEPS-v71**), are implemented and automatically verified. The [chase guide](ChaseTestGuide.md) says how to try each slice. The order of the work after it is in [section 8 of the game plan](GamePlan.md#8-what-happens-next).

The [checklist](Checklist.md) lists what is built and which hands-on checks are still pending. The [foundation plan](FoundationPlan.md) describes how the code should be organized.

After the chase comes a new Floor 1. The [Floor 1 map plan](FloorOneMapPlan.md) holds the map (decision 099). The [test floor build plan](FloorOneBuildPlan.md) is the first step: a test floor that Bora walks through alone in the Editor. The test floor is built and waits for Bora's walk ([guide](FloorOneTestGuide.md)). The game's Floor 1 is unchanged.

The new Floor 1 gets one big puzzle (decisions 109 to 124). Bora approved the [stone puzzle design](StonePuzzlePlan.md) (decision 125). It is built on the test floor first, in the steps of the [build plan](StonePuzzleBuildPlan.md). All four slices are built there, and the whole puzzle can be played alone. Bora tried the whole puzzle and changed the fire room: papers go into the fire by hand, and the hand gets hot (decision 127). Bora likes the new fire room (2026-12-20) ([how to play it](FloorOneTestGuide.md#the-stone-puzzle)).

Next, the new Floor 1 and its puzzle go into the real game for four players. Bora approved the [new floor plan](NewFloorPlan.md) on 2026-12-21 (decision 128). Steps 0 and 1 follow the [build plan](NewFloorBuildPlan.md). Steps 0 to 1c are built: a round on the new floor can be played to the end with today's code puzzle (**NEW-FLOOR-ROUND-v73**). Bora's four-window round is pending. Step 1d (cameras, defense, the Security wall map) is next.
