# Facility checkpoint — 2026-10-29

The approved **90 × 90 m facility blockout is saved, compiled and automatically verified** in RoomGreybox. Base `bd55a1d`; current room **FACILITY-v42**, original arena **LIGHT-v11**. Both matching Windows handoffs are refreshed and hash checked. No Mac build or ZIP. [FacilityLevelGuide.md](FacilityLevelGuide.md) contains the layout, native screenshots and numbered Unity steps; [FacilityLevelPlan.md](FacilityLevelPlan.md) records the shared choices.

## Implemented

Bora selected connected rooms/corridors, distributed existing stations and a dedicated holding room with two rescue approaches, then explicitly approved the larger 90 m envelope and a provisional **120-second escape countdown**. Visual redesign stays deferred while level design is developed. This supersedes the earlier 30 m size and 60-second setting.

The original southern entrance/service core connects to western Records/Security, central Relay/Maintenance and eastern Control/Loading. Forty-nine new modules use an explicit 50-node graph including an existing Relay node. Offset doorways, turns, asymmetric connections and short branches break long views. Holding has two open side entrances and closed north/south walls. The overall envelope is not a claim that every square metre is walkable.

Symbols, translation, code, CCTV, defense switch/fuse and holding destinations are distributed through the facility. Required owned scene anchors position the live CCTV/switch/fuse colliders and labels. Required local capture bounds replace confinement to the original Room 1 rectangle. Existing exit, shifting doorway, slow zone, front CCTV feeds and warning lamps remain. The three communication sectors/radio chain and current attack/rescue/life/outcome rules remain; only the approved escape duration changes. More interior acoustic areas and broader CCTV coverage are not implied.

## Verification

- Build gates pass: **5,557 level**, **12 device-binding**, **70 capture-binding**, **87 finale** and **84 development/release flavor checks**, plus the existing rules/voice/privacy/movement checks.
- Unchanged 0.15 m capsule sampling and 0.25 m connectivity precision cover the circuit, eight approaches, all module centres and current objectives. Grid travel estimates to the real landing are recorded; they do not establish human route learning, chase balance or FPS.
- Final **24-stage native matrix passes**, with **70 selected normal process exits 0**. Normal/simulated 84-command level runs each complete **29 actual owner-driven route walks**, including both roles and all eight new station/rescue approaches. Relocated code/CCTV/defense, capture/rescue, prisoner escape outcomes, actual 120-second expiry, voice/privacy, wall and lifecycle regressions pass.
- Old v41 is rejected; current v42 and three release/mixed join pairs pass. Version/mixed fixture processes are deliberately terminated after observation and are excluded from normal-exit counts. Real isolated Editor passes **four Play cycles / 108 assertions / exit 0**, with the same **three known Search indexing errors separately retained**.
- **530 authoring/script files**, **344 receipt inputs**, two gameplay DLL hashes and both Windows handoffs are checked. Network declarations remain **four behaviours / 14 variables / nine RPCs**. Rules DLL bytes, prefabs, materials, packages and project settings are unchanged. Scene delta: 660 new GameObjects / 2,916 new YAML blocks, 20 old blocks changed and 1,413 preserved.

Initial failures are preserved in [Verification/FacilityLevelEvidence.txt](Verification/FacilityLevelEvidence.txt): sandbox Unity socket initialization, stale static station references, shelving crossing a sampled route, a CCTV close-up assuming the old board orientation, and a capture-test listener left near the old holding spots. Fixes addressed the relevant source, geometry or fixture placement; privacy thresholds, movement precision, transport settings and general command timeouts were retained. A public Relay landmark was moved away from the translation board before the final build/matrix.

## Next and pending

Continue refining level design: junction readability, route density, chase/rescue travel and useful fixed-camera coverage. Human navigation, four-friend communication/balance, fresh physical listening and standalone **1440p/120 FPS** remain pending. Pending manual checks do not block resolved development. The next important expansion should be chosen together; no need to repeat physical two-computer checks for unrelated layout work.

Visual redesign, additional floors/elevators, simultaneous puzzles/solo fallback, cards/doors/traps, revival/rewards, jumpscares and Steam remain separate. AI/PvE remains outside scope. Generic spatial/acoustic authoring, topology voice fences, remaining wall/zone/lamp coordinates and journey/floor ownership are still future foundation; this map does not prove arbitrary floors. The older intermittent startup/rejoin uncertainty and known Search errors are not claimed fixed.

Project `C:/Users/Bora/Documents/Codex/Backrooms/Backrooms`; isolated `../work/attack-validation`; Unity 6000.6.6f1. Exact build/native provenance is in the facility evidence and `TestResults/facility-final-build.log`, `facility-*-runner.txt`, `facility-stages.txt`. Scratch `../work/facility-active-status.md`; orchestration `../work/facility-final-checks.ps1`; recorder `../work/record-facility.py`. Check Git log/remote for publication. Staged secret/meta scan must finish before commit; commit/push checked important changes and verify the remote.
