using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The door wedge (decision 137), in the test of the finds (NewFloorFindsProbe.cs). Each step that leaves a gate open or wedged uses a
    // gate of its own.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int Wood = 8;      // the first wedge among the finds
        private const int BreakGate = 8, AgainGate = 11, SplitGate = 10, TurnGate = 12, CaughtGate = 13;
        private double wedgeAt; private int wedgeHeard; private bool wedgeHeld;

        private Vector3 AtWedge(int gate, float side)
        {
            var opening = Run.GateSet.Opening(gate);
            return GatePlace(opening, Along(opening, Run.GateSet.WedgeAt(gate)) * 0.7f, side * 0.9f);
        }
        private float WedgeSide(int gate) => FreeSide(Run.GateSet.Opening(gate), Along(Run.GateSet.Opening(gate), Run.GateSet.WedgeAt(gate)) * 0.7f);
        private bool WedgeIsIn(int gate, int k) => Run.Finds[k].State == FindState.Gate && Run.Finds[k].Gate == gate;
        // The host's clock, from the moment on in which a player took this gate.
        private float HostHeld(int player, int gate)
        {
            if (Player(player).HoldingGate != gate) return -1;
            if (!wedgeHeld) { wedgeHeld = true; wedgeAt = Time.fixedTimeAsDouble; }
            return (float)(Time.fixedTimeAsDouble - wedgeAt);
        }

        private bool StepWedge(bool first)
        {
            var local = Local; var board = Run.Finds; float t = findTime; var set = Run.GateSet; var gates = Run.Gates;
            Require(set != null && FindRules.KindOf(Wood) == FindKind.Wedge && FindRules.KindOf(Wood + 2) == FindKind.Wedge, "the finds from " + Wood + " on are three wedges");
            if (first) { wedgeHeld = false; wedgeAt = 0; wedgeHeard = 0; }
            var opening = set.Opening(TestGate); float side = WedgeSide(TestGate);
            switch (command)
            {
                case "wedge-in":
                {
                    // Client 2 knocks the wedge in, in 1.5 seconds and with three blows. The button stays down after it: nothing else begins. A press of G in
                    // the middle lays down neither the glasses nor the wedge.
                    Vector3 feet = AtWedge(TestGate, side);
                    if (first && slot == 0)
                    {
                        Patient(Worker, feet, false, Wood); Run.GiveTestThings(ids[Worker], true, false);
                        Put(Searcher, AwayFrom(opening.center, GateRules.HeardMetres - 0.5f, "the wedged gate"), "the place 11.5 m from the gate");
                        Put(Carrier, AwayFrom(opening.center, GateRules.HeardMetres + 0.5f, "the wedged gate"), "the place 12.5 m from the gate");
                        Put(0, AwayFrom(opening.center, 16, "the wedged gate"), "the monster's place 16 m from the gate");
                    }
                    if (slot == Worker)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (Once(0, 0.9f)) Require(local.TestGateLine == "A heavy gate. Hold E: pull it up.\nHold the left mouse button: wedge it", "the look at the gate with a wedge reads: " + local.TestGateLine);
                        if (Down(1, 3.8f)) local.HoldTestUse();
                        if (Down(2, 4.4f)) local.HoldTestGate(TestGate);        // E goes down while the wedge goes in: it does not pull it out again
                        if (findPress == 0 && UseOf(Worker).Kind == FindKind.Wedge && UseOf(Worker).Seconds > 0.4f) { findPress = 1; local.SendTestStonePut(); local.SendTestFindPut(); }
                        if (findPress == 1 && t > 4.2f) { findPress = 2; local.SendTestStonePut(); }
                        if (UseOf(Worker).Kind == FindKind.Wedge && UseOf(Worker).Seconds > 0.6f)
                        { findLineSeen = true; Require(local.TestFindLine != null && local.TestFindLine.StartsWith("Knocking it in: blow ", StringComparison.Ordinal) && local.TestGateLine == null, "who wedges reads: " + local.TestFindLine + ", " + local.TestGateLine); }
                    }
                    if (slot == 0) { float held = HostHeld(Worker, TestGate); if (held >= 0) { findMost = held; Require(!WedgeIsIn(TestGate, Wood), "the wedge is in and the hands are still at it"); } }
                    if (UseOf(Worker).Kind == FindKind.Wedge)
                    {
                        Require(UseOf(Worker).For == TestGate && Has(Worker, Wood) && gates.Lift(TestGate) == 0, "the wedge goes into gate " + UseOf(Worker).For + " from " + board[Wood].State);
                        if (!findSeen && UseOf(Worker).Seconds > 0.8f && UseOf(Worker).Seconds < 1.3f) { findSeen = true; RequireFinds("a wedge that goes in"); }
                    }
                    if (t > 1 && t < 3.6f) Require(Run.Carried(ids[Worker]) == StoneThing.Glasses, "G lays the glasses down while the wedge goes in, at " + t);
                    if (t < 5) return false;
                    Require(Run.Carried(ids[Worker]) == StoneThing.None, "free hands lay the glasses down");
                    Require(WedgeIsIn(TestGate, Wood) && board[Wood].Front == set.InFront(TestGate, feet) && board[Wood].Hits == 0 && Run.FindOf(ids[Worker]) == FindKind.None, "the wedge is in the gate: " + board[Wood].State + " " + board[Wood].Gate + " " + board[Wood].Front);
                    Require(findSeen, "this computer saw the wedge go in");
                    if (slot == 0) Require(Mathf.Abs(findMost - GateRules.WedgeSeconds) < 0.1f, "it took " + findMost + " s");
                    if (slot == Worker) Require(findLineSeen, "client 2 reads that it knocks the wedge in");
                    RequireFinds("a wedge in the rail");
                    RequireGateSounds("the wedge goes in", (GateSound.Blow, slot == Worker || slot == Searcher ? 3 : 0)); RequireFindSounds("a wedge");
                    return true;
                }
                case "wedge-holds":
                {
                    // Nobody lifts it: client 1 holds E at the far end of the gate, and the monster on the other side for less than its first punch.
                    if (first && slot == 0)
                    {
                        Put(Searcher, GatePlace(opening, -Along(opening, set.WedgeAt(TestGate)) * 0.7f, side * 0.9f), "the far end of the gate"); Put(0, AtWedge(TestGate, -side), "the monster's place at the gate"); PutHomeNow(Worker);
                    }
                    if (slot == Searcher)
                    {
                        findFace = GatePlace(opening, -0.6f, 0) + Vector3.up * 1.2f;
                        if (Once(0, 0.9f)) Require(local.TestGateLine == "A wedge holds this gate.\nIt is out of your reach", "the far end of a wedged gate reads: " + local.TestGateLine);
                        if (Down(1, 2.6f)) local.HoldTestGate(LanPlayer.TestGateInView);
                    }
                    if (slot == 0)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (Once(0, 2.8f)) Require(local.TestGateLine == "A wedge holds this gate.\nHold E: punch it out", "the monster at a wedged gate reads: " + local.TestGateLine);
                        if (Down(3, 3.8f)) local.HoldTestGate(LanPlayer.TestGateInView);
                        findSeen |= Player(0).HoldingGate == TestGate;
                        Require(Player(Searcher).HoldingGate < 0, "client 1 has the gate from its far end");
                    }
                    Require(gates.Lift(TestGate) == 0 && !gates.Open(TestGate) && WedgeIsIn(TestGate, Wood), "a wedged gate moves: " + gates.Lift(TestGate));
                    if (t < 4.6f) return false;
                    Require(slot != 0 || findSeen && Player(0).HoldingGate < 0, "the monster had its hand at the wedge");
                    Require(board[Wood].Hits == 0, "a punch that did not land is in the wedge"); RequireFinds("a wedge that holds"); RequireGateSounds("nobody moves the gate");
                    return true;
                }
                case "wedge-out":
                {
                    // Client 1 pulls it out from the other side, in a second: it hangs at the belt. Then one with a can at the belt pulls it out: it lies
                    // at the feet. Then a cursed hand: two seconds, and it lies there too.
                    if (first && slot == 0) { Patient(Searcher, AtWedge(TestGate, -side), false); PutHomeNow(0); PutHomeNow(Worker); }
                    if (Once(0, 2.9f))
                    {
                        Require(Has(Searcher, Wood) && gates.Lift(TestGate) == 0, "client 1 has the wedge at the belt: " + board[Wood].State); RequireFinds("a wedge that was pulled out");
                        if (slot == 0) { Require(Mathf.Abs(findMost - GateRules.WedgeOutSeconds) < 0.1f, "it took " + findMost + " s"); wedgeHeld = false; }
                    }
                    if (Once(1, 3.4f) && slot == 0) { Run.GiveTestFind(ids[Searcher], 0); Run.SetTestWedge(TestGate, Wood, true); }
                    if (Once(2, 5.8f))
                    {
                        Require(Has(Searcher, 0) && board.Lies(Wood) && Flat(board[Wood].At, Player(Searcher).transform.position, 0.8f), "with a full belt it lies at the feet: " + board[Wood].State + " " + board[Wood].At);
                        RequireFinds("a wedge at the feet");
                        if (slot == 0) { Require(Mathf.Abs(findMost - GateRules.WedgeOutSeconds) < 0.1f, "it took " + findMost + " s"); wedgeHeld = false; }
                    }
                    if (Once(3, 6.3f) && slot == 0) { Run.GiveTestFind(ids[Searcher], 1); Run.GiveTestFind(ids[Searcher], Wood); Run.SetTestWedge(TestGate, Wood, true); Player(Searcher).CurseOnServer(Run.NetworkManager.ServerTime.Time + 3.7f); }
                    if (slot == 0) { float held = HostHeld(Searcher, TestGate); if (held >= 0) findMost = held; }
                    if (slot == Searcher)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (Down(1, 2.7f) || Down(3.9f, 5.6f) || Down(6.8f, 9.6f)) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (Down(1.4f, 1.8f)) { findLineSeen |= local.TestGateLine != null && local.TestGateLine.StartsWith("Pulling the wedge out\n", StringComparison.Ordinal); if (!findSeen && local.TestGateHold.Action == GateAction.WedgeOut && local.TestGateHold.Seconds > 0.35f) { findSeen = true; RequireFinds("a wedge that is pulled out"); } }
                    }
                    if (t < 10) return false;
                    Require(board.Lies(Wood) && Run.FindOf(ids[Searcher]) == FindKind.None && gates.Lift(TestGate) == 0, "a cursed hand lets it fall: " + board[Wood].State);
                    if (slot == 0) Require(Mathf.Abs(findMost - 2 * GateRules.WedgeOutSeconds) < 0.1f, "a cursed hand took " + findMost + " s");
                    if (slot == Searcher) Require(findSeen && findLineSeen, "client 1 sees and reads that it pulls the wedge out");
                    RequireGateSounds("a wedge comes out without a sound");
                    return true;
                }
                case "wedge-cannot":
                {
                    // Where a wedge does not go in. First the own computer says why, then a changed client asks all the same.
                    // 0: the far end; 1: a locked gate; 2: a wedged one; 3: with a can at the belt; 4: a cursed hand; 5: a gate that is open, and one that
                    // falls; 6: the monster; 7: the monster at a gate that client 1 holds low: it asks for a wedge there, and client 1 keeps the gate.
                    const float each = 2.4f; int part = Mathf.Min((int)(t / each), 7); float at = t - part * each;
                    if (slot == 0 && findStage == part)
                    {
                        findStage++;
                        if (part == 0) { Patient(Searcher, GatePlace(opening, -Along(opening, set.WedgeAt(TestGate)) * 0.7f, side * 0.9f), false, Wood); PutHomeNow(0); PutHomeNow(Worker); }
                        if (part == 1) Put(Searcher, AtWedge(FirstLock, WedgeSide(FirstLock)), "the place at a locked gate");
                        if (part == 2) { Put(Searcher, AtWedge(TestGate, side), "the place at the wedged gate"); Run.SetTestWedge(TestGate, Wood + 1, true); }
                        if (part == 3) { Run.GiveTestFind(ids[Worker], Wood + 1); Run.SetTestWedge(BreakGate, Wood + 1, true); Run.SetTestWedge(BreakGate, Wood, true); Run.GiveTestFind(ids[Searcher], 0); }
                        if (part == 4) { Run.GiveTestFind(ids[Searcher], Wood); Player(Searcher).CurseOnServer(Run.NetworkManager.ServerTime.Time + 2.6f); }
                        if (part == 5) Put(Worker, AtWedge(TestGate, -side), "client 2's place at the gate");
                        if (part == 6) { PutHomeNow(Worker); PutHomeNow(Searcher); Put(0, AtWedge(TestGate, side), "the monster's place at the gate"); }
                        if (part == 7) { Put(Searcher, GatePlace(opening, 0.4f, side * 0.8f), "client 1's place at the gate"); Put(0, AtWedge(TestGate, -side), "the monster's place behind the gate"); }
                    }
                    int aimed = part == 1 ? FirstLock : TestGate;
                    if (slot == Searcher && part < 6)
                    {
                        findFace = part == 0 ? GatePlace(opening, -0.6f, 0) + Vector3.up * 1.2f : set.WedgeAt(aimed);
                        if (part < 5 && at > 0.9f && at < 1.1f) local.HoldTestUse();
                        if (part < 5 && at > 1.05f && findPress == part)
                        {
                            findPress++;
                            string line = local.TestFindLine, wanted = part switch { 0 => "The place for the wedge is out of your reach", 1 => "This gate is locked already", 2 => "A wedge holds this gate already", 3 => "You are not out of breath.\nThe can stays shut", _ => "Your hand is cursed." };
                            Require(line == wanted, "part " + part + " reads: " + line);
                        }
                        if (at > 1.3f && (part < 5 ? at < 2.1f : gates.Open(TestGate) || gates.Lift(TestGate) > 0.35f)) local.HoldTestRawUse(null, aimed);
                    }
                    // Client 2 opens the gate and tugs it down again; the wish of client 1 ends before it is down.
                    if (slot == Worker && part >= 5) { findFace = set.WedgeAt(TestGate); if (at > 0.7f && at < 2.5f || at > 3.2f && at < 3.6f) { if (part == 5) local.HoldTestGate(TestGate); } }
                    // The gate is still open from part 5: one press tugs it down, the next one lifts it.
                    if (slot == Searcher && part == 7) { findFace = GatePlace(opening, 0.4f, 0) + Vector3.up * 0.8f; findCrouch = true; if (at > 0.7f && at < 1.2f && gates.Open(TestGate) || at > 2.2f && at < 5.6f) local.HoldTestGate(TestGate); }
                    if (slot == 0 && part == 7)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (at > 4.3f && at < 5.1f) local.HoldTestRawUse(null, TestGate);
                        if (at > 4.2f && at < 5.4f) Require(Player(Searcher).HoldingGate == TestGate && gates.Lift(TestGate) > 0.5f, "the monster takes a low gate and does not hold it: " + Player(Searcher).HoldingGate + ", " + gates.Lift(TestGate));
                    }
                    if (slot == 0 && part < 7)
                    {
                        Require(Player(Searcher).HoldingGate < 0, "client 1 has the hands at a gate in part " + part);
                        if (part == 6) { findFace = set.WedgeAt(TestGate); if (at > 1 && at < 2) local.HoldTestRawUse(null, TestGate); Require(Player(0).HoldingGate < 0, "the monster has a wedge"); }
                    }
                    Require(part == 3 || UseOf(Searcher).Kind == FindKind.None, "a wedge goes in, in part " + part);
                    if (part > 0 && part != 3 && at > 0.6f && at < 2.2f) Require(Has(Searcher, Wood), "client 1 still has the wedge in part " + part + ": " + board[Wood].State);
                    if (t < 7 * each + 7) return false;
                    Require(slot != Searcher || findPress == 5, "client 1 read " + findPress + " lines");
                    Require(Has(Searcher, Wood) && board.InGate(TestGate) < 0 && board.InGate(FirstLock) < 0, "no wedge went in: " + board[Wood].State);
                    return true;
                }
                case "wedge-stop":
                {
                    // Client 1 lets go after about 1.2 seconds, after two blows: the wedge is at the belt, and the gate lifts as before. Then client 1 is a
                    // changed client and looks away for a moment: the same press does not begin again.
                    if (first && slot == 0) { Patient(Searcher, AtWedge(TestGate, side), false, Wood); PutHomeNow(0); PutHomeNow(Worker); }
                    if (slot == Searcher)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (t > 1 && !findSeen) { local.HoldTestUse(); if (UseOf(Searcher).Kind == FindKind.Wedge && UseOf(Searcher).Seconds > (Simulated ? 0.72f : 1)) findSeen = true; }
                        if (Down(3.6f, 4.8f)) local.HoldTestGate(LanPlayer.TestGateInView);
                    }
                    if (Once(0, 3.4f)) { Require(Has(Searcher, Wood) && UseOf(Searcher).Kind == FindKind.None && board.InGate(TestGate) < 0, "a wedge that was let go is at the belt: " + board[Wood].State); RequireFinds("a wedge that was let go"); }
                    if (Down(3.6f, 5.4f)) findMost = Mathf.Max(findMost, gates.Lift(TestGate));
                    if (Once(1, 6.4f))
                    {
                        Require(findMost > 0.2f && gates.Lift(TestGate) == 0, "the gate lifts as before: " + findMost + ", and is down again: " + gates.Lift(TestGate));
                        RequireGateSounds("two blows, and the gate falls shut", (GateSound.Blow, slot == Searcher ? 2 : 0), (GateSound.Shut, slot == Searcher ? 1 : 0));
                    }
                    if (slot == Searcher && Down(6.6f, 9.8f)) { local.HoldTestRawUse(null, TestGate); if (Down(7.4f, 7.7f)) findFace = local.PhysicalEye * 2 - set.WedgeAt(TestGate); }
                    if (t > 6.6f && UseOf(Searcher).Kind == FindKind.Wedge) { findHandSeen = true; Require(t < 8.2f, "the same press knocks the wedge in after a look away"); }
                    if (t < 10.4f) return false;
                    Require(findHandSeen && Has(Searcher, Wood) && board.InGate(TestGate) < 0, "a wedge that the look away stopped is at the belt: " + findHandSeen + ", " + board[Wood].State);
                    return true;
                }
                case "wedge-rival":
                {
                    // The monster holds E on the other side while the wedge goes in: the wedge gets in, and then the punches begin. It lets go after the first. The
                    // punch stays in the wedge when client 1 pulls it out and has it at the belt.
                    if (first && slot == 0) { Patient(Searcher, AtWedge(TestGate, side), false, Wood); Put(0, AtWedge(TestGate, -side), "the monster's place at the gate"); PutHomeNow(Worker); }
                    bool isIn = WedgeIsIn(TestGate, Wood);
                    if (isIn) findSeen = true;
                    if (slot == Searcher)
                    {
                        findFace = set.WedgeAt(TestGate);
                        if (t > 1 && !findSeen) local.HoldTestUse();
                        if (isIn && board[Wood].Hits == 1 && Local.TestGateHold.Gate < 0) findLineSeen = true;
                        if (findLineSeen && t > 5) local.HoldTestGate(LanPlayer.TestGateInView);
                    }
                    if (slot == 0)
                    {
                        findFace = set.WedgeAt(TestGate);
                        findHandSeen |= isIn && board[Wood].Hits > 0;
                        if (t > 1.6f && !findHandSeen) local.HoldTestGate(LanPlayer.TestGateInView);
                        float held = isIn && board[Wood].Hits == 0 ? HostHeld(0, TestGate) : -1;
                        if (held >= 0) findMost = held;
                        Require(gates.Lift(TestGate) == 0, "the monster lifts a gate while a wedge goes in: " + gates.Lift(TestGate));
                    }
                    if (t < 7.4f) return false;
                    Require(findSeen && Has(Searcher, Wood) && board[Wood].Hits == 1, "the wedge got in, took a punch and is at the belt with it: " + findSeen + ", " + board[Wood].State + ", " + board[Wood].Hits);
                    if (slot == 0) Require(Mathf.Abs(findMost - GateRules.PunchAt(1)) < 0.1f, "the first punch came after " + findMost + " s");
                    RequireFinds("a punched wedge at a belt");
                    RequireGateSounds("a wedge and a punch", (GateSound.Blow, slot == 0 || slot == Searcher ? 3 : 0), (GateSound.Punch, Vector3.Distance(local.transform.position, opening.center) < GateRules.BreakHeardMetres ? 1 : 0));
                    return true;
                }
                case "wedge-wait":
                {
                    // Client 2 knocks a whole wedge into the gate from which client 1 has just pulled a punched one. Client 1 presses on the other side with that
                    // one and reads that it has to wait, and then that the gate has a wedge. The first punch of the monster comes after a whole second.
                    int fresh = Wood + 1; bool isIn = WedgeIsIn(TestGate, fresh);
                    if (first && slot == 0)
                    {
                        Require(board[Wood].Hits == 1, "client 1 has a punched wedge"); PutHomeNow(0);
                        Put(Worker, AtWedge(TestGate, side), "client 2's place at the gate"); Run.GiveTestFind(ids[Worker], fresh); Put(Searcher, AtWedge(TestGate, -side), "client 1's place at the gate");
                    }
                    if (slot != Carrier) findFace = set.WedgeAt(TestGate);
                    if (slot == Worker && Down(1, 4) && !isIn) local.HoldTestUse();
                    if (slot == Searcher && Down(1.4f, 5))
                    {
                        local.HoldTestUse();
                        if (UseOf(Worker).Kind == FindKind.Wedge && UseOf(Worker).Seconds > 1.1f && UseOf(Worker).Seconds < 1.35f) { findLineSeen = true; Require(local.TestFindLine == "Somebody has their hands on this gate.\nThe wedge has to wait", "who waits at a gate reads: " + local.TestFindLine); }
                        if (isIn && findMost == 0) findMost = t;
                        if (isIn && t > findMost + 0.2f && t < findMost + 1.4f) { findHandSeen = true; Require(local.TestFindLine == "A wedge holds this gate already", "who waits at a wedged gate reads: " + local.TestFindLine); }
                    }
                    if (Once(0, 5.2f)) { Require(isIn && board[fresh].Hits == 0 && Has(Searcher, Wood), "client 2's wedge is in: " + board[fresh].State + ", " + board[Wood].State); if (slot == 0) { PutHomeNow(Worker); Put(0, AtWedge(TestGate, side), "the monster's place at the gate"); } }
                    if (slot == 0 && t > 5.8f && isIn && board[fresh].Hits == 0) { local.HoldTestGate(LanPlayer.TestGateInView); float held = HostHeld(0, TestGate); if (held >= 0) findMost = held; }
                    findSeen |= isIn && board[fresh].Hits == 1;
                    if (Once(1, 8.6f) && slot == 0) Run.GiveTestFind(ids[Worker], fresh);       // out of the rail in one piece, so that no splinters fall
                    if (t < 9.4f) return false;
                    Require(findSeen && board[fresh].Hits < 2 && (slot != Searcher || findLineSeen && findHandSeen), "one punch into a whole wedge: " + board[fresh].Hits + ", " + findLineSeen + ", " + findHandSeen);
                    if (slot == 0) { Require(Mathf.Abs(findMost - GateRules.PunchAt(1)) < 0.1f, "the first punch came after " + findMost + " s"); Run.UseUpFindOnServer(ids[Worker]); }
                    return true;
                }
                case "wedge-break":
                {
                    // Three punches, heard within 25 m, and after four seconds the wedge is gone. The bars stay straight, and the same hold lifts the gate.
                    var at = set.Opening(BreakGate); float near = WedgeSide(BreakGate); var monster = Player(0);
                    if (first && slot == 0)
                    {
                        Run.SetTestWedge(BreakGate, Wood, set.InFront(BreakGate, AtWedge(BreakGate, -near))); Put(0, AtWedge(BreakGate, near), "the monster's place at the gate"); PutHomeNow(Worker);
                        Put(Searcher, AwayFrom(at.center, GateRules.BreakHeardMetres - 0.5f, "the wedged gate"), "the place 24.5 m from the gate"); Put(Carrier, AwayFrom(at.center, GateRules.BreakHeardMetres + 0.5f, "the wedged gate"), "the place 25.5 m from the gate");
                    }
                    int hits = board[Wood].Hits; bool gone = board[Wood].State == FindState.Gone;
                    if (slot == 0)
                    {
                        findFace = set.WedgeAt(BreakGate);
                        if (t > 1 && !gates.Open(BreakGate)) local.HoldTestGate(LanPlayer.TestGateInView);
                        float held = HostHeld(0, BreakGate);
                        if (held > 0 && !gone && hits > wedgeHeard) { wedgeHeard = hits; Require(Mathf.Abs(held - GateRules.PunchAt(hits)) < 0.1f, "punch " + hits + " comes after " + held + " s"); }
                        if (held > 0 && gone && wedgeHeard == 3) { wedgeHeard = 4; Require(Mathf.Abs(held - GateRules.BreakSeconds) < 0.1f, "the wedge breaks after " + held + " s"); }
                        if (gates.Open(BreakGate) && wedgeHeard == 4) { wedgeHeard = 5; float whole = (float)(Time.fixedTimeAsDouble - wedgeAt); Require(Mathf.Abs(whole - GateRules.BreakSeconds - GateRules.Monster.Latch) < 0.2f, "the same hold has the gate up after " + whole + " s"); }
                        if (local.TestGateHold.Action == GateAction.WedgeBreak)
                        {
                            var view = Run.TestGateView;
                            if (local.TestGateHold.Seconds > 0.4f && local.TestGateHold.Seconds < 0.9f) findLineSeen |= local.TestGateLine != null && local.TestGateLine.StartsWith("Punch 1 of 3 | Keep holding E", StringComparison.Ordinal);
                            if (hits > 0 && view.FistShown && Vector3.Distance(view.FistAt, set.WedgeAt(BreakGate)) < 0.3f) findHandSeen = true;
                        }
                    }
                    if (!gone) { Require(gates.Lift(BreakGate) == 0, "a wedged gate moves: " + gates.Lift(BreakGate)); if (hits == 2 && !findSeen) { findSeen = true; RequireFinds("a punched wedge"); } }
                    if (t < 8.4f) return false;
                    Require(gone && findSeen && gates.Open(BreakGate) && !gates.Broken(BreakGate) && gates.Bend(BreakGate) == 0, "the wedge is gone and the gate is whole and open: " + board[Wood].State + ", " + gates.Open(BreakGate) + ", " + gates.Bend(BreakGate));
                    if (slot == 0) Require(wedgeHeard == 5 && findLineSeen && findHandSeen, "the monster punches, reads it and sees its fist at the wedge: " + wedgeHeard + ", " + findLineSeen + ", " + findHandSeen);
                    if (slot == Worker) { float far = Vector3.Distance(local.transform.position, at.center); if (far > 24 && far < 26) return true; if (far > 26) RequireGateSounds("far away"); }
                    else if (slot == Carrier) RequireGateSounds("25.5 m from the wedge"); else RequireGateSounds("within 25 m of the wedge", (GateSound.Punch, 3), (GateSound.Splinter, 1));
                    return true;
                }
                case "wedge-again":
                {
                    // Client 1 holds E on the other side all the time and does not get the gate between the break and the lift; once it is open and free it
                    // tugs it down. A new wedge in the same gate
                    // holds the full time: the first punch comes after a second. A wedge with two punches breaks at another gate after one more.
                    float near = WedgeSide(AgainGate);
                    if (first && slot == 0)
                    {
                        Run.SetTestWedge(AgainGate, Wood + 1, true); Put(0, AtWedge(AgainGate, near), "the monster's place at the gate"); Put(Searcher, AtWedge(AgainGate, -near), "client 1's place at the gate"); PutHomeNow(Worker); PutHomeNow(Carrier);
                    }
                    if (slot == Searcher) { findFace = set.WedgeAt(AgainGate); if (Down(2, 7) || Down(7.6f, 8.2f)) local.HoldTestGate(AgainGate); }
                    if (slot == 0)
                    {
                        findFace = set.WedgeAt(t < 13 ? AgainGate : SplitGate);
                        if (t > 1 && t < 7 && !findSeen) local.HoldTestGate(LanPlayer.TestGateInView);
                        if (gates.Open(AgainGate)) findSeen = true;
                        if (t > 1.4f && t < 7 && !findSeen) Require(Player(Searcher).HoldingGate < 0, "client 1 takes the gate back at " + t);
                        if (Once(0, 7)) Require(findSeen && board[Wood + 1].State == FindState.Gone, "the monster had the gate open: " + findSeen + ", " + board[Wood + 1].State);
                        if (Once(1, 10)) { Require(gates.Lift(AgainGate) == 0, "client 1 has the gate down again: " + gates.Lift(AgainGate)); Run.SetTestWedge(AgainGate, Wood + 2, false); wedgeHeld = false; }
                        if (Down(10.4f, 13) && board[Wood + 2].Hits == 0) { local.HoldTestGate(LanPlayer.TestGateInView); findMost = Mathf.Max(findMost, HostHeld(0, AgainGate)); }
                        if (Once(2, 13))
                        {
                            Require(board[Wood + 2].Hits == 1 && Mathf.Abs(findMost - GateRules.PunchAt(1)) < 0.1f, "a new wedge takes its first punch after " + findMost + " s: " + board[Wood + 2].Hits);
                            Run.SetTestWedge(SplitGate, Wood, true, 2); Put(0, AtWedge(SplitGate, WedgeSide(SplitGate)), "the monster's place at the other gate"); wedgeHeld = false; findMost = 0;
                        }
                        if (t > 14 && WedgeIsIn(SplitGate, Wood)) { local.HoldTestGate(LanPlayer.TestGateInView); findMost = Mathf.Max(findMost, HostHeld(0, SplitGate)); }
                    }
                    if (t < 17) return false;
                    Require(board[Wood].State == FindState.Gone && board.InGate(SplitGate) < 0, "the punched wedge is gone: " + board[Wood].State);
                    if (slot == 0) Require(Mathf.Abs(findMost - (GateRules.BreakSeconds - GateRules.PunchAt(2))) < 0.1f, "a wedge with two punches breaks after " + findMost + " s");
                    return true;
                }
                case "wedge-turns":
                {
                    // Two survivors take turns at pulling, so that the monster on the other side never gets the gate. It does: its first punch lands within
                    // two seconds after the first one let go.
                    var at = set.Opening(TurnGate); float near = WedgeSide(TurnGate); Vector3 place = AtWedge(TurnGate, -near), way = (GatePlace(at, 1, 0) - GatePlace(at, 0, 0)).normalized;
                    if (first && slot == 0)
                    {
                        Run.SetTestWedge(TurnGate, Wood, true); Put(0, AtWedge(TurnGate, near), "the monster's place at the gate");
                        Put(Worker, place - way * 0.1f, "client 2's place at the gate"); Put(Carrier, place - way * Mathf.Sign(Along(at, place)) * 0.75f, "client 3's place at the gate"); PutHomeNow(Searcher);
                    }
                    findFace = set.WedgeAt(TurnGate);
                    if (slot == Searcher) findFace = null;
                    if (slot == Worker && Down(1, 1.8f) || slot == Carrier && Down(1.4f, 7) || slot == 0 && t > 1.2f && WedgeIsIn(TurnGate, Wood) && board[Wood].Hits == 0) local.HoldTestGate(TurnGate);
                    if (slot == 0)
                    {
                        if (Player(Worker).HoldingGate == TurnGate) { findSeen = true; wedgeAt = Time.fixedTimeAsDouble; }
                        if (board[Wood].Hits == 0 && WedgeIsIn(TurnGate, Wood)) { Require(Player(Carrier).HoldingGate < 0, "client 3 has the gate before the monster"); findMost = (float)(Time.fixedTimeAsDouble - wedgeAt); }
                    }
                    if (t < 6.5f) return false;
                    // The monster has let go after its punch, and then client 3 pulls the wedge out.
                    Require(Has(Carrier, Wood) && board[Wood].Hits == 1, "client 3 has the punched wedge in the end: " + board[Wood].State + ", " + board[Wood].Hits);
                    if (slot == 0) Require(findSeen && findMost < 1.3f, "the first punch lands " + findMost + " s after client 2 let go");
                    return true;
                }
                case "wedge-set":
                    // Before client 3 leaves the game: a wedge with two punches is in a gate.
                    if (first && slot == 0) Run.SetTestWedge(TurnGate, Wood + 1, false, 2);
                    if (t < 1.4f) return false;
                    Require(WedgeIsIn(TurnGate, Wood + 1), "the wedge is in the gate"); RequireFinds("a punched wedge in a gate");
                    return true;
                case "wedge-return":
                    // Client 3 is back and watches: it sees the wedge in the rail, and hears nothing of what was before.
                    if (t < 1.5f) return false;
                    Require(WedgeIsIn(TurnGate, Wood + 1) && board[Wood + 1].Hits == 2, "the wedge is still in the gate: " + board[Wood + 1].State + ", " + board[Wood + 1].Hits);
                    RequireFinds("a wedge after a return"); RequireGateSounds("after a return");
                    return true;
                case "wedge-caught":
                {
                    // Client 2 is caught after 0.6 seconds of pulling: the wedge stays in the gate. Client 1 is caught after 1.2 seconds of knocking: the wedge
                    // lies at the feet.
                    float near = WedgeSide(CaughtGate);
                    if (first && slot == 0)
                    {
                        Run.SetTestWedge(CaughtGate, Wood, true); Patient(Worker, AtWedge(CaughtGate, near), true); Patient(Searcher, AtWedge(TestGate, side), true, Wood + 1); PutHomeNow(0); PutHomeNow(Carrier);
                        findFrom = AtWedge(TestGate, side);
                    }
                    if (slot == Worker) { findFace = set.WedgeAt(CaughtGate); if (Down(1, 4)) local.HoldTestGate(CaughtGate); }
                    if (slot == Searcher) { findFace = set.WedgeAt(TestGate); if (Down(1, 4)) local.HoldTestUse(); }
                    if (slot == 0)
                    {
                        if (findStage == 0 && HostHeld(Worker, CaughtGate) > 0.6f) { findStage = 1; Require(Player(Worker).ReceiveHitOnServer(true), "client 2 is caught"); wedgeHeld = false; wedgeAt = 0; }
                        if (Player(Searcher).HoldingGate == TestGate) { if (findMark < 0) findMark = Time.fixedTimeAsDouble; if (Time.fixedTimeAsDouble - findMark > 1.2) Require(Player(Searcher).ReceiveHitOnServer(true), "client 1 is caught"); }
                    }
                    if (t < 5) return false;
                    Require(LifeOf(Worker) == SurvivorCondition.Imprisoned && LifeOf(Searcher) == SurvivorCondition.Imprisoned, "both are caught: " + LifeOf(Worker) + ", " + LifeOf(Searcher));
                    Require(WedgeIsIn(CaughtGate, Wood) && board.Lies(Wood + 1) && board.InGate(TestGate) < 0, "one wedge is in its gate and the other one on the floor: " + board[Wood].State + ", " + board[Wood + 1].State);
                    if (slot == 0) Require(Flat(board[Wood + 1].At, findFrom, 0.9f), "the wedge lies where client 1 was caught: " + board[Wood + 1].At);
                    RequireFinds("two wedges after two captures");
                    return true;
                }
                case "wedge-client-monster":
                {
                    // A client is the monster and the host a survivor: the host knocks a wedge in, and the monster breaks it and lifts the gate in one hold.
                    // The wedge has one punch in it already, and it keeps it: two more break it.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster);
                    if (first && slot == 0) { Patient(0, AtWedge(TestGate, side), false, Wood); Run.GiveTestFind(ids[0], Wood, 1); Put(monster, AtWedge(TestGate, -side), "the monster's place at the gate"); }
                    bool isIn = WedgeIsIn(TestGate, Wood), gone = board[Wood].State == FindState.Gone;
                    if (slot == 0 || slot == monster) findFace = set.WedgeAt(TestGate);
                    if (slot == 0 && t > 1 && !findSeen) local.HoldTestUse();
                    if (isIn) { if (!findSeen) { findSeen = true; findAt = t; } if (t > findAt + 0.5f && !findHandSeen) { findHandSeen = true; RequireFinds("the host's wedge"); } }
                    if (slot == monster && findSeen && !gates.Open(TestGate)) local.HoldTestGate(LanPlayer.TestGateInView);
                    if (t < 10) return false;
                    Require(findSeen && gone && gates.Open(TestGate) && !gates.Broken(TestGate), "the monster broke the wedge and has the gate open: " + board[Wood].State + ", " + gates.Open(TestGate));
                    if (slot == 0 || slot == monster) RequireGateSounds("at the gate", (GateSound.Blow, 3), (GateSound.Punch, 2), (GateSound.Splinter, 1));
                    return true;
                }
                case "wedge-client-rival":
                {
                    // The host is a survivor and has the lowest client ID. It and the monster hold E at a wedged gate that another survivor lets go: the
                    // monster gets it.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster), other = monster == 3 ? 2 : 3;
                    var at = set.Opening(TurnGate); float near = WedgeSide(TurnGate); Vector3 place = AtWedge(TurnGate, -near), way = (GatePlace(at, 1, 0) - GatePlace(at, 0, 0)).normalized;
                    if (first && slot == 0)
                    {
                        Run.SetTestWedge(TurnGate, Wood, true); Put(monster, AtWedge(TurnGate, near), "the monster's place at the gate");
                        Put(other, place - way * 0.1f, "client " + other + "'s place at the gate"); Put(0, place - way * Mathf.Sign(Along(at, place)) * 0.75f, "the host's place at the gate");
                    }
                    if (slot == 0 || slot == monster || slot == other) findFace = set.WedgeAt(TurnGate);
                    if (slot == other && Down(1, 1.8f) || slot == 0 && Down(1.4f, 3.4f) || slot == monster && t > 1.4f && WedgeIsIn(TurnGate, Wood) && board[Wood].Hits == 0) local.HoldTestGate(TurnGate);
                    if (slot == 0 && t < 1.6f && Player(other).HoldingGate == TurnGate) findSeen = true;
                    if (t < 4.2f) return false;
                    Require((slot != 0 || findSeen) && WedgeIsIn(TurnGate, Wood) && board[Wood].Hits == 1, "the monster comes first at a free gate: " + findSeen + ", " + board[Wood].State + ", " + board[Wood].Hits + " punches");
                    return true;
                }
                default:
                    Require(false, "unknown step of the wedge " + command);
                    return false;
            }
        }
#endif
    }
}
