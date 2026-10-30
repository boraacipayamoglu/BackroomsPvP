# Continuous labyrinth / CCTV checkpoint — 2026-10-31

**Implemented, compiled and automatically verified.** Started from `02864f5`. Current room **LABYRINTH-CCTV-v47**, technical arena **LIGHT-v12**. Matching local Windows room/arena handoffs and schema-3 receipts are refreshed and hash checked. No Mac package or ZIP.

One continuous 90 × 90 m carpet/ceiling, staggered partitions, loops and open pockets replace the square-room facility. Physical labels are Sector A/B/C and Camera 01–10. Existing puzzle/support/capture/entry/exit positions and gameplay rules remain, including two holding approaches, same-sector radio and 120-second escape. The map and saved inspection paths match the new geometry. The overlapping old exit-floor renderer is disabled; its collision remains.

The previous facility is preserved at tag **`layout-facility-rooms-2026-10-30`** (`02864f5`). It can be restored without undoing the CCTV fixes. See [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md) for numbered Editor steps and restoration scope.

CCTV's far plane increases from 12 to 150 m, with real before/after renders reproducing and removing sliced distant walls. The selected physical camera blinks red while a survivor operates the station. Yellow warning lamps remain separate. The atomic station snapshot intentionally gains Camera; one owner-only selection RPC validates run/life/operator lease/range, and warnings must target the acknowledged feed. **Four NetworkBehaviours /14 NetworkVariables /10 RPCs**. Matching capabilities reject old clients.

## Verification

- Development/release: **5,595 level /333 CCTV /38 room /86 flavor** checks plus existing gates; no C# warnings/errors.
- Four-peer level: **91 commands /29 route walks**, client-owned survivor/monster paths, two rescue approaches, voice, code/exit, round reset and rehost.
- Normal and verified simulated station suites: **63 commands each**, ten actor/private-display renders and all four peers observing each camera's on/off blink; invalid/unauthorized/stale requests, warning sharing, capture/rescue/elimination, spectating, physical voice and cleanup.
- Defense, actual 120-second everyone-defeated expiry and on-time survivor win, old46 rejection/current47 admission, three limited mixed-flavor joins, legacy arena voice and final snapshot pass. **26 selected normal game exits 0**; deliberate compatibility-fixture terminations excluded.
- Real isolated Editor: **four Play cycles /108 assertions /exit 0**. The same **three known Unity Search indexing errors** remain recorded separately; this is not a clean engine run.
- Source/validation/handoffs: **571 files /366 receipt inputs /both gameplay DLLs** match. Final scene has 1,918 blocks versus baseline 4,475. The final renderer-only landing refinement preserves the other 1,917 blocks, all physics, map and both DLL bytes from the complete matrix; final builds, normal station and snapshot use the final scene.

Full evidence, retained initial failures, hashes and native screenshots: [Verification/LabyrinthTrialEvidence.txt](Verification/LabyrinthTrialEvidence.txt). The immediate pre-Play authoring preview was invalid; published images come from real native rendering.

## Pending and next step

Bora's layout preference, human navigation/chase/rescue balance, physical listening and standalone **1440p/120 FPS** remain pending. Next: assess the labyrinth's scale, density and navigation, then tune or restore it from the saved baseline. These pending checks do not block separately resolved coding work.

Future fixed journeys/final escape, shared transition voice, authored variant selection, extra floors, simultaneous puzzles/solo fallback, revival/rewards, cards/remote doors/traps, jumpscares, Steam and final art remain separate. AI/PvE remains outside scope. Current one-floor identity/result behavior is preserved; this is a trial replacement of its blockout, not a loader or variant selector.

Shared records: [CurrentRules.md](CurrentRules.md), [Checklist.md](Checklist.md), [DeferredFeatures.md](DeferredFeatures.md). Test orchestration/evidence recorders are in the local `../work` directory; Git publication is verified after the staged scan.
