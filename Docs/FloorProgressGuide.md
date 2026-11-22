# Floor progress and accepted puzzle context

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Started 2026-10-31 from `ad4c92e`. Implemented, compiled and automatically verified. Current room capability **FLOOR-PROGRESS-v48**; technical arena **LIGHT-v12**. The playable labyrinth still has one puzzle and one exit.

## Selected future rules

Bora selected three puzzles per floor, all available to attempt from the beginning. Each newly completed puzzle opens the next gate by completed count, regardless of which puzzle was solved. Three gates reveal substantial new labyrinth sections with possible progression equipment; access depends on the monster type. The future escape countdown begins only when all three puzzles are solved. New puzzle mechanics, sections, items and monster types remain deferred; Bora chose continued foundation work on 2026-10-31.

## Current foundation

`FloorPuzzleProgress` is an immutable, engine-independent value in the Rules assembly. It validates one-to-three-puzzle completion masks. Each unique completion awards one step; duplicate/invalid completions preserve the original value. Gate n requires n completed puzzles; escape eligibility requires all required puzzles. Default or malformed data cannot unlock a gate. This is a policy value, not a replicated state, journey save or new puzzle implementation.

`RoomTestRun` now projects the existing terminal's replicated state into a **one-puzzle** progress view. The exit, countdown, neutral completion, PvP outcome and normal role-panel message consume this central readiness decision. They no longer individually decide floor completion from that terminal. The original terminal remains the only live completion source; no second solved-state variable, completion RPC, second puzzle or additional gate is added.

The exit explicitly references its owning run. Missing/mismatched/disabled bindings deny readiness and new-round reset before player/world mutation. A late missing reference closes the gate; restoring it reads the existing source without awarding progress or restarting the countdown. A cached source subscription is detached on despawn even when the public reference has changed. The exit also checks readiness when authoring references change without a source event.

The server captures the current puzzle variant ID after a successful new-round reset, alongside the existing accepted floor identity. Round results use that accepted ID rather than a mutable terminal reference at outcome time. A missing live source can no longer replace the accepted puzzle with -1 or block a host-ended result. Despawn/rehost clears the accepted context. Existing result bytes/fields, one-floor outcomes and 120-second timing are retained.

## Editor use

1. Exit Play mode, wait for compilation and choose **BackroomsPvP > Open Room Greybox**. The exit's **Run** reference is already saved. No Inspector setup or new manual test is required.
2. Ordinary **Host** retains the solo symbol/code/exit/restart test. **Host PvP** and the local-client launcher retain the four-player flow. Use matching current Windows clients; source receipts cover both gameplay DLLs.
3. **BackroomsPvP > Checks > Run Floor Progress Checks** checks the immutable policy and current saved binding. The new policy's three-puzzle cases are data checks; they do not activate three puzzles in this scene.

## Verification boundary

The initial compile/authoring run passes **355 checks** covering every completion subset, all six solve orders, duplicates, invalid counts/masks/gates, immutable snapshots, reset independence and current owner binding. Development/release builds compile with the existing gates. Normal and verified simulated four-peer progress suites each pass **35 commands**. The delayed 30-command round lifecycle, actual 120-second escape, 63-command CCTV station, neutral restart, old47 rejection/current48 admission, three limited mixed-build joins, arena voice and isolated Editor cleanup also pass. **24 selected normal game processes exit 0**; intentionally terminated compatibility fixtures are excluded. The Editor completes **four Play cycles /108 assertions /exit 0**, retaining the known **three Unity Search errors** separately.

Two initial test observations are retained: subtracting two floating-point clock values was an inappropriate exact-duration assertion (the corrected test compares the actual deadline construction); the reused disconnect command requires an active round, so the coordinator now disconnects before explicitly ending that round. Production countdown/disconnect rules were not changed by those fixture corrections.

Full final evidence is recorded in [Verification/FloorProgressEvidence.txt](Verification/FloorProgressEvidence.txt). The maze geometry, camera positions/privacy/blink, voice routing, roles/life/rescue, materials, packages and project settings are preserved. Human layout/balance/listening and 1440p/120 FPS remain pending independently.

The validation copy matches **582 source/script files**. Refreshed Windows room/arena handoffs match **372 schema-3 receipt inputs and the hashes of both gameplay DLLs**. Compiled declarations retain **four NetworkBehaviours /14 NetworkVariables /10 RPCs**. The scene retains 1,917 of 1,918 blocks byte-for-byte; one explicit exit/run owner pointer is added. No new GameObject or geometry is required. The Rules DLL intentionally adds the immutable policy value.
