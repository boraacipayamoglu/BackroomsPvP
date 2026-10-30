# Floor entry and Security map checkpoint — 2026-10-30

**Implemented, compiled and automatically verified.** Base `c83e3b6`; room **ENTRY-MAP-v45**, original arena **LIGHT-v11**. Matching room/arena Windows handoffs and source receipts are refreshed and hash checked. No Mac build or ZIP.

Survivors start together in the southern entrance. The random monster starts in Loading, over 50 m away with direct initial sightlines blocked. Accepted roster/roles select a separate authored destination set; full reset preflight precedes player/world mutation. Lobby admission and neutral reset positions remain. Current round starts select roles again; future journey role persistence/floors remain separate.

Security has a static north-up map, clear of its console and warning bulb, with public destinations, radio-sector colours, entrance/exit and a fixed Here marker. Amber passages can change. Existing signs/landmarks remain. No player tracking or puzzle answers. Same-sector radio, ten CCTV views, warning rules, capture/rescue and the 120-second escape remain.

[FloorEntryAndNavigationGuide.md](FloorEntryAndNavigationGuide.md) has numbered optional Unity steps. [Verification/FloorEntryAndNavigationEvidence.txt](Verification/FloorEntryAndNavigationEvidence.txt) contains measured results, retained failures and provenance; [native map render](Verification/SecurityFloorMap.png).

## Verification

- **135 entry / 69 map / 84 build-flavor checks** and existing gates pass in development/release builds, with no C# warnings/errors.
- Normal and verified simulated four-peer entry runs each pass **32 commands**: all four monster identities, actual capture/reset, invalid-start atomicity, round/rejoin/rehost and four owner-camera map renders. Saved capsule/floor support, three sightline heights, strict map framing and warning-bulb clearance pass.
- Admission26, capture/rescue51, delayed round30, station63/all-ten-feed privacy, delayed same-sector radio53, old v44 rejection/current v45 admission, three release/mixed joins, arena voice and neutral reset pass. **32 selected normal game exits 0**; deliberate compatibility terminations excluded.
- Isolated Editor **four Play cycles / 108 assertions / exit 0**. Known **three Unity Search indexing errors** remain separately recorded, not fixed or a clean engine run.
- **554 authoring/script files / 356 schema-3 receipt inputs / both gameplay DLLs** match the handoffs. Rules DLL and **four behaviours / 14 variables / nine RPCs** remain. Four old scene owner/reference blocks change; **4,379 old blocks preserved**, **22 GameObjects / 92 blocks added**. No existing collision geometry, prefab, package or project-setting change.

Initial import/lookup/framing/fixture failures and the bulb-obscured render are retained. Corrected data/fixtures and moved only the new board; no assertion/position-tolerance/transport-timeout weakening. Actual builds after whitespace-only generated-file cleanup refreshed the source receipt; tested gameplay/serialized-resource hashes were compared explicitly. No microphone opened.

## Next direction and pending acceptance

Bora selected **authored layout variants, chosen at journey start**, as future structure. No variant loader/generator or additional floor is implemented. Continue current-floor route readability and chase/rescue pacing; keep further content/floor ownership changes small and ask before unresolved mechanics. The first complete journey's floor count remains open.

Human map/navigation/camera usefulness, chase/rescue/group balance, physical listening and standalone **1440p/120 FPS** stay pending without blocking resolved work. Known Search errors and the older intermittent startup/rejoin uncertainty remain unconfirmed/unfixed. Visual redesign, additional floors/elevators, simultaneous puzzles, cards/doors/traps, revival/rewards, jumpscares and Steam remain separate. AI/PvE is outside scope.

Shared references: [CurrentRules.md](CurrentRules.md), [Checklist.md](Checklist.md), [DeferredFeatures.md](DeferredFeatures.md). Source `C:/Users/Bora/Documents/Codex/Backrooms/Backrooms`; Unity6000.6.6f1. Logs `../work/attack-validation/TestResults/entry45-final-*`; final orchestrator `../work/entry45-final-checks.ps1`; whitespace rebuild proof `../work/entry45-normalized-proof.json`; recorder `../work/record-entry45.py`. Publication is verified separately after the staged secret/meta scan.
