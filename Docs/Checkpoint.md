# Floor 1 elevator

On 23 November, the server outcome check moved from capture to journey progression. Two free survivors boarding while a third stayed outside kept Floor 1 active. When three players had voted and the last unready survivor disconnected, the server started Floor 2 after it detected the departure. These cases passed on the local saved scene and the shared GitHub layout. The latter used 100 ms send delay, 20 ms jitter and 1% configured packet loss. The shared layout is still the version selected for GitHub.

**ELEVATOR-v63** closes the gate when all free survivors board. The shaft keeps moving until every connected player confirms Ready. The final vote starts the ventilation maze. [Cabin view](Verification/ElevatorCabin.jpg) | [Journey guide](JourneyTestGuide.md)

Two four-player Windows journeys passed 57 steps each. The normal run preceded the cabin lighting adjustment. The final build passed with 100 ms send delay, 20 ms jitter and 1% configured packet loss. Both runs checked motion at three votes, shared voice, a returning spectator casting a fresh vote, monster departure, and final escape. All 461 build inputs and 315 installed player files matched. Human review of the ride and Ready button is pending.

# Branching industrial wings and expanded ventilation maze

**ROUTE-STUDY-v62** is saved in Room Greybox. The industrial floor has narrow corridors, two approaches to Holding, and wider junctions around existing stations. Its outer walls follow the playable wings. The ventilation floor is 114 � 90 m. Two new passages connect to the fans from different directions. Low-visibility turns give survivors cover on approach. [Layouts and views](Verification/PlayableRouteLayouts.jpg)

The longest sampled Floor 1 objective-to-exit walk is 160.5 m. The longest sampled Floor 2 walk to the open landing is 123 m. At 4 m/s these take about 40 and 31 seconds. They measure walking distance with the exit open. Search time, pursuit, and rescue add time. The 120-second timer still starts when the code is solved. A chase with four friends is the remaining balance check. [Journey test](JourneyTestGuide.md)

The four-client journey, route, and security tests passed. A separate four-client chase traversed both fan approaches and the outer loop. [Verification record](Verification/RouteStudyEvidence.txt)

# Corridor lighting on both floors

Floor 1 has 36 ceiling strips in six straight rows. The spacing is 14 m across and 15 m between rows. Floor 2 has 35 fittings. Each long corridor has five strips on its centerline, 15 m apart. The fan junction has a mirrored pair. The ventilation floor and ceiling now use the industrial texture scale from Floor 1. [Compare player views](Verification/LightingAlignment.jpg)

Unity rendered the routes and ten CCTV viewpoints on each floor. Both sides of all three closed security doors were inspected on each floor. The Windows development build passed the fixture clearance checks, 5,595 level checks, and the two-loop and concealed-exit checks. The local client matches the saved scene. Player acceptance of the new lighting is pending.

# Repairs on both labyrinth floors

**FLOOR-FIT-v61** joins the concrete faces at wall corners, clears light fittings and seats stations and signs against their supports. Floor 2 uses the same two loops, fan bank and concealed exit. Its code terminal faces the corridor, and each CCTV housing uses a wall and ceiling mount. The Floor 1 Security map matches the repaired positions. [Before and after](Verification/FloorFitViews.jpg) · [Locations inspected](Verification/FloorFitMap.jpg)

The Unity checks and both 56-step four-client journeys passed. The journeys cover the Floor 2 CCTV warning, defense switch, fuse repair and final exit. A player walkthrough remains open. [Verification](Verification/FloorFitEvidence.txt)

## Previous ventilation maze checkpoint

**VENTILATION-v60** loads the ventilation maze after host approval. Two long loops connect at several junctions. A bank of three fans marks the central junction. The exit is beyond the north turns, and both loops lead to its approach. The symbol board, translation key and terminal are on different parts of the loops. [Journey guide](JourneyTestGuide.md)

The four-player journey checks cover host approval, survivor state, radio, and final escape with normal and simulated network conditions. [Test results](Verification/VentilationFloorEvidence.txt)

## Previous Floor 2 radio and signs

2026-11-21. **FOUR-SECTORS-v59** switches the two-floor journey from sectors A–C to A–D when the host starts Floor 2. It uses the current industrial labyrinth. Two main junctions in the eastern area have backed signs for the C and D approaches. The radio colors on the Security map apply to Floor 1. [Journey guide](JourneyTestGuide.md)

Two 46-step journey tests passed with four local players. The tests verified voice during the transition, radio within each sector, and silence in both directions across C–D. Security-card CCTV and voice-area regressions also passed. [Test results](Verification/FloorTwoRadioEvidence.txt)

## Previous floor voice checkpoint

2026-11-10. **VOICE-FLOOR-v58** binds round voice to the accepted floor/layout, the journey floor number and its communication graph. Buffered playback clears at the transition. Shared intermission voice uses its own context. The arena build is **LIGHT-v14**. [Voice continuity guide](VoiceContinuityGuide.md)

The four-player journey fixture exercises both endpoints using the prior floor's topology with the current stamp and revision, then verifies fresh Floor 2 playback. [Verification](Verification/VoiceFloorEvidence.txt)

## Previous authored voice areas

2026-11-10. Bora chose authored acoustic areas for future labyrinth floors. Room Greybox now assigns its three existing sector and acoustic IDs through explicit volumes. A layout author can shape areas from multiple boxes and validate the scene from the Unity menu. [Voice area guide](VoiceBoundsGuide.md)

The saved labyrinth's routes and coverage match the previous build. Windows build and four-player checks cover irregular areas, separate radio and proximity coverage, malformed data denial and normal voice restoration. The Editor validation menu was exercised on the saved scene and on an intentionally invalid set. [Voice area verification](Verification/VoiceAreasEvidence.txt)

Bora chose four radio sectors for the first distinct Floor 2. The four-sector authoring fixture verifies data and volume classification. The playable two-floor journey uses Room Greybox for both floors.

## Previous code terminal work

2026-11-09. Press **E** while aiming at the terminal to open a local four-digit window. Use the number row, numpad or keypad. **Enter** verifies the code, and **Esc** closes the window. The terminal panel uses a steel shader with a fine grid, a slow scan sweep and yellow markings. [Code terminal guide](CodeTerminalTestGuide.md)

Windows development and release builds, keyboard input, network submission, puzzle restart and the local launcher passed. The shader was rendered separately. In-game appearance, mouse keypad use and live push-to-talk at the terminal are pending. [Code window verification](Verification/CodeWindowEvidence.txt)

## Previous CCTV and wall work

2026-11-09. Room **WALL-ANCHOR-v57** and arena **LIGHT-v13**. All ten cameras in Room Greybox use one textured housing prefab and slim steel brackets. Camera viewpoints, aim bounds and blink timing are unchanged. The room connection version stays at v57. [Camera finish verification](Verification/CctvFinishEvidence.txt)

Development and release room builds compiled. All ten cameras rendered with clear faces. The four-player station test and local launcher passed with the refreshed room build.

The shifting doorway uses a saved anchor at the south junction. Its normal and simulated relocation checks remain recorded. [Wall authoring guide](WallPresentationGuide.md) · [Wall anchor verification](Verification/WallAnchorEvidence.txt)

## Next play check

Walk the floor solo in Unity to judge the landmarks and navigation. To inspect the new cameras on your own, choose **Host PvP** in Play mode and use the **Scene** view to look up at the wall/ceiling mounts. Live CCTV listening and aim feel, four-friend chase pacing, and 1440p/120 FPS remain pending. [Labyrinth guide](LabyrinthTrialGuide.md) · [Checklist](Checklist.md)
