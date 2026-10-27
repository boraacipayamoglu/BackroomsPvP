# Paused capture-anchor checkpoint — 2026-10-27

**Bora requested saving everything and stopping before resetting the PC. Do not resume implementation or tests until asked.**

Branch: `wip/capture-anchors-checkpoint`. Verified main remains `24616e5` (opt-in session diagnostics). This branch saves unfinished capture bindings separately from main.

Implemented so far: three explicit RoomCaptureSet foot anchors under RoomLayout; whole-set guards and survivor-order mapping with no unknown-player fallback; reset/capture destination preflight; markers/labels follow valid points and hide on invalid data; owner view cleanup; original default feet/appearance/heading retained. Capture damage now returns acceptance so invalid destinations do not produce successful-hit feedback. Room content marker is CAPTURE-BINDING-v33; original arena stays LIGHT-v11.

**Compiled and checked:** isolated Unity6000.6.6f1 migration exited0, no C# warnings/errors, three capsule/support checks and66 default/relocation/invalid-definition/assignment assertions passed. Saved scene adds nine nonnetworked blocks and changes only its binding and child list;236 other original blocks preserved. See [CaptureBindingCheckpoint.txt](Verification/CaptureBindingCheckpoint.txt).

**Not verified:** no v33 standalone build, actual owner attacks/rescue, malformed-live-binding atomicity, marker rendering, network relocation, rejoin/rehost, outcome regressions, old/new admission or fresh receipt check. Supplied Windows players are the checked v32/LIGHT-v11 diagnostic checkpoint and are stale for this branch. No Mac build or new manual acceptance is claimed.

## Resume next time

1. Confirm this branch and working-tree status. Read this file and Checkpoint.md. Source project is C:\Users\Bora\Documents\Codex\Backrooms\Backrooms; isolated validation is C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation. No validation player/Editor was left running intentionally.
2. Review the pending core changes, especially LanPlayerLife/Attack preflight and marker lifetime. Existing position-only heading and health/capture/rescue/protection/outcome rules must remain. Do not introduce floors/cells/rewards or other deferred mechanics.
3. Add a focused CaptureBindingProbe partial/mode to the existing four-peer lifecycle fixture. Reuse real owner attacks and two-second rescue, with all peers relocating the set by z-1 within Room1. Check target mapping, new/old locations, markers, round/rejoin/rehost. Test missing/invalid binding before reset mutation and during an actual capture attempt (including retained station lease/life/epoch/body and miss feedback).
4. Repeat relevant capture, escape, defense, station and party voice regressions, normal/simulated authored placement, compiled flavor/wire checks and real Editor cleanup. Keep the known Search errors separate; prior intermittent rejoin timeout remains unresolved, so retain stage traces if it recurs.
5. Normalize/check migrated scene semantics before final builds. Use the normal build wrapper or explicit output path for the arena; executeMethod alone defaults to Builds/LanPrototype. Verify both actual binaries, fresh schema-3 receipts and oldv32/newv33 rejection/admission before replacing supplied handoffs. No stale-arena results may count.
6. Update current guides/checklists/evidence after successful checks, then commit/push verified work and reconcile this WIP branch with main. Existing listening/UI/group/performance checks remain pending; user permits continuing across manual checks once they resume work.

Local scratch planning remains in work/next-capture-binding-plan.md, scene delta in work/capture-binding-scene.json and first migration log in the validation TestResults folder. Important source and resume information are committed here; generated Library/Temp/Builds/logs remain ignored.
