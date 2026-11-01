# CCTV station and eliminated-player spectating

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current continuous labyrinth, neutral labels and server-selected red camera blink: [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). The yellow warning remains separate.

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Current protocols: **LABYRINTH-CCTV-v47** for rooms and **LIGHT-v12** for the original arena.

The earlier fixed CCTV views and yellow warning lamp were accepted by Bora on 2026-10-24. Access has changed: **free survivors use the physical Security station**; eliminated players have **first-person spectating of survivors and the monster**, with no CCTV/station/warning control.

Use [CctvStationTestGuide.md](CctvStationTestGuide.md) for numbered Editor/local-client steps, voice/hearing behavior, hit interruption, spectator switching and automated checks. Station voice/hearing follows the user's physical body; eliminated players retain no normal voice/game audio. Puzzle displays remain hidden in both remote viewing modes.

The ten distributed fixed views retain their 50-degree vertical field of view and 150 m far plane. Spectating follows a target's physical eyes and replicated look with the spectator's normal camera settings, temporarily hiding that target's capsule on that local viewer. Layer 30, CCTVHidden, excludes the private clue/terminal renderers and their shadows from remote views. Missing privacy setup shows no scene. This is normal-client render/UI filtering, not secrecy from a modified client.

Historical evidence remains in `Verification/CctvEvidence.txt`, `CctvLifecycleEvidence.txt` and `CctvWarningEvidence.txt`. Historical v43 ten-view evidence is in [CctvCoverageEvidence.txt](Verification/CctvCoverageEvidence.txt); earlier station evidence is in `Verification/CctvStationEvidence.txt`. Bora generally accepted station/spectator functionality on 2026-10-25. The user subsequently reported all supplied tests passed, explicitly accepting spectator smoothness; see [SpectatorViewTestGuide.md](SpectatorViewTestGuide.md) and `Verification/SpectatorViewEvidence.txt`. Earlier microphone, launcher and electrical-defense acceptance stands.

The ten-feed placement table and current verification are in [CctvCoverageGuide.md](CctvCoverageGuide.md). Earlier three-view acceptance remains historical; new human coverage usefulness is pending.
