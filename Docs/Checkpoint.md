# Puzzle slots and mounted-world presentation checkpoint - 2026-10-31

**Implemented, compiled and automatically verified; current renders visually reviewed.** Base `a200e1c`. Room **FLOOR-SLOTS-MOUNTS-v49**, arena **LIGHT-v12**. Windows handoffs and schema-3 receipts are refreshed and hash checked. Use matching current clients. No Mac package or ZIP was needed.

The existing code terminal is now registered as the single supported `symbol-code` slot in an explicitly owned scene inventory. The coordinator caches inventory/source/ID and retains the existing replicated completion state. Missing or unsupported bindings deny readiness/start; restoring the same inventory preserves completion and clock. No extra puzzle, gate, item, section or floor is active. Three-puzzle count gates and the after-all-three countdown remain future data policies.

Sector A/C writing was intersecting perpendicular fins. All three sector signs now have compact backing plates on clear wall faces. Ten CCTV lenses sit at 2.75 m, with physical wall and ceiling supports. Observed areas, warning visibility, feed numbering and red active-use blinking remain. Puzzle clues and the static map are retained. Placement is authored in the Editor; no search runs in a player.

## Verification

- **20 slot / 109 presentation / 355 existing progress-policy checks** pass. Development/release builds pass **86 flavor checks** and the existing level/gameplay gates, with no C# warnings/errors.
- Normal and verified delayed/lossy four-peer progress suites each pass **38 commands**. Six invalid-start faults retain the exact lifecycle/world/player state; owner solving, duplicate rejection, inventory/owner/source loss/recovery, accepted result, disconnect/rejoin and rehost are verified.
- Normal and verified delayed/lossy CCTV suites each pass **63 commands**, including ten actual views, representative-actor visibility, clue redaction, 150 m clipping, active-use blinking, warnings, life/voice permissions and spectator cleanup. Three sign renders, ten physical mounts and ten station feeds were visually reviewed.
- The actual 120-second escape, neutral restart/rejoin, old48 rejection/current49 admission, three limited mixed-build joins and legacy arena voice pass. **26 selected normal game exits 0**; intentionally terminated compatibility fixtures are excluded.
- Real isolated Editor: **four cycles / 108 assertions / exit 0**. The same **three known Unity Search errors** remain documented separately; this is not a clean engine run.
- The validation copy matches **592 source/script files**. Both Windows handoffs match **374 receipt inputs and both gameplay DLL hashes**. Network declarations remain **4 behaviours / 14 variables / 10 RPCs**. Of 1,918 original scene blocks, **1,899 are byte-identical**; 19 expected blocks change and 197 cosmetic/inventory blocks are added. All old renderer/collider blocks and route/entry/capture anchors are preserved. No new collider or rendering camera. Materials, map image, prefabs, Rules source, packages and settings are unchanged.

The final refresh also adds an Editor-only check preflight and corrects a stale disconnected setup message. Complete compiled-instruction comparison confirms that one UI string is the only runtime difference after the four-player suites; a fresh final-build two-peer smoke run passes. Full provenance is retained in the evidence.

The initial build's outdated direct-parent sign assertion is retained and explained in [Verification/PuzzleSlotsAndMountsEvidence.txt](Verification/PuzzleSlotsAndMountsEvidence.txt). It now validates the explicitly owned mounted-sign group; required signs were not removed or skipped.

## Use and remaining work

Open Room Greybox after compilation. All references and placements are saved; no Inspector setup is needed. [PuzzleSlotsAndMountsGuide.md](PuzzleSlotsAndMountsGuide.md) has optional numbered inspection steps and the test commands. Existing human visual preference, navigation/chase/rescue balance, physical listening and standalone 1440p/120 FPS remain pending. They do not block resolved foundation work. Additional puzzles/gates/items, floors, final art/jumpscares and Steam remain deferred; AI/PvE remains outside scope.

Shared records: [Checklist.md](Checklist.md), [CurrentRules.md](CurrentRules.md), [DeferredFeatures.md](DeferredFeatures.md). Previous room layout remains preserved at `layout-facility-rooms-2026-10-30` (`02864f5`). Publication is verified separately after the staged scan.
