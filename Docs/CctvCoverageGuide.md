# Ten-camera facility coverage

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Room protocol **SECTOR-RADIO-v44**, original arena **LIGHT-v11**. The saved RoomGreybox has ten fixed views spread through the 90 x 90 m facility. Use matching current Windows clients; older room clients, including v43, are rejected. The existing Security station remains the only CCTV access point. No card is required.

| Feed / key | View | Purpose |
| --- | --- | --- |
| 1 | Exit approach | Southern exit approach and front Power route |
| 2 | Receiving | Western outer entry junction |
| 3 | Security west | Security junction and western approach toward Holding |
| 4 | Holding east | Eastern approach to Holding, supporting rescues |
| 5 | Records | Movement near the western puzzle destination |
| 6 | Auxiliary Power | Northern western switch route |
| 7 | Relay north | Northern central junction near the translation destination |
| 8 | Maintenance | Central support/fuse junction |
| 9 | Control | Eastern puzzle approach |
| 10 / 0 | Loading | Eastern outer entry junction |

Coverage is distributed rather than continuous. Walls, turns, shelving and the existing 12 m far plane leave deliberate blind spots. Cameras do not track the monster. Puzzle information stays hidden even if a feed can see a display's physical location. There are ten scene pose anchors, not ten simultaneously rendering cameras.

## Optional check in Unity

1. Open **BackroomsPvP > Open Room Greybox**, enter Play and select **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start the round at 4/4. Use a free survivor at the blue **CCTV STATION** on Security's west wall. Face the monitor within 2.5 m and press **E**.
3. Choose a named button or press **1-9**, then **0** for feed 10. The current feed is identified above the two-column selector. Ask a friend, or use another local window, to move through the covered rooms. The operator's body stays exposed at the station.
4. Press **R** to flash the selected feed's own yellow lamp for three seconds. This includes feed 10. A different feed/operator must wait for the same 45-second team cooldown. Everyone, including the monster, can see the lamp.
5. Press **E**, **Esc** or **Leave station**. Return/repeat once. Eliminated survivors retain character spectating and have no CCTV/warning access.

No Inspector setup, Mac rebuild or new two-computer acceptance gate is needed for this slice. Existing microphone opt-in, V proximity/B radio and hearing remain tied to the operator's physical body. New human feed usefulness, navigation/chase balance, fresh listening and standalone 1440p/120 FPS are pending; permission to continue is not acceptance of those checks.

## Engineering verification

The isolated Unity build checks every lens and lamp for clearance, each warning and representative standing subject for framing and unblocked sightlines, and subject capsule clearance. Pure binding checks cover all ten pairs, explicit scene ownership, independent sectors, missing tenth pose/signal, duplicates, invalid frames and transformed/renamed data. Warning checks cover every destination and exact duration/cooldown boundaries.

`Scripts/Test-CctvStation.ps1` uses four actual processes, owner requests and actual selected-camera renders. Every feed is checked against a visible replicated player, a hidden-player reference and private-display reference renders. It checks station exclusivity, physical voice/listener position, camera 10 warning replication, shared cooldown, hits, capture/rescue, eliminated spectating, stale leases, restart/rehost and cleanup. Add `-NetworkConditions -Port 8221` for the existing opt-in transport preset. No microphone is opened by these fixtures.

`Scripts/Test-CctvPoses.ps1 -NetworkConditions -Port 8222` checks all ten default/transformed views, whole-set denial for a missing last pose or signal, operator release, independent spectator privacy and retained authoring across rejoin/rehost. Only one owner camera/listener is active. Its temporary authoring changes are local on all test peers; camera transforms are not replicated gameplay.

See [CctvAuthoringGuide.md](CctvAuthoringGuide.md) for editing and [Verification/CctvCoverageEvidence.txt](Verification/CctvCoverageEvidence.txt) for final measured status, exact provenance and retained failures. Original acceptance of three-camera/lamp behavior does not establish human acceptance of these ten placements.


## Historical v43 coverage checkpoint

Final development/release builds and the selected ten-stage matrix pass: **120 binding checks, 27 warning checks, 5,557 retained level checks and 84 build-flavor checks**. Normal and verified simulated station suites each pass **63 commands** and all ten actual actor/private-display comparisons. The transformed/invalid-binding suite passes 71 commands, with separate round/compatibility/arena regressions. Eighteen selected normal game processes exit 0. The isolated Editor passes four Play cycles / 108 assertions, retaining the same three known Search indexing errors separately. Full release gameplay, physical audio, keyboard feel and FPS are not inferred.

Numbered native feed renders: [1 Exit](Verification/CctvCoverage01.png), [2 Receiving](Verification/CctvCoverage02.png), [3 Security](Verification/CctvCoverage03.png), [4 Holding east](Verification/CctvCoverage04.png), [5 Records](Verification/CctvCoverage05.png), [6 Auxiliary Power](Verification/CctvCoverage06.png), [7 Relay](Verification/CctvCoverage07.png), [8 Maintenance](Verification/CctvCoverage08.png), [9 Control](Verification/CctvCoverage09.png), [10 Loading](Verification/CctvCoverage10.png). These are 320 × 200 camera renders with a replicated test player, rather than HUD/physical-input acceptance.

Both matching local Windows handoffs and the source/runtime receipt are refreshed and hash checked. Initial Records shelf clipping, the ignored wrapper simulation flag and the same-frame test observation failure are retained with corrections in the evidence. The final matrix was rerun after correction; initial failed/mislabeled runs are not counted as final passes.
