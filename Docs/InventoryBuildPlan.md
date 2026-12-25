# The survivor's bar and the thing in the hand: build plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a survivor sees at the bottom of the screen what they carry, chooses a thing with the mouse wheel, and sees that thing in their hand.

**Architecture:** the survivor's own computer chooses the thing in the hand. Every input packet names it with one new byte. The host checks that the survivor carries it, lets the change take its time, uses only this thing, and publishes it with one byte for everybody. The rules of the wheel, the choice and the change are engine-free types in `Rules/HandRules.cs`. The bar (`ItemBar.cs`) only draws what the boards say.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Input System 1.20.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [Decision 138](Decisions.md) (Bora's request and answers of 2026-12-25), which changes decision 137, and decisions 119, 125, 127, 133, 134 and 136.

The work has three parts. Each part ends with a build that can be played: **NEW-FLOOR-BAR-v88**, **NEW-FLOOR-HAND-v89**, **NEW-FLOOR-LOOPS-v90**. Three readers looked for holes in the first version of this plan. What they found is in the rules and tests below; the hands at work moved from a fourth part into the second, because a key and a wedge need the free hand there already.

## Global constraints

Bora's rules (decision 138):

- The survivor has a bar on the main screen that stays there.
- The mouse wheel chooses the thing in the hand, and the survivor sees that thing in the hand.
- A survivor carries up to **two** finds: energy drink, bandage, wedge, stun gun. The same find twice is allowed.
- The puzzle's things have **a place of their own**: rolled sheet, exit key, glasses or one paper. It is still one puzzle thing at a time (decision 119).

Claude's rulings, for Bora to change:

The bar:

- It stands at the bottom in the middle during the whole round, also when it is empty and in Holding: two places side by side, a wider gap, then the puzzle's place. Each place shows a picture of the real thing, and a paper shows its own symbol. The chosen place has a bright frame. An empty place is a faint outline.
- Beside it, small: a gate key with the number of keys, and a map with **M**. They show only when the survivor has them. They need no place: the keys hang on a ring at the belt and **E** uses them by itself, and the map stays on **M**.
- After a change one line stands above the bar for 2.5 seconds: what it is, what the left mouse button does with it, and that **G** lays it down. With more than one thing it ends with "Wheel or Q: next thing". The row of key help names the wheel and **Q** too.
- The bar replaces the lines "Belt", "Carrying", "Gate keys at your belt" and "Hold M to read your map" in the left panel.
- A place is 1/15 of the window's height, at least 48 pixels. The bar stands 10 pixels above the bottom edge and never left of x = 355, where the boxes at the bottom left end.
- It hides while the paper map is up and at the camera seat. The monster has none. Floors without finds and without a stone puzzle have none, and there the old lines stay.
- A spectator sees the bar and the hand of the survivor whom they watch and can change nothing.
- In a small window the voice panel would cover the hand. There, and only while the mouse is captured, it shrinks to a few lines: push-to-talk and the microphone's level. **Esc** shows all of it, and it then ends above the bar. For a spectator, whose mouse is always free, it shrinks to their two lines. In a large window nothing changes.

The wheel and the hand:

- One turn of the wheel brings the next thing that the survivor carries: down to the right, up to the left. Empty places are passed over, and after the last thing comes the first.
- One turn is one change, also for a long swipe on a trackpad. **Q** does the same as one turn down, for a MacBook without a mouse.
- A change takes 0.3 seconds: the hand goes down to the belt with the one thing and comes up with the other. From an empty hand it takes 0.15. Walking, sprinting, crouching and jumping go on.
- The wheel always moves the frame, also while the hands use a find or work at something. The use goes on with its own find, and the newly chosen thing comes up when the hands are free. With the map up, at the camera seat and with a free mouse the wheel does nothing.
- The left mouse button uses only the find in the hand. With another thing or nothing in the hand it uses nothing, and a line says what the wheel would bring.
- A press belongs to the thing that is chosen when the button goes down. It waits until that thing is up in the hand, and everything about the press is judged in that moment: the hurt friend, the gate, the full bar. The wheel ends a waiting press. So a click that was meant for one thing never uses another one.
- For the stun gun a short click counts too while the hand is on its way: the gun comes up, is raised and fires. For the other finds a click that ends too early shows "Keep holding the left mouse button".
- What **E** takes comes into the hand, and what was there goes to its place at the belt. During a use it goes to its place, and the hand gets it afterwards. Gate keys, the map and the glasses do not change the hand.
- **G** lays down what is in the hand. The hand is empty then. This replaces "the puzzle's thing first, then the find". While the hands use a find or work, and with the map up, **G** does nothing.
- After a drink, a bandage, a wedge or the shot the hand is empty. Nothing comes up by itself.
- With both loops full, **E** on a third find changes it with the find in the hand, or with the one that was in the hand last. The line names it before the press. A find for one of the same kind changes nothing, and the line says so. Two wedges with a different number of punches are not the same.
- A second puzzle thing changes places with the first one, whatever the hand holds.
- The glasses are on the face as long as they are carried. The wheel can choose their place too: then the hand is empty, and **G** takes them off.
- The stun gun points at the floor in the hand. The button raises it in 0.25 seconds, as before.
- A wedge that is pulled out goes into a free loop and into the hand. With both loops full or a cursed hand it lies at the feet.
- Everyone sees the thing in the hand, the monster too: held out to the right of the body, so that it also shows from behind. Other finds hang at the right hip, the sheet hangs on the back, a key or a paper at the side of the belt, and the glasses are on the face.
- A thing in the hand makes nobody slower or louder.

Hands that work:

- While the hands lift or hold a gate, turn a key, pull a wedge out, search, cut, hang, take down, pull a stone, free a friend, change the fuse or hold the map, the thing hangs at the belt. It comes up again when they are free. A tug, a knock and the switch are done with the left hand, so the thing stays. There is never a second own right hand in the picture.
- A press of the left mouse button puts the map down first, also with **M** still held. The thing comes up, the use goes on, and the map comes back afterwards. Hands that work put the map down as well.
- With **E** held on some work the left mouse button does nothing. A press that begins after **E** was let go waits until the thing is up.
- At the fire, the found pipe and the exit door **E** fetches the paper, the sheet or the key by itself, as it fetches a gate key today. The seconds of these acts stay the same. Afterwards the hand takes back what it held.
- While a friend winds a bandage around the arm, the patient's own hand goes out of the picture and comes back afterwards. This changes only the picture: the patient's left mouse button works as before.
- A cursed hand is empty and uses nothing for its 20 seconds. The wheel moves the frame, and **G** lays the chosen thing down for a friend. The own bar is dark violet and counts the seconds. A spectator sees the empty hand but no seconds: nobody else's computer knows of the curse.
- A hot hand is red with whatever it holds. The bare red hand shows only when it is empty.
- A hit stops a use, and nothing falls. A survivor who is caught, eliminated or leaves drops everything on the spot, each thing beside the others.
- The thing in the own hand can be seen in a dark room, and it throws no shadow. Only its own survivor sees that light.

As in the steps before:

- Missing or invalid authored data stops the room build and the round.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`. The four-player test windows make no sound.
- Batch runs need Unity closed. No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **The wrong thing is used.** A drink hangs beside the stun gun and the shot uses up the drink; a click for the wedge fires the gun; **G** lays down the other thing. Tests: `loops-shot`, `hand-press`, `hand-put`.
2. **One swipe runs through all things, or a slow notch does nothing.** Tests: `HandChecks` (wheel notches, a trackpad swipe with its long tail, 20 and 240 frames a second).
3. **A changed client.** It names a thing of another player, one on the floor, a number that does not exist, or another thing in every packet. It uses nothing and nobody's picture breaks. Test: `hand-raw`.
4. **Two right hands, or none.** A lock, a wedge, the fire, the map, a friend's bandage, a hot hand. In every one of them the picture shows one own right hand at most, and afterwards the thing is back. Test: `RequireHand` in every step of the finds' and the hand's list.
5. **A press that is lost in a chase.** Wheel and click in one movement, a click right after **E**, a click with the map up, the wheel in the moment in which the button goes up. Tests: `HandChecks` (every order of the two), `hand-press`, `busy-map`, `busy-gate`.
6. **A bad network.** Packets come late or not at all, and the hand that others see ends at the last choice. Tests: every step again with simulated delay and loss.

---

## Part 1: the bar (NEW-FLOOR-BAR-v88)

Today's rules stay: one find, one puzzle thing. The bar shows one place for a find and the puzzle's place. `HandRules.Loops` is the number of places for finds; part 3 makes it 2.

### Task 1: Where everything stands on the screen

**Files:** create `Rules/HandRules.cs`, `Runtime/ItemBar.cs`, `Editor/HandChecks.cs`; modify `Editor/RulesAssemblyChecks.cs`, `Editor/RoomPrototypeBuilder.cs`, `Runtime/LanVoiceInput.cs`.

```csharp
public static class HandRules
{
    public const byte Empty = 0, Puzzle = 13;       // 1 to 12: the find of that number, plus one
    public const int Loops = 1;                     // places for finds
}
public static class ItemBar
{
    // The places from left to right (the last one is the puzzle's), the two small signs, and the line above them.
    public struct Places { public Rect[] Items; public Rect Keys, Map, Line; public Rect All; }
    public static Places Lay(int width, int height, int loops);
    // Where a thing in the hand shows in a window of this size.
    public static Rect HandArea(int width, int height);
}
// LanVoice
public static Rect PanelFor(int width, int height, bool bar, bool captured);
```

- [x] `HandChecks` for windows of 960x600, 700x900, 1280x720, 1920x1080 and 2560x1440 with one and two loops: nothing of the bar is outside the window, left of 355 or over the life box, the FPS box, the row of **E** and the rows below it; the places do not overlap; a captured voice panel covers neither the bar nor `HandArea`; the open panel does not cover the bar; in 1920x1080 and 2560x1440 the panel is the one of today. Run it, see it fail, write the code, see it pass.

### Task 2: Pictures of the things

**Files:** create `Runtime/ItemPictures.cs`; modify `Editor/NewFloorOneFinds.cs` (a picture check with graphics).

```csharp
public sealed class ItemPictures : IDisposable
{
    public ItemPictures(FindSet finds, StoneSet stones, FloorGateSet gates);   // draws each model once, far below the floors, as FlashlightShaderWarmup does
    public Texture2D Of(FindKind kind); public Texture2D Of(StoneThing thing, int paper); public Texture2D GateKey { get; }
    public int Count { get; }          // 0 without a graphics card: the places show names then
}
```

- [x] With graphics, every picture shows its model: enough pixels differ from the background, none touches the edge, and the eight papers differ from each other. `NewFloorOneAssets.BarViews` saves the pictures and the bar in the five windows to `TestResults/NewFloorBar/`. Look at them.

### Task 3: The bar in a round

**Files:** create `Runtime/LanPlayerHand.cs`; modify `Runtime/LanPlayerInteraction.cs` (draw it), `Runtime/LanPlayerStone.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/RoomPvpLobby.cs` (the old lines), `Runtime/RoomFinds.cs` (the pictures live as long as the floor's pieces), `Editor/FindChecks.cs`, `Runtime/LanSession.cs`; create `Runtime/NewFloorHandProbe.cs`, `Scripts/NewFloorHandFixtureCommands.txt`; modify `Editor/CommandListFixture.cs`, `Runtime/CctvLifecycleProbe.cs`, `Scripts/Test-CctvLifecycle.ps1`.

```csharp
// What the bar of the survivor whose eyes this picture shows says now. Shown is false where there is no bar.
public struct BarState { public bool Shown; public byte[] Items; public StoneThing Puzzle; public int Paper, Keys; public bool Map; public byte Chosen; public string Line; public double Cursed; }
internal BarState Bar { get; }
```

- [x] New test `NewFloorHand` with steps `bar-empty`, `bar-take`, `bar-puzzle`, `bar-spectator`, `bar-monster`, `bar-old`: each window's `Bar` says what the board says; the watched survivor's for a spectator; nothing for the monster, at the seat, with the map up and on today's floors.
- [x] In test builds each turn of the wheel writes one line `[BPVP-WHEEL]` into the log: how many frames, the sum and the largest value on both axes, and how long. Bora's try of the trackpad, a mouse and **Shift** with the wheel on the Mac is pending.
- [x] Build, the new test, the finds' and the round's list, and a look at the bar in the real windows.

## Part 2: the wheel and the hand (NEW-FLOOR-HAND-v89)

### Task 4: The rules of the wheel, the choice and the change

**Files:** `Rules/HandRules.cs`, `Editor/HandChecks.cs`, `Editor/RulesAssemblyChecks.cs`.

```csharp
public static class HandRules { public const float HalfChange = 0.15f; public static byte Of(int find); public static int FindIn(byte thing); }
// One turn of the wheel is one step: +1 to the right, -1 to the left, 0 none.
public struct WheelTurn { public int Step(double now, float x, float y); }
// Which thing the survivor has chosen. It follows the boards: what is new comes into the hand, what is gone leaves it empty.
public struct HandPick
{
    public byte Thing { get; } public int Place { get; }
    public bool Follow(byte first, byte second, int puzzle);      // puzzle: 0, or a number for what lies at the puzzle's place; true: the hand gets another thing
    public bool Turn(int step);
    public byte Next(int step);                                   // what a turn would bring; Empty: nothing else
}
// The right hand on its way: down with the old thing, up with the new one.
public struct HandMotion { public byte Thing { get; } public float Way { get; } public void Step(byte wants, float dt); public bool Holds(byte thing); }
```

- [x] `WheelTurn`: a step counts after 0.15 s of rest. A whole notch (0.9 or more) also counts after 0.05 s with at least one still frame between, so a quick turn of a notched wheel is not swallowed. The larger axis counts. Checks: one notch, five quick notches, a swipe of one second with a falling tail at 20, 60 and 240 frames, a slow notch of 0.1, sideways values, both directions.
- [x] `HandPick`: every set of things with every choice: a turn goes round and passes empty places; one thing or none stays; a new thing comes into the hand; a gone one leaves it empty, and the next turn goes on from its place; two puzzle things in a row count as new.
- [x] `HandMotion`: 0.3 s from thing to thing, 0.15 s from empty, a turn back on the way comes back sooner, the same at 50 and 240 steps a second.

### Task 5: One press of the button

**Files:** `Rules/HandRules.cs`, `Editor/HandChecks.cs`, `Editor/RulesAssemblyChecks.cs`.

```csharp
// The left mouse button and the thing it is for.
public struct HandPress
{
    public byte Thing { get; }                 // what the press is for; Empty: none
    public bool Waits { get; } public bool Runs { get; }
    // Once a frame. began, down: the button. chosen: the frame's thing. up: it is up in the hand. busy: hands that work with E held: the press is lost.
    // click: a short click counts for this thing. True: the use begins in this frame. down says whether the button is still down then.
    public bool Step(bool began, bool down, byte chosen, bool up, bool busy, bool click);
    public void End();                         // the use is over: refused, done or stopped
}
```

- [x] Checks: a press with the thing up begins at once; wheel then click waits and begins when it is up; the wheel ends a waiting press and leaves a running one; a click that ends early counts for the gun and not for the others; a button that stays down through a change starts nothing; the same at 20 and 240 frames.

### Task 6: The packet and the host

**Files:** `Runtime/LanPlayerHand.cs`, `Runtime/LanPlayer.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/LanPlayerStun.cs`, `Runtime/LanPlayerGate.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/LanPlayerFieldMap.cs`, `Runtime/RoomGates.cs`, `Runtime/RoomFinds.cs`, `Runtime/RoomShiftingWall.cs`, `Runtime/LanPlayerAttack.cs`, `Runtime/LanPlayerInputOrderTest.cs`.

- `SubmitInputRpc` gets `byte hand`: the thing, and bit 0x80 while the map is up. `SubmitInput` fills it itself. During a use it names the thing of the use, else the chosen one.
- Host, each physics step before the gates: the wish counts only when the board says that this survivor carries it. A `HandMotion` steps with it, down while the hands work. `HandFindOnServer` is the number of the find that is up in the hand, or -1.
- Every host function on a use gets the find's number: use, use up, wedge in, put down, shot. The functions on the belt ask `FindBoard.At(client, loop)` and `FreeLoop(client)`: take, drop, wedge out, bar, test keys. `FindBoard.Of(client)` goes away. `Find.Loop` says which of the two loops; part 3 opens the second one.
- A use waits while the hand is on its way. A changed thing ends it.
- One replicated byte for everybody: the checked choice, and bit 0x80 while the hands work. It is written in the physics step in which it changes. During the fire, the pipe and the exit door it names the puzzle's thing.
- `HandsWork` on the owner and on the host: lift, low hold, key, wedge out, the acts at the stone puzzle, rescue, fuse, camera seat, curse, map.
- `PutFindDownRpc(byte find)`. Owner: **G** lays down the chosen thing. Owner: the wheel, **Q**, the lines above the bar, and the hints for a hurt friend, a gate that would take the wedge, and a press with the wrong thing.
- [x] Steps `hand-wheel`, `hand-press`, `hand-put`, `hand-take`, `hand-raw`, `busy-gate`, `busy-stone`, `busy-rescue`, `busy-map`, `busy-seat`, `busy-fire`, `busy-curse`, `busy-hints` in the new test.
- [x] Old steps that change: `wedge-in` and `drink-carry` (the find is chosen again after another thing comes), `drink-replay` and every raw packet (they name the thing), and the steps that lay the puzzle's thing down first. See them fail first.

### Task 7: One right hand in the picture

**Files:** `Runtime/LanPlayerClues.cs` (`StoneEyes`), `Runtime/FindView.cs`, `Runtime/StoneRoomsView.cs`, `Runtime/GateView.cs`, `Runtime/RoomStoneClues.cs`, probes, `Editor/NewFloorOneFinds.cs`, `Editor/NewFloorOneClues.cs`.

- `RoomTestRun` keeps one `HandMotion` for the picture and steps it once a frame. It waits at the belt while another right hand is still in the picture or a friend winds at the own arm, and it stands at its end at once when the picture jumps to other eyes. `StoneEyes.Hand` hands it to the views; `Busy` goes away.
- `FindView` draws the hand with a find at rest, and its uses start from there. `StoneRoomsView` draws the hand with a puzzle thing, and the bare hot hand. `GateView`'s key hand and the pulling hand come up when that hand is down.
- A picture shows the published thing in a hand only when the board says that this survivor carries it. The glasses mean an empty hand.
- A find before the own eyes throws no shadow and shows in a dark room.
- [x] `RequireFinds` and a new `RequireHand` say in every step: what the published byte names shows beside its body on every computer, the own thing shows before the eyes, at most one own right hand shows. They allow one network tick. `RequireInHands`, `RequireClueView` and `RequireStoneView` ask first whether the thing is the one in the hand.
- [x] Pictures of each thing in the hand at rest and in use, before the eyes in the five windows, in a lit and in a dark room, and at a body from the front and from behind.
- [x] Build, all four-player lists, one of them with simulated delay and loss, and a hand-played round.

## Part 3: the second loop (NEW-FLOOR-LOOPS-v90)

### Task 8: Two finds

**Files:** `Rules/HandRules.cs` (`Loops = 2`), `Runtime/RoomFinds.cs`, `Runtime/RoomGateKeys.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/FindView.cs`, `Runtime/ItemBar.cs`, `Runtime/RoomHostJump.cs`, probes.

- The bar never reorders itself.
- `TakeFindRpc` names the find that stays when both loops are full. The host looks at its own board first: with a free loop it takes the find and ignores the named one. Both numbers of the message are checked before the board is asked.
- A wedge that is pulled out goes into a free loop.
- All finds fall. `KeyBeside` has a sixth side for four keys and two finds, and `MapBeside` looks farther out when no place at half a metre is free.
- Two finds at a body hang at two places of the right hip.
- `GiveTestFind` replaces what hangs in the first loop, as today; `AddTestFind` uses a free loop.

- [x] Steps `loops-take`, `loops-full`, `loops-same`, `loops-shot` (a drink beside the gun, both orders), `loops-wedges`, `loops-out`, `loops-drop` (two finds, four keys, the glasses and the map), `loops-turns` (two quick turns), `loops-use` (the wheel and a take during every use), `loops-raw`. See them fail first.
- [x] Old steps that change, because one find no longer fills the belt: `find-cannot`, `bandage-swap`, `wedge-out`. They fill both loops first.
- [x] Build and the whole Mac suite, two lists with simulated delay and loss.

## After the last part

- [x] A fresh review of the whole change by readers who did not write it. Fix what is real, each with a test that fails first.
- [x] Every list with simulated delay and loss, except the chase: its sprint step was never made for a delay, and it fails the same way on the build before this work.
- [x] A round played by hand in four windows: the wheel, each thing, the monster's and a friend's view, a spectator.
- [x] Guide, evidence, checklist, game plan, `CLAUDE.md` and the verify skill. Pending: Bora's try, the trackpad and mouse numbers on the Mac, the Windows checks.

[Decision 138](Decisions.md) · [Things to find](NewFloorFindsBuildPlan.md) · [New floor plan](NewFloorPlan.md) · [Current plan](Plan.md)
