using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // Locked gates and gate keys on the new Floor 1 (Docs/NewFloorMovingBuildPlan.md, part 1; decision 136), in a test of its own
    // (Scripts/NewFloorMovingFixtureCommands.txt). Every computer deals from the same seeds, so each window knows where the host
    // laid the keys. The host is the monster. First round: client 2 opens a gate with a key, clients 1 and 3 press E on the same
    // key, and client 1 is caught with the hand at a lock. Second round: the monster punches a gate open, client 1 is caught with
    // two keys, and client 3 leaves with one. Nothing is heard: the test windows count the sounds.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const ulong KeySeed = 20261225;
        private const int FirstLock = 20, CurseLock = 21, CaughtLock = 22, PunchLock = 24;
        private const string TakeKeyLine = "Press E to take the gate key", TurnLine = "A locked gate.\nHold E: turn a gate key in the lock";
        private int stoneSeed = StoneSeed; private ulong keySeed = KeySeed;      // what the next round is dealt from
        private int keyStage, keyOwner;      // how far this computer is in a step; who got the key that two pressed E for
        private int keyPress;                // the presses of the host's test key K
        private double keyAt, keyMark, keyOpen;
        private float keyMost, keyNear, handNear, fistNear;
        private bool handSeen, turnSeen, lineSeen;
        private Vector3 keyFrom;
        private Vector3 keyStood;            // where client 3 stood before leaving
        private GateKeyBoard keysBefore;
        private readonly int[] gateSoundsBefore = new int[8];

        private void MarkGateSounds() { for (int i = 0; i < gateSoundsBefore.Length; i++) gateSoundsBefore[i] = Run.GateSounds((GateSound)i); }

        // Since the mark this computer has heard each of these so often, and nothing else of a gate.
        private void RequireGateSounds(string what, params (GateSound Sound, int Times)[] heard)
        {
            for (int i = 0; i < gateSoundsBefore.Length; i++)
            {
                int got = Run.GateSounds((GateSound)i) - gateSoundsBefore[i], wanted = 0;
                foreach (var one in heard) if ((int)one.Sound == i) wanted = one.Times;
                Require(got == wanted, what + ": this computer heard " + (GateSound)i + " " + got + " times, not " + wanted);
            }
        }

        // This computer shows the four keys where the board has them: on the floor, in a lock, at the belt of a body, and never
        // before the eyes of the one who has them.
        private void RequireKeys(string what)
        {
            var keys = Run.GateKeys; var view = Run.TestGateView;
            Require(keys.Active && view != null, what + ": this computer draws the gate keys");
            for (int k = 0; k < GateRules.Keys; k++)
            {
                var key = keys[k]; string name = what + ": gate key " + k; bool shown = view.KeyShown(k); var at = view.KeyAt(k);
                if (key.Lies) Require(shown && Vector3.Distance(at, key.At) < 0.1f, name + " does not lie at " + key.At + ": " + shown + ", " + at);
                else if (key.Lock != 0)
                {
                    var box = view.BoxAt(key.Lock - 1, Run.Gates.KeyInFront(key.Lock - 1));
                    Require(shown && Vector3.Distance(at, box) < 0.06f, name + " is not in the lock box at " + box + ": " + shown + ", " + at);
                }
                else if (key.Carrier == EyesHere) Require(!shown, name + " shows before the eyes of its own carrier");
                else
                {
                    RequireInHands(name, key.Carrier, shown, at);
                    for (int j = 0; j < k; j++)
                        if (keys[j].Carrier == key.Carrier && keys[j].Lock == 0) Require(Vector3.Distance(at, view.KeyAt(j)) > 0.1f, name + " hangs on key " + j);
                }
            }
        }

        // Free places 0.9 m beside a thing on the floor, with a free line to it, and apart from each other.
        private static List<Vector3> AllBeside(Vector3 thing)
        {
            var places = new List<Vector3>();
            for (int turn = 0; turn < 24; turn++)
            {
                var feet = new Vector3(thing.x, 0.1f, thing.z) + Quaternion.Euler(0, turn * 15, 0) * Vector3.forward * 0.9f;
                if (StandFree(feet) && StoneSet.Clear(feet + Vector3.up * 1.65f, thing + Vector3.up * 0.1f) && places.TrueForAll(p => Vector3.Distance(p, feet) > 0.85f)) places.Add(feet);
            }
            return places;
        }

        // Free floor this far from a place, seen from above. seen: with a free line to it.
        private static Vector3 AwayFrom(Vector3 at, float metres, string what, bool seen = false)
        {
            for (int turn = 0; turn < 72; turn++)
            {
                var feet = new Vector3(at.x, 0.1f, at.z) + Quaternion.Euler(0, turn * 5, 0) * Vector3.forward * metres;
                if (StandFree(feet) && (!seen || StoneSet.Clear(feet + Vector3.up * 1.65f, at + Vector3.up * 0.1f))) return feet;
            }
            Require(false, "no free floor " + metres + " m from " + what);
            return at;
        }

        // The side of a gate, 1 or -1, on which a body can stand 0.9 m before this place along it.
        private static float FreeSide(Bounds opening, float along)
        {
            foreach (float side in new[] { 1f, -1f }) if (StandFree(GatePlace(opening, along, side * 0.9f))) return side;
            Require(false, "no free floor before the gate at " + opening.center);
            return 1;
        }

        private static Vector2 Toward(Vector3 way, float yaw)
        {
            var look = Quaternion.Euler(0, yaw, 0);
            return new Vector2(Vector3.Dot(way, look * Vector3.right), Vector3.Dot(way, look * Vector3.forward));
        }

        private bool StepNewFloorKeys()
        {
            if (!command.StartsWith("key-", StringComparison.Ordinal) && !command.StartsWith("lock-", StringComparison.Ordinal)) return false;
            if (command == "key-left" && slot == 3 && !manager.IsListening) { Ack(); return true; }     // away
            var local = Local;
            if (Run == null || local == null) return true;
            float t = (float)Elapsed;
            bool first = !acted;
            acted = true;
            if (first)
            {
                keyStage = keyPress = 0; keyAt = 0; keyMark = keyOpen = -1; keyMost = 0; keyNear = handNear = fistNear = 99; handSeen = turnSeen = lineSeen = false;
                keysBefore = Run.GateKeys;
                // Who comes back hears nothing of what was before: lock-return counts from the last step that this computer saw.
                if (command != "lock-return") MarkGateSounds();
            }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the test: " + stoneError);
            if (command == "key-other-deal")
            {
                // The next round is dealt from other seeds, and the one after it from the first ones again.
                bool other = keySeed == KeySeed;
                keySeed = other ? KeySeed + 1 : KeySeed; stoneSeed = other ? StoneSeed + 1 : StoneSeed;
                Ack();
                return true;
            }
            var floor = session.Rooms.NewFloorLayout; var set = Run.GateSet; var spots = Run.StoneSetShown;
            Require(Run.PvpRunning && floor != null && set != null && set == floor.Gates && spots != null && session.Rooms.ShownLayout == floor, "the new floor shows its gates in a round");
            var keys = Run.GateKeys; var gates = Run.Gates; var board = Run.Stones; var view = Run.TestGateView;
            Require(view != null, "this computer draws the locks and the keys");
            var hold = local.TestGateHold;
            Vector3? face = null; float faceYaw = 90; Vector2 axes = Vector2.zero; bool done = false, turns = true;     // turns: the test holds the view

            Vector3 KeyOf(int k) => keys[k].At + Vector3.up * FloorGateSet.KeyLift;
            bool Has(int player, int k) => keys[k].Carrier == ids[player];
            bool Once(int stage, float at) { if (keyStage != stage || t < at) return false; keyStage++; keyAt = t; return true; }
            float since = t - (float)keyAt;
            void PutAtKey(int player, int k) { Require(Beside(keys[k].At, out var feet), "a free place beside gate key " + k + " at " + keys[k].At); Player(player).ResetForRunOnServer(feet); }
            void PutHome(int player) { Require(floor.TryGetEntry(Run.Lobby, ids[player], out var entry), "the entry of player " + player); Player(player).ResetForRunOnServer(entry); }
            void PressOnKey(int k)
            {
                Require(local.TestStoneLine == TakeKeyLine, "the look at gate key " + k + " offers it: " + (local.TestStoneLine ?? "no line"));
                local.PressTestKnock();
            }
            void SendTake(int k, float turned = 0) { LookAt(local.PhysicalEye, KeyOf(k % GateRules.Keys), out float yaw, out float pitch); local.SendTestKeyTake(k, yaw + turned, pitch); }
            Bounds Opening(int g) => set.Opening(g);
            float LockAlong(int g) => Along(set.Opening(g), set.LockAt(g));
            float LockSide(int g) => FreeSide(set.Opening(g), LockAlong(g));
            Vector3 AtLock(int g, float side) => GatePlace(set.Opening(g), LockAlong(g), side * 0.9f);
            // This computer's own player has the hand at the lock, or watches another one there.
            void WatchTurn(int g, bool own)
            {
                keyMost = Mathf.Max(keyMost, gates.Turned(g));
                if (view.HandShown) { handSeen = true; handNear = Mathf.Min(handNear, Vector3.Distance(view.HandAt, set.LockAt(g))); }
                if (own || !gates.Locked(g)) return;
                for (int k = 0; k < GateRules.Keys; k++)
                    if (keys[k].Lock == g + 1 && view.KeyShown(k)) { turnSeen = true; keyNear = Mathf.Min(keyNear, Vector3.Distance(view.KeyAt(k), view.BoxAt(g, gates.KeyInFront(g)))); }
            }
            void RequireTurnSeen(bool own)
            {
                Require(handSeen == own && !view.HandShown, own ? "the own hand does not show at the lock, or it stays" : "a hand shows on a computer whose player turns no key");
                if (own) Require(handNear < 0.25f, "the own hand comes only to " + handNear + " m of the lock");
                else Require(turnSeen && keyNear < 0.06f, "this computer sees the key in the lock: " + turnSeen + ", " + keyNear + " m from its box");
            }

            switch (command)
            {
                case "key-deal":
                {
                    // A round deals four keys: on the floor of four item places, one in every sector, never where the rolled sheet or the
                    // glasses lie. All six locks hang, and no gate is bent, broken or open.
                    if (t < 0.6f) break;
                    var stones = StonePuzzleDeal.Create(stoneSeed, StoneRules.Spots);
                    var places = GateKeyDeal.Create(keySeed, set.KeySectors, stones.GlassesSpot, stones.SheetSpot);
                    int sectors = 0;
                    for (int k = 0; k < GateRules.Keys; k++)
                    {
                        Require(keys.Lies(k) && Vector3.Distance(keys[k].At, spots.Spot(places[k])) < 0.01f, "gate key " + k + " lies in " + spots.SpotNames[places[k]] + ": " + keys[k].At);
                        Require(places[k] != stones.GlassesSpot && places[k] != stones.SheetSpot, "gate key " + k + " lies where the glasses or the sheet lie");
                        sectors |= 1 << set.KeySectors[places[k]];
                    }
                    Require(sectors == 0b1110, "a gate key lies in every sector: " + sectors);
                    RequireGates(floor); RequireKeys("the start of a round"); RequireGateSounds("the start of a round");
                    done = true;
                    break;
                }
                case "key-take":
                    // A press of E takes the key under the look. It hangs at the belt: out of the own picture, at the hip for everyone else.
                    if (first && slot == 0) PutAtKey(Worker, 0);
                    if (slot == Worker && keys.Lies(0)) face = KeyOf(0);
                    if (Once(0, 0.9f) && slot == Worker) PressOnKey(0);
                    if (t < 2.6f) break;
                    Require(Has(Worker, 0) && keys[0].Lock == 0 && Run.GateKeysOf(ids[Worker]) == 1, "client 2 took the key: " + keys[0].Carrier);
                    RequireKeys("client 2 has a key");
                    done = true;
                    break;
                case "key-cannot":
                {
                    // The monster takes no key, nor does a survivor from 2.2 m, a survivor who looks away or a cursed hand. What hangs at a belt
                    // and what is no key cannot be taken. A changed client sends all of it.
                    if (first && slot == 0)
                    {
                        var places = AllBeside(keys[1].At);
                        Require(places.Count >= 2, "two free places beside gate key 1 at " + keys[1].At + ": " + places.Count);
                        Put(Worker, places[0], "the first place at gate key 1"); Put(0, places[1], "the second place at gate key 1");
                        Put(Carrier, AwayFrom(keys[1].At, 2.2f, "gate key 1", true), "the place 2.2 m from gate key 1");
                    }
                    if (slot != Searcher) face = KeyOf(1);
                    Require(keys.Equals(keysBefore), "a gate key was taken or moved");
                    if (Once(0, 1))
                    {
                        if (slot == 0) { Require(local.TestStoneLine == null, "the monster reads " + local.TestStoneLine); local.PressTestKnock(); }
                        if (slot == Carrier) { Require(local.TestStoneLine == null, "a survivor 2.2 m away reads " + local.TestStoneLine); SendTake(1); }
                        if (slot == Worker) SendTake(1 + GateRules.Keys);
                    }
                    if (Once(1, 1.5f)) { if (slot == 0) SendTake(1); if (slot == Carrier) SendTake(0); if (slot == Worker) SendTake(1, 90); }
                    if (Once(2, 2) && slot == 0) Player(Worker).CurseOnServer(Run.NetworkManager.ServerTime.Time + 2.4);
                    if (Once(3, 2.8f) && slot == Worker) { Require(local.CurseLeft > 0, "client 2's hand is cursed"); local.PressTestKnock(); }
                    if (Once(4, 3.2f) && slot == Worker) SendTake(1);
                    if (t < 5) break;
                    Require(local.CurseLeft == 0, "the curse is over");
                    RequireKeys("nobody took a key");
                    done = true;
                    break;
                }
                case "key-two-hands":
                    // Clients 1 and 3 press E on the same key at the same moment: one of them has it. A press that comes too late to see the
                    // key still asks the host for it.
                    if (first && slot == 0)
                    {
                        var places = AllBeside(keys[1].At);
                        Put(Searcher, places[0], "the first place at gate key 1"); Put(Carrier, places[1], "the second place at gate key 1");
                        PutHome(0); PutHome(Worker);
                    }
                    if ((slot == Searcher || slot == Carrier) && keys.Lies(1)) face = KeyOf(1);
                    if (Once(0, 1) && (slot == Searcher || slot == Carrier))
                    {
                        if (keys.Lies(1)) PressOnKey(1);
                        else { LookAt(local.PhysicalEye, keysBefore[1].At + Vector3.up * FloorGateSet.KeyLift, out float yaw, out float pitch); local.SendTestKeyTake(1, yaw, pitch); }
                    }
                    if (t < 2.8f) break;
                    Require((Has(Searcher, 1) || Has(Carrier, 1)) && Run.GateKeysOf(ids[Searcher]) + Run.GateKeysOf(ids[Carrier]) == 1, "one of the two has the key: " + keys[1].Carrier);
                    keyOwner = Has(Searcher, 1) ? Searcher : Carrier;
                    RequireKeys("one of two has the key");
                    done = true;
                    break;
                case "key-none":
                {
                    // Without a key E does nothing at a locked gate, and with one it does nothing where the lock box is out of reach.
                    int other = Searcher + Carrier - keyOwner; float side = LockSide(FirstLock);
                    if (first && slot == 0)
                    {
                        Put(other, AtLock(FirstLock, side), "the place before the first lock");
                        Put(Worker, GatePlace(Opening(FirstLock), -LockAlong(FirstLock), side * 0.9f), "the place at the other end of the first locked gate");
                    }
                    if (slot == other || slot == Worker)
                    {
                        face = slot == other ? set.LockAt(FirstLock) : GatePlace(Opening(FirstLock), -LockAlong(FirstLock), 0) + Vector3.up;
                        string line = slot == other ? "A locked gate.\nIt needs a gate key" : "A locked gate.\nIts lock box is out of your reach";
                        if (t > 0.8f) Require(local.TestGateLine == line, "the line at the locked gate: " + (local.TestGateLine ?? "none"));
                        if (t > 1 && t < 2.4f) local.HoldTestGate(FirstLock);
                        Require(hold.Gate < 0, "hands without a key, or too far from the lock, are at the gate");
                    }
                    Require(gates.Locked(FirstLock) && gates.Turned(FirstLock) == 0 && keys.Equals(keysBefore), "the lock turns without a key or from too far away");
                    if (t < 2.8f) break;
                    RequireGates(floor); RequireGateSounds("nobody turns a key");
                    done = true;
                    break;
                }
                case "key-stop":
                {
                    // Client 2 turns the key for half a second and lets go: it is back at the belt, and the lock is as it was. G lays no key
                    // down. Hands at a lock slow the body down, and a key turns only as long as the lock box is in reach.
                    float side = LockSide(FirstLock), end = Mathf.Sign(LockAlong(FirstLock));
                    Vector3 beside = GatePlace(Opening(FirstLock), LockAlong(FirstLock) - end * 0.5f, side * 0.9f), way = (GatePlace(Opening(FirstLock), 0, 0) - GatePlace(Opening(FirstLock), end, 0)).normalized;
                    if (first && slot == 0)
                    {
                        Put(Worker, AtLock(FirstLock, side), "the place before the first lock");
                        Put(Searcher, AwayFrom(Opening(FirstLock).center, 3, "the first lock"), "a place near the first lock"); Put(Carrier, AwayFrom(Opening(FirstLock).center, 5, "the first lock"), "a place near the first lock");
                    }
                    WatchTurn(FirstLock, slot == Worker);
                    if (slot == Worker)
                    {
                        face = set.LockAt(FirstLock);
                        if (t > 0.8f && t < 0.9f) Require(local.TestGateLine == TurnLine, "the line at the lock: " + (local.TestGateLine ?? "none"));
                        if (t > 0.9f && t < 1.5f) local.HoldTestGate(FirstLock);
                        if (Once(0, 1.25f)) local.SendTestStonePut();
                        if (local.TestGateLine != null && local.TestGateLine.StartsWith("Turning the key in the lock\n", StringComparison.Ordinal)) lineSeen = true;
                    }
                    // Half a second for the hand's way back to the belt, and as much for a slow network.
                    if (t > 2.9f && t < 3.1f)
                    {
                        Require(keyMost > 0.2f && keyMost < 0.95f, "the key turned half way: " + keyMost);
                        Require(slot != Worker || lineSeen, "the turning hand has its line");
                        Require(Has(Worker, 0) && keys[0].Lock == 0 && gates.Turned(FirstLock) == 0 && gates.Locked(FirstLock), "a key that was let go is back at the belt");
                        if (Once(slot == Worker ? 1 : 0, 0)) { RequireTurnSeen(slot == Worker); RequireKeys("a key that was let go"); }
                    }
                    if (slot == 0 && keyMark < 0 && t > 3.2f) { keyMark = 0; Put(Worker, beside, "the place half a metre from the first lock"); }
                    if (slot == Worker && t > 4 && t < 5.8f)
                    {
                        // From half a metre beside the lock box along the gate and away from it, with E held.
                        LookAt(local.PhysicalEye, face.Value, out float yaw, out _);
                        local.HoldTestGate(FirstLock);
                        if (t < 5) axes = Toward(way, yaw);
                    }
                    if (slot == 0 && t > 3.8f)
                    {
                        // On the host's clock, which moves the body: 0.3 seconds of the walk.
                        var body = Player(Worker);
                        if (keyMark == 0 && body.HoldingGate == FirstLock && Vector3.Distance(body.transform.position, beside) > 0.03f) { keyMark = Time.fixedTimeAsDouble; keyFrom = body.transform.position; }
                        if (keyMark > 0 && keyOpen < 0 && Time.fixedTimeAsDouble - keyMark > 0.29)
                        {
                            keyOpen = Time.fixedTimeAsDouble - keyMark;
                            float speed = Vector3.Distance(body.transform.position, keyFrom) / (float)keyOpen;
                            Require(speed > GateRules.LiftMoveSpeed * 0.6f && speed < GateRules.LiftMoveSpeed * 1.2f, "a survivor who turns a key walks at " + speed + " m/s");
                        }
                    }
                    if (t < 6.4f) break;
                    if (slot == 0) Require(keyOpen > 0 && Player(Worker).HoldingGate < 0, "client 2 turned the key while walking and has let go");
                    Require(gates.Locked(FirstLock) && gates.Turned(FirstLock) == 0 && Has(Worker, 0) && keys[0].Lock == 0, "a key turns on out of reach of the lock box");
                    RequireGates(floor); RequireKeys("a key out of reach of its lock"); RequireGateSounds("a key that was not turned to the end");
                    done = true;
                    break;
                }
                case "key-turn-rival":
                {
                    // Client 2 turns the key for a second. The lock box falls, and the same hold of E lifts the gate to its latch. The monster on the
                    // other side holds E from the middle of the turn on and never gets the gate. Everyone within 12 m hears the box and the latch.
                    float side = LockSide(FirstLock); var worker = Player(Worker); double now = Time.fixedTimeAsDouble;
                    if (first && slot == 0)
                    {
                        Put(Worker, AtLock(FirstLock, side), "the place before the first lock"); Put(0, GatePlace(Opening(FirstLock), 0, -side * 0.9f), "the place behind the first locked gate");
                        Put(Searcher, AwayFrom(Opening(FirstLock).center, GateRules.HeardMetres - 0.5f, "the first lock"), "the place 11.5 m from the first lock");
                        Put(Carrier, AwayFrom(Opening(FirstLock).center, GateRules.HeardMetres + 0.5f, "the first lock"), "the place 12.5 m from the first lock");
                    }
                    WatchTurn(FirstLock, slot == Worker);
                    if (gates.Locked(FirstLock)) { Require(Run.GateLift(FirstLock) == 0 && !gates.Open(FirstLock), "a locked gate moves"); if (slot == 0 || gates.Turned(FirstLock) < 0.7f) RequireGateSounds("while the key turns"); }      // a client may hear the box just before it sees it
                    if (slot == Worker)
                    {
                        face = set.LockAt(FirstLock);
                        // E stays down for another 0.7 seconds after the latch: that pulls nothing down.
                        if (t > 0.9f && (!gates.Open(FirstLock) || since < 0.7f)) local.HoldTestGate(FirstLock);
                        if (hold.Gate >= 0) turnSeen = true;
                        if (turnSeen && !gates.Open(FirstLock) && keyStage == 0 && t > 1.5f) Require(hold.Gate == FirstLock && (hold.Action == GateAction.Unlock || hold.Action == GateAction.Lift), "the hand leaves the gate between the turn and the lift: " + hold.Gate + ", " + hold.Action);
                    }
                    if (slot == 0)
                    {
                        face = set.LockAt(FirstLock);
                        if (gates.Turned(FirstLock) > 0.25f || keyOpen >= 0) local.HoldTestGate(FirstLock);
                        Require(local.HoldingGate < 0, "the monster takes the gate out of the survivor's hands");
                        if (keyMark < 0 && worker.HoldingGate == FirstLock) keyMark = now;
                        if (keyMark >= 0 && !gates.Open(FirstLock)) Require(worker.HoldingGate == FirstLock, "the survivor keeps the gate from the turn to the latch: " + worker.HoldingGate);
                        if (keyMark >= 0 && keyOpen < 0 && !gates.Locked(FirstLock))
                        {
                            keyOpen = now;
                            Require(now - keyMark > 0.9 && now - keyMark < 1.15, "a key turns in one second: " + (now - keyMark));
                        }
                    }
                    Require(t < 8 || gates.Open(FirstLock), "the gate opens with the key: locked " + gates.Locked(FirstLock) + ", lift " + Run.GateLift(FirstLock));
                    if (!gates.Open(FirstLock)) break;
                    if (Once(0, 0))
                    {
                        since = 0;
                        if (slot == 0) Require(now - keyOpen > 1.35 && now - keyOpen < 1.75, "the gate is at its latch 1.5 seconds after the lock opened: " + (now - keyOpen));
                    }
                    if (since < 1.6f) break;
                    locksOff |= 1u << FirstLock;
                    Require(keys[0].Carrier == StoneBoard.Nobody && keys[0].Lock == FirstLock + 1 && Run.GateKeysOf(ids[Worker]) == 0, "the key is used up in its lock: " + keys[0].Carrier + ", " + keys[0].Lock);
                    RequireTurnSeen(slot == Worker);
                    RequireGates(floor, FirstLock); RequireKeys("a gate that was opened with a key");
                    if (slot == Carrier) RequireGateSounds("12.5 m from the gate"); else RequireGateSounds("within 12 m of the gate", (GateSound.Lock, 1), (GateSound.Latch, 1));
                    done = true;
                    break;
                }
                case "key-again":
                {
                    // A gate that was opened with a key is a gate like the others: a survivor tugs it down and it bangs, the monster lifts it
                    // without a sound, and a survivor without a key tugs it down again.
                    float side = LockSide(FirstLock); bool up = gates.Open(FirstLock), down = !up && Run.GateLift(FirstLock) == 0;
                    if (keyStage == 0 && down || keyStage == 1 && up || keyStage == 2 && down) { keyStage++; keyAt = t; since = 0; }
                    if (slot == Worker)
                    {
                        face = set.LockAt(FirstLock);
                        if ((keyStage == 0 || keyStage == 2) && since > 0.6f && up) local.HoldTestGate(FirstLock);
                    }
                    if (slot == 0)
                    {
                        face = set.LockAt(FirstLock);
                        if (keyStage == 1 && since > 0.6f) local.HoldTestGate(FirstLock);
                    }
                    Require(t < 14, "client 2 tugs the gate down, the monster lifts it, and client 2 tugs it down: stage " + keyStage);
                    if (keyStage < 3 || since < 1) break;
                    RequireGates(floor, -1); RequireKeys("a gate that is a normal one");
                    if (slot == Carrier) RequireGateSounds("12.5 m from the gate"); else RequireGateSounds("within 12 m of the gate", (GateSound.Shut, 2));
                    done = true;
                    break;
                }
                case "key-between":
                {
                    // A friend who comes between a survivor and the gate that this one pulls up does not take it out of the hands. The own
                    // computer finds the gate by its own aim all the time. After the latch the friend pulls it down again, for the next steps.
                    float side = LockSide(FirstLock); var opening = Opening(FirstLock);
                    if (first && slot == 0)
                    {
                        Put(Worker, GatePlace(opening, 0, side * 1.5f), "the place 1.5 m before the gate"); Put(Carrier, AwayFrom(opening.center, 4, "the first locked gate"), "a place near the first locked gate");
                    }
                    if (slot == Worker)
                    {
                        face = GatePlace(opening, 0, 0) + Vector3.up * 1.4f;
                        if (hold.Gate >= 0) turnSeen = true;
                        if (turnSeen && keyMost < 0.9f) Require(hold.Gate == FirstLock && local.TestAimedGate == FirstLock, "a friend takes the gate out of the hands: " + hold.Gate + ", " + local.TestAimedGate + " at " + keyMost);
                        if (t > 0.8f && keyMost < 1) local.HoldTestGate(LanPlayer.TestGateInView);
                    }
                    if (slot == Carrier)
                    {
                        face = GatePlace(opening, 0, 0) + Vector3.up * 1.4f;
                        if (gates.Open(FirstLock) && since > 0.8f) local.HoldTestGate(FirstLock);
                    }
                    float up = Run.GateLift(FirstLock); keyMost = Mathf.Max(keyMost, up);
                    if (slot == 0 && keyStage == 0 && keyMost > 0.02f) { keyStage = 1; Player(Carrier).ResetForRunOnServer(GatePlace(opening, 0, side * 0.62f)); }
                    Require(t < 10, "client 2 pulls the gate up behind the back of a friend and down again: " + keyMost + ", " + up);
                    // The time since the gate was up, and then since it is down.
                    if (!sampled && gates.Open(FirstLock)) { sampled = true; keyAt = t; since = 0; }
                    if (keyMost >= 1 && up > 0 && !gates.Open(FirstLock)) keyAt = t;
                    if (keyMost < 1 || up > 0 || since < 0.6f) break;
                    Require(Mathf.Abs(Across(opening, Player(Carrier).transform.position)) < 0.8f && Mathf.Abs(Along(opening, Player(Carrier).transform.position)) < 0.2f, "client 3 stands between client 2 and the gate: " + Player(Carrier).transform.position);
                    RequireGates(floor, -1);
                    done = true;
                    break;
                }
                case "key-cursed":
                {
                    // A cursed hand turns its key at half speed, and the own computer counts the seconds as slowly.
                    float side = LockSide(CurseLock); int other = Searcher + Carrier - keyOwner; var turner = Player(keyOwner);
                    if (first && slot == 0)
                    {
                        Put(keyOwner, AtLock(CurseLock, side), "the place before the second lock"); Put(Worker, AwayFrom(Opening(CurseLock).center, 4, "the second lock"), "a place near the second lock");
                        Put(other, AwayFrom(Opening(CurseLock).center, GateRules.HeardMetres + 0.5f, "the second lock"), "the place 12.5 m from the second lock");
                        Require(Vector3.Distance(Player(0).transform.position, Opening(CurseLock).center) > GateRules.HeardMetres + 1, "the monster stands far from the second lock");
                    }
                    if (slot == 0 && keyStage == 0 && t > 0.5f) { keyStage = 1; turner.CurseOnServer(Run.NetworkManager.ServerTime.Time + 5); }
                    if (slot == keyOwner)
                    {
                        face = set.LockAt(CurseLock);
                        if (t > 1.1f && gates.Locked(CurseLock)) { local.HoldTestGate(CurseLock); if (hold.Action == GateAction.Unlock) Require(local.CurseLeft > 0, "the hand at the lock is cursed"); }
                        if (hold.Action == GateAction.Unlock && gates.Turned(CurseLock) > 0.3f)
                        {
                            keyMost = Mathf.Max(keyMost, Mathf.Abs(hold.Seconds / GateRules.UnlockSeconds - gates.Turned(CurseLock)));
                            Require(keyMost < 0.3f, "the own computer counts the cursed turn " + keyMost + " too far");
                        }
                    }
                    if (slot == 0)
                    {
                        double now = Time.fixedTimeAsDouble;
                        if (keyMark < 0 && turner.HoldingGate == CurseLock) keyMark = now;
                        if (keyMark >= 0 && keyOpen < 0 && !gates.Locked(CurseLock)) { keyOpen = now; Require(now - keyMark > 1.85 && now - keyMark < 2.2, "a cursed hand turns a key in two seconds: " + (now - keyMark)); }
                    }
                    Require(t < 6 || !gates.Locked(CurseLock), "a cursed hand opens the lock");
                    if (t < 7) break;
                    locksOff |= 1u << CurseLock;
                    Require(local.CurseLeft == 0 && keys[1].Carrier == StoneBoard.Nobody && keys[1].Lock == CurseLock + 1, "the curse is over and the key is used up");
                    RequireGates(floor); RequireKeys("a lock that a cursed hand opened");
                    if (slot == 0 || slot == other) RequireGateSounds("far from the lock"); else RequireGateSounds("near the lock", (GateSound.Lock, 1));
                    done = true;
                    break;
                }
                case "key-turn-caught":
                {
                    // Client 1 turns a key. A hit that client 1 sees injures them: the turn stops and the key stays. The next hit in the middle
                    // of a turn catches them: the gate stays locked, and the key lies on the floor before it.
                    float side = LockSide(CaughtLock), end = Mathf.Sign(LockAlong(CaughtLock)); var victim = Player(Searcher); var life = victim.Life.Condition;
                    if (first && slot == 0) { PutAtKey(Searcher, 2); Put(Worker, AwayFrom(Opening(CaughtLock).center, 6, "the third lock"), "a place near the third lock"); }
                    if (slot == Searcher && keys.Lies(2)) face = KeyOf(2);
                    if (keyStage == 0)
                    {
                        if (slot == Searcher && t > 0.9f && !turnSeen) { turnSeen = true; PressOnKey(2); }
                        Require(t < 4 || Has(Searcher, 2), "client 1 takes gate key 2: " + keys[2].Carrier);
                        if (!Has(Searcher, 2)) break;
                        keyStage = 1; keyAt = t; since = 0;
                        if (slot == 0)
                        {
                            Put(Searcher, AtLock(CaughtLock, side), "the place before the third lock");
                            Put(0, GatePlace(Opening(CaughtLock), -end * 0.6f, side * 0.75f), "the place beside client 1 at the third lock");
                        }
                    }
                    if (slot == Searcher && life != SurvivorCondition.Imprisoned) face = GatePlace(Opening(CaughtLock), -end * 0.5f, 0) + Vector3.up * 1.2f;
                    if (slot == 0) face = victim.PhysicalEye;
                    void Strike() { LookAt(local.PhysicalEye, victim.PhysicalEye, out float yaw, out float pitch); local.SendTestRawAttack(yaw, pitch, Run.Stamp); }
                    if (keyStage == 1)
                    {
                        if (slot == Searcher && since > 0.7f) local.HoldTestGate(CaughtLock);
                        if (slot == 0 && !turnSeen && gates.Turned(CaughtLock) > 0.25f) { turnSeen = true; Strike(); }
                        Require(since < 4 && gates.Locked(CaughtLock), "the monster hits client 1 in the middle of the turn: " + life);
                        if (life == SurvivorCondition.Healthy) break;
                        Require(life == SurvivorCondition.Injured, "a hit that client 1 sees injures them: " + life);
                        keyStage = 2; keyAt = t; since = 0; turnSeen = false;
                    }
                    if (keyStage == 2)
                    {
                        if (since > 0.8f && since < 2.4f)
                            Require(Has(Searcher, 2) && keys[2].Lock == 0 && gates.Turned(CaughtLock) == 0 && gates.Locked(CaughtLock), "after the hit the key is back at the belt");
                        if (slot == Searcher && since > 2.5f && life == SurvivorCondition.Injured) local.HoldTestGate(CaughtLock);
                        if (slot == 0 && !turnSeen && since > 2.5f && gates.Turned(CaughtLock) > 0.25f) { turnSeen = true; Strike(); }
                        Require(since < 6 && gates.Locked(CaughtLock), "the monster catches client 1 in the middle of the turn: " + life);
                        if (life == SurvivorCondition.Injured) break;
                        keyStage = 3; keyAt = t; since = 0;
                    }
                    if (since < 1.2f) break;
                    var stood = AtLock(CaughtLock, side); var away = keys[2].At - stood;
                    Require(life == SurvivorCondition.Imprisoned && keys.Lies(2) && new Vector2(away.x, away.z).magnitude < 0.6f && Mathf.Abs(keys[2].At.y) < 0.05f,
                        "the key lies where client 1 was caught: " + life + ", " + keys[2].At + " against " + stood);
                    RequireGates(floor); RequireKeys("client 1 was caught at a lock"); RequireGateSounds("a lock that nobody opened");
                    done = true;
                    break;
                }
                case "key-press-on":
                {
                    // Client 3 takes the fallen key before the gate. E stays down and the look goes on to the lock: that press was the key's. A
                    // new press turns the key.
                    float side = LockSide(CaughtLock);
                    if (first && slot == 0)
                    {
                        Put(Carrier, AtLock(CaughtLock, side), "the place before the third lock");
                        PutHome(0);
                    }
                    if (slot == Carrier)
                    {
                        face = keys.Lies(2) && t < 1.5f ? KeyOf(2) : set.LockAt(CaughtLock);
                        if (t > 0.9f && t < 3) local.HoldTestStone(StoneAct.None);     // E is down
                        if (Once(0, 1)) PressOnKey(2);
                        if (t > 1.6f && t < 3) local.HoldTestGate(CaughtLock);
                        if (t > 2.2f && t < 3) Require(local.TestGateLine == TurnLine, "the line at the lock: " + (local.TestGateLine ?? "none"));
                        if (t > 3.4f && !gates.Open(CaughtLock)) local.HoldTestGate(CaughtLock);
                    }
                    if (t < 3) Require(gates.Turned(CaughtLock) == 0 && gates.Locked(CaughtLock), "the press that took the key turns it too");
                    if (t > 2.2f && t < 3) Require(Has(Carrier, 2), "client 3 took the fallen key: " + keys[2].Carrier);
                    Require(t < 9 || gates.Open(CaughtLock), "a new press opens the gate");
                    if (!gates.Open(CaughtLock)) break;
                    if (Once(slot == Carrier ? 1 : 0, 0)) since = 0;
                    if (since < 1) break;
                    locksOff |= 1u << CaughtLock;
                    Require(keys[2].Carrier == StoneBoard.Nobody && keys[2].Lock == CaughtLock + 1, "the fallen key is used up in its lock");
                    RequireGates(floor, CaughtLock); RequireKeys("the fallen key opened a gate");
                    done = true;
                    break;
                }
                case "key-gather":
                {
                    // Before the second round's steps: client 2 takes gate key 0, client 3 key 1, and client 1 keys 2 and 3, the glasses and the
                    // paper map.
                    if (first && slot == 0) { PutAtKey(Worker, 0); PutAtKey(Carrier, 1); PutAtKey(Searcher, 2); }
                    int own = slot == Worker ? 0 : slot == Carrier ? 1 : slot == Searcher ? keyStage < 3 ? 2 : 3 : -1;
                    if (own >= 0 && keys.Lies(own)) face = KeyOf(own);
                    if (Once(0, 0.9f) && slot != 0) PressOnKey(own);
                    if (Once(1, 1.9f) && slot == 0) PutAtKey(Searcher, 3);
                    if (Once(2, 1.95f)) { }
                    if (Once(3, 2.8f) && slot == Searcher) PressOnKey(3);
                    if (Once(4, 3.8f) && slot == 0) { Require(Beside(board.GlassesAt, out var feet), "a free place beside the glasses"); Player(Searcher).ResetForRunOnServer(feet); }
                    if (slot == Searcher && keyStage == 5 && board.Lies(StoneThing.Glasses)) face = board.GlassesAt;
                    if (Once(5, 4.7f) && slot == Searcher) { Require(local.TestStoneLine != null && local.TestStoneLine != TakeKeyLine, "the look at the glasses offers them"); local.PressTestKnock(); }
                    if (Once(6, 5.7f) && slot == 0) Put(Searcher, floor.MapHome.position + floor.MapHome.forward * 1.1f + Vector3.down * (floor.MapHome.position.y - 0.1f), "the place at the paper map");
                    if (slot == Searcher && keyStage == 7) face = Run.MapPickup.transform.position;
                    if (Once(7, 6.6f) && slot == Searcher) { LookAt(local.PhysicalEye, face.Value, out float mapYaw, out float mapPitch); Require(local.SendTestInteraction(Run.NetworkObject, mapYaw, mapPitch), "client 1 takes the paper map"); }
                    if (t < 7.8f) break;
                    Require(Has(Worker, 0) && Has(Carrier, 1) && Has(Searcher, 2) && Has(Searcher, 3), "the four keys are at three belts: " + keys[0].Carrier + ", " + keys[1].Carrier + ", " + keys[2].Carrier + ", " + keys[3].Carrier);
                    Require(Run.Carried(ids[Searcher]) == StoneThing.Glasses && Run.HasFloorMap(ids[Searcher]), "client 1 also has the glasses and the paper map");
                    RequireKeys("the four keys at three belts"); RequireGates(floor); RequireGateSounds("nobody was at a gate");
                    done = true;
                    break;
                }
                case "lock-punch":
                {
                    // The monster holds E at a locked gate: a punch after 1 and 2.2 seconds, each heard by everyone within 25 m, and the bars bow
                    // away from it. It walks slowly meanwhile, and a swing and a lunge are refused. It lets go after the second punch. Then
                    // client 2 turns a key on the other side for half a second: the bars stay as they are.
                    float side = LockSide(PunchLock); var opening = Opening(PunchLock); var monster = Player(0); double now = Time.fixedTimeAsDouble;
                    var stood = GatePlace(opening, 0, -side * 0.9f); bool front = set.InFront(PunchLock, stood);
                    if (first && slot == 0)
                    {
                        Put(0, stood, "the monster's place at the gate"); Put(Worker, AtLock(PunchLock, side), "the place at the lock on the other side");
                        Put(Searcher, AwayFrom(opening.center, GateRules.BreakHeardMetres - 0.5f, "the punched gate"), "the place 24.5 m from the gate");
                        Put(Carrier, AwayFrom(opening.center, GateRules.BreakHeardMetres + 0.5f, "the punched gate"), "the place 25.5 m from the gate");
                        gateFeedback = monster.AttackFeedbackCount;
                    }
                    WatchTurn(PunchLock, slot == Worker);
                    int bend = gates.Bend(PunchLock);
                    Require(gates.Locked(PunchLock) && !gates.Broken(PunchLock) && bend <= 2, "two punches open a gate: bent " + bend);
                    if (slot == 0)
                    {
                        face = GatePlace(opening, 0, 0) + Vector3.up * 1.3f;
                        if (t > 0.8f && bend < 2)
                        {
                            local.HoldTestGate(LanPlayer.TestGateInView);
                            if (t > 1.3f && t < 1.35f) Require(local.TestGateLine != null && local.TestGateLine.StartsWith("Punch 1 of 3 | Keep holding E", StringComparison.Ordinal), "the line of the punching monster: " + (local.TestGateLine ?? "none"));
                        }
                        if (keyMark < 0 && monster.HoldingGate == PunchLock) { keyMark = now; keyFrom = monster.transform.position; }
                        double held = keyMark < 0 ? 0 : now - keyMark;
                        // 0.3 seconds along the gate, on the host's clock: at its own speed it would reach the wall of the passage.
                        if (keyMark >= 0 && held < 0.3) { LookAt(local.PhysicalEye, face.Value, out float yaw, out _); axes = Toward((GatePlace(opening, 1, 0) - GatePlace(opening, 0, 0)).normalized, yaw); }
                        if (keyPress == 0 && held > 0.6)
                        {
                            keyPress = 1; float walked = Vector3.Distance(monster.transform.position, keyFrom);
                            Require(walked > 0.3f && walked < 0.65f, "the monster at a locked gate walks " + walked + " m in 0.3 seconds");
                            LookAt(local.PhysicalEye, Player(Worker).PhysicalEye, out float at, out float down); local.SendTestRawAttack(at, down, Run.Stamp);
                            Require(local.SendTestLunge(Run.Stamp), "the lunge request is sent");
                        }
                        if (keyPress == bend && bend > 0)
                        {
                            keyPress = bend + 1; keyAt = t; fistNear = 99;
                            Require(Mathf.Abs((float)held - GateRules.PunchAt(bend)) < 0.08f, "punch " + bend + " comes after " + GateRules.PunchAt(bend) + " s: " + held);
                        }
                        // The picture of a punch comes a frame after the host's step.
                        if (keyPress > 1 && view.FistShown) fistNear = Mathf.Min(fistNear, Mathf.Abs(Across(opening, view.FistAt)));
                        if (keyPress > 1 && t > keyAt + 0.15f) Require(fistNear < 0.2f, "the monster's fist comes to the bars when they bend: " + fistNear);
                    }
                    else Require(!view.FistShown, "the monster's fist shows on another computer");
                    if (bend < 2) { Require(t < 6, "the monster bends the bars twice: " + bend); break; }
                    if (Once(0, 0)) since = 0;
                    Require(gates.BowsToFront(PunchLock) == !front && Quaternion.Angle(set.Gates[PunchLock].Bends[1].localRotation, front ? Quaternion.Euler(0, 180, 0) : Quaternion.identity) < 1, "the bars bow away from the monster");
                    if (slot == Worker)
                    {
                        face = set.LockAt(PunchLock);
                        if (since > 1 && since < 1.6f) local.HoldTestGate(LanPlayer.TestGateInView);
                    }
                    if (gates.Turned(PunchLock) > 0) Require(gates.KeyInFront(PunchLock) == !front, "the key goes into the lock on the survivor's side");
                    if (since < 3.6f) break;      // the hand has brought the key back to the belt
                    Require(keyMost > 0.2f && gates.Turned(PunchLock) == 0 && Has(Worker, 0) && keys[0].Lock == 0, "client 2 turned the key and let go: " + keyMost);
                    RequireTurnSeen(slot == Worker);
                    if (slot == 0) Require(monster.HoldingGate < 0 && !view.FistShown && monster.AttackFeedbackCount == gateFeedback && monster.LungePhaseOnServer == LungePhase.Ready, "the monster swings or lunges with its fist at a gate: " + (monster.AttackFeedbackCount - gateFeedback) + ", " + monster.LungePhaseOnServer);
                    gatePunched[PunchLock] = 2;
                    RequireGates(floor); RequireKeys("two punches at a gate");
                    if (slot == Carrier) RequireGateSounds("25.5 m from the punches"); else RequireGateSounds("within 25 m of the punches", (GateSound.Punch, 2));
                    done = true;
                    break;
                }
                case "lock-break":
                {
                    // It goes on from the second punch: the third after 1.2 seconds, and after 1.8 the gate gives, heard within 25 m. Bodies, views and
                    // hits pass. All other gates stay as they are.
                    float side = LockSide(PunchLock); var opening = Opening(PunchLock); var monster = Player(0); double now = Time.fixedTimeAsDouble;
                    Vector3 walker = GatePlace(opening, -0.6f, side * 0.9f), before = GatePlace(opening, 0.6f, side * 0.9f), behind = GatePlace(opening, 0.6f, -side * 0.9f);
                    if (slot == 0)
                    {
                        if (keyStage == 0) face = GatePlace(opening, 0, 0) + Vector3.up * 1.3f;
                        if (t > 0.5f && !gates.Broken(PunchLock)) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (keyMark < 0 && monster.HoldingGate == PunchLock) keyMark = now;
                        // The fist comes up from below again and winds up: it is not at the bars with the punch of before.
                        if (keyMark >= 0 && keyPress == 0 && now - keyMark < 0.6 && view.FistShown) fistNear = Mathf.Min(fistNear, Mathf.Abs(Across(opening, view.FistAt)));
                        if (keyPress == 0 && gates.Bend(PunchLock) == 3) { keyPress = 1; Require(Math.Abs(now - keyMark - 1.2) < 0.08, "the third punch comes 1.2 s after the monster goes on: " + (now - keyMark)); Require(fistNear > 0.3f && fistNear < 99, "the monster goes on with the fist " + fistNear + " m from the bars"); }
                        if (keyPress == 1 && gates.Broken(PunchLock)) { keyPress = 2; Require(Math.Abs(now - keyMark - 1.8) < 0.08, "the gate gives 1.8 s after the monster goes on: " + (now - keyMark)); }
                    }
                    if (!gates.Broken(PunchLock)) { Require(t < 6, "the monster breaks the gate: bent " + gates.Bend(PunchLock)); break; }
                    if (Once(0, 0)) since = 0;
                    if (keyStage == 1 && since > 1)
                    {
                        keyStage = 2; keyAt = t; since = 0;
                        gatePunched[PunchLock] = 3; brokenGate = PunchLock; locksOff |= 1u << PunchLock;
                        RequireGates(floor); RequireKeys("a broken gate");
                        if (slot == Carrier) RequireGateSounds("25.5 m from the broken gate"); else RequireGateSounds("within 25 m of the broken gate", (GateSound.Punch, 1), (GateSound.Break, 1));
                        if (slot == 0) { Put(Worker, walker, "the place of a survivor who walks through the broken gate"); Put(0, behind, "the monster's place behind the broken gate"); }
                    }
                    float across = Across(opening, Player(Worker).transform.position) * side;
                    if (keyStage == 2)
                    {
                        // Client 2 walks through.
                        if (slot == Worker) { face = GatePlace(opening, -0.6f, -side * 4) + Vector3.up * 1.65f; if (since > 0.8f && across > -0.9f) axes = Vector2.up; }
                        if (since < (slot == 0 ? 3.2f : 2.5f)) break;      // the host puts them back after everyone has looked
                        Require(across < -0.5f, "a survivor walks through a broken gate: " + across);
                        keyStage = 3; keyAt = t; since = 0;
                        if (slot == 0) { Put(Worker, before, "the place before the broken gate"); gateFeedback = monster.AttackFeedbackCount; }
                    }
                    if (keyStage < 3) break;
                    // And the monster's hit goes through it.
                    if (slot == Worker) face = monster.PhysicalEye;
                    if (slot == 0) { face = Player(Worker).PhysicalEye; if (keyPress == 2 && since > 0.9f) { keyPress = 3; LookAt(local.PhysicalEye, face.Value, out float yaw, out float pitch); local.SendTestRawAttack(yaw, pitch, Run.Stamp); } }
                    if (since < (slot == 0 ? 1.8f : 2.4f)) break;
                    Require(across > 0.5f && Player(Worker).Life.Condition == SurvivorCondition.Injured, "the monster's hit lands through a broken gate: " + Player(Worker).Life.Condition);
                    if (slot == 0) Require(monster.AttackFeedbackCount == gateFeedback + 1 && monster.LastAttackResult == AttackTestResult.HitSeen, "the hit through the broken gate is a seen one: " + monster.LastAttackResult);
                    done = true;
                    break;
                }
                case "lock-stays":
                    // Nobody lifts, tugs, unlocks or closes a broken gate. Its line says so.
                    if (slot == 0 || slot == Worker)
                    {
                        face = GatePlace(Opening(PunchLock), 0, 0) + Vector3.up;
                        if (t > 0.5f) Require(local.TestGateLine == "A broken gate. It stays open.", "the line at a broken gate: " + (local.TestGateLine ?? "none"));
                        if (t > 0.5f && t < 1.8f) local.HoldTestGate(slot == 0 ? PunchLock : LanPlayer.TestGateInView);
                        Require(hold.Gate < 0, "the hands are at a broken gate: " + hold.Action);
                    }
                    if (t < 2.2f) break;
                    Require(Has(Worker, 0) && keys[0].Lock == 0, "a key was used at a broken gate");
                    RequireGates(floor); RequireGateSounds("nobody moves a broken gate");
                    done = true;
                    break;
                case "key-drop":
                {
                    // Client 1 is caught with two keys, the glasses and the paper map: everything lies around that place, and nothing covers
                    // anything. Client 2 takes the nearest thing under the look with each press of E.
                    Vector3 middle = floor.Entries[1].position + Vector3.back * 2.3f, stood = middle + Vector3.right * 0.75f;
                    if (first && slot == 0) { PutHome(Worker); Put(0, middle + Vector3.left * 0.75f, "the monster's place"); Put(Searcher, stood, "client 1's place"); }
                    if (Once(0, 1.2f) && slot == 0) local.SendTestRawAttack(90, 0, Run.Stamp);
                    // The host moves client 2 on when everyone has looked.
                    if (Once(1, slot == 0 ? 3.1f : 2.5f))
                    {
                        Require(Player(Searcher).Life.Condition == SurvivorCondition.Imprisoned, "client 1 was caught from behind: " + Player(Searcher).Life.Condition);
                        float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
                        Require(board.Lies(StoneThing.Glasses) && Flat(board.GlassesAt, stood) < 0.1f && keys.Lies(2) && keys.Lies(3) && !Run.HasFloorMap(ids[Searcher]), "the glasses, the two keys and the map lie on the floor");
                        for (int k = 2; k < 4; k++) Require(Mathf.Abs(Flat(keys[k].At, stood) - 0.3f) < 0.06f && Mathf.Abs(keys[k].At.y) < 0.05f, "gate key " + k + " lies 0.3 m beside the glasses: " + keys[k].At + " against " + stood);
                        Require(Flat(keys[2].At, keys[3].At) > 0.25f, "the two keys lie apart: " + keys[2].At + ", " + keys[3].At);
                        var map = Run.MapPickup.transform.position;
                        for (int k = 2; k < 4; k++) Require(Mathf.Abs(map.x - keys[k].At.x) > 0.29f || Mathf.Abs(map.z - keys[k].At.z) > 0.19f, "the paper map lies on gate key " + k + ": " + map + ", " + keys[k].At);
                        RequireKeys("client 1's keys on the floor");
                        if (slot == 0) { PutHome(0); PutAtKey(Worker, 2); }
                    }
                    if (slot == Worker && keyStage >= 2) face = keyStage == 2 || keyStage == 3 ? KeyOf(2) : keyStage == 4 ? board.GlassesAt : KeyOf(3);
                    if (Once(2, 4) && slot == Worker) PressOnKey(2);
                    if (Once(3, 5.4f)) Require(Has(Worker, 2) && keys.Lies(3) && board.Lies(StoneThing.Glasses), "the look at the first key takes that key: " + keys[2].Carrier + ", " + keys[3].Carrier + ", " + board.GlassesCarrier);
                    if (Once(4, 6) && slot == Worker) { Require(local.TestStoneLine != null && local.TestStoneLine != TakeKeyLine, "the look at the glasses offers " + (local.TestStoneLine ?? "nothing")); local.PressTestKnock(); }
                    if (Once(5, 7.4f)) Require(board.GlassesCarrier == ids[Worker] && keys.Lies(3), "the look at the glasses takes the glasses: " + board.GlassesCarrier + ", " + keys[3].Carrier);
                    if (Once(6, 8) && slot == Worker) PressOnKey(3);
                    if (t < 9.6f) break;      // the key also needs a moment to the belt
                    Require(Has(Worker, 0) && Has(Worker, 2) && Has(Worker, 3) && Run.GateKeysOf(ids[Worker]) == 3 && Run.Carried(ids[Worker]) == StoneThing.Glasses, "client 2 has three keys and the glasses");
                    RequireKeys("three keys at one belt"); RequireGates(floor); RequireGateSounds("nobody was at a gate");
                    keyStood = Player(Carrier).transform.position;
                    done = true;
                    break;
                }
                case "key-left":
                    // Client 3 has left with gate key 1: it lies where they stood.
                    if (t < 0.6f) break;
                    Require(keys.Lies(1) && new Vector2(keys[1].At.x - keyStood.x, keys[1].At.z - keyStood.z).magnitude < 0.4f, "the key of a survivor who left lies where they stood: " + keys[1].At + " against " + keyStood);
                    RequireKeys("the key of a survivor who left"); RequireGates(floor);
                    done = true;
                    break;
                case "lock-return":
                    // Client 3 is back as a spectator. The picture shows the gates and the keys as they are, and nothing old is heard.
                    if (t < 1) break;
                    RequireGates(floor); RequireKeys("after a return"); RequireGateSounds("after a return");
                    done = true;
                    break;
                case "key-jump":
                {
                    // The host's test key K (RoomHostJump.cs), as the monster: each press goes on to the next side of a locked gate, and round again.
                    // Then 8, which begins with the first camera in every round.
                    const float each = 0.4f;
                    turns = false;
                    if (slot != 0) { if (first) Require(!Run.TryHostKey(), "only the host jumps to a gate"); done = t > 0.4f; break; }
                    var locked = new List<int>(); for (int g = 0; g < set.Count; g++) if (gates.Locked(g)) locked.Add(g);
                    int presses = locked.Count * 2 + 1, at = Mathf.Min((int)(t / each), presses + 1);
                    if (first) keyPress = -1;
                    if (at == keyPress) break;
                    var body = Player(0).transform.position;
                    if (keyPress >= 0 && keyPress < presses)
                    {
                        int gate = locked[keyPress / 2 % locked.Count]; bool front = keyPress % (locked.Count * 2) % 2 == 0; var away = set.LockAt(gate) - body;
                        Require(set.InFront(gate, body) == front && new Vector2(away.x, away.z).magnitude < 1.7f && body.y < 0.5f, "press " + (keyPress + 1) + " of K goes to gate " + gate + (front ? ", front" : ", back") + ": " + body);
                        Require(local.TestGateLine == "A locked gate.\nHold E: punch it open" && Run.HostJumpHelp.Contains(set.Gates[gate].Name), "press " + (keyPress + 1) + " of K: the host reads " + (local.TestGateLine ?? "nothing") + " and " + Run.HostJumpHelp);
                    }
                    if (at < presses) Require(Run.TryHostKey(), "press " + (at + 1) + " of K: " + Run.HostJumpHelp);
                    else if (at == presses) Require(Run.TryHostJump(RoomTestRun.HostJump.Camera), "the host jumps to a camera");
                    else
                    {
                        var (feet, _) = JumpPlace(floor, RoomTestRun.HostJump.Camera, 0);
                        Require(new Vector2(body.x - feet.x, body.z - feet.z).magnitude < 0.3f && Run.HostJumpHelp.Contains("camera 1 "), "8 begins with the first camera in a new round: " + Run.HostJumpHelp + ", " + body);
                        PutHome(0);
                        done = true;
                    }
                    keyPress = at;
                    break;
                }
                case "lock-client-monster":
                {
                    // Another round (Scripts/LayoutChoiceFixtureCommands.txt), in which a client is the monster and the host a survivor. The client's own
                    // hold breaks a gate. The test key K brings the host to a gate key and, with that key, to a locked gate, and the host opens it.
                    const int broken = 25;
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster);
                    Require(monster > 0 && local.Life.IsFree, "a client is the monster: " + monster);
                    float side = FreeSide(Opening(broken), 0);
                    if (first && slot == 0) Put(monster, GatePlace(Opening(broken), 0, side * 0.9f), "the monster's place at the gate");
                    if (slot == 0)
                    {
                        turns = false;
                        if (Once(0, 0.5f)) { Require(Run.TryHostKey(), "K jumps to a gate key: " + Run.HostJumpHelp); Require(Run.HostJumpHelp.Contains("Jumped to a gate key."), "the host reads " + Run.HostJumpHelp); }
                        if (Once(1, 1.4f)) { Require(local.TestStoneLine == TakeKeyLine, "the host looks at the key: " + (local.TestStoneLine ?? "nothing")); local.PressTestKnock(); }
                        if (Once(2, 2.2f)) { Require(Run.GateKeysOf(ids[0]) == 1 && Run.TryHostKey(), "K jumps on to a locked gate: " + Run.HostJumpHelp); }
                        if (t > 3 && !gates.Open(FirstLock)) local.HoldTestGate(LanPlayer.TestGateInView);
                        handSeen |= view.HandShown;
                    }
                    if (slot == monster)
                    {
                        face = GatePlace(Opening(broken), 0, 0) + Vector3.up * 1.3f;
                        if (t > 0.9f && !gates.Broken(broken)) local.HoldTestGate(LanPlayer.TestGateInView);
                        handSeen |= view.FistShown;
                    }
                    Require(t < 15 || gates.Broken(broken) && gates.Open(FirstLock), "a client breaks a gate and the host opens one: " + gates.Broken(broken) + ", " + gates.Open(FirstLock));
                    if (!gates.Broken(broken) || !gates.Open(FirstLock)) break;
                    if (Once(slot == 0 ? 3 : 0, 0)) since = 0;
                    if (since < 1.2f) break;
                    locksOff = 1u << FirstLock | 1u << broken; brokenGate = broken; gatePunched[broken] = 3;
                    RequireGates(floor, FirstLock); RequireKeys("a client is the monster");
                    Require(handSeen == (slot == 0 || slot == monster) && !view.HandShown && !view.FistShown, "the hand and the fist show to those who use them");
                    float to = Vector3.Distance(local.transform.position, Opening(broken).center), from = Vector3.Distance(local.transform.position, Opening(FirstLock).center);
                    Require((to < 24 || to > 26) && (from < 11 || from > 13), "nobody stands at the edge of a sound: " + to + ", " + from);
                    bool hearsPunch = to < 25, hearsLock = from < 12;
                    RequireGateSounds("a client is the monster", (GateSound.Punch, hearsPunch ? 3 : 0), (GateSound.Break, hearsPunch ? 1 : 0), (GateSound.Lock, hearsLock ? 1 : 0), (GateSound.Latch, hearsLock ? 1 : 0));
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown step of the locked gates " + command);
                    break;
            }
            if (turns && local.Life.IsFree && !local.RejoinedSpectator)
            {
                float yaw = faceYaw, pitch = 0;
                if (face.HasValue) LookAt(local.PhysicalEye, face.Value, out yaw, out pitch);
                local.SubmitTestInput(axes, yaw, pitch);
            }
            if (done) Ack();
            return true;
        }
#endif
    }
}
