# Verification snapshots

Filtered results of the automatic checks are kept here, so the repository holds evidence without Unity logs or built players. The [checklist](../Checklist.md) links each feature to its record. Records made before the labyrinth layout (2026-10-31) were removed on 2026-12-14, except the ones that a guide still cites. The removed records are in the Git history at commit `54850b5`.

Machine-specific absolute paths in these records identify the original local runs. They are not requirements for a fresh checkout.

## Records, newest first

- [HandheldPaperMapEvidence.txt](HandheldPaperMapEvidence.txt) (2026-12-14): PAPER-MAP-v67 handheld paper maps drawn from the wall collision. The Editor and build checks with their controls, the four-player handheld-map fixture with the dot measured at eight check points, and the launcher, journey and arena runs. Bora's readability check is pending.
- [WallFixEvidence.txt](WallFixEvidence.txt) (2026-12-14): WALL-FIX-v66 wall, level and build checks, and the four-player level, journey, navigation, security and handheld-map fixtures on the corrected walls.
- [FlashlightFirstPressEvidence.txt](FlashlightFirstPressEvidence.txt) (2026-12-14): First-press shader counts in a cold Editor with and without the warm-up, and the journey, security, arena and launcher runs.
- [RouteStudyEvidence.txt](RouteStudyEvidence.txt) (2026-11-30): Route lengths and sightlines for the Holding rescue and the Floor 2 fan junction, the level suite and the Editor launcher, as preparation for the shared-layout playtest.
- [LocalPvpLauncherEvidence.txt](LocalPvpLauncherEvidence.txt) (2026-12-15): The newest entry is the first run of the Mac room client on a Mac: 61 build check lines, 21 receipt checks and four hidden clients passed. Bora accepted the hands-on Mac check the same day. The 2026-10-24 entry covers the room build and fresh-session Editor compilation, ten matching-build receipt cases, four successful real-player lobby runs through the launcher path and two scoped-cleanup probes. All 253 source/config/script files match the validation project; 313 local build files and 178 copied-receipt inputs were hash verified. Includes the resolved Input System temporary-preload receipt mismatch. The Editor Play-mode menu click, microphone hardware and defense human/balance checks were pending at that time. It had no Mac build or ZIP.
- [VoiceFloorEvidence.txt](VoiceFloorEvidence.txt) (2026-11-21): The voice topology and codec checks, two-floor replay tests, version admission, and Windows handoff.
- [VentilationFloorEvidence.txt](VentilationFloorEvidence.txt) (2026-11-21): The layout, collision and sightline checks, four-player journeys, and Windows launcher verification.
- [FloorTwoRadioEvidence.txt](FloorTwoRadioEvidence.txt) (2026-11-21): The junction checks, four-player radio tests, Windows compatibility and Editor launcher.
- [FloorFitEvidence.txt](FloorFitEvidence.txt) (2026-11-21): FLOOR-FIT-v61 repairs of overlapping wall pairs on both floors, with the Unity checks and the four-client journeys.
- [VoiceAreasEvidence.txt](VoiceAreasEvidence.txt) (2026-11-10): The saved volume conversion, authored geometry and Editor checks, and real four-player normal and simulated voice routing.
- [WallAnchorEvidence.txt](WallAnchorEvidence.txt) (2026-11-09): Authored frame, relocated wall movement, occupancy, compatibility and launcher checks.
- [SecurityAccessEvidence.txt](SecurityAccessEvidence.txt) (2026-11-09): Host-approved intermission, card and shortcut authority, camera voice and aim, room geometry and compatibility checks.
- [IndustrialLabyrinthEvidence.txt](IndustrialLabyrinthEvidence.txt) (2026-11-09): Saved materials and landmarks, geometry comparison, Unity previews, CCTV, compatibility and launcher checks.
- [CodeWindowEvidence.txt](CodeWindowEvidence.txt) (2026-11-09): The shader render, actual keyboard entry, multiplayer code and restart regressions, and launcher validation.
- [CctvFinishEvidence.txt](CctvFinishEvidence.txt) (2026-11-09): Ten textured housings and rear brackets, all ten rendered views, saved scene comparison, four-player station regression and refreshed Windows room launcher check.
- [SpectatorRejoinEvidence.txt](SpectatorRejoinEvidence.txt) (2026-11-07): Live admission, camera and action permissions, outcome regressions, compatibility and Editor runs.
- [JourneyEvidence.txt](JourneyEvidence.txt) (2026-11-07): Timed progression, prisoner and spectator rules, synthetic voice, older-client rejection and Editor checks.
- [PuzzleSourceEvidence.txt](PuzzleSourceEvidence.txt) (2026-11-01): Read-only source contract, guarded notifications, wrong-source/subscription cleanup, unchanged scene/wire proof, selected lifecycle regressions and retained unresolved simulated rejoin failure.
- [LanIdentityEvidence.txt](LanIdentityEvidence.txt) (2026-11-01): Persistent anonymous LAN profiles, bounded server registry, actual duplicate/rejoin/process-restart checks, gameplay/compatibility/Editor regressions and retained simulated join failure. No live spectator admission.
- [JourneyRosterEvidence.txt](JourneyRosterEvidence.txt) (2026-11-01): Original identities/roles versus connection modes, atomic accepted start, life separation, closed snapshot retention, real multiplayer/Editor regressions and no live spectator-rebind call.
- [JourneyDisconnectPolicyEvidence.txt](JourneyDisconnectPolicyEvidence.txt) (2026-11-01): Selected future spectator-only returns and departure outcomes, 38 policy cases, additive unused Rules types, existing-code comparison and two-peer regression. No live reconnect activation.
- [PuzzleSlotsAndMountsEvidence.txt](PuzzleSlotsAndMountsEvidence.txt) (2026-10-31): One-source inventory guards, backed wall signs, ten wall/ceiling camera supports, current render sheets and selected multiplayer/Editor/compatibility checks.
- [LabyrinthTrialEvidence.txt](LabyrinthTrialEvidence.txt) (2026-10-31): Reversible continuous labyrinth/CCTV47, source/receipt proofs, 29 actual walks, normal/simulated camera activity/privacy/clip renders, gameplay regressions and known Editor errors.
- [FloorProgressEvidence.txt](FloorProgressEvidence.txt) (2026-10-31): One-puzzle coordinator and immutable accepted puzzle ID, 355 data/binding checks, normal/simulated 35-command progress fixtures, unchanged network/scene geometry proofs, refreshed source receipts and selected lifecycle/gameplay regressions.
- [PartyVoiceEvidence.txt](PartyVoiceEvidence.txt) (2026-10-27): 2,995 scope/codec/parser/input checks, normal/simulated 51-command four-peer voice, retained round/station/lobby/arena behavior, old/current and release/mixed admission, repeated rehosting and real Editor cleanup. Physical listening remains pending; known engine errors and the earlier intermittent simulated join limitation remain explicit.
- [MouseControlsEvidence.txt](MouseControlsEvidence.txt) (2026-10-25): Local sensitivity/inversion, standalone UI apply/restart/reset observations, Windows builds, single-host camera and local two-process movement/ownership regressions, and matching launcher receipts. Editor physical-input feel remains a manual check.
- [AutomaticWallEvidence.txt](AutomaticWallEvidence.txt) (2026-10-25): AUTO-WALL-v22 build, continuous bidirectional doorway rules, cooldown/snapshot/teleport checks, real four-player crossings and safety waits, selected regressions and matching local-client receipts. New manual feel and four-human balance remain separate checks.

## Pictures

The 19 pictures show the current floors: the wall-fix plans and views, the floor-fit repairs, the lighting, the elevator cabin, the route layouts, the eye-height views, the fan corner, the handheld paper map of each floor as its carrier sees it, and the flashlight's first frame.
