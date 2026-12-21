# New Floor 1 in the game: build plan for steps 0 and 1

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a four-player round can start on a chosen floor, and the new Floor 1 is saved into the game and can be walked in a round.

**Architecture:** `PvpLobbyState` gets a `Layout` byte beside `Floor`. `Floor` keeps its meaning, the step of the journey. `Layout` says which authored layout a round shows. Every place that asks "is this Floor 2?" asks for the layout instead. The new floor is built by the same Editor code as the test floor, saved as a prefab with its meshes and materials, and placed in the scene under a `JourneyFloorLayout`, like Floor 2.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [NewFloorPlan.md](NewFloorPlan.md), approved by Bora on 2026-12-21 (decision 128).

## Global constraints

- Today's Floor 1, Floor 2, the journey and all their tests keep working at every task.
- Missing or invalid authored data blocks the round start before anything changes (fail closed).
- The protocol name changes once, in Task 1: `BackroomsPvP-LAN-FLOOR-CHOICE-v72`.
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

## Steps 1c and 1d

Written out after Bora's walk in 1b.

- **1c, a full round:** Holding at the drawn Holding, the card doors with side and top pieces, no shifting wall and no test panel (decision 129: the layout hides them), the paper map drawn from the new walls, the code puzzle in the stations, the exit and its landing. A room-build check fails when a shared object still stands at its old place. One four-player test plays a whole round on the new floor.
- **1d, cameras and defense:** ten camera places and the slow zone in the drawing, camera mounts below 2.9 m, and the Security wall map.

[New floor plan](NewFloorPlan.md) · [Map plan](FloorOneMapPlan.md) · [Plan](Plan.md)
