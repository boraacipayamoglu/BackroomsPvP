# New Floor 1 in the game: build plan for the things to find

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** in a four-player round on the new Floor 1, survivors find energy drinks, bandages, wedges and one stun gun, carry one of them at the belt, and use it with their hands. The host chooses in the lobby how fast the monster walks.

**Architecture:** the host deals the finds with random bits of their own and publishes one `FindBoard`: where each find lies, at whose belt it hangs, or in which gate it sits. A press of **E** takes a find, as it takes a gate key. The left mouse button uses it. Drinking and bandaging are one held act of the survivor (`LanPlayerFinds.cs`). The wedge is three more actions of a gate (`GateMotion`), and the stun gun is one shot: the shooter's computer says what it saw, and the host looks up when that was and checks the shot at that moment. The numbers live in `Rules/FindRules.cs`.

**Tech stack:** Unity 6000.6.6f1, URP 17.6.0, Netcode for GameObjects 2.13.3. Checks run in Unity batch mode on the Mac.

**Spec:** [Decision 137](Decisions.md) (Bora's answers of 2026-12-25), decisions 099, 131, 133, 134 and 136, "Things to find" in [FloorOneMapPlan.md](FloorOneMapPlan.md), and [NewFloorPlan.md](NewFloorPlan.md), step 5.

The work has five parts, one find at a time. Each part ends with a build that can be played: **NEW-FLOOR-DRINK-v83**, **NEW-FLOOR-BANDAGE-v84**, **NEW-FLOOR-WEDGE-v85**, **NEW-FLOOR-STUN-v86**, **NEW-FLOOR-SPEED-v87**.

## Global constraints

Bora's rules (decision 137):

- **Carrying:** one find at the belt, besides the one thing in the hands and the gate keys. Everyone sees it there, the monster too. To take another one the survivor swaps, and the old one stays on the floor.
- **Wedge:** it jams a closed gate. A survivor pushes it into the gate's rail and knocks it in with the fist, and the monster can hear that. Nobody lifts the gate until a survivor pulls the wedge out. The monster breaks the wedge with three loud punches in 4 seconds, and the gate stays whole.
- **Bandage:** 5 seconds around your own arm, 2.5 seconds when a friend does it. Hands wind it while the button is held. Letting go early means starting again.
- **Monster speed:** 4.8 m/s, or 5.0 m/s when the host chooses it in the lobby before a round.

From decision 099:

- **Energy drink:** it refills the sprint bar once. It does not raise the speed.
- **Stun gun:** one on the floor, in one of four places. One shot at close range stops the monster for about 3 seconds. A miss wastes it.

Claude's rulings, for Bora to change:

Where they lie:

- Each round has 12 finds: 4 energy drinks, 4 bandages, 3 wedges and the stun gun. Each round puts them in new places, as it does with the gate keys.
- They lie in the item places of the drawing that the round leaves free: of the 15 places of the puzzle's things and the keys six are taken, and the drawing has four more (two in Supplies, one in the Sump, one in the Coal Bunker). The Battery Locker, one of the stun gun's four places, is a place for the other finds too when the gun lies elsewhere. So 11 finds lie in 13 or 14 free places.
- The three nooks behind locked gates (Sump, Coal Bunker, Battery Locker) always hold a find, and never an energy drink, which is the weakest one: a gate key spent there is never spent for nothing.
- Only survivors take finds. The monster sees them and can do nothing to them.

Carrying and using:

- **E** takes a find. With one at the belt already, the two change places. Two finds of the same kind do not change.
- **Left mouse button** uses the find at the belt. The button has no other use for a survivor in a round. A click that only captures the mouse uses nothing.
- **G** lays down what the hands carry, as today. With empty hands it lays down the find, so that a friend can have it.
- A find falls on the spot when its carrier is caught, is eliminated or leaves. Things that fall or are laid down on one spot lie beside each other.
- What the hands do shows in the row of **E**. News about a find and the line about a hurt friend have a row of their own under it.
- A cursed hand takes no find and uses none, as with every other thing of the hands. A find may be used while the hands carry a thing of the puzzle. That thing leaves only the own picture meanwhile; at the body everybody still sees it. The paper map goes down.
- Hands that use a find do nothing else: **E** and **G** do nothing until they are free. Hands at a gate, at the puzzle or at a friend in Holding use no find.
- One press is one use. A press that was refused, stopped or finished starts nothing more until the button is up.
- A used drink, a used bandage, a broken wedge and the empty stun gun are gone.

Energy drink:

- The hand brings the can from the belt to the mouth and tips it. 1.5 seconds, held. Then the bar is full, also for a survivor who was out of breath, and a held **Shift** sprints at once.
- Meanwhile the survivor walks, but does not sprint or jump. Let go early, the can is back at the belt and still full.
- With a full bar the can stays shut.
- The can is heard within 6 m, like a crouched step.

Bandage:

- It heals an injury: the next hit injures again instead of catching. The number of captures stays.
- The left arm comes up and the right hand winds the roll around it. For a friend both hands wind it around the friend's arm. Both stand still for it, because an arm that is being wound is held: a step of the friend ends it. A pair cannot heal while it walks away from a monster that stands for its 2 seconds.
- With an injured friend within 2.5 m in view the bandage is for the friend; else it is for the own arm. The person whom it is for stays the same until the end.
- With the own arm the survivor moves at most 1.5 m/s, without sprint and jump.
- A hit stops it. The bandage is not used up.
- With a bandage at the belt the look at an injured friend says so. Without one nothing on the screen tells it: friends say it by voice.
- Winding is heard within 6 m.

Wedge:

- It goes into every closed gate that is not locked or broken, from both sides, with the hand at the rail (within 1.5 m, as at a lock box). 1.5 seconds, held: the hand pushes the wedge between the bars and the rail, and the fist hits it three times. Each blow is heard within 12 m.
- The wedge sticks out on both sides. A survivor on either side pulls it out in 1 second with **E**. It hangs at the belt again, or lies at the feet when the belt has another find. A cursed hand pulls it out in 2 seconds, as it lifts a gate at half speed; the wedge then lies at the feet, because a cursed hand takes nothing.
- It holds until somebody pulls it out or the monster breaks it. It does not fall out by itself.
- The monster's punches at a wedge are those at a locked gate: after 1.0, 2.2 and 3.4 s, heard within 25 m, and at 4.0 s the wedge breaks. The punches stay in the wedge wherever it goes, and everyone sees how splintered it is; a stopped break goes on from the last punch. The same hold of **E** goes on into the lift.
- The first hand at a gate keeps it, as today. When a gate is free and several hold **E** on it, the monster comes first. So two survivors who take turns do not keep it out. This counts for every gate.
- The line at the gate says what holds it and what **E** does.
- Two wedges can shut a station or the Laundry and three can shut Holding or Security, also for friends. That stays: the monster needs 5 seconds for each one, survivors pull them out in 1, and there are three wedges.

Stun gun:

- With the left mouse button held the hand brings the gun up (0.25 seconds), and everyone sees it raised. Letting go fires. A short click fires when the gun is up. **E** or **Esc** lowers it without a shot. A hit lowers it too: the screen says so, and the next press raises it again.
- The shot goes up to 4 m. The bolt stops at the first wall, closed gate or body. A friend in the line takes the bolt without harm, a prisoner in Holding too, and the shot is gone.
- What the shooter sees counts: the host checks the shot against where everybody stood in the shooter's picture, at most 0.6 seconds ago. The aim forgives 0.35 m beside the monster's body, but not through a wall or closed bars.
- The monster stands still for 3 seconds from the shot. It does not walk, hit, lunge, lift, punch or knock. It can look around. A longer stop that already runs stays longer; stops do not add up.
- A lunge in its warning or its dash ends, and its 8 seconds of rest begin. A gate in the monster's hand falls.
- Everyone sees the sparks on the monster. Its own screen flickers and counts the seconds. The shot is heard within 25 m.

Monster speed:

- One choice for every kind of round that the host starts from the lobby. Every player sees it in the lobby. It stays for the next round until the host changes it, and a new session begins with 4.8.
- All other numbers of the chase stay as they are.

As in the steps before:

- Missing or invalid authored data stops the room build and the round.
- Probes and test keys are compiled only under `#if UNITY_EDITOR || DEBUG`. The four-player test windows make no sound.
- Batch runs need Unity closed. No script loops without an end.
- No package changes. No commits unless Bora asks. Docs are UTF-8 with LF. Windows checks are recorded as pending on Windows.

## Review focus

1. **Two people in the same moment.** Two survivors press **E** on one find; a friend is healed in the moment of a hit; the monster lifts while the wedge goes in; the puller is caught at 0.9 s. One of them gets it, and nothing is used twice, doubled or lost. Tests: `find-two-hands`, `bandage-hit`, `wedge-rival`, `wedge-caught`.
2. **Used for nothing.** A drink with a full bar, a bandage on a healthy arm, a wedge at an open gate, a click that only captures the mouse, a shot in the moment of an injury. The find is still there. Tests: `drink-cannot`, `bandage-cannot`, `wedge-cannot`, `stun-cannot`.
3. **Who comes late or comes back.** A returning spectator sees the finds, the wedges and a stunned monster as they are, without old sounds. Test: `find-return`.
4. **A bad network.** Packets come late or twice. One hold drinks one can, one press fires one shot, and a shot aimed at the picture of the monster hits it. Tests: every step again with simulated delay and loss, `stun-lag`.
5. **A safe place.** A survivor behind a wedged gate, or one who wedges the gate again and again before the monster. Tests: `wedge-again`, and `CheckFinds` (from every room behind one gate the monster gets in).

---

## Part 1: finds at the belt, and the energy drink (NEW-FLOOR-DRINK-v83)

### Task 1: The rules and the deal

**Files:** create `Rules/FindRules.cs`, `Rules/FindDeal.cs`, `Editor/FindChecks.cs`; modify `Editor/RulesAssemblyChecks.cs`, `Editor/RoomPrototypeBuilder.cs`.

```csharp
public enum FindKind : byte { None, Drink, Bandage, Wedge, StunGun }
public static class FindRules
{
    public const int MaxFinds = 12;
    public static int Dealt(FindKind kind);          // how many of a kind lie on the floor; 0 for a kind that is not built yet
    public static int Total { get; }
    public static FindKind KindOf(int find);         // the finds of a kind follow each other
    public const float DrinkSeconds = 1.5f, QuietMetres = 6;
}
public static class FindDeal
{
    public static bool Fits(int finds, int weak, int places, int[] sure, int spots, int taken, int[] guns);
    // One place for each find. weak: the first ones, which lie in no sure place. sure: these places always hold one. taken: these hold
    // something else. guns: for each place of the gun the find place that it is too, or -1.
    public static int[] Create(ulong seed, int finds, int weak, int places, int[] sure, int[] taken, int[] guns, out int gun);
}
```

- [ ] `FindChecks`: over 4,000 seeds and many sets of taken places: every find has a place of its own, none is taken, the sure places always hold one, every free place and every kind meet in some deal, the gun lies in each of its four places, the same seed gives the same deal, and wrong input is refused before a round.

### Task 2: The saved floor has the finds' places and pieces

**Files:** create `Runtime/FindSet.cs`, `Editor/FloorOneDraftFinds.cs`, `Editor/NewFloorOneFinds.cs` (fit checks and pictures); modify `Editor/FloorOneDraft.cs`, `Runtime/JourneyFloorLayout.cs`, `Editor/NewFloorOneAssets.cs`, `Editor/NewFloorOneLayout.cs`, `Editor/NewFloorOneFit.cs`.

```csharp
public sealed class FindSet : MonoBehaviour
{
    public Transform[] Pieces;                       // one model for each kind, hidden and without a collider
    public Vector3[] Places; public string[] PlaceNames;       // first the places of StoneSet.Spots, then the four of the finds alone
    public int[] Sure;                               // the places behind locked gates
    public Vector3[] GunPlaces; public string[] GunPlaceNames;
    public bool IsValid { get; }
    public Vector3 Place(int place); public string NameOf(int place);
}
// JourneyFloorLayout
public FindSet Finds;
```

- [ ] `CheckFinds`: the places are the drawn ones; each is reached by a free body from the start (the sure ones and the Battery Locker with their gate open); a find is taken from every free side at 0.9 m and not from 2.2 m; a copy without a piece or a place is not valid. No drawn item place is without a use.
- [ ] `Same` compares the set, and `CheckLayout` requires it.
- [ ] Pictures: each piece on the floor in a lit and a dark room, at a friend's belt from three sides, and the hand with the can.

### Task 3: Take, swap, lay down and drop

**Files:** create `Runtime/RoomFinds.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/FindView.cs`, `Runtime/NewFloorFindsProbe.cs`, `Scripts/NewFloorFindsFixtureCommands.txt`; modify `Runtime/StoneSet.cs` (`StoneAim.Find`), `Runtime/LanPlayerStone.cs`, `Runtime/RoomGateKeys.cs`, `Runtime/RoomFloorMap.cs`, `Runtime/RoomRoundLifecycle.cs`, `Runtime/RoomTestRun.cs`, `Runtime/RoomStoneClues.cs`, `Runtime/RoomHostJump.cs`, `Runtime/CctvLifecycleProbe.cs`, `Editor/CommandListFixture.cs`, `Scripts/Test-CctvLifecycle.ps1`.

```csharp
public struct Find { public FindKind Kind; public FindAt At; public ulong Carrier; public byte Gate, Hits; public Vector3 Place; }   // At: Gone, Floor, Belt, Gate
public struct FindBoard { public bool Active; public Find this[int find]; public int Of(ulong client); }                           // Of: the find at this belt, or -1
internal bool TakeFindOnServer(LanPlayer player, int find, Ray view);
internal void PutFindDownOnServer(LanPlayer player);
private bool DropFindOnServer(ulong owner, Vector3 feet, ref int side);
```

- [ ] **E** takes the thing whose middle the look passes nearest, among the puzzle's things, the keys and the finds.
- [ ] A caught survivor's sheet, four keys, find and map lie apart from each other.
- [ ] The host's test key **J** jumps to the next find that lies somewhere.

| Step | What it asserts, on every computer |
| --- | --- |
| `find-deal` | every find lies where the seed says; none with the glasses, the sheet or a key; the locked nooks hold one |
| `find-take` | a press of **E** takes it: gone from the floor, at the belt for everyone else, a line on the own screen |
| `find-cannot` | the monster, a cursed hand, a take from 2.2 m, one with a wrong look, one of a find at a belt and one of a find that does not exist take nothing |
| `find-two-hands` | two survivors press on one find: one gets it |
| `find-swap` | with one at the belt the two change places; two of a kind do not |
| `find-put` | **G** lays down the thing in the hands first, then the find; a friend takes it |
| `find-drop` | a caught survivor's things lie apart; a leaver's too |
| `find-return` | a spectator who comes back sees the finds as they are |
| `find-jump` | **J** |
| `find-new-round` | the next round is dealt from other seeds: all finds lie in new places, no use goes on, and a button held over the end of the round uses nothing |
| `find-client-monster`, `find-old` (layout list) | a client as the monster takes nothing; today's floors have no finds |

### Task 4: Drinking

**Files:** modify `Runtime/LanPlayer.cs`, `Runtime/LanPlayerChase.cs`, `Runtime/LanPlayerBody.cs`, `Runtime/LanPlayerRun.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/FindView.cs`, `Runtime/ChaseSounds.cs`, `Editor/ChaseChecks.cs`, `Editor/VoiceSoundChecks.cs`; create `Runtime/RoomFindSounds.cs`.

```csharp
public struct FindUse { public FindKind Kind; public ulong For; public double Began; }     // everyone sees the hands at work
internal bool RefillStaminaOnServer();
```

- [ ] The left mouse button goes to the host in the input packet, in a free bit of the gate's byte. A changed or repeated packet drinks nothing twice.

| Step | What it asserts |
| --- | --- |
| `drink-full` | with a full bar the can stays shut, and the line says so; the button stays down, the survivor sprints: the can stays shut |
| `drink-stop` | let go after 1 second: the can is still full and starts again at 0 |
| `drink` | after 1.5 s the bar is full, the can is gone, and a held **Shift** sprints at once at the same speed as before; no sprint and no jump while drinking |
| `drink-cannot` | not with a cursed hand, at a gate, at the sheet, in the Security seat or as the monster |
| `drink-hit` | a hit stops it, and the can is still at the belt |
| `drink-heard` | heard within 6 m and nowhere else; everybody who sees the drinker sees the can at the mouth |
| `drink-busy` | during a drink **E** at a gate, a key and another find, a knock and **G** do nothing, also from a changed client; the find is there exactly once |
| `drink-carry` | with the glasses on and the paper map up: the map goes down for the drink, the glasses stay |
| `drink-replay` | the same packet four times and one too late: one can |
| `drink-host` (layout list) | the host as a survivor takes, drinks and is hit by a client monster in the middle of it: the can stays full |

- [ ] Planted faults, the list with delay and loss, the round, moving, layout, journey and chase lists.

---

## Part 2: the bandage (NEW-FLOOR-BANDAGE-v84)

### Task 5: Healing

**Files:** modify `Runtime/SurvivorState.cs`, `Runtime/LanPlayerLife.cs`, `Runtime/LanPlayerFinds.cs`, `Runtime/FindView.cs`, `Rules/FindRules.cs`, `Editor/CaptureChecks.cs`, `Editor/FloorOneDraftFinds.cs`, `Runtime/NewFloorFindsProbe.cs`.

```csharp
public SurvivorState Heal();                                             // SurvivorState: only from Injured
public const float BandageSeconds = 5, FriendBandageSeconds = 2.5f;      // FindRules
```

- [ ] The heal does not stop the healed player's feet, and no input of theirs is lost.

| Step | What it asserts |
| --- | --- |
| `bandage-own` | an injured survivor holds the button for 5 s: healthy, the bandage is gone, slow feet meanwhile; the next hit injures and stops the monster again |
| `bandage-friend` | 2.5 s for a friend who holds a gate up low meanwhile and keeps it; both screens say it |
| `bandage-stop` | let go at 4 s, the friend takes a step, or the friend leaves the game: nothing is used, and it starts again at 0 |
| `bandage-chase` | a hit, and the friend starts at once: the monster is there before the end |
| `bandage-cannot` | a healthy arm, a healthy friend, a captured friend, the monster, a friend behind a closed gate |
| `bandage-hit` | a hit on the one who winds stops it; a hit on the friend in the last step catches or heals, never both |
| `bandage-two` | two friends wind around the same arm: one bandage is used |

---

## Part 3: the wedge (NEW-FLOOR-WEDGE-v85)

### Task 6: A wedged gate

**Files:** modify `Rules/GateRules.cs`, `Editor/GateRulesChecks.cs`, `Runtime/FloorGateSet.cs`, `Runtime/RoomGates.cs`, `Runtime/LanPlayerGate.cs`, `Runtime/GateView.cs`, `Runtime/RoomGateSounds.cs`, `Runtime/ChaseSounds.cs`, `Runtime/FindView.cs`, `Runtime/NewFloorGatesProbe.cs`, `Runtime/NewFloorKeysProbe.cs`, `Editor/NewFloorOneFit.cs`, `Editor/NewFloorOneFinds.cs`, `Editor/FloorOneDraftFinds.cs`, `Runtime/NewFloorFindsProbe.cs`.

```csharp
public enum GateAction : byte { None, Lift, Tug, Fall, Unlock, Break, Low, WedgeIn, WedgeOut, WedgeBreak }
public const float WedgeSeconds = 1.5f, WedgeOutSeconds = 1; public static float BlowAt(int blow);    // 1, 2, 3 -> 0.7, 1.05, 1.4 s
// GateMotion gets: bool Wedged; byte WedgeHits, WedgeBlows
public GateAction BeginWedge();                                          // only at a closed, unlocked, whole gate without a wedge
public Vector3 WedgeAt(int gate); public bool WedgeInReach(int gate, Vector3 feet);          // FloorGateSet
```

- [ ] `GateRulesChecks`: the times, the three blows, nobody lifts a wedged gate, the monster's punches and the lift that follows, a stopped break, a pulled wedge.
- [ ] `CheckGates`: at every unlocked gate a survivor reaches the wedge's place from both sides with a free look.
- [ ] `CheckFinds`: wherever wedges stand, the monster reaches every room in the end; the longest delay is printed.

| Step | What it asserts |
| --- | --- |
| `wedge-in` | 1.5 s; three blows heard within 12 m; the wedge is gone from the belt and stands in the rail on every computer |
| `wedge-holds` | neither side lifts the gate |
| `wedge-out` | pulled out from the other side in 1 s; at the belt, or at the feet of one whose belt is full |
| `wedge-cannot` | an open gate, one held low, a falling, locked, broken or wedged one, the middle of a wide gate out of reach, a cursed hand |
| `wedge-stop` | let go at 1.2 s: the wedge is at the belt, and the gate lifts as before |
| `wedge-rival` | the monster holds **E** while the wedge goes in: the wedge gets in, then the punches begin |
| `wedge-break` | punches at 1.0, 2.2 and 3.4 s heard within 25 m, broken at 4.0 s, the bars straight, then the same hold lifts the gate |
| `wedge-again` | the survivor cannot take the gate back between the break and the lift; a new wedge in the same gate holds the full 4 s, and one with two punches breaks at another gate after the third |
| `wedge-turns` | two survivors take turns at pulling with the monster at the gate: its first punch lands within 2 s |
| `wedge-wait` | a survivor with a second wedge waits while a friend knocks one in, and then reads that the gate has one; the first punch into a fresh wedge comes after 1.0 s |
| `wedge-return` | who comes back sees the wedge in the rail, without old blows |
| `wedge-client-monster` (layout list) | the host wedges, a client monster breaks the wedge and lifts with one hold |
| `wedge-client-rival` (layout list) | a client as the monster and a survivor press at a free gate in the same step: the monster gets it |
| `wedge-caught` | a survivor who is caught at 0.9 s of pulling: the wedge stays in the gate |

---

## Part 4: the stun gun (NEW-FLOOR-STUN-v86)

### Task 7: One shot

**Files:** create `Runtime/LanPlayerStun.cs`; modify `Rules/FindRules.cs`, `Runtime/ChaseLunge.cs`, `Runtime/LanPlayerChase.cs`, `Runtime/RoomChase.cs`, `Runtime/RoomStonePipes.cs`, `Runtime/AttackGeometry.cs`, `Editor/AttackGeometryChecks.cs`, `Editor/ChaseChecks.cs`, `Runtime/FindView.cs`, `Runtime/RoomFindSounds.cs`, `Runtime/ChaseSounds.cs`, `Editor/FloorOneDraftFinds.cs`, `Runtime/NewFloorFindsProbe.cs`.

```csharp
public const float RaiseSeconds = 0.25f, ShotMetres = 4, ShotSlack = 0.35f, StunSeconds = 3, ShotHeardMetres = 25, PastSeconds = 0.6f;     // FindRules
public static bool InBolt(Ray view, Vector3 low, Vector3 high, float radius, float slack, float reach, out Vector3 on);   // AttackGeometry
internal void StunOnServer(float seconds);                               // LanPlayer, the monster; replicates until when
```

| Step | What it asserts |
| --- | --- |
| `stun-hit` | from 3.5 m, with the button held first and then let go: 3 s without a step, a hit, a lunge, a gate or a knock; it can look around; sparks on every computer; then everything works again at once, also for who kept clicking |
| `stun-miss` | 1.5 m beside the monster, or from 4.8 m: nothing happens to it, and the gun is gone |
| `stun-wall` | a wall, a closed gate, a friend and the edge of a doorway before the monster take the bolt |
| `stun-lunge` | a lunge in its warning and one in its dash end; the rest of 8 s begins |
| `stun-gate` | the gate in the monster's hand falls |
| `stun-stop` | in a 2 s stop the longer end counts |
| `stun-cannot` | a cursed hand, hands at a gate, **E** while it is raised, the moment of an injury; the find is still there |
| `stun-lag` (also with delay and loss) | a client who strafes aims at the picture of a monster that crosses at 4.8 m/s and hits it; 1.2 m beside the picture it misses |
| `stun-raw` | a changed client that names another eye or another place of the monster misses; one that fires in every frame gets one shot, and not before the gun is up |
| `stun-down` | a hit, or half a second without a packet, takes the gun down on the shooter's own screen too, with a line; letting go fires nothing, and the next press works |
| `stun-return` | who comes back sees the monster stunned, without an old shot |
| `stun-client-monster` (layout list) | a client as the monster is stunned by the host and sees it |

---

## Part 5: the monster's speed (NEW-FLOOR-SPEED-v87)

### Task 8: The host's choice

**Files:** modify `Runtime/ChaseTuning.cs`, `Runtime/ChaseSettings.cs`, `Settings/ChaseSettings.asset`, `Runtime/PvpLobbyState.cs`, `Runtime/RoomPvpLobby.cs`, `Runtime/RoomChase.cs`, `Runtime/LanPlayerChase.cs`, `Runtime/LanPlayerFootsteps.cs`, `Editor/ChaseChecks.cs`, `Editor/PvpLobbyChecks.cs`.

```csharp
public float FastMonsterWalk;                                            // ChaseTuning: 5.0
public bool FastMonster;                                                 // PvpLobbyState
internal float MonsterWalk { get; }                                      // RoomTestRun: the monster's walking speed in this round, for every reader
```

- [ ] The lobby has one more line for the host, **Monster speed: 4.8 m/s**, and a click changes it to 5.0. The others read it. The panel still fits with four players and a result.

| Step | What it asserts |
| --- | --- |
| `speed-choice` | only the host changes it; every computer shows it |
| `speed-fast` | the monster walks 5.0 m/s (4.95 to 5.05), backwards 3.0; survivors as before; every computer uses the longer stride for its steps |
| `speed-stays` | the next round keeps the choice; back to 4.8 it walks 4.75 to 4.85 |
| `speed-journey` (layout list), `speed-second-floor` (journey list) | the choice counts on today's floors, and goes along to the second floor |
| `speed-new-session` (layout list) | a new session begins with 4.8 |

### Task 9: The whole suite, a review, a try by hand and the notes

- [ ] Run on the Mac: the six four-player lists, `LocalPvpClientChecks.RunSmoke`, `VoiceSoundChecks.Run`, `FloorOneDraftChecks.Quick` and `Walk`, `NewFloorOneAssets.CheckDarkness`, both build flavors, the older voice lists and the input order list.
- [ ] A fresh review reads the change against this plan.
- [ ] Play it by hand in four windows of the built app and look at every window.
- [ ] Update `CLAUDE.md`, `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/NewFloorPlan.md`, `Docs/GamePlan.md`, `Docs/FloorOneMapPlan.md`, `Docs/FloorOneTestGuide.md`, `Docs/ChaseTestGuide.md`, `.claude/skills/verify/SKILL.md`, the guides that name the build, and `Docs/Verification/NewFloorEvidence.txt`.
- [ ] Pending, never marked passed without Bora: Bora's try of each find and of both speeds, and the Windows checks for v83 to v87.

## Not in this step

- Finds in the walk-alone test floor: its things still do nothing.
- Finds on today's floors, and what becomes of them in the elevator (step 6).
- A mark on an injured body that friends or the monster can see.
- Arms and hands on other players' bodies, and better animations (decision 127).
- The choice between 4.8 and 5.0 m/s: Bora makes it after an evening with friends.

[New floor plan](NewFloorPlan.md) · [Moving](NewFloorMovingBuildPlan.md) · [Map plan](FloorOneMapPlan.md) · [Decisions](Decisions.md) · [Verification](Verification/NewFloorEvidence.txt)
