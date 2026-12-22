# New Floor 1 in the game: build plan for steps 0 and 1

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a four-player round can start on a chosen floor, and the new Floor 1 is saved into the game and can be walked in a round.

**Architecture:** `PvpLobbyState` gets a `Layout` byte beside `Floor`. `Floor` keeps its meaning, the step of the journey. `Layout` says which authored layout a round shows. Every place that asks "is this Floor 2?" asks for the layout instead. The new floor is built by the same Editor code as the test floor, saved as a prefab with its meshes and materials, and placed in the scene under a `JourneyFloorLayout`, like Floor 2.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [NewFloorPlan.md](NewFloorPlan.md), approved by Bora on 2026-12-21 (decision 128).

## Global constraints

- Today's Floor 1, Floor 2, the journey and all their tests keep working at every task.
- Missing or invalid authored data blocks the round start before anything changes (fail closed).
- The protocol name changes in Task 1 (`BackroomsPvP-LAN-FLOOR-CHOICE-v72`) and again in step 1c (`BackroomsPvP-LAN-NEW-FLOOR-ROUND-v73`): each step that old clients cannot play gets a new name.
- Probes are compiled only under `#if UNITY_EDITOR || DEBUG`.
- Batch runs need Unity closed. One Unity process at a time, under a 2 GB memory watchdog. Check for leftover processes after each run.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF.
- The test floor stays the same: `FloorOneDraftChecks` Quick (MAP 176, SCENE 252, STONE-PUZZLE 23137) and Walk (PASS 376) must still pass.
- Windows checks are recorded as pending on Windows.

## Review focus

1. **A round on another layout ends by a disconnect.** The remaining players must stand in today's Floor 1, with that floor shown. Covered by `layout-monster-leaves` in Task 3.
2. **A journey right after a round on another layout.** Floor 1 must be shown, and the players stand at today's entries. Covered by `layout-start-journey` in Task 3.
3. **Clients compute the round's voice from the layout, not from the floor.** On Floor 2 alone, round voice must be usable, and its floor ID must differ from the journey's Floor 2. Covered by `layout-check-shown` in Task 3.
4. **Shared objects return to exactly their old places** after any layout is hidden. Covered by `layout-record` and `layout-check-base` in Task 3.
5. **The saved floor goes stale when the drawing or the builder changes.** The room build must fail. Covered by `CheckSavedDetectsChange` in Task 5.

---

## Step 0: choose a floor

### Task 1: the layout value

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/FloorLayouts.cs`
- Modify: `Runtime/PvpLobbyState.cs`, `Runtime/RoundLifecycleRules.cs`, `Runtime/LanSession.cs` (protocol name)
- Test: `Editor/PvpLobbyChecks.cs`, `Editor/RoundLifecycleChecks.cs`
- Docs: the guides and docs that name `FOOTSTEPS-v71` as the current build

**Interfaces:**
- Produces: `public static class FloorLayouts { public const byte Base = 0, Ventilation = 2, NewFloorOne = 3; }`. The IDs match the old floor numbers, so journey Floor 2 keeps layout 2. `PvpLobbyState.Layout` (byte), serialized after `Floor` and part of `Equals`.

- [ ] **Step 1: Write the failing checks.** In `PvpLobbyChecks.Run`, inside the monster loop: set `running.Layout = FloorLayouts.NewFloorOne` before the round trip and require `decoded.Layout == FloorLayouts.NewFloorOne`. A copy with `Layout = FloorLayouts.Ventilation` must not equal `running`. In `RoundLifecycleChecks.Run`: a running state with `Layout = 3` stops with `stopped.Layout == FloorLayouts.Base`.
- [ ] **Step 2: Run them.** `-executeMethod BackroomsPvP.Editor.PvpLobbyChecks.Run`. Expected: compile error, `Layout` does not exist.
- [ ] **Step 3: Implement.** Add the field, its serialization and `Equals`. `TryStop` sets `next.Layout = FloorLayouts.Base`. Change `RoomProtocol` to `BackroomsPvP-LAN-FLOOR-CHOICE-v72`.
- [ ] **Step 4: Run both checks.** Expected: `[BPVP-LOBBY-CHECKS] PASS` and the round lifecycle PASS line, each with more checks than before.

### Task 2: floor lookups go by layout

Behaviour stays the same. The proof is the existing checks and fixtures.

**Files:** `Runtime/RoomLayout.cs`, `JourneyFloorLayout.cs`, `RoomPvpLobby.cs`, `RoomRoundLifecycle.cs`, `RoomJourneyProgression.cs`, `RoomResetPlan.cs`, `RoomFloorMap.cs`, `LanPlayerFieldMap.cs`, `CctvCameraSet.cs`, `RoomDefense.cs`, `RoomSecurityAccess.cs`, `LanVoiceScope.cs`, `LanVoice.cs`, and the Editor callers that pass a literal floor number 1.

**Interfaces:**
- Consumes: `FloorLayouts`, `PvpLobbyState.Layout` (Task 1).
- Produces on `RoomLayout`: `internal JourneyFloorLayout LayoutFor(byte layout)` (null for `Base`), `internal JourneyFloorLayout ShownLayout` (the showing layout or null), and `internal byte IdOf(JourneyFloorLayout layout)`. `TryGetContentIdentity(int layout, …)`, `TryGetCommunication(int layout, …)` and `TryGetVoiceProfile(Vector3, int layout, …)` take a layout ID where they took a floor. Callers that passed 1 pass `FloorLayouts.Base`.
- Produces on `RoomTestRun`: `ApplyLayout(byte layout)` replaces `ApplyJourneyLayout(bool)`. It hides a showing layout before it shows another one.

- [ ] **Step 1: Change the lookups.**
  - Anything that tests `FloorTwoLayout.Showing` uses `ShownLayout`.
  - Anything that tests `Lobby.Floor == 2` to pick a layout uses `Lobby.Layout`: the map sheet, the map's home, the field map and the voice layout.
  - `AdvanceJourney` sets `next.Layout = FloorLayouts.Ventilation`.
  - `UpdateFloorSigns` shows `state.Phase == Running ? state.Layout : Base`. The Floor 2 signs show when the ventilation layout shows.
  - `EndPvpRound` moves players to their spawn places when `Lobby.Layout != Base`.
  - `LanVoiceScope.TopologyFor` reads the content by `Lobby.Layout` and keeps `FloorVoiceId(content, Lobby.Floor)`.
- [ ] **Step 2: Build the Mac room client.** `RoomPrototypeBuilder.BuildMac`. Expected: every check line passes and the build succeeds.
- [ ] **Step 3: Run the Editor client check and the chase test.** Expected: `[BPVP-LOCAL-CLIENT-CHECKS] PASS` with 4x SMOKE PASS, and `[BPVP-CHASE-FIXTURE] PASS commands=28`.
- [ ] **Step 4: Run the journey fixture on the Mac.** Its command list moves from `Test-CctvLifecycle.ps1` into `Scripts/JourneyProgressionFixtureCommands.txt`, which the script then reads, as it does for the chase. A small Editor runner, `JourneyProgressionFixture.Run`, reads the same file through `LocalFixtureRunner`. Expected: a PASS line with every command. If the fixture needs the session trace flag, the runner passes it.

### Task 3: start a round on a chosen layout

**Files:**
- Modify: `Runtime/RoomPvpLobby.cs`, `RoomRoundLifecycle.cs`, `RoomResetPlan.cs`, `CctvLifecycleProbe.cs` (dispatch)
- Create: `Runtime/LayoutChoiceProbe.cs` (a partial of `CctvLifecycleProbe`), `Editor/LayoutChoiceFixture.cs`, `Scripts/LayoutChoiceFixtureCommands.txt`
- Modify: `Scripts/Test-CctvLifecycle.ps1` (switch `-LayoutChoice`, which reads the same file)

**Interfaces:**
- Consumes: `ApplyLayout`, `LayoutFor`, `IdOf` (Task 2).
- Produces: `StartPvpRound(int monsterIndex, bool twoFloors = false, byte layout = FloorLayouts.Base)`. It refuses a journey on any layout other than `Base`, and an unknown layout. It sets `Floor` and `Layout` before the reset. Debug entry: `public bool StartTestPvpRound(int monsterIndex, byte layout)`.
- Produces: `RoomResetPlan.TryCreate(…)` takes the entries from `LayoutFor(roster.Layout)` when the layout is not `Base`.

- [ ] **Step 1: Write the fixture.** Commands:

  ```
  ready
  layout-record
  layout-start-ventilation
  layout-check-shown
  end-round
  layout-check-base
  layout-start-base
  layout-check-base-round
  end-round
  layout-start-ventilation
  layout-monster-leaves
  layout-check-base
  rejoin-client
  ready
  layout-start-journey
  end-round
  stop-host
  finish
  ```

  - `layout-record`: each peer records the poses of all placement targets and the base geometry state.
  - `layout-start-ventilation`: the host starts a one-floor round on layout 2, with slot 1 as the monster.
  - `layout-check-shown`, on every peer:
    - `Floor == 0` and `Layout == 2`.
    - Floor 2 shows, the base geometry is hidden, the signs show and the elevator is off.
    - Its own feet stand at its layout entry.
    - Round voice is usable, with a topology that is not 0.
    - The host has accepted the `ventilation-maze` content.
  - `layout-check-base`: today's Floor 1 shows, and every placement target is back at its recorded pose within 1 mm.
  - `layout-start-base` and `layout-check-base-round`: a normal one-floor round with `Layout == 0` and the players at the PvP entries.
  - `layout-monster-leaves`: slot 1 shuts down. The other three see the lobby with `Reason == PlayerLeft`, Floor 1 shown and themselves at their spawn places.
  - `layout-start-journey`: `Floor == 1`, `Layout == 0`, Floor 1 shown.
- [ ] **Step 2: Run it.** `LayoutChoiceFixture.Run` after a Mac room build. Expected: FAIL at `layout-start-ventilation`, the start is refused.
- [ ] **Step 3: Implement the start.**
  - `ResetTestWorld` preflights the target layout for a fresh start the same way as for the next floor: its bindings, its content and its communication.
  - It shows the layout before it moves the players.
  - It accepts the layout's content.
  - It resets the map at the layout's home.
- [ ] **Step 4: Run the fixture, the journey fixture and the chase test.** Expected: `[BPVP-LAYOUT-CHOICE-FIXTURE] PASS commands=18`, the journey PASS and the chase PASS.
- [ ] **Step 5: Evidence.** Write `Docs/Verification/NewFloorEvidence.txt` with the step counts and folder GUIDs. Record the step in `Docs/Checklist.md`.

## Step 1a: the saved floor

### Task 4: one builder for the test floor and the game

**Files:** `Editor/FloorOneDraft.cs` (split), `Editor/FloorOneDraftPuzzle.cs` (called only for the test floor).

**Interfaces:**
- Produces: `internal enum Shell { TestFloor, Game }` and `internal static Transform BuildShell(FloorOneMap map, Shell shell)`.
  - Both shells get the floor, walls, blocks, surfaces, ceilings, ceiling stops, doorways, landmarks and their lights, and the station numbers.
  - `TestFloor` also gets the card door panels, the 26 working gates, marks, things, item labels and the puzzle.
  - `Game` gets gate frames without bars at the 20 unlocked gates. At the six locked ones it gets the locked gate standing closed, with one box across the opening on the default layer, so hits and **E** stop there.
  - `BuildShell` never touches `RenderSettings`. The test floor sets its light in `ApplyTestLight()`.
- Unchanged: `Build(map)` returns the same test floor as before.

- [ ] **Step 1: Split the code.** `Build(map)` becomes `ApplyTestLight()`, then `BuildShell(map, Shell.TestFloor)`.
- [ ] **Step 2: Run `FloorOneDraftChecks` Quick and Walk.** Expected: MAP PASS 176, SCENE PASS 252, STONE-PUZZLE PASS 23137, Walk PASS 376.

### Task 5: save the floor and check it in the room build

**Files:**
- Create: `Editor/NewFloorOneAssets.cs`
- Modify: `Editor/RoomPrototypeBuilder.cs` (check list)
- Assets: `Prefabs/NewFloorOne.prefab`, `Materials/NewFloorOne/NewFloorOneParts.asset` (meshes and materials as sub-assets)

**Interfaces:**
- Produces:
  - `[MenuItem("BackroomsPvP/Level/Save New Floor 1")] public static void Save()`. It builds `Shell.Game` in a temporary additive scene, saves the parts and the prefab, and closes the scene. The open scene is unchanged.
  - `public static void CheckSaved()`. It builds the shell in memory and compares it with the prefab. It compares every collider (path, type, centre, size, layer, trigger) and every light (path, type, colour, intensity, range) within 1 mm or 0.001. For every renderer it compares the vertex and triangle counts, the bounds and the material names. It fails at the first difference and names it, then tells the reader to run **Save New Floor 1**. It writes nothing.
  - `internal static bool Same(Transform built, Transform saved, out string difference)`.

- [ ] **Step 1: Write the check first.** Add `CheckSavedDetectsChange()`: two shells from the drawing and from a copy with one wall moved 0.5 m must differ by `Same`. Add `CheckSaved()` to the room build after `FloorOneMapChecks`.
- [ ] **Step 2: Run `CheckSaved`.** Expected: FAIL, the saved floor is missing.
- [ ] **Step 3: Implement `Save`, then run it.**
- [ ] **Step 4: Run `CheckSaved` and `CheckSavedDetectsChange`.** Expected: PASS for both. Then the Mac room build, the Editor client check and the chase test. All pass, and today's floors are unchanged.

## Step 1b: walk in

### Task 6: the new floor's layout, light, dark sight and lobby button

**Files:** `Runtime/JourneyFloorLayout.cs`, `Runtime/RoomLayout.cs`, `Runtime/RoomPvpLobby.cs`, `Runtime/CctvCameraSet.cs`, `Runtime/RoomCctvCameraIndicators.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/LayoutChoiceProbe.cs`, `Editor/NewFloorOneLayout.cs` (new), `Editor/FloorOneMap.cs` (reads `sectors`), `Editor/VoiceBoundsAssets.cs`, `Editor/RoomPrototypeBuilder.cs`, `Scripts/LayoutChoiceFixtureCommands.txt`, the scene and `Settings/NewFloorOneContent.asset`.

- [x] **Step 1: the failing test.** The layout choice list gets `layout-start-new-floor`, `layout-check-new-floor`, `end-round` and `layout-check-base` (22 commands). `layout-record` requires `rooms.NewFloorLayout`. `layout-check-new-floor` checks on all four: a one-floor round on layout 3; the new floor shows alone with no elevator; each player at their entry; flat ambient (0.14, 0.14, 0.17) with reflections 0 for survivors and (0.45, 0.45, 0.5) for the monster; a voice sector 1 to 3 at the entry; round voice with three sectors; the cameras off; the host accepted `new-floor-one`. `layout-check-base` also requires today's light and the new floor hidden.
  Expected: FAIL `layout-record: the scene has the new Floor 1`.
- [x] **Step 2: runtime.** `JourneyFloorLayout` gets `FloorId` (default `ventilation-maze`), `OwnLight`, `Ambient`, `MonsterAmbient`, `Reflections` and `HidesCameras`. `ApplyLight(bool monster)` records the light it finds once and `Show(false)` puts it back. `RoomLayout` gets `NewFloorLayout`, `NewFloorCommunication` and `NewFloorVoiceBounds`; `LayoutFor`, `ShownLayout`, `IdOf` and the voice lookups know layout 3. `UpdateFloorSigns` applies the light on every computer, with dark sight for the local monster. Camera housings hide and `CctvCameraSet.IsValid` is false while the shown layout hides cameras. The map hangs beside the CCTV station on any authored layout. The host's lobby gets **Start new Floor 1 test**, enabled when the new layout's bindings are valid.
- [x] **Step 3: the scene.** `NewFloorOneAssets.Author()` (**BackroomsPvP > Level > Put New Floor 1 Into The Scene**) replaces any older copy. It adds the hidden `New Floor 1 - layout` with the saved prefab, the content asset, the light and four entries (three survivors 2 m apart in Start, the monster in Monster start). It places the 24 shared objects Floor 2 moves, except the camera poses: the terminal in Exit, the clues in Station 1 and 2, the panel in Start, the exit at the drawn exit door, Holding, the CCTV seat in Security, the switch and fuse at their drawn spots, the slow zone in Power, the shifting wall at its drawn door, the card stand at the first card spot and the three Security doors with their labels at the drawn card doors. The voice areas are 44 boxes from the drawing: each room belongs to the sector holding most of its floor, the Pillar Ring to A.
- [x] **Step 4: the room build check.** `NewFloorOneAssets.CheckLayout()` runs after `CheckSaved()`. It requires the hidden layout with valid bindings, the light values, the unchanged prefab instance, three-sector voice, every carved cell in its room's sector, and every Floor 2 target placed or a camera.
  Expected: `[BPVP-NEW-FLOOR-LAYOUT] PASS placements=24 floor cells=25574 in 44 voice boxes`.
- [x] **Step 5: green.** Room build, then the layout choice fixture, journey, chase, Editor clients, Quick and Walk.
  Expected: room build 65 check lines; LayoutChoice PASS commands=22; journey 69, chase 28, clients 22 + 4x SMOKE; Quick and Walk unchanged.
- [x] **Step 5b: review fixes.** The sun goes off on the new floor; the saved-floor check compares glow and mesh contents and leaves nothing in memory; real voice packets on Floor 2 and the new floor; glowing materials keep their glow when Unity loads them. `NewFloorOneAssets.CheckDarkness` compares the game with the drawing.
  Expected: LayoutChoice PASS commands=26; CheckDarkness PASS; the rest as in step 5.
- [x] **Step 6: Bora tries.** A short walk as survivor and as monster. Is it as dark as the test floor? Yes (Bora, 2026-12-21).

## Step 1c: a full round

Build **NEW-FLOOR-ROUND-v73** (`BackroomsPvP-LAN-NEW-FLOOR-ROUND-v73`). The scene's poses change, so a v72 client cannot play with it.

**What the code check found before this step** (three read-only searches, 2026-12-22):

1. The exit stands 15 m too far east. The exit's own origin is 15.15 m in front of its door, and the layout put the origin at the door. The door is behind solid wall, which has no opening.
2. Holding's three spots are in solid rock. They sit 7 to 13 m from the capture set's own centre.
3. The code terminal's standing place is inside a 2.4 m block.
4. The new floor shows today's Floor 1 paper map. The map check also finds only walls exactly 3 m high.
5. No check looks at whether a placed object fits. `CheckLayout` only asks whether it has a place.

**Places** (drawing coordinates; the room-build check proves each one):

| Object | Place | Faces |
| --- | --- | --- |
| Exit | Origin at (45.02, 0, 43.75), so the door leaf closes the drawn door in the Exit hall's east wall | East, into the landing |
| Exit landing | A new room for the game only, [60, 42.5, 64.5, 45], 3 m high, with the Exit hall's look. The drawing and the test floor stay unchanged | |
| Code terminal | Exit hall, west wall, centre z 40.75 | East |
| Symbol clue | Station 1, south wall, centre x -52.75 | North |
| Translation key | Station 2, east wall, centre z 102 | West |
| Holding | Three spots in a column at x -45.5, z 63, 66 and 69. A rescuer stands 1.5 m south of a spot | |
| Card doors | In the three drawn openings. The saved game floor has two side pieces and a wall piece from 2.4 m to the ceiling for each | |
| Card | The first drawn card spot, as in 1b | |
| Paper map | The drawn **Paper map** spot in Security, on the nearest wall at shelf height | Into the room |
| Shifting wall | Hidden and switched off (decision 129) | |
| Test panel | 50 m below the floor, out of reach (decision 129). It stays spawned: the round start and other labels need it | |

**Review focus:**

1. A player who joins as a spectator during a new-floor round also has no shifting wall, the new map and the fitted objects.
2. The shifting wall and the test panel are back, and work, in the next round on today's Floor 1.
3. A caught survivor stands on free floor and can walk out after a rescue.
4. A closed card door or exit door leaves no way past it, beside it or above it.
5. Today's two paper maps do not change by one pixel.

### Task 7: the round test, written first

**Files:** `Runtime/NewFloorRoundProbe.cs` (new, partial `CctvLifecycleProbe`), `Runtime/CctvLifecycleProbe.cs` (dispatch), `Runtime/LanSession.cs` (protocol name), `Editor/CommandListFixture.cs` (`NewFloorRoundFixture.Run`, port 7993, menu **BackroomsPvP > Local PvP > Run New Floor Round Test**), `Scripts/NewFloorRoundFixtureCommands.txt` (new), `Scripts/Test-CctvLifecycle.ps1` (`-NewFloorRound`).

- [ ] **Step 1: the command list (31 commands).** `ready`, `layout-record`, `floor-start`, `layout-check-new-floor`, `floor-check-off`, `floor-check-map`, `floor-check-places`, `floor-read-map`, `security-pickup`, `security-deny-door`, `security-door1`, `security-door2`, `security-door3`, `floor-place-attack`, `capture`, `floor-place-rescue`, `rescue`, `floor-walk-out`, `floor-leave`, `floor-return`, `journey-code-position`, `journey-solve`, `floor-escape`, `floor-check-result`, `layout-check-base`, `layout-start-base`, `layout-check-base-round`, `floor-check-on`, `end-round`, `stop-host`, `finish`. The host is the monster. Client 1 is caught, client 2 reads the map, rescues and enters the code, client 3 leaves and returns.
- [ ] **Step 2: the new commands.**
  - `floor-start`: the host starts a one-floor round on the new floor with itself as the monster.
  - `floor-check-off`, on all four: the shifting wall's view is inactive, the host's `TryShiftWall()` returns false, and the panel is more than 10 m below the floor.
  - `floor-check-map`, on all four: the shown sheet is for layout 3 and has no shifting wall mark; the map pickup stands within 0.05 m of the layout's map home.
  - `floor-check-places`, on the host: every place the test puts a player at (terminal, Holding spots and rescuer places, map, card, card doors, exit lanes, landing) has a ceiling above, floor below and room for a body. The test moves players by hand, so without this it would pass with a place in solid rock.
  - `floor-read-map`: client 2 picks the map up at its shelf and reads it; only the carrier sees the sheet.
  - `floor-place-attack`: the monster and the victim stand 1.5 m apart behind the entries; the others stand at their entries.
  - `floor-place-rescue`: the caught survivor is at its Holding spot (within 0.3 m), and client 2 stands 1.5 m south of it.
  - `floor-walk-out`: the rescued survivor's owner walks east for 3 s and must have moved more than 1.5 m.
  - `floor-leave`, `floor-return`: the host disconnects client 3; the round goes on. Client 3 joins again and must be a spectator who sees the new floor, no shifting wall, no panel, sheet 3 and every placed object at its pose.
  - `floor-escape`: the free survivors stand 2 m in front of the open exit door, in the hall. Each owner walks east. The round must end.
  - `floor-check-result`: the round is over, the reason is `SurvivorsWon`, `LastResult.Floor == 0` and the result's content names `new-floor-one`.
  - `floor-check-on`, on all four in a round on today's Floor 1: the wall's view is active with `HasWallPresentation`, the host's `TryShiftWall()` works, and the panel is above the floor.
- [ ] **Step 3: run it after a Mac room build.** Expected: FAIL at `floor-check-off` (the wall is shown).

### Task 8: no shifting wall, no test panel

**Files:** `Runtime/JourneyFloorLayout.cs` (`public bool HidesShiftingWall;`), `Runtime/RoomShiftingWall.cs`, `Runtime/RoomPvpLobby.cs` (`ApplyLayout`), `Editor/NewFloorOneLayout.cs`.

- [ ] **Step 1:** `RoomTestRun.WallHidden` is true while the shown layout has `HidesShiftingWall`. `ApplyLayout` and the end of `CreateShiftingWall` set the wall view active or inactive, before the wall takes its pose. While it is hidden the wall does not move, `TryShiftWall()` returns false and the host's wall controls do not draw. The round-start preflight stays as it is. A hidden wall view is not bound (`HasBindings` needs an active object), but every reset runs while today's floor shows, so the preflight passes. A reset that runs on the new floor (a journey step onto it, step 6) must first let the preflight accept a hidden wall.
- [ ] **Step 2:** `Author` sets `HidesShiftingWall` and gives the panel a pose 50 m below its place. `CheckLayout` requires both.
- [ ] **Step 3: run** `Author`, the room build and the round test. Expected: FAIL at `floor-check-map`.

### Task 9: the paper map of the new floor

**Files:** `Runtime/FloorMapSheet.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/LanPlayerFieldMap.cs`, `Runtime/JourneyFloorLayout.cs` (`public Transform MapHome;`), `Editor/HandheldMapAssets.cs`, `Editor/NewFloorOneLayout.cs`; new `Settings/NewFloorOneMapSheet.asset` and `Materials/NewFloorOneMap.png`.

- [ ] **Step 1: the failing check.** `HandheldMapAssets.CheckWiring` requires a third sheet when the scene has the new layout: for layout 3, different from the other two, titled **FLOOR 1**, with three sector letters and no shifting wall mark. Expected: FAIL, the sheet is missing.
- [ ] **Step 2: walls.** `IsFixedWall` keeps today's rule and also accepts a box that stands on the floor and is at least 3.5 m high, at any thickness (walls, pillars, mesh cages and tall blocks of the new floor).
- [ ] **Step 3: the sheet.** `Survey` and `Regenerate` work for any `JourneyFloorLayout`. A layout with `HidesShiftingWall` gets no ring, no dashes, no legend line and no 6 m rule. The fingerprint text of floors 1 and 2 stays exactly as it is. The new floor's paper is 0.31 m wide and 0.30 m high with a 0.5 m blank band, so that a wall line is 2.2 px wide; floors 1 and 2 keep their sizes. Each sheet height is a constant the compiler works out: worked out while running, the last digit differs and today's sheets change.
- [ ] **Step 4: runtime.** `RoomFloorMap` gets `NewFloorMap`; `MapSheet` and `HasMapSheets` know layout 3; `LanPlayerFieldMap` expects floor 3 there. A layout's `MapHome`, when set, is the pickup's place. The shelf turns with the home on every layout but today's.
- [ ] **Step 5: run** **Redraw Handheld Maps**, then compare `FloorOneMap.png` and `FloorTwoMap.png` with git: no change. Run the room build and the round test. Expected: FAIL at `floor-check-places` (a place is in rock or in a block).

### Task 10: everything fits

**Files:** `Editor/NewFloorOneFit.cs` (new, partial: `GameMap()` and the fit checks), `Editor/NewFloorOneLayout.cs`, `Editor/NewFloorOneAssets.cs`, `Editor/FloorOneMap.cs` (`With(Room)`), `Editor/FloorOneDraft.cs` (the card door pieces of the game floor).

- [ ] **Step 1: the failing check.** `CheckLayout` calls `CheckFit(run, map)`, which shows the layout in the open scene and uses the real colliders. It reports every failure in one message:
  - Exit: the closed leaf fills the drawn opening from just behind the wall's line; the landing behind it is the room `Exit landing`, closed on its other three sides; no body passes the closed door; with the leaf off a body walks in on three lanes and `ContainsLanding` is true; the landing has its hall's voice sector.
  - Card doors: each stands across its drawn opening with free floor on both sides. The door is as wide as the opening its side pieces leave (2.2 m) and as high as the wall piece over it starts (2.4 m). With a door closed no body passes on any lane across the opening, each lane starts and ends on free floor, and a ray every 5 cm across the opening is stopped at three heights and above the door. With it off a body walks through.
  - Holding: each spot is free floor in the Holding room, and the place 1.5 m south is free with a clear line to the spot.
  - Terminal and both clues: the back lies on a wall (at most 3 cm from the visible face and not in it) at both ends and the middle, nothing stands in the board, the standing place is free floor in the right room, and a ray from eye height reaches the object first. A clue's text faces the room.
  - Card and map: the card's stand stands free with a free place in front; the map's shelf is at a wall with a free place in front.
  Expected: FAIL with the exit, Holding and terminal named.
- [ ] **Step 2: the game's map.** `NewFloorOneAssets.GameMap()` is the drawing plus the room `Exit landing`. `Save`, `CheckSaved`, `Author`, `VoiceRegions` and `CheckLayout` use it. The test floor keeps `FloorOneMap.Load()`.
- [ ] **Step 3: places.** `Author` uses the table above. The game floor (`BuildShell`, game shell only) gets the card door pieces, so they wear the walls' materials and `CheckSaved` covers them.
- [ ] **Step 4: run** `Save`, `Author`, `CheckDarkness`, the room build and the round test. Expected: `[BPVP-NEW-FLOOR-FIT] PASS checks=44`, `[BPVP-NEW-FLOOR-LAYOUT] PASS`, the round test PASS with 31 commands.
- [ ] **Step 5: two faults the round test finds.** A late client gets its networked objects at the host's places before the lobby state: each layout reads today's places in `RoomLayout.Awake` (`JourneyFloorLayout.RememberHome`), so the end of the round puts them back. The first build after `Save` re-saves the new materials after the fingerprint: `Save` finishes each material with its shader inspector's `ValidateMaterial`.

### Task 11: green, evidence, and Bora's round

- [ ] **Step 1: the suite.** Room build; `NewFloorRound` 31; `LayoutChoice` 26; journey 69; chase 28; Editor clients 22 + 4x SMOKE; Quick; Walk 376 with the same five brightness values; `CheckDarkness` PASS.
- [ ] **Step 2: docs.** Evidence, Checklist, the guide's section for a round on the new floor, the version name where docs name the current build.
- [ ] **Step 3: Bora tries.** A round in four windows on the new floor: take the card, open a door, get caught and rescued, read the clues, enter the code, escape.

## Step 1d: cameras and defense

Build **NEW-FLOOR-CAMERAS-v74** (`BackroomsPvP-LAN-NEW-FLOOR-CAMERAS-v74`). The cameras come on and their poses move, so a v73 client cannot play with it. Bora asked for this step on 2026-12-22, before the round in 1c; that round stays pending.

**What the code check found before this step** (two read-only searches, 2026-12-22):

1. The game has one camera set for every floor. A layout moves its 20 anchors (ten eyes, ten warning lamps). The set is valid only with eyes and lamps between 0.2 and 2.9 m, each pair in one voice sector, and `HidesCameras` off.
2. The new floor's ceilings are 3.6 to 5.4 m and have no collider that a view ray meets. Today's mounts hang from a 3 m ceiling. The new floor needs wall brackets.
3. The Security seat, the switch, the fuse and the slow zone stand at drawn spots in the open room. Nothing checks them.
4. No floor shows a Security wall map today. `SecurityFloorMap` hides itself since the paper map came (the pickup replaced the wall display). Floor 2 has none. So this step draws none: the new floor's paper map already lies in Security.
5. The slow-zone test commands work on Floor 2 only by name (`ventilation`). The station commands place the other players by fixed offsets.

**Places** (drawing coordinates; first picks, the room-build check proves each one). The drawing gets two lists: `cameras` (name, a floor point at the wall, the point it looks at) and `zone` (the slow zone's middle).

| Camera | At the wall | Looks at |
| --- | --- | --- |
| 1 Exit hall | south wall, (54.875, 39.125) | the place in front of the exit door, (59, 43.75) |
| 2 Start | north wall, (-4.5, 7.75) | the room, (1.5, 3.5) |
| 3 Pillar Ring | west wall of the south lobe, (-3.75, 42.75) | under the flickering tube, (3.5, 42.75) |
| 4 Station 1 | north wall, (-50.875, 24.375) | the place in front of the symbol clue, (-52.75, 20.5) |
| 5 Fuse | west wall, (-34.375, 43.125) | the place in front of the fuse, (-28.75, 52.25) |
| 6 Holding | south wall, (-46.875, 61.125) | along the three spots, (-45.5, 66.5) |
| 7 Station 2 | north wall, (-51.625, 105.875) | the place in front of the translation key, (-53, 102) |
| 8 Boiler Plant | east wall, (-2.25, 93.25) | the middle aisle, (-13, 93.25) |
| 9 Power | north wall, (24.5, 108.75) | the place in front of the switch, (23.5, 100.5) |
| 10 Cell Row | west end, (10.75, 74) | along the row, (30, 74) |

Five first places changed during the build. Blocks 2.2 to 2.4 m high hid the subjects of cameras 1, 4, 5, 6 and 7, and Holding's second place hid the spots behind a block. The Security screen shows the camera names of the drawing while the new floor shows (`JourneyFloorLayout.CameraNames`); other floors keep today's names. The game hides the clue texts in every camera view, as on today's floor.

| Object | Place | Faces |
| --- | --- | --- |
| Camera eye | 0.45 m in front of its wall at 2.70 m, on a steel wall bracket that is part of the saved game floor | Its look point at 1 m height |
| Warning lamp | On the wall under the camera, 0.25 m in front of the wall at 2.3 m. It is outside the camera's own picture | |
| Security seat | The screen on Security's east wall at z 22.5; the user stands 1.9 m in front | West |
| Switch | Power, east wall, z 100.5 | West |
| Fuse | Fuse room, north wall, at the drawn x -28.75 | South |
| Slow zone | The passage between the Pump Hall and the Exit hall, middle (47.5, 43.75). It covers the passage's whole width | |

**Review focus:**

1. A player who joins as a spectator during a new-floor round has ten camera housings at the new places, and at today's places after the round.
2. The cameras, the station and the slow zone still work on today's Floor 1 and on Floor 2 after a round on the new floor.
3. Every camera sees its subject, and nothing a player can walk into hangs in the way.
4. The seat, the switch and the fuse can be used from the floor in front of them and from nowhere behind a wall.
5. The test floor (the drawing's own scene) does not change.

### Task 12: the round test, written first

**Files:** `Runtime/NewFloorRoundProbe.cs`, `Runtime/DefenseBindingProbe.cs`, `Runtime/LayoutChoiceProbe.cs`, `Runtime/LanSession.cs`, `Scripts/NewFloorRoundFixtureCommands.txt`.

- [ ] **Step 1:** the command list grows to 43. After `floor-check-places`: `floor-check-cameras`. After `security-door3`: `floor-place-station, station-enter2, station-warning5, station-exit2, zone-place-switch, zone-activate, floor-zone-walk, zone-place-fuse, zone-break, zone-place-repair, zone-repair`.
  - `floor-check-cameras` (all four): the camera set is valid, the station is ready, and each of the ten housings shows at its placed eye, below 2.9 m, at least 5 m from the others, with a free line to its lamp. Each camera carries the new floor's name on the screen; `floor-check-on` requires today's names and places back on today's floor.
  - `floor-check-places` also checks the place in front of the seat, the switch and the fuse, and the zone's middle.
  - `floor-place-station` (host): client 2 stands at the seat; the others at their entries.
  - `floor-zone-walk`: the monster starts 2 m west of the zone's middle and walks east for one second while the zone is on. It covers 1.6 to 2.5 m times the monster's speed factor and stays inside the zone.
  - `floor-return` also requires ten housings on the returned client.
  - The `zone-place-*` and `zone-activate` commands take their Floor 2 branch on every layout that is not today's floor.
  - `layout-check-new-floor` (layout choice test) requires the cameras on.
- [ ] **Step 2:** room build, then the round test. Expected: FAIL at `floor-check-cameras` ("the cameras are on").

### Task 13: cameras, seat, switch, fuse and zone fit

**Files:** `Docs/FloorOneMap.json` (`cameras`, `zone`), `Editor/FloorOneMap.cs` (`Cam`, `Mount(Cam)`), `Editor/FloorOneDraft.cs` (the brackets of the game floor), `Editor/NewFloorOneLayout.cs`, `Editor/NewFloorOneFit.cs`.

- [ ] **Step 1: the failing check.** `CheckFit` adds:
  - Each camera: its bracket is in the saved floor; the eye is 0.45 m in front of a wall on free floor, between 2.5 and 2.9 m; nothing stands in the housing; a ray reaches its look point and its lamp; the lamp is free and in the eye's voice sector.
  - Seat, switch and fuse: a wall lies right behind the device, nothing stands in it, the place in front is free floor, and a ray from eye height reaches it.
  - Slow zone: its middle is the drawn place on free floor, no drawn block stands in it, and its free floor is one piece.
  Expected: FAIL with the cameras, the seat, the switch, the fuse and the zone named.
- [ ] **Step 2:** `FloorOneMap.Mount(Cam)` gives the wall point, the eye, the aim and the lamp. `BuildShell` (game shell only) builds a bracket for each camera. `Author` places the 20 camera anchors, the seat, the switch, the fuse and the zone, sets `HidesCameras` off and sets the ten camera names. `CctvCameraSet.FeedName` shows a layout's own names (written after the round test fails on the names).
- [ ] **Step 3:** `NewFloorOneAssets.CameraViews` (with graphics) saves the ten camera pictures under the new floor's light to `TestResults/NewFloorCameras/` and logs each picture's brightness. Look at the pictures; move a camera that shows a wall or nothing.
- [ ] **Step 4: run** `Save`, `Author`, the room build and the round test. Expected: `[BPVP-NEW-FLOOR-FIT] PASS`, the round test PASS with 43 commands.

### Task 14: green, evidence, and Bora's round

- [ ] **Step 1: the suite.** Room build; `NewFloorRound` 43; `LayoutChoice` 26; journey 69; chase 28; Editor clients 22 + 4x SMOKE; Quick; Walk 376 with the same five brightness values; `CheckDarkness` PASS.
- [ ] **Step 2: docs.** Evidence, Checklist, the guide, the version name.
- [ ] **Step 3: Bora tries** the rounds of 1c and 1d together: the Security seat, the ten views, the warning lamp, the switch, the fuse and the slow zone.

[New floor plan](NewFloorPlan.md) · [Map plan](FloorOneMapPlan.md) · [Plan](Plan.md)

## After step 1d: no card, no card doors, no terminal, no codes (decision 130)

Build **NEW-FLOOR-NO-CARD-v75**. Bora chose on 2026-12-22 that the new floor has none of them, and that nothing of the old doors may show in the empty entrances.

| Thing | On the new floor |
| --- | --- |
| Security card, its stand and label | 50 m below their places, out of reach. The card's place for a round (`CardStand`) lies there too |
| The three card doors and their labels | 50 m below their drawn openings |
| Code terminal, symbol clue, translation key | 50 m below their places |
| The three drawn card openings | Plain doorways in the saved floor: the wall piece above 2.4 m, no frame, no side pieces |
| Exit | Stays shut. The host ends the round until the stone puzzle is in the game |

The objects stay spawned because today's Floor 1 and Floor 2 use them. Written test first:

- The round test checks that they are gone on all four players, walks a survivor through each doorway, and ends the round as the host (39 commands).
- The fit check requires each object under the floor, no card door frames in the saved floor, a free way for a body across the whole width of each doorway, no collider in it and no face of any shown piece in it.
- `NewFloorOneAssets.DoorwayViews` saves pictures of the three doorways for a person to look at.

Nobody speaks through a camera on the new floor for now (Bora, 2026-12-22). The test floor for one person still has its card doors and its card.
