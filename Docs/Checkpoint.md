# Foundation checkpoint — 2026-10-26

Bora requests continued work across automatically verified steps and may defer hands-on checks. The live microphone/listening result has **not** been reported; keep it pending and avoid another audio/routing slice until checked or explicitly deferred. Independent electrical defense presentation work is now verified.

- Base: 7235565; newest main commit contains the defense prefab/view extraction and recorded floor-entry decisions. Commit and push important checked changes; verify clean tree/latest main on resume.
- Current room **DEFENSE-VIEW-v28**, original arena **LIGHT-v10**. Both checked local Windows builds supplied; no Mac build unless planned.
- Verified: clean 20-step procedural baseline; 27 new checks; 21-step normal/simulated presentation, exact 24-data-snapshot comparison/18 body captures per mode, 26-phase defense with completion barrier, Run/RoundLifecycle/Station/ArenaMovement. **24 final exits 0**; 389 source/config/script files and 270 receipt inputs/runtime matched.
- Implemented boundary: DefenseState/authority remains on the run; one explicit nonnetworked prefab/view owns local geometry/labels/colors/targets, bound/released to its owner. Scene only adds the prefab reference. Root frame is still fixed because slow-zone rules retain their old coordinates.
- Future floor policy selected: free AND imprisoned survivors enter the next floor healthy with zero captures. Eliminated survivors remain eliminated until special rescue. No floors/revival/reward implemented. Special-rescue restoration, arrival protection, failure/completion/intermission and optional prize details remain open.
- Old listening and gameplay-feel/group checks stay pending. No new manual check for this extraction. Earlier diagnostic/fixture failures remain in [evidence](Verification/DefensePresentationEvidence.txt), not passing-run counts.

## Next small foundation work

Extract the slow-zone spatial definition before moving/scaling the prefab root, or address the next explicit survivor/session ownership boundary after resolving relevant journey failure/recovery rules. Preserve current one-floor behavior and source/meta links. Do not infer new floors or recovery policy from the view refactor. See [CurrentRules.md](CurrentRules.md), [FoundationPlan.md](FoundationPlan.md) and [DefensePresentationGuide.md](DefensePresentationGuide.md).

Project `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`; validation `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`; Unity 6000.6.6f1. Repeat `Scripts/Test-DefensePresentation.ps1` (optionally `-NetworkConditions -Port 8121`) and `Scripts/Test-Defense.ps1`. Scratch `run-defview-validation.ps1` holds the matrix; the single-use recorder must not be rerun blindly. Bundled Python with Pillow is needed for image comparison; ordinary Python 3.14 handles source hashing/sync.
