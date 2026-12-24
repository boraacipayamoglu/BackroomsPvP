# New Floor 1 in the game: build plan for the stone puzzle, part 2

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, survivors put the eight symbol papers into the fire by hand, find the glasses, read the colours through them, and so know which square to cut. Everyone sees what a survivor carries.

**Architecture:** part 1's way stays. The host owns the deal and the rules (`FireRules`, `HandHeat`), checks every act in its physics step and publishes one `StoneBoard` with only what stands in the world. The board gets the eight papers, the glasses and the order of the white symbols. A symbol's colour never goes on the board: the host tells it only to the computer of the glasses' wearer and of a spectator. Each computer draws the rooms and every carried thing from the board (`StoneRoomsView`).

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [StonePuzzlePlan.md](StonePuzzlePlan.md) (decisions 109 to 127), [NewFloorPlan.md](NewFloorPlan.md) "Stone puzzle step", part 2, and decisions 133 and 134.

## Global constraints

- Part 2 only: the papers, the fire, the hot hand, the glasses, the coloured symbols and the carried things that everyone sees. The three pipe ends in these rooms show and stay silent. No voice through the pipes, no knocking and no radio rule for the colour room (part 3).
- The numbers are the test floor's, unchanged: put a paper in 0.7 s, burn 1.5 s, a hand is hot for 4 s after two papers within 4 s, reach 1.5 m. `StoneRules`, `FireRules` and `HandHeat` hold them. The places of the fire's papers stand in `StoneSet`, and the test floor reads them from there.
- One survivor carries one thing: the sheet, the exit key, the glasses or one paper. **E** takes; with full hands the two things change places; **G** puts down. Carrying the glasses means wearing them.
- Where a changed thing goes: to the place of the taken thing. For a paper from the wall, a carried paper hangs in its own place again and another thing lies beside the hearth. For the key in its hole, the other thing lies beside the stone.
- Decision 133: a carried thing drops where its carrier is caught, is eliminated or leaves.
- Decision 134: the wearer of the glasses sees the colours, and a spectator who watches the wearer. Nobody else does, the monster and the Security screen included. Everyone sees what a survivor carries.
- Until its 1.5 seconds are over nothing on any other computer tells whether a paper burns.
- A hot hand only cannot put papers in. A cursed hand puts nothing in and takes nothing. The monster takes nothing.
- Each survivor has their own hand, several papers burn at once, and several survivors work at the fire at once.
- The test floor stays the same: `FloorOneDraftChecks` Quick (MAP 176, SCENE 252) and Walk (376) must still pass.
- Today's Floor 1, Floor 2, the journey and their tests keep working.
- Missing or invalid authored data stops the room build (`CheckLayout`).
- Build name **NEW-FLOOR-CLUES-v78** (`BackroomsPvP-LAN-NEW-FLOOR-CLUES-v78`): the board, the take request and the scene change.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`. The four-player test windows make no sound.
- Batch runs need Unity closed. One Unity process at a time through `.superpowers/sdd/NewFloorBuildPlan/u.sh` (time limit, memory watchdog). No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **A carrier is caught or leaves.** A paper lies where its carrier was caught; the glasses lie where their wearer left the game. Tests: `clue-capture-drops`, `clue-left-behind`.
2. **Somebody without the glasses.** Other survivors, the monster and the Security screen never see a colour, and their computers never get one. Tests: `clue-colours`, `clue-seat`.
3. **A friend comes back as a spectator.** The burned papers are gone, the surviving ones glow, and the wearer's colours show only while the wearer is watched. Test: `clue-watch`.
4. **Two survivors at the fire.** Both papers burn at once, one hot hand does not stop the other hand, and two presses on one paper give it to one survivor. Test: `clue-two-hands`.
5. **A new round.** Papers, glasses, colours and hot hands start anew. Tests: `stone-check-start` and `clue-burn-again` in the last round, after a round that ended with a burned paper and the glasses on a face.

---

### Task 1: The rules and the places at the fire

**Files:** modify `Rules/StoneRules.cs`, `Editor/StonePuzzleChecks.cs`, `Runtime/FloorDraftPuzzle.cs`, `Runtime/FloorDraftPuzzleRooms.cs`, `Editor/FloorOneDraftPuzzleRooms.cs`; create `Runtime/StoneSetRooms.cs` (its fire places).

**Produces:**

```csharp
public enum StoneAct : byte { None, Search, LayDown, Cut, HangUp, TakeDown, Pull, OpenExit, PutPaper }   // PutPaper: the carried paper, no numbers
public enum StoneThing : byte { None, Sheet, ExitKey, Glasses, Paper }
public const float PaperSeconds = 0.7f;                                   // StoneRules
// StoneSet: the places at the fire, in the fire's own directions
public const float FireX, FireY, FireZ, FireHalf, PaperSize, PaperStep, PaperLift, FireLight;
public static Vector3 PaperHome(int symbol); public static Vector3 InFire(int symbol); public static Quaternion FireTurn(int symbol);
```

- [ ] `StonePuzzleChecks.Wishes`: `Seconds(PutPaper)` is 0.7, `AtSheet(PutPaper)` is false, 138 wishes exist, `Pack(PutPaper, 1, 0)` and `Pack((StoneAct)9, 0, 0)` are 0.
- [ ] Run `FloorOneDraftChecks.Quick`: it fails to compile (no `PutPaper`).
- [ ] Write the rules; point the test floor and its builder at the shared numbers.
- [ ] Run `FloorOneDraftChecks.Quick`: MAP 176, SCENE 252, STONE-PUZZLE grows by the new checks.

### Task 2: The rooms on the saved floor

**Files:** modify `Runtime/StoneSet.cs`, `Runtime/StoneSetRooms.cs`, `Editor/FloorOneDraftPuzzle.cs` (`BuildGamePuzzle`), `Editor/NewFloorOneAssets.cs` (save the new meshes and looks; compare them), `Editor/NewFloorOneFit.cs`; create `Editor/NewFloorOneClues.cs` (`CheckClues`).

**Produces:** `StoneSet` gets `Transform Fire, Colours, Glasses, Hand; Mesh[] WallSymbols; Material WallWhite, WallRed, WallBlue, PaperWaiting, PaperBurning, PaperGlowing; string[] SpotNames` (the room of each item place), and

```csharp
public float Sees(in StoneBoard board, StoneThing thing, Ray view, Vector3 feet, float slack, int paper = 0);
public StoneAim Aim(in StoneBoard board, StoneThing carrying, StoneAct holding, Ray view, Vector3 feet, Transform exit, double now, double hot = 0);
public Vector3 ChangePlace(in StoneBoard board, StoneThing taken, int paper);     // where a carried thing goes when the hands were full
public struct StoneAim { … public int Paper; }                                    // the paper that a press of E takes
```

- [ ] `CheckClues`: the fire and the symbols stand at their stations' blocks; from one metre in front every paper is aimed at and taken, and the flames take a carried paper; from the corner beside the fire, 1.8 m away, and from behind the block nothing; whatever a survivor's own computer offers, the host takes (a sweep of stands and looks with every kind of thing in the hand); the glasses can be taken at each of the 15 places; a thing changed at the fire and at each stone wall lies on free floor in reach; no piece has a collider, and the glasses and the hand do not show before a round.
- [ ] Run the room build: FIT fails (the set has no fire).
- [ ] Build the pieces, run `NewFloorOneAssets.Save`, then `Author`, then the room build: `[BPVP-NEW-FLOOR-SAVED]`, `[BPVP-NEW-FLOOR-LAYOUT]` and `[BPVP-NEW-FLOOR-FIT]` pass with more checks.

### Task 3: The host's papers, glasses and colours

**Files:** create `Runtime/StonePapers.cs`, `Runtime/RoomStoneClues.cs`, `Runtime/LanPlayerClues.cs`; modify `Runtime/RoomStonePuzzle.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/LanSession.cs` (protocol).

**Produces:**

```csharp
public enum PaperPlace : byte { Wall, Hand, Floor, Fire, Burned, Survived }
public struct StonePaper { public PaperPlace Place; public ulong Carrier; public Vector3 At; public float Turn; public double Since; }   // only what its place needs is sent
public struct StonePapers { public StonePaper this[int paper] { get; set; } }      // eight
// StoneBoard
public StonePapers Papers; public ulong GlassesCarrier; public Vector3 GlassesAt; public uint Wall;
public int WallSymbol(int slot); public int CarriedPaper(ulong client);
// LanPlayer: only the owner's computer reads these
internal double HotLeft { get; }                  // seconds
internal StoneEyes StoneEyesShown();              // whose eyes this computer's picture shows, and the colours it was told: two bits a symbol (SymbolColour), or 0
[Rpc(SendTo.Server)] TakeStoneRpc(byte thing, byte paper, float yaw, float pitch, uint stamp, uint epoch)
```

New lines: "Your hand is hot. It cools down in N s.", "Hold E to put the paper into the fire", "Take a paper first.", "The fire does not burn this paper.", "Press E to take this paper", "Press E to change X for Y", "Wearing the glasses. G puts them down.", "Carrying the paper. G puts it down."

- [ ] Build; the round test of task 5 drives this code.

### Task 4: What each computer shows

**Files:** create `Runtime/StoneRoomsView.cs`; modify `Runtime/StoneView.cs` (it gives the rolled sheet and the exit key to `StoneRoomsView`, which shows them where they lie and where they are carried), `Editor/NewFloorOneClues.cs` (`ClueViews`), `Runtime/RoomStoneClues.cs`, `Runtime/LanPlayer.cs` (after the camera has its place), `Runtime/LanPlayerInteraction.cs` (the glasses' tint), `Runtime/RoomHostJump.cs` (**9**).

- The papers hang at the fire, fly in, burn, crumble or come back glowing. The flames and the light flicker.
- The symbols are white. They show their colours, and the picture gets the glasses' violet tint, only while this computer shows the eyes of the wearer: its own, or those of the player it watches.
- A carried thing shows at its carrier's body on every computer. For the player whose eyes a computer shows it is in the hand before the eyes, and the glasses do not show. The Security screen shows every carrier from outside.
- The survivor's own hand goes into the flames while **E** is held, and it is red and shakes while it is hot. The hand is away while the paper map is up.
- The host's **9** goes to the puzzle's next place with each press, in the order of the work: the fire, the glasses, the symbols, the sheet, the stone wall. A thing that does not lie anywhere is left out. **P** also names the rooms of the glasses and the sheet, because a survivor's test window has no jump keys.
- [ ] `NewFloorOneAssets.ClueViews` (with graphics) saves pictures to `TestResults/NewFloorClues/`: the fire room, the white and the coloured symbols, a body with each thing, and each thing in the hand. A person looks at them and the places and sizes are set after them.

### Task 5: The four-player test

**Files:** create `Runtime/NewFloorCluesProbe.cs`; modify `Runtime/CctvLifecycleProbe.cs` (dispatch), `Runtime/NewFloorRoundProbe.cs` (the **9** jump), `Runtime/NewFloorStonesProbe.cs` (`stone-check-start`), `Scripts/NewFloorRoundFixtureCommands.txt`.

The first round gets the new steps, between the steps that are there. Client 1 and client 2 work at the fire. Client 2 sits at the Security seat with the glasses on. Client 1 is caught with a paper, is rescued and is later eliminated. Client 3 brings the last two papers, takes the glasses over, leaves with them on and comes back as a spectator.

| Step | What it asserts, on every computer |
| --- | --- |
| `clue-check-start` | eight papers on the wall, the glasses at their dealt place, eight white symbols in the dealt order, no hot hand, no colour told |
| `clue-monster-cannot` | the monster takes no paper and puts none in |
| `clue-take` | one paper in the hand and seen there; a press from across the map takes nothing; two presses on one paper give it to one survivor |
| `clue-change` | with a paper in the hand, **E** on another paper hangs the first one back |
| `clue-burn` | 0.7 s to put it in; for 1.5 s no computer knows; then it has burned |
| `clue-two-hands` | the second paper within 4 s makes the hand hot; it puts nothing in for 4 s and can still take; the other survivor's paper burns meanwhile |
| `clue-fire` | six papers are done, and each burned or survived as dealt; two are left |
| `clue-glasses` | with a paper in the hand, **E** on the glasses puts the paper there and the glasses on the face |
| `clue-colours` | the wearer's computer shows three red, three blue and two white as dealt; all others show white and were told nothing |
| `clue-seat` | at the Security seat the wearer's screen shows white |
| `clue-carry` | another survivor takes the paper that lies where the glasses were |
| `clue-capture-drops` | the paper lies where its carrier was caught |
| `clue-last` | the last two papers go in; the burned papers, the colours and the strips alone give the dealt square |
| `clue-hand-over` | the wearer puts the glasses down and another survivor takes them: now that one sees the colours, and the first one none |
| `clue-watch-out` | an eliminated friend sees the colours while they watch the wearer, and white while they watch the monster or another survivor |
| `clue-left-behind` | the glasses lie where their wearer left the game, and nobody is told a colour until somebody takes them |
| `clue-watch` | the returned friend sees the fire as it is, the colours while watching the wearer, and white when the glasses lie on the floor |
| `clue-map-and-paper` | another round, added after the review: a survivor takes the paper map and then a paper |
| `clue-both-lie` | that survivor is caught: the map and the paper lie side by side, and a friend takes the one and then the other |
| `clue-end-wearing` | the round ends with a burned paper and with the glasses on client 3 |
| `clue-burn-again` | the next round, after `stone-check-start`: that paper hangs at the fire again and burns again |

In every step a paper's size never jumps from one frame to the next, also when it leaves a hand (added after the review).

- [ ] Fail first: with the colours told to everyone (`BPVP_CLUE_FAULT=colours`), `clue-glasses` fails; with the fate on the board at once (`BPVP_CLUE_FAULT=fate`), `clue-burn` fails; with nothing dropped (`BPVP_CLUE_FAULT=drop`), `clue-capture-drops` fails. Remove the switch afterwards. (All three were seen to fail on 2026-12-24. A script put each fault into the host's code and took it out again, so the code never had a switch.)
- [ ] Run the room build and `NewFloorRoundFixture.Run`: `PASS` with the new command count.

### Task 6: The whole suite, a review, a try by hand and the notes

- [ ] Run on the Mac, one at a time: `LayoutChoiceFixture.Run`, `JourneyProgressionFixture.Run`, `ChaseFixture.Run`, `LocalPvpClientChecks.RunSmoke`, `FloorOneDraftChecks.Quick`, `FloorOneDraftChecks.Walk` (with graphics), `NewFloorOneAssets.CheckDarkness`.
- [ ] A fresh reviewer reads the change against this plan.
- [ ] Play it by hand in four windows of the built app (`.claude/skills/verify/SKILL.md`), and look at every client window.
- [ ] Update `CLAUDE.md`, `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/NewFloorPlan.md`, `Docs/GamePlan.md`, `Docs/FloorOneTestGuide.md` (how Bora tries part 2), the guides that name the build, `Docs/Verification/NewFloorEvidence.txt`.
- [ ] Pending, never marked passed without Bora: Bora's try of part 2 in four windows; the Windows checks for v78.

## Where the work stands (2026-12-24)

All six tasks are done on the Mac.

- The whole Mac suite passes on the final build (round test 108 commands, fit check 678, stone rules 23196). The clue steps also pass three times in a row with simulated delay and packet loss. Six planted faults were seen to fail.
- The fresh review found no serious fault. Three of its smaller findings are fixed, because Bora would meet them in an ordinary try:
  - The paper map covered a paper or the exit key that fell with it. The map now lies half a metre beside it (`RoomFloorMap.MapBeside`). Test: `clue-both-lie`.
  - A thing jumped to double size when it left the own hand. It now grows on its way. Test: the size check in every step.
  - The round's panel was too low for its lines, so **End test / return to lobby** fell out of it. The panel is now as tall as its lines (`RoomTestRun.RolePanel`), and the answer takes the place of the key list while **P** shows it. Checked by eye; the hidden test windows draw no panels.
- The review also asked for a round that starts after one with the glasses on and a burned paper. The test has it now, and two planted faults were seen to fail: a fire that a new round does not reset, and glasses that stay on.
- Left as it is:
  - Two things that are changed at the hearth for papers on the wall lie at the same point.
  - In a 600-high window the panel is about 36 pixels too tall when the host carries the map and a thing and the answer shows. **P** hides the answer.
- Pending: Bora's try, and the Windows checks.

## Not in this part

- Voice through the pipes, knocking, and whether the radio works in the colour room (part 3).
- The paper map in its carrier's hand for others, sounds of the fire, and better animations (decision 127).
- What Station 2 is for.

[New floor plan](NewFloorPlan.md) · [Part 1](NewFloorStonesBuildPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [Verification](Verification/NewFloorEvidence.txt)
