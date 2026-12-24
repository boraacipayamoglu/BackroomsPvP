# New Floor 1 in the game: build plan for the stone puzzle, part 3

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, a survivor at the fire talks into a pipe and the colour room hears it; a survivor in the colour room talks into the second pipe and the stone wall hears it. Everybody can knock on a pipe's end. The floor has no radio. Nearby voice gets quieter with the distance and has a direction, on every floor.

**Architecture:** a survivor sends an ordinary nearby voice frame, as today. The host knows who stands at a pipe's end (it works that out in the puzzle's physics step) and sends a second copy of the frame to everyone within 8 m of the pipe's other end. The copy names the end where the voice comes out; each computer looks the place up on its own floor and board. A knock is a press that the host checks and passes on to everyone within 8 m of either end. Every computer plays voices from one kind of source: a constant sound that Unity makes quieter and turns, multiplied by the voice. Each voice has a constant sound of its own.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [Decision 135](Decisions.md) (Bora's answers of 2026-12-24), decisions 110 and 114, [StonePuzzlePlan.md](StonePuzzlePlan.md) and [NewFloorPlan.md](NewFloorPlan.md) "Stone puzzle step", part 3.

## Global constraints

- Part 3 only: the voice through the two pipes, the knock, no radio on the new floor, and the nearby voice that fades and has a direction.
- The voice goes one way: into the fire's pipe and out of **Pipe in** in the colour room; into **Pipe out** in the colour room and out of the stone place's pipe. Never back, and never from one pipe into the other.
- The stone place's pipe is silent until it is out of the wall (`StoneBoard.Pipe`). The host reads the board and never the deal, so no voice or knock tells where the wall is.
- Next to a pipe means: the body is within 1.0 m of the opening, flat, on the open side of the wall. Whoever talks there stays "at the pipe" up to 1.25 m. No look is needed.
- Everyone alive within 8 m of the far end hears it, the monster too, in whatever sector they stand (decision 110). Eliminated players and returned spectators hear nothing, as today.
- The speaker's own nearby voice stays: whoever stands within 8 m of the speaker still hears them there.
- A knock: look at a pipe's end within reach (1.5 m) and press **E**. The survivors and the monster can. It rings at both ends for everyone alive within 8 m of either end; the end that is still in its wall is silent. Nothing says who knocked. One fist needs 0.35 s for a knock, and the host takes two that arrive together. A cursed hand, a hand at a gate or at the sheet, a prisoner and the survivor at the Security seat cannot knock.
- The new floor has no radio. Today's Floor 1, Floor 2 and the technical lobby keep it.
- Nearby voice and the camera voice: full loudness up to 2 m, then quieter, silent at 8 m, with a direction. Radio and group voice stay as loud as they are. The pipe's voice is full up to 4 m and silent at 8 m, and thin (450 to 2600 Hz). Speech is as loud out of a pipe as beside its speaker.
- `VoiceCommunicationPolicy.AllowsChannel` stays unchanged: a client that sends a frame as **Pipe** is refused.
- Build name **NEW-FLOOR-PIPES-v79** (`BackroomsPvP-LAN-NEW-FLOOR-PIPES-v79`): the voice packet, the player's state and the scene change.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`. The four-player test windows make no sound, and voice tests send silent packets. `VoiceSoundChecks` renders into memory and plays nothing.
- Missing or invalid authored data stops the room build and the round (`StoneSet.IsValid`, `RoomLayout`).
- The test floor stays the same: `FloorOneDraftChecks` Quick (MAP 176, SCENE 252) and Walk (376) must still pass.
- Batch runs need Unity closed. One Unity process at a time through `.superpowers/sdd/NewFloorBuildPlan/u.sh` (time limit, memory watchdog). No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **The speaker walks away or is caught in the middle of a sentence.** The pipe falls silent at once and the voice does not go on from the old end. Tests: `pipe-leave`, `pipe-caught`, `pipe-watch`.
2. **A voice comes before the board.** A computer that does not know yet that the stone pipe is out drops the frame and logs no error. Test: `pipe-blocked` (the host sends such a frame by hand).
3. **Two survivors in the colour room, 1.8 m apart.** One listens at **Pipe in**, the other talks into **Pipe out**. Each voice comes out at its own end and nowhere else. Tests: `pipe-one-way`, `pipe-stone`.
4. **E at a pipe beside another use of E.** One press knocks and does nothing else: no gate goes up, no sheet is laid down, also when the look moves on with E still down. Tests: `knock-rings`, `CheckPipes`.
5. **A new round.** The stone pipe is back in its wall and silent, and nobody stands "at a pipe" from the round before. Test: `pipe-new-round`.

---

### Task 1: Voices that come from a place

**Files:** modify `Runtime/VoicePlayback.cs`, `Runtime/LanVoice.cs`, `Runtime/LanVoiceContexts.cs`; create `Editor/VoiceSoundChecks.cs`.

**Produces:**

```csharp
// VoicePlayback: the one way in which a voice becomes a sound source
public const float NearFull = 2;
public static VoicePlayback Create(string name, Transform parent, VoiceChannel channel, VoiceAudioBuffer buffer);
// VoiceSoundChecks: plays nothing; [BPVP-VOICE-SOUND] PASS checks=N
public static void Run();
```

- [ ] Move today's source out of `LanVoice.CreatePlayback` into `VoicePlayback.Create`, unchanged.
- [ ] Write `VoiceSoundChecks.Run`: Play mode in an empty scene, `AudioRenderer`, a 440 Hz sine with amplitude 0.5 through `VoicePlayback.Create`, the loudness (RMS) in each ear. Today's loudness is 0.354 in both ears.

| Voice | Asserts |
| --- | --- |
| Party, Radio, 40 m away | 0.34 to 0.37 in both ears |
| Proximity, Camera at 1 m and 2 m ahead | 0.34 to 0.37 in both ears |
| the same at 5 m | half of that, within a tenth |
| the same at 7.9 m, and at 9 m | below 0.01, and 0 |
| Proximity 4 m to the right, and to the left | above 0.3 in that ear and below 0.02 in the other |
| nothing queued, and no buffer | 0 |

- [ ] Run it: it fails, because today a voice at 5 m is as loud as at 1 m and has no direction.
- [ ] The source plays a clip of ones, and `OnAudioFilterRead` multiplies the voice into what Unity made of it, times 1.4142: Unity gives each ear 0.707 of a sound from the front. `VoiceAudioBuffer` stays unchanged. Each voice has a clip of its own and makes it again after a change of the sound device, because Unity then forgets every clip that was made in code. There is no limiter: a very loud voice exactly from the side can be cut off in one ear.
- [ ] Run it: `PASS`.

### Task 2: No radio on the new floor

**Files:** modify `Runtime/FloorCommunicationAsset.cs`, `Runtime/RoomLayout.cs`, `Runtime/VoiceInputPolicy.cs`, `Runtime/LanVoiceScope.cs`, `Runtime/LanVoiceInput.cs`, `Editor/NewFloorOneLayout.cs`, `Editor/FloorCommunicationAssetChecks.cs`, `Editor/VoiceScopeChecks.cs`, `Runtime/LayoutChoiceProbe.cs`; `Author` creates `Settings/NewFloorCommunication.asset` (sectors 1 to 3, one area each, no link).

**Produces:**

```csharp
// FloorCommunicationAsset: this many sectors, each with its own area, and no radio link at all
public bool TryGetNoRadioDefinition(int sectors, out FloorCommunicationDefinition definition);
// VoiceInputPolicy.Channel gets a last parameter: without a radio B does nothing and V still talks
bool radio = true
// LanVoice
public bool HasRadio { get; }
```

- [ ] `FloorCommunicationAssetChecks`: the no-radio shape passes `TryGetNoRadioDefinition(3)` and fails `TryGetSameSectorDefinition(3)`; the radio shape does the opposite; one link, a missing area and four sectors fail.
- [ ] `VoiceScopeChecks`: in Round scope without a radio, **B** alone gives `Unknown`, **B** and **V** together give `Proximity`; with a radio everything is as before; Party scope does not change.
- [ ] `NewFloorOneLayout.CheckLayout`: the new floor has its own asset with three sectors and no radio link.
- [ ] Run the room build: the three check sets fail to compile or fail.
- [ ] Write it. `RoomLayout.TryGetCommunication` accepts the new floor only with the no-radio shape. The voice panel names the radio only where there is one; in the lobby it says that the new Floor 1 has none.
- [ ] Run `NewFloorOneAssets.Author` and the room build: all checks pass.

### Task 3: The pipes' ends

**Files:** create `Runtime/StoneSetPipes.cs`, `Editor/NewFloorOnePipes.cs`; modify `Rules/StoneRules.cs`, `Runtime/StoneSetRooms.cs`, `Runtime/VoiceRoutingPolicy.cs`, `Editor/VoiceRoutingChecks.cs`, `Editor/NewFloorOneFit.cs`.

**Produces:**

```csharp
// StoneRules
public const float PipeHears = 8, PipeTalk = 1, PipeTalkStay = 1.25f, KnockSeconds = 0.35f;
// Runtime/StoneSetPipes.cs: the open ends of the two pipes. A voice goes into Fire and comes out of In; it goes into Out and
// comes out of Stone. (The rules assembly has a fixed list of types.)
public enum PipeMouth : byte { None, Fire, In, Out, Stone }
// StoneSet
public static PipeMouth ComesOut(PipeMouth into);                       // Fire: In, Out: Stone, otherwise None
public static PipeMouth OtherEnd(PipeMouth end);
public bool MouthAt(in StoneBoard board, PipeMouth end, out Vector3 at);   // false: no such end, or still in the wall
public PipeMouth TalksInto(Vector3 feet, PipeMouth now);                   // now: the end this body is at already
public PipeMouth ListensAt(in StoneBoard board, Vector3 feet);             // an end where a voice only comes out
public float Knocks(in StoneBoard board, PipeMouth end, Ray view, Vector3 feet, float slack);   // the distance, or -1
public StoneAim PipeAim(in StoneBoard board, Ray view, Vector3 feet, bool survivor);
// VoiceRoutingPolicy: everyone alive near the opening, in any sector
public static bool HearsPipe(VoiceParticipant sender, VoiceParticipant recipient, Vector3 mouth);
```

- [ ] `VoiceRoutingChecks`: a free survivor is heard by free and imprisoned survivors and by the free monster within 8 m of the mouth, across sectors and without a known sector, at 8 m and not at 8.01 m; not by themselves, an eliminated or an unknown player; a monster, a prisoner and an eliminated player are not heard; a position that is not a number is refused.
- [ ] `NewFloorOnePipes.CheckPipes`, called by the fit check: the eight mouths lie in the expected sectors (fire C; **In** and **Out** A; Lockers A, Pillar Ring A, Offices B, Boiler Plant B, Laundry C); a body has room 0.7 m before each and sees it; both ends of a pipe are more than 2 x 8 + 1.25 m apart for each of the five walls, so nobody hears both. A sweep of standing places around the fire and the colour wall: `TalksInto` begins exactly within 1.0 m and stays up to 1.25 m, never behind the wall, and never 1.2 m before the middle of the hearth or of the symbols. A sweep of looks: wherever a survivor is offered a knock (slack 0), the host accepts it with `Slack` from a body and an eye 0.1 m aside; the stone end of a board without a pipe is never offered; no look at a paper, the flames, a square or the exit is a knock.
- [ ] Run the room build: red, then write `StoneSetPipes.cs` and the validity of the three fixed ends, then green.

### Task 4: The voice through the pipes

**Files:** create `Runtime/LanVoicePipes.cs`, `Runtime/LanPlayerPipes.cs`, `Runtime/RoomStonePipes.cs`, `Runtime/NewFloorPipesProbe.cs`; modify `Runtime/LanVoice.cs`, `Runtime/VoiceRoutingPolicy.cs` (`VoiceChannel.Pipe`, appended), `Runtime/VoicePlayback.cs`, `Runtime/RoomStonePuzzle.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/LanSession.cs`, `Runtime/CctvLifecycleProbe.cs`, `Editor/VoiceSoundChecks.cs`, `Scripts/NewFloorRoundFixtureCommands.txt`, `Scripts/LayoutChoiceFixtureCommands.txt`.

**Produces:**

```csharp
// LanPlayer: the end this survivor stands at, worked out by the host in every step of the puzzle; only the host and the owner know
internal PipeMouth AtPipe { get; }
internal void SetAtPipeOnServer(PipeMouth end);
// RoomTestRun, every computer: an end that is open in a running round
internal bool TryGetPipeMouth(PipeMouth end, out Vector3 at);
// LanVoice: the second copy; true when somebody got it
private bool RoutePipe(ulong from, VoiceParticipant sender, uint sequence, byte[] pcm);
```

- [ ] `VoiceSoundChecks` gets the pipe: a 1000 Hz tone is at least as loud at 4 m as a nearby voice at 2 m, half at 6 m, below 0.02 at 7.9 m; a 100 Hz and a 6000 Hz tone keep less than a sixth of it; 3 m to the right it is in the right ear.
- [ ] Write the four-player steps below and see them fail.
- [ ] `Route` sends the direct copy and then the pipe's copy: channel `Pipe`, 679 bytes, with one byte for the end directly after the speaker's number. One frame costs one token and one sequence number. `ReceiveDown` tests each kind against its own length, asks the policy for `Proximity` when the frame says `Pipe`, wants Round scope, and drops the frame when the end is not open here. `Update` keeps the source at the opening and empties it when the end closes.
- [ ] `StepStonesOnServer` sets `AtPipe` for every player; a new place for the body, a new round and the loss of freedom clear it.
- [ ] Run `VoiceSoundChecks.Run`, the room build, `NewFloorRoundFixture.Run` and `LayoutChoiceFixture.Run`: `PASS`.

| Step | What it asserts, on every computer |
| --- | --- |
| `pipe-fire` | a survivor 2 m beside the fire's pipe talks: no voice comes out of a pipe. At the pipe: the three in the colour room hear it from **Pipe in**, the monster too, and nobody hears it directly; the source stands at the opening |
| `pipe-one-way` | a survivor talks at **Pipe in**: the two beside them hear it directly, the fire room hears nothing |
| `pipe-range` | 7.3 m from **Pipe in** in another sector it is heard; the monster 8.7 m away hears nothing |
| `pipe-forged` | a frame that a client sends as `Pipe`, and a late one from before the listener's own last change, reach nobody |
| `pipe-radio` | two survivors of one sector: the host lets no radio frame through, and their nearby voice works |
| `pipe-leave` | the speaker is moved away while they talk: no frame comes out of the pipe any more, and their nearby voice goes on |
| `pipe-watch` | an eliminated friend and a returned one at the open ends get no pipe voice; the eliminated one cannot talk into it |
| `pipe-blocked` | before the search a survivor talks into **Pipe out**: nobody gets a pipe voice, not even at the dealt wall; a frame for the stone end that comes too early is dropped without an error |
| `pipe-stone` | after the search the same words come out of that wall's pipe: the survivor and the monster there hear them; a survivor beside the speaker hears only the direct voice |
| `pipe-new-round` | a new round after one with the stone pipe out: **Pipe out** is blocked again |
| `pipe-caught` | a survivor is caught at the pipe while they talk: the pipe falls silent and their prisoner's voice goes nowhere |
| `pipe-host-talks` (layout list) | the host as a survivor talks into the fire's pipe, and a client as the monster hears it in the colour room |

- [ ] Planted faults, each seen to fail and taken out again. In `RoutePipe`: the far end from the deal instead of the board (`pipe-blocked`); the voice also goes back (`pipe-one-way`); the listener must stand in the end's sector (`pipe-range`). In `Update`: the source moves to the speaker (`pipe-fire`).

### Task 5: What the survivor reads

**Files:** modify `Runtime/LanVoicePipes.cs`, `Runtime/LanVoiceInput.cs`, `Runtime/NewFloorPipesProbe.cs`; test: `Editor/VoicePanelChecks.cs`.

**Produces:** `VoicePanelText.TalkLine(PipeMouth at, bool open, bool microphone, bool talks, bool radioAsked, bool free) : string`, or null for no line, and `VoicePanelText.Prisoner(bool radio)`.

- [ ] `VoicePanelChecks` pins every case in a table: at an open pipe "You talk into the pipe." while **V** is held, "Hold V to talk into the pipe." when the microphone is on, "Your microphone is off. Press Esc and click Enable microphone, then V talks into the pipe." when it is off; at a blocked one "The pipe is blocked. Its other end is still in the wall."; **V** at an end where a voice only comes out "This pipe does not carry your voice back. Knock on it to answer."; **B** where there is no radio "No radio on this floor. Talk nearby or through the pipes.", for a prisoner "No radio on this floor."; otherwise nothing. Changed after the review: at the symbols the line names the left or the right pipe, because a player there can look at one and stand nearer to the other.
- [ ] The line has its own box under the E line, between the two panels, as tall as its text. It is not a `StoneAim` line, because that would keep **E** from the gates. The voice panel says "Nearby and into the pipe" while that is true.
- [ ] `pipe-fire`, `pipe-blocked` and `pipe-leave` also read the line on the speaker's computer and see none on the others'.

### Task 6: The knock

**Files:** create `Runtime/StonePipesView.cs`; modify `Runtime/LanPlayerPipes.cs`, `Runtime/RoomStonePipes.cs`, `Runtime/RoomStonePuzzle.cs`, `Runtime/LanPlayer.cs`, `Runtime/LanPlayerStone.cs`, `Runtime/LanPlayerGate.cs`, `Runtime/LanPlayerInteraction.cs`, `Runtime/ChaseSounds.cs`, `Runtime/StoneSet.cs`/`StoneSetRooms.cs` (`Fist`), `Editor/FloorOneDraftPuzzleRooms.cs` (`BuildFist`), `Editor/NewFloorOneAssets.cs`, `Editor/NewFloorOneClues.cs`, `Runtime/NewFloorPipesProbe.cs`, both command lists.

**Produces:**

```csharp
// RoomTestRun: the host rings it for everyone alive near either end, when this player can knock there now
internal void KnockOnServer(LanPlayer player, PipeMouth end, Ray view);
// StonePipesView: the own fist, the shaking metal and the ring, on one computer
public void Knock(PipeMouth end);  public void Ring(PipeMouth end);  public void Speak(PipeMouth end);
public void Show(in StoneBoard board, float dt, Pose view, bool ownHands, bool monster);  public void Dispose();
public static AudioSource RingSource(Transform parent, Vector3 at);          // also measured by VoiceSoundChecks
// VoiceRoutingPolicy: the listener's half of HearsPipe, for a ring
public static bool HearsAtPipe(VoiceParticipant listener, Vector3 mouth);
```

- [ ] What it looks and sounds like: the own left fist comes from below the picture, goes to the side of the pipe's rim and back in 0.35 s, starting with the press; the monster's is dark. It does not show while the paper map is up. The ring of the own knock waits until the fist is at the metal. The metal of the ringing ends shakes for a moment. The ring is a short metal sound made in code, loud up to 3 m and silent at 8 m. While a voice comes out of an end, that end trembles a little.
- [ ] The line: "Press E to knock on the pipe", and at the two listening ends also "Voices come out here." A survivor more than 1 m from the blocked **Pipe out** also reads "Its other end is still in the wall."; the monster never does. The pipe itself wins over the stone wall's line, but not while the hands are at the sheet. A survivor who carries something can knock. The line of a pipe keeps **E** from a gate behind it, and the press that knocked lifts no gate and starts no act until **E** is up.
- [ ] Write the steps below and see them fail; then write the code; then `Save`, `Author`, the room build and the fixtures.

| Step | What it asserts, on every computer |
| --- | --- |
| `knock-rings` | a survivor knocks at the fire: it rings there and out of **Pipe in**, also for a friend 7.3 m away in another sector, and not for the monster 8.7 m away; only the ringing metal moves and only the knocker sees a fist; the same press lifts no gate, a new one does, and hands at a gate do not knock |
| `knock-cannot` | a knock from 2 m away, one with the look beside the pipe, one for an end across the map and one for no end ring nowhere; ten in one moment ring twice |
| `knock-monster` | the monster knocks at **Pipe in**, and the friend at the fire hears it |
| `knock-blocked` | at **Pipe out** before the search it rings only there; a knock where the pipe will come out rings nowhere, and a ring from there that comes too early is dropped |
| `knock-stone` | after the search a knock rings at both ends of the second pipe, from either side |
| `knock-carrier` | a survivor with the rolled sheet knocks, and the press lays no sheet down |
| `knock-prisoner` | a prisoner knocks on nothing and hears a friend's knock |
| `knock-watch` | an eliminated friend and a returned one hear no ring and cannot knock |
| `stone-two-hands`, `stone-curse` | hands at the sheet and a cursed hand cannot knock; a friend's good hand beside them can |
| `knock-client-monster` (layout list) | a client as the monster knocks in the colour room, and the host at the fire hears it |

- [ ] `VoiceSoundChecks` measures the ring: as loud as its clip up to 3 m, half at 5.5 m, nothing at 9 m, from its side, and after a change of the sound device, a footstep too. `ChaseSounds` had the same fault as the voices there.
- [ ] `NewFloorOneAssets.ClueViews` also saves pictures of a fist at a pipe, for a survivor and for the monster. Look at them.

### Task 7: A friend at the other end, for a try alone

**Files:** modify `Runtime/RoomHostJump.cs`, `Runtime/NewFloorPipesProbe.cs`.

- [ ] Clients have no jump keys. The host's test key **L** puts the host and the first other free survivor before the two ends of a pipe, 0.7 m from the opening, and turns both to it. Each press goes on: the host at the fire, at the left pipe of the symbols, at the right one, at the stone wall. The note says who went where, and that a pipe is still in the wall. A friend's own computer turns their view when their body has jumped there; no message is sent. It cannot turn to a stone wall's pipe that is not out, because only the host knows that place.
- [ ] The host's window also says who heard the last knock, because four windows on one computer ring together. Changed after the review: only after **L**, because in a real round the host can be the monster, and nothing of it stays in the next round.
- [ ] Test: `pipe-friend` in the round's list, before the search. Two short lists also ran it after the search.

### Task 8: The older clue list, the whole suite, a review, a try by hand and the notes

- [ ] The older Windows list `-ClueBinding` fails since part 2: its steps also start with `clue-`, and part 2's steps catch them. Seen red on 2026-12-24 (43 commands, first step). `StepNewFloorClues` leaves `clue-default`, `clue-rename`, `clue-retained`, `clue-camera…` and `clue-spectate-…` alone; run the list again: green.
- [ ] Run the five older voice lists again (VoiceContinuity 50, SameSectorRadio 53, PartyVoice 51, VoiceBounds 79, SecurityAccess 32 commands). They passed before this part.
- [ ] Run on the Mac, one at a time: `NewFloorRoundFixture.Run`, `LayoutChoiceFixture.Run`, `JourneyProgressionFixture.Run`, `ChaseFixture.Run`, `LocalPvpClientChecks.RunSmoke`, `VoiceSoundChecks.Run`, `FloorOneDraftChecks.Quick`, `FloorOneDraftChecks.Walk` (with graphics), `NewFloorOneAssets.CheckDarkness`. Then the pipe and knock steps three times with simulated delay and loss.
- [ ] A fresh reviewer reads the change against this plan.
- [ ] Play it by hand in four windows of the built app and look at every window.
- [ ] Update `CLAUDE.md`, `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/NewFloorPlan.md`, `Docs/GamePlan.md`, `Docs/StonePuzzlePlan.md`, `Docs/FloorOneTestGuide.md` (how Bora tries part 3), the voice guides, the guides that name the build, and `Docs/Verification/NewFloorEvidence.txt`.
- [ ] Pending, never marked passed without Bora: Bora's try of part 3; listening to nearby voice, the pipe and the knock with a microphone and headphones; the Windows checks for v79, with the voice fixtures and the two suites that play a tone.

## Where the work stands (2026-12-24)

All eight tasks are done on the Mac.

- The whole Mac suite passes on the final build (round test 131 commands, layout choice 28, fit check 1021, sound check 40). The pipe and knock steps also pass three times with simulated delay and packet loss. Thirteen planted faults were seen to fail.
- The fresh review found eight faults, three of them important. All are fixed. The [evidence](Verification/NewFloorEvidence.txt) names each one with its failing test.
- Left as it is, for the next change of the code:
  - With the paper map and a carried thing the host's panel is 6 to 35 pixels too tall in a 600-high window.
  - `floor-start` checks that a new round forgets the answer of **P**. In the round's list the key **L** takes the answer away earlier (`pipe-friend`), so only a short list without **L** can see that fault. `pipe-friend` should switch the answer on again at its end.
  - The comment above `KnockOnServer` in `RoomStonePipes.cs` says that **L** tells who knocked. **L** tells who heard it.
  - In a new round the test key **8** goes on with the next camera. It does not begin again with the first one (`ForgetHostJumps`).
- Pending: Bora's try with a microphone and headphones, and the Windows checks.

## Not in this part

- A fist or an arm on another player's body when they knock, and the ring for a spectator.
- Muffling by walls and closed gates: a voice counts by its distance only, as today.
- Sounds of the fire, better animations (decision 127), and what Station 2 is for.
- Pipes or knocking on other floors.

[New floor plan](NewFloorPlan.md) · [Part 2](NewFloorCluesBuildPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [Verification](Verification/NewFloorEvidence.txt)
