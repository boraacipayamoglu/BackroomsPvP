using System;
using UnityEngine;

namespace BackroomsPvP
{
    // The survivor's bar, the wheel and the thing in the hand (decision 138), in a test of its own
    // (Scripts/NewFloorHandFixtureCommands.txt). It uses the tools of the finds' test (NewFloorFindsProbe.cs). The host is the monster.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private static readonly string[] HandSteps = { "bar-", "hand-", "loops-", "busy-" };
        private static bool IsHandStep(string command) => Array.Exists(HandSteps, step => command.StartsWith(step, StringComparison.Ordinal));

        // What the bar on this screen has to say about that player, from the boards that this computer has.
        private void RequireBar(string what, int player, byte first = 0, byte second = 0, StoneThing puzzle = StoneThing.None, int keys = 0, bool map = false, int paper = 0)
        {
            var bar = Local.Bar;
            Require(bar.Shown, what + ": this screen has a bar");
            Require(bar.First == first && bar.Second == second && bar.Puzzle == puzzle && bar.Keys == keys && bar.Map == map && bar.Paper == paper, what + ": the bar of player " + player + " says " + bar.First + ", " + bar.Second + ", " + bar.Puzzle +
                " " + bar.Paper + ", " + bar.Keys + " keys, map " + bar.Map);
        }

        private const int HandPaper = 2;          // the paper that client 2 carries through these steps
        private float handTurned, handCame;       // when the wheel turned, and how long the thing needed to come up

        // On every computer this player's right hand holds that thing, and nothing else. On the own computer it is up, and on the host it can be used.
        private void RequireHand(string what, int player, byte thing)
        {
            var body = Player(player);
            Require(body.ThingInHand == thing, what + ": the hand of player " + player + " holds " + body.ThingInHand + ", not " + thing);
            if (body == Local) Require(Local.TestHandUp(thing), what + ": the own hand is still on its way to " + thing);
            // Every computer shows it: before the eyes whose hand it is, and at the body for everyone else.
            var stones = Run.Stones; int find = HandRules.FindIn(thing); var view = Run.TestStoneRooms; string name = what + ": the thing in the hand of player " + player;
            if (ids[player] == EyesHere) { var hand = Run.TestPictureHand; Require(hand.Holds(thing), name + " is still on its way in the picture: " + hand.Thing + ", " + hand.Way); }
            if (find >= 0) RequireInHands(name, ids[player], Run.TestFindView.FindShown(find), Run.TestFindView.FindAt(find), 0.5f, thing);
            else if (thing == HandRules.Puzzle)
            {
                var carried = Run.Carried(ids[player]); int paper = Array.FindIndex(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, i => stones.Papers[i].Place == PaperPlace.Hand && stones.Papers[i].Carrier == ids[player]);
                if (carried == StoneThing.Paper) RequireInHands(name, ids[player], view.PaperShown(paper), view.PaperAt(paper), 0.5f, thing);
                else if (carried == StoneThing.Sheet) RequireInHands(name, ids[player], Run.TestStoneView.RollShown, Run.TestStoneView.RollAt, 0.5f, thing);
                else RequireInHands(name, ids[player], view.KeyShown, view.KeyAt, 0.5f, thing);
            }
            if (slot == 0) Require(body.HandFindOnServer(Run) == HandRules.FindIn(thing), what + ": the host has find " + body.HandFindOnServer(Run) + " in the hand of player " + player);
        }
        private void RequireChosen(string what, int place, string line)
        {
            var bar = Local.Bar;
            Require(bar.Shown && bar.Chosen == place, what + ": the bright frame is at place " + bar.Chosen + ", not " + place);
            Require(line == null ? bar.Line == null : bar.Line != null && bar.Line.StartsWith(line, StringComparison.Ordinal), what + ": above the bar stands " + (bar.Line ?? "nothing"));
        }
        // Where the paper of client 2 lies on the floor.
        private Vector3 PaperOnFloor => Run.Stones.Papers[HandPaper].At + Vector3.up * 0.03f;

        private bool emptySeen;
        private bool StepHand(bool first)
        {
            var local = Local; var board = Run.Finds; float t = findTime; bool worker = slot == Worker; var body = Player(Worker); byte can = HandRules.Of(0), gun = HandRules.Of(Gun);
            var stones = Run.StoneSetShown; bool drinks = body.FindInUse.Kind == FindKind.Drink;
            // The busy steps begin with the can in the hand.
            if (first && slot == 0 && command.StartsWith("busy-", StringComparison.Ordinal) && !Has(Worker, 0)) Run.GiveTestFind(ids[Worker], 0);
            if (first) { stunShots = Run.TestShotsShown; handTurned = handCame = -1; }
            Require(Run.TestHandsShown <= 1, command + ": the picture has " + Run.TestHandsShown + " right hands");
            if (command.StartsWith("loops-", StringComparison.Ordinal)) return StepLoops(first);
            void Turn(int step) { local.TurnTestWheel(step); handTurned = t; handCame = -1; }
            switch (command)
            {
                case "bar-empty":
                    // The bar stays on a survivor's screen, also when it is empty. The monster has none.
                    if (t < 1) return false;
                    if (slot == 0) Require(!local.Bar.Shown && !local.HasBar, "the monster has a bar"); else RequireBar("a new round", slot);
                    Require(Run.ItemPictures != null, "this computer has the pictures of the things");
                    return true;
                case "bar-take":
                    // Client 2 takes a can. It is on the own bar and on nobody else's.
                    if (first && slot == 0) PutAt(Worker, board[0].At, "find 0");
                    if (slot == Worker && t < 2) findFace = FindOn(0);
                    if (Once(0, 1) && slot == Worker) PressOn(0, TakeDrinkLine);
                    if (t < 2.4f) return false;
                    Require(Has(Worker, 0), "client 2 has the can");
                    if (slot == Worker) RequireBar("a can", Worker, HandRules.Of(0)); else if (slot != 0) RequireBar("a friend's can", slot);
                    return true;
                case "bar-puzzle":
                    // The glasses, two gate keys and the paper map: each has its own place. The bar is away while the hands hold the map.
                    if (first && slot == 0) Run.GiveTestThings(ids[Worker], true, true, 0, 1);
                    if (slot == Worker) local.TestReadMap = t > 1.6f && t < 2.8f;
                    if (Once(0, 1.4f) && slot == Worker) RequireBar("all of it", Worker, HandRules.Of(0), 0, StoneThing.Glasses, 2, true);
                    if (Once(1, 2.6f) && slot == Worker) Require(local.TestMapVisible && !local.Bar.Shown && local.HasBar, "the bar is away while the hands hold the map: " + local.TestMapVisible + ", " + local.Bar.Shown);
                    if (Once(2, 3.6f) && slot == Worker) { RequireBar("after the map", Worker, HandRules.Of(0), 0, StoneThing.Glasses, 2, true); local.SendTestStonePut(); }
                    if (t < 4.6f) return false;
                    if (slot == Worker) RequireBar("without the glasses", Worker, HandRules.Of(0), 0, StoneThing.None, 2, true);
                    return true;
                case "hand-take":
                    // What client 2 takes comes into the hand, on every computer: a paper, then a stun gun. Glasses and gate keys change nothing.
                    if (first && slot == 0)
                    {
                        PutHomeNow(0); PutHomeNow(Searcher); PutHomeNow(Carrier); Put(Worker, Stand(stones.Fire, 0.5f, 1), "client 2's place at the fire");
                        Run.GiveTestFind(ids[Worker], 0); Run.GiveTestThings(ids[Worker], true, false);
                    }
                    Vector3 hangs = stones.Fire.TransformPoint(StoneSet.PaperHome(HandPaper));
                    if (worker) findFace = hangs;
                    if (Once(0, 1.2f)) { RequireHand("a can and the glasses", Worker, can); if (worker) Require(local.Bar.Chosen == 0, "the bright frame is at the can: " + local.Bar.Chosen); }
                    if (Once(1, 1.6f) && worker) { LookAt(local.PhysicalEye, hangs, out float yaw, out float pitch); local.SendTestStoneTake(StoneThing.Paper, yaw, pitch, HandPaper); }
                    if (Once(2, 2.8f)) { Require(Run.Carried(ids[Worker]) == StoneThing.Paper, "client 2 took the paper: " + Run.Carried(ids[Worker])); RequireHand("a paper that was taken", Worker, HandRules.Puzzle); if (worker) RequireChosen("a paper that was taken", 2, "Paper | E at the fire"); }
                    if (Once(3, 3.5f) && slot == 0) Run.GiveTestFind(ids[Worker], Gun);
                    if (Once(4, 4.5f)) { RequireHand("a gun that was taken", Worker, gun); if (worker) RequireChosen("a gun that was taken", 0, "Stun gun | Left mouse: aim, fire | G: lay down | Wheel or Q: next"); }
                    if (Once(5, 5.1f) && slot == 0) Run.GiveTestThings(ids[Worker], false, false, 2);
                    if (t < 6.1f) return false;
                    Require(Run.GateKeysOf(ids[Worker]) == 3, "client 2 has three gate keys: " + Run.GateKeysOf(ids[Worker])); RequireHand("a gate key changes nothing", Worker, gun);
                    return true;
                case "hand-wheel":
                    // One turn is the next thing: in 0.3 seconds, round and round, in both directions. The line above the bar goes away again.
                    if (worker)
                    {
                        if (Turned(0, 0.6f) || Turned(1, 2)) Turn(1);
                        if (Turned(2, 3.4f)) Turn(-1);
                        if (Turned(3, 4.8f) || Turned(4, 4.9f)) Turn(1);
                        if (handTurned >= 0 && handCame < 0 && t > handTurned && local.TestHandUp(local.ThingInHand)) { handCame = t - handTurned; if (findStage < 3) Require(handCame > 0.27f && handCame < 0.4f, "the thing came up after " + handCame + " s"); }
                    }
                    if (Once(0, 1.6f)) { RequireHand("one turn", Worker, HandRules.Puzzle); if (worker) RequireChosen("one turn", 2, "Paper"); }
                    if (Once(1, 3)) { RequireHand("a second turn", Worker, gun); if (worker) RequireChosen("a second turn", 0, "Stun gun"); }
                    if (Once(2, 4.4f)) RequireHand("a turn back", Worker, HandRules.Puzzle);
                    if (t < 8) return false;
                    RequireHand("two quick turns", Worker, HandRules.Puzzle);
                    if (worker) { Require(handCame > 0, "the hand has come up"); RequireChosen("after a while", 2, null); }
                    return true;
                case "hand-press":
                    // The button uses only what is in the hand. A press waits for its thing, and the wheel ends a press that waits.
                    if (first && slot == 0) { PutInRow(30, 33); body.SetTestStamina(0.2f); Run.GiveTestFind(ids[Worker], 0); }
                    if (worker)
                    {
                        // With the paper in the hand nothing happens.
                        if (Turned(0, 0.6f)) Turn(1);
                        if (Down(1.4f, 1.8f)) { local.HoldTestUse(); findLineSeen |= local.TestFindLine == "The left mouse button does nothing with the paper.\nWheel or Q: the energy drink"; }
                        // The wheel and the button in one frame: the can comes up, and then client 2 drinks.
                        if (Turned(1, 2.6f)) Turn(1);
                        if (Down(2.6f, 3.6f)) local.HoldTestUse();
                        if (drinks && findMark < 0) findMark = t - handTurned;
                        // A click that is over before the can is up.
                        if (Turned(2, 4.4f)) Turn(1);
                        if (Turned(3, 5.2f)) { Turn(1); local.HoldTestUse(); } else if (Down(5.25f, 5.4f)) local.ReleaseTestUse();
                        if (Down(5.25f, 6)) findHandSeen |= local.TestFindLine == "Keep holding the left mouse button";
                        // The same click for the stun gun counts.
                        if (Turned(4, 7)) Turn(1);
                        if (Turned(5, 7.8f)) { Turn(1); local.HoldTestUse(); } else if (Down(7.85f, 8)) local.ReleaseTestUse();
                        // With an empty hand the line says what the wheel brings, also when that is a thing of the puzzle.
                        if (Down(9, 9.5f)) { local.HoldTestUse(); emptySeen |= local.TestFindLine == "Your hand is empty.\nWheel or Q: the paper"; }
                        // The wheel turns away from a can on its way up.
                        if (Turned(6, 10.6f)) Turn(1);
                        if (Down(11.2f, 12.4f)) local.HoldTestUse();
                        if (Turned(7, 11.2f) || Turned(8, 11.35f)) Turn(1);
                    }
                    if (slot == 0) { if (Once(0, 6.4f)) Run.GiveTestFind(ids[Worker], Gun); if (Once(1, 10)) { Run.GiveTestFind(ids[Worker], 0); body.SetTestStamina(0.2f); } }
                    if (drinks) { findSeen = true; Require(Down(2.6f, 4.3f), "client 2 drinks at " + t); }
                    if (Down(9.1f, 9.4f)) { Require(Shots == 1 && board[Gun].State == FindState.Gone, "a click with the wheel fires the gun once: " + Shots + ", " + board[Gun].State); RequireHand("after the shot", Worker, HandRules.Empty); }
                    if (t < 13) return false;
                    Require(findSeen && Has(Worker, 0) && Shots == 1, "client 2 drank a little, and the can is there: " + findSeen + ", " + board[0].State + ", " + Shots);
                    Require(!worker || emptySeen, "client 2 reads what the wheel brings to an empty hand"); emptySeen = false;
                    if (worker) Require(findLineSeen && findHandSeen && findMark > 0.27f && findMark < 0.9f, "client 2 reads why nothing happens, and the drink begins with the can in the hand: " + findLineSeen + ", " + findHandSeen + ", " + findMark);
                    RequireHand("a turn away", Worker, HandRules.Puzzle);
                    return true;
                case "hand-put":
                    // G lays down what is chosen and nothing else. An empty hand and a hand that drinks lay nothing down.
                    if (worker)
                    {
                        if (Turned(0, 0.5f) || Turned(1, 3.6f)) Turn(1);
                        if (Once(0, 1.4f) || Once(2, 2.8f) || Once(4, 4.6f) || Once(9, 11)) local.PressTestLay();
                        if (t > 5.4f && t < 7.2f) findFace = PaperOnFloor; else if (t >= 7.2f && board.Lies(0)) findFace = FindOn(0);
                        if (Once(6, 6.4f)) { Require(local.TestStoneLine != null && local.TestStoneLine.Contains("paper"), "the look at the paper reads: " + local.TestStoneLine); local.PressTestKnock(); }
                        if (Once(7, 8.2f)) PressOn(0, TakeDrinkLine);
                        if (Down(10.2f, 11.4f)) local.HoldTestUse();
                        if (Down(10.8f, 11.2f)) findSeen |= drinks;
                    }
                    else { if (findStage == 0 || findStage == 2 || findStage == 4 || findStage == 6 || findStage == 7 || findStage == 9) findStage++; }
                    if (Once(1, 2.3f)) { Require(board.Lies(0) && Run.Carried(ids[Worker]) == StoneThing.Paper, "G lays down the can and not the paper: " + board[0].State + ", " + Run.Carried(ids[Worker])); RequireHand("a can that was laid down", Worker, HandRules.Empty); if (worker) RequireChosen("a can that was laid down", -1, null); }
                    if (Once(3, 3.5f)) Require(Run.Carried(ids[Worker]) == StoneThing.Paper, "an empty hand lays the paper down");
                    if (Once(5, 5.3f)) { Require(Run.Stones.Papers[HandPaper].Place == PaperPlace.Floor, "G lays down the paper: " + Run.Stones.Papers[HandPaper].Place); RequireHand("a paper that was laid down", Worker, HandRules.Empty); }
                    if (Once(8, 9.6f)) { Require(Has(Worker, 0) && Run.Carried(ids[Worker]) == StoneThing.Paper, "client 2 has both again: " + board[0].State + ", " + Run.Carried(ids[Worker])); RequireHand("a can that was taken again", Worker, can); if (slot == 0) body.SetTestStamina(0.2f); }
                    if (t < 12.4f) return false;
                    Require((!worker || findSeen) && Has(Worker, 0) && Run.Carried(ids[Worker]) == StoneThing.Paper, "a hand that drinks lays something down: " + findSeen + ", " + board[0].State + ", " + Run.Carried(ids[Worker]));
                    return true;
                case "hand-raw":
                {
                    // Client 1 is a changed client. Its packets name the can of client 2, a number that does not exist, a thing of the puzzle that it has not, a
                    // find on the floor, its own can for 0.05 seconds and a map for 0.2 in turn, and its own can beside a map all the time. It drinks only
                    // when they name its own can alone for a while.
                    if (first && slot == 0) { PutInRow(24, 27); if (!Has(Worker, 0)) Run.GiveTestFind(ids[Worker], 0); Run.GiveTestFind(ids[Searcher], 1); Player(Searcher).SetTestStamina(0.2f); }
                    byte own = HandRules.Of(1); var raw = Player(Searcher);
                    int part = (int)((t - 0.8f) / 1.1f); float into = (t - 0.8f) % 1.1f;
                    int[] names = { can, 200, HandRules.Puzzle, HandRules.Of(3), into >= 0.25f && (int)(into / 0.05f) % 5 == 0 ? own : own | 0x80, own | 0x80 };
                    if (slot == Searcher)
                    {
                        if (t > 0.8f && part < names.Length && into < 0.75f) local.HoldTestRawUse(hand: names[part]);
                        if (Once(0, 1.2f)) { local.SendTestFindPut(0); local.SendTestFindPut(200); local.SendTestFindPut(3); }
                        if (Down(8, 9)) local.HoldTestRawUse(hand: own);
                    }
                    if (t < 7.5f) Require(raw.FindInUse.Kind == FindKind.None, "a changed client uses a find that is not in its hand, at " + t);
                    if (slot != Searcher) Require(raw.ThingInHand == HandRules.Empty || raw.ThingInHand == own, "the others see thing " + raw.ThingInHand + " in the hand of a changed client");
                    findSeen |= raw.FindInUse.Kind == FindKind.Drink;
                    if (t < 10.4f) return false;
                    Require(findSeen && Has(Searcher, 1) && Has(Worker, 0) && board.Lies(3), "its own can in the hand works, and nothing was laid down: " + findSeen + ", " + board[1].State + ", " + board[0].State + ", " + board[3].State);
                    return true;
                }
                case "busy-gate":
                {
                    // Hands that lift a gate hold nothing, and with E down the button does nothing. 1.5 seconds after E the gate is latched and the hands are
                    // free again. A press right after E waits for the can.
                    var opening = Run.GateSet.Opening(TestGate);
                    if (first && slot == 0) { PutInRow(30, 33); Put(Worker, GatePlace(opening, 0, FreeSide(opening, 0) * 0.9f), "the place at the test gate"); body.SetTestStamina(0.2f); }
                    if (worker)
                    {
                        findFace = GatePlace(opening, 0, 0) + Vector3.up;
                        if (Down(0.8f, 2.8f) || Down(4.4f, 5.6f)) local.HoldTestGate(TestGate);
                        if (Down(1.3f, 1.9f) || Down(5.8f, 7)) local.HoldTestUse();
                    }
                    if (Once(0, 1.9f)) { Require(Run.GateLift(TestGate) > 0.05f, "client 2 lifts the gate: " + Run.GateLift(TestGate)); RequireHand("hands at a gate", Worker, HandRules.Empty); }
                    if (Once(1, 4)) RequireHand("after a gate", Worker, can);
                    if (drinks) { findSeen = true; Require(Down(5.7f, 7.8f), "client 2 drinks at " + t); }
                    if (t < 8.4f) return false;
                    Require(findSeen && Has(Worker, 0), "a press after E drinks: " + findSeen + ", " + board[0].State);
                    return true;
                }
                case "busy-stone":
                {
                    // Hands that search a wall hold nothing.
                    int other = (StonePuzzleDeal.Create(stoneSeed, StoneRules.Spots).Place + 1) % StonePuzzleDeal.Places; var wall = stones.Places[other];
                    if (first && slot == 0) Put(Worker, wall.TransformPoint(0, 0.1f, -1), "the place at another wall");
                    if (worker) { findFace = wall.TransformPoint(0, 1.2f, 0); if (Down(0.8f, 2.4f)) local.HoldTestStone(StoneAct.Search, other); }
                    if (Once(0, 1.9f)) { if (worker) Require(local.TestStoneHold.Act == StoneAct.Search, "client 2 searches: " + local.TestStoneHold.Act); RequireHand("hands that search", Worker, HandRules.Empty); }
                    if (t < 3.6f) return false;
                    RequireHand("after the search", Worker, can);
                    return true;
                }
                case "busy-rescue":
                    // Hands that free a friend hold nothing.
                    if (first && slot == 0) Require(Player(Carrier).ReceiveHitOnServer(false), "client 3 is caught");
                    if (Once(0, 0.6f) && slot == 0) Put(Worker, Run.HoldingPosition(ids[Carrier]) + Vector3.back * 1.5f, "the rescuer's place");
                    if (worker && t > 0.6f) { findFace = Player(Carrier).PhysicalEye; if (Down(1.4f, 2.6f)) local.HoldTestRescue(Player(Carrier)); }
                    if (Once(1, 2.1f)) RequireHand("hands that free a friend", Worker, HandRules.Empty);
                    if (Once(2, 3.8f)) RequireHand("after the rescue", Worker, can);
                    if (Once(3, 4.6f) && slot == 0) { Player(Carrier).ResetLifeOnServer(); PutHomeNow(Carrier); PutHomeNow(Worker); }      // when every computer has looked
                    return t > 5;
                case "busy-map":
                    // The map takes the hand, and the wheel does nothing then. The button puts the map down first, with M still held, and it comes back.
                    if (first && slot == 0) body.SetTestStamina(0.2f);
                    if (worker)
                    {
                        local.TestReadMap = Down(0.8f, 6);
                        if (Turned(0, 2)) local.TurnTestWheel(1);
                        if (Down(2.6f, 3.8f)) local.HoldTestUse();
                        // With the paper in the bright frame a line says why nothing happens, and the map stays.
                        if (Turned(1, 6.4f) || Turned(2, 9.8f)) local.TurnTestWheel(1);
                        local.TestReadMap |= Down(6.9f, 9.2f);
                        if (Down(7.8f, 8.3f)) { local.HoldTestUse(); emptySeen |= local.TestMapVisible && local.TestFindLine == "The left mouse button does nothing with the paper.\nPut the map away, then wheel or Q: the energy drink"; }
                    }
                    if (Once(0, 1.9f)) { Require(!worker || local.TestMapVisible, "client 2 reads the map"); RequireHand("hands with the map", Worker, HandRules.Empty); }
                    if (Down(3.1f, 3.7f)) findSeen |= drinks && (!worker || !local.TestMapVisible);
                    if (Once(1, 5.4f)) { Require(findSeen && !drinks, "client 2 drinks with M held: " + findSeen); Require(!worker || local.TestMapVisible, "the map comes back"); RequireHand("the map again", Worker, HandRules.Empty); }
                    if (t < 11.2f) return false;
                    local.TestReadMap = false; Require(!worker || emptySeen, "with the map up a press of the button is answered: " + local.TestFindLine); emptySeen = false;
                    Require(Has(Worker, 0), "the can is still there"); RequireHand("after the map", Worker, can);
                    return true;
                case "busy-seat":
                    // At the Security seat the hand is empty and there is no bar.
                    if (first && slot == 0) body.ResetForRunOnServer(Run.CctvStationUsePosition);
                    if (worker)
                    {
                        findFace = Run.CctvStationPosition;
                        if (Once(0, 1.2f)) { LookAt(local.PhysicalEye, Run.CctvStationPosition, out float yaw, out float pitch); Require(local.SendTestInteraction(Run.NetworkObject, yaw, pitch), "client 2 asks for the seat"); }
                        if (Once(2, 3.2f)) Require(local.TryLeaveCctvStation(), "client 2 leaves the seat");
                    }
                    else if (findStage == 0 || findStage == 2) findStage++;
                    if (Once(1, 2.7f)) { Require(Run.Station.Occupied && (!worker || !local.Bar.Shown), "client 2 has the seat and no bar"); RequireHand("hands at the seat", Worker, HandRules.Empty); }
                    if (t < 4.8f) return false;
                    Require(!Run.Station.Occupied && (!worker || local.Bar.Shown), "the seat is free, and the bar is back"); RequireHand("after the seat", Worker, can);
                    return true;
                case "busy-curse":
                    // A cursed hand holds nothing. The wheel moves the frame, and G lays the chosen thing down for a friend.
                    if (first && slot == 0) { PutInRow(30, 33); body.CurseOnServer(Run.NetworkManager.ServerTime.Time + 6); }
                    if (worker)
                    {
                        if (Turned(0, 1.8f) || Turned(1, 5)) Turn(1);
                        if (Down(2.6f, 3)) { local.HoldTestUse(); findLineSeen |= local.TestFindLine == "Your hand is cursed."; }
                        if (Once(0, 2.4f)) { RequireChosen("a cursed hand", 2, "Your hand is cursed for "); Require(local.Bar.Curse > 2 && local.Bar.Curse < 5, "the bar counts the curse: " + local.Bar.Curse); }
                        if (Once(2, 3.4f)) local.PressTestLay();
                        if (t > 7.4f) findFace = PaperOnFloor;
                        if (Once(5, 8.4f)) local.PressTestKnock();
                    }
                    else if (findStage == 0 || findStage == 2 || findStage == 5) findStage++;
                    if (Once(1, 3.2f)) RequireHand("a cursed hand", Worker, HandRules.Empty);
                    if (Once(3, 4.6f)) { Require(Run.Stones.Papers[HandPaper].Place == PaperPlace.Floor && Has(Worker, 0), "a cursed hand lays the paper down: " + Run.Stones.Papers[HandPaper].Place + ", " + board[0].State); RequireHand("still cursed", Worker, HandRules.Empty); }
                    if (Once(4, 7.2f)) { RequireHand("after the curse", Worker, can); Require(!worker || findLineSeen && local.Bar.Curse == 0, "client 2 reads that the hand is cursed: " + findLineSeen); }
                    if (t < 9.6f) return false;
                    Require(Run.Carried(ids[Worker]) == StoneThing.Paper, "client 2 has the paper again"); RequireHand("the paper again", Worker, HandRules.Puzzle);
                    return true;
                case "busy-hints":
                    // With the paper in the hand the gate and the hurt friend say what the wheel would do. A cursed hand wedges nothing, so the gate says nothing of it.
                    if (first && slot == 0) { Run.GiveTestFind(ids[Worker], Wood); Put(Worker, AtWedge(TestGate, WedgeSide(TestGate)), "the place at the wedge's end"); PutHomeNow(Searcher); PutHomeNow(Carrier); }
                    if (worker)
                    {
                        if (t < 5) findFace = Run.GateSet.WedgeAt(TestGate);
                        if (Turned(0, 0.8f) || Turned(1, 2) || Turned(2, 5.8f) || Turned(3, 7.2f)) Turn(1);
                        if (Once(0, 1.8f)) Require(local.TestGateLine == "A heavy gate. Hold E: pull it up.\nWheel or Q: take the wedge into your hand", "a gate for the wedge at the belt reads: " + local.TestGateLine);
                        if (Once(1, 3)) Require(local.TestGateLine == "A heavy gate. Hold E: pull it up.\nHold the left mouse button: wedge it", "a gate for the wedge in the hand reads: " + local.TestGateLine);
                        if (Once(2, 4.4f)) Require(local.TestGateLine == "A heavy gate. Hold E: grab it and pull it up.\nCrouched, you hold it low to duck under", "a gate for a cursed hand with a wedge reads: " + local.TestGateLine);
                        if (Once(3, 7)) Require(local.TestHurtLine == "Player " + ids[Searcher] + " is hurt.\nWheel or Q: take the bandage into your hand", "a hurt friend reads: " + local.TestHurtLine);
                        if (Once(4, 8.2f)) Require(local.TestHurtLine == "Player " + ids[Searcher] + " is hurt.\nHold the left mouse button: wind the bandage around their arm", "a hurt friend with the bandage in the hand reads: " + local.TestHurtLine);
                    }
                    if (slot == 0)
                    {
                        if (Once(0, 3.6f)) Player(Worker).CurseOnServer(Run.NetworkManager.ServerTime.Time + 1.6);
                        if (Once(1, 5)) { Patient(Worker, InRow(20), false, Roll); Patient(Searcher, InRow(21.3f), true); }
                        if (Once(2, 8.8f)) { Patient(Searcher, InRow(24), false); Run.GiveTestFind(ids[Worker], 0); }
                    }
                    if (t < 9.8f) return false;
                    RequireHand("a can again", Worker, can);
                    return true;
                case "busy-fire":
                    // At the fire E brings the paper by itself, and afterwards the can is back in the hand.
                    if (first && slot == 0) Put(Worker, Stand(stones.Fire, 0.5f, 1), "client 2's place at the fire");
                    if (worker) { findFace = stones.Fire.TransformPoint(StoneSet.FireX, 0.5f, 0); if (t > 1.4f && Run.Carried(ids[Worker]) == StoneThing.Paper) local.HoldTestStone(StoneAct.PutPaper); }
                    if (Once(0, 1.2f)) RequireHand("before the fire", Worker, can);
                    findSeen |= t > 1.4f && body.ThingInHand == HandRules.Puzzle;
                    if (t < 4) return false;
                    Require(findSeen && Run.Carried(ids[Worker]) == StoneThing.None && Run.Stones.Papers[HandPaper].Place >= PaperPlace.Fire, "this computer saw the paper in the hand: " + findSeen + ", " + Run.Stones.Papers[HandPaper].Place);
                    RequireHand("after the fire", Worker, can);
                    return true;
                case "hand-last":
                    // The round ends with the can in the hand. In the next one (floor-start) that hand shows nowhere.
                    if (first && slot == 0) Run.GiveTestFind(ids[Worker], 0);
                    if (t < 1.6f) return false;
                    RequireHand("before the round ends", Worker, can);
                    return true;
                case "bar-spectator":
                    // Client 3 has come back and watches: the monster has no bar, and the bar of client 2 shows with everything on it. Its bright frame follows
                    // the wheel of client 2.
                    if (slot == Carrier && Once(0, 1)) Require(local.SelectSpectatorTarget(ids[Searcher]), "client 3 watches client 1");
                    if (slot == Carrier && Once(1, 1.8f)) { RequireBar("the watched client 1", Searcher, Has(Searcher, 1) ? HandRules.Of(1) : HandRules.Empty); Require(local.SelectSpectatorTarget(ids[Worker]), "client 3 watches client 2"); }
                    if (slot == Carrier && Once(2, 2.8f)) { RequireBar("the watched client 2", Worker, can, 0, StoneThing.Paper, 3, true, HandPaper); RequireChosen("the watched client 2", 0, null); }
                    if (worker && (Turned(0, 3.4f) || Turned(1, 5.4f))) Turn(1);
                    if (slot == Carrier && Once(3, 4.8f)) RequireChosen("client 2 has turned the wheel", 2, null);
                    if (t < 6.6f) return false;
                    RequireHand("the wheel of the watched client 2", Worker, can);
                    return true;
                default:
                    Require(false, "unknown step of the hand " + command);
                    return false;
            }
        }
#endif
    }
}
