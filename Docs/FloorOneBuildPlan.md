# New Floor 1 Test Floor Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bora can walk alone through the new Floor 1 on the Mac, in the Unity Editor, with the real body size, camera and speeds, before anything in the game changes.

**Architecture:** Editor code reads the drawing and builds a new, unsaved scene from it in memory. Invisible 0.42 m walls give the collision. Visible surfaces lie on the drawn lines and carry the light of their area, so a lit room never shines into a dark one. A small walker without networking uses the game's own speed and stamina rules.

**Tech Stack:** Unity 6000.6.6f1, URP 17.6.0, Input System 1.20.0, C#. No new packages.

**Spec:** [FloorOneMapPlan.md](FloorOneMapPlan.md), [FloorOneMap.json](FloorOneMap.json) (the drawing), [FloorOneMap.png](FloorOneMap.png)

## Global Constraints

- The game does not change: no edit to `RoomGreybox.unity`, the protocol, a package or an existing script.
- The test scene is never saved under `Assets/`. The drawing is the only source. A changed drawing needs no code change.
- 0.5 m grid. Walls 0.42 m thick and 3.6 m high. Ceiling at 3.6 m (3 m until Bora asked for more on 2026-12-18). Shelves and machines 2.4 m high. Pillars of the ring and walls of the stations up to the ceiling.
- Body: height 2, radius 0.35, centre (0, 1, 0), step 0.3, skin 0.08. Camera at 1.65 m, field of view 75, near plane 0.05.
- Speeds and stamina come from `Settings/ChaseSettings.asset` through `ChaseRules.MoveSpeed` and `ChaseStamina.Step`. Today: 4 walking, 5.5 sprinting, 4.8 for the monster, 60% backwards.
- No sound.
- The room build does not run the new checks. They belong to a draft.
- Every Unity run is one process with a time limit. Unity must be closed. Run from the project folder.
- Nothing is committed or pushed without Bora's word. Unity makes the `.meta` files; they belong to the commit.

## Review Focus

1. An item lies behind a thin wall: the walker must not take it through the wall. (Task 3)
2. The walker pushes into walls, corners and shelves at sprint speed: it stays on the drawn floor and does not get stuck. (Task 3)
3. The drawing is missing, empty or off the grid: one clear message, and no half-built scene. (Task 1)
4. The scene has no network objects: Play mode must not log errors from the game's network code. (Task 3)
5. Another scene is open with unsaved work: Unity asks to save it first, and Cancel keeps everything. (Task 2)

## Files

| File under `Assets/BackroomsPvP/` | Job | Later |
| --- | --- | --- |
| `Editor/FloorOneMap.cs` | Reads the drawing. Gives walls, surfaces and walking ways. | Stays, for the real floor |
| `Editor/FloorOneMapChecks.cs` | Checks of the file above | Stays |
| `Editor/FloorOneDraft.cs` | Builds the test scene. Menu item. | Removed with the test floor |
| `Editor/FloorOneDraftViews.cs` | Pictures of every area, with a brightness check | Removed |
| `Editor/FloorOneDraftChecks.cs` | Checks of the built scene and the test walk | Removed |
| `Runtime/FloorDraftWalker.cs` | The walker, all inside `#if UNITY_EDITOR` | Removed |

Unity cannot attach an Editor script to an object, so the walker is the one file in `Runtime/`. It never enters a build. It makes the local clients out of date once, and Task 4 builds them again.

Every check class uses the project's pattern: a local `Check(bool ok, string why)` that counts and throws `InvalidOperationException`, then one `Debug.Log("[BPVP-…] PASS checks=" + checks)`.

Set this once per shell:

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity
```

---

### Task 1: Read the drawing and make the walls

**Files:**
- Create: `Assets/BackroomsPvP/Editor/FloorOneMap.cs`
- Test: `Assets/BackroomsPvP/Editor/FloorOneMapChecks.cs`

**Interfaces:**
- Consumes: `Docs/FloorOneMap.json`. Every `r` is `[x0, z0, x1, z1]` and every `at` is `[x, z]`, in metres.
- Produces, in namespace `BackroomsPvP.Editor`:

```csharp
[Serializable] internal sealed class FloorOneMap
{
    internal const string DrawingPath = "Docs/FloorOneMap.json";
    internal const float Cell = 0.5f, WallThickness = 0.42f, WallHeight = 3f, BlockHeight = 2.4f;

    [Serializable] internal sealed class Room { public string n, color, light; public float[] r; }   // light: dark, normal, bright
    [Serializable] internal sealed class Block { public float[] r; public bool full; }               // full: up to the ceiling
    [Serializable] internal sealed class Spot { public string n; public float[] at; }
    [Serializable] internal sealed class Door { public string n, k; public float[] at, r; }          // k: card, shifting; r: the opening
    [Serializable] internal sealed class Gate { public string n; public float[] r; }
    [Serializable] internal sealed class Picture { public string file; public float x0, y0, k; }     // pixel = (x0 + x*k, y0 - z*k) from the top left
    public Room[] rooms; public Block[] solids, mesh; public Spot[] items, landmarks; public Door[] doors; public Gate[] gates; public Picture[] picture;

    internal readonly struct Face { public readonly Vector3 From, To, Normal; public readonly float Height; public readonly Room Look; }

    internal static FloorOneMap Load(string path = DrawingPath);
    internal static FloorOneMap Parse(string json);          // both throw InvalidOperationException that names the problem
    internal static Vector2Int CellAt(Vector3 world);
    internal static Vector3 Centre(Vector2Int cell);         // y = 0
    internal bool IsCarved(Vector2Int cell);                 // inside a room
    internal bool IsFree(Vector2Int cell);                   // carved and not under a solid or mesh piece
    internal Room RoomAt(Vector2Int cell);                   // the last room in the list that covers the cell, or null
    internal List<Vector2Int> BodyPlaces();                  // free cells whose eight neighbours are free
    internal Vector3 Middle(string room);                    // the body place nearest to the average of all cells with that name
    internal List<Rect> Walls();                             // Rect x, y = world x, z
    internal List<Face> Faces();
    internal List<Vector3> Way(Vector3 from, Vector3 to, bool cardDoorsOpen);   // shortest way over body places; empty when there is none
}
```

- [ ] **Step 1: Write the checks.** `public static void Run()`, menu `BackroomsPvP/Checks/Run New Floor 1 Map Checks`. Give `FloorOneMap` stubs that return empty lists, so that it compiles.

```csharp
// Two rooms joined by a passage, with one block. Counted by hand.
const string Sample = @"{""rooms"":[{""n"":""A"",""r"":[0,0,4,4],""color"":""#808080"",""light"":""normal""},
 {""n"":""Passage"",""r"":[4,1,7,3.5],""color"":""#808080"",""light"":""normal""},{""n"":""B"",""r"":[7,0,10,3],""color"":""#808080"",""light"":""normal""}],
 ""solids"":[{""r"":[1,1,2,2],""full"":false}],""mesh"":[],""items"":[],""landmarks"":[],""doors"":[],""gates"":[],""picture"":[]}";
var sample = FloorOneMap.Parse(Sample);
Check(sample.Walls().Count == 12, "the example has 12 walls, not " + sample.Walls().Count);
Check(Mathf.Abs(sample.Walls().Sum(w => Mathf.Max(w.width, w.height)) - 37.04f) < 0.01f, "the example walls are 37.04 m long");
Check(HasWall(sample, 4.04f, 3.54f, 7.46f, 3.96f), "the passage's north wall also closes the corner at room B");
Check(HasWall(sample, 4.04f, -0.46f, 4.46f, 0.96f), "room A's east wall stops at the passage");
Check(sample.Faces().Count == 16 && Mathf.Abs(sample.Faces().Sum(f => Vector3.Distance(f.From, f.To)) - 34f) < 0.01f, "the example shows 16 surfaces, 34 m");
Check(sample.Faces().Count(f => f.Height == FloorOneMap.BlockHeight) == 4, "the block has four sides, 2.4 m high");

var map = FloorOneMap.Load();
Check(map.rooms.Length > 100 && map.items.Count(i => i.n == "Item") == 19, "the whole drawing is read");
Check(map.Walls().TrueForAll(w => CellsUnder(w).TrueForAll(c => !map.IsCarved(c))), "no wall stands on drawn floor");
Check(!Leaks(map), "nobody gets out between two walls");
Vector3 start = map.Middle("Start");
foreach (var spot in map.items)
{
    Vector3 at = new Vector3(spot.at[0], 0, spot.at[1]);
    bool locked = map.RoomAt(FloorOneMap.CellAt(at)).n == "Supplies";
    Check(map.Way(start, at, true).Count > 0, spot.n + " can be reached with the card");
    Check(map.Way(start, at, false).Count > 0 == !locked, spot.n + (locked ? " needs the card" : " needs no card"));
}
Check(Says(() => FloorOneMap.Load("Docs/none.json"), "Docs/none.json") && Says(() => FloorOneMap.Parse(""), "empty") && Says(() => FloorOneMap.Parse("{}"), "rooms"), "a missing or empty drawing is named");
Check(Says(() => FloorOneMap.Parse(Sample.Replace("[1,1,2,2]", "[1,1,2.2,2]")), "grid") && Says(() => FloorOneMap.Parse(Sample.Replace("[0,0,4,4]", "[0,0,4]")), "four numbers"), "a wrong drawing is named");
```

  `Leaks` floods a 0.1 m grid from the start, stopped only by `Walls()`, and returns true when it reaches a cell that is neither carved nor next to a carved cell. Limit: 800,000 cells, then it throws. `Says(action, words)` returns true when the action throws an `InvalidOperationException` whose message contains the words.

- [ ] **Step 2: Run them and see them fail**

```bash
mkdir -p TestResults; "$UNITY" -batchmode -quit -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneMapChecks.Run -logFile TestResults/floor1-map.log; grep -E "BPVP-FLOOR1|error CS|InvalidOperation" TestResults/floor1-map.log | head
```

Expected: `InvalidOperationException: New Floor 1 map: the example has 12 walls, not 0`

- [ ] **Step 3: Implement `FloorOneMap`**, with `JsonUtility`.
  - **Walls:** take every solid cell that shares an edge with carved floor, once for walls along x and once for walls along z. Neighbouring cells in a line make one wall through their centres. At each end, the wall goes on to the centre of the next cell when that cell is solid and touches carved floor, if only at a corner. Then add 0.21 m.
  - **Faces:** the border between a free cell and a cell that is not free. Join them in a line while the direction, the height and the room's colour and light are the same. Height 3 at a wall and at a full block, else 2.4. Above a low block, the part from 2.4 m to the ceiling is closed too. `Normal` points into the free cell. Mesh pieces get no faces.
  - **Way:** eight directions, no cutting of corners. It starts at the nearest body place and ends at the reachable body place nearest to the target. When that one is more than 1.2 m from the target, there is no way. With `cardDoorsOpen` false, the cells in the `r` of card doors are closed.

- [ ] **Step 4: Run the command of Step 2 again**

Expected: `[BPVP-FLOOR1-MAP] PASS checks=` and no `error CS`. For comparison, a trial in Python gave 481 walls and 895 faces.

---

### Task 2: Build the scene

**Files:**
- Create: `Assets/BackroomsPvP/Editor/FloorOneDraft.cs`, `Assets/BackroomsPvP/Editor/FloorOneDraftViews.cs`
- Test: `Assets/BackroomsPvP/Editor/FloorOneDraftChecks.cs`

**Interfaces:**
- Consumes: everything from Task 1.
- Produces:

```csharp
internal static class FloorOneDraft
{
    internal const string RootName = "New Floor 1 test";
    internal static Func<bool> MayLeaveScene;               // EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo
    public static void Open();                              // menu BackroomsPvP/Level/Open New Floor 1 Test
    internal static Transform Build(FloorOneMap map);       // into the active scene; returns the root
}
// Children of the root: "Floor", "Walls", "Blocks", "Surfaces", "Ceilings", "Card doors", "Marks", "Things", "Signs", "Landmarks"
// Things and landmarks have the names from the drawing, for example "Item", "Stun gun spot", "slow red lamp".
public static class FloorOneDraftViews { public static void Capture(); }        // writes TestResults/FloorOneDraft/*.jpg
public static class FloorOneDraftChecks { public static void Scene(); }
```

**What the scene holds:**

| Part | Values |
| --- | --- |
| Floor | One box collider with its top at y 0 under the whole map. No ceiling collider. |
| Walls | One box collider per `Walls()` entry, without a renderer |
| Blocks | One box collider per solid and mesh piece |
| Surfaces | One mesh per look (colour and light) from `Faces()`, plus floor and block tops at 2.4 m. The ceilings at 3.6 m are separate objects on `PrototypeLevelLayout.RoofLayer`. UV = metres / 3.2. |
| Mesh pieces | Bars 4 cm wide, 15 cm apart, with a rail at the top and bottom |
| Materials | Copies in memory of `Worn Concrete Floor`, `Cast Concrete` and `Steel Ceiling`. The floor takes the room's colour and the walls take 70% of it. |
| Light of a lit area | Emission from the material's own texture: floor 0.38, walls facing north or south 0.34, east or west 0.25, ceiling 0.12. The bright hall gets 1.5 times as much. A dark area gets none. |
| Scene light | Flat ambient (0.14, 0.14, 0.17), no fog, no sky, no sun |
| Card doors | A yellow box with a collider fills the opening. |
| Marks under the ceiling | Blue strip at the shifting wall, pink strips at the later gates, no collider |
| Things | Orange boxes of 0.25 m at the 19 items, white at the stun gun places, yellow at the card places. Fuse, power switch and paper map are blue boxes with their name. A thing in a dark area does not glow. |
| Signs | 1, 2 and 3 in the stations, 1 m high |
| South side of the ring | A ceiling tube that flickers: white point light, range 8, intensity 2 |
| West side | Nine hanging cables, 4 cm thick, with their ends 1.2 to 2.2 m above the floor, no collider |
| North side | A red lamp that swells and fades in 4 seconds: range 8, intensity 2 |
| East side | A wet, shiny patch of 3 x 2 m and a drop that falls every 1.5 seconds |

- [ ] **Step 1: Write `Scene()`.** It opens an empty scene, checks Cancel and calls `Build`. `FloorOneDraft.Build` is a stub that returns an empty root.

```csharp
FloorOneDraft.MayLeaveScene = () => false; FloorOneDraft.Open();
Check(GameObject.Find(FloorOneDraft.RootName) == null, "Cancel keeps the open scene");
Check(Count("Walls") == map.Walls().Count && root.Find("Walls").GetComponentsInChildren<Renderer>().Length == 0, "every wall is an invisible collider");
Physics.SyncTransforms();
Check(map.BodyPlaces().TrueForAll(c => Fits(c) || InCardDoor(c)), "the player's body fits wherever the drawing says so");
Check(CellsBesideFloor(map).TrueForAll(c => Physics.CheckSphere(FloorOneMap.Centre(c) + Vector3.up, 0.1f)), "every wall in the drawing stops a player");
Check(Count("Card doors") == 3 && CardDoorCells(map).TrueForAll(c => !Fits(c)), "closed card doors leave no gap");
Check(Things("Item") == 19 && Things("Stun gun spot") == 4 && Things("Card spot") == 3, "all things are there");
Check(root.GetComponentsInChildren<Light>().Length == 2, "only the two ring lamps are real lights");   // the walker stands beside the root, not in it
Check(AverageEmission("Pillar Ring") == 0 && AverageEmission("Dark Ward") == 0 && AverageEmission("Laundry") == 0 && AverageEmission("Cell Row") > AverageEmission("Offices"), "dark places are dark and the hall is bright");
Check(string.IsNullOrEmpty(root.gameObject.scene.path), "the scene is not saved");
```

  `Fits(c)` is `!Physics.CheckCapsule` at the cell's centre with radius 0.35, from y 0.45 to y 1.65.

- [ ] **Step 2: Run it and see it fail**

```bash
"$UNITY" -batchmode -quit -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Scene -logFile TestResults/floor1-scene.log; grep -E "BPVP-FLOOR1|error CS|InvalidOperation" TestResults/floor1-scene.log | head
```

Expected: `InvalidOperationException: New Floor 1 scene: every wall is an invisible collider`

- [ ] **Step 3: Implement `FloorOneDraft`.** `Open` does nothing while Play mode runs or when `MayLeaveScene` returns false. It loads the drawing **before** it makes the new scene, so a broken drawing changes nothing.

- [ ] **Step 4: Run the command of Step 2 again**

Expected: `[BPVP-FLOOR1-SCENE] PASS checks=`

- [ ] **Step 5: Implement `FloorOneDraftViews.Capture`**, with the camera and saving code of `LabyrinthWallViews` as the pattern and `ShaderUtil.allowAsyncCompilation = false`. One picture from above without the ceiling. One picture per room name that has no "passage" in it: the camera stands at 1.65 m at the body place of that room with the longest free view and looks along it. One more with the flashlight for each dark area. Join them into sheets of 5 x 5 pictures, 480 x 270 each, and log the names in the same order. Log the average brightness (0 to 1) of every picture. Throw when a lit area is outside 0.20 to 0.65, or a dark area without the flashlight is above 0.12. The two ring lamps are off for that measurement.

- [ ] **Step 6: Take the pictures and look at the sheets and the picture from above**

```bash
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftViews.Capture -logFile TestResults/floor1-views.log; grep -E "BPVP-FLOOR1|InvalidOperation" TestResults/floor1-views.log | tail; ls TestResults/FloorOneDraft
```

Expected: `[BPVP-FLOOR1-VIEWS] PASS`. By eye: the picture from above matches `FloorOneMap.png`, no gaps in walls or corners, no stretched texture, no cyan, and the flashlight shows shelves and pillars in the dark areas. Change the light numbers in the table when a picture is too dark or too flat.

---

### Task 3: The walker

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/FloorDraftWalker.cs`
- Modify: `Assets/BackroomsPvP/Editor/FloorOneDraft.cs` (adds the walker beside the root, at `Middle("Start")`, looking north)
- Test: `Assets/BackroomsPvP/Editor/FloorOneDraftChecks.cs`

**Interfaces:**
- Consumes: the root and its children from Task 2, and `FloorOneMap.Way`.
- Produces, in namespace `BackroomsPvP`, for the Editor only:

```csharp
public sealed class FloorDraftWalker : MonoBehaviour
{
    [Serializable] public sealed class Area { public string Name; public Rect Rect; }
    public ChaseTuning Tuning; public Vector3 SurvivorStart, MonsterStart; public Area[] Areas;      // filled by FloorOneDraft.Build; the last area wins
    public Transform Things, CardDoors, Landmarks, Signs; public string MapFile; public Vector3 MapPlace;   // the walker loads the picture itself; x0, y0, k
    public bool Monster, HasCard; public int ItemsFound; public float Seconds, Metres;
    public Vector3[] Route; public bool RouteDone;          // when set, the walker follows it with the same movement code as the keys
    public void Restart(bool monster);                      // back to that start, everything closed and nothing found
    public void PlaceAt(Vector3 point, float yaw);          // also fills the stamina bar
    public void Move(Vector2 axes, bool sprint, float dt);
    public bool CanTake(Transform thing);                   // within 1.2 m on the floor and no wall between
}
```

**Controls:**

| Key | Effect |
| --- | --- |
| **W A S D**, mouse | Walk and look, with `LocalLookSettings.ScaleDelta(delta, 0.12f)` and a look limit of 85 degrees |
| **Shift** | Sprint forward, survivor only, with the stamina bar |
| **F** | Flashlight, survivor only, as in the game: spot, range 18, intensity 60, angles 50 and 30, colour (1, 0.96, 0.86), soft shadows, at eye + (0.18, -0.12, 0.5) |
| **M** (hold) | The map picture with a red dot and the view direction |
| **1**, **2** | Start again as a survivor, or as the monster |
| **N** | Monster only: dark sight on or off. On raises the ambient light to (0.45, 0.45, 0.5). It is off at first, as in today's game. |
| **H** | Hide or show the text |
| **Esc**, left click | Free the mouse, catch it again |

The text at the top shows the area, the time, the metres walked, the items found ("5 of 19") and the card. Each `Restart` shows one random stun gun place and one random card place and hides the others. Walking onto a thing takes it. As in the game, walking up to a card door with the card (1.5 m) opens that door, and it stays open. The monster takes nothing, so the card doors stay closed when Bora walks as the monster.

- [ ] **Step 1: Write the test walk** `public static void Walk()` in `FloorOneDraftChecks`. It opens the test floor, enters Play mode with `Time.captureDeltaTime = 0.02f` and drives the walker from `EditorApplication.update`. Parts 2 to 4 call `PlaceAt` and `Move` directly, with steps of 0.02 s. It ends with `EditorApplication.Exit(0)` or `Exit(2)`. It logs FAIL and exits when the walker gets no closer for 3 seconds of game time, and after 150 real seconds in any case. `FloorDraftWalker` is a stub that does not move.

```csharp
// 1. The whole round without a card: Start, Station 1, Station 2, Station 3, Exit.
Check(walker.RouteDone, "the walker reaches the exit past all three stations");
Check(walker.Metres > 320 && walker.Metres < 380, "the round is about 355 m, not " + walker.Metres);
Check(Mathf.Abs(walker.Metres / walker.Seconds - 4f) < 0.1f, "a survivor walks 4 m/s");
// 2. Speeds, 1 second each, in Cell Row.
Near(5.5f, SpeedOf(forward, sprint: true)); Near(2.4f, SpeedOf(backward, sprint: true)); Near(4.8f, SpeedOf(forward, sprint: true, monster: true));
Check(Mathf.Abs(SprintSecondsFromFull() - 3f) < 0.05f, "a full bar lasts 3 seconds");
// 3. Pushing: at the middle of every room, 1 second of sprint in each of 8 directions.
Check(everyPush.TrueForAll(p => map.IsFree(FloorOneMap.CellAt(p)) && Mathf.Abs(p.y) < 0.1f), "pushing into walls never leaves the floor");
// 4. Things.
Check(takeAlongWall && !takeThroughWall, "an item cannot be taken through a wall");   // the same item, 1 m away beside a wall of the start room, then behind it
Check(doorClosedWithoutCard && doorOpenWithCard && otherDoorsStillClosed, "the card opens only the door in front of the walker");
Check(monsterFound == 0 && monsterLightOff, "the monster takes nothing and has no flashlight");
Check(stunGunsShown == 1 && cardsShown == 1 && itemsShown == 19, "one stun gun and one card per round");
// 5. Play mode keeps the scene whole and the log quiet.
Check(root.GetComponentsInChildren<MeshFilter>().All(f => f.sharedMesh != null && f.GetComponent<Renderer>().sharedMaterial != null), "no surface is lost when Play mode starts");
Check(errors.Count == 0, "Play mode logs no error: " + string.Join(" | ", errors));
```

- [ ] **Step 2: Run it and see it fail**

```bash
"$UNITY" -batchmode -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Walk -logFile TestResults/floor1-walk.log; echo "exit $?"; grep -E "BPVP-FLOOR1|error CS|InvalidOperation" TestResults/floor1-walk.log | tail
```

Expected: `exit 2` and `[BPVP-FLOOR1-WALK] FAIL` with "the walker reaches the exit past all three stations"

- [ ] **Step 3: Implement `FloorDraftWalker`.** `Move` sends `ChaseStamina.Step` and `ChaseRules.MoveSpeed` into one `CharacterController.Move`, with gravity -20 (-2 on the ground) as in `LanPlayer`. Keys and `Route` both call `Move`. `CanTake` uses `Physics.Linecast` from the chest (y 1.2) to the thing and ignores the walker. The text, the bar and the map use `OnGUI`. `Start` calls `FlashlightShaderWarmup.Warm(camera, flashlight)` outside batch mode.

- [ ] **Step 4: Run the command of Step 2 again, then Task 2's scene check**

Expected: `exit 0`, `[BPVP-FLOOR1-WALK] PASS checks=` and `[BPVP-FLOOR1-SCENE] PASS checks=`. The log also gives the walking time of each part of the round.

---

### Task 4: Guide, room build and Bora's walk

**Files:**
- Create: `Docs/FloorOneTestGuide.md`, `Docs/Verification/FloorOneDraftEvidence.txt`
- Modify: `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/Verification/README.md`, `CLAUDE.md`

- [ ] **Step 1: Write the guide.** How to open it: **BackroomsPvP > Level > Open New Floor 1 Test**, then Play. The controls table. Then a table to fill in, with these questions:

| Try | Look at |
| --- | --- |
| Walk 1 to 2 to 3 to the exit, without the map | Too long, too short? Where do you get lost, and is it the good kind? |
| Walk it again as the monster | Do the areas feel different? Which one is boring? |
| Enter the ring, the ward and the laundry without the flashlight, then with it | Dark enough to scare, light enough to play? |
| In the ring, find north, south, east and west | Do the four landmarks work? |
| Press **N** as the monster in a dark area | Should the monster see in the dark? Today it has no flashlight. |
| Look for items for five minutes | Fun or a chore? Which places are unfair? |
| Cell Row and the detours around it | Does the short way feel risky? |

- [ ] **Step 2: Run the room build and the client check on the Mac,** because the walker made the clients out of date. Use the first two commands of "Checks on the Mac" in `CLAUDE.md`.

Expected: no `Aborting batchmode`, `[BPVP-LOCAL-CLIENT-CHECKS] PASS` and 4x SMOKE PASS. `git status --short` lists only the files of this plan and the map plan's documents.

- [ ] **Step 3: Record the results** in the evidence file: the PASS lines, the walking times and the brightness numbers. In `Docs/Checklist.md`, the test floor is "Implemented and automatically verified" and Bora's walk is **pending**. Add the guide to the lists in `CLAUDE.md` and `Docs/Plan.md`.

- [ ] **Step 4: Stop.** Show Bora three pictures and the guide. Ask before any commit.

---

## What this floor cannot show

Bora is alone in it. It says nothing about a real chase, voice, or whether the monster is too strong. Four friends decide that on the real floor.

## After Bora's walk

1. Bora's changes go into the drawing. The menu item builds the new version. Repeat until Bora accepts the floor.
2. A new plan puts it into the game: the wall list, card doors, cameras, lights, Security map, handheld map, voice areas, spawn points and the test positions. `FloorOneMap` stays and gives the walls. The other test files are removed.
3. Then the items, then puzzles 2 and 3 with the later gates.
