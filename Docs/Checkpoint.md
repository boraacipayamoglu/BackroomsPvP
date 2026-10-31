# Floor-progress foundation checkpoint - 2026-10-31

**Implemented, compiled and automatically verified.** Base `ad4c92e`. Current room **FLOOR-PROGRESS-v48**; technical arena **LIGHT-v12**. Matching local Windows handoffs and schema-3 receipts are refreshed and hash checked. No Mac package or ZIP.

Two foundation changes are complete. First, a central read-only floor-progress projection supplies exit, countdown, neutral/PvP outcome and role-panel readiness from the current terminal. Second, a successful new round captures its starting puzzle ID; a later missing terminal reference cannot rewrite the accepted result. There is no additional replicated completion state or completion RPC. The current labyrinth still has one puzzle and one exit.

Bora selected future three-puzzle count progression: all three puzzles are available to attempt from the start; each unique solve opens the next gate; the countdown starts after all three solves. Those rules are covered by the immutable policy's data tests. New puzzles, gates, labyrinth sections, items and monster variants remain deferred; Bora explicitly chose continued foundation work. See [FloorProgressGuide.md](FloorProgressGuide.md) and decisions 072-073.

## Verified

- **355 policy/binding checks**, all completion subsets/six solve orders, duplicate/invalid rejection, count gates, all-complete eligibility, immutable reset independence and required saved ownership. Development/release builds pass **86 flavor checks** and existing gates with no C# warnings/errors.
- Normal and verified delayed/lossy four-peer progress suites each pass **35 commands**: exact invalid-start atomicity, host/client owner code, duplicate/no-clock-restart, missing owner/source closure and recovery, accepted puzzle ID retained with a null live source, disconnect/rejoin, reset and rehost.
- The delayed 30-command round lifecycle, actual 120-second everyone-defeated timeout/on-time win, the 63-command CCTV station suite (privacy, actors, blinking, life and voice), neutral completion/restart, old47 rejection/current48 admission, three limited mixed-flavor joins and arena voice pass. **24 selected normal game exits 0**; intentionally terminated compatibility fixtures excluded.
- Real isolated Editor **four Play cycles /108 assertions /exit 0**. The same **three known Unity Search errors** remain recorded separately, not fixed or called a clean engine run.
- The validation copy matches **582 source/script files**. Both Windows handoffs match **372 receipt inputs and the hashes of both gameplay DLLs**. Source/built declarations retain **4 NetworkBehaviours /14 NetworkVariables /10 RPCs**. Rules DLL intentionally adds the policy value. The scene changes one exit owner reference; **1,917 of 1,918 blocks are byte-preserved**. Geometry, map, colliders, materials, prefabs, packages and project settings are unchanged.

Initial fixture failures are retained and explained in [Verification/FloorProgressEvidence.txt](Verification/FloorProgressEvidence.txt): floating-point subtraction was the wrong exact-duration assertion; a reused disconnect command required an active round. Production clock/disconnect policy was not changed by these test corrections.

## Current world and later work

The continuous 90 x 90 m labyrinth, Sector A/B/C, ten CCTV cameras with red active-use blinking, same-sector radio, separate role entries, capture/rescue, electrical defense and one shifting wall remain. The previous room layout is preserved at `layout-facility-rooms-2026-10-30` (`02864f5`). The [friend brief](GameOverview.md) keeps its PDF as an earlier design snapshot; later gate/countdown decisions are recorded in the technical reference.

No new manual check is required by this refactor. Existing human layout/chase/rescue balance, physical listening and standalone 1440p/120 FPS remain pending. Continue resolved foundation work while keeping that distinction. Three-puzzle content, monster-specific area access, item effects/carryover, multi-floor loading/recovery, final lore/art/jumpscares and Steam need later implementation/design. AI/PvE remains outside scope.

Shared records: [CurrentRules.md](CurrentRules.md), [Checklist.md](Checklist.md), [DeferredFeatures.md](DeferredFeatures.md). Local orchestration: `../work/progress48-checks.ps1`; recorder `../work/record-progress48.py`; status `../work/progress48-active-status.md`. Publication is verified separately after the staged scan.
