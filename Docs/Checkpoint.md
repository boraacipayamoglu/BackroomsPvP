# Ten-camera coverage checkpoint — 2026-10-29

Bora’s requested **ten distributed CCTV cameras are saved, compiled and automatically verified** in the 90 × 90 m RoomGreybox. Base `5236216`; room **CCTV-COVERAGE-v43**, original arena **LIGHT-v11**. Matching Windows handoffs and the schema-3 source/runtime receipt are refreshed and hash checked. No Mac build or ZIP.

See [CctvCoverageGuide.md](CctvCoverageGuide.md) for feed coverage and numbered Unity steps. The prior completed facility geometry/120-second escape evidence remains in [FacilityLevelGuide.md](FacilityLevelGuide.md) and [Verification/FacilityLevelEvidence.txt](Verification/FacilityLevelEvidence.txt).

## Current implementation

Ten local views cover Exit approach, Receiving, Security west toward Holding, Holding east, Records, Auxiliary Power, Relay north, Maintenance, Control and Loading. Select named buttons or 1–9 / 0 for feed 10 at the existing Security survivor station. Each feed has a separate visible warning lamp; one shared three-second flash / 45-second team cooldown remains. One owner camera renders the selected view; FOV/clips, voice sectors/radio chain, physical station voice/hearing, privacy, eliminated character spectating and life/outcome rules remain.

Explicit scene ownership and independent sector declarations replace camera-index-to-room assumptions. Runtime lamps follow saved signal anchors. Missing/foreign/duplicate/invalid data denies the whole set, including camera 10, with no default fallback. The recognized legacy three-view migration runs after facility authoring; custom data is preserved/refused.

## Verification

- **120 binding / 27 warning / 5,557 level / 84 flavor checks** and existing build gates pass.
- Normal and verified simulated four-peer station runs each pass **63 commands**, all ten visible-player comparisons and all ten private-display reference comparisons. Camera 10 warning, shared cooldown, body/listener ownership, hits, rescue, spectating and reset/rehost pass.
- **71-command** simulated transformed/invalid-pair suite, round lifecycle, old v42 rejection/current v43 admission, three release/mixed joins and original-arena voice pass. **18 selected normal game exits 0**; deliberate compatibility-process termination is excluded.
- Real isolated Editor passes **four Play cycles / 108 assertions / exit 0**. The same **three known Search indexing errors are separately retained**, not fixed or described as a clean engine run.
- **530 authoring/script files / 344 receipt inputs / two gameplay DLL hashes** are checked. Declarations remain **four behaviours / 14 variables / nine RPCs**. Rules DLL, prefabs, materials, packages and project settings are unchanged. Scene adds 17 GameObjects / 34 YAML blocks; only eight old camera-related blocks change and 4,341 remain byte-preserved.

[Verification/CctvCoverageEvidence.txt](Verification/CctvCoverageEvidence.txt) retains initial Records shelf clipping, an ignored station-wrapper simulation option and a same-frame test assertion failure. Fixes moved the lens, forwarded the option and observed one complete presentation frame after confirmed entry/exit. Assertion values, transport and general timeouts remain. Final builds and selected matrix were rerun after correction.

Final logs `TestResults/cctv43-reviewed-*`; orchestration `../work/cctv43-reviewed-checks.ps1`; recorder `../work/record-cctv43.py`; scratch `../work/cctv43-active-status.md`. Continue level design through junction readability, chase/rescue travel and a review of larger-floor communication. Finish the staged secret/meta scan before commit/push and verify the remote.

## Pending human checks and scope

Human navigation, ten-view usefulness, four-friend chase/rescue/communication balance, fresh physical listening and standalone **1440p/120 FPS** remain pending. They do not block resolved work. Current automated fixtures do not open a microphone. Known Unity Search indexing errors and the older unconfirmed intermittent startup/rejoin issue are not claimed fixed.

Visual redesign, additional floors/elevators, simultaneous puzzles/solo fallback, cards/remote doors/traps, revival/rewards, jumpscares and Steam remain separate. AI/PvE remains outside scope. Further spatial/acoustic authoring, wall/zone coordinates and journey/floor ownership are future foundation work. Keep current rules in [CurrentRules.md](CurrentRules.md), completed/pending work in [Checklist.md](Checklist.md), and deferred ideas in [DeferredFeatures.md](DeferredFeatures.md).

Source `C:/Users/Bora/Documents/Codex/Backrooms/Backrooms`; Unity 6000.6.6f1. Check Git log/remote for actual publication; compiled/tested status and remote publication are recorded separately.
