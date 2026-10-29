# Same-sector-only radio checkpoint — 2026-10-29

**Implemented, compiled and automatically verified.** Base `077372e`; room **SECTOR-RADIO-v44**, original technical arena **LIGHT-v11**. Matching local Windows room/arena handoffs are refreshed and hash checked. No Mac build or ZIP.

## Current behavior

Bora chose radio only within the same sector. The saved communication asset explicitly links 1→1, 2→2 and 3→3; all cross-sector routes are removed, including former adjacent links. B has no distance limit within valid same-sector coverage. Proximity, microphone opt-in/PTT/mute, roles/life, shared lobby/results voice and physical CCTV-station voice remain. Ten CCTV views, lamps, geometry, capture/rescue and escape are unchanged. No room-by-room acoustic partitions were added.

[SameSectorRadioGuide.md](SameSectorRadioGuide.md) has the rule table and numbered optional Unity checks. Generic graph validation now permits explicit same-endpoint links, retains known/unique endpoint guards and bounds capacity including self-links. Current playable data still requires the exact three-sector mapping; unsupported definitions deny spatial voice/start/reset/admission safely. The technical arena retains its old adjacent chain. Rules DLL changes intentionally; input/revision algorithms and wire shape remain.

## Verification

- Final development/release builds pass **3,621 policy / 555 graph / 42 asset / 84 flavor checks** and existing build gates, with no C# warnings/errors.
- Four-peer normal and verified simulated radio runs each pass **53 commands**: long-distance pairs in all sectors, adjacent/nonadjacent/outside denial, physical station sector while viewing feed 10, individual/all mute, monster denial, actual imprisonment/rescue/elimination, both host/client monster roles, round/rejoin/rehost.
- Normal/simulated bounds (**75 commands each**) and continuity (**50 each**), shared party voice, station privacy, technical symbols, old v43 rejection/current v44 admission, three release/mixed joins and original-arena voice pass. **36 selected normal game exits 0**; deliberately terminated compatibility fixtures are excluded.
- Real isolated Editor passes **four Play cycles / 108 assertions / exit 0**. The known **three Search indexing errors are separately retained**, not fixed or described as a clean engine run.
- **535 authoring/script files / 346 schema-3 receipt inputs / both gameplay DLL hashes** match the handoffs. Network declarations remain **four behaviours / 14 variables / nine RPCs**. Scene, prefabs, materials, packages and project settings are unchanged.

[Verification/SameSectorRadioEvidence.txt](Verification/SameSectorRadioEvidence.txt) preserves the initial invalid odd-generation unit fixture and its correction, plus the incomplete continuity run from the interrupted session. The latter has no accepted final pass. Completed stages were preserved and the incomplete suite rerun without changing thresholds/timeouts/transport. No microphone was opened.

## Next selected step

Bora selected **survivors together at the entrance, monster elsewhere without direct sightlines**, and a **static Security floor map plus world signs and landmarks**. [FloorEntryAndNavigationPlan.md](FloorEntryAndNavigationPlan.md) records the approved scope and first authored placements. These are planned, not implemented by this radio checkpoint.

Continue resolved work across pending manual checks. Human live listening, map/camera usefulness, chase/rescue/group balance and standalone **1440p/120 FPS** stay pending. The older intermittent startup/rejoin uncertainty remains unconfirmed/unfixed. Visual redesign, more floors/elevators, simultaneous puzzles, cards/doors/traps, revival/rewards, jumpscares and Steam stay separate. AI/PvE remains outside scope.

Current rules: [CurrentRules.md](CurrentRules.md). Shared checklist/deferred ideas: [Checklist.md](Checklist.md), [DeferredFeatures.md](DeferredFeatures.md). Prior ten-view and facility evidence remains in [CctvCoverageGuide.md](CctvCoverageGuide.md) and [FacilityLevelGuide.md](FacilityLevelGuide.md).

Source `C:/Users/Bora/Documents/Codex/Backrooms/Backrooms`; Unity 6000.6.6f1. Final logs `../work/attack-validation/TestResults/radio44-*`; bounded continuation `../work/radio44-resume-checks.ps1`; recorder `../work/record-radio44.py`. Publication is checked separately with Git log/remote after the staged secret/meta scan.
