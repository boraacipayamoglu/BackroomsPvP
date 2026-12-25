using System;
using UnityEngine;

namespace BackroomsPvP
{
    // Part 2 of the stone puzzle in the game, inside the new floor's round test (Docs/NewFloorCluesBuildPlan.md): the papers and
    // the fire, the glasses, the colours, and what every computer shows of them. The host is the monster. Clients 1 and 2 work
    // at the fire. Client 2 wears the glasses, also at the Security seat. Client 1 is caught with a paper and later eliminated.
    // Client 3 leaves with the glasses on and comes back as a spectator. A second round ends with the glasses on.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private int clueFirst = 1;           // the survivor who got the paper that two pressed E for
        private int clueStage;               // how far this computer's own hands are in a step
        private double clueStageAt;
        private bool clueBoth, clueHot;      // two papers burned at once; this computer's own hand was hot
        private Vector3 clueStood;           // where client 3 stood before leaving
        private readonly float[] clueSize = new float[StonePuzzleDeal.Symbols];      // how big each paper was in the last frame; 0: it did not show
        private ulong clueEyes;

        // Whose eyes this computer's picture shows: nobody's at the Security seat.
        private ulong EyesHere => Local.CctvAllowed ? StoneBoard.Nobody : Local.SpectatingAllowed ? Local.SpectatorTargetId : Local.OwnerClientId;

        // A carried thing shows before the eyes of its carrier when it is in the hand, and at the carrier's body for everyone else: out in the right hand,
        // or at the belt and on the back (decision 138). thing: its number in HandRules; Empty: it is in use, or on the face.
        private void RequireInHands(string what, ulong carrier, bool shown, Vector3 at, float low = 0.5f, byte thing = HandRules.Empty)
        {
            if (carrier == Local.OwnerClientId && EyesHere != carrier) { Require(!shown, what + " shows on the Security screen of its own carrier"); return; }
            var hand = Run.TestPictureHand;
            if (carrier == EyesHere && thing != HandRules.Empty && !(hand.Thing == thing && hand.Way > 0))
            {
                Require(!shown || Local.LocalCamera.WorldToViewportPoint(at).y < 0, what + " shows before the eyes of its own carrier, and the hand holds " + hand.Thing);
                return;
            }
            Require(shown, what + " does not show in its carrier's hands");
            if (carrier == EyesHere)
            {
                float away = Vector3.Distance(at, Local.LocalCamera.transform.position);
                Require(away < 0.7f, what + " is not in the hand before the eyes: " + away + " m away");
                return;
            }
            foreach (var body in FindObjectsByType<LanPlayer>())
                if (body.IsSpawned && body.OwnerClientId == carrier)
                {
                    var from = at - body.transform.position;
                    Require(new Vector2(from.x, from.z).magnitude < 0.9f && from.y > low && from.y < 2, what + " is not at its carrier's body: " + from);
                    // The hand holds it out farther than it hangs at the belt or on the back. A distance stays right also when the body turns in this frame.
                    float away = new Vector2(from.x, from.z).magnitude;
                    Require(thing == HandRules.Empty || away > 0.64f == (Run.HandOf(carrier) == thing), what + " is " + away + " m beside its carrier, whose hand holds " + Run.HandOf(carrier));
                    return;
                }
            Require(false, what + " is carried by nobody in the round: " + carrier);
        }

        // This computer shows the papers, the symbols and the glasses as the board says, and knows a colour only when it may.
        // coloured: this computer's picture is the wearer's.
        private void RequireClueView(StoneSet set, StoneBoard board, StonePuzzleDeal deal, bool coloured = false)
        {
            var view = Run.TestStoneRooms; var local = Local;
            Require(view != null, "this computer draws the fire room");
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                var paper = board.Papers[i]; string name = "paper " + i + " (" + paper.Place + ")";
                bool shown = view.PaperShown(i); var at = view.PaperAt(i);
                if (paper.Place == PaperPlace.Hand) { RequireInHands(name, paper.Carrier, shown, at, 0.5f, HandRules.Puzzle); continue; }
                if (paper.Place == PaperPlace.Burned) { Require(!shown, name + " still shows"); continue; }
                var there = paper.Place == PaperPlace.Floor ? paper.At : set.Fire.TransformPoint(paper.Place == PaperPlace.Fire ? StoneSet.InFire(i) : StoneSet.PaperHome(i));
                Require(shown && Vector3.Distance(at, there) < 0.05f, name + " does not show at its place: " + shown + ", " + at + " against " + there);
                Require(view.PaperGlows(i) == (paper.Place == PaperPlace.Survived), name + " glows wrongly: " + view.PaperGlows(i));
            }
            for (int slot = 0; slot < StonePuzzleDeal.Symbols; slot++)
            {
                int symbol = board.WallSymbol(slot);
                Require(view.SymbolShown(slot) && view.SymbolDrawn(slot) == symbol, "place " + slot + " of the colour room shows symbol " + view.SymbolDrawn(slot) + ", not " + symbol);
                Require(view.ColourDrawn(slot) == (coloured ? deal.Colour(symbol) : SymbolColour.White), "place " + slot + " of the colour room is " + view.ColourDrawn(slot) +
                    (coloured ? ", not " + deal.Colour(symbol) : " without the glasses"));
            }
            ulong wearer = board.GlassesCarrier;
            if (wearer == StoneBoard.Nobody)
                Require(view.GlassesShown && view.CaseShown && Vector3.Distance(view.GlassesAt, board.GlassesAt) < 0.02f, "the glasses do not lie at their place: " + view.GlassesAt + " against " + board.GlassesAt);
            else if (wearer == EyesHere) Require(!view.GlassesShown, "the glasses show before their wearer's own eyes");
            else { RequireInHands("the glasses", wearer, view.GlassesShown, view.GlassesAt, 1); Require(!view.CaseShown, "the glasses' case is on their wearer's face"); }
            Require(local.TestThroughGlasses == (wearer != StoneBoard.Nobody && wearer == EyesHere), "the picture has the glasses' tint wrongly: " + local.TestThroughGlasses);
            bool told = wearer != StoneBoard.Nobody && (wearer == local.OwnerClientId || local.SpectatingAllowed);
            Require(local.TestStoneColours != 0 == told, told ? "this computer was not told the colours" : "this computer was told the colours: " + local.TestStoneColours);
            if (told)
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                    Require((SymbolColour)(local.TestStoneColours >> i * 2 & 3) == deal.Colour(i), "this computer was told a wrong colour for symbol " + i);
        }

        // A new round starts the fire room, the glasses and the colour room anew.
        private void RequireClueStart(StoneSet set, StoneBoard board, StonePuzzleDeal deal)
        {
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                Require(board.Papers[i].Place == PaperPlace.Wall, "paper " + i + " hangs at the fire at the start: " + board.Papers[i].Place);
                Require(board.WallSymbol(i) == deal.WallSymbol(i), "the white symbols have their dealt order");
            }
            Require(board.GlassesCarrier == StoneBoard.Nobody && Vector3.Distance(board.GlassesAt, set.Spot(deal.GlassesSpot)) < 0.01f, "the glasses lie at their dealt place: " + board.GlassesAt);
            Require(Local.HotLeft == 0, "no hand is hot at the start");
            RequireClueView(set, board, deal);
        }

        // A place on the floor before a wall of the puzzle: x to the right, and so many metres away from it.
        private static Vector3 Stand(Transform wall, float x, float away) { var p = wall.TransformPoint(x, 0, -away); p.y = 0.1f; return p; }

        // Host: this player stands there.
        private void Put(int player, Vector3 feet, string what) { RequireRoom(feet, what); Player(player).ResetForRunOnServer(feet); }

        private bool StepNewFloorClues()
        {
            if (!command.StartsWith("clue-", StringComparison.Ordinal) || ClueBindingStep) return false;
            if (command == "clue-left-behind" && slot == 3 && !manager.IsListening) { Ack(); return true; }     // away
            var local = Local;
            if (Run == null || local == null) return true;
            var floor = session.Rooms.NewFloorLayout;
            float t = (float)Elapsed;
            bool first = !acted;
            acted = true;
            if (first) { stoneAt = -1; stoneSeen = false; clueStage = 0; clueStageAt = 0; clueBoth = clueHot = false; }
            if (!stoneLogHeard) { stoneLogHeard = true; Application.logMessageReceived += HearStoneLog; }
            Require(stoneError == null, "this computer logged an error during the puzzle: " + stoneError);
            var set = Run.StoneSetShown;
            Require(Run.PvpRunning && set != null && floor != null && set == floor.Stones && session.Rooms.ShownLayout == floor, "the new floor shows its stone puzzle in a round");
            var deal = StonePuzzleDeal.Create(StoneSeed, StoneRules.Spots);
            var board = Run.Stones; var hold = local.TestStoneHold; var view = Run.TestStoneRooms;
            double now = Run.NetworkManager.ServerTime.Time;
            if (first) stoneDone = hold.Done;
            // The papers by their fate: four burn and four survive.
            int[] burns = new int[4], lives = new int[4];
            for (int i = 0, b = 0, l = 0; i < StonePuzzleDeal.Symbols; i++) if (deal.Survives(i)) lives[l++] = i; else burns[b++] = i;
            Vector3 flames = set.Fire.TransformPoint(StoneSet.FireX, 0.5f, 0);
            Vector3 Home(int paper) => set.Fire.TransformPoint(StoneSet.PaperHome(paper));
            Vector3 left = Stand(set.Fire, -0.9f, 1), right = Stand(set.Fire, 0.5f, 1);
            void PutBeside(int player, Vector3 thing, string what) { Require(Beside(thing, out var feet), "a free place beside " + what + " at " + thing); Player(player).ResetForRunOnServer(feet); }
            void Take(StoneThing thing, Vector3 at, int paper = 0) { LookAt(local.PhysicalEye, at, out float yaw, out float pitch); local.SendTestStoneTake(thing, yaw, pitch, paper); }
            void Next() { clueStage++; clueStageAt = t; }
            bool PressOnMap() { LookAt(local.PhysicalEye, Run.MapPickup.transform.position, out float yaw, out float pitch); return local.SendTestInteraction(Run.NetworkObject, yaw, pitch); }
            // Once, at this second of the step: the windows are a little apart, so nobody acts while another one still checks.
            bool Once(int stage, float at) { if (clueStage != stage || t < at) return false; Next(); return true; }
            float since = t - (float)clueStageAt;
            PaperPlace PlaceOf(int paper) => board.Papers[paper].Place;
            bool Holds(int player, int paper) => PlaceOf(paper) == PaperPlace.Hand && board.Papers[paper].Carrier == ids[player];
            bool Done(int paper) => PlaceOf(paper) == PaperPlace.Burned || PlaceOf(paper) == PaperPlace.Survived;
            float FlatTo(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            Vector3? face = null;
            bool done = false;
            // Every computer, all the time: nothing tells a paper's fate before its seconds in the fire are over. The host measures
            // them with its own clock. A client's clock runs behind by the delay, and Netcode corrects it only when it is 0.2 s off.
            double early = slot == 0 ? 0.05 : FireRules.BurnSeconds / 2;
            int inFire = 0;
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                var paper = board.Papers[i];
                if (paper.Place == PaperPlace.Fire) inFire++;
                if (Done(i)) Require(now > paper.Since + FireRules.BurnSeconds - early && deal.Survives(i) == (paper.Place == PaperPlace.Survived),
                    "the board tells after " + (now - paper.Since) + " s that paper " + i + " has " + paper.Place);
            }
            clueBoth |= inFire >= 2;
            // A paper that leaves a hand or comes into one grows or shrinks on its way: it never jumps to another size.
            for (int i = 0; view != null && i < StonePuzzleDeal.Symbols; i++)
            {
                float size = view.PaperShown(i) ? view.PaperSize(i) : 0;
                if (!first && clueEyes == EyesHere && size > 0 && clueSize[i] > 0 && Time.deltaTime < 0.1f)
                    Require(Mathf.Abs(size - clueSize[i]) < 0.35f, "paper " + i + " jumps from size " + clueSize[i] + " to " + size);
                clueSize[i] = size;
            }
            clueEyes = EyesHere;
            // One paper of this computer's own survivor, from the wall into the fire: stages from and from + 1.
            void Burn(int paper, int from)
            {
                if (clueStage == from) { face = Home(paper); if (since > 0.3f) { Take(StoneThing.Paper, Home(paper), paper); Next(); } }
                else if (clueStage == from + 1)
                {
                    face = flames;
                    if (Holds(slot, paper) && since > 0.35f) local.HoldTestStone(StoneAct.PutPaper);    // the press that took it is over
                    if (PlaceOf(paper) >= PaperPlace.Fire) Next();
                    Require(since < 10, "paper " + paper + " goes from the wall into the fire: " + PlaceOf(paper));
                }
            }
            switch (command)
            {
                case "clue-check-start":
                    if (t < 0.6f) break;
                    RequireClueStart(set, board, deal);
                    done = true;
                    break;
                case "clue-monster-cannot":
                    // The monster presses E on a paper and holds E at the flames: nothing happens.
                    if (first && slot == 0) Put(0, Stand(set.Fire, -0.2f, 1), "the place at the fire");
                    if (slot == 0)
                    {
                        face = t < 1.4f ? Home(2) : flames;
                        if (!stoneSeen && t > 0.9f) { stoneSeen = true; Take(StoneThing.Paper, Home(2), 2); }
                        if (t > 1.5f && t < 2.7f) local.HoldTestStone(StoneAct.PutPaper);
                        if (t > 1.9f) Require(hold.Act == StoneAct.None && hold.Done == stoneDone, "the monster's hands are at the fire");
                    }
                    if (t < 3) break;
                    for (int i = 0; i < StonePuzzleDeal.Symbols; i++) Require(PlaceOf(i) == PaperPlace.Wall, "the monster took paper " + i);
                    if (slot == 0)
                    {
                        Require(floor.TryGetEntry(Run.Lobby, ids[0], out var start), "the host's entry");
                        Player(0).ResetForRunOnServer(start);
                    }
                    done = true;
                    break;
                case "clue-take":
                {
                    // A press of E from across the map takes nothing. Two survivors press E on one paper: one gets it. G puts it on
                    // the floor and E takes it again.
                    int a = burns[0];
                    if (first && slot == 0)
                    {
                        Put(1, left, "the left place at the fire"); Put(2, right, "the right place at the fire");
                        Require(Vector3.Distance(Player(3).transform.position, Home(a)) > 6, "client 3 is far from the fire");
                    }
                    if (slot == 3 && !stoneSeen && t > 0.7f) { stoneSeen = true; Take(StoneThing.Paper, Home(a), a); }
                    if (t > 1.2f && t < 1.4f) Require(PlaceOf(a) == PaperPlace.Wall, "a survivor takes a paper from across the map");
                    if (slot == 1 || slot == 2) { face = Home(a); if (!stoneSeen && t > 1.5f) { stoneSeen = true; Take(StoneThing.Paper, Home(a), a); } }
                    if (Once(0, 2.4f))
                    {
                        Require(Holds(1, a) || Holds(2, a), "one of two survivors has the paper: " + PlaceOf(a));
                        clueFirst = Holds(1, a) ? 1 : 2;
                        Require(Run.Carried(ids[3 - clueFirst]) == StoneThing.None, "the other survivor has nothing");
                        if (slot == clueFirst) Require(view.HandShown, "the survivor's hand holds the paper");
                        RequireClueView(set, board, deal);
                    }
                    if (Once(1, 3) && slot == clueFirst) local.SendTestStonePut();
                    if (Once(2, 4))
                    {
                        var feet = Player(clueFirst).transform.position;
                        Require(PlaceOf(a) == PaperPlace.Floor && FlatTo(board.Papers[a].At, feet) < 0.3f && Mathf.Abs(board.Papers[a].At.y) < 0.05f,
                            "the paper lies at the feet of the survivor who put it down: " + board.Papers[a].At + " against " + feet);
                        RequireClueView(set, board, deal);
                    }
                    if (Once(3, 4.5f) && slot == clueFirst) Take(StoneThing.Paper, board.Papers[a].At, a);
                    if (t < 5.5f) break;
                    Require(Holds(clueFirst, a), "the survivor takes the paper from the floor: " + PlaceOf(a));
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-change":
                {
                    // With a paper in the hand, E on another paper hangs the first one back at its own place.
                    int a = burns[0], b = lives[0];
                    void Has(int hand, int wall)
                    {
                        Require(Holds(clueFirst, hand) && PlaceOf(wall) == PaperPlace.Wall, "the survivor has paper " + hand + " and paper " + wall + " hangs at its place: " + PlaceOf(hand) + ", " + PlaceOf(wall));
                        RequireClueView(set, board, deal);
                    }
                    if (slot == clueFirst) face = Home(clueStage < 2 ? b : a);
                    if (Once(0, 0.6f)) Has(a, b);
                    if (Once(1, 1) && slot == clueFirst) Take(StoneThing.Paper, Home(b), b);
                    if (Once(2, 2.7f)) Has(b, a);
                    if (Once(3, 3.2f) && slot == clueFirst) Take(StoneThing.Paper, Home(a), a);
                    if (t < 4.9f) break;
                    Has(a, b);
                    done = true;
                    break;
                }
                case "clue-burn":
                {
                    // Half a hold does nothing. 0.7 seconds put the paper in; it burns for 1.5 seconds and is gone.
                    int a = burns[0];
                    if (slot == clueFirst)
                    {
                        face = flames;
                        if (t > 0.5f && t < 0.85f || t > 2 && PlaceOf(a) == PaperPlace.Hand) local.HoldTestStone(StoneAct.PutPaper);
                        if (t > 1.7f && t < 1.9f) Require(hold.Act == StoneAct.None && hold.Done == stoneDone, "half a hold ends with the let-go");
                    }
                    if (t < 2) Require(Holds(clueFirst, a), "the paper is in the fire after half a hold");
                    if (stoneAt < 0 && PlaceOf(a) != PaperPlace.Hand)
                    {
                        stoneAt = t;
                        Require(PlaceOf(a) == PaperPlace.Fire && t > 2 + StoneRules.PaperSeconds - 0.2f, "the paper is in the fire after 0.7 seconds: " + PlaceOf(a) + " at " + t);
                    }
                    Require(t < 6 || stoneAt >= 0, "the survivor puts the paper into the fire");
                    if (stoneAt < 0) break;
                    if (t > stoneAt + 0.7f && t < stoneAt + 0.9f) RequireClueView(set, board, deal);
                    if (t < stoneAt + 3) break;
                    Require(PlaceOf(a) == PaperPlace.Burned && Run.Carried(ids[clueFirst]) == StoneThing.None, "the paper has burned: " + PlaceOf(a));
                    Require(local.HotLeft == 0 && !view.HandShown, "one paper makes no hand hot");
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-two-hands":
                {
                    // Two papers within four seconds make the first survivor's hand hot: it still takes a third paper but puts it
                    // in only after four seconds. The other survivor's hand is cool, and both their papers burn at once.
                    int b = lives[0], c = burns[1], d = burns[2], e = lives[1], second = 3 - clueFirst;
                    if (slot == clueFirst)
                    {
                        Burn(b, 0); Burn(c, 2); Burn(d, 4);
                        if (clueStage >= 4 && local.HotLeft > 3) clueHot = true;
                        if (clueStage == 5 && local.HotLeft > 0.4) Require(hold.Act == StoneAct.None && PlaceOf(d) < PaperPlace.Fire, "a hot hand goes into the fire: " + hold.Act + ", " + PlaceOf(d));
                    }
                    else Require(local.HotLeft == 0, "only the hand that went in twice is hot");
                    if (slot == second)
                    {
                        if (clueStage == 0) { face = Home(e); if (Holds(clueFirst, c)) { Take(StoneThing.Paper, Home(e), e); Next(); Next(); } }
                        else Burn(e, 1);
                    }
                    Require(t < 25, "five papers are done: " + PlaceOf(b) + ", " + PlaceOf(c) + ", " + PlaceOf(d) + ", " + PlaceOf(e));
                    if (!Done(d) || now < board.Papers[d].Since + 3) break;
                    Require(PlaceOf(b) == PaperPlace.Survived && PlaceOf(c) == PaperPlace.Burned && PlaceOf(d) == PaperPlace.Burned && PlaceOf(e) == PaperPlace.Survived,
                        "each paper meets its dealt fate: " + PlaceOf(b) + ", " + PlaceOf(c) + ", " + PlaceOf(d) + ", " + PlaceOf(e));
                    double waited = board.Papers[d].Since - board.Papers[c].Since;
                    Require(waited > HandHeat.HotSeconds + StoneRules.PaperSeconds - 0.15, "the hot hand puts a paper in after " + waited + " s");
                    Require(clueBoth, "the two survivors' papers burn at once");
                    if (slot == clueFirst) Require(clueHot && local.HotLeft == 0, "the hand was hot for four seconds and cooled down");
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-fire":
                {
                    // The fourth paper burns. A paper that has burned or survived cannot be taken, and two wait on the wall.
                    int second = 3 - clueFirst, back = lives[0], gone = burns[0];
                    if (slot == second) Burn(burns[3], 0);
                    if (slot == clueFirst)
                    {
                        face = Home(t < 1.6f ? back : gone);
                        if (clueStage == 0 && t > 0.5f)
                        {
                            Require(local.TestStoneLine == "The fire does not burn this paper.", "a surviving paper says so: " + local.TestStoneLine);
                            Take(StoneThing.Paper, Home(back), back); Next();
                        }
                        if (clueStage == 1 && t > 1.9f) { Take(StoneThing.Paper, Home(gone), gone); Next(); }
                    }
                    Require(t < 8 || Done(burns[3]), "the fourth paper burns");
                    if (!Done(burns[3]) || now < board.Papers[burns[3]].Since + 3 || t < 2.8f) break;
                    for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                        Require(PlaceOf(i) == (i == lives[2] || i == lives[3] ? PaperPlace.Wall : deal.Survives(i) ? PaperPlace.Survived : PaperPlace.Burned), "paper " + i + " is " + PlaceOf(i));
                    for (int i = 0; i < 4; i++) Require(Run.Carried(ids[i]) == StoneThing.None, "player " + i + " carries nothing");
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-glasses":
                {
                    // With a paper in the hand, E on the glasses puts the paper there and the glasses on.
                    int g = lives[2]; var spot = set.Spot(deal.GlassesSpot);
                    if (first && slot == 0) Put(2, right, "the right place at the fire");
                    if (slot == 2)
                    {
                        if (clueStage == 0) { face = Home(g); if (t > 0.6f) { Take(StoneThing.Paper, Home(g), g); Next(); } }
                        else if (stoneSeen) { face = board.GlassesAt + Vector3.up * 0.17f; if (clueStage == 1 && since > 1.6f) { Take(StoneThing.Glasses, face.Value); Next(); } }
                    }
                    if (!stoneSeen && t > 1.4f)
                    {
                        stoneSeen = true;
                        Require(Holds(2, g), "client 2 has a paper in the hand: " + PlaceOf(g));
                        if (slot == 0) PutBeside(2, board.GlassesAt, "the glasses");
                    }
                    if (t < 3.4f) break;
                    Require(board.GlassesCarrier == ids[2] && Run.Carried(ids[2]) == StoneThing.Glasses, "client 2 wears the glasses: " + board.GlassesCarrier);
                    Require(PlaceOf(g) == PaperPlace.Floor && FlatTo(board.Papers[g].At, spot) < 0.05f && Mathf.Abs(board.Papers[g].At.y) < 0.05f, "the paper lies where the glasses were: " + board.Papers[g].At + " against " + spot);
                    RequireClueView(set, board, deal, slot == 2);
                    done = true;
                    break;
                }
                case "clue-colours":
                {
                    // Before the symbols: three red, three blue and two white for the wearer, and white for everyone else.
                    if (first && slot == 0) { Put(2, Stand(set.Colours, -0.4f, 1.2f), "the place before the symbols"); Put(3, Stand(set.Colours, 0.7f, 1.2f), "the place beside client 2"); }
                    if (slot == 2 || slot == 3) face = set.Colours.TransformPoint(0, 1.5f, 0);
                    if (t < 1.2f) break;
                    RequireClueView(set, board, deal, slot == 2);
                    int red = 0, blue = 0;
                    for (int i = 0; i < StonePuzzleDeal.Symbols; i++) { if (view.ColourDrawn(i) == SymbolColour.Red) red++; if (view.ColourDrawn(i) == SymbolColour.Blue) blue++; }
                    Require(red == (slot == 2 ? 3 : 0) && blue == red, "this computer shows " + red + " red and " + blue + " blue symbols");
                    done = true;
                    break;
                }
                case "clue-seat":
                    // At the Security seat the wearer's computer knows the colours, and its screen shows eight white symbols.
                    if (t < 0.6f) break;
                    Require(Run.Station.Operator == ids[2] && local.CctvAllowed == (slot == 2), "client 2 sits at the Security seat");
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                case "clue-carry":
                {
                    // Client 1 takes the paper that lies where the glasses were.
                    int g = lives[2];
                    if (first && slot == 0) PutBeside(1, board.Papers[g].At, "the paper on the floor");
                    if (slot == 1) { face = board.Papers[g].Place == PaperPlace.Floor ? board.Papers[g].At : (Vector3?)null; if (!stoneSeen && t > 0.9f) { stoneSeen = true; Take(StoneThing.Paper, board.Papers[g].At, g); } }
                    if (t < 1.9f) break;
                    Require(Holds(1, g), "client 1 carries the paper: " + PlaceOf(g));
                    RequireClueView(set, board, deal, slot == 2);
                    done = true;
                    break;
                }
                case "clue-capture-drops":
                {
                    // Decision 133: the paper lies where its carrier was caught.
                    int g = lives[2]; Vector3 stood = floor.Entries[1].position + Vector3.back * 2.3f + Vector3.right * 0.75f;
                    if (t < 0.6f) break;
                    Require(Player(1).Life.Condition == SurvivorCondition.Imprisoned && Run.Carried(ids[1]) == StoneThing.None, "client 1 is caught and carries nothing");
                    Require(PlaceOf(g) == PaperPlace.Floor && FlatTo(board.Papers[g].At, stood) < 0.4f && Mathf.Abs(board.Papers[g].At.y) < 0.05f,
                        "the paper lies where its carrier was caught: " + PlaceOf(g) + " " + board.Papers[g].At + " against " + stood);
                    RequireClueView(set, board, deal, slot == 2);
                    done = true;
                    break;
                }
                case "clue-last":
                {
                    // Client 3 brings the last two papers. What the fire, the glasses and the strips then tell is the right square.
                    int g = lives[2], h = lives[3];
                    if (first && slot == 0) PutBeside(3, board.Papers[g].At, "the paper on the floor");
                    if (slot == 3)
                    {
                        if (clueStage == 0) { face = board.Papers[g].At; if (t > 0.9f) { Take(StoneThing.Paper, face.Value, g); Next(); } }
                        else if (clueStage == 1) { face = flames; if (stoneSeen && Holds(3, g)) local.HoldTestStone(StoneAct.PutPaper); if (PlaceOf(g) >= PaperPlace.Fire) Next(); }
                        else Burn(h, 2);
                    }
                    if (!stoneSeen && t > 1.8f)
                    {
                        stoneSeen = true;
                        Require(Holds(3, g), "client 3 carries the paper: " + PlaceOf(g));
                        if (slot == 0) Put(3, left, "the left place at the fire");
                    }
                    Require(t < 15 || Done(h), "the last paper is done: " + PlaceOf(g) + ", " + PlaceOf(h));
                    if (!Done(h) || now < board.Papers[h].Since + 3) break;
                    int alive = 0;
                    for (int i = 0; i < StonePuzzleDeal.Symbols; i++) { Require(Done(i), "paper " + i + " is done: " + PlaceOf(i)); if (PlaceOf(i) == PaperPlace.Survived) alive++; }
                    Require(alive == 4, "four papers survive: " + alive);
                    RequireClueView(set, board, deal, slot == 2);
                    if (slot == 2)
                    {
                        // Only what this computer's own player sees.
                        int red = -1, blue = -1, reds = 0, blues = 0, column = -1, row = -1;
                        for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                        {
                            int symbol = board.WallSymbol(i);
                            if (PlaceOf(symbol) != PaperPlace.Survived) continue;
                            if (view.ColourDrawn(i) == SymbolColour.Red) { reds++; red = symbol; }
                            if (view.ColourDrawn(i) == SymbolColour.Blue) { blues++; blue = symbol; }
                        }
                        for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                        {
                            if (board.ColumnSymbol(i) == (board.RedIsColumns ? red : blue)) column = i;
                            if (board.RowSymbol(i) == (board.RedIsColumns ? blue : red)) row = i;
                        }
                        Require(reds == 1 && blues == 1 && column == deal.Column && row == deal.Row, "the clues give column " + column + " and row " + row + ", not " + deal.Column + " and " + deal.Row);
                    }
                    done = true;
                    break;
                }
                case "clue-hand-over":
                    // Client 2 puts the glasses down and client 3 takes them: now client 3 sees the colours and client 2 none.
                    if (slot == 3 && t > 2.2f && board.GlassesCarrier == StoneBoard.Nobody) face = board.GlassesAt + Vector3.up * 0.17f;
                    if (Once(0, 0.4f) && slot == 2) local.SendTestStonePut();
                    if (Once(1, 1.4f))
                    {
                        Require(board.GlassesCarrier == StoneBoard.Nobody && FlatTo(board.GlassesAt, Player(2).transform.position) < 0.3f, "the glasses lie at client 2's feet: " + board.GlassesAt);
                        RequireClueView(set, board, deal);
                    }
                    // Client 2's body goes out of the way first.
                    if (Once(2, 1.9f) && slot == 0) { Require(floor.TryGetEntry(Run.Lobby, ids[2], out var entry), "client 2's entry"); Player(2).ResetForRunOnServer(entry); }
                    if (Once(3, 2.2f) && slot == 0) PutBeside(3, board.GlassesAt, "the glasses");
                    if (Once(4, 3.1f) && slot == 3) Take(StoneThing.Glasses, board.GlassesAt + Vector3.up * 0.17f);
                    if (t < 4.1f) break;
                    Require(board.GlassesCarrier == ids[3], "client 3 wears the glasses: " + board.GlassesCarrier);
                    RequireClueView(set, board, deal, slot == 3);
                    done = true;
                    break;
                case "clue-watch-out":
                    // Decision 134: an eliminated friend sees the colours while they watch the wearer, and white while they watch
                    // somebody else.
                    if (slot == 1 && clueStage < 3 && since > 0.2f && !stoneSeen)
                    {
                        stoneSeen = true;
                        Require(local.Life.Condition == SurvivorCondition.Eliminated && local.SelectSpectatorTarget(ids[clueStage == 0 ? 3 : clueStage == 1 ? 0 : 2]), "client 1 is eliminated and watches");
                    }
                    if (since < 1) break;
                    RequireClueView(set, board, deal, slot == 3 || slot == 1 && clueStage == 0);
                    Next(); stoneSeen = false;
                    if (clueStage < 3) break;
                    clueStood = Player(3).transform.position;
                    done = true;
                    break;
                case "clue-left-behind":
                    // Client 3 left with the glasses on: they lie where client 3 stood, and nobody is told the colours. Client 2
                    // takes them again.
                    if (slot == 2 && board.GlassesCarrier == StoneBoard.Nobody) face = board.GlassesAt + Vector3.up * 0.17f;
                    if (Once(0, 0.6f))
                    {
                        Require(board.GlassesCarrier == StoneBoard.Nobody && FlatTo(board.GlassesAt, clueStood) < 0.4f && Mathf.Abs(board.GlassesAt.y) < 0.05f,
                            "the glasses lie where their wearer left: " + board.GlassesAt + " against " + clueStood);
                        RequireClueView(set, board, deal);
                        if (slot == 1) Require(local.SelectSpectatorTarget(ids[2]), "client 1 watches client 2");
                    }
                    if (Once(1, 1) && slot == 0) PutBeside(2, board.GlassesAt, "the glasses");
                    if (Once(2, 1.9f) && slot == 2) Take(StoneThing.Glasses, board.GlassesAt + Vector3.up * 0.17f);
                    if (t < 2.9f) break;
                    Require(board.GlassesCarrier == ids[2], "client 2 wears the glasses again: " + board.GlassesCarrier);
                    RequireClueView(set, board, deal, slot != 0);
                    done = true;
                    break;
                case "clue-watch":
                    // Client 3 is back as a spectator: the burned papers are gone, the others glow, and the wearer's colours show.
                    // When the glasses lie on the floor again, every symbol is white.
                    if (Once(0, 0.2f) && slot == 3) Require(local.RejoinedSpectator && local.SelectSpectatorTarget(ids[2]), "client 3 is back and watches client 2");
                    if (Once(1, 1.2f)) RequireClueView(set, board, deal, slot != 0);
                    if (Once(2, 1.8f) && slot == 2) local.SendTestStonePut();
                    if (t < 2.8f) break;
                    Require(board.GlassesCarrier == StoneBoard.Nobody, "client 2 put the glasses down");
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                case "clue-map-and-paper":
                {
                    // Another round. Client 1 takes the paper map from its shelf and then a paper from the fire.
                    int p = burns[0]; bool mapped = Run.HasFloorMap(ids[1]); var shelf = floor.MapHome.position + floor.MapHome.forward * 1.1f; shelf.y = 0.1f;
                    if (first && slot == 0) Put(1, shelf, "the place before the paper map");
                    if (slot == 1 && !mapped) { face = Run.MapPickup.transform.position; if (!stoneSeen && t > 0.6f) stoneSeen = PressOnMap(); }
                    Require(t < 3 || mapped, "client 1 takes the paper map");
                    if (mapped && clueStage == 0) { Next(); if (slot == 0) Put(1, left, "the left place at the fire"); }
                    else if (slot == 1 && clueStage > 0) { face = Home(p); if (clueStage == 1 && since > 0.6f) { Take(StoneThing.Paper, Home(p), p); Next(); } }
                    if (Holds(1, p) && stoneAt < 0) stoneAt = t;
                    Require(t < 6 || stoneAt >= 0, "client 1 takes a paper beside the map: " + PlaceOf(p));
                    if (stoneAt < 0 || t < stoneAt + 0.6f) break;
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-both-lie":
                {
                    // Client 1 was caught with the map and a paper. Both lie there side by side: a friend takes the one and then the other.
                    int p = burns[0]; Vector3 stood = floor.Entries[1].position + Vector3.back * 2.3f + Vector3.right * 0.75f, map = Run.MapPickup.transform.position;
                    if (slot == 2) face = PlaceOf(p) == PaperPlace.Floor ? board.Papers[p].At : map;
                    if (Once(0, 0.6f))
                    {
                        Require(Player(1).Life.Condition == SurvivorCondition.Imprisoned && Run.Carried(ids[1]) == StoneThing.None && !Run.HasFloorMap(ids[1]), "client 1 is caught and carries nothing");
                        Require(PlaceOf(p) == PaperPlace.Floor && FlatTo(board.Papers[p].At, stood) < 0.4f, "the paper lies where its carrier was caught: " + board.Papers[p].At + " against " + stood);
                        Require(Run.MapPickup.gameObject.activeSelf && FlatTo(map, stood) < 1 && Mathf.Abs(map.y - stood.y) < 0.2f, "the map lies where its carrier was caught: " + map + " against " + stood);
                        if (slot == 0)
                        {
                            Require(floor.TryGetEntry(Run.Lobby, ids[0], out var start), "the host's entry");
                            Player(0).ResetForRunOnServer(start);
                            PutBeside(2, board.Papers[p].At, "the paper");
                        }
                    }
                    if (Once(1, 1.6f) && slot == 2)
                    {
                        Require(local.TestStoneLine == "Press E to take this paper", "the map covers the paper that fell with it: " + (local.TestStoneLine ?? "no line"));
                        Take(StoneThing.Paper, board.Papers[p].At, p);
                    }
                    if (Once(2, 2.5f))
                    {
                        Require(Holds(2, p), "client 2 takes the paper that fell with the map: " + PlaceOf(p));
                        if (slot == 2) Require(PressOnMap(), "client 2 presses E on the map");
                    }
                    if (t < 3.5f) break;
                    Require(Run.HasFloorMap(ids[2]) && Holds(2, p), "client 2 has the map and the paper: " + PlaceOf(p));
                    RequireClueView(set, board, deal);
                    done = true;
                    break;
                }
                case "clue-end-wearing":
                {
                    // This round ends with a burned paper and with the glasses on client 3's face; the next one must start without both.
                    int p = burns[0];
                    if (first && slot == 0) { Put(2, right, "the right place at the fire"); PutBeside(3, board.GlassesAt, "the glasses"); }
                    if (slot == 3) { face = board.GlassesAt + Vector3.up * 0.17f; if (!stoneSeen && t > 0.9f) { stoneSeen = true; Take(StoneThing.Glasses, face.Value); } }
                    if (slot == 2) { face = flames; if (t > 0.6f && Holds(2, p)) local.HoldTestStone(StoneAct.PutPaper); }
                    Require(t < 6 || Done(p), "client 2 burns the paper: " + PlaceOf(p));
                    if (!Done(p) || now < board.Papers[p].Since + 3) break;
                    Require(PlaceOf(p) == PaperPlace.Burned && board.GlassesCarrier == ids[3], "the paper has burned and client 3 wears the glasses: " + PlaceOf(p) + ", " + board.GlassesCarrier);
                    RequireClueView(set, board, deal, slot == 3);
                    done = true;
                    break;
                }
                case "clue-burn-again":
                {
                    // The next round: the paper that burned hangs at the fire again and burns again.
                    int p = burns[0];
                    if (first && slot == 0) Put(2, right, "the right place at the fire");
                    if (slot == 2) Burn(p, 0);
                    Require(t < 8 || Done(p), "a paper that burned in the last round burns again: " + PlaceOf(p));
                    if (!Done(p) || now < board.Papers[p].Since + 3) break;
                    Require(PlaceOf(p) == PaperPlace.Burned, "the paper meets its dealt fate again: " + PlaceOf(p));
                    RequireClueView(set, board, deal);
                    if (slot == 0) { Require(floor.TryGetEntry(Run.Lobby, ids[2], out var entry), "client 2's entry"); Player(2).ResetForRunOnServer(entry); }
                    done = true;
                    break;
                }
                default:
                    Require(false, "unknown clue step " + command);
                    break;
            }
            if (local.Life.IsFree && !local.RejoinedSpectator)
            {
                float yaw = 90, pitch = 0;
                if (face.HasValue) LookAt(local.PhysicalEye, face.Value, out yaw, out pitch);
                local.SubmitTestInput(Vector2.zero, yaw, pitch);
            }
            if (done) Ack();
            return true;
        }
#endif
    }
}
