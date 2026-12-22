# New Floor 1 in the game: build plan for the stone puzzle, part 1

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, survivors find the sheet, search the five walls, lay, cut and hang the sheet, pull a stone, take the exit key and open the exit door with it. A wrong stone curses the hand, and the monster sees the trail.

**Architecture:** the host owns the deal (`StonePuzzleDeal`) and the wall's rules (`StoneWallRules`) and publishes one `StoneBoard` that holds only what stands in the world. The saved floor lists the puzzle's pieces in a `StoneSet`, as it lists its gates in a `FloorGateSet`. A player sends the action that **E** is held on in the input packet, and the host checks reach, aim and the rules in every physics step, as it does for gates. Each computer draws the pieces from the board.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [StonePuzzlePlan.md](StonePuzzlePlan.md) (decisions 109 to 127), [NewFloorPlan.md](NewFloorPlan.md) "Stone puzzle step", part 1, and decision 133.

## Global constraints

- Part 1 only: carrying the sheet and the exit key, the five walls, the pipe end (silent), the sheet, the stones, the curse with the trail, the exit key and the exit door. No fire room, no colour room, no glasses, no voice through the pipes (parts 2 and 3).
- The numbers are the test floor's, unchanged, and now stand in `Rules/StoneRules.cs`: search 3 s, lay down 1 s, cut 3 s, hang up 3 s, take down 1.5 s, pull 1.5 s, exit door 1 s, reach 1.5 m, sheet reach 2.5 m, curse 20 s, stuck stones 20 s, a trail mark every metre that lasts 10 s, a cursed hand lifts gates at half speed. The test floor reads them from there.
- Decision 133: the 120 seconds start when the key opens the exit door. Everyone hears an alarm when the right stone comes out. A carried thing drops where its carrier is caught, is eliminated or leaves.
- Only free survivors use the puzzle. The monster takes nothing and searches nothing.
- The host decides everything. The seed, the stone place and the right square never leave the host before the world shows them. The map's mark goes only to the survivor who carries the paper map. Trail marks go only to the monster's computer.
- One survivor carries one thing: the sheet or the exit key. The paper map does not count. **E** takes, **G** puts down.
- The cursed hand cannot search, lay, cut, hang, take down, pull, take a thing, rescue or hold the map. It can put its thing down, use the flashlight and lift gates at half speed.
- Hidden pieces: before the pipe is out, the five walls look the same on every computer.
- The four-player test windows make no sound (`ChaseSounds.Silent`); the alarm is counted there.
- Today's Floor 1, Floor 2, the journey and their tests keep working. On those floors the code terminal still opens the exit.
- The test floor stays the same: `FloorOneDraftChecks` Quick (MAP 176, SCENE 252, STONE-PUZZLE 23151: the 23137 from before, 12 new checks of the wishes and 2 of the 64-bit deal) and Walk (PASS 376) must still pass.
- Missing or invalid authored data stops the room build (`CheckLayout`).
- Build name **NEW-FLOOR-STONES-v77** (`BackroomsPvP-LAN-NEW-FLOOR-STONES-v77`): the input packet and the scene change.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`.
- Batch runs need Unity closed. One Unity process at a time through `.superpowers/sdd/NewFloorBuildPlan/u.sh` (time limit, memory watchdog). No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **A carrier is caught or leaves with the sheet or the key.** The thing lies where the carrier was, and another survivor takes it. Test: `stone-capture-drops`.
2. **Two survivors at the sheet at once.** One pair of hands works on the sheet; the second survivor's **E** does nothing there until the first lets go. Test: `stone-two-hands`.
3. **E held across two actions.** A finished action needs **E** let go before the next one, so a finished cut does not start a hang. Test: in `stone-lay`.
4. **The monster at the puzzle.** It cannot search, take the sheet or the key, or open the exit. Test: `stone-monster-cannot`.
5. **A cursed survivor.** No puzzle action and no rescue for 20 s; the stones are stuck for everyone; only the monster's computer gets trail marks. Test: `stone-curse`.

---

### Task 1: The numbers and the wish in the rules

**Files:** create `Assets/BackroomsPvP/Rules/StoneRules.cs`; modify `Runtime/FloorDraftPuzzle.cs`, `Runtime/FloorDraftPuzzleRooms.cs`, `Runtime/FloorDraftWalker.cs` (read the numbers), `Editor/StonePuzzleChecks.cs`, `Editor/RulesAssemblyChecks.cs`.

**Produces:**

```csharp
public enum StoneAct : byte { None, Search, LayDown, Cut, HangUp, TakeDown, Pull, OpenExit }
public enum StoneThing : byte { None, Sheet, ExitKey }
public static class StoneRules
{
    public const float SearchSeconds = 3, LayDownSeconds = 1, CutSeconds = 3, HangUpSeconds = 3, TakeDownSeconds = 1.5f, PullSeconds = 1.5f, ExitSeconds = 1;
    public const float Reach = 1.5f, SheetReach = 2.5f, SquareSize = 0.22f, StripSize = 0.24f, SheetSize = 2f;
    public const float CursedLift = 0.5f, TrailMetres = 1, TrailSeconds = 10, TrailFade = 3;
    public const int TrailSize = 60, Spots = 15;
    public static float Seconds(StoneAct act);                       // 0 for None
    public static bool AtSheet(StoneAct act);                        // LayDown, Cut, HangUp, TakeDown, Pull
    public static ushort Pack(StoneAct act, int a, int b);           // 0 when anything is out of range
    public static void Unpack(ushort wish, out StoneAct act, out int a, out int b);
}
```

- [ ] Add to `StonePuzzleChecks`: every act with every allowed `a` and `b` packs and unpacks to itself; `Pack(Search, 5, 0)`, `Pack(Cut, 8, 0)` and `Pack(None, 0, 0)` are 0; `Unpack` of every `ushort` gives a wish that packs to itself or `None`; `Seconds` is 3, 1, 3, 3, 1.5, 1.5, 1.
- [ ] Run `FloorOneDraftChecks.Quick`: it fails to compile (no `StoneRules`).
- [ ] Write `StoneRules`; point the test floor's constants at it.
- [ ] Run `FloorOneDraftChecks.Quick`: MAP 176, SCENE 252, STONE-PUZZLE grows by the new checks.

### Task 2: The pieces on the saved floor

**Files:** create `Runtime/StoneSet.cs`; modify `Editor/FloorOneDraft.cs`, `Editor/FloorOneDraftPuzzle.cs`, `Editor/FloorOneDraftPuzzleRooms.cs` (the game shell gets the stone places, the sheet and the trail marks), `Editor/NewFloorOneAssets.cs` (save the symbol meshes and colours; compare stone sets), `Editor/NewFloorOneLayout.cs` (`floor.Stones`, `CheckLayout`), `Editor/NewFloorOneFit.cs` (`CheckStones`), `Runtime/JourneyFloorLayout.cs` (`public StoneSet Stones;`).

**Produces:**

```csharp
public sealed class StoneSet : MonoBehaviour
{
    public Transform[] Places;      // five walls: x to the right, y up, z into the wall; children Pipe, Stones, Rubble, Stone, Hole, Exit key
    public Transform Sheet;         // children Roll, Flat, Scraps
    public Transform Trail;         // StoneRules.TrailSize marks
    public Vector3[] Spots;         // StoneRules.Spots places for the sheet, in this object's coordinates
    public Mesh[] Symbols;          // eight
    public Material Red, Blue;
    public Rect[] DarkRooms;        // x and z in this object's coordinates
    public bool IsValid { get; }
    public Vector3 Spot(int spot);
    public bool Dark(Vector3 world);
    public static Vector3 SquareMiddle(int column, int row);
    // What the survivor's E would do here, and the line that says it. exit: the exit door's leaf, or null.
    public StoneAim Aim(in StoneBoard board, StoneThing carrying, Ray view, Vector3 feet, Transform exit);
    // The host's look at a wish: reach, aim and a free line, with half a square of slack. The rules are the caller's.
    public bool Reaches(in StoneBoard board, StoneAct act, int a, int b, Ray view, Vector3 feet, Transform exit);
    public bool Sees(in StoneBoard board, StoneThing thing, Ray view, Vector3 feet, float slack);
}
public struct StoneAim { public StoneAct Act; public int A, B; public StoneThing Thing; public string Line; }
```

- [ ] Add `CheckStones` to `NewFloorOneFit` (run in the room build's `[BPVP-NEW-FLOOR-FIT]`): the set is valid; the five places stand at the drawn walls; from 1 m in front of each wall a look at the wall aims a search of that wall, and from 1 m behind the wall it aims nothing; each of the 15 spots has free floor and standing room 0.6 m away; every hidden piece is inactive; nothing of the set has a collider.
- [ ] Run the room build: FIT fails (no stone set on the floor).
- [ ] Build the pieces, run `NewFloorOneAssets.Save`, then `Author`.
- [ ] Run the room build: `[BPVP-NEW-FLOOR-SAVED]`, `[BPVP-NEW-FLOOR-LAYOUT]` and `[BPVP-NEW-FLOOR-FIT]` pass with more checks.

### Task 3: The host's puzzle and what every computer knows

**Files:** create `Runtime/RoomStonePuzzle.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/StoneView.cs`; modify `Runtime/LanPlayer.cs` (`ushort stone` in `SubmitInputRpc`, aim and prompt calls), `LanPlayerInputOrderTest.cs`, `LanPlayerGate.cs` (yield to the puzzle; `Slow` in `GateHoldState`), `RoomGates.cs` (half speed), `LanPlayerRescue.cs`, `LanPlayerFieldMap.cs` (no map with a cursed hand; the mark), `LanPlayerRun.cs`, `RoomTestRun.cs`, `RoomShiftingWall.cs` (step), `RoomRoundLifecycle.cs` (reset), `RoomFloorMap.cs` (drop), `RoomFloorProgression.cs` (`FloorExitReady`), `RoomPvpLobby.cs` (HUD), `RoomHostJump.cs` (**9** and **P**), `ChaseSounds.cs` (alarm), `LanSession.cs` (protocol).

**Produces:**

```csharp
public struct StoneBoard : INetworkSerializable, IEquatable<StoneBoard>
{
    public bool Active, RedIsColumns, CutThisTime, Solved, ExitOpen;
    public int Pipe;                       // the place whose pipe is out, or -1
    public SheetState Sheet; public ulong Holes;
    public int Column, Row;                // the pulled stone, when Solved
    public double StuckUntil;              // server time
    public ulong SheetCarrier, KeyCarrier; public Vector3 SheetAt, KeyAt; public bool KeyInWall, KeyOut;
    public StoneAct Act; public int A, B; public ulong Doer; public double Began;   // the hands at the sheet
    public int ColumnSymbol(int column); public int RowSymbol(int row); public bool IsCut(int column, int row);
}
// RoomTestRun
public StoneSet StoneSetShown { get; }            // of the shown floor, or null
public StoneBoard Stones { get; }
public StoneThing Carried(ulong client);
public bool FloorExitReady { get; }               // the stones decide on a floor that has them
public int StoneAlarms { get; }                   // how often this computer heard the alarm
private void ResetStonesOnServer(); private void StepStonesOnServer(float dt);
internal bool TakeStoneThingOnServer(LanPlayer player, StoneThing thing, Ray view);
internal bool PutStoneThingDownOnServer(LanPlayer player);
// LanPlayer
internal bool CursedOnServer { get; } internal void CurseOnServer(double until);
internal ushort StoneWishOnServer();              // the packed wish, or 0
internal void SetStoneHoldOnServer(StoneAct act, int a, int b, float held); internal void EndStoneHoldOnServer();
internal void SetStoneMarkOnServer(int place);
[Rpc(SendTo.Server)] TakeStoneRpc(byte thing, float yaw, float pitch, uint stamp, uint epoch)
[Rpc(SendTo.Server)] PutStoneDownRpc(uint stamp, uint epoch)
[Rpc(SendTo.Owner)]  TrailMarkRpc(Vector3 at)
```

The game's own lines follow the test floor's. New lines: "An alarm sounds. A stone is out of a wall." (6 s, everyone), "Somebody else has their hands on the sheet.", "Carrying the rolled sheet. G puts it down.", "Your hand is cursed: N s".

- [ ] Build; the round test of task 4 drives this code.

### Task 4: The four-player test

**Files:** create `Runtime/NewFloorStonesProbe.cs`; modify `Runtime/CctvLifecycleProbe.cs` (dispatch), `Scripts/NewFloorRoundFixtureCommands.txt`.

The probe sets one seed on every computer (`RoomTestRun.TestStoneSeed`), so each window knows the deal that the host uses. The host is the monster. Client 1 searches, client 3 carries the sheet and is caught, and client 2 works at the sheet, pulls the stones and opens the exit. A third round on the new floor runs:

`floor-start stone-check-start stone-monster-cannot stone-search-wrong stone-search-early stone-search stone-take-sheet stone-put-down stone-capture-drops stone-take-again stone-lay stone-two-hands stone-hang stone-curse stone-take-down stone-cut-right stone-hang stone-pull-right stone-take-key stone-open-exit stone-escape`

As built: `stone-two-hands` also cuts the wrong square, `stone-hang` runs twice, and `stone-escape` checks the survivors' win.

- [ ] Each step asserts on every computer what the board says and what the pieces show, as the gate steps do. `stone-check-start`: no piece shows at any wall, the roll lies at the dealt spot, the exit is shut. `stone-curse`: the pull is `Wrong`, the puller's own computer shows the curse, the puller cannot work at the sheet or rescue and lifts a gate at half speed, the other survivor's pull is refused while the stones are stuck, the monster's computer counts at least two marks after the puller walks and the other computers count none. `stone-pull-right`: every computer counts one alarm; the key shows in the hole. `stone-open-exit`: the exit is open and the countdown runs on every computer. `stone-escape`: the round ends with the survivors' win.
- [ ] Fail first: with the host's reach check off (`BPVP_STONE_FAULT=reach`), `stone-search-early` fails; with the curse off (`BPVP_STONE_FAULT=curse`), `stone-curse` fails. Remove the switch afterwards. (Both were seen to fail on 2026-12-23, and the switch is removed.)
- [ ] Run the room build and `NewFloorRoundFixture.Run`: `PASS` with the new command count.

### Task 5: The whole suite and the notes

- [ ] Run on the Mac, one at a time: `LayoutChoiceFixture.Run`, `JourneyProgressionFixture.Run`, `ChaseFixture.Run`, `LocalPvpClientChecks.RunSmoke`, `FloorOneDraftChecks.Quick`, `FloorOneDraftChecks.Walk` (with graphics), `NewFloorOneAssets.CheckDarkness`.
- [ ] Update `CLAUDE.md`, `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/NewFloorPlan.md`, `Docs/GamePlan.md`, `Docs/FloorOneTestGuide.md` (how Bora tries part 1: the host's **P** shows the answer), `Docs/Verification/NewFloorEvidence.txt`.
- [ ] Pending, never marked passed without Bora: Bora's try of part 1 in four windows; the Windows checks for v77.

## Not in this part

- The fire room, the colour room and the glasses (part 2), voice through the pipes and knocking (part 3).
- A thing in a carrier's hands that the others can see, sounds for cutting and pulling, and better animations (decision 127).
- What cameras and spectators see of the puzzle (open).

[New floor plan](NewFloorPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [Verification](Verification/NewFloorEvidence.txt)
