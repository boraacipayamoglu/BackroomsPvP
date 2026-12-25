using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Two finds at one belt (decision 138): steps of the hand's test (NewFloorHandProbe.cs).
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        // What hangs in the two loops of this player's belt, on every computer; -1 is a free loop. The own bar shows the same.
        private void RequireLoops(string what, int player, int first, int second)
        {
            var board = Run.Finds; ulong client = ids[player];
            Require(board.At(client, 0) == first && board.At(client, 1) == second, what + ": the belt of player " + player + " has " + board.At(client, 0) + " and " + board.At(client, 1) + ", not " + first + " and " + second);
            if (slot == player) Require(Local.Bar.First == HandRules.Of(first) && Local.Bar.Second == HandRules.Of(second), what + ": the bar shows " + Local.Bar.First + " and " + Local.Bar.Second);
            RequireFinds(what);
        }

        // The host: these finds hang at the belt of that player and no others.
        private void Belt(int player, params int[] finds) { Run.EmptyTestBelt(ids[player]); foreach (int find in finds) Run.AddTestFind(ids[player], find); }
        private void Line(string what, string line) => Require(Local.TestStoneLine == line, what + " reads: " + (Local.TestStoneLine ?? "nothing"));

        private bool StepLoops(bool first)
        {
            var local = Local; var board = Run.Finds; float t = findTime; bool worker = slot == Worker, host = slot == 0; var body = Player(Worker);
            Vector3 near = InRow(14);         // on the floor, a metre before client 2
            void Turn() { local.TurnTestWheel(1); }
            void Take(int find, int put) { LookAt(local.PhysicalEye, FindOn(find), out float yaw, out float pitch); local.SendTestFindTake(find, yaw, pitch, put); }
            // Each step begins with an empty belt, a paper in the hand and room before client 2.
            if (first && host)
            {
                PutInRow(24, 27); Run.EmptyTestBelt(ids[Worker]); Run.EmptyTestBelt(ids[Searcher]); Run.GiveTestPaper(ids[Worker], HandPaper); PutHomeNow(0);
                for (int find = 0; find < FindRules.Total; find++) if (Run.Finds.Lies(find) && Flat(Run.Finds[find].At, near, 3)) Run.LayTestFind(find, InRow(33 + 0.4f * find));      // nothing else lies there
            }
            switch (command)
            {
                case "loops-take":
                    // A second find goes into the second loop and comes into the hand. The first one stays where it is.
                    if (Once(0, 0.3f) && host) { Run.LayTestFind(1, near); Run.LayTestFind(4, near + Vector3.forward * 0.5f); }
                    if (worker) findFace = t < 2.6f ? FindOn(1) : FindOn(4);
                    if (Once(1, 1.2f) && worker) PressOn(1);
                    if (Once(2, 2.6f)) { RequireLoops("one can", Worker, 1, -1); RequireHand("one can", Worker, HandRules.Of(1)); }
                    if (Once(3, 3.4f) && worker) PressOn(4);
                    if (t < 5) return false;
                    RequireLoops("a can and a bandage", Worker, 1, 4); RequireHand("a can and a bandage", Worker, HandRules.Of(4));
                    if (worker) RequireChosen("a can and a bandage", 1, "Bandage | Left mouse, held: wind it | G: lay down | Wheel or Q: next");
                    return true;
                case "loops-full":
                    // With both loops full a third find changes places with the one in the hand, or with the one that was there last. The line names it.
                    if (Once(0, 0.3f) && host) { Belt(Worker, 1, 4); Run.LayTestFind(Wood, near); }
                    if (worker)
                    {
                        findFace = near + Vector3.up * FindSet.Lift;
                        if (Turned(0, 1.8f) || Turned(1, 3)) Turn();
                    }
                    if (Once(1, 1.5f) && worker) Line("the bandage in the hand", "Press E to take the wedge.\nThe bandage stays here");
                    if (Once(2, 2.7f)) { RequireHand("the paper after the bandage", Worker, HandRules.Puzzle); if (worker) Line("the paper after the bandage", "Press E to take the wedge.\nThe bandage stays here"); }
                    if (Once(3, 3.9f)) RequireHand("the can", Worker, HandRules.Of(1));
                    if (Once(4, 4.6f) && worker) PressOn(Wood, "Press E to take the wedge.\nThe energy drink stays here");
                    if (t < 6) return false;
                    RequireLoops("a wedge for a can", Worker, Wood, 4); RequireHand("a wedge for a can", Worker, HandRules.Of(Wood));
                    Require(board.Lies(1) && Vector3.Distance(board[1].At, findsBefore[1].At) > 0.1f && Flat(board[1].At, near, 0.05f), "the can lies where the wedge lay: " + board[1].State + " " + board[1].At);
                    return true;
                case "loops-same":
                    // Two of one kind may hang there. A swap that changes nothing does not happen, and the line says how to lay the other one down.
                    if (Once(0, 0.3f) && host) { Belt(Worker, Wood, 4); Run.LayTestFind(5, near); }
                    if (worker) { findFace = near + Vector3.up * FindSet.Lift; if (Turned(0, 2.8f) || Turned(1, 2.95f)) Turn(); }
                    if (Once(1, 1.5f) && worker) PressOn(5, "You have one like this already.\nTo lay down the wedge, choose it first (wheel or Q)");
                    if (Once(2, 2.2f) && worker) Take(5, 4);
                    if (Once(3, 2.7f)) { RequireLoops("a bandage for a bandage", Worker, Wood, 4); Require(board.Lies(5), "the bandage was taken: " + board[5].State); }
                    if (Once(4, 3.8f) && worker) PressOn(5, "Press E to take the bandage.\nThe wedge stays here");
                    if (Once(5, 5.2f)) { RequireLoops("two bandages", Worker, 5, 4); RequireHand("two bandages", Worker, HandRules.Of(5)); }
                    if (Once(6, 5.8f) && host) { Run.LayTestFind(Wood, InRow(36)); Run.LayTestFind(6, near); }
                    if (Once(7, 6.9f) && worker) PressOn(6, "You have two like this at your belt.");
                    if (Once(8, 7.4f) && worker) Take(6, 4);
                    if (t < 8.2f) return false;
                    RequireLoops("a third bandage", Worker, 5, 4);
                    Require(board.Lies(6), "the third bandage was taken: " + board[6].State);
                    return true;
                case "loops-wedges":
                    // A wedge with a punch in it is not like a whole one, and the punch stays in it. The one in the hand goes into the gate.
                    if (Once(0, 0.3f) && host) { Run.AddTestFind(ids[Worker], Wood); Run.AddTestFind(ids[Worker], Wood + 1, 1); Run.LayTestFind(Wood + 2, near); }
                    if (worker) { findFace = t < 7.2f ? near + Vector3.up * FindSet.Lift : Run.GateSet.WedgeAt(TestGate); if (Turned(0, 4.4f) || Turned(1, 4.55f) || Turned(2, 7.4f)) Turn(); if (Down(8.8f, 10.8f)) local.HoldTestUse(); }
                    if (Once(1, 1.5f) && worker) PressOn(Wood + 2, "Press E to take the wedge.\nThe wedge with 1 punch in it stays here");
                    if (Once(2, 2.9f)) { RequireLoops("a whole wedge", Worker, Wood, Wood + 2); Require(board.Lies(Wood + 1) && board[Wood + 1].Hits == 1 && board[Wood + 2].Hits == 0, "the punch stays in its wedge: " + board[Wood + 1].State + " " + board[Wood + 1].Hits + ", " + board[Wood + 2].Hits); }
                    if (Once(3, 3.6f) && worker) Line("the wedge with a punch", "Press E to take the wedge with 1 punch in it.\nThe wedge stays here");
                    if (Once(4, 5.4f) && worker) PressOn(Wood + 1, "Press E to take the wedge with 1 punch in it.\nThe wedge stays here");
                    if (Once(5, 6.5f)) { RequireLoops("the wedge with the punch again", Worker, Wood + 1, Wood + 2); Require(board[Wood + 1].Hits == 1 && board.Lies(Wood), "the wedge at the belt has its punch: " + board[Wood + 1].Hits + ", " + board[Wood].State); }
                    if (Once(6, 7.2f) && host) Put(Worker, AtWedge(TestGate, WedgeSide(TestGate)), "the place at the test gate");
                    if (Once(7, 8.6f)) RequireHand("the whole wedge", Worker, HandRules.Of(Wood + 2));
                    if (t < 11.6f) return false;
                    RequireLoops("the whole wedge in the gate", Worker, Wood + 1, -1); Require(WedgeIsIn(TestGate, Wood + 2) && board[Wood + 2].Hits == 0 && board[Wood + 1].Hits == 1, "the wedge in the hand is in the gate: " + board[Wood + 2].State);
                    RequireHand("after the wedge", Worker, HandRules.Empty);
                    return true;
                case "loops-shot":
                {
                    // A can hangs beside the stun gun, before it and after it. A shot uses up the gun and never the can, and a drink the can and never the gun.
                    if (Once(0, 0.3f) && host) { Belt(Worker, 0, Gun); body.SetTestStamina(0.2f); }
                    if (worker)
                    {
                        if (Down(1.2f, 1.8f) || Down(5.8f, 6.4f)) local.HoldTestUse(); else if (Down(1.8f, 2) || Down(6.4f, 6.6f)) local.ReleaseTestUse();
                        if (Turned(0, 4.6f) || Turned(1, 4.75f) || Turned(2, 9)) Turn();
                        if (Down(10.2f, 12.2f)) local.HoldTestUse();
                    }
                    bool drinks = body.FindInUse.Kind == FindKind.Drink;
                    if (t < 9.8f) Require(!drinks, "the shot drinks the can, at " + t);
                    if (Once(1, 3)) { Require(Shots == 1 && board[Gun].State == FindState.Gone, "the first shot: " + Shots + ", " + board[Gun].State); RequireLoops("the can after a shot", Worker, 0, -1); RequireHand("after a shot", Worker, HandRules.Empty); }
                    if (Once(2, 3.7f) && host) Belt(Worker, Gun, 0);
                    if (Once(3, 5.5f)) { RequireLoops("the gun before the can", Worker, Gun, 0); RequireHand("the gun before the can", Worker, HandRules.Of(Gun)); }
                    if (Once(4, 7.6f)) { Require(Shots == 2 && board[Gun].State == FindState.Gone, "the second shot: " + Shots + ", " + board[Gun].State); RequireLoops("the can after the second shot", Worker, -1, 0); }
                    if (Once(5, 8.2f) && host) { Belt(Worker, Gun, 0); body.SetTestStamina(0.2f); }
                    if (Once(6, 9.9f)) RequireHand("the can beside the gun", Worker, HandRules.Of(0));
                    findSeen |= drinks;
                    if (t < 13) return false;
                    Require(Shots == 2 && findSeen && board[0].State == FindState.Gone, "client 2 drank the can: " + Shots + ", " + findSeen + ", " + board[0].State);
                    RequireLoops("the gun after a drink", Worker, Gun, -1); RequireHand("after a drink", Worker, HandRules.Empty);
                    return true;
                }
                case "loops-out":
                {
                    // The wedge is the one that the step before has left in this gate. A wedge that is pulled out goes into the free loop and into the hand. With both loops full it lies at the feet, and the hand gets back what it had.
                    if (Once(0, 0.3f) && host) { Belt(Worker, 0); Run.SetTestWedge(TestGate, Wood + 2, true); Put(Worker, AtWedge(TestGate, WedgeSide(TestGate)), "the place at the wedged gate"); }
                    if (worker) { if (t > 0.3f) findFace = Run.GateSet.WedgeAt(TestGate); if (Down(1.2f, 3) || Down(5.4f, 7.2f)) local.HoldTestGate(LanPlayer.TestGateInView); }
                    if (Once(1, 4)) { RequireLoops("a wedge that was pulled out", Worker, 0, Wood + 2); RequireHand("a wedge that was pulled out", Worker, HandRules.Of(Wood + 2)); }
                    if (Once(2, 4.6f) && host) Run.SetTestWedge(TestGate, Wood + 1, true);
                    if (t < 8.2f) return false;
                    RequireLoops("a full belt", Worker, 0, Wood + 2); RequireHand("a full belt", Worker, HandRules.Of(Wood + 2));
                    Require(board.Lies(Wood + 1) && Flat(board[Wood + 1].At, body.transform.position, 0.8f), "with a full belt the wedge lies at the feet: " + board[Wood + 1].State + " " + board[Wood + 1].At);
                    return true;
                }
                case "loops-turns":
                    // The wheel goes round over the two finds and the paper, also in quick turns. The places on the bar never change.
                    if (Once(0, 0.3f) && host) Belt(Worker, 0, 4);
                    if (worker && (Turned(0, 1.6f) || Turned(1, 2.8f) || Turned(2, 2.9f) || Turned(3, 4.4f) || Turned(4, 4.5f))) Turn();
                    if (Once(1, 1.4f)) RequireHand("the last one that came", Worker, HandRules.Of(4));
                    if (Once(2, 2.6f)) { RequireHand("one turn", Worker, HandRules.Puzzle); if (worker) RequireChosen("one turn", 2, "Paper"); }
                    if (Once(3, 4.2f)) { RequireHand("two quick turns", Worker, HandRules.Of(4)); if (worker) RequireChosen("two quick turns", 1, "Bandage"); }
                    if (t < 5.8f) return false;
                    RequireHand("two more turns", Worker, HandRules.Of(0)); RequireLoops("after the turns", Worker, 0, 4);
                    if (worker) RequireChosen("two more turns", 0, "Energy drink");
                    return true;
                case "loops-use":
                {
                    // The wheel turns during every use, and each one goes on with its own find. Hands that use one take none.
                    var use = body.FindInUse;
                    if (Once(0, 0.3f) && host) { Belt(Worker, 4, 0); Patient(Worker, InRow(13), true); body.SetTestStamina(0.2f); Run.LayTestFind(1, near); }
                    if (worker)
                    {
                        if (Down(1.2f, 3.4f) || Down(4.6f, 10.3f) || Down(12.4f, 14.4f) || Down(16.8f, 17.6f)) local.HoldTestUse(); else if (Down(17.6f, 17.8f)) local.ReleaseTestUse();
                        if (Turned(0, 1.8f) || Turned(1, 1.95f) || Turned(2, 5.6f) || Turned(3, 13.2f) || Turned(4, 17.3f)) Turn();
                        if (Down(12, 15)) findFace = Run.GateSet.WedgeAt(TestGate);
                    }
                    // A can: the bandage is chosen while client 2 drinks.
                    if (Down(1.8f, 2.4f) && use.Kind != FindKind.None) Require(use.Is(0), "the wheel changes what client 2 drinks: " + use.Kind + " " + use.Find);
                    if (Once(1, 4.2f)) { Require(board[0].State == FindState.Gone && body.Life.Condition == SurvivorCondition.Injured, "client 2 drank the can and wound nothing: " + board[0].State + ", " + body.Life.Condition); RequireLoops("after the drink", Worker, 4, -1); RequireHand("after the drink", Worker, HandRules.Of(4)); }
                    // A bandage: a changed client asks for the can on the floor while it winds, with a free loop.
                    if (Once(2, 6.4f) && worker) { Require(use.Is(4), "client 2 winds: " + use.Kind); Take(1, 4); }
                    if (Down(6.4f, 9)) Require(use.Is(4) && board.Lies(1), "hands that wind take a find: " + use.Kind + ", " + board[1].State);
                    if (Once(3, 10.5f)) { Require(board[4].State == FindState.Gone && body.Life.Condition == SurvivorCondition.Healthy, "client 2 wound the bandage: " + board[4].State + ", " + body.Life.Condition); RequireLoops("after the bandage", Worker, -1, -1); }
                    // A wedge: the can is chosen while it goes in.
                    if (Once(4, 11.2f) && host) { Belt(Worker, 0, Wood); Put(Worker, AtWedge(TestGate, WedgeSide(TestGate)), "the place at the test gate"); }
                    if (Once(5, 14.9f)) { Require(WedgeIsIn(TestGate, Wood) && body.FindInUse.Kind == FindKind.None, "the wedge is in the gate: " + board[Wood].State); RequireLoops("after the wedge", Worker, 0, -1); }
                    // The stun gun: the can is chosen while it is up. The shot comes from the gun.
                    if (Once(6, 15.6f) && host) { Run.LayTestFind(Wood, InRow(36)); PutInRow(24, 27); Belt(Worker, 0, Gun); }
                    if (t < 19) return false;
                    Require(Shots == 1 && board[Gun].State == FindState.Gone, "client 2 fired the gun: " + Shots + ", " + board[Gun].State); RequireLoops("after the shot", Worker, 0, -1);
                    return true;
                }
                case "loops-drop":
                {
                    // Client 2 is caught with two finds, four gate keys, the glasses and the map: each thing lies beside the others, and nothing under the map.
                    // First in the open, then close to a wall.
                    if ((Once(0, 0.3f) || Once(4, 4.7f)) && host)
                    {
                        Vector3 at = InRow(13);
                        if (t > 4) { Require(Physics.Raycast(at + Vector3.up, Vector3.forward, out var wall, 8, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "a wall beside Cell Row"); at.z = wall.point.z - 0.55f; body.ResetLifeOnServer(); }
                        Put(Worker, at, "the place of client 2"); Belt(Worker, 0, Gun);
                        if (Run.Carried(ids[Worker]) != StoneThing.None) Run.PutStoneThingDownOnServer(body);
                        Run.GiveTestThings(ids[Worker], true, true, 0, 1, 2, 3);
                    }
                    if (Once(1, 1.6f) || Once(5, 6)) { RequireLoops("before the catch", Worker, 0, Gun); Require(Run.GateKeysOf(ids[Worker]) == GateRules.Keys && Run.HasFloorMap(ids[Worker]), "client 2 has the keys and the map"); }
                    if ((Once(2, 2.3f) || Once(6, 6.7f)) && host) Require(body.ReceiveHitOnServer(false), "client 2 is caught");       // when every computer has looked
                    if (!(Once(3, 3.9f) || Once(7, 8.3f))) return findStage > 7 && t > 8.8f;
                    RequireLoops("after the catch", Worker, -1, -1); RequireKeys("after the catch");
                    var lie = new System.Collections.Generic.List<Vector3> { board[0].At, board[Gun].At, Run.Stones.GlassesAt };
                    for (int key = 0; key < GateRules.Keys; key++) { Require(Run.GateKeys.Lies(key), "key " + key + " lies on the floor"); lie.Add(Run.GateKeys[key].At); }
                    Require(board.Lies(0) && board.Lies(Gun) && Run.Stones.GlassesCarrier == StoneBoard.Nobody && !Run.HasFloorMap(ids[Worker]), "all of it lies on the floor: " + board[0].State + ", " + board[Gun].State);
                    for (int a = 0; a < lie.Count; a++)
                    {
                        for (int b = 0; b < a; b++) Require(Vector3.Distance(lie[a], lie[b]) > 0.19f, "two things lie on each other: " + a + " and " + b + " at " + lie[a]);
                        Vector3 map = Run.MapPickup.transform.position; Require(Mathf.Abs(lie[a].x - map.x) > 0.3f || Mathf.Abs(lie[a].z - map.z) > 0.2f, "thing " + a + " lies under the map: " + lie[a] + ", " + map);
                    }
                    return false;
                }
                case "loops-raw":
                    // Client 1 is a changed client with a full belt. It names a find of nobody, of client 2, of the floor and a number that does not exist to lay
                    // down, and takes nothing. With a free loop the named one stays where it is.
                    if (Once(0, 0.3f) && host)
                    {
                        body.ResetLifeOnServer(); PutInRow(24, 27); Belt(Worker, 0); Belt(Searcher, 1, 5); Run.LayTestFind(2, InRow(25));
                        if (Run.Carried(ids[Worker]) != StoneThing.None && Run.Carried(ids[Worker]) != StoneThing.Paper) Run.PutStoneThingDownOnServer(body);
                        Run.GiveTestThings(ids[Worker], false, true, 0, 1, 2);
                    }
                    if (slot == Searcher)
                    {
                        findFace = InRow(25) + Vector3.up * FindSet.Lift;
                        int[] names = { 255, 200, 0, 2, 3, FindRules.MaxFinds, FindRules.MaxFinds - 1 };
                        if (findPress < names.Length && t > 1.4f + 0.4f * findPress) Take(2, names[findPress++]);
                        if (findPress == names.Length && t > 6) { findPress++; Take(2, 5); }
                    }
                    if (Once(1, 4.6f)) { RequireLoops("a changed client", Searcher, 1, 5); RequireLoops("the belt of client 2", Worker, 0, -1); Require(board.Lies(2) && !board.Lies(0), "a changed client moves a find: " + board[2].State + ", " + board[0].State); }
                    if (Once(2, 5.2f) && host) { Belt(Searcher, 5); Run.GiveTestPaper(ids[Worker], HandPaper); }
                    if (Once(3, 7.2f)) { RequireLoops("a free loop", Searcher, 5, 2); Require(!board.Lies(5), "with a free loop the named find falls: " + board[5].State); }
                    if (Once(4, 7.9f) && host) { Run.EmptyTestBelt(ids[Searcher]); PutHomeNow(Searcher); PutHomeNow(Carrier); }
                    if (t < 8.8f) return false;
                    RequireLoops("client 2 at the end", Worker, 0, -1);
                    return true;
                default:
                    Require(false, "unknown step of the loops " + command);
                    return false;
            }
        }
#endif
    }
}
