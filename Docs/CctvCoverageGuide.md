# Ten-camera facility coverage

Current foundation: **PUZZLE-SOURCE-v50**, arena **LIGHT-v12**. [Read-only puzzle source guide](PuzzleSourceGuide.md); earlier version/count statements below are dated checkpoints.

Latest saved foundation/presentation: **FLOOR-SLOTS-MOUNTS-v49** / arena **LIGHT-v12**. [Authored puzzle slots and mounted signs/CCTV](PuzzleSlotsAndMountsGuide.md); earlier version counts below are dated checkpoints.

Latest foundation/current room capability: **FLOOR-PROGRESS-v48**, arena **LIGHT-v12**. [Floor progress](FloorProgressGuide.md) preserves the current one-puzzle world; earlier evidence/version counts below are dated checkpoints. Use matching current clients.

Current layout and CCTV behavior are updated by the reversible [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). Earlier counts/screenshots below describe their dated checkpoints. Use matching LABYRINTH-CCTV-v47 / LIGHT-v12 clients now.

> Radio update: B reaches survivors only in the operator’s physical sector, regardless of selected feed. Cross-sector radio is disabled. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).

Room protocol **LABYRINTH-CCTV-v47**, original arena **LIGHT-v12**. The saved RoomGreybox has ten fixed views spread through the 90 x 90 m facility. Use matching current Windows clients; older room clients, including v45, are rejected. The physical survivor station remains the only CCTV access point. No card is required.

| Feed / key | View | Purpose |
| --- | --- | --- |
| 1 | Camera 01 | Southern exit approach |
| 2 | Camera 02 | Western outer entry junction |
| 3 | Camera 03 | Console junction and western approach toward Holding |
| 4 | Camera 04 | Eastern approach to Holding, supporting rescues |
| 5 | Camera 05 | Movement near the western puzzle destination |
| 6 | Camera 06 | Northern western switch route |
| 7 | Camera 07 | Northern central junction near the translation destination |
| 8 | Camera 08 | Central support/fuse junction |
| 9 | Camera 09 | Eastern puzzle approach |
| 10 / 0 | Camera 10 | Eastern outer entry junction |

Coverage is distributed rather than continuous. Walls and turns leave blind spots. The far plane is now 150 m to prevent distant walls being sliced; it is not used as artificial cover. Cameras do not track the monster. Puzzle information stays hidden even if a feed can see a display's physical location. There are ten scene pose anchors, not ten simultaneously rendering cameras.

## Optional check in Unity

1. Open **BackroomsPvP > Open Room Greybox**, enter Play and select **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start the round at 4/4. Use a free survivor at the blue **CCTV STATION** in Sector A beside the static map. Face the monitor within 2.5 m and press **E**.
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

Numbered native feed renders: [1 Exit](Verification/CctvCoverage01.png), [2 Camera 02](Verification/CctvCoverage02.png), [3 Security](Verification/CctvCoverage03.png), [4 Camera 04](Verification/CctvCoverage04.png), [5 Camera 05](Verification/CctvCoverage05.png), [6 Camera 06](Verification/CctvCoverage06.png), [7 Relay](Verification/CctvCoverage07.png), [8 Camera 08](Verification/CctvCoverage08.png), [9 Camera 09](Verification/CctvCoverage09.png), [10 Camera 10](Verification/CctvCoverage10.png). These are 320 × 200 camera renders with a replicated test player, rather than HUD/physical-input acceptance.

Both matching local Windows handoffs and the source/runtime receipt are refreshed and hash checked. Initial Camera 05 shelf clipping, the ignored wrapper simulation flag and the same-frame test observation failure are retained with corrections in the evidence. The final matrix was rerun after correction; initial failed/mislabeled runs are not counted as final passes.
