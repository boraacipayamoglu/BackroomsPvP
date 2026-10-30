# Floor-content identity checkpoint — 2026-10-30

**Implemented, compiled and automatically verified.** Base `5ff155a`; room **CONTENT-ID-v46**, technical arena **LIGHT-v11**. Matching Windows room/arena handoffs and schema-3 source receipts are refreshed and hash checked. No Mac build or ZIP.

The current floor explicitly binds `FacilityContent.asset`: **room-greybox / base**, with the established result content tag **room-greybox**. Immutable engine-independent IDs are separate from scene paths/display names. Only the current floor/layout is playable; alternate valid IDs are data only. Missing/malformed/unsupported data denies authoritative host/admission/reset before allocation or player/world mutation.

A successful new-round preflight captures immutable content for the accepted round. Outcome recording uses that snapshot; asset edits/removal after start cannot rewrite or block the accepted result. Despawn/new session clears it. Completed results remain independent of subsequent joins/restored authoring. Existing gameplay, role starts, map, ten CCTV views, same-sector radio,life/rescue and escape are unchanged.

[FloorContentGuide.md](FloorContentGuide.md) has authoring details and numbered optional Unity steps. [Verification/FloorContentEvidence.txt](Verification/FloorContentEvidence.txt) retains measured results and initial failures.

## Verification

- Development/release builds pass **157 content / 84 build-flavor / nine rules-assembly checks**, plus existing gates, with no C# warnings/errors.
- Normal and verified simulated four-peer content suites each pass **49 commands**: malformed/missing/unsupported floor/layout reset guards, actual capture/reset, late edits/removal, immutable original result identity/roster/departure, four actual admission denials without slot loss, callback-time reasons, restored/rejoined clients and rehost. Three real shared-results voice checks per run pass while live authoring is unsupported.
- Delayed round30,role-entry32,party51,station63/all-ten-feed privacy,old45rejection/current46admission,three release/mixed joins,arena voice and neutral reset pass. **28 selected normal game exits 0**; deliberately terminated compatibility fixtures excluded.
- Real isolated Editor **four Play cycles / 108 assertions / exit 0**. The same **three known Unity Search indexing errors** are recorded separately, not fixed or called a clean engine run.
- **567 authoring/script files / 364 receipt inputs / both gameplay DLLs** match the handoffs. Rules DLL intentionally adds the identity value; existing input/revision/communication algorithms remain. Compiled network declarations retain **four behaviours / 14 variables / nine RPCs**. The scene changes one reference; **4,474 of 4,475 blocks preserved**, no new GameObjects/geometry/material/prefab/package/settings changes.

Initial simulated failures distinguished real server rejection from a dropped reason packet, then exposed an SDK reason overwritten during shutdown. The DEBUG fixture now captures real server trace and callback-time client reason; it never replaces NGO's approval callback. Normal detailed-message checks, authoritative rejection/offline/no-allocation checks and verified-simulation requirements remain. Production guard/transport/retry/timeout behavior is unchanged. No microphone opened.

## Selected future structure and next work

Bora selected **a fixed sequence ending in a final escape**, **authored variants chosen at journey start**, and **shared voice for all four joined friends during future transitions**, including monster/eliminated players. Active-floor restrictions resume on arrival. Floor count, sequence contents, detailed final escape/loading and transition gameplay remain open or unimplemented. This checkpoint adds no floor, loader or new voice phase.

Continue small authored-content/spatial/lifecycle steps toward those choices. Human map/navigation/camera usefulness,physical listening,chase/rescue/group balance and standalone **1440p/120 FPS** remain pending without blocking resolved work. Known Search errors and older intermittent startup/rejoin uncertainty remain unconfirmed/unfixed. Visual redesign,additional floors,simultaneous puzzles,cards/doors/traps,revival/rewards,jumpscares and Steam remain separate; AI/PvE is outside scope.

Shared records: [CurrentRules.md](CurrentRules.md),[Checklist.md](Checklist.md),[DeferredFeatures.md](DeferredFeatures.md). Source `C:/Users/Bora/Documents/Codex/Backrooms/Backrooms`; Unity6000.6.6f1. Final orchestrator `../work/content46-final-checks.ps1`; logs `../work/attack-validation/TestResults/content46-final-*`; recorder `../work/record-content46.py`; scratch `../work/content46-active-status.md`. Publication is checked separately after the staged secret/meta scan.
