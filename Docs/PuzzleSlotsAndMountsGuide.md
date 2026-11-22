# Authored puzzle slots, wall signs and CCTV mounts

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

2026-10-31, base `a200e1c`. **Implemented, compiled and automatically verified; current renders visually reviewed.** Room capability **FLOOR-SLOTS-MOUNTS-v49**, technical arena **LIGHT-v12**. The floor still has one puzzle and one exit.

## Purpose and current limits

`FloorPuzzleSlots` is the saved source inventory under the current `RoomTestRun`. Its owner and reverse binding are explicit. The only supported slot is `symbol-code`, referencing the existing `RoomCodeTerminal`. A missing/disabled/foreign inventory, unsupported ID, absent source or multiple/duplicate entries denies readiness and round reset. Additional entries cannot activate the future three-puzzle game.

The current floor-progress coordinator caches the accepted inventory, source and slot ID for its spawned lifetime. It reads completion from the terminal's existing replicated state. Missing bindings close the exit; restoring the same binding preserves progress and the original clock. Despawn detaches the cached source. Existing terminal fields remain checked compatibility aliases. There is no new completion variable, RPC, puzzle mechanic, gate, item or floor. The three-puzzle count policy remains data only.

## World presentation

The old Sector A and C labels crossed perpendicular return walls. Three compact, warm-white sector signs now sit on clear wall faces with matte backing plates. Puzzle clues, code terminal text, the static security map and the existing depth-tested label shader are retained. Every saved world-text footprint is checked against actual geometry.

All ten CCTV lenses are now 2.75 m above the floor, immediately below the 3 m ceiling. Each has a physical wall plate, support arm, ceiling plate and stem at the wall/ceiling junction. Saved placements retain their original observed locations and warning-lamp visibility within the same voice sector. Physical housings and active-use red blinking retain the existing runtime logic. No extra rendering cameras or colliders are added; the cosmetic mounts cannot block a route. The placement search runs only in an explicitly invoked Editor authoring operation, never in a player.

## Editor use

1. Exit Play, allow compilation and choose **BackroomsPvP > Open Room Greybox**. The puzzle inventory, signs, ten lens poses and supports are already saved; no Inspector assignment is needed.
2. Enter Play and use **Host** to inspect the signs while walking. The puzzle/exit technical flow is unchanged.
3. To inspect station feeds and active-camera blinking, use **Host PvP** plus **Launch 3 Local Clients**. At the CCTV station, select feeds with 1–9/0. Walk near a camera in another local window to see the red LED blink while that feed is in use. This is optional visual preference checking; no second physical computer is required.
4. **BackroomsPvP > Checks > Run Puzzle Slot Checks** validates the saved source inventory. **Run World Sign and Camera Mount Checks** checks text/wall intersections, supporting surfaces, housing clearance and retained coverage. Existing floor-progress checks still cover future count-gate policy separately.

For an optional automated repeat, first build the current Windows room player using **BackroomsPvP > Build Windows Room Test**, then run these from the project root in PowerShell. Run one command at a time; each launches and cleans up its own local test clients and leaves evidence under `TestResults`. They do not open a microphone.

```powershell
.\Scripts\Test-FloorProgress.ps1 -Port 8350
.\Scripts\Test-FloorProgress.ps1 -Port 8351 -NetworkConditions
.\Scripts\Test-CctvStation.ps1 -Port 8352
.\Scripts\Test-CctvStation.ps1 -Port 8353 -NetworkConditions
```

## Verification status

Authoring passes **20 slot checks** and **109 world-presentation checks**, plus the ten-feed wiring checks. The first build caught an older security-map check requiring signs to be direct children of the facility. It now requires the explicitly owned presentation group for mounted signs, while retaining the older direct-owner form for earlier layouts. The named signs remain required; the original failure is retained.

Normal and verified delayed/lossy four-peer progress runs each pass **38 commands**; both CCTV station runs pass **63 commands**. The actual 120-second finale, neutral restart/rejoin, old48 rejection/current49 admission, three limited mixed-build joins and legacy arena voice also pass. **26 selected normal game processes exit 0**; deliberate compatibility-fixture terminations are excluded. The isolated Editor completes **four cycles / 108 assertions / exit 0**, with the same **three known Unity Search errors** retained separately. Three sign renders, ten physical camera/support renders and all ten station feeds were inspected. Final evidence is recorded in [Verification/PuzzleSlotsAndMountsEvidence.txt](Verification/PuzzleSlotsAndMountsEvidence.txt). Human preference, navigation/chase/rescue balance, physical listening and standalone 1440p/120 FPS remain separate acceptance work.

Validation matches **592 source/script files**. Both refreshed Windows handoffs match **374 schema-3 input hashes and both gameplay DLL hashes**. Compiled declarations retain **4 NetworkBehaviours / 14 NetworkVariables / 10 RPCs**. All 1,918 original scene blocks are retained; **1,899 are byte-identical**. Nineteen expected blocks change, and 197 cosmetic/inventory blocks are added. Original renderer/collider blocks and all route/entry/capture anchors are preserved; no collider is added. Materials, map image, prefabs, Rules source, packages and project settings are unchanged.

Current render sheets: [sector signs](Verification/WorldSigns49.png), [camera supports](Verification/CameraMounts49.png), [ten station feeds](Verification/MountedCctvFeeds49.png). These document the prototype appearance, not final-art or human preference acceptance.

The new puzzle-check menu refuses Play mode or invalid initial bindings before mutation; its negative check confirms invalid source data stays unchanged. A stale disconnected setup message naming the previous build was also corrected. Every compiled method instruction was compared: that one UI string is the only runtime difference after the four-player suites. The Rules DLL is identical, and a fresh final-build two-peer completion/reset/rejoin smoke run passes.
