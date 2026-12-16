# Current development plan

The [game plan](GamePlan.md) says what the game is, what is built, what Bora chose for later and what is still open. This file tracks the work in progress.

Current work follows the [wall, flashlight, and handheld map plan](WallFlashlightMapPlan.md), in that order. Save new implementation plans in this `Docs` folder and link them here.

Step 1, the wall correction, follows the [wall fix plan](WallFixPlan.md). It is implemented and automatically verified. The player walkthrough is pending.

Step 2, the flashlight's first press, is done. Bora accepted it hands-on on 2026-12-14.

Step 3, the handheld map, is implemented and automatically verified as build **PAPER-MAP-v67**. Each floor's paper map is drawn from its wall collision. Bora's readability check is pending.

Next is the [chase plan](ChasePlan.md): a faster monster, a survivor sprint, a monster lunge and footsteps. Bora approved it on 2026-12-15 (decision 097). The [chase build plan](ChaseBuildPlan.md) lists the steps. Slice 1, speeds (**CHASE-SPEED-v68**), slice 2, sprint (**SPRINT-v69**), slice 3, lunge (**LUNGE-v70**), and slice 4, footsteps (**FOOTSTEPS-v71**), are implemented and automatically verified on branch `chase`. The [chase guide](ChaseTestGuide.md) says how to try each slice. The order of the work after it is in [section 8 of the game plan](GamePlan.md#8-what-happens-next).

The [checklist](Checklist.md) lists what is built and which hands-on checks are still pending. The [foundation plan](FoundationPlan.md) describes how the code should be organized.
