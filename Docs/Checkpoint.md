# Foundation checkpoint — 2026-10-26

Bora resumed foundation work. Important changes must be committed **and pushed**; confirm the latest main revision and clean tree when resuming. The exit checkpoint is 8585fd0; the latest commit contains the spawn slice below.

- Current room: **SPAWN-BINDING-v25**; original arena: **LIGHT-v9**. Both tested Windows builds are supplied. No Mac build is required unless a Mac test is planned.
- Authored exit bounds/warnings and four explicit spawn anchors are implemented. Admission and connected round reset share validated spawn data. Default geometry, positions, heading, roles and gameplay rules are preserved.
- Verified: 48 spawn checks, 38 room geometry checks, both builds, 10 Editor receipt checks, 26-step normal/simulated spawn fixture and related Run/Capture/Lobby/ExitBinding/ArenaMovement regressions. **26 exits 0**, including expected rejected joins. 356 source/config/script files matched validation; 248 room receipt inputs and actual runtime hash match the primary copy.
- The Unity auxiliary checks interrupted before shutdown now pass outside the restricted sandbox. Earlier compile/fixture failures and their limits remain in [spawn evidence](Verification/SpawnBindingEvidence.txt); they are not counted as passing runs.
- One earlier reconnect timeout remains unexplained; the final normal/simulated reconnects passed. Preserve the evidence and investigate if it recurs rather than calling it a proven fix.
- No new manual check required. Existing human finale/menu/mouse/wall-feel/four-friend checks remain pending in [Checklist.md](Checklist.md).

## Next small step

Characterize reset/result/disconnect races, then extract explicit one-floor lifecycle ownership/coordinator helpers while retaining the current network adapters and accepted gameplay behavior. Do not implement journey floors, prisoner return, eliminated-player recovery or rewards until their remaining rules are resolved. Room/acoustic/device/holding bindings remain pending; do not combine all spatial extractions with lifecycle changes.

Selected future direction is recorded in [CurrentRules.md](CurrentRules.md) and [FoundationPlan.md](FoundationPlan.md). Bora authorizes automatic continuation when no manual test or consequential new decision is required. The optional all-survive prize remains tentative.

## Working paths and checks

- Project: `C:\Users\Bora\Documents\Codex\Backrooms\Backrooms`.
- Isolated validation: `C:\Users\Bora\Documents\Codex\Backrooms\work\attack-validation`.
- Unity: `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe`.
- Repeatable scripts: `Scripts/Test-SpawnBinding.ps1` (optionally `-NetworkConditions -Port 8091`), existing Run/Capture/Lobby/ExitBinding tests. [Authoring guide](LevelAuthoringGuide.md).
- Scratch `work/run-spawn-validation.ps1` records the selected matrix. `record-spawn-binding.py` is a single-use append/copy helper; do not rerun blindly. Source sync helper only copies changed Assets/Scripts and supplies missing script metadata.
