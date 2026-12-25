# New Floor 1 in the game: build plan for the rest of moving

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, survivors open the six locked gates with keys that they find, the monster breaks through them, survivors crouch, duck under a gate that is held low, jump and climb on desks and beds, and nobody has a place where the monster cannot reach them.

**Architecture:** the host decides everything in its physics step, as for the gates today. A locked gate is a gate with two more actions (turn a key, punch). The keys have a small board of their own. A player sends two more things in the input packet: the crouch key and a counter of jump presses. The host moves the body and tells everyone one byte: crouched, in the air. Every computer lowers eye, body and lamp from that byte. The numbers live in `Rules/`, and the test floor's walker reads them.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [Decision 136](Decisions.md) (Bora's answers of 2026-12-25), decisions 102 to 108 and 131 to 133, [FloorOneMapPlan.md](FloorOneMapPlan.md) and [NewFloorPlan.md](NewFloorPlan.md), step 4. The model is the test floor's walker (`Runtime/FloorDraftWalker.cs`), which Bora has tried.

The work has three parts. Each one ends with a build that can be played: **NEW-FLOOR-KEYS-v80**, **NEW-FLOOR-CROUCH-v81**, **NEW-FLOOR-JUMP-v82**.

## Global constraints

Bora's rules (decision 136):

- **Keys:** four gate keys. Each round puts them in new places. When a survivor is caught, eliminated or leaves, their keys fall on the spot, and a friend can take them.
- **The monster neither jumps nor crouches.** Its hit reaches a survivor who stands on a desk or a bed. Nobody has a safe place.
- **Steps:** a crouching survivor is heard within 6 m, a walking one within 12 m, a sprinting one within 18 m.
- **Gate sounds:** a survivor's gate clunks into its latch, and any gate that falls shut bangs. Everyone alive within 12 m hears it. The monster's one-handed lift is quiet. Each punch at a locked gate is heard within 25 m.

From the test floor:

- A key opens one locked gate and is used up. The monster cannot take keys. It breaks a locked gate with three punches, after 1.0, 2.2 and 3.4 s, and the gate gives after 4.0 s.
- Crouched: 1.1 m high, eye at 0.9 m, 2.0 m/s, 60% of that backwards. A survivor who keeps crouching while pulling holds the gate at 1.55 m.
- A jump lifts the feet 1.0 m. No step up in the air.

Claude's rulings, for Bora to change:

- Only free survivors crouch and jump, and only in a round on the new Floor 1. Today's floors stay as they are until step 6.
- Crouching starts with the feet on the ground. No jump while crouching or with hands at a gate.
- Gate keys go into the pocket. A survivor may carry several, beside the one carried thing. **G** does not lay a gate key down.
- The four keys lie in four of the 15 item places: not where the glasses or the sheet lie, not in Cages or the Wash Block (nearer than 30 m to the start), and at least one in each sector.
- Turning a key takes 1 s with the hand at the lock box. The box falls off, the key is used up, and the same hold of **E** goes on into the lift. A key that is let go before the end is not used up.
- A gate that was opened with a key is a normal gate. A broken gate stays open until the round ends. A stopped break goes on from the last punch.
- The first hand at a gate keeps it, as today. The monster cannot attack or lunge while it punches.
- A cursed hand takes no gate key, but it may turn one at half speed.
- Turning a key is quiet. A jump's landing sounds like one walking step.
- The strike on the monster's own level stays exactly as it is.

As in the steps before:

- Missing or invalid authored data stops the room build and the round.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`. The four-player test windows make no sound.
- Batch runs need Unity closed. One Unity process at a time. No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **Somebody else changes the gate or the key in the same moment.** The monster arrives while a survivor turns the key; two survivors press **E** on one key; the turner is caught at 0.9 s. One of them gets it, nothing is used twice or lost. Tests: `key-turn-caught`, `key-two-hands`.
2. **Who comes late or comes back.** A returning spectator sees opened, bent and broken gates as they are, without falling boxes and without old sounds. Tests: `lock-return`, `crouch-return`.
3. **Standing up where there is no room.** The key is let go under a gate that is held low, or the friend lets the gate fall on a crouched body. The body stays down, nothing pushes it through the bars, and it stands up as soon as there is room. Tests: `crouch-under`, `crouch-rest`.
4. **A bad network.** Packets come late, twice or in the wrong order. One press of **Space** is one jump, never two and never none on the ground. Tests: `jump-press` with simulated delay and loss, `input-` steps.
5. **A safe place.** A survivor on the desks of Offices, on the beds of the Dark Ward, on the counter of the Wash Block, or crouched behind them. Tests: `CheckTops`, `jump-hit`, and the pursuit calculation in the evidence.

---

## Part 1: locked gates, keys, breaking and gate sounds (NEW-FLOOR-KEYS-v80)

### Task 1: The rules of a locked gate and of the keys

**Files:** modify `Rules/GateRules.cs`, `Runtime/FloorDraftWalker.cs` (it reads the numbers), `Editor/GateRulesChecks.cs`, `Editor/RulesAssemblyChecks.cs`; create `Rules/GateKeyDeal.cs`, `Editor/GateKeyChecks.cs`; add the new check to `Editor/RoomPrototypeBuilder.cs`.

**Produces:**

```csharp
// GateRules
public const int MaxGates = 32, Punches = 3, Keys = 4;
public const float UnlockSeconds = 1, BreakSeconds = 4, ShakeSeconds = 0.15f, ShakeMetres = 0.01f, Heard = 12, BreakHeard = 25, BangFrom = 0.05f;
public static float PunchAt(int punch);          // 1, 2, 3 -> 1.0, 2.2, 3.4 s
public enum GateAction : byte { None, Lift, Tug, Fall, Unlock, Break }
// GateMotion gets: bool Locked, Broken; byte Punches; bool Banged (this step's fall ended on the floor, from 5 cm or more)
public GateAction Begin(bool monster, bool hasKey, out float holdTime);
// GateKeyDeal: four different places; sectors[i] 0 = no key may lie at place i, else its sector
public static int[] Create(ulong seed, byte[] sectors, int notHere, int norHere);
```

- [ ] `GateRulesChecks`: a locked gate with a key begins `Unlock`, without one `None`; 50 steps of 0.02 s unlock it; let go after 49 steps it is still locked and begins again at 0; after that it lifts like any gate. The monster begins `Break`: punches at steps 50, 110 and 170, broken at step 200. Let go after the second punch, it begins again at 2.2 s. Nobody begins anything at a broken gate. A fall from 5 cm or more bangs once when it reaches the floor, a fall that stops over a body does not, and a lower one does not.
- [ ] `GateKeyChecks`: over 4,000 seeds and all pairs of the two other things: four different places, none of them forbidden, every sector has a key; every allowed place gets a key in some deal; the same seed gives the same deal.
- [ ] Run the room build: it fails to compile or fails. Write the rules. Run it again.

### Task 2: The saved floor has 26 gates and four keys

**Files:** modify `Editor/FloorOneDraft.cs`, `Runtime/FloorGateSet.cs`, `Runtime/JourneyFloorLayout.cs`, `Editor/NewFloorOneAssets.cs`, `Editor/NewFloorOneLayout.cs`, `Editor/NewFloorOneFit.cs`; create `Editor/NewFloorOneKeys.cs` (fit checks and pictures).

**Produces:**

```csharp
// FloorGateSet.Gate gets
public bool Locked; public Transform Locks, Bent; public Transform[] Bends;   // the lock boxes, the broken bars, the bars after each punch
// FloorGateSet gets
public Transform[] Keys;  public byte[] KeySectors;     // the four keys, and which item places may hold one (StoneSet.Spots)
public void Apply(int gate, float lift, bool broken = false);   // nothing stops at a broken gate
public Vector3 LockAt(int gate, bool front);             // the middle of a lock box in the world
```

- [ ] The 20 unlocked gates keep their numbers 0 to 19. The six locked ones are 20 to 25. The two widths share their bent bars (8 meshes, not 24). No lock box and no key has a collider.
- [ ] `CheckLayout`: all 26 gates are at their drawn openings, and exactly the drawn ones are locked. `SameGates` compares the new fields. `IsValid` is false when a lock, a bend, the bent bars or a key is missing.
- [ ] `CheckGates`: also for each locked gate: closed, up, half up; broken, bodies and rays pass; the lock boxes hang on both sides of the bars and nobody's reach to them goes through a wall.
- [ ] `CheckKeys`: at each allowed place a key can be taken from eight sides at 0.9 m, and a body reaches the place from the start with all six locked gates closed. `KeySectors` is what the drawing says: Cages and the Wash Block 0, the others 1 to 3.
- [ ] See them fail, write it, then `Save`, `Author`, the room build. Pictures of a locked gate, its three bends, the broken bars and a key on the floor; look at them.

### Task 3: The host turns keys, breaks gates and drops keys

**Files:** modify `Runtime/RoomGates.cs`, `Runtime/LanPlayerGate.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/StoneSet.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/RoomStoneClues.cs`; create `Runtime/RoomGateKeys.cs`, `Runtime/LanPlayerKeys.cs`, `Runtime/NewFloorKeysProbe.cs`, `Scripts/NewFloorMovingFixtureCommands.txt`; modify `Editor/CommandListFixture.cs`, `Scripts/Test-CctvLifecycle.ps1`, `Runtime/CctvLifecycleProbe.cs`.

**Produces:**

```csharp
// GateBoard: what everyone sees
public bool Locked(int gate); public bool Broken(int gate); public int Bend(int gate); public bool FromFront(int gate); public float Turned(int gate);
// GateKeyBoard: which keys lie on the floor, and where
public struct GateKeyBoard : INetworkSerializable { public bool Active; public byte Lying; public Vector3 At(int key); }
// RoomTestRun
public GateKeyBoard GateKeys { get; }
internal bool TakeGateKeyOnServer(LanPlayer player, int key, Ray view);
private bool DropGateKeysOnServer(ulong owner, Vector3 feet);      // from DropCarriedItemsOnServer
// LanPlayer
internal int GateKeysCarried { get; }                              // on the own computer and on the host
```

- [ ] The keys are dealt from 64 random bits of their own, after the stone puzzle's deal. The host alone knows who carries which.
- [ ] A key is taken with a press of **E**. The nearest small thing under the look wins, as for the puzzle's things. The press starts nothing else.
- [ ] Dropped keys lie 0.3 m apart on the floor under the feet, never on another player and never behind a wall.
- [ ] Write the steps below, see them fail, write the code.

| Step | What it asserts, on every computer |
| --- | --- |
| `key-deal` | four keys lie in allowed places, one in every sector, none with the glasses or the sheet; six gates are locked; nobody carries a key |
| `key-take` | a press of **E** takes the key: it is gone from the floor everywhere, the own screen counts 1, the press lifts no gate |
| `key-cannot` | the monster, a cursed hand, a take from 3 m, one through a wall, one with a wrong look and one of a key that does not exist take nothing |
| `key-two-hands` | two survivors press on one key: one gets it |
| `key-none` | a survivor without a key holds **E** at a locked gate: nothing happens |
| `key-stop` | let go after half a second: the gate stays locked, the key stays in the pocket |
| `key-turn` | the box falls after 1 s, the count is 0, and the same hold latches the gate; it clunks for everyone within 12 m and for nobody else |
| `key-again` | the gate is a normal gate: a friend tugs it, it falls and bangs within 12 m |
| `key-turn-caught` | the turner is hit at the lock: the gate stays locked and the key lies on the floor |
| `lock-punch` | the monster holds **E**: three punches bend the bars away from it and are heard within 25 m; it cannot attack or lunge; it stops after two |
| `lock-break` | it goes on from the second punch; the gate gives; bodies, hits and views pass |
| `lock-stays` | nobody lifts, tugs or closes the broken gate |
| `key-drop` | a survivor with two keys, the sheet and the paper map is caught: four things lie apart, and a friend takes them |
| `key-leave`, `lock-return` | a survivor with a key leaves: it lies there; they come back as a spectator and see the gates as they are, without sounds |
| `key-new-round` | six locked gates, straight bars, four keys on the floor, empty pockets |
| `lock-client-monster` (layout list) | a client as the monster punches a gate open |

### Task 4: What one sees and hears

**Files:** create `Runtime/GateLocksView.cs`; modify `Runtime/ChaseSounds.cs`, `Runtime/VoiceRoutingPolicy.cs`, `Runtime/LanVoicePipes.cs`, `Runtime/RoomGates.cs`, `Runtime/LanPlayerGate.cs`, `Editor/VoiceSoundChecks.cs`, `Editor/VoiceRoutingChecks.cs`.

**Produces:**

```csharp
public enum GateSound : byte { None, Latch, Shut, Punch, Break }
public static bool HearsAt(VoiceParticipant listener, Vector3 at, float range);     // HearsAtPipe is the same with 8 m
public static AudioClip GateLatch, GateBang, GatePunch, GateBreak;                  // ChaseSounds
internal int GateSounds(GateSound sound);                                           // how often this computer heard one
```

- [ ] By hand (told to Bora): the own right fist brings the key from below the picture to the lock box, turns it with the seconds, and the box drops to the floor and stays there. Everyone sees the key turn in the lock. The monster's dark fist hits the bars at each punch; the bars shake 1 cm for 0.15 s and stay bent away from it.
- [ ] The lines at a gate: "Locked. A gate key opens it.", "Hold E: turn a key in the lock", "Turning the key 40% | Keep holding E", "Locked. Hold E: punch it open", "Punch 2 of 3 | Everyone within 25 m hears it", "Broken. It stays open." The round's panel says "Gate keys: 2".
- [ ] The host sends a sound only to players in range. A sound never comes from a change of the board, so nobody who joins late hears old ones.
- [ ] `VoiceSoundChecks`: each new clip at 1 m, at half its range, at its range, from its side and after a change of the sound device.

### Task 5: The host's test key and three small faults from before

**Files:** modify `Runtime/RoomHostJump.cs`, `Runtime/RoomStonePipes.cs`, `Runtime/NewFloorPipesProbe.cs`, `Runtime/NewFloorRoundProbe.cs`.

- [ ] **K** jumps to the next gate key. With a key in the pocket, or as the monster, it jumps to the next locked gate. The help stays at three lines.
- [ ] `pipe-friend` switches the answer on again at its end. The comment above `KnockOnServer` says who heard the knock. In a new round **8** begins with the first camera.
- [ ] Test: `key-jump`, and `floor-start` in the round's list.
- [ ] Planted faults, the new list three times with simulated delay and loss, the round, layout, journey and chase lists. Save the state of part 1.

---

## Part 2: crouch and duck under gates (NEW-FLOOR-CROUCH-v81)

### Task 6: One place for the body's numbers

**Files:** create `Rules/BodyRules.cs`, `Editor/BodyRulesChecks.cs`; modify `Runtime/FloorDraftWalker.cs`, `Rules/GateRules.cs`.

```csharp
public static class BodyRules
{
    public const float StandHeight = 2, CrouchHeight = 1.1f, StandEye = 1.65f, CrouchEye = 0.9f, StepOffset = 0.3f, Skin = 0.08f;
    public const float CrouchSpeed = 2, CrouchSteps = 6, JumpApex = 1, Gravity = 20, EyeSpeed = 5;
    public static float HeightAt(float eye);     // the body grows with the eye
}
// GateRules
public const float DuckHeight = 1.55f, DuckLift = DuckHeight / Height;
```

- [ ] The checks pin the numbers and that a gate held low clears a crouched body with its step and skin. The test floor's checks still pass.

### Task 7: The host crouches a body, and everyone sees it

**Files:** create `Runtime/LanPlayerBody.cs`, `Runtime/NewFloorCrouchProbe.cs`; modify `Runtime/LanPlayer.cs` and every file that uses the eye (`LanPlayerAttack`, `LanPlayerCctv`, `LanPlayerCctvStation`, `LanPlayerChase`, `LanPlayerDefense`, `LanPlayerFlashlight`, `LanPlayerGate`, `LanPlayerInteraction`, `LanPlayerLife`, `LanPlayerPipes`, `LanPlayerRescue`, `LanPlayerRun`, `LanPlayerSpectator`, `LanPlayerStone`, `RoomCctvStation`, `StoneRoomsView`).

```csharp
[Flags] public enum Posture : byte { None, Crouched = 1, InAir = 2 }
public Posture Posture { get; }                  // everyone
internal Vector3 EyeOffset { get; }              // replaces cameraOffset: this computer's eye of this body, over its feet
```

- [ ] Hold **Ctrl** or **C** to crouch. The host lowers the controller at once; eye, body, lamp and hit body follow within 0.15 s and rest exactly at 0.9 m or 1.65 m. Letting go stands up when there is room; until then the screen says "No room to stand up here".
- [ ] A new place, a new round, a capture or a seat stands the body up. An injury keeps the crouch while the key is held.
- [ ] No sprint while crouched. Steps are heard within 6 m.

| Step | What it asserts, on every computer |
| --- | --- |
| `crouch-down`, `crouch-up` | height, eye, body picture, lamp and hit body, on the host, on the own computer and on the others |
| `crouch-walk` | 2.0 m/s forwards, 1.2 backwards, no sprint, stamina comes back |
| `crouch-steps` | a crouched survivor's steps are heard at 5 m and not at 7 m; a walking one's at 11 m |
| `crouch-roof` | under something low the body stays down after the key is up, says so, and stands up when it is out |
| `crouch-not` | the monster, a prisoner, the Security seat, the lobby and today's floors do not crouch |
| `crouch-hands` | a crouched survivor uses the sheet, the fire, a pipe, a key and a friend's cell |
| `crouch-old` | a client that stops sending stays in its posture and does not move |
| `crouch-return` | a returned spectator sees a crouched friend crouched |

### Task 8: A gate held low

**Files:** modify `Rules/GateRules.cs`, `Runtime/RoomGates.cs`, `Runtime/LanPlayerGate.cs`, `Runtime/FloorGateSet.cs`.

- [ ] `GateAction.Low`: who keeps crouching while pulling holds the gate at 1.55 m, or higher where it already is. The holder may walk under it. Standing up pulls it on to the latch. Letting go drops it, and it rests over a body in its line.
- [ ] A held-low gate stops the monster's body. Its hit passes under the bars when the look does.

| Step | What it asserts |
| --- | --- |
| `crouch-low` | the gate stops at 1.55 m and stays there while **E** and the crouch key are held; the line says so |
| `crouch-under` | a friend walks through crouched; a standing friend and the monster do not pass |
| `crouch-self` | the holder walks through alone, and the gate bangs shut behind them |
| `crouch-rest` | let go over a crouched friend it rests at 1.55 m, the friend cannot stand up there, and it bangs when they are out |
| `crouch-latch` | standing up pulls it to the latch |

### Task 9: The hit reaches a crouched survivor

**Files:** modify `Runtime/LanPlayerAttack.cs`, `Runtime/LanPlayerChase.cs`, `Rules/ChaseRules.cs` or `Runtime/AttackGeometry.cs`, `Editor/AttackGeometryChecks.cs`.

- [ ] On the monster's own level and for a standing survivor nothing changes: one ray of 2.0 m, eyes within 2.0 m.
- [ ] For a survivor who is crouched, in the air or whose last ground is more than 0.3 m higher: the flat distance of the two bodies counts, 2.0 m, and the ray may be 3 m long. A hit is seen when the survivor's 100° view meets the monster's body between its feet and its eyes.
- [ ] The lunge has a second level ray 0.75 m over the floor. It counts only for a crouched survivor. One dash hits once.

| Step | What it asserts |
| --- | --- |
| `crouch-hit` | a click on a crouched survivor hits at 1.95 m and misses at 2.1 m |
| `crouch-seen` | crouched and facing the monster at 0.6 m and 1.9 m is a seen hit, turned away is not |
| `crouch-lunge` | the lunge hits a crouched survivor, passes under nothing and still hits a standing one as before |
| `crouch-behind` | behind a desk or a closed gate no hit reaches the crouched survivor |

- [ ] Planted faults, the list three times with delay and loss, the four other lists, both looks of the test floor. Save the state of part 2.

---

## Part 3: jump and climb (NEW-FLOOR-JUMP-v82)

### Task 10: The drawing has no safe place

**Files:** modify `Docs/FloorOneMap.json`, and what is made from it (`Save`, `Author`, the paper map, `Docs/FloorOneMap.png` if it is made from the drawing).

- [ ] Today a survivor on the desk block of Offices (3.5 x 3.5 m) or on the beds of the Dark Ward (2.5 x 6.5 m) is out of reach for ever in 72% and 76% of the positions: the monster cannot come within 2.0 m of the far side, and the survivor walks around on the top faster than the monster walks around the block. With these changes it is 0%:
  - Offices: two rows of desks, 1.0 m wide, with a 1.5 m aisle: `[-55,90,-54,93.5]` and `[-52.5,90,-51.5,93.5]`, 0.8 m high.
  - Dark Ward: one row of beds, 1.5 m wide: `[44.5,94.5,46,101]`, 0.9 m high.
  - Wash Block: the south counter ends at the partition: `[14,3,24.5,4.5]`, 1.0 m; the partition reaches the wall: `[24.5,3,29,5]`, 2.0 m.
- [ ] The floor's own checks (map, walk, fit, darkness) pass again.

### Task 11: The jump

**Files:** create `Runtime/BodyMotion.cs`, `Runtime/NewFloorJumpProbe.cs`; modify `Runtime/LanPlayer.cs`, `Runtime/LanPlayerBody.cs`, `Runtime/LanPlayerFootsteps.cs`, `Runtime/FloorDraftWalker.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/LanPlayerCctvStation.cs`, `Runtime/LanPlayerInputOrderTest.cs`.

```csharp
// BodyMotion: one step of a body that can jump. The host's survivors and the test floor's walker use it.
public static bool Grounded(CharacterController body);
public static void Step(CharacterController body, Vector3 flatVelocity, ref float vertical, float dt);
```

- [ ] Every input packet carries a counter of the presses of **Space**. The host jumps when the counter changes, within 0.12 s, when the feet are on the ground. The first packet after a new place only sets the counter.
- [ ] No jump while crouched, with hands at a gate, on the Security seat or as the monster. The ceiling ends the rise. In the air there is no step up and nobody crouches.
- [ ] No steps in the air. The landing is heard like one walking step.
- [ ] A curse's mark, a dropped thing and the paper map lie on the ground under the feet. The exit counts a survivor who hops on its landing.

| Step | What it asserts |
| --- | --- |
| `jump-press` | one press is one jump of 1.0 m; a held key does not jump again; two quick presses are two jumps when both meet the ground |
| `jump-cannot` | crouched, lifting, imprisoned, at the seat, as the monster, on today's floors: no jump |
| `jump-climb` | from the floor onto a desk, a bed and the counter; not onto the 1.1 m and 1.2 m things |
| `jump-off` | walking off a desk falls, without a step sound in the air and with one landing |
| `jump-gate` | nobody jumps over or through a gate, and a jump under a half-lifted one ends at the bars |
| `jump-drop` | a survivor with a thing, a key and the map is caught on a desk: everything lies in reach |
| `jump-exit` | three survivors hop on the exit landing and escape |

- [ ] The `input-` steps on the Mac: a packet that comes twice or late makes no second jump.

### Task 12: The hit reaches every top

**Files:** modify `Runtime/LanPlayerAttack.cs`; create `Editor/NewFloorOneTops.cs`.

- [ ] `CheckTops`: every top that a jump reaches in the drawing, on a 0.25 m grid, standing and crouched: from some place on the floor within 2.0 m the monster's hit lands. No other thing in the drawing can be climbed. A walk with jumps over the whole floor never leaves it.
- [ ] Steps `jump-hit` (on the desk, on the bed, on the counter, in the air), `jump-lunge` (the lunge passes under a survivor in the air and beside the desk), `jump-seen`.
- [ ] Planted faults, the list three times with delay and loss. Save the state of part 3.

### Task 13: The whole suite, a review, a try by hand and the notes

- [ ] Run on the Mac, one at a time: the five four-player lists, `LocalPvpClientChecks.RunSmoke`, `VoiceSoundChecks.Run`, `FloorOneDraftChecks.Quick` and `Walk`, `NewFloorOneAssets.CheckDarkness`, both build flavors, the older voice lists and the input order list.
- [ ] A fresh reviewer reads the change against this plan.
- [ ] Play it by hand in four windows of the built app and look at every window.
- [ ] Update `CLAUDE.md`, `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/NewFloorPlan.md`, `Docs/GamePlan.md`, `Docs/FloorOneMapPlan.md`, `Docs/FloorOneTestGuide.md` (how Bora tries it), `.claude/skills/verify/SKILL.md`, the guides that name the build, and `Docs/Verification/NewFloorEvidence.txt`.
- [ ] Pending, never marked passed without Bora: Bora's try of the locked gates, the crouch and the jump, and the Windows checks for v80 to v82.

## Not in this step

- Breaking or keys on the old floors, crouch and jump there (step 6).
- Things to find: bandage, wedge, energy drink, stun gun (step 5). The Sump, the Coal bunker and the Battery locker behind locked gates stay empty until then.
- Arms and hands on other players' bodies, and better animations (decision 127).
- A new monster speed (5.0 m/s): step 5 looks at it.

[New floor plan](NewFloorPlan.md) · [Gates](NewFloorGatesBuildPlan.md) · [Pipes](NewFloorPipesBuildPlan.md) · [Map plan](FloorOneMapPlan.md) · [Verification](Verification/NewFloorEvidence.txt)
