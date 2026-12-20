# Stone Puzzle on the Test Floor Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bora plays the whole stone puzzle alone on the new Floor 1 test floor, before anything in the game changes.

**Architecture:** The deal and the rules are engine-free classes in `Rules/`, which the game uses later. The test floor's builder makes the objects in memory from the drawing. One new Editor-only component handles looking, holding **E** and carrying, and the walker asks it first before its gates.

**Tech Stack:** Unity 6000.6.6f1, URP 17.6.0, Input System 1.20.0, C#. No new packages.

**Spec:** [StonePuzzlePlan.md](StonePuzzlePlan.md), approved by Bora (decision 125)

**Status:** Built. Decision 127 replaced the fire rules of Task 4: papers go in by hand, a hand gets hot, and a paper burns for 1.5 seconds. The design has the current rules.

## Global Constraints

- The game does not change: no edit to `RoomGreybox.unity`, today's puzzle, the protocol (**FOOTSTEPS-v71**) or a package.
- `Rules/` has no engine references. `Runtime/FloorDraftPuzzle.cs` is all inside `#if UNITY_EDITOR`, like the walker.
- The test scene is never saved. Symbols, meshes and materials are made by code. No sound.
- Hold times in seconds, all constants at the top of `FloorDraftPuzzle`: search 3, lay down 1, cut 3, hang up 3, take down 1.5, pull 1.5, take the key 0 (a press), open the exit 1, paper on the fire 1. Reach 1.5 m, and 2.5 m for a square of the sheet.
- Rule times, constants in `Rules/`: stuck stones 20, curse 20, burning 3.
- Eight symbols, 8 x 8 stones, squares of 0.22 m, sheet 2 x 2 m with strips of 0.24 m along the top and the left.
- Every Unity run is one process with a time limit. Unity must be closed. Any script outside Unity runs as one process under a 2 GB watchdog.
- Nothing is committed or pushed without Bora's word. Each task ends with a checkpoint instead of a commit. Unity makes the `.meta` files; they belong to the later commit.

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity
check() { "$UNITY" -batchmode -quit -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.$1 -logFile TestResults/$2.log; grep -E 'BPVP|error CS' TestResults/$2.log; }
walk() { "$UNITY" -batchmode -nographics -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Walk -logFile TestResults/floor1-walk.log; grep -E 'BPVP|error CS' TestResults/floor1-walk.log; }
```

## Review Focus

1. **E** is let go or the view turns away halfway: nothing is done, and the next hold starts from zero. (Task 3)
2. **1** is pressed in the middle of everything (sheet hanging, hand cursed, a thing carried): the new game starts clean. (Task 3)
3. One of the walls is searched, or a thing is taken, from the other side of a wall: it does not work. (Task 3)
4. **E** stays held after an action: the next action does not start until **E** is released. (Task 3)
5. A thing is put down under a gate, against a wall or on a desk: it can be taken again. (Task 3)

## Files

| File under `Assets/BackroomsPvP/` | Job | Later |
| --- | --- | --- |
| `Rules/StonePuzzleDeal.cs` | What one game deals, from a seed | Stays |
| `Rules/StoneWallRules.cs` | Sheet, cuts, stones, stuck time, curse | Stays |
| `Rules/FireRules.cs` | Papers on the fire | Stays |
| `Rules/StoneSymbols.cs` | The eight drawings as lines | Stays |
| `Editor/StonePuzzleChecks.cs` | Checks of the four files above | Stays |
| `Runtime/FloorDraftPuzzle.cs` | Looking, holding **E**, carrying, texts | Removed with the test floor |
| `Editor/FloorOneDraftPuzzle.cs` | Builds the objects; a second part of `FloorOneDraft`, which becomes `partial` | Removed |
| `Runtime/FloorDraftWalker.cs`, `Editor/FloorOneDraft*.cs`, `Editor/FloorOneMap*.cs` | Changed | As today |

`Docs/FloorOneMap.json` is written by the local script `.superpowers/sdd/floor-1-map/export_map.py`. Add every new entry there too, run it, and check that `git diff` shows only the new entries.

---

### Task 1: The deal and the rules of the stones

**Files:**
- Create: `Rules/StonePuzzleDeal.cs`, `Rules/StoneWallRules.cs`
- Test: `Editor/StonePuzzleChecks.cs`

**Interfaces:**
- Produces, in namespace `BackroomsPvP`:

```csharp
public enum SymbolColour { White, Red, Blue }
public sealed class StonePuzzleDeal
{
    public const int Symbols = 8, Places = 5;
    public static StonePuzzleDeal Create(int seed, int spots);   // spots >= 2, else ArgumentOutOfRangeException
    public int Seed { get; }
    public bool Survives(int symbol);            // the fire: two right ones and two false ones
    public SymbolColour Colour(int symbol);      // through the glasses: 3 red, 3 blue, 2 white (the false ones)
    public bool RedIsColumns { get; }
    public int ColumnSymbol(int column); public int RowSymbol(int row);   // the strips: each a new order of all eight
    public int WallSymbol(int slot);             // the order on the colour room's wall
    public int Column { get; } public int Row { get; }                    // the right square; column 0 left, row 0 top
    public int Place { get; } public int GlassesSpot { get; } public int SheetSpot { get; }   // the two spots differ
}
public enum SheetState { Away, OnFloor, Hanging }
public enum PullResult { Nothing, Stuck, Wrong, Right }
public sealed class StoneWallRules
{
    public const double StuckSeconds = 20;
    public StoneWallRules(StonePuzzleDeal deal);
    public bool PipeOut { get; } public SheetState Sheet { get; } public bool Solved { get; }
    public bool Search(int place);                       // true and PipeOut only at the deal's place
    public bool LayDown();                               // needs PipeOut and Away
    public bool CanCut(int column, int row); public bool Cut(int column, int row);   // on the floor, not cut yet, one per hanging
    public bool HangUp();                                // on the floor with at least one hole
    public bool TakeDown();                              // hanging and not solved; the next cut is free again
    public bool IsCut(int column, int row);
    public double StuckLeft(double now);
    public PullResult Pull(int column, int row, double now);   // Nothing: not hanging or no hole there
}
public struct HandCurse { public const double Seconds = 20; public void Start(double now); public double Left(double now); }
```

- [x] **Step 1: Write the checks.** `public static void Run()`, menu `BackroomsPvP/Checks/Run Stone Puzzle Checks`, last line `[BPVP-STONE-PUZZLE] PASS checks=<n>`. Give the classes stubs so that it compiles.

```csharp
var places = new HashSet<int>(); var squares = new HashSet<(int, int)>(); int redColumns = 0;
for (int seed = 0; seed < 2000; seed++)
{
    var d = StonePuzzleDeal.Create(seed, 15); var all = Enumerable.Range(0, 8).ToList();
    var alive = all.Where(d.Survives).ToList(); var red = all.Where(s => d.Colour(s) == SymbolColour.Red).ToList(); var blue = all.Where(s => d.Colour(s) == SymbolColour.Blue).ToList();
    Check(alive.Count == 4 && red.Count == 3 && blue.Count == 3 && alive.Count(s => d.Colour(s) == SymbolColour.White) == 2, "four survive, two of them false");
    Check(alive.Count(red.Contains) == 1 && alive.Count(blue.Contains) == 1, "one red and one blue symbol survive");
    foreach (var strip in new Func<int, int>[] { d.ColumnSymbol, d.RowSymbol, d.WallSymbol }) Check(all.Select(strip).Distinct().Count() == 8, "every strip shows all eight symbols");
    int r = alive.Single(red.Contains), b = alive.Single(blue.Contains);
    Check(d.ColumnSymbol(d.Column) == (d.RedIsColumns ? r : b) && d.RowSymbol(d.Row) == (d.RedIsColumns ? b : r), "the clues alone give the right square");
    Check(d.GlassesSpot != d.SheetSpot && d.GlassesSpot >= 0 && d.GlassesSpot < 15 && d.SheetSpot >= 0 && d.SheetSpot < 15, "two different spots");
    Check((from x in alive from y in alive where x != y select (x, y)).Count() == 12 && red.Count * blue.Count == 9, "12 squares without the colours, 9 without the fire");
    places.Add(d.Place); squares.Add((d.Column, d.Row)); if (d.RedIsColumns) redColumns++;
}
Check(places.SetEquals(Enumerable.Range(0, 5)) && squares.Count == 64 && redColumns > 900 && redColumns < 1100, "all places, squares and both colour rules come up");
```

  Also check: the same seed twice gives the same deal in every member; seed 1 with 15 spots gives fixed values written into the check after the first green run (they must never change). For `StoneWallRules`, one line each: a wrong place leaves `PipeOut` false; `LayDown` before the pipe fails; a second `Cut` before `HangUp` fails; `HangUp` without a hole fails; `Pull` where there is no hole gives `Nothing`; a wrong hole gives `Wrong` and then `Stuck` at 19.9 s and not at 20 s; after `TakeDown` a second cut works and the old hole is still `IsCut`; the right hole gives `Right`, `Solved`, and `TakeDown` fails afterwards. `HandCurse`: 20 left at the start, 0 at 20 s, 0 for a default value.

- [x] **Step 2: Run it and see it fail.** `check StonePuzzleChecks.Run stone-puzzle`. Expected: an exception from the first check.
- [x] **Step 3: Implement both files.** Use a small own random generator (xorshift32, seed 0 replaced by a constant) and Fisher-Yates shuffles. `System.Random` may differ between runtimes, and the game needs the same deal everywhere.
- [x] **Step 4: Run it again.** Expected: `[BPVP-STONE-PUZZLE] PASS`.
- [x] **Step 5: Checkpoint.** `git status` shows only the new files and their `.meta`.

### Task 2: The places on the drawing and the objects of the stone place

**Files:**
- Create: `Rules/StoneSymbols.cs`, `Editor/FloorOneDraftPuzzle.cs`
- Modify: `Docs/FloorOneMap.json`, `Editor/FloorOneMap.cs`, `Editor/FloorOneDraft.cs` (`partial`; `Build` calls `BuildPuzzle(map, root)` last)
- Test: `Editor/FloorOneMapChecks.cs`, `Editor/FloorOneDraftChecks.cs` (Scene), `Editor/StonePuzzleChecks.cs`

**Interfaces:**
- Consumes: `StonePuzzleDeal.Symbols`, `StonePuzzleDeal.Places`.
- Produces:
  - In the drawing: `"stones": [{"n": "Lockers", "r": [-28.5, 4.5, -25.5, 7.5], "side": "S"}, {"n": "Pillar Ring", "r": [7, 44.5, 10, 47.5], "side": "E"}, {"n": "Offices", "r": [-58, 88, -55, 91], "side": "W"}, {"n": "Boiler Plant", "r": [-5, 88, -2, 91], "side": "E"}, {"n": "Laundry", "r": [29, 57, 32, 60], "side": "S"}]` and `"exitdoor": [{"n": "Exit door", "r": [57.5, 42.5, 60, 45], "side": "E"}]`. `r` is the free floor in front, `side` the side of `r` where the wall is.
  - `FloorOneMap.WallPlace { string n, side; float[] r; }`, fields `WallPlace[] stones, exitdoor`, and `internal (Vector3 foot, Vector3 into) Wall(WallPlace p)`: the middle of the wall line at y 0, and the direction into the room.
  - `internal List<Spot> FloorOneMap.OpenItems()`: the `Item` spots a survivor reaches from Start without a card or a key.
  - `public static float[][] StoneSymbols.Lines(int symbol)`: polylines x0, y0, x1, y1, … in a box from 0 to 1.
  - Under the root a part `Puzzle` with children `Stone place 0` to `4`, each with `Pipe`, `Stones`, `Rubble`, `Stone` (the one that comes out), `Hole` and `Exit key`, all inactive; `Sheet` (`Roll`, `Strips`, `Square c r` x 64, `Column symbol i`, `Row symbol i`) inactive; `Exit door` with `Panel` and `Dark`.

The eight drawings, in pairs that look alike:

| Symbols | Drawing |
| --- | --- |
| 0, 1 | A triangle standing on a short stick; the same with a second line across the stick |
| 2, 3 | A spiral of two turns that opens to the right; the same opening to the left |
| 4, 5 | An eye (two arcs) with a vertical line in it; the same with two vertical lines |
| 6, 7 | A fork with three prongs up; the same with the middle prong crossed |

- [x] **Step 1: Write the checks.**
  - Map: five `stones` with the names above and one `exitdoor`; `Parse` rejects a `side` other than N, E, S, W and an `r` off the grid, naming the place; every cell of each `r` is free and lies in one room with the place's name (`Exit` for the door); behind the whole wall side there is no drawn floor for 0.5 m; no item, gate or doorway lies in `r`; `Way(Start, middle of r, false, true)` is not empty; `OpenItems().Count == 15`.
  - Symbols: every point lies in the box; drawn into a 32 x 32 grid, any two symbols differ in at least 12 cells, so that a pair looks alike and is still two symbols.
  - Scene: part `Puzzle` exists; before the pipe is out no renderer is active in `Stone place *`; `Stones` covers 2 x 2 m from y 0.2 to 2.2, 0.02 to 0.06 m in front of the wall; the 64 squares are 0.22 m and lie in the sheet's 2 x 2 m; no piece of the puzzle has a collider.
- [x] **Step 2: Run them and see them fail.** `check FloorOneMapChecks.Run floor1-map`, `check FloorOneDraftChecks.Scene floor1-scene`, `check StonePuzzleChecks.Run stone-puzzle`.
- [x] **Step 3: Extend the drawing and its reader.** Edit `export_map.py` and the JSON the same way.
- [x] **Step 4: Build the objects.** Reuse `Show`, `Plain`, `Cylinder` and `MeshParts`. `Stones` is one mesh of irregular lumps that do not follow the 8 x 8 grid. Symbols are flat line meshes, 0.02 m wide on a 0.22 m square.
- [x] **Step 5: Run the three checks again.** Expected: three `PASS` lines.
- [x] **Step 6: Take one picture** of the Offices wall before and after the pipe, and of the sheet on the floor, with the camera code of `FloorOneDraftViews`. Look at them: the wall before must look like its neighbours, and all sixteen symbols on the sheet must be readable from 1.65 m height.

### Task 3: Playing the stone place

**Files:**
- Create: `Runtime/FloorDraftPuzzle.cs`
- Modify: `Runtime/FloorDraftWalker.cs`, `Editor/FloorOneDraft.cs` (`AddWalker` adds and fills the component), `Docs/FloorOneTestGuide.md`
- Test: `Editor/FloorOneDraftChecks.cs` (Walk, a new part 9 `StonePuzzle(map)` in `Editor/FloorOneDraftPuzzleChecks.cs`, a second part of that class)

**Interfaces:**
- Consumes: everything that Tasks 1 and 2 produce.
- Produces, on the walker's object:

```csharp
public enum Carried { None, Glasses, Sheet, ExitKey }
public sealed class FloorDraftPuzzle : MonoBehaviour
{
    public FloorDraftWalker Walker; public Transform Root; public Transform[] Spots;   // filled by FloorOneDraft; Spots in OpenItems order
    public StonePuzzleDeal Deal { get; } public StoneWallRules Wall { get; }
    public Carried Carrying { get; } public bool HasMap { get; } public bool Escaped { get; }
    public double Now { get; } public bool Cursed { get; } public double CurseLeft { get; }
    public string Line { get; } public float Progress { get; }
    public void NewGame(int seed);                 // everything back to the start
    public bool Use(bool holding, float dt);       // true: the puzzle has the E key in this step
    public bool PutDown();                         // at the feet; false with empty hands
    public string Answer();                        // the text behind P
}
```

  The walker gets `public FloorDraftPuzzle Puzzle`, `Controls.PutDown`, and these changes:
  - `Step` advances the puzzle, then calls `Interact(c.Use && !taken, dt)`, where `taken` is `Puzzle.Use(...)`. The puzzle gets no E while a gate is being lifted or held, or when the player is the monster.
  - While cursed, a lift runs at half speed, `TakeThings` takes nothing, and **M** shows nothing.
  - `Restart` calls `Puzzle.NewGame` with a random seed. **G** puts down, **P** shows the answer.
  - `DrawMap` marks the stone place with a blue ring when `HasMap`.
  - `OnGUI` shows `Line` and `Progress` where the gates' line is, the thing carried, and "Your hand is cursed: 14 s".

What **E** does, by what the survivor looks at within reach and with nothing solid between:

| Looked at | Condition | Effect |
| --- | --- | --- |
| One of the five walls | Pipe not out | "Search the wall", the same line at all five. Nothing there: "Nothing here." Right place: the plaster falls, the pipe comes out |
| The right wall | Pipe out, sheet carried | Lay the sheet down, its top at the wall |
| A square on the floor | `CanCut` | Cut it out |
| A strip of the sheet on the floor | A hole | Hang it up |
| A hole in the hanging sheet | Not stuck | Pull: `Wrong` starts the curse; `Right` moves the stone out and shows the key |
| The rest of the hanging sheet | Not solved | Take it down |
| Sheet roll, glasses, exit key | | Take it. With full hands the two change places |
| The paper map at Security | | Take the map. It does not fill the hands |
| The exit door | Exit key carried | Open it: "You are out", with the time and the metres |

A cursed hand can do none of these. The line then says "Your hand is cursed."

- [x] **Step 1: Write the walk checks**, driven through `Walker.Step` in steps of 0.02 s, with `NewGame(seed)` for fixed seeds. One check line for each:
  - Solve: for each of the five places one seed. Take the map, take the sheet from its spot, search, lay down, cut, hang, pull, take the key, open the exit. `Escaped` is true, and the mark on the map lies on the place's room.
  - Wrong stone: `CurseLeft` is 20; searching, taking and **M** do nothing; the flashlight works; a gate takes 3.0 s to the latch; after 20 s a second cut brings out the right stone.
  - The four other walls give "Nothing here." and all five show the same line before that.
  - The sheet cannot be laid down at the right wall before the pipe is out.
  - Review Focus 1: 2.9 s of a 3 s hold, then release, then 2.9 s again: nothing is done. The same with a look away.
  - Review Focus 2: `Restart(false)` with the sheet hanging, the hand cursed and the glasses or the key carried: nothing carried, no curse, all pieces hidden, the items back.
  - Review Focus 3: no wall line from behind any of the five walls, and no taking through a wall.
  - Review Focus 4: **E** held for 10 s at the right wall with the sheet carried: the pipe is out and the sheet is still carried.
  - Review Focus 5: put down under an open gate, 0.36 m from a wall and on a desk, and taken again each time.
  - The monster gets no line and can do nothing.
- [x] **Step 2: Change the old check** that counts shown items after a restart: one fewer, because the sheet lies in an item's place. "items x of y" in the text counts only the shown ones.
- [x] **Step 3: Run `walk` and see part 9 fail.**
- [x] **Step 4: Implement the component and the walker's changes.** Entering Play mode reloads the scene, so every reference must be a serialized field, and the puzzle's own materials need `_EMISSION` turned on again (see `RestoreGlow`).
- [x] **Step 5: Run `walk`, the map, the scene and the rule checks.** Expected: four `PASS` lines, and the old parts unchanged.
- [x] **Step 6: Update the guide**: the new keys **G** and **P**, how to play the stone place with **P**, and the questions from "What Bora judges" that fit this slice.
- [x] **Step 7: Build the Mac room client and run the Editor client check** (commands in `CLAUDE.md`), because the new `Rules/` files make the clients out of date. Expected: the same check lines as before and 4x SMOKE PASS.
- [x] **Step 8: Checkpoint.** Tell Bora that slice 1 is ready to try, and wait for the answer. The sheet is the riskiest part, and the next tasks repeat its way of looking and holding.

### Task 4: The fire room

**Files:**
- Create: `Rules/FireRules.cs`
- Modify: `Docs/FloorOneMap.json` (all rooms named Station 3 get `"light": "dark"`), `Editor/FloorOneDraftPuzzle.cs`, `Runtime/FloorDraftPuzzle.cs`, the guide
- Test: `Editor/StonePuzzleChecks.cs`, Scene and Walk checks

**Interfaces:**
- Produces:

```csharp
public enum PaperState { Waiting, Burning, Burned, Survived }
public sealed class FireRules
{
    public const double BurnSeconds = 3;
    public FireRules(StonePuzzleDeal deal);
    public bool Put(int symbol, double now);          // false while another paper burns or when this one is done
    public PaperState State(int symbol, double now);
}
```

  `FloorDraftPuzzle` gets `public FireRules Fire { get; }`. Under `Puzzle` a child `Fire` with `Flames` (a light without which the room is dark), `Paper 0` to `7` and `Pipe`.

The block in the middle of Station 3 becomes the chimney, so the drawing's floor does not change. Its west face has the fire at the bottom, with the papers in two rows of four above it and the pipe beside it. The papers hang in symbol order 0 to 7, so their order gives nothing away. **E** on a paper: "Put the paper on the fire". A burned paper leaves an empty place. A surviving one hangs in its place again and glows.

- [x] **Step 1: Write the checks.** Rules, over 200 seeds: each paper `Burning` at 2.9 s and done at 3 s; the four `Survived` are exactly `Deal.Survives`; a second `Put` while one burns fails; the same paper again fails. Scene: Station 3 is dark without the flames; the fire's pieces have no collider. Walk: all eight papers by hand in at most 60 s of walking time; a cursed hand cannot; a restart brings all papers back.
- [x] **Step 2: Run them and see them fail.**
- [x] **Step 3: Implement.**
- [x] **Step 4: Run all checks and take one picture** of the room with the fire. Look at it: eight papers readable from 2 m, the fire clearly the main light.
- [x] **Step 5: Update the guide and make a checkpoint.**

### Task 5: The glasses and the colour room

**Files:**
- Modify: `Editor/FloorOneDraftPuzzle.cs`, `Runtime/FloorDraftPuzzle.cs`, the guide
- Test: Scene and Walk checks

**Interfaces:**
- Consumes: `Deal.WallSymbol`, `Deal.Colour`, `Fire.State`, `Carried.Glasses`.
- Produces: `public SymbolColour Seen(int symbol)` on `FloorDraftPuzzle`: the colour as drawn now, always `White` without the glasses. Under `Puzzle` a child `Colours` with `Symbol 0` to `7`, `Pipe in` and `Pipe out`, and a child `Glasses`.

The symbols hang on the east face of the block in Station 1, in two rows of four by `WallSymbol(slot)`, 0.35 m high. The glasses lie at `GlassesSpot`. Carrying them turns the colours on and gives the view a faint tint. Red is (1.0, 0.35, 0.2) and blue is (0.35, 0.65, 1.0), here and on the sheet's strips.

- [x] **Step 1: Write the checks.** Without the glasses all eight are drawn white; with them three red, three blue, two white, as in `Deal.Colour`; after putting them down all are white again; carrying the sheet and taking the glasses leaves the sheet in their place. **The whole puzzle from the clues alone**, for five seeds: the check reads `Fire.State`, `Seen` and the strips, works out the square without `Deal.Column`, `Deal.Row` or `Answer()`, and escapes. Two items fewer are shown after a restart.
- [x] **Step 2: Run them and see them fail.**
- [x] **Step 3: Implement.**
- [x] **Step 4: Run all checks and take the picture** of the wall with and without the glasses.
- [x] **Step 5: Update the guide and make a checkpoint.** From here the puzzle can be solved without **P**.

### Task 6: The trail, and closing the work

**Files:**
- Modify: `Runtime/FloorDraftPuzzle.cs`, `Runtime/FloorDraftWalker.cs` (key **T**), the guide, `Docs/Checklist.md`, `Docs/Plan.md`, `CLAUDE.md`
- Create: `Docs/Verification/StonePuzzleEvidence.txt`
- Test: Walk checks

**Interfaces:**
- Produces: `public int TrailMarks { get; }` and `public bool ShowTrail`, on at the start. **T** changes it.

- [x] **Step 1: Write the checks.** Cursed and walking 10 m leaves 10 marks, give or take 1; standing still adds none; each mark is gone 10 s after it was made; no new mark after the curse ends; `ShowTrail` false draws none and keeps counting; a restart removes all.
- [x] **Step 2: Run them and see them fail, implement, and run them again.** A mark is a flat faint green patch of 0.3 m on the floor that also shows in dark rooms. Reuse the mark objects.
- [x] **Step 3: Run everything once more**: the rule, map, scene, views and walk checks, the Mac room build, the Editor client check and the chase test. Expected: every log ends with `PASS`.
- [x] **Step 4: Write the evidence and the documents.** In the checklist the puzzle is "Implemented and automatically verified", and Bora's try is pending.

[Design](StonePuzzlePlan.md) · [Test floor guide](FloorOneTestGuide.md) · [Current plan](Plan.md)
