using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Part 1 of the stone puzzle in the game, inside the new floor's round test (Scripts/NewFloorRoundFixtureCommands.txt,
    // Docs/NewFloorStonesBuildPlan.md); part 2 is in NewFloorCluesProbe.cs. Every computer deals from the same seed, so each window knows what the host dealt.
    // The host is the monster. Client 1 searches, client 3 carries the sheet and is caught, client 2 works on the sheet,
    // pulls a wrong stone and the right one, and opens the exit.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private const int StoneSeed = 20261223, Searcher = 1, Worker = 2, Carrier = 3;
        private int stoneAlarms, stoneDone, stoneStage;
        private double stoneAt;              // when this computer saw what the step waits for; below 0: not yet
        private bool stoneSeen;
        // The first error that this computer logged since the puzzle's round began: a round must log none.
        private bool stoneLogHeard; private string stoneError;
        private void HearStoneLog(string line, string trace, LogType type)
        {
            if (stoneError == null && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                stoneError = line.Length > 160 ? line.Substring(0, 160) : line;
        }
        private Vector3 stoneFeet;

        private static void LookAt(Vector3 eye, Vector3 at, out float yaw, out float pitch)
        {
            var way = at - eye;
            yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -85, 85);
        }

        // Room for a body on the floor of a room. Other players do not count: the test moves them in the same step.
        private static bool StandFree(Vector3 feet)
        {
            feet.y = 0.1f;
            if (!Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            foreach (var hit in Physics.OverlapCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.GetComponentInParent<LanPlayer>() == null) return false;
            return true;
        }

        private static void RequireRoom(Vector3 feet, string what) => Require(StandFree(feet), what + " is not free floor in a room: " + feet);

        // A free place 0.9 m beside a thing on the floor, with a free line from the eye to it.
        private static bool Beside(Vector3 thing, out Vector3 feet)
        {
            for (int turn = 0; turn < 8; turn++)
            {
                feet = new Vector3(thing.x, 0.1f, thing.z) + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f;
                if (StandFree(feet) && StoneSet.Clear(feet + Vector3.up * 1.65f, thing + Vector3.up * 0.4f)) return true;
            }
            feet = thing;
            return false;
        }

        // This computer shows the pieces as the board says.
        private void RequireStoneView(StoneSet set, StoneBoard board)
        {
            var view = Run.TestStoneView; var things = Run.TestStoneRooms;
            Require(view != null && things != null, "this computer draws the stone puzzle");
            for (int i = 0; i < set.Places.Length; i++)
            {
                bool here = board.Pipe == i + 1; string wall = "stone wall " + i + " (" + set.PlaceNames[i] + ")";
                Require(view.Shows(i, "Pipe") == here && view.Shows(i, "Stones") == here && view.Shows(i, "Rubble") == here,
                    wall + (here ? " does not show its pipe and stones" : " shows a pipe or stones"));
                Require(view.Shows(i, "Stone") == (here && board.Solved) && view.Shows(i, "Hole") == (here && board.Solved),
                    wall + (here && board.Solved ? " does not show the stone that came out" : " shows a pulled stone"));
                Require(view.KeyShown(i) == (here && board.KeyOut) || here && board.KeyCarrier == EyesHere, wall + " shows the key wrongly: " + view.KeyShown(i));
            }
            // The rolled sheet and the key show where they lie, and in their carrier's hands (decision 134).
            bool carried = board.Sheet == SheetState.Away && !board.Lies(StoneThing.Sheet);
            Require(carried || view.RollShown == (board.Sheet == SheetState.Away), "the rolled sheet shows wrongly: " + view.RollShown);
            if (board.Lies(StoneThing.Sheet)) Require(Vector3.Distance(view.RollAt, board.SheetAt) < 0.01f, "the rolled sheet shows at " + view.RollAt + ", not " + board.SheetAt);
            else if (carried) RequireInHands("the rolled sheet", board.SheetCarrier, view.RollShown, view.RollAt, 0.5f, HandRules.Puzzle);
            if (board.Lies(StoneThing.ExitKey)) Require(Vector3.Distance(things.KeyAt, board.KeyAt) < 0.01f, "the exit key shows at " + things.KeyAt + ", not " + board.KeyAt);
            else if (board.KeyOut) RequireInHands("the exit key", board.KeyCarrier, things.KeyShown, things.KeyAt, 0.5f, HandRules.Puzzle);
            Require(view.FlatShown == (board.Sheet != SheetState.Away), "the flat sheet shows wrongly: " + view.FlatShown);
        }

        private bool StepNewFloorStones()
        {
            if (!command.StartsWith("stone-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (Run == null || local == null) return true;
            var floor = session.Rooms.NewFloorLayout;
            Require(floor != null, "the scene has the new Floor 1");
            float t = (float)Elapsed;
            if (!acted) { stoneAt = -1; stoneSeen = false; stoneStage = 0; }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the puzzle: " + stoneError);
            if (command == "stone-escape")
            {
                // The free survivors are on the landing behind the open exit: the round ends with their win. The prisoner does
                // not block it. Client 1 hops there, and counts in the air as well: the round ends long before the feet are down.
                float high = Player(Searcher).transform.position.y;
                if (!acted) { bodyMark = -1; bodyLeast = 99; bodyMost = 0; }
                if (slot == 0 && Run.PvpRunning)
                {
                    void Land(int player, float aside)
                    {
                        var landing = Run.Exit.Landing; var middle = (landing.LocalMin + landing.LocalMax) / 2;
                        var feet = landing.transform.TransformPoint(middle.x, 0, middle.z + aside); feet.y = 0.1f;
                        RequireRoom(feet, "the landing place " + feet);
                        Require(Run.Exit.ContainsLanding(feet), "the place " + feet + " is on the escape landing");
                        Player(player).ResetForRunOnServer(feet);
                    }
                    if (!acted) Land(Searcher, -0.6f);
                    if (bodyMark >= 0) bodyMost = t - (float)bodyMark;
                    else if (t > 1.2f && Player(Searcher).InAir && high > 0.55f && high > bodyLeast) { bodyMark = t; Land(Worker, 0.6f); }
                    bodyLeast = high;
                }
                acted = true;
                if (slot == Searcher && t > 0.8f && Run.PvpRunning) local.PressTestJump();
                local.SubmitTestInput(Vector2.zero, 90);
                if (Run.PvpRunning || t < 1) return true;
                if (slot == 0) Require(bodyMark > 0 && bodyMost < 0.25f, "a survivor in the air over the landing counts: the round goes on for " + bodyMost + " s");
                Require(Run.Lobby.Reason == PvpStopReason.SurvivorsWon, "the survivors won through the exit: " + Run.Lobby.Reason);
                Ack();
                return true;
            }
            var set = Run.StoneSetShown;
            Require(Run.PvpRunning && set != null && set == floor.Stones && session.Rooms.ShownLayout == floor, "the new floor shows its stone puzzle in a round");
            var deal = StonePuzzleDeal.Create(StoneSeed, StoneRules.Spots);
            var board = Run.Stones; var view = Run.TestStoneView;
            var wall = set.Places[deal.Place];
            int wrong = (deal.Column + 1) % StonePuzzleDeal.Symbols, row = deal.Row;
            LanPlayer monster = Player(0), searcher = Player(Searcher), worker = Player(Worker), carrier = Player(Carrier);
            Vector3 left = wall.TransformPoint(-1, 0.1f, -1), right = wall.TransformPoint(1, 0.1f, -1);
            Pose lying = set.SheetPose(wall, false), hanging = set.SheetPose(wall, true);
            Vector3 Lying(int column, int r) => lying.position + lying.rotation * StoneSet.SquareMiddle(column, r);
            Vector3 Hanging(int column, int r) => hanging.position + hanging.rotation * StoneSet.SquareMiddle(column, r);
            Vector3 lyingEdge = lying.position + lying.rotation * new Vector3(0, 0.88f, 0), hangingEdge = hanging.position + hanging.rotation * new Vector3(0, 0.88f, 0);
            Vector3 roll = board.SheetAt + Vector3.up * 0.4f;
            var hold = local.TestStoneHold;
            double now = Run.NetworkManager.ServerTime.Time;
            Vector3? face = null;            // what this computer's player looks at; nothing: east
            float faceYaw = 90;
            Vector2 axes = Vector2.zero;
            bool done = false;
            bool first = !acted;
            acted = true;
            if (first) { stoneDone = hold.Done; stoneRings = Run.PipeRings(PipeMouth.Stone); stoneKnocks = 0; }
            Vector3 stonePipe = PipeOpening(set, wall, PipeMouth.Stone);
            void KnockRaw(int stage) { if (stoneKnocks != stage) return; stoneKnocks++; LookAt(local.PhysicalEye, stonePipe, out float yaw, out float pitch); local.SendTestKnock(PipeMouth.Stone, yaw, pitch); }
            void Take(StoneThing thing, Vector3 at) { LookAt(local.PhysicalEye, at, out float yaw, out float pitch); local.SendTestStoneTake(thing, yaw, pitch); }
            switch (command)
            {
                case "stone-check-start":
                    if (t < 0.6f) break;
                    Require(board.Active && board.Pipe == 0 && board.Sheet == SheetState.Away && board.Holes == 0 && !board.Solved && !board.ExitOpen && !board.KeyOut &&
                        board.SheetCarrier == StoneBoard.Nobody && board.KeyCarrier == StoneBoard.Nobody && board.Act == StoneAct.None && !board.CutThisTime,
                        "a new round starts the stone puzzle anew");
                    Require(Vector3.Distance(board.SheetAt, set.Spot(deal.SheetSpot)) < 0.01f, "the rolled sheet lies at its dealt place: " + board.SheetAt);
                    Require(board.RedIsColumns == deal.RedIsColumns, "the strips have their dealt colours");
                    for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                        Require(board.ColumnSymbol(i) == deal.ColumnSymbol(i) && board.RowSymbol(i) == deal.RowSymbol(i), "strip place " + i + " shows its dealt symbols");
                    RequireStoneView(set, board);
                    RequireClueStart(set, board, deal);
                    Require(!Run.Exit.IsOpen && !Run.FloorExitReady && !Run.Finale.Started, "the exit is shut and no clock runs");
                    Require(Run.TrailMarks == 0 && local.CurseLeft == 0 && local.StoneMark == -1, "no trail, no curse and no mark on the map at the start");
                    for (int i = 0; i < 4; i++) Require(Run.Carried(ids[i]) == StoneThing.None, "player " + i + " carries nothing");
                    if (slot == 0) Require(Run.TestStoneDeal != null && Run.TestStoneDeal.Seed == StoneSeed && Run.TestStoneDeal.Place == deal.Place, "the host dealt from the test's seed");
                    stoneAlarms = Run.StoneAlarms;
                    done = true;
                    break;
                case "stone-monster-cannot":
                    // The monster holds E at the right wall and presses E on the sheet: nothing happens.
                    if (first && slot == 0)
                    {
                        RequireRoom(left, "the place at the stone wall " + left);
                        monster.ResetForRunOnServer(left);
                    }
                    if (slot == 0)
                    {
                        if (t < 4.2f) { face = wall.TransformPoint(-1, 1.2f, 0); if (t > 0.5f && t < 4) local.HoldTestStone(StoneAct.Search, deal.Place); }
                        else
                        {
                            if (!stoneSeen)
                            {
                                stoneSeen = true;
                                Require(Beside(board.SheetAt, out stoneFeet), "a free place beside the rolled sheet at " + board.SheetAt);
                                monster.ResetForRunOnServer(stoneFeet);
                            }
                            face = roll;
                            if (stoneAt < 0 && t > 4.9f) { stoneAt = t; Take(StoneThing.Sheet, roll); }
                        }
                    }
                    if (t > 1 && t < 4) Require(board.Act == StoneAct.None && (slot != 0 || hold.Act == StoneAct.None), "the monster's hands are at the puzzle");
                    if (t < 5.8f) break;
                    Require(board.Pipe == 0 && board.SheetCarrier == StoneBoard.Nobody, "the monster searched a wall or took the sheet");
                    if (slot == 0)
                    {
                        Require(Vector3.Distance(monster.transform.position, stoneFeet) < 0.3f, "the monster stood beside the sheet");
                        Require(floor.TryGetEntry(Run.Lobby, ids[0], out var start), "the host's entry");
                        monster.ResetForRunOnServer(start);
                    }
                    done = true;
                    break;
                case "stone-search-wrong":
                {
                    // Another of the five walls: three seconds of searching find nothing, and nothing shows.
                    int other = (deal.Place + 1) % StonePuzzleDeal.Places;
                    var place = set.Places[other];
                    if (first && slot == 0)
                    {
                        var feet = place.TransformPoint(0, 0.1f, -1);
                        RequireRoom(feet, "the place at another wall " + feet);
                        searcher.ResetForRunOnServer(feet);
                    }
                    if (slot == Searcher)
                    {
                        face = place.TransformPoint(0, 1.2f, 0);
                        if (t > 0.5f && hold.Done == stoneDone) local.HoldTestStone(StoneAct.Search, other);
                        if (hold.Done != stoneDone && stoneAt < 0)
                        {
                            stoneAt = t;
                            Require(hold.News == StoneNews.NothingHere && t > 0.5f + StoneRules.SearchSeconds - 0.2f, "a wrong wall says nothing is there after three seconds: " + hold.News + " at " + t);
                        }
                    }
                    if (t < 4.4f) break;
                    if (slot == Searcher) Require(stoneAt > 0, "the search of another wall came to an end");
                    Require(board.Pipe == 0, "a pipe came out of another wall");
                    RequireStoneView(set, board);
                    done = true;
                    break;
                }
                case "stone-search-early":
                {
                    // The survivor still stands at the other wall and asks for the right one: out of reach. Then from in
                    // front of the right wall, half a search and a let-go find nothing.
                    var other = set.Places[(deal.Place + 1) % StonePuzzleDeal.Places];
                    if (first && slot == 0)
                        Require(Vector3.Distance(searcher.transform.position, other.TransformPoint(0, 0.1f, -1)) < 0.3f, "the searcher still stands at the other wall");
                    if (slot == 0 && t > 4.1f && !stoneSeen) { stoneSeen = true; RequireRoom(left, "the place at the stone wall " + left); searcher.ResetForRunOnServer(left); }
                    if (slot == Searcher)
                    {
                        face = t < 4.1f ? other.TransformPoint(0, 1.2f, 0) : wall.TransformPoint(-1, 1.2f, 0);
                        if (t > 0.5f && t < 3.9f || t > 4.7f && t < 6.2f) local.HoldTestStone(StoneAct.Search, deal.Place);
                        if (t > 1 && t < 3.9f) Require(hold.Act == StoneAct.None, "the host takes a search from out of reach");
                        if (t > 5.4f && t < 6 && hold.Act == StoneAct.Search) stoneSeen = true;
                    }
                    Require(board.Pipe == 0, "the pipe came out of a search that was not finished or out of reach");
                    if (t < 7.2f) break;
                    if (slot == Searcher) Require(stoneSeen && hold.Act == StoneAct.None && hold.Done == stoneDone, "a search from in front begins, and ends with the let-go");
                    done = true;
                    break;
                }
                case "stone-search":
                    // Three seconds at the right wall: the plaster falls off and the pipe is out, on every computer.
                    if (slot == Searcher)
                    {
                        face = wall.TransformPoint(-1, 1.2f, 0);
                        if (t > 0.4f && board.Pipe == 0) local.HoldTestStone(StoneAct.Search, deal.Place);
                    }
                    if (board.Pipe != 0 && stoneAt < 0)
                    {
                        stoneAt = t;
                        Require(t > 0.4f + StoneRules.SearchSeconds - 0.3f, "the pipe is out after three seconds: " + t);
                    }
                    Require(t < 5, "the search of the right wall finds the pipe");
                    if (stoneAt < 0 || t < stoneAt + 0.4f) break;
                    Require(board.Pipe == deal.Place + 1, "the pipe is out of the dealt wall: " + board.Pipe);
                    RequireStoneView(set, board);
                    if (slot == Searcher) Require(hold.Done == (byte)(stoneDone + 1) && hold.News == StoneNews.PipeOut, "the searcher reads that the pipe came out: " + hold.News);
                    done = true;
                    break;
                case "stone-take-sheet":
                    // A press of E from across the map takes nothing. Beside the sheet it takes it.
                    if (first && slot == 0)
                    {
                        Require(Beside(board.SheetAt, out var feet), "a free place beside the rolled sheet at " + board.SheetAt);
                        carrier.ResetForRunOnServer(feet);
                    }
                    if (slot == Carrier || slot == Searcher) face = roll;
                    if (slot == Searcher && !stoneSeen && t > 0.6f) { stoneSeen = true; Take(StoneThing.Sheet, roll); }
                    if (t > 1.2f && t < 1.4f) Require(board.SheetCarrier == StoneBoard.Nobody, "a survivor takes the sheet from across the map");
                    if (slot == Carrier && stoneAt < 0 && t > 1.5f) { stoneAt = t; Take(StoneThing.Sheet, roll); }
                    if (t < 2.6f) break;
                    Require(board.SheetCarrier == ids[Carrier] && Run.Carried(ids[Carrier]) == StoneThing.Sheet && Run.Carried(ids[Searcher]) == StoneThing.None,
                        "the survivor beside the sheet carries it: " + board.SheetCarrier);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                case "stone-put-down":
                    // G: the sheet lies at the feet. E takes it again.
                    if (slot == Carrier)
                    {
                        if (!stoneSeen && t > 0.4f) { stoneSeen = true; local.SendTestStonePut(); }
                        if (t > 1.2f) face = roll;
                        if (stoneAt < 0 && t > 1.7f) { stoneAt = t; Take(StoneThing.Sheet, roll); }
                    }
                    if (t > 1.2f && t < 1.6f)
                    {
                        var feet = carrier.transform.position;
                        Require(board.SheetCarrier == StoneBoard.Nobody && Vector2.Distance(new Vector2(board.SheetAt.x, board.SheetAt.z), new Vector2(feet.x, feet.z)) < 0.3f &&
                            Mathf.Abs(board.SheetAt.y) < 0.05f, "the sheet lies at the feet of the survivor who put it down: " + board.SheetAt + " against " + feet);
                        RequireStoneView(set, board);
                    }
                    if (t < 2.7f) break;
                    Require(board.SheetCarrier == ids[Carrier], "the survivor takes the sheet again");
                    done = true;
                    break;
                case "stone-capture-drops":
                {
                    // Decision 133: the monster catches the carrier, and the sheet lies where the carrier stood.
                    Vector3 strip = floor.Entries[1].position + Vector3.back * 2.3f, stood = strip + Vector3.right * 0.75f;
                    if (first && slot == 0)
                    {
                        RequireRoom(strip + Vector3.left * 0.75f, "the monster's place in the Start room"); RequireRoom(stood, "the carrier's place in the Start room");
                        monster.ResetForRunOnServer(strip + Vector3.left * 0.75f); carrier.ResetForRunOnServer(stood);
                    }
                    if (slot == 0 && !stoneSeen && t > 0.9f)
                    {
                        stoneSeen = true;
                        Require(board.SheetCarrier == ids[Carrier], "the carrier still has the sheet before the hit");
                        local.SendTestRawAttack(90, 0, Run.Stamp);
                    }
                    Require(t < 5, "the monster catches the carrier: " + carrier.Life.Condition);
                    if (carrier.Life.Condition != SurvivorCondition.Imprisoned || t < 1.8f) break;
                    Require(board.SheetCarrier == StoneBoard.Nobody && Run.Carried(ids[Carrier]) == StoneThing.None &&
                        Vector2.Distance(new Vector2(board.SheetAt.x, board.SheetAt.z), new Vector2(stood.x, stood.z)) < 0.4f && Mathf.Abs(board.SheetAt.y) < 0.05f,
                        "the sheet lies where its carrier was caught: " + board.SheetAt + " against " + stood);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                }
                case "stone-take-again":
                    // Another survivor takes the sheet from where it fell.
                    if (first && slot == 0)
                    {
                        Require(floor.TryGetEntry(Run.Lobby, ids[0], out var start), "the host's entry");
                        monster.ResetForRunOnServer(start);
                    }
                    if (slot == 0 && !stoneSeen && t > 0.3f)
                    {
                        stoneSeen = true;
                        Require(Beside(board.SheetAt, out var feet), "a free place beside the fallen sheet at " + board.SheetAt);
                        worker.ResetForRunOnServer(feet);
                    }
                    if (slot == Worker)
                    {
                        face = roll;
                        if (stoneAt < 0 && t > 1.2f) { stoneAt = t; Take(StoneThing.Sheet, roll); }
                    }
                    // With a lost packet the sheet may still be on its way into the hand after two seconds.
                    if (t < 3.2f) break;
                    Require(board.SheetCarrier == ids[Worker], "another survivor takes the fallen sheet: " + board.SheetCarrier);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                case "stone-lay":
                    // One second rolls the sheet out. E stays down afterwards and starts nothing: no square is cut.
                    if (first && slot == 0)
                    {
                        RequireRoom(left, "the place at the stone wall " + left); RequireRoom(right, "the place at the stone wall " + right);
                        worker.ResetForRunOnServer(left); searcher.ResetForRunOnServer(right);
                    }
                    if (board.Sheet == SheetState.OnFloor && stoneAt < 0)
                    {
                        stoneAt = t;
                        Require(t > 0.6f + StoneRules.LayDownSeconds - 0.3f, "the sheet lies after one second: " + t);
                    }
                    if (board.Act == StoneAct.LayDown) { stoneSeen = true; Require(board.Doer == ids[Worker], "the hands at the sheet are the carrier's"); }
                    if (slot == Worker)
                    {
                        face = stoneAt < 0 ? wall.TransformPoint(-1, 1.2f, 0) : Lying(wrong, row);
                        if (stoneAt < 0 && t > 0.6f) local.HoldTestStone(StoneAct.LayDown);
                        else if (stoneAt >= 0 && t < stoneAt + 3.7f) local.HoldTestStone(StoneAct.Cut, wrong, row);
                    }
                    Require(t < 3 || stoneAt >= 0, "the carrier lays the sheet down at the stones");
                    if (stoneAt < 0 || t < stoneAt + 3.9f) break;
                    Require(stoneSeen && board.Sheet == SheetState.OnFloor && board.SheetCarrier == StoneBoard.Nobody && board.Holes == 0 && !board.CutThisTime,
                        "the sheet lies uncut: one press of E is one act");
                    RequireStoneView(set, board);
                    if (slot == Worker) Require(hold.Done == (byte)(stoneDone + 1) && hold.Act == StoneAct.None, "the carrier's hands did one thing: " + hold.Done);
                    done = true;
                    break;
                case "stone-two-hands":
                    // One pair of hands at the sheet. The first survivor starts a cut and lets go: nothing is cut. The second
                    // waits, then cuts a wrong square in three seconds of their own. Hands at the sheet do not knock on the pipe beside it.
                    if (slot == Searcher)
                    {
                        face = Lying(deal.Column, deal.Row);
                        if (t > 0.4f && t < 2) local.HoldTestStone(StoneAct.Cut, deal.Column, deal.Row);
                        if (t > 1.5f) KnockRaw(0);
                    }
                    Require(Run.PipeRings(PipeMouth.Stone) == stoneRings, "hands at the sheet knock on the pipe");
                    if (slot == Worker)
                    {
                        face = Lying(wrong, row);
                        if (t > 0.9f && !board.IsCut(wrong, row)) local.HoldTestStone(StoneAct.Cut, wrong, row);
                        if (t > 1.3f && t < 1.9f) Require(hold.Act == StoneAct.None, "a second pair of hands works at the sheet");
                    }
                    if (t > 1.3f && t < 1.9f)
                        Require(board.Act == StoneAct.Cut && board.Doer == ids[Searcher] && board.A == deal.Column && board.B == deal.Row, "the first survivor's hands are at the sheet: " + board.Act);
                    if (board.IsCut(wrong, row) && stoneAt < 0)
                    {
                        stoneAt = t;
                        Require(t > 2 + StoneRules.CutSeconds - 0.4f, "the second survivor's three seconds begin when the sheet is free: " + t);
                    }
                    Require(t < 7, "the second survivor cuts a square");
                    if (stoneAt < 0 || t < stoneAt + 0.6f) break;
                    Require(board.Holes == 1ul << row * 8 + wrong && board.CutThisTime && !board.IsCut(deal.Column, deal.Row), "one square is cut out, the second survivor's: " + board.Holes);
                    Require(!view.SquareShown(wrong, row) && view.SquareShown(deal.Column, deal.Row), "the cut square is gone from the sheet on this computer");
                    done = true;
                    break;
                case "stone-hang":
                    // Three seconds pull the sheet up the wall and pin it.
                    if (slot == Worker)
                    {
                        face = board.Sheet == SheetState.Hanging ? hangingEdge : lyingEdge;
                        if (t > 0.4f && board.Sheet == SheetState.OnFloor) local.HoldTestStone(StoneAct.HangUp);
                    }
                    if (board.Sheet == SheetState.Hanging && stoneAt < 0)
                    {
                        stoneAt = t;
                        Require(t > 0.4f + StoneRules.HangUpSeconds - 0.3f, "the sheet hangs after three seconds: " + t);
                    }
                    Require(t < 5, "the sheet is hung up");
                    if (stoneAt < 0 || t < stoneAt + 1.1f) break;
                    Require(view.Up > 0.99f, "the sheet hangs on this computer: " + view.Up);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                case "stone-curse":
                {
                    // A wrong stone: the hand is cursed and the stones are stuck, for 20 seconds. The cursed hand works at
                    // nothing, rescues nobody, takes no paper map, knocks on no pipe and lifts a gate at half speed, and only the
                    // monster's computer shows its trail.
                    if (board.StuckUntil > now && stoneAt < 0) stoneAt = t;
                    float u = stoneAt < 0 ? -1 : t - (float)stoneAt;
                    Require(t < 4 || stoneAt >= 0, "the wrong stone sticks the stones");
                    var gates = Run.GateSet; var opening = gates.Opening(TestGate);
                    Vector3 atGate = GatePlace(opening, 0.7f, 0.9f), rescuer = Run.HoldingPosition(ids[Carrier]) + Vector3.back * 1.5f;
                    if (slot == Worker)
                    {
                        face = Hanging(wrong, row);
                        if (u < 0) { if (t > 0.4f) local.HoldTestStone(StoneAct.Pull, wrong, row); }
                        else if (u < 2.6f) { face = hangingEdge; if (u > 0.4f && u < 2.4f) local.HoldTestStone(StoneAct.TakeDown); }
                        else if (u < 6.4f) { face = null; faceYaw = wall.eulerAngles.y; if (u > 2.7f && u < 6.2f) axes = new Vector2((int)((u - 2.7f) / 0.7f) % 2 == 0 ? 1 : -1, 0); }
                        else if (u < 10.4f) { face = null; faceYaw = GateYaw(opening) + 180; if (u > 7.1f && u < 9.4f) local.HoldTestGate(TestGate); }
                        else if (u < 14) { face = carrier.PhysicalEye; if (u > 11 && u < 13.8f) local.HoldTestRescue(carrier); }
                        else if (u < 16.5f)
                        {
                            // A press of E on the paper map on its shelf.
                            face = Run.MapPickup.transform.position;
                            if (u > 14.8f && !stoneSeen)
                            {
                                var aim = Quaternion.LookRotation(Run.MapPickup.transform.position - local.PhysicalEye).eulerAngles;
                                stoneSeen = local.SendTestInteraction(Run.NetworkObject, aim.y, Mathf.DeltaAngle(0, aim.x));
                            }
                        }
                        else if (u > 19.1f) face = Hanging(wrong, row);
                        if (u > 0.6f && u < 0.9f)
                            Require(hold.Done == (byte)(stoneDone + 1) && hold.News == StoneNews.WrongStone && local.CurseLeft > HandCurse.Seconds - 2, "the hand that pulled a wrong stone is cursed: " + hold.News + ", " + local.CurseLeft);
                        if (u > 1 && u < 2.4f) Require(hold.Act == StoneAct.None, "a cursed hand works at the sheet");
                    }
                    if (slot == Searcher && u >= 0 && u < 2.6f)
                    {
                        face = Hanging(wrong, row);
                        if (u > 0.4f && u < 2.4f) local.HoldTestStone(StoneAct.Pull, wrong, row);
                        if (u > 1) Require(hold.Act == StoneAct.None && local.CurseLeft == 0, "the stones are stuck for everyone, and only the puller is cursed");
                    }
                    if (slot != Worker) Require(local.CurseLeft == 0, "only the survivor who pulled is cursed");
                    if (u >= 0 && u < 14) Require(board.Sheet == SheetState.Hanging && !board.Solved && board.StuckUntil > now, "the sheet hangs and the stones are stuck");
                    if (slot != 0) Require(Run.TrailMarks == 0, "a computer that is not the monster's shows the trail: " + Run.TrailMarks);
                    if (slot == 0 && u > 6.2f && u < 6.4f) Require(Run.TrailMarks >= 2, "the monster's computer shows the trail of the cursed hand: " + Run.TrailMarks);
                    if (slot == 0 && u > 6.5f && stoneStage == 0)
                    {
                        stoneStage = 1;
                        RequireRoom(atGate, "the place at the test gate " + atGate);
                        worker.ResetForRunOnServer(atGate);
                    }
                    if (u > 9.1f && u < 9.3f)
                        Require(!Run.GateOpen(TestGate) && Run.GateLift(TestGate) > 0.1f && Run.GateLift(TestGate) < 0.99f, "a cursed hand lifts a gate at half speed: " + Run.GateLift(TestGate));
                    if (slot == 0 && u > 10.4f && stoneStage == 1)
                    {
                        stoneStage = 2;
                        RequireRoom(rescuer, "the rescuer's place at Holding " + rescuer);
                        worker.ResetForRunOnServer(rescuer);
                    }
                    if (u > 13.8f) Require(carrier.Life.Condition == SurvivorCondition.Imprisoned, "a cursed hand rescues the prisoner");
                    if (slot == 0 && u > 14 && stoneStage == 2)
                    {
                        stoneStage = 3;
                        var shelf = floor.MapHome.position + floor.MapHome.forward * 1.1f; shelf.y = 0.1f;
                        Require(!Run.HasFloorMap(ids[Worker]) && Run.MapPickup.gameObject.activeSelf, "the paper map lies on its shelf in this round");
                        worker.ResetForRunOnServer(shelf);
                    }
                    if (u > 16 && u < 16.4f)
                    {
                        Require(!Run.HasFloorMap(ids[Worker]) && Run.MapPickup.gameObject.activeSelf, "a cursed hand takes the paper map");
                        if (slot == Worker) Require(stoneSeen && local.StoneMark == -1, "the cursed survivor pressed E on the map and knows no stone wall from it");
                    }
                    // At the pipe's end with the cursed hand: neither a press of E nor what a changed client sends. Then the friend beside
                    // them knocks with a good hand, and both hear it.
                    Vector3 atPipe = Stand(wall, 0.2f, 1);
                    if (slot == 0 && u > 16.5f && stoneStage == 3) { stoneStage = 4; RequireRoom(atPipe, "the place beside the stone wall's pipe " + atPipe); worker.ResetForRunOnServer(atPipe); }
                    if (slot == Worker && u > 16.5f && u < 18.9f)
                    {
                        face = stonePipe;
                        if (u > 17.4f && u < 17.5f) { RequireKnockLine(KnockLine + VoicesLine); local.PressTestKnock(); }
                        if (u > 17.6f) KnockRaw(0);
                    }
                    if (slot == Searcher && u > 17.8f && u < 19.2f)
                    {
                        face = stonePipe;
                        if (u > 18.2f) { if (stoneKnocks == 0) { stoneKnocks = 1; local.PressTestKnock(); } }
                    }
                    if (u > 14 && u < 18.2f) Require(Run.PipeRings(PipeMouth.Stone) == stoneRings && !set.Fist.gameObject.activeSelf, "a cursed hand knocks on the pipe");
                    if (u > 18.8f && u < 19) Require(Run.PipeRings(PipeMouth.Stone) == stoneRings + (slot == Worker || slot == Searcher ? 1 : 0), "a good hand knocks on the pipe: " + (Run.PipeRings(PipeMouth.Stone) - stoneRings) + " rings");
                    if (slot == 0 && u > 19 && stoneStage == 4) { stoneStage = 5; worker.ResetForRunOnServer(left); }
                    if (u < HandCurse.Seconds + 0.8f) break;
                    Require(local.CurseLeft == 0 && board.StuckUntil <= now && Run.TrailMarks == 0 && Run.GateLift(TestGate) == 0 && !Run.GateOpen(TestGate),
                        "after 20 seconds the curse, the stuck stones and the trail are over, and the gate is down");
                    done = true;
                    break;
                }
                case "stone-take-down":
                    if (slot == Worker)
                    {
                        face = board.Sheet == SheetState.Hanging ? hangingEdge : lyingEdge;
                        if (t > 0.4f && board.Sheet == SheetState.Hanging) local.HoldTestStone(StoneAct.TakeDown);
                    }
                    if (board.Sheet == SheetState.OnFloor && stoneAt < 0) stoneAt = t;
                    Require(t < 4, "the sheet is taken down");
                    if (stoneAt < 0 || t < stoneAt + 1.1f) break;
                    Require(!board.CutThisTime && view.Up < 0.01f, "the sheet lies again and takes another cut: " + view.Up);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                case "stone-cut-right":
                    if (slot == Worker)
                    {
                        face = Lying(deal.Column, deal.Row);
                        if (t > 0.4f && !board.IsCut(deal.Column, deal.Row)) local.HoldTestStone(StoneAct.Cut, deal.Column, deal.Row);
                    }
                    if (board.IsCut(deal.Column, deal.Row) && stoneAt < 0) stoneAt = t;
                    Require(t < 5, "the right square is cut out");
                    if (stoneAt < 0 || t < stoneAt + 0.6f) break;
                    Require(board.Holes == (1ul << row * 8 + wrong | 1ul << deal.Row * 8 + deal.Column) && board.CutThisTime, "two squares are cut out; the old hole stays: " + board.Holes);
                    done = true;
                    break;
                case "stone-pull-right":
                    // The right stone comes out: the key lies behind it, and every computer hears the alarm once.
                    if (slot == Worker)
                    {
                        face = Hanging(deal.Column, deal.Row);
                        if (t > 0.4f && !board.Solved) local.HoldTestStone(StoneAct.Pull, deal.Column, deal.Row);
                    }
                    if (board.Solved && stoneAt < 0) stoneAt = t;
                    Require(t < 4, "the right stone comes out");
                    if (stoneAt < 0 || t < stoneAt + 0.6f) break;
                    Require(board.Column == deal.Column && board.Row == deal.Row && board.KeyOut && board.KeyInWall && board.KeyCarrier == StoneBoard.Nobody &&
                        Vector3.Distance(board.KeyAt, set.KeyInWall(wall, deal.Column, deal.Row)) < 0.01f, "the key lies in the hole of the right stone");
                    Require(Run.StoneAlarms == stoneAlarms + 1, "this computer heard the alarm once: " + (Run.StoneAlarms - stoneAlarms));
                    Require(!Run.Exit.IsOpen && !Run.Finale.Started, "the stone alone opens no exit and starts no clock");
                    RequireStoneView(set, board);
                    if (slot == Worker) Require(hold.News == StoneNews.RightStone, "the puller reads that the stone came out: " + hold.News);
                    done = true;
                    break;
                case "stone-take-key":
                    // The key lies in the hole, up to 2.2 m high. The survivor steps in front of it.
                    if (first && slot == 0)
                    {
                        float x = Mathf.Clamp(wall.InverseTransformPoint(board.KeyAt).x, -1, 0.2f);   // the other survivor stands at +1
                        var feet = wall.TransformPoint(x, 0.1f, -1);
                        RequireRoom(feet, "the place in front of the key " + feet);
                        worker.ResetForRunOnServer(feet);
                    }
                    if (slot == Worker)
                    {
                        face = board.KeyAt;
                        if (stoneAt < 0 && t > 0.6f) { stoneAt = t; Take(StoneThing.ExitKey, board.KeyAt); }
                    }
                    if (t < 1.6f) break;
                    Require(board.KeyCarrier == ids[Worker] && !board.KeyInWall && board.KeyOut && Run.Carried(ids[Worker]) == StoneThing.ExitKey, "the survivor carries the exit key: " + board.KeyCarrier);
                    RequireStoneView(set, board);
                    done = true;
                    break;
                case "stone-open-exit":
                {
                    // Without the key the door stays shut. With it, one second opens the exit, and the 120 seconds start.
                    var leaf = Run.ExitLeaf; var exit = Run.Exit.transform;
                    Require(leaf != null, "the exit has its door leaf");
                    Vector3 door = exit.InverseTransformPoint(leaf.GetComponentInChildren<Collider>(true).bounds.center);
                    Vector3 Before(float side) { var p = exit.TransformPoint(door.x - 1, 0, door.z + side); p.y = 0.1f; return p; }
                    Vector3 Leaf(float side) { var p = exit.TransformPoint(door.x, 0, door.z + side); p.y = 1.3f; return p; }
                    if (first && slot == 0)
                    {
                        RequireRoom(Before(0.45f), "the place at the exit door " + Before(0.45f)); RequireRoom(Before(-0.45f), "the place at the exit door " + Before(-0.45f));
                        searcher.ResetForRunOnServer(Before(0.45f)); worker.ResetForRunOnServer(Before(-0.45f));
                    }
                    if (slot == Searcher)
                    {
                        face = Leaf(0);
                        if (t > 0.8f && t < 2.5f) local.HoldTestStone(StoneAct.OpenExit);
                        if (t > 1.3f && t < 2.5f) Require(hold.Act == StoneAct.None, "a survivor without the key opens the exit");
                    }
                    if (slot == Worker)
                    {
                        face = Leaf(0);
                        if (t > 2.8f && !board.ExitOpen) local.HoldTestStone(StoneAct.OpenExit);
                    }
                    if (t < 2.7f) Require(!board.ExitOpen && !Run.Exit.IsOpen && !Run.Finale.Started, "the exit opens without the key");
                    if (board.ExitOpen && stoneAt < 0)
                    {
                        stoneAt = t;
                        Require(t > 2.8f + StoneRules.ExitSeconds - 0.3f, "the exit opens after one second with the key: " + t);
                    }
                    Require(t < 6, "the key opens the exit");
                    if (stoneAt < 0 || t < stoneAt + 0.8f) break;
                    Require(!board.KeyOut && board.KeyCarrier == StoneBoard.Nobody && Run.Carried(ids[Worker]) == StoneThing.None, "the key stays in the lock");
                    Require(Run.FloorExitReady && Run.Exit.IsOpen && Run.Finale.Started, "the open exit starts the 120 seconds on this computer");
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown stone step " + command);
                    break;
            }
            if (face.HasValue)
            {
                LookAt(local.PhysicalEye, face.Value, out float yaw, out float pitch);
                local.SubmitTestInput(axes, yaw, pitch);
            }
            else local.SubmitTestInput(axes, faceYaw);
            if (done) Ack();
            return true;
        }
#endif
    }
}
