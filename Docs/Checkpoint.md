# Read-only puzzle source checkpoint - 2026-11-01

**Implemented, compiled and automatically verified.** Base `218ec3c`. Room **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. Matching Windows handoffs and schema-3 receipts are refreshed and hash checked. No Mac package or ZIP was needed.

The current puzzle coordinator now observes a read-only `IPuzzleProgressSource`, implemented by the existing code terminal using its existing replicated state/event. The authored reference is a network behaviour; current validation still accepts only one `symbol-code` slot backed by the known code terminal. There is no new puzzle, completion state, setter, RPC, adapter object or Rules assembly change. Legacy terminal aliases remain for current code input/reset/result metadata.

Notifications request a guarded reread; their boolean cannot unlock/relock a gate or restart the clock. The coordinator caches the accepted publisher for cleanup, even if public source authoring is changed. Existing lifetime, manager, identity and binding guards remain.

Bora selected permanent completion for the planned three-puzzle floor: accepted solves and gates persist for the rest of that floor despite teammate capture/elimination; unfinished simultaneous actions may reset. This is recorded in decisions 076–077. It does not bring forward three-puzzle content, gates or future latched state. Current one-puzzle completion already persists through life changes.

## Verified

- **23 slot checks**, **355 existing progress policy/binding checks**, development/release **86 flavor checks**, plus existing authoring/gameplay gates. No C# warnings/errors.
- Normal and verified delayed/lossy source runs each pass **44 commands** on four peers: seven exact invalid-start guards, actual host/client solving, misleading notification payloads, wrong producer closure/restoration, exactly one subscription, zero subscriptions after changed-source shutdown, reset/rejoin/rehost and accepted result retention.
- The 30-command delayed round suite, 35-command actual 120-second escape suite, 63-command CCTV station suite, neutral completion/restart/rejoin, old49 rejection/current50 admission, three limited mixed-flavor joins and legacy arena voice pass. **24 selected successful normal game exits 0**; initial failed run and deliberate compatibility terminations excluded.
- Isolated Editor **four cycles / 108 assertions / exit 0**, with the same **three known Unity Search errors** recorded separately. This is not a clean engine run.
- Validation matches **594 source/script files**. Both Windows handoffs match **376 receipt inputs and both gameplay DLL hashes**. Declarations remain **4 behaviours / 14 variables / 10 RPCs**. Entire scene and all **2,115 blocks are byte-identical** to base. Geometry, mounted signs/cameras, source object references, materials/map, prefabs, settings, Rules source and packages are unchanged.

## Observed unresolved issue

The first simulated source run timed out at `39|join-all`, after new source assertions and cached-publisher cleanup passed on all four peers. Host traces had three ready peers; one client remained without admission/scene sync. The unchanged full repeat and separate delayed round test passed. This identifies missing join progress, not its underlying cause. The earlier intermittent join category remains **unresolved**, with no transport/retry/timeout policy change or claimed fix. The failed runner, peer logs and diagnostic snapshot are retained in [Verification/PuzzleSourceEvidence.txt](Verification/PuzzleSourceEvidence.txt); see [JoinDiagnosticsGuide.md](JoinDiagnosticsGuide.md) and [SessionTraceGuide.md](SessionTraceGuide.md).

## Use and next work

No new Inspector setup or manual gate is required. Exit Play, allow compilation and open Room Greybox. [PuzzleSourceGuide.md](PuzzleSourceGuide.md) has numbered checks and repeat commands. Current playable content remains one code puzzle/exit in the same 90 m labyrinth. Existing human appearance/navigation/chase/rescue balance, physical listening and standalone 1440p/120 FPS remain pending.

Continue resolved foundation work; prioritize a focused investigation of the intermittent simulated rejoin before claiming repeatable network reliability. Additional puzzle mechanics/gates/items/sections, floors, final art/jumpscares and Steam remain deferred. AI/PvE stays outside scope. Shared records: [Checklist.md](Checklist.md), [CurrentRules.md](CurrentRules.md), [DeferredFeatures.md](DeferredFeatures.md). Publication is verified separately after the staged scan.
