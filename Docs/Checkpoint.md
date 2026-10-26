# Resume checkpoint — 2026-10-26

Stopped at Bora's request before computer shutdown. Completed slice: authored exit landing. Verify the latest `main` commit and clean tree before resuming; important checked changes must continue to be committed and pushed.

- Current room: **EXIT-BINDING-v24**; original arena: **LIGHT-v9**. Matching room Windows clients and receipt are supplied; the arena binary has not been refreshed in this slice; no Mac build needed unless a Mac test is planned.
- Added ExitLandingVolume with the original exact foot bounds. Missing/invalid data blocks start/reset. Exit geometry checks and warning placement follow the authored root. Existing map geometry/placement is unchanged.
- Verified 142 new checks, normal/simulated 23-step relocation runs, Run/Exit/Escape/Finale regressions and **20 normal exits 0**. Independent receipt source/runtime verification passed; fresh Editor ten-case checks are pending. Source/config/script files matched: 347; receipt inputs: 244.
- Two failed relocation-fixture attempts compared rendered client feet to an exact boundary. Corrected to exact authoritative positions plus <=1 cm replica agreement; production bounds unchanged. Details: [evidence](Verification/ExitBindingEvidence.txt).
- No new manual check is required for this slice. Existing pending finale UI, optional network-menu UI, Editor mouse, automatic-wall feel and four-friend balance checks remain in [Checklist.md](Checklist.md).

## Next small step

First retry the auxiliary arena build and fresh Editor receipt checks after restart: Unity IL Post Processor helper startup failed in the last attempt. The room build/tests and independent matching-source/runtime receipt validation passed. Do not alter source or delete caches to hide this tooling failure.

Then extract the four spawn positions from `RoomLayout.SpawnPosition` into explicit authored scene references. Preserve the current defaults, slot ownership and heading. Both initial connection approval and connected round resets must use the same validated data. Prove relocated anchors inside Room 1 are used and invalid data fails before mutating admission/reset state. Spawn authoring has **not been started**.

Other room/acoustic regions, devices and lifecycle separation remain pending. Do not introduce floors, recovery, rewards or simultaneous puzzle actions implicitly. Selected future direction is in [CurrentRules.md](CurrentRules.md); the optional all-survive reward remains tentative. Bora prefers continuing across verified steps when no manual check/decision is needed, but explicitly paused this session until tomorrow.

## Local working paths

- Project/repository: `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`.
- Isolated build/test copy: `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`.
- Unity: `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe`.
- Tracked repeatable tests: `Scripts/Test-ExitBinding.ps1` (optionally `-NetworkConditions -Port 8081`), existing Run/Exit/Escape/Finale scripts. [Authoring guide](LevelAuthoringGuide.md).
- Scratch sync/evidence helpers remain outside Git in `work`; do not rerun the append-only record/update helpers blindly. The latest helper is `record-exit-binding-evidence.py`; `prepare-wall-validation.py` only syncs current modified/untracked Assets/Scripts and creates missing script metadata.
