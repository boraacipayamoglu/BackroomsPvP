# Floor entry and the Security map

For the current game, use the [handheld map instructions](JourneyTestGuide.md#use-the-handheld-map). The wall diagram was replaced by one collectible map for each floor. The rest of this page records the earlier static-map and role-entry checkpoint.

Implementation started 2026-10-29; automated verification completed on 2026-10-30. **Implemented, compiled and automatically verified.** Human readability, chase balance, listening and FPS remain pending. Current room capability is **CONTENT-ID-v46**; the original arena stays **LIGHT-v11**. Use matching local clients.

The following [content-identity foundation](FloorContentGuide.md) preserves this layout. Entry/map verification counts below describe the completed v45 checkpoint; current source/receipt validation is recorded in the content guide.

## Starting a round

The three survivors begin together in the southern entrance. The randomly chosen monster starts in Loading, over 50 m away in a straight line, with fixed walls blocking direct sightlines. Both teams can move immediately under the existing movement, attack and life rules.

PvP entry feet are separate from admission slots. Joining the lobby and restarting the ordinary Host technical test retain their existing positions. At a PvP start, the server resolves destinations from the accepted new roster and roles, including when a client is the monster. It validates the full reset plan before moving anyone or resetting the puzzle. Missing or invalid role-entry data blocks starting without a partial reset.

This changes current round starts. Multi-floor transitions and keeping the same monster throughout a future journey remain separate work.

## Navigating the floor

A static north-up map is mounted inside Security, on its south wall, clear of the CCTV operator and doorway. It shows the saved floor and fixed walls, numbered room names, the entrance, exit and a fixed Security “you are here” marker. Green, blue and warm-red areas identify the three radio sectors. Amber marks changeable passages, including the shifting doorway and exit gate.

The map describes the building. Player locations, roles, live puzzle progress and puzzle answers are absent. Existing room-name signs, junction directions, floor colours and landmarks remain available. The board has no collision or interaction button; walk up and read it. It is public world information.

Survivor radio remains **same-sector-only**. Proximity, CCTV access/physical voice, warning lamps, puzzles, capture/rescue and the 120-second escape rules retain their current behavior.

## Optional Unity walkthrough

1. Exit Play mode and choose **BackroomsPvP > Open Room Greybox**. Let the saved assets import; no Inspector wiring is required.
2. For a solo map walk, enter Play and choose **Host**. Travel through Archives and Receiving to **Security**. The map is on the south wall; the CCTV console is on the west wall.
3. Compare the map with both Holding approaches and the routes toward Records, Relay and Control. Existing signs and colours should help you describe junctions to a friend. Note confusing places for later tuning.
4. For role starts, use **Host PvP**, then **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Start at 4/4. Survivors should be together at the entrance; the monster should be in Loading. A fresh round chooses the monster again under the current one-floor rules.
5. The launcher checks its saved-source receipt. Use the refreshed Windows handoff when available, or build only if it reports a stale receipt. A Mac build or physical two-computer test is not needed for this local check.

These are pending human readability/chase-balance checks, not a gate for continued resolved work. One PC with the Editor and local clients is enough for functional checks; it does not establish standalone 1440p/120 FPS performance.

## Authoring and verification

`RoomLayout.PvpEntries` owns three survivor feet and one monster foot. References must be active owned descendants, inside valid coverage, distinct and supported at build time. The current authoring bounds keep survivors within 6 m and the monster at least 15 m away; the saved placement is over 50 m away. These bounds do not add protection or a delay. Build checks cover all four possible monster identities, invalid whole sets, floor/capsule support and three blocked initial sightline heights.

`FacilityLevelLayout.SecurityMap` owns the static diagram, public labels and fixed markers. The 1,800 × 1,800 texture is derived from the saved fixed collision geometry. A fingerprint rejects a stale diagram after geometry changes; further layout authoring must update the diagram deliberately. A bound map is preserved rather than silently replaced. This is current-facility authoring, not a general map editor or procedural generator.

Final development/release builds pass **135 entry checks, 69 map checks and 84 build-flavor checks**, plus the existing gates. Normal and verified simulated four-peer entry suites each pass **32 commands**, covering all four monster identities, actual capture/reset, invalid-start atomicity and round/rejoin/rehost. All four owner cameras render the map with depth-tested public text; the final native view was reviewed with the existing warning bulb clear of the board.

Admission (26 commands), capture/rescue (51), delayed round lifecycle (30), station/all-ten-feed privacy (63), delayed same-sector radio (53), old/current and mixed-build admission, arena voice and neutral reset also pass. The selected checks record **32 normal game exits 0**. The real isolated Editor passes **four Play cycles / 108 assertions / exit 0**, with the known **three Unity Search indexing errors retained separately**. Full release gameplay, human map readability and standalone performance are not inferred.

Source and validation match **554 authoring/script files**, **356 schema-3 receipt inputs** and both gameplay DLLs. The room/arena Windows handoffs are refreshed and hash checked. Network declarations remain four behaviours / 14 variables / nine RPCs. Rules DLL, packages, project settings and existing prefab/material data are unchanged. The scene adds 22 GameObjects / 92 blocks; only four old ownership/reference blocks change and 4,379 are byte-preserved.

Generated-file trailing whitespace was removed and actual builds regenerated the receipt. Gameplay DLLs and serialized scene resources were compared with the tested artifacts; see the exact outcome in [Verification/FloorEntryAndNavigationEvidence.txt](Verification/FloorEntryAndNavigationEvidence.txt). Initial import/lookup/framing failures, the active-disconnect fixture correction, the old admission-only expectation and the bulb-obscured render are retained there. Assertions, position tolerances and transport timeouts were preserved.

![Native owner-camera map render](Verification/SecurityFloorMap.png)

This is a fixed-pose render from the actual player camera, with the normal pose restored afterward; it is not physical input or human readability acceptance. Authored layout variants were selected for future journeys, but variant selection and further floors remain unimplemented.
