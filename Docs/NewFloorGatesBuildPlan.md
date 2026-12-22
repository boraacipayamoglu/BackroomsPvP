# New Floor 1 in the game: build plan for the small gates step

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, the 20 unlocked iron-bar gates start closed, and players lift them and pull them down as on the test floor.

**Architecture:** the gate numbers and the lift curves move into the engine-free rules assembly (`GateRules`, `GateMotion`), and the test floor's walker reads them from there. The saved game floor gets the bars of the 20 unlocked gates and a `FloorGateSet` that names them. The host simulates every gate in its physics step and publishes one `GateBoard` (a lift per gate and the latched gates). Each computer moves its own bars from that board. A player holds a gate through the continuous input packet, like a rescue.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [NewFloorPlan.md](NewFloorPlan.md), "Small gates step", approved by Bora on 2026-12-21 (decision 128). The gate rules are decisions 102, 104, 106, 107 and 108 and the [test floor guide](FloorOneTestGuide.md#gates-and-keys). Bora chose the two open rules on 2026-12-22 (decision 131).

## Global constraints

- Only the 20 unlocked gates. Lifting and pulling down. Nothing else: no keys, no breaking, no duck-under, no jump, no crouch, no gate sound.
- The six locked gates stay as they are: standing closed, nobody opens them (step 4).
- Decision 131: closed bars stop the monster's hit and lunge, a rescue and every **E** use. Under a half-lifted gate the gap below the bars is open. While the monster holds a gate it cannot attack or lunge.
- The numbers are the test floor's first numbers, unchanged: reach 1.5 m, bars 2.4 m high, survivor latch after 1.5 s (0.35 s grab), monster latch after 1.1 s (0.25 s grab), tug 0.3 s, at most 1.5 m/s while lifting, a released gate falls by its weight (9.81 m/s²) and never onto a body in its opening.
- The monster cannot pull a gate down (decisions 106 and 107).
- The host decides everything. Clients send only which gate they hold **E** at.
- Today's Floor 1, Floor 2, the journey and their tests keep working at every task.
- The test floor stays the same: `FloorOneDraftChecks` Quick (MAP 176, SCENE 252, STONE-PUZZLE 23137) and Walk (PASS 376, the same five brightness values) must still pass.
- Missing or invalid authored data blocks the round start before anything changes (fail closed).
- Build name **NEW-FLOOR-GATES-v76** (`BackroomsPvP-LAN-NEW-FLOOR-GATES-v76`): the input packet and the scene change.
- Probes are compiled only under `#if UNITY_EDITOR || DEBUG`.
- Batch runs need Unity closed. One Unity process at a time through `.superpowers/sdd/NewFloorBuildPlan/u.sh` (time limit, memory watchdog). No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **A player who joins as a spectator during a round sees each gate as it stands.** Covered by `floor-return` in Task 2: the returned client sees the gate that was left open and 19 closed ones.
2. **The holder disappears.** A holder who disconnects, is captured, or whose input stops must not leave a gate hanging in the air. The host asks every holder in every physics step whether it still holds; a holder that is gone has let go. Covered by `gate-lift-early` (input stops) and `gate-holder-moved` (the holder is moved away with **E** still held).
3. **A gate never closes on a body.** Covered by `gate-rest-on-body` in Task 2.
4. **The next round starts with every gate closed,** also after a round that left gates open. Covered by the second `floor-start` and `gate-check-closed` at the end of the list.
5. **Nothing reaches between the bars.** A ray anywhere across a closed gate is stopped, not only one at the middle. Covered by the fit check in Task 3 (a ray every 5 cm at three heights) and by `gate-hit-through` in Task 2.

---

### Task 1: the gate rules

**Files:**
- Create: `Assets/BackroomsPvP/Rules/GateRules.cs`, `Assets/BackroomsPvP/Editor/GateRulesChecks.cs`
- Modify: `Assets/BackroomsPvP/Runtime/FloorDraftWalker.cs` (its gate numbers and curves read `GateRules`), `Assets/BackroomsPvP/Editor/RoomPrototypeBuilder.cs` (check list)

**Interfaces (produces):**

```csharp
public static class GateRules
{
    public const float Reach = 1.5f, Height = 2.4f, StandEye = 1.65f, CrouchEye = 0.9f;
    public const float LatchOvershoot = 0.03f, FallGravity = 9.81f, TugSeconds = 0.3f, LiftMoveSpeed = 1.5f;
    public const int MaxGates = 24;
    public readonly struct Shape { public readonly float Grab, StandUp, StandUpLift, SpeedUp, Overhead, Latch; public float PullEnd { get; } }
    public static readonly Shape Survivor;   // 0.35, 0.8, 0.45, 0.75, 0.25, 1.5
    public static readonly Shape Monster;    // 0.25, 0.55, 0.7, 0.25, 0.2, 1.1
    public static Shape For(bool monster);
    public static float LiftAt(in Shape s, float t);     // 0 while grabbing, the pull, then the latch's overshoot
    public static float EyeAt(in Shape s, float t);      // the eye over the feet during a lift
    public static float TimeAt(in Shape s, float lift);  // the time on the rising curve at which it stands at this lift
    public static float EyeSpeed(in Shape s);            // (StandEye - CrouchEye) / Grab
}
public enum GateAction : byte { None, Lift, Tug }
public struct GateMotion
{
    public float Lift, Speed; public bool Open, Falling;
    public GateAction Begin(bool monster, out float holdTime);                    // None: the monster at an open gate
    public bool Hold(GateAction action, bool monster, ref float holdTime, float dt);   // true: latched, or the latch is free
    public void LetGo(GateAction action);                                         // before the end: a lift falls, a tug is undone
    public void Tick(float rest, float dt);                                       // nobody holds it; rest: the lowest lift that bodies allow
}
```

- [ ] **Step 1: write `GateRulesChecks.Run`** (`[BPVP-GATE-RULES] PASS checks=N`). It requires:
  - `LiftAt(Survivor, 0.35f) == 0`, `LiftAt(Survivor, 1.15f)` is 0.45, `LiftAt(Survivor, 1.4f)` is 1, `LiftAt(Monster, 0.8f)` is 0.7, each within 0.0001.
  - `EyeAt` is 0.9 while grabbing and 1.65 from the end of the stand-up.
  - `TimeAt` turns `LiftAt` around at ten lifts within 0.001 s.
  - A survivor's hold of 50 Hz steps latches after 1.5 s (within one step) and a monster's after 1.1 s; then `Open` and `Lift == 1`.
  - A lift let go at 0.9 s falls to 0 in less than 1 s of `Tick(0, dt)` and never rises.
  - A falling gate that is held again goes on from where it is.
  - A tug frees the latch after 0.3 s and the gate falls; a tug let go early leaves it latched at lift 1.
  - `Begin(monster: true)` at an open gate is `None`.
  - `Tick(rest, dt)` never goes below `rest`, and falls on when `rest` is 0 again.
- [ ] **Step 2: run it.** `u.sh GateRulesChecks.Run gates-t1-red -quit -nographics`. Expected: compile error, `GateRules` does not exist.
- [ ] **Step 3: implement `GateRules.cs`** with `System.MathF`, no engine types. The curves are the walker's `Legs`, `Overhead`, `LiftAt`, `EyeAt` and `TimeAt`, moved.
- [ ] **Step 4: the walker reads the rules.** Its public gate constants keep their names and take their values from `GateRules`; `SurvivorLift`, `SurvivorEye`, `MonsterLift`, `MonsterEye` and its private `LiftAt`, `EyeAt`, `TimeAt` call `GateRules`. Its own state machine stays (locks, duck, break).
- [ ] **Step 5: run** `GateRulesChecks.Run`, then `FloorOneDraftChecks.Quick` and `FloorOneDraftChecks.Walk` (with graphics). Expected: `[BPVP-GATE-RULES] PASS`, MAP 176, SCENE 252, STONE-PUZZLE 23137, Walk PASS 376 with the same five brightness values. Add `GateRulesChecks.Run()` to the room build's list after `ChaseChecks.Run()`.

### Task 2: the round test, written first

**Files:** `Assets/BackroomsPvP/Runtime/NewFloorGatesProbe.cs` (new, partial `CctvLifecycleProbe`), `Runtime/CctvLifecycleProbe.cs` (dispatch), `Runtime/NewFloorRoundProbe.cs` (`floor-return`), `Runtime/LanSession.cs` (protocol name), `Scripts/NewFloorRoundFixtureCommands.txt`.

**Interfaces (consumes, from Tasks 3 and 4; the test is written against them and compiles with stubs):** `JourneyFloorLayout.Gates`, `FloorGateSet.Count`, `FloorGateSet.Opening(int)`, `FloorGateSet.BarsLift(int)`, `RoomTestRun.GateLift(int)`, `RoomTestRun.GateOpen(int)`, `LanPlayer.HoldTestGate(int)`, `LanPlayer.HoldingGate`.

The host is the monster. Client 1 is the victim behind the bars, client 2 lifts. The test gate is gate 0 of the set, **Security / Shower passage**. "South" and "north" are the two sides of its opening.

- [ ] **Step 1: the command list grows from 39 to 56 (58 after the review, see the end).** After `floor-walk-doorways`:

  | Command | What it proves |
  | --- | --- |
  | `gate-check-closed` | All four: the set has 20 gates; each is closed on the board, and its bars and its stops stand at lift 0. On the host nobody holds a gate. |
  | `gate-place` | Host: the monster 0.9 m south of the gate, client 1 opposite it 0.9 m north, client 2 beside client 1. Each place holds a standing body, and client 1 is within the monster's reach. |
  | `gate-hit-through` | On all four the bars' box lies between the monster's eye and client 1's. The monster attacks: a miss, and client 1 is unhurt. |
  | `gate-walk-closed` | Client 2 walks at the gate for 1 s and stays north of it. The gate does not move. |
  | `gate-lift-early` | Client 2 holds **E** for about a second and lets go. All four saw the lift between 0.1 and 0.95 and never open; client 2's eye went down more than 0.5 m and came back; every gate is closed again. |
  | `gate-lift` | Client 2 holds **E** until the gate is open. On the host it takes 1.3 to 1.8 s. **E** held on for 0.7 s more starts nothing. All four see it open at lift 1 and no bars between the monster and client 1. |
  | `gate-walk-open` | Client 2 walks through the open gate. |
  | `gate-monster-tug` | The monster holds **E** at the open gate for 0.8 s. It stays open and the monster holds nothing. |
  | `gate-hit-open` | The control for `gate-hit-through`: from the same places the same swing lands through the open gate, and client 1 is injured. |
  | `gate-rest-on-body` | Host: client 1 stands in the opening. Client 2 tugs the latch free: the gate is no longer open and stays above 0.99 for a second on all four. |
  | `gate-fall` | Host: client 1 goes back north. The gate is down within 1.2 s on all four, with the bars' box in the way again. |
  | `gate-monster-lift` | The monster holds **E** until the gate is open: 0.95 to 1.4 s on the host. It moves sideways for half a second of it: 0.4 to 1.0 m. A raw attack and a lunge sent in the middle are refused; after it let go, an attack works again. |
  | `gate-holder-moved` | Client 2 tugs the gate down and lifts it again. At lift 0.2 the host moves client 2 to its entry while it still holds **E**. The host has no holder 0.2 s later, the gate never latches, every gate is closed after 2 s, and client 2's eye is up. |
  | `gate-leave-open` | The monster lifts the gate until it is open, for `floor-return`. |

  `floor-return` also requires on the returned client: gate 0 open at lift 1, the other 19 closed.
  At the end, before `stop-host`: `floor-start`, `gate-check-closed`, `end-round`.
- [ ] **Step 2: write the probe steps.** Each waits on a time limit of its own (`Elapsed`), never on an endless loop. A hold is `HoldTestGate(0)` every frame plus `SubmitTestInput` with the yaw that looks across the opening.
- [ ] **Step 3: run it** after Task 3's stubs compile: room build, then `NewFloorRoundFixture.Run`. Expected: FAIL at `gate-check-closed` ("the new floor has its 20 gates").

### Task 3: the gates in the saved floor

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/FloorGateSet.cs`
- Modify: `Runtime/JourneyFloorLayout.cs` (`public FloorGateSet Gates;`), `Editor/FloorOneDraft.cs` (game shell), `Editor/NewFloorOneAssets.cs` (`Same` compares the gate sets), `Editor/NewFloorOneLayout.cs` (`Author`, `CheckLayout`), `Editor/NewFloorOneFit.cs` (`CheckFit`)

**Interfaces (produces):**

```csharp
public sealed class FloorGateSet : MonoBehaviour
{
    [Serializable] public struct Gate { public string Name; public Transform Bars, Stops; public Vector3 Centre, Size; }   // the opening, in this object's own space
    public Gate[] Gates;
    public int Count { get; }
    public bool IsValid { get; }                    // 1 to GateRules.MaxGates gates, each with its bars and its stops below this object and a real opening
    public Bounds Opening(int gate);                // in the world
    public float BarsLift(int gate);                // where the bars one sees stand now
    public float StopsLift(int gate);               // where the colliders stand now
    public void Show(int gate, float lift);         // moves the bars one sees
    public void Apply(int gate, float lift);        // moves the stops; they stop bodies and rays until the gate is fully up
    public float HoldDistance(int gate, Vector3 feet, Vector3 eye, Vector3 look);   // the walker's rule for one gate; -1: out of reach or not aimed at
    public int Aimed(Vector3 feet, Vector3 eye, Vector3 look);                      // the nearest gate that can be held; -1: none
    public float RestOnBody(int gate, List<CharacterController> bodies);            // over a body under the bars' line; see below
}
```

**A gate over a body, in the game:** the test floor counts every body in the half-metre opening, so a gate let go there hangs while someone stands within about 0.7 m of the bars. In the game only a body that reaches into the bars' line holds the gate up. Otherwise a monster could let a half-lifted gate hang beside itself and hit under it, against decision 131. The round test found this: `gate-lift-early` failed with the gate hanging at lift 0.35.

- [ ] **Step 1: the failing checks.** `CheckLayout` requires `floor.Gates` valid with one gate per unlocked bar of the drawing, in the drawing's order, each opening equal to the drawn rectangle 2.4 m high. `CheckFit` adds for each gate:
  - closed: no body walks through on three lanes; a view ray every 5 cm across the opening is stopped at 0.3, 1.2 and 2.1 m;
  - at lift 1: a body walks through on three lanes and the rays pass;
  - at lift 0.5: the ray at 0.3 m passes and the ray at 2.1 m is stopped;
  - each of the six locked gates still stops bodies and rays.
  Expected: `[BPVP-NEW-FLOOR-LAYOUT] FAIL` (no gate set).
- [ ] **Step 2: the game shell.** In `BuildShell` (game shell only) an unlocked bar gets its frame, its wall piece, its `Bars` (the bar mesh, a picture without colliders) and beside them its `Stops`: one body collider per bar on the body-only layer as on the test floor, and a child `Blocker` on the default layer, a box as wide and high as the opening and 0.1 m thick. The host moves the stops in its physics step and every computer glides the picture, so the bars do not step at 50 Hz on the host's screen. No lock boxes, no bent bars. The `Gates` part gets the `FloorGateSet` with the unlocked gates in the drawing's order. `Same` also compares the two sets (count, names, the paths of the bars and the stops, openings).
- [ ] **Step 3: `Author`** sets `floor.Gates` to the set of the placed floor.
- [ ] **Step 4: run** `Save`, `Author`, the room build. Expected: `[BPVP-NEW-FLOOR-SAVED] PASS`, `[BPVP-NEW-FLOOR-LAYOUT] PASS`, `[BPVP-NEW-FLOOR-FIT] PASS` with more checks than 159. Today's two paper maps and the new floor's map do not change (the bars are 2.4 m high and no wall).

### Task 4: the gates in a round

**Files:**
- Create: `Assets/BackroomsPvP/Runtime/RoomGates.cs` (partial `RoomTestRun`, with `GateBoard`), `Assets/BackroomsPvP/Runtime/LanPlayerGate.cs` (partial `LanPlayer`)
- Modify: `Runtime/RoomTestRun.cs` (create, destroy, update), `Runtime/RoomShiftingWall.cs` (`FixedUpdate` steps the gates first), `Runtime/RoomRoundLifecycle.cs` (reset), `Runtime/LanPlayer.cs` (input packet, camera), `Runtime/LanPlayerRun.cs` (a moved player lets go), `Runtime/LanPlayerChase.cs` (speed, sprint, lunge), `Runtime/LanPlayerAttack.cs` (attack), `Runtime/LanPlayerInteraction.cs` (prompt), the input-order test (the packet's new field)

**Interfaces (produces):**

```csharp
public struct GateBoard : INetworkSerializable, IEquatable<GateBoard>   // 24 lifts of one byte each and the latched gates
{
    public float Lift(int gate); public bool Open(int gate);
    public GateBoard With(int gate, float lift, bool open);
}
// RoomTestRun
public FloorGateSet GateSet { get; }            // the shown layout's gates, or null
public float GateLift(int gate); public bool GateOpen(int gate);   // from the board, on every computer
// LanPlayer
internal int GateWishOnServer(FloorGateSet set);   // the gate this player holds E at and may hold now, or -1
internal void SetGateHoldOnServer(int gate, GateAction action, float holdTime);   // what the host lets it hold; None: nothing
internal void EndGateHoldOnServer();            // a finished action: E must be released before the next one
internal int HoldingGate { get; }               // host: the gate in the hands, or -1
public void HoldTestGate(int gate);             // test builds: holds E at this gate for 0.15 s
```

- [ ] **Step 1: the host's gates.**
  - `ResetTestWorld` closes every gate and forgets every holder. So does the first physics step after a round in which a gate was used. A layout without gates has an empty board.
  - Each physics step the host asks every player for its wish (`GateWishOnServer`). A held gate whose holder no longer wishes it, or is gone, is let go (`GateMotion.LetGo`). A free gate that a player wishes begins (`Begin`); the lowest client ID wins a tie. A held gate steps (`Hold`); every other gate runs `Tick` with `RestOnBody` over the enabled bodies. The bars move, and the board is published when a byte or a latch changed.
- [ ] **Step 2: the player.**
  - The owner sends the gate it holds **E** at (0: none) in the input packet, only when nothing else that **E** uses is under the crosshair.
  - The host accepts it for a free survivor or monster in a running round whose input is fresh, who is not at the Security seat, not stopped and not lunging, and whose own position and look aim at that gate (`FloorGateSet.HoldDistance`, from the standing eye: the eye's dip is only the holder's picture).
  - After a finished action, **E** must be released before the next one.
  - While a player lifts: at most `GateRules.LiftMoveSpeed`, no sprint. While the monster holds a gate: no attack and no lunge (decision 131).
- [ ] **Step 3: what each computer shows.**
  - Every computer glides its bars toward the gate's lift. A client also moves its own stops from the board, so its own view line meets the bars where they are.
  - The holder's own camera goes down and comes up with `GateRules.EyeAt`, gliding at `EyeSpeed`, and back up after it lets go. Nothing tilts or shakes.
  - The holder sees the test floor's lines in a box under the crosshair, with the progress: "A heavy gate. Hold E to grab and pull it up." / "Grabbing the lower bar" / "Pulling the gate up" / "An open gate, latched. Hold E to tug the latch free; it falls by its weight." / "Tugging the latch free"; for the monster "A gate. Hold E to lift it with one hand." / "Lifting it with one hand" / "An open gate. The monster cannot pull it down."
- [ ] **Step 4: run** the room build and the round test. Expected: `[BPVP-NEW-FLOOR-ROUND-FIXTURE] PASS commands=56` (58 after the review).
- [ ] **Step 5: see the test catch a fault.** `gate-hit-open` is the control for the bars: the same swing from the same places lands when the gate is open. For the holder, plant a fault and remove it again: when the host skips the reach check, `gate-holder-moved` fails (the moved lifter keeps the gate).

### Task 5: green, evidence, docs

- [ ] **Step 1: the suite.** Room build; `NewFloorRound` 56 (58 after the review); `LayoutChoice` 26; journey 69; chase 28; Editor clients 22 + 4x SMOKE; Quick; Walk 376 with the same five brightness values; `CheckDarkness` PASS.
- [ ] **Step 2: a fresh review** of the whole change, then its fixes.
- [ ] **Step 3: docs.** Decision 131, the game plan, the new floor plan's rule table, evidence, Checklist, the guide's section for gates in the game, the version name where docs name the current build, `CLAUDE.md`.
- [ ] **Step 4: Bora tries** in four windows: lift a gate as a survivor and as the monster, let go early, pull one down, stand in the opening while a friend pulls it down, try to hit and to rescue through closed bars.

## Where the work stands (2026-12-22)

All five tasks are done. The step is committed and pushed (2026-12-23).

- The whole Mac suite passes on the final build: room build (67 check lines, `[BPVP-GATE-RULES]` 470, `[BPVP-NEW-FLOOR-FIT]` 345), `NewFloorRound` 59, `LayoutChoice` 26, journey 69, chase 28, Editor clients 22 + 4x SMOKE, Quick, Walk 376 with the same five brightness values, `CheckDarkness`.
- The fresh review found three faults. Each is fixed with a test that failed first:
  - A hit under a half-lifted gate counted as unseen, because the `Blocker` box also stopped the sight ray. `LanPlayerAttack.SeenFromOnServer` passes a gate's box. Test: `gate-hit-under` in the second round.
  - A gate could be taken through a wall. `FloorGateSet.Clear(gate, eye, look, distance)` needs a clear view line to the opening; the host and the player's own computer ask it. Test: the fit check, from both sides of each gate.
  - With **E** still down after a latch, a look away and back started a tug. One press of **E** is now one lift or one tug (`LanPlayerGate.ReadGateInput`). Test: `gate-lift`, where the lifter looks away and back (`HoldTestGate(-1)`).
- **Decision 132:** the monster's hand stays on a gate that it let go before the latch (`GateAction.Fall`, `RoomTestRun.gateDropper`), so it cannot attack or lunge until the gate is down, stops over a body or is taken. Test: `gate-monster-drop` in the second round.
- The command list has 59 commands: `gate-place`, `gate-hit-under` and `gate-monster-drop` came into the second round.
- `RoomTestRun.GateSet` looks the set over once for each layout that shows.
- Pending: Bora's try, and the Windows checks.

## Not in this step

- Keys, the six locked gates, breaking, duck-under, jump and crouch (step 4).
- Gate sounds. The test floor has none; who hears a gate and how far is open.
- Other players see the gate move, not the lifter's body going down.

[New floor plan](NewFloorPlan.md) · [Steps 0 and 1](NewFloorBuildPlan.md) · [Plan](Plan.md)
