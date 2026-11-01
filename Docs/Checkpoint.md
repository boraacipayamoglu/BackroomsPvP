# Future departure policy checkpoint - 2026-11-01

**Selected design and data-only foundation verified. Live disconnect behavior is unchanged.** Base `6d7849b`. Current room **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. The Rules DLL adds two unused future types; refreshed Windows handoffs/receipts cover both DLLs. No Mac build or ZIP.

Bora changed the reconnect direction: a departing survivor stops counting as free/active immediately and may return only as a spectator in the ongoing journey. The remaining survivors may continue/escape; the existing no-free defeat rule applies. A monster disconnect ends the journey as **interrupted, no winner**. Everyone disconnecting ends it. Role restoration and automatic monster replacement are not selected. Decision 078 and [ReconnectPlan.md](ReconnectPlan.md) distinguish this from current behavior.

The current one-floor runtime still aborts on any disconnect and rejects joins during an active round. Live rejoining requires a stable verified participant identity, separation from connection IDs, active participation tracking, spectator admission and stale-action/lease/voice cleanup. Current host-process loss stops authority for everyone; host recovery/server migration is separate. A data eligibility function is not authentication or a reconnect implementation.

## Checked

- **38 policy cases**, **86 development/release flavor checks** and **nine Rules assembly checks** pass, with no C# warnings/errors. Two future Rules types are added while the standard-library-only boundary remains.
- Compiled comparisons preserve **132 existing types / 1,120 existing method bodies**, field/type shapes and existing gameplay. No current runtime call to the new policy types. Runtime source, whole scene/assets, packages and settings are unchanged; current protocol50 remains appropriate.
- Existing two-peer neutral completion/restart/rejoin passes **12 phases**, both exits0. This verifies existing behavior, not spectator returns. No full four-peer, physical listening, FPS, Mac or Editor Play lifecycle test was rerun for unused data rules; [PuzzleSourceGuide.md](PuzzleSourceGuide.md) preserves the earlier verified scope and limitations.
- Validation matches **598 source/script files**. Both refreshed Windows handoffs match **378 schema-3 inputs and both DLL hashes**. [Full evidence](Verification/JourneyDisconnectPolicyEvidence.txt).

No new Inspector setup or manual gate is required. The known intermittent simulated pre-admission rejoin stall remains unresolved; the prior three Unity Search errors and human appearance/balance/listening/1440p120FPS checks remain separately pending. Next foundation: verified stable participants and admission design, with the join-stall investigation before reliability claims. New playable puzzles/gates/items/floors, final art/jumpscares and Steam integration remain deferred; AI/PvE remains outside scope.
