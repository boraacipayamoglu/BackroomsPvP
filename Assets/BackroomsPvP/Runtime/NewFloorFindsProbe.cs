using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // The things to find on the new Floor 1 (Docs/NewFloorFindsBuildPlan.md; decision 137), in a test of its own
    // (Scripts/NewFloorFindsFixtureCommands.txt). Every computer deals from the same seeds, so each window knows where the host
    // laid the finds. The host is the monster. Nothing is heard: the test windows count the sounds.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const ulong FindSeed = 20261226;
        private const string TakeDrinkLine = "Press E to take the energy drink", FullLine = "You are not out of breath.\nThe can stays shut";
        private ulong findSeed = FindSeed;   // what the next round is dealt from
        private int findStage, findOwner, findPress;     // how far this computer is in a step; who got the find that two pressed E for; the presses of J
        private double findAt, findMark, findAtFixed;
        private float findMost, findBar, findHigh;
        private bool findSeen, findHandSeen, findLineSeen, findHeldOver;
        private Vector3 findStood, findFrom;
        private uint findSequence;
        private FindBoard findsBefore;
        private static readonly int FindSounds = Enum.GetValues(typeof(FindSound)).Length;
        private readonly int[] findSoundsBefore = new int[FindSounds];

        private void MarkFindSounds() { for (int i = 1; i < FindSounds; i++) findSoundsBefore[i] = Run.FindSounds((FindSound)i); }

        // Since the mark this computer has heard each of these so often, and nothing else of a find.
        private void RequireFindSounds(string what, params (FindSound Sound, int Times)[] heard)
        {
            for (int i = 1; i < FindSounds; i++)
            {
                int got = Run.FindSounds((FindSound)i) - findSoundsBefore[i], wanted = 0;
                foreach (var one in heard) if ((int)one.Sound == i) wanted = one.Times;
                Require(got == wanted, what + ": this computer heard " + (FindSound)i + " " + got + " times, not " + wanted);
            }
        }

        // This computer shows every find where the board has it: on the floor, at the belt or in the hand of a body, in the hands that use it, and never
        // at the own belt.
        private void RequireFinds(string what)
        {
            var board = Run.Finds; var view = Run.TestFindView;
            Require(board.Active && view != null, what + ": this computer draws the finds");
            bool hands = false;
            for (int k = 0; k < FindRules.Total; k++)
            {
                var find = board[k]; string name = what + ": find " + k; bool shown = view.FindShown(k); var at = view.FindAt(k);
                if (find.State == FindState.Gone) Require(!shown, name + " is gone and still shows");
                else if (find.State == FindState.Floor) Require(shown && Vector3.Distance(at, FindSet.OnFloor(FindRules.KindOf(k), find.At, 0).position) < 0.05f, name + " does not lie at " + find.At + ": " + shown + ", " + at);
                else
                {
                    var use = find.State == FindState.Belt ? Player(Array.IndexOf(ids, find.Carrier)).FindInUse : default; bool uses = use.Kind != FindKind.None;
                    if (find.State == FindState.Gate || use.Kind == FindKind.Wedge)
                    {
                        // In the rail of its gate, or on its way in: it may stick out a hand's breadth. The own hand is at it while it works.
                        int gate = find.State == FindState.Gate ? find.Gate : (int)use.For; bool own = find.State == FindState.Belt ? find.Carrier == EyesHere : Local.TestGateHold.Action == GateAction.WedgeOut && Local.TestGateHold.Gate == gate;
                        Require(shown && Vector3.Distance(at, Run.GateSet.WedgeAt(gate)) < 0.2f, name + " is not in the rail of gate " + gate + ": " + shown + ", " + (at - Run.GateSet.WedgeAt(gate)));
                        hands |= own;
                        continue;
                    }
                    if (use.Kind == FindKind.Bandage)
                    {
                        // Around the arm: before the eyes of the two whom it concerns, and at the body for everyone else.
                        var arm = view.ArmShown(k); bool before = find.Carrier == EyesHere || use.For == EyesHere;
                        var from = before ? Local.LocalCamera.transform.position : Player(Array.IndexOf(ids, use.For)).transform.position;
                        Require(shown && arm.Shown && Vector3.Distance(at, arm.At) < 0.8f && (before ? Vector3.Distance(at, from) < 0.9f : Flat(at, from, 1.3f) && at.y - from.y > 0.8f && at.y - from.y < 1.8f),
                            name + " is not around the arm of " + use.For + ": " + shown + ", " + arm + ", " + (at - from));
                        hands |= before;
                        continue;
                    }
                    if (view.ArmShown(k).Shown) Require(false, name + " is not in use and its arm still shows");
                    hands |= find.Carrier == EyesHere && (uses || Run.TestPictureHand.Thing == HandRules.Of(k) && Run.TestPictureHand.Way > 0);
                    RequireInHands(name, find.Carrier, shown, at, uses ? 1.2f : 0.5f, uses ? HandRules.Empty : HandRules.Of(k));
                }
            }
            Require(view.HandShown == hands, what + ": the hand before the eyes shows: " + view.HandShown);
        }

        // One step: what the hands of this computer's player do now.
        private float findTime, findYaw; private Vector3? findFace; private Vector2 findAxes; private bool findSprint, findCrouch, findTurns;      // findTurns: the test holds the view
        private bool Once(int stage, float at) { if (findStage != stage || findTime < at) return false; findStage++; findAt = findTime; return true; }
        // The next turn of the wheel in this step is due.
        private bool Turned(int turn, float at) { if (findTurn != turn || findTime < at) return false; findTurn++; return true; }
        private int findTurn; private Vector3 findKept;       // where the host took a find away from for a moment
        private bool Down(float from, float to) => findTime >= from && findTime < to;
        private Vector3 FindOn(int k) => Run.Finds[k].At + Vector3.up * FindSet.Lift;
        private FindKind AtBelt(int player, int loop = 0) => FindRules.KindOf(Run.Finds.At(ids[player], loop));
        private bool Has(int player, int k) => Run.Finds[k].State == FindState.Belt && Run.Finds[k].Carrier == ids[player];
        private void PutAt(int player, Vector3 thing, string what) { Require(Beside(thing, out var feet), "a free place beside " + what + " at " + thing); Player(player).ResetForRunOnServer(feet); }
        private void PutHomeNow(int player) { Require(session.Rooms.NewFloorLayout.TryGetEntry(Run.Lobby, ids[player], out var entry), "the entry of player " + player); Player(player).ResetForRunOnServer(entry); }
        private void PressOn(int k, string line = null)
        {
            line ??= "Press E to take " + FindSet.NameOf(FindRules.KindOf(k));
            Require(Local.TestStoneLine == line, "the look at find " + k + " reads: " + (Local.TestStoneLine ?? "nothing"));
            Local.PressTestKnock();
        }
        // Client 2 in Cell Row, with room to run, and the others where the test wants them.
        private void PutInRow(float searcher, float carrier) { Put(Worker, InRow(13), "the place in Cell Row"); Put(Searcher, InRow(searcher), "client 1's place in Cell Row"); Put(Carrier, InRow(carrier), "client 3's place in Cell Row"); }
        private void RunAhead(float from, float to) { if (Down(from, to)) { findAxes.y = 1; findSprint = true; } }       // out of breath, a little
        private static bool Flat(Vector3 a, Vector3 b, float metres) => new Vector2(a.x - b.x, a.z - b.z).magnitude < metres;

        private static readonly string[] FindSteps = { "find-", "drink", "bandage-", "wedge-", "stun-" };
        private bool StepNewFloorFinds()
        {
            if (findHeldOver && Local != null) { if (slot == Worker) Local.HoldTestUse(); if (slot == Searcher) Local.HoldTestRawUse(); }        // over the end of a round
            if (bandageHeldOver && Local != null && slot == Searcher) Local.HoldTestUse();
            if (!Array.Exists(FindSteps, step => command.StartsWith(step, StringComparison.Ordinal)) && !IsHandStep(command)) return false;
            if ((command == "find-left" || command == "bandage-left") && slot == Carrier && !manager.IsListening) { Ack(); return true; }     // away
            var local = Local;
            if (Run == null || local == null) return true;
            float t = (float)Elapsed;
            bool first = !acted;
            acted = true;
            if (first)
            {
                findStage = findPress = findTurn = 0; findAt = 0; findMark = -1; findMost = findHigh = 0; findBar = 1; findSeen = findHandSeen = findLineSeen = false;
                findsBefore = Run.Finds;
                // Who comes back hears nothing of what was before: find-return counts from the last step that this computer saw.
                if (command != "find-return") { MarkFindSounds(); MarkGateSounds(); }
            }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the test: " + stoneError);
            if (command == "find-other-deal")
            {
                // The next round is dealt from other seeds, and the one after it from the first ones again.
                bool other = findSeed == FindSeed;
                findSeed = other ? FindSeed + 1 : FindSeed; keySeed = other ? KeySeed + 1 : KeySeed; stoneSeed = other ? StoneSeed + 1 : StoneSeed;
                Ack();
                return true;
            }
            var board = Run.Finds; var view = Run.TestFindView;
            bool done = false;
            findTime = t; findFace = null; findYaw = 90; findAxes = Vector2.zero; findSprint = findCrouch = false; findTurns = true;
            float since = t - (float)findAt;
            if (command == "find-old")
            {
                // Today's floors have no finds: nothing lies there, and the mouse button uses nothing.
                Require(!local.Bar.Shown && !local.HasBar && Run.ItemPictures == null, "a floor of today has a bar");
                Require(Run.FindSetShown == null && view == null && !board.Active && !Run.HasFind(local.OwnerClientId, FindKind.Drink), "a floor of today has finds");
                if (Down(0.4f, 1.2f)) local.HoldTestUse();
                if (Once(0, 0.8f)) { local.SendTestFindTake(0, 90, 0); local.SendTestFindPut(0); }
                Require(local.FindInUse.Kind == FindKind.None && local.TestFindLine == null, "hands use a find on a floor of today");
                if (local.Life.IsFree && !local.RejoinedSpectator) local.SubmitTestInput(findAxes, findYaw);
                if (t > 1.8f) { RequireFindSounds("a floor of today"); Ack(); }
                return true;
            }
            var floor = session.Rooms.NewFloorLayout; var set = Run.FindSetShown; var spots = Run.StoneSetShown; var gates = Run.GateSet;
            Require(Run.PvpRunning && floor != null && set != null && set == floor.Finds && gates != null && spots != null && session.Rooms.ShownLayout == floor, "the new floor shows its finds in a round");
            Require(view != null, "this computer draws the finds");
            var use = local.FindInUse;

            void SendTake(int k, float turned = 0) { LookAt(local.PhysicalEye, FindOn(k % FindRules.Total), out float yaw, out float pitch); local.SendTestFindTake(k, yaw + turned, pitch); }

            switch (command)
            {
                case "find-deal":
                {
                    // A round lays every find in a free place of its own: where no key, no glasses and no rolled sheet lie. A place behind a locked
                    // gate always holds something.
                    if (t < 0.6f) break;
                    var stones = StonePuzzleDeal.Create(stoneSeed, StoneRules.Spots);
                    var keys = GateKeyDeal.Create(keySeed, gates.KeySectors, stones.GlassesSpot, stones.SheetSpot);
                    var places = RoomTestRun.DealFinds(set, findSeed, stones, keys, out int gun);
                    Require(places.Length + (gun >= 0 ? 1 : 0) == FindRules.Total, "the deal has every find: " + places.Length + ", gun " + gun);
                    for (int k = 0; k < FindRules.Total; k++)
                    {
                        var at = k < places.Length ? set.Place(places[k]) : set.GunPlace(gun);
                        Require(board.Lies(k) && Vector3.Distance(board[k].At, at) < 0.01f, "find " + k + " lies at " + at + ": " + board[k].State + ", " + board[k].At);
                        for (int key = 0; key < GateRules.Keys; key++) Require(!Flat(at, Run.GateKeys[key].At, 0.5f), "find " + k + " lies on gate key " + key);
                        Require(!Flat(at, Run.Stones.GlassesAt, 0.5f) && !Flat(at, Run.Stones.SheetAt, 0.5f), "find " + k + " lies on a thing of the puzzle");
                    }
                    for (int k = FindRules.Total; k < FindRules.MaxFinds; k++) Require(board[k].State == FindState.Gone, "find " + k + " is not in this round");
                    for (ulong seed = 1; seed <= 200; seed++)
                    {
                        var deal = RoomTestRun.DealFinds(set, seed, stones, keys, out _);
                        for (int k = 0; k < deal.Length; k++)
                        {
                            int place = deal[k];
                            Require(place != stones.GlassesSpot && place != stones.SheetSpot && Array.IndexOf(keys, place) < 0, "deal " + seed + " lays a find on another thing at place " + place);
                            Require(FindRules.KindOf(k) != FindKind.Drink || Array.IndexOf(set.Sure, place) < 0, "deal " + seed + " lays an energy drink behind a locked gate");
                        }
                    }
                    foreach (int sure in set.Sure)
                    {
                        bool holds = false;
                        for (int k = 0; k < FindRules.Total; k++) holds |= Flat(board[k].At, set.Place(sure), 0.1f);
                        Require(holds, "nothing lies behind the locked gate in " + set.PlaceNames[sure]);
                    }
                    Require(use.Kind == FindKind.None && local.TestFindLine == null, "hands use a find at the start of a round");
                    RequireFinds("the start of a round"); RequireFindSounds("the start of a round");
                    done = true;
                    break;
                }
                case "find-take":
                    // A press of E takes the find under the look. It hangs at the belt: out of the own picture, at the hip for everyone else, the
                    // monster too.
                    if (first && slot == 0) PutAt(Worker, board[0].At, "find 0");
                    if (slot == Worker && board.Lies(0)) findFace = FindOn(0);
                    if (Once(0, 0.9f) && slot == Worker) PressOn(0, TakeDrinkLine);
                    if (t < 2.6f) break;
                    Require(Has(Worker, 0) && AtBelt(Worker) == FindKind.Drink, "client 2 took the can: " + board[0].Carrier);
                    if (Once(1, 2.6f)) RequireFinds("client 2 has a can");
                    // For the next step a second one hangs beside it: the belt is full.
                    if (Once(2, 3.2f) && slot == 0) { findKept = board[3].At; Run.AddTestFind(ids[Worker], 3); }
                    if (t < 4) break;
                    Require(Has(Worker, 3) && board[3].Loop == 1, "a second can hangs in the second loop: " + board[3].State + " " + board[3].Loop); RequireFinds("client 2 has two cans");
                    done = true;
                    break;
                case "find-cannot":
                {
                    // The monster takes none, nor does a survivor from 2.2 m, a survivor who looks away or a cursed hand. What hangs at a belt and what
                    // is no find cannot be taken, and who has two cans takes no third one. A changed client sends all of it.
                    if (first && slot == 0)
                    {
                        var places = AllBeside(board[1].At);
                        Require(places.Count >= 2, "two free places beside find 1 at " + board[1].At + ": " + places.Count);
                        Put(Worker, places[0], "the first place at find 1"); Put(0, places[1], "the second place at find 1");
                        Put(Carrier, AwayFrom(board[1].At, 2.2f, "find 1", true), "the place 2.2 m from find 1");
                        PutAt(Searcher, board[2].At, "find 2");
                    }
                    if (slot != Searcher) findFace = FindOn(1); else findFace = FindOn(2);
                    Require(board.Equals(findsBefore), "a find was taken or moved");
                    if (Once(0, 1))
                    {
                        if (slot == 0) { Require(local.TestStoneLine == null, "the monster reads " + local.TestStoneLine); local.PressTestKnock(); }
                        if (slot == Carrier) { Require(local.TestStoneLine == null, "a survivor 2.2 m away reads " + local.TestStoneLine); SendTake(1); }
                        if (slot == Worker) PressOn(1, "You have two like this at your belt.");
                    }
                    if (Once(1, 1.5f)) { if (slot == 0) SendTake(1); if (slot == Carrier) SendTake(0); if (slot == Worker) SendTake(1); if (slot == Searcher) SendTake(2, 90); }
                    if (Once(2, 1.8f)) { if (slot == Carrier) SendTake(FindRules.MaxFinds); if (slot == Searcher) SendTake(FindRules.MaxFinds - 1); }
                    if (Once(3, 2.1f) && slot == 0) Player(Searcher).CurseOnServer(Run.NetworkManager.ServerTime.Time + 2.4);
                    if (Once(4, 2.9f) && slot == Searcher) { Require(local.CurseLeft > 0, "client 1's hand is cursed"); local.PressTestKnock(); }
                    if (Once(5, 3.3f) && slot == Searcher) SendTake(2);
                    if (t < 5) break;
                    Require(local.CurseLeft == 0, "the curse is over");
                    RequireFinds("nobody took a find");
                    done = true;
                    break;
                }
                case "find-two-hands":
                {
                    // Clients 1 and 3 press E on the same find at the same moment: one of them has it. The other one then takes the next one.
                    if (first && slot == 0)
                    {
                        var places = AllBeside(board[1].At);
                        Put(Searcher, places[0], "the first place at find 1"); Put(Carrier, places[1], "the second place at find 1");
                        PutHomeNow(0); PutHomeNow(Worker); Run.LayTestFind(3, findKept);
                    }
                    bool presses = slot == Searcher || slot == Carrier; int next = findStage < 2 ? 1 : 2;
                    if (presses && board.Lies(next)) findFace = FindOn(next);
                    if (Once(0, 1) && presses)
                    {
                        if (board.Lies(1)) PressOn(1);
                        else { LookAt(local.PhysicalEye, findsBefore[1].At + Vector3.up * FindSet.Lift, out float yaw, out float pitch); local.SendTestFindTake(1, yaw, pitch); }
                    }
                    if (Once(1, 2.4f))
                    {
                        Require(Has(Searcher, 1) != Has(Carrier, 1) && (AtBelt(Searcher) == FindKind.None) != (AtBelt(Carrier) == FindKind.None), "one of the two has the find: " + board[1].Carrier);
                        findOwner = Has(Searcher, 1) ? Searcher : Carrier;
                        if (slot == 0) PutAt(Searcher + Carrier - findOwner, board[2].At, "find 2");
                    }
                    if (Once(2, 3.4f) && slot == Searcher + Carrier - findOwner) PressOn(2);
                    if (t < 5) break;
                    Require(Has(findOwner, 1) && Has(Searcher + Carrier - findOwner, 2) && Has(Worker, 0), "three survivors have a can: " + board[0].Carrier + ", " + board[1].Carrier + ", " + board[2].Carrier);
                    RequireFinds("three cans at three belts");
                    done = true;
                    break;
                }
                case "find-put":
                    // Client 2 also takes the glasses. They go onto the face, and the can stays in the hand. With their place chosen G lays them down, and with
                    // the can chosen the can; E takes the can again.
                    if (first && slot == 0) PutAt(Worker, Run.Stones.GlassesAt, "the glasses");
                    if (slot == Worker && findStage < 2) findFace = Run.Stones.GlassesAt;
                    if (Once(0, 0.9f) && slot == Worker) { Require(local.TestStoneLine != null && local.TestStoneLine.Contains("glasses"), "the look at the glasses reads: " + (local.TestStoneLine ?? "nothing") + ", from " + local.transform.position + " to " + findFace); local.PressTestKnock(); }
                    // Client 2 goes on when every computer has looked.
                    if (Once(1, 2)) { Require(Run.Carried(ids[Worker]) == StoneThing.Glasses && Has(Worker, 0), "client 2 has the glasses and the can: " + Run.Carried(ids[Worker]) + ", " + board[0].State); RequireFinds("a can beside the glasses"); }
                    if (slot == Worker) { if (Turned(0, 2.3f)) local.TurnTestWheel(1); if (Turned(1, 3.7f)) local.TurnTestWheel(1); }
                    if (Once(2, 2.6f) && slot == Worker) local.PressTestLay();
                    if (Once(3, 3.5f)) Require(Run.Carried(ids[Worker]) == StoneThing.None && Has(Worker, 0), "G lays the glasses down");
                    if (Once(4, 4) && slot == Worker) local.PressTestLay();
                    if (Once(5, 5))
                    {
                        float beside = Vector3.Distance(board[0].At, new Vector3(Player(Worker).transform.position.x, board[0].At.y, Player(Worker).transform.position.z));
                        Require(board.Lies(0) && beside > 0.25f && beside < 0.45f && Mathf.Abs(board[0].At.y) < 0.05f, "the can lies beside the feet: " + board[0].At + ", " + beside);
                        RequireFinds("a can that was put down");
                    }
                    if (slot == Worker && findStage >= 6 && board.Lies(0)) findFace = FindOn(0);
                    if (Once(6, 5.8f) && slot == Worker) PressOn(0);
                    if (Once(7, 7.4f)) { Require(Has(Worker, 0), "client 2 took the can again"); RequireFinds("a can that was taken again"); RequireFindSounds("no can was opened"); }
                    // On the same spot client 2 lays down the can and then a bandage: the two lie apart.
                    if (Once(8, 7.8f) && slot == Worker) local.PressTestLay();
                    if (Once(9, 8.6f) && slot == 0) Run.GiveTestFind(ids[Worker], Roll);
                    if (Once(10, 9.4f) && slot == Worker) local.PressTestLay();
                    if (t < 10.4f) break;
                    Require(board.Lies(0) && board.Lies(Roll) && !Flat(board[0].At, board[Roll].At, 0.25f), "two finds that were laid down on one spot lie apart: " + board[0].At + ", " + board[Roll].At);
                    done = true;
                    break;
                case "find-drop":
                {
                    // Client 1 is caught with a can, two gate keys, the glasses and the paper map: everything lies on the spot, for the others too, and
                    // nothing covers anything.
                    Vector3 middle = floor.Entries[1].position + Vector3.back * 2.3f, stood = middle + Vector3.right * 0.75f; int own = findOwner == Searcher ? 1 : 2;
                    if (first && slot == 0) { PutHomeNow(Worker); PutHomeNow(Carrier); Put(0, middle + Vector3.left * 0.75f, "the monster's place"); Put(Searcher, stood, "client 1's place"); Run.GiveTestThings(ids[Searcher], true, true, 0, 1); }
                    if (Once(0, 1)) { Require(Run.GateKeysOf(ids[Searcher]) == 2 && Run.HasFloorMap(ids[Searcher]) && Run.Carried(ids[Searcher]) == StoneThing.Glasses, "client 1 has it all"); }
                    if (Once(1, 1.6f) && slot == 0) local.SendTestRawAttack(90, 0, Run.Stamp);
                    if (t < 3.5f) break;
                    var lie = new[] { board[own].At, Run.GateKeys[0].At, Run.GateKeys[1].At, Run.Stones.GlassesAt }; var paper = Run.MapPickup.transform.position;
                    Require(Run.GateKeys.Lies(0) && Run.GateKeys.Lies(1) && Run.Stones.Lies(StoneThing.Glasses) && !Run.HasFloorMap(ids[Searcher]), "the keys, the glasses and the map lie on the floor");
                    for (int a = 0; a < lie.Length; a++)
                    {
                        Require(Mathf.Abs(paper.x - lie[a].x) > 0.29f || Mathf.Abs(paper.z - lie[a].z) > 0.19f, "the paper map lies on thing " + a + ": " + paper + ", " + lie[a]);
                        for (int b = 0; b < a; b++) Require(!Flat(lie[a], lie[b], 0.25f), "things " + a + " and " + b + " lie on each other: " + lie[a] + ", " + lie[b]);
                    }
                    Require(Player(Searcher).Life.Condition == SurvivorCondition.Imprisoned, "client 1 was caught from behind: " + Player(Searcher).Life.Condition);
                    Require(board.Lies(own) && Flat(board[own].At, stood, 0.45f) && Mathf.Abs(board[own].At.y) < 0.05f, "the can of a caught survivor lies where they stood: " + board[own].At + " against " + stood);
                    RequireFinds("the can of a caught survivor");
                    findStood = Player(Carrier).transform.position;
                    done = true;
                    break;
                }
                case "find-left":
                {
                    // Client 3 has left with a can: it lies where they stood.
                    int own = findOwner == Carrier ? 1 : 2;
                    if (t < 0.6f) break;
                    Require(board.Lies(own) && Flat(board[own].At, findStood, 0.45f), "the can of a survivor who left lies where they stood: " + board[own].At + " against " + findStood);
                    RequireFinds("the can of a survivor who left");
                    done = true;
                    break;
                }
                case "find-return":
                {
                    // Client 3 is back as a spectator. The picture shows the finds as they are, nothing old is heard, and a spectator takes and uses none.
                    if (Once(0, 1)) { RequireFinds("after a return"); RequireFindSounds("after a return"); }
                    if (slot == Carrier && Down(1.2f, 2)) local.HoldTestUse();
                    if (Once(1, 1.5f) && slot == Carrier) { Require(local.RejoinedSpectator && local.TestStoneLine == null, "a spectator reads " + (local.TestStoneLine ?? "nothing")); local.SendTestFindTake(3, 90, 60); local.SendTestFindPut(3); }
                    if (t < 2.4f) break;
                    Require(board.Equals(findsBefore) && use.Kind == FindKind.None, "a spectator took or used a find");
                    done = true;
                    break;
                }
                case "find-jump":
                {
                    // The host's test key J (RoomHostJump.cs), as the monster: each press goes on to the next find that lies somewhere, and round again.
                    const float each = 0.4f;
                    findTurns = false;
                    if (slot != 0) { if (first) Require(!Run.TryHostFind(), "only the host jumps to a find"); done = t > 0.4f; break; }
                    var lie = new List<int>(); for (int k = 0; k < FindRules.Total; k++) if (board.Lies(k)) lie.Add(k);
                    int presses = lie.Count + 1, at = Mathf.Min((int)(t / each), presses);
                    if (first) findPress = -1;
                    if (at == findPress) break;
                    if (findPress >= 0)
                    {
                        int k = lie[findPress % lie.Count]; var body = Player(0).transform.position;
                        Require(Flat(board[k].At, body, 1.1f) && body.y < 0.5f && Run.HostJumpHelp.Contains("Jumped to " + FindSet.NameOf(FindRules.KindOf(k))), "press " + (findPress + 1) + " of J goes to find " + k + ": " + body + ", " + Run.HostJumpHelp);
                    }
                    if (at < presses) Require(Run.TryHostFind(), "press " + (at + 1) + " of J: " + Run.HostJumpHelp);
                    else { PutHomeNow(0); done = true; }
                    findPress = at;
                    break;
                }
                case "drink-gather":
                {
                    // Before the drinks: each survivor takes a can.
                    int own = slot == Worker ? 0 : slot == Searcher ? 1 : slot == Carrier ? 2 : -1;
                    if (first && slot == 0) { PutAt(Worker, board[0].At, "find 0"); PutAt(Searcher, board[1].At, "find 1"); PutAt(Carrier, board[2].At, "find 2"); }
                    if (own >= 0 && board.Lies(own)) findFace = FindOn(own);
                    if (Once(0, 0.9f) && own >= 0) PressOn(own);
                    if (t < 2.6f) break;
                    Require(Has(Worker, 0) && Has(Searcher, 1) && Has(Carrier, 2), "three survivors have a can");
                    RequireFinds("three cans at three belts");
                    done = true;
                    break;
                }
                case "drink-full":
                    // With a full bar the can stays shut, and the line says why. The button stays down and client 2 sprints: the can still stays shut.
                    if (first && slot == 0) PutInRow(24, 26);
                    if (slot == Worker)
                    {
                        if (Down(0.9f, 4)) local.HoldTestUse();
                        findLineSeen |= local.TestFindLine == FullLine;
                        RunAhead(2, 3);
                        findBar = Mathf.Min(findBar, local.StaminaFraction);
                    }
                    Require(Player(Worker).FindInUse.Kind == FindKind.None && Has(Worker, 0), "a survivor with a full bar opens the can");
                    if (t < 4.6f) break;
                    Require(slot != Worker || findLineSeen && findBar < 0.8f, "client 2 reads why the can stays shut, and sprints: " + findLineSeen + ", " + findBar);
                    RequireFinds("a can that stays shut"); RequireFindSounds("a can that stays shut");
                    done = true;
                    break;
                case "drink-stop":
                    // Out of breath, client 2 lets go after a second: the can is still full and back at the belt, and the bar is not.
                    if (first && slot == 0) PutInRow(24, 26);
                    if (slot == Worker)
                    {
                        RunAhead(0.9f, 2);
                        if (Down(2.3f, 3.3f)) local.HoldTestUse();
                        if (use.Kind == FindKind.Drink) { findMost = Mathf.Max(findMost, use.Seconds); findLineSeen |= local.TestFindLine != null && local.TestFindLine.StartsWith("Drinking\n", StringComparison.Ordinal); }
                    }
                    if (Once(0, 3)) { findSeen = Player(Worker).FindInUse.Kind == FindKind.Drink; Require(findSeen, "client 2 does not drink"); RequireFinds("client 2 drinks"); }
                    if (t < 4.4f) break;
                    Require(Has(Worker, 0) && Player(Worker).FindInUse.Kind == FindKind.None, "a can that was let go is not at the belt");
                    Require(slot != Worker || findLineSeen && findMost > 0.6f && findMost < 1.4f && local.StaminaFraction < 0.9f, "client 2 drank for " + findMost + " s, line " + findLineSeen + ", bar " + local.StaminaFraction);
                    RequireFinds("a can that was let go");
                    done = true;
                    break;
                case "drink":
                {
                    // Client 2 runs the bar empty and drinks. After 1.5 seconds the bar is full, the can is gone, and a held Shift sprints at once. During
                    // the drink the body walks 4 m/s and does not jump. Everyone sees the can at the mouth.
                    var body = Player(Worker); var at = body.transform.position; double now = Time.fixedTimeAsDouble;
                    if (first && slot == 0) { PutInRow(37, 39); Put(Worker, InRow(13), "the start of the run"); }
                    if (slot == Worker)
                    {
                        if (Down(0.9f, 4.3f)) { findAxes.y = 1; findSprint = true; }
                        if (t > 4.2f) findYaw = 270;
                        if (t > 4.6f && findStage == 0) { findBar = Mathf.Min(findBar, local.StaminaFraction); local.HoldTestUse(); findAxes.y = 1; findSprint = true; if (use.Seconds > 0.6f && use.Seconds < 0.8f) local.PressTestJump(); }
                        if (findStage > 0) { findAxes.y = 1; findSprint = findStage < 2; }
                    }
                    var (kind, seconds) = (body.FindInUse.Kind, body.FindInUse.Seconds);
                    if (kind == FindKind.Drink)
                    {
                        if (seconds > 0.3f && findMark < 0) { findMark = now; findFrom = at; }
                        findMost = Mathf.Max(findMost, seconds); findHigh = Mathf.Max(findHigh, at.y);
                        if (slot == 0 && findMark > 0 && now - findMark > 0.79 && !findLineSeen)
                        {
                            findLineSeen = true;
                            float speed = Vector3.Distance(at, findFrom) / (float)(now - findMark);
                            Require(speed > 3.8f && speed < 4.15f, "who drinks walks at " + speed + " m/s");
                        }
                        if (!findSeen && seconds > 0.9f) { findSeen = true; RequireFinds("client 2 drinks"); }
                    }
                    if (findStage == 0 && board[0].State == FindState.Gone) { findStage = 1; findAt = t; findMark = now; findFrom = at; }
                    if (Once(1, (float)findAt + 0.8f))
                    {
                        float speed = Vector3.Distance(at, findFrom) / (float)(now - findMark);
                        if (slot == 0) Require(findLineSeen && speed > 5.1f && speed < 5.7f, "client 2 sprints at once after the can, at " + speed + " m/s");
                        if (slot == Worker) Require(findBar < 0.05f && local.StaminaFraction > 0.65f, "the bar was empty and is full after the can: " + findBar + ", " + local.StaminaFraction);
                    }
                    if (findStage < 2 || since < 0.8f) break;
                    Require(findSeen && findMost > 1.2f && findMost < 1.75f && findHigh < 0.3f, "client 2 drank for " + findMost + " s, as high as " + findHigh + " m");
                    RequireFinds("a can that is empty");
                    if (slot == Worker) RequireFindSounds("the own can", (FindSound.Open, 1), (FindSound.Gulp, 3));
                    done = true;
                    break;
                }
                case "drink-heard":
                    // The can is heard within 6 m and nowhere else. Client 2 lets go after the second gulp, in time for a can that is still full.
                    if (first && slot == 0) { Put(Worker, InRow(24), "the place in Cell Row"); Put(Searcher, InRow(29.5f), "the near listener"); Put(Carrier, InRow(17.4f), "the far listener"); Put(0, InRow(30.6f), "the monster, far"); }
                    if (Once(0, 0.6f) && slot == 0) Player(Worker).SetTestStamina(0.2f);
                    if (slot == Worker && t > 1 && findMost < (Simulated ? 0.7f : 0.9f)) { local.HoldTestUse(); findMost = Mathf.Max(findMost, use.Seconds); }
                    if (t < 3.6f) break;
                    Require(Has(Worker, 0), "client 2 still has the can");
                    int gulps = Run.FindSounds(FindSound.Gulp) - findSoundsBefore[(int)FindSound.Gulp]; bool near = slot == Worker || slot == Searcher;
                    Require(near ? gulps >= 1 && gulps <= 3 : gulps == 0, "a can 5.5 m or 6.6 m away: " + gulps + " gulps");
                    RequireFindSounds("a can 5.5 m or 6.6 m away", (FindSound.Open, near ? 1 : 0), (FindSound.Gulp, gulps));
                    RequireFinds("a can that was let go");
                    done = true;
                    break;
                case "drink-cannot":
                {
                    // A cursed hand opens no can. Hands at a gate do not either: the gate stays up, and when E is let go with the button still down
                    // the can stays shut as well.
                    var opening = gates.Opening(TestGate);
                    if (first && slot == 0)
                    {
                        PutInRow(30, 33); Put(Worker, GatePlace(opening, 0, FreeSide(opening, 0) * 0.9f), "the place at the test gate");
                        Player(Worker).SetTestStamina(0.2f); Player(Worker).CurseOnServer(Run.NetworkManager.ServerTime.Time + 1.8);
                    }
                    if (slot == Worker)
                    {
                        findFace = GatePlace(opening, 0, 0) + Vector3.up;
                        if (Down(0.7f, 1.4f)) { local.HoldTestUse(); findLineSeen |= local.TestFindLine == "Your hand is cursed."; }
                        if (Down(2.4f, 4)) local.HoldTestGate(TestGate);
                        if (Down(3.2f, 5)) local.HoldTestUse();
                    }
                    Require(Player(Worker).FindInUse.Kind == FindKind.None && Has(Worker, 0), "a cursed hand or a hand at a gate opens a can");
                    if (Once(0, 3.8f)) { Require(Run.GateLift(TestGate) > 0.2f, "client 2 lifts the gate: " + Run.GateLift(TestGate)); if (slot == Worker) Require(findLineSeen && local.TestGateHold.Gate == TestGate, "client 2 reads that the hand is cursed: " + findLineSeen); }
                    if (t < 6) break;
                    RequireFinds("a can that stays shut"); RequireFindSounds("a can that stays shut");
                    done = true;
                    break;
                }
                case "drink-busy":
                {
                    // Hands that drink do nothing else. Beside a gate key, and then at the paper map, client 2 drinks; a changed client sends G, the key and
                    // the map meanwhile. Nothing moves, and the can is there once.
                    if (first && slot == 0) { PutHomeNow(Searcher); PutHomeNow(Carrier); PutHomeNow(0); PutAt(Worker, Run.GateKeys[0].At, "gate key 0"); }
                    if (Once(0, 0.5f) && slot == 0) Player(Worker).SetTestStamina(0.2f);
                    if (Once(1, 2.4f) && slot == 0) { Put(Worker, floor.MapHome.position + floor.MapHome.forward * 1.1f + Vector3.down * (floor.MapHome.position.y - 0.1f), "the place at the paper map"); Player(Worker).SetTestStamina(0.2f); }
                    if (slot == Worker)
                    {
                        findFace = findStage < 2 ? Run.GateKeys[0].At + Vector3.up * FloorGateSet.KeyLift : Run.MapPickup.transform.position;
                        if (Down(0.9f, 2.1f) || Down(3, 4.2f)) local.HoldTestUse();
                        if (Down(1.4f, 2) || Down(3.5f, 4.1f)) Require(use.Kind == FindKind.Drink && local.TestStoneLine == null, "client 2 drinks and reads nothing of E: " + use.Kind + ", " + (local.TestStoneLine ?? "nothing"));
                        LookAt(local.PhysicalEye, findFace.Value, out float yaw, out float pitch);
                        if (findPress == 0 && t > 1.5f) { findPress = 1; local.SendTestFindPut(0); local.SendTestStonePut(); local.SendTestKeyTake(0, yaw, pitch); local.PressTestKnock(); }
                        if (findPress == 1 && t > 3.6f) { findPress = 2; local.SendTestFindPut(0); Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 2 asks for the paper map"); }
                    }
                    Require(Has(Worker, 0) && Run.GateKeys.Lies(0) && !Run.HasFloorMap(ids[Worker]), "hands that drink took or laid down something: " + board[0].State + ", key " + Run.GateKeys[0].Carrier + ", map " + Run.HasFloorMap(ids[Worker]) + ", at " + t + ", drinks " + Player(Worker).FindInUse.Kind);
                    if (t < 5) break;
                    RequireFinds("a can of busy hands");
                    done = true;
                    break;
                }
                case "drink-carry":
                {
                    // Client 2 wears the glasses and reads the paper map at the pipe in the fire room. For a drink the map goes down, the glasses stay on the
                    // face, and a changed client does not knock on the pipe meanwhile. When it lets the can go, the map comes up and the pipe rings.
                    var stones = Run.StoneSetShown; Require(stones.MouthAt(Run.Stones, PipeMouth.Fire, out var mouth), "the pipe at the fire");
                    if (first && slot == 0)
                    {
                        Put(Worker, mouth - stones.PipeOf(Run.Stones, PipeMouth.Fire).forward * 0.7f + Vector3.up * (0.1f - mouth.y), "the place at the pipe"); Run.GiveTestThings(ids[Worker], true, true);
                        Player(Worker).SetTestStamina(0.1f);
                    }
                    findSeen |= t > 0.8f && Player(Worker).FindInUse.Kind == FindKind.Drink;
                    if (t > 0.8f && t < 4.2f) Require(Run.Carried(ids[Worker]) == StoneThing.Glasses && Has(Worker, 0), "client 2 loses the glasses or the can: " + Run.Carried(ids[Worker]) + ", " + board[0].State);
                    if (slot == Worker)
                    {
                        void Knock() { LookAt(local.PhysicalEye, mouth, out float yaw, out float pitch); local.SendTestKnock(PipeMouth.Fire, yaw, pitch); }
                        findFace = mouth; local.TestReadMap = t > 0.8f && t < 4.6f;
                        if (Once(0, 1.6f)) { Require(local.TestMapVisible, "client 2 reads the map"); findPress = Run.PipeRings(PipeMouth.Fire); }
                        if (Down(1.8f, 3)) local.HoldTestUse();
                        if (Once(1, 2.5f)) { Require(use.Kind == FindKind.Drink && !local.TestMapVisible, "the map goes down for a drink: " + use.Kind); Knock(); }
                        if (Once(2, 4)) { Require(use.Kind == FindKind.None && local.TestMapVisible && Run.PipeRings(PipeMouth.Fire) == findPress, "hands that drink knock on a pipe, or the map stays down: " + (Run.PipeRings(PipeMouth.Fire) - findPress) + " rings"); Knock(); }
                        if (Once(3, 4.8f)) { Require(Run.PipeRings(PipeMouth.Fire) == findPress + 1, "free hands knock: " + (Run.PipeRings(PipeMouth.Fire) - findPress) + " rings"); local.SendTestStonePut(); }
                    }
                    if (t < 5.6f) break;
                    local.TestReadMap = false;
                    Require(findSeen && Run.Carried(ids[Worker]) == StoneThing.None && Has(Worker, 0), "client 2 drank with the glasses on, and has laid them down");
                    RequireFinds("a can and the glasses");
                    done = true;
                    break;
                }
                case "drink-hit":
                    // The monster hits client 2 in the middle of the drink: the can is back at the belt and still full. The button stays down and drinks
                    // nothing more.
                    if (first && slot == 0) { PutInRow(30, 33); Put(Worker, InRow(20), "client 2's place"); Put(0, InRow(18.6f), "the monster's place"); }
                    if (Once(0, 0.5f) && slot == 0) Player(Worker).SetTestStamina(0.2f);
                    if (slot == Worker) { findYaw = 270; if (Down(0.9f, 4.2f)) local.HoldTestUse(); }
                    findSeen |= Player(Worker).FindInUse.Kind == FindKind.Drink;
                    if (Once(1, 1.6f) && slot == 0) local.SendTestRawAttack(90, 0, Run.Stamp);
                    if (Once(2, 2.3f)) Require(findSeen && Player(Worker).Life.Condition == SurvivorCondition.Injured && Player(Worker).FindInUse.Kind == FindKind.None, "a hit stops the drink: " + findSeen + ", " + Player(Worker).Life.Condition + ", " + Player(Worker).FindInUse.Kind);
                    if (t > 2.3f) Require(Player(Worker).FindInUse.Kind == FindKind.None && Has(Worker, 0), "client 2 drinks on after the hit");
                    if (slot == 0 && t > 2.4f && findPress == 0) { findPress = 1; PutHomeNow(0); }
                    if (t < 4.8f) break;
                    RequireFinds("a can after a hit");
                    done = true;
                    break;
                case "drink-replay":
                    // Client 1's packets come four times each, and one from before the press comes in the middle: one drink, and one can.
                    if (first && slot == 0) { PutInRow(24, 27); PutHomeNow(0); }
                    if (Once(0, 0.5f) && slot == 0) Player(Searcher).SetTestStamina(0.2f);
                    if (slot == Searcher)
                    {
                        findTurns = false;
                        void Send(uint number, byte gate) => local.SendTestSequencedInput(unchecked(findSequence + number), Vector2.zero, 90, 0, Run.Stamp, local.Life.Epoch, gate: gate, hand: HandRules.Of(1));
                        if (Once(1, 1)) { local.SuspendTestInputSending = true; findSequence = local.ReserveTestInputSequences(80); Send(1, 0); }
                        int packet = Mathf.FloorToInt((t - 1.2f) / 0.1f);
                        if (findStage == 2 && packet > findPress && packet < 30)
                        {
                            findPress = packet;
                            for (int i = 0; i < 4; i++) Send((uint)(10 + packet), 0x40);
                            if (packet == 7) Send(5, 0);
                        }
                        if (Once(2, 4.4f)) { Send(60, 0); local.SuspendTestInputSending = false; }
                    }
                    if (Player(Searcher).FindInUse.Kind == FindKind.Drink) findSeen = true;
                    else Require(!findSeen || board[1].State == FindState.Gone || Simulated, "a late packet stopped the drink");
                    if (t < 5) break;
                    Require(findSeen && board[1].State == FindState.Gone && AtBelt(Searcher) == FindKind.None, "client 1 drank one can: " + board[1].State);
                    for (int k = 0; k < FindRules.Total; k++) if (k != 1) Require(board[k].Equals(findsBefore[k]), "find " + k + " changed too");
                    RequireFinds("one can of repeated packets");
                    done = true;
                    break;
                case "drink-raw":
                    // Client 1's computer refuses nothing: it asks to drink with a full bar, with a cursed hand and on after a hit. The host refuses
                    // each time, and the can stays full.
                    if (first && slot == 0) PutInRow(24, 27);
                    if (slot == Searcher && (Down(0.8f, 1.5f) || Down(2.5f, 3.2f) || t > 5)) local.HoldTestRawUse();
                    if (Once(0, 2) && slot == 0) { Player(Searcher).SetTestStamina(0.2f); Player(Searcher).CurseOnServer(Run.NetworkManager.ServerTime.Time + 1.6); }
                    if (t < 4.8f) Require(Player(Searcher).FindInUse.Kind == FindKind.None && Has(Searcher, 1), "the host lets a changed client drink at " + t);
                    else findSeen |= Player(Searcher).FindInUse.Kind == FindKind.Drink;
                    if (Once(1, 4.4f) && slot == 0) { PutHomeNow(0); Player(Searcher).SetTestStamina(0.2f); }
                    if (Once(2, 5.9f) && slot == 0) Require(Player(Searcher).ReceiveHitOnServer(true), "a hit on client 1");
                    if (Once(3, 6.5f)) Require(findSeen && Player(Searcher).Life.Condition == SurvivorCondition.Injured, "client 1 drank until the hit: " + findSeen);
                    if (t > 6.5f) Require(Player(Searcher).FindInUse.Kind == FindKind.None && Has(Searcher, 1), "a changed client drinks on after the hit");
                    if (t < 8.4f) break;
                    RequireFinds("a changed client's can");
                    done = true;
                    break;
                case "drink-over":
                    // Client 3 drinks when the round ends, and client 2 holds the button from now on, until the next round has begun.
                    if (first && slot == 0) PutInRow(24, 27);
                    if (Once(0, 0.5f) && slot == 0) { Player(Carrier).SetTestStamina(0.2f); Player(Worker).SetTestStamina(0.2f); }
                    if (slot == Carrier && t > 1) local.HoldTestUse();
                    findHeldOver = true;
                    done = Player(Carrier).FindInUse.Seconds > 0.3f;
                    break;
                case "drink-held":
                    // The button is still down in the next round. Client 2 takes a can with E, out of breath: it stays shut until the button has been let go.
                    // Client 1 is a changed client and does the same.
                    if (first && slot == 0) { PutAt(Worker, board[0].At, "find 0"); PutAt(Searcher, board[1].At, "find 1"); Player(Worker).SetTestStamina(0.2f); Player(Searcher).SetTestStamina(0.2f); }
                    if (slot == Worker && board.Lies(0)) findFace = FindOn(0);
                    if (slot == Searcher && board.Lies(1)) findFace = FindOn(1);
                    if (Once(0, 0.9f)) { if (slot == Worker) PressOn(0, TakeDrinkLine); if (slot == Searcher) PressOn(1); }
                    if (t < 3.6f)
                    {
                        Require(Player(Worker).FindInUse.Kind == FindKind.None && Player(Searcher).FindInUse.Kind == FindKind.None, "a button from the round before opens a can");
                        if (t > 2) Require(Has(Worker, 0) && Has(Searcher, 1), "clients 1 and 2 have a can");
                        break;
                    }
                    findHeldOver = false;
                    if (slot == Worker && Down(4.2f, 5)) local.HoldTestUse();
                    findSeen |= Player(Worker).FindInUse.Kind == FindKind.Drink;
                    if (t < 6.4f) break;
                    Require(findSeen && Has(Worker, 0), "a new press opens the can: " + findSeen);
                    RequireFinds("a button from the round before");
                    done = true;
                    break;
                case "find-client-monster":
                {
                    // Another round (Scripts/LayoutChoiceFixtureCommands.txt), in which a client is the monster and the host a survivor. The host jumps to a can,
                    // takes it and drinks; the client hits the host in the middle of it, and the can stays full. Then the host drinks it.
                    int monster = Array.FindIndex(ids, id => Run.AssignedRole(id) == VoiceRole.Monster); var host = Player(0);
                    Require(monster > 0, "a client is the monster: " + monster);
                    int own = Run.Finds.At(ids[0], 0);
                    if (slot == 0)
                    {
                        if (findStage < 2) findTurns = false;
                        if (Once(0, 0.5f)) Require(Run.TryHostFind() && Run.HostJumpHelp.Contains("Jumped to the energy drink."), "J jumps to a can: " + Run.HostJumpHelp);
                        if (Once(1, 1.4f)) PressOn(findPress = board.Lies(0) ? 0 : 1, TakeDrinkLine);
                        if (Once(2, 2.2f)) { Require(own >= 0, "the host took the can"); Put(0, InRow(20), "the host's place"); Put(monster, InRow(18.6f), "the monster's place"); host.SetTestStamina(0.2f); }
                        if (findStage >= 3) findYaw = 270;
                        if (Down(3, 5.4f) || Down(6.2f, 8.2f)) local.HoldTestUse();
                        if (Once(3, 5.6f)) { Put(monster, InRow(36), "the monster's second place"); host.SetTestStamina(0.2f); }
                    }
                    if (slot == monster && Once(0, 3.7f)) local.SendTestRawAttack(90, 0, Run.Stamp);
                    if (Down(3, 5.4f)) findSeen |= host.FindInUse.Kind == FindKind.Drink;
                    if (Down(4.6f, 5.4f)) Require(findSeen && host.Life.Condition == SurvivorCondition.Injured && host.FindInUse.Kind == FindKind.None && own >= 0, "a hit stops the host's drink: " + findSeen + ", " + host.Life.Condition + ", " + host.FindInUse.Kind + ", find " + own);
                    if (t < 9) break;
                    Require(own < 0, "the host drank the can: " + own);
                    Require(local.Bar.Shown == (slot != monster), "every survivor has a bar, also the host, and the monster has none: " + local.Bar.Shown);
                    RequireFinds("the host drank a can");
                    done = true;
                    break;
                }
                default:
                    if (IsHandStep(command)) { done = StepHand(first); break; }
                    bool wedge = command.StartsWith("wedge-", StringComparison.Ordinal), stun = command.StartsWith("stun-", StringComparison.Ordinal);
                    Require(wedge || stun || command.StartsWith("bandage-", StringComparison.Ordinal), "unknown step of the finds " + command);
                    done = wedge ? StepWedge(first) : stun ? StepStun(first) : StepBandage(first);
                    break;
            }
            if (findTurns && local.Life.IsFree && !local.RejoinedSpectator)
            {
                float yaw = findYaw, pitch = 0;
                if (findFace.HasValue) LookAt(local.PhysicalEye, findFace.Value, out yaw, out pitch);
                local.SubmitTestInput(findAxes, yaw, pitch, findSprint, findCrouch);
            }
            if (done) Ack();
            return true;
        }
#endif
    }
}
