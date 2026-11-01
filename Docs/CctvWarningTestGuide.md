# Station-controlled CCTV warning lamps

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current continuous labyrinth, neutral labels and server-selected red camera blink: [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). The yellow warning remains separate.

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Current room protocol: **LABYRINTH-CCTV-v47**. Bora accepted the original lamp behavior on 2026-10-24. The current **free-survivor station operator** uses R/button to flash the selected feed's paired lamp for three seconds. Anyone with sight of the lamp, including the monster, can see it. All operators share the 45-second cooldown; leaving/reentering or changing operator does not clear it. A new round resets it.

Eliminated players spectate characters and cannot use this control. Station access requires no security card in this slice. There is no warning sound or automatic monster tracking.

Follow [CctvStationTestGuide.md](CctvStationTestGuide.md) for the current numbered Editor/local-client check and `Scripts/Test-CctvStation.ps1` for the automatic station/warning/spectator test. The old `-Warnings` switch is retained as an alias for the revised station suite. Historical warning evidence remains in `Verification/CctvWarningEvidence.txt`; current ten-view results are in [CctvCoverageEvidence.txt](Verification/CctvCoverageEvidence.txt).

The ten-feed placement table and current verification are in [CctvCoverageGuide.md](CctvCoverageGuide.md). Earlier three-view acceptance remains historical; new human coverage usefulness is pending.
