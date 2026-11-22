# Authored floor and layout identity

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current layout and CCTV behavior are updated by the reversible [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). Earlier counts/screenshots below describe their dated checkpoints. Use matching LABYRINTH-CCTV-v47 / LIGHT-v12 clients now.

Started 2026-10-30 from `5ff155a`. **Implemented, compiled and automatically verified.** Current room capability is **CONTENT-ID-v46**. The original technical arena remains **LIGHT-v11**.

The current floor now has an explicit saved identity, separate from its scene path, Unity asset name and public room labels. The server captures an immutable copy when a PvP round starts. Completed results use that accepted identity, so editing or removing the asset during a round cannot rewrite its result or prevent returning to the lobby.

| Current field | Value |
| --- | --- |
| Floor ID | `room-greybox` |
| Layout ID | `base` |
| Existing result content tag | `room-greybox` |
| Saved asset | `Assets/BackroomsPvP/Settings/FacilityContent.asset` |
| Scene reference | `RoomLayout.Content` |

The current result tag and its network field are preserved. No new network field, RPC, floor-selection menu or transition is added. The scene still runs the same one-floor game with the entrance/Loading role starts, static Security map, ten CCTV views, same-sector radio, current puzzle/life/rescue and escape rules.

## Validation and lifetime

- IDs use bounded lowercase ASCII letters/digits, with internal hyphens/underscores. They are technical keys, not player-facing display names.
- The format stores up to 32 characters for a floor ID and 24 for a layout ID. Canonical tags fit the existing fixed-string field. A base layout retains the plain floor tag; another layout uses `floor/layout`. The redundant `floor/base` spelling is rejected.
- The immutable rules value has no Unity dependency. Asset validation/deserialization creates a fresh cached copy; previously accepted copies retain their values.
- Missing, malformed or unsupported current-floor identity blocks authoritative hosting, admission and world reset before allocation or player/world changes. Authoring data is preserved for repair; it has no implicit default.
- Other valid IDs can be checked as data, but only `room-greybox/base` is currently playable. A valid alternate ID does not enable a layout or loader.
- The accepted round snapshot survives later authoring faults and is cleared on despawn/new session. A fresh round validates and captures its content again. Completed result snapshots remain independent of later joins and edits.

## Unity use

1. Exit Play mode, wait for compilation and choose **BackroomsPvP > Open Room Greybox**. The identity asset/reference is already supplied; no Inspector setup is required.
2. Use ordinary **Host** for the existing solo technical flow, or **Host PvP > Local PvP > Launch 3 Local Clients** for four-player checks. Use the refreshed matching Windows clients when available; the launcher checks its source receipt.
3. For an authoring inspection, select **Room Session** and follow its **Content** asset. The current values should match the table above. Renaming the asset does not change its identity. Changing these IDs to another layout is currently unsupported.
4. **BackroomsPvP > Checks > Run Floor Content Checks** runs the format, cache, current-capability and existing result-wire checks. Runtime fault cases are covered by the local automated suite; no destructive asset edits are needed for a manual check.

## Verification status

Final development/release builds pass **157 content checks**, **84 build-flavor checks**, nine rules-assembly checks and the existing gates, with no C# warnings/errors. Maximum-length tags pass the actual fixed-string type; canonical round trips, invalid inputs, immutable cache behavior and the saved binding are checked.

Normal and verified simulated four-peer content suites each pass **49 commands**. All four admission-fault cases are rejected without slot loss; normal clients receive detailed reasons. Accepted results survive live asset edits/removal, capture/reset, restoration/rejoin and rehost. Real shared-results voice continues under invalid live authoring. Delayed round lifecycle, all four role starts, party voice, ten-feed station privacy, old/current and mixed-build joins, arena voice, neutral reset and real Editor cleanup pass. **28 selected normal game exits 0**; compatibility fixtures are intentionally terminated and excluded. The Editor passes **four Play cycles / 108 assertions / exit 0**, retaining the known **three Unity Search indexing errors** separately.

The source/validation mirror has **567 authoring/script files** and **364 schema-3 receipt inputs**. Both gameplay DLLs match both refreshed Windows handoffs. Compiled network declarations retain four behaviours / 14 variables / nine RPCs. The scene changes one identity reference; 4,474 of 4,475 blocks are byte-preserved, with no new GameObjects or geometry. Full results and retained failures: [Verification/FloorContentEvidence.txt](Verification/FloorContentEvidence.txt).

The first simulated admission test recorded the real server rejecting an unsupported identity, but the configured packet loss dropped the detailed client rejection message. The corrected fixture observes the actual opt-in server trace without replacing NGO's single approval callback. Normal tests still require the detailed client reason; simulated remote-close results also require the correlated server rejection, complete client cleanup and unchanged host roster/allocation. Transport, retries and timeouts are unchanged. The fixture also copies the disconnect reason in the actual disconnect callback, because the installed SDK can replace it during shutdown. Both initial failed observations remain recorded.

Build receipts continue using schema 3 and both gameplay DLL hashes. The Rules DLL changes intentionally to include the identity value. Human readability, balance, physical listening and 1440p/120 FPS remain pending and do not block this foundation step.

## Selected future structure

Bora selected a fixed sequence of floors ending in a final escape, with a pool of authored layout variants chosen at journey start. Future transitions allow all four joined friends to talk together, including the monster and eliminated players; active-floor restrictions resume on arrival. Floor count, detailed final-escape rules, loading/selection, extra layouts/floors and transition gameplay remain separate decisions or work. These choices are recorded in [Decisions.md](Decisions.md), not implemented by this identity step.
