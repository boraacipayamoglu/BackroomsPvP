using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The open ends of the pipes on the saved new Floor 1 (Docs/NewFloorPipesBuildPlan.md, task 3).
    public static partial class NewFloorOneAssets
    {
        // A body has room before every end and sees it, nobody can hear both ends of a pipe, a survivor speaks into an end from
        // next to it and from nowhere else, and E knocks only with a look at the metal.
        private static void CheckPipes(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            const float eyeHeight = 1.65f;
            var set = floor.Stones;
            if (set == null || !set.IsValid) return;     // CheckStones has said it
            HandheldMapAssets.OnLayout(floor, () =>
            {
                bool Room(Vector3 feet) => map.IsFree(FloorOneMap.CellAt(feet)) &&
                    !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, BodyRadius, ~0, QueryTriggerInteraction.Ignore);
                Vector3 Eye(Vector3 feet) => feet + Vector3.up * eyeHeight;
                Ray View(Vector3 feet, Vector3 at) => new Ray(Eye(feet), (at - Eye(feet)).normalized);
                float Apart(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
                PipeMouth Knock(StoneBoard board, Ray view, Vector3 feet) => set.PipeAim(board, view, feet, true).Knock;
                StoneBoard Board(int pipe) => new StoneBoard
                {
                    Active = true, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody,
                    Doer = StoneBoard.Nobody, SheetAt = Vector3.down * 100, GlassesAt = Vector3.down * 100, Pipe = (byte)pipe,
                };

                foreach (var (end, comesOut, other) in new[] { (PipeMouth.None, PipeMouth.None, PipeMouth.None), (PipeMouth.Fire, PipeMouth.In, PipeMouth.In),
                    (PipeMouth.In, PipeMouth.None, PipeMouth.Fire), (PipeMouth.Out, PipeMouth.Stone, PipeMouth.Stone), (PipeMouth.Stone, PipeMouth.None, PipeMouth.Out) })
                    check(StoneSet.ComesOut(end) == comesOut && StoneSet.OtherEnd(end) == other, "the end " + end + " leads to " + StoneSet.ComesOut(end) + " and rings at " + StoneSet.OtherEnd(end));

                // Every end: where it opens, room for a body 0.7 m before it, and a free look at it.
                var ends = new List<(PipeMouth end, Transform wall, Transform pipe, int place, string room)>
                {
                    (PipeMouth.Fire, set.Fire, set.Fire.Find("Pipe"), 0, "Station 3"), (PipeMouth.In, set.Colours, set.Colours.Find("Pipe in"), 0, "Station 1"),
                    (PipeMouth.Out, set.Colours, set.Colours.Find("Pipe out"), 0, "Station 1"),
                };
                for (int i = 0; i < set.Places.Length; i++) ends.Add((PipeMouth.Stone, set.Places[i], set.Places[i].Find("Pipe"), i + 1, set.PlaceNames[i]));
                foreach (var (end, wall, pipe, place, room) in ends)
                {
                    string name = place == 0 ? "the pipe's end " + end : "the stone wall's pipe in " + room;
                    Vector3 opening = pipe.Find("Opening").position, stand = opening + pipe.forward * -0.7f; stand.y = 0.1f;
                    var board = Board(place);
                    check(set.MouthAt(board, end, out var at) && Vector3.Distance(at, opening) < 0.005f, name + " does not open at " + opening + " but at " + at);
                    var there = map.RoomAt(FloorOneMap.CellAt(opening));
                    check(there != null && there.n == room, name + " is not in " + room);
                    check(Room(stand) && StoneSet.Clear(Eye(stand), opening), "nobody can stand 0.7 m before " + name + " and see it");
                    check(Knock(board, View(stand, opening), stand) == end && set.Knocks(board, end, View(stand, opening), stand, StoneSet.Slack) >= 0,
                        "a look at " + name + " from 0.7 m is no knock");
                    check(set.TalksInto(stand, PipeMouth.None) == (StoneSet.ComesOut(end) != PipeMouth.None ? end : PipeMouth.None), "0.7 m before " + name + " a survivor speaks into " + set.TalksInto(stand, PipeMouth.None));
                    check(set.ListensAt(board, stand) == (StoneSet.ComesOut(end) == PipeMouth.None ? end : PipeMouth.None) && set.ListensAt(board, stand - pipe.forward) == PipeMouth.None,
                        "0.7 m before " + name + " a survivor is at the listening end " + set.ListensAt(board, stand) + ", and 1 m farther away at " + set.ListensAt(board, stand - pipe.forward));
                    if (place > 0) check(set.ListensAt(Board(0), stand) == PipeMouth.None, name + " listens while it is still in the wall");
                    if (place > 0)
                        foreach (int out_ in new[] { 0, place % set.Places.Length + 1 })     // still in the wall, or another wall's pipe
                            check(Knock(Board(out_), View(stand, opening), stand) == PipeMouth.None && set.Knocks(Board(out_), PipeMouth.Stone, View(stand, opening), stand, StoneSet.Slack) < 0 &&
                                (set.MouthAt(Board(out_), PipeMouth.Stone, out var elsewhere) ? Apart(elsewhere, opening) > 2 : out_ == 0), name + " answers while it is still in the wall");
                    // What E offers there: to a survivor among everything else of the puzzle, and to the monster nothing but the knock.
                    var seen = View(stand, opening);
                    string line = "Press E to knock on the pipe" + (StoneSet.ComesOut(end) == PipeMouth.None ? "\nVoices come out here." : "");
                    string Say(StoneAim a) => "\"" + (a.Line ?? "nothing") + "\", knock " + a.Knock + ", act " + a.Act + ", thing " + a.Thing;
                    foreach (var carrying in new[] { StoneThing.None, StoneThing.Sheet, StoneThing.Paper, StoneThing.ExitKey })
                    {
                        var aim = set.Aim(board, carrying, StoneAct.None, seen, stand, null, 0);
                        check(aim.Knock == end && aim.Act == StoneAct.None && aim.Thing == StoneThing.None && aim.Wish == 0 && aim.Line == line, "with " + carrying + " in the hands E at " + name + " offers " + Say(aim));
                    }
                    foreach (StoneAct act in Enum.GetValues(typeof(StoneAct)))
                        if (act != StoneAct.None) check(set.Aim(board, StoneThing.None, act, seen, stand, null, 0).Knock == PipeMouth.None, "hands that are at " + act + " knock on " + name);
                    var beast = set.PipeAim(board, seen, stand, false);
                    check(beast.Knock == end && beast.Line == line && beast.Act == StoneAct.None && beast.Thing == StoneThing.None, "the monster's E at " + name + " offers " + Say(beast));
                    check(set.PipeAim(board, View(stand, opening + Vector3.up), stand, false).Line == null, "the monster's E above " + name + " offers something");
                    // The rolled sheet lies on the floor before the pipe: the look says which of the two E is for.
                    var both = board; both.SheetAt = opening + pipe.forward * -0.35f; both.SheetAt.y = 0;
                    StoneAim up = set.Aim(both, StoneThing.None, StoneAct.None, seen, stand, null, 0), down = set.Aim(both, StoneThing.None, StoneAct.None, View(stand, both.SheetAt + Vector3.up * 0.1f), stand, null, 0);
                    check(up.Knock == end && up.Thing == StoneThing.None && down.Thing == StoneThing.Sheet && down.Knock == PipeMouth.None, "with the sheet on the floor before " + name + " E offers " + Say(up) + ", and at the sheet " + Say(down));
                    var off = board; off.Active = false;
                    check(!set.MouthAt(off, end, out _) && Knock(off, View(stand, opening), stand) == PipeMouth.None, name + " answers without a puzzle");
                }
                // Out of each other's hearing: nobody hears a voice both from the speaker and out of the pipe, or one knock twice.
                float nearest = Apart(ends[0].pipe.position, ends[1].pipe.position);
                foreach (var stone in ends.Where(e => e.place > 0)) nearest = Mathf.Min(nearest, Apart(ends[2].pipe.position, stone.pipe.position));
                check(nearest > 2 * StoneRules.PipeHears + StoneRules.PipeTalkStay, "two ends of one pipe are only " + nearest + " m apart");

                // The pipe to the stone wall while that one is still in its wall. Beside the pipe the talk line says it (VoicePanelText);
                // from farther away the knock's line does, for a survivor only.
                Vector3 mouthOut = ends[2].pipe.Find("Opening").position;
                foreach (var (away, open, survivor, second) in new[] { (0.7f, false, true, ""), (1.3f, false, true, "\nIts other end is still in the wall."), (1.3f, false, false, ""), (1.3f, true, true, "") })
                {
                    var feet = mouthOut + ends[2].pipe.forward * -away; feet.y = 0.1f;
                    var aim = survivor ? set.Aim(Board(open ? 1 : 0), StoneThing.None, StoneAct.None, View(feet, mouthOut), feet, null, 0) : set.PipeAim(Board(open ? 1 : 0), View(feet, mouthOut), feet, false);
                    check(Room(feet) && aim.Knock == PipeMouth.Out && aim.Line == "Press E to knock on the pipe" + second, (survivor ? "a survivor " : "the monster ") + away + " m before the pipe to the stone wall reads \"" + (aim.Line ?? "nothing") + "\"");
                }

                // Next to an end, measured from its opening: 1 m to begin, 1.25 m to go on, and only on the open side of its wall.
                int inside = 0; string wrong = null;
                foreach (var (end, wall, pipe) in new[] { (PipeMouth.Fire, set.Fire, ends[0].pipe), (PipeMouth.Out, set.Colours, ends[2].pipe) })
                    for (int ix = -26; ix <= 26; ix++)
                        for (int iz = -22; iz <= 16; iz++)
                            foreach (var now in new[] { PipeMouth.None, end })
                            {
                                Vector3 feet = wall.TransformPoint(ix * 0.1f, 0.1f, iz * 0.1f + 0.003f);
                                float distance = Apart(feet, pipe.Find("Opening").position), limit = now == end ? 1.25f : 1;
                                if (Mathf.Abs(distance - limit) < 0.005f) continue;
                                var expected = distance < limit && iz < 0 ? end : PipeMouth.None;
                                if (expected == end) inside++;
                                if (set.TalksInto(feet, now) != expected && wrong == null) wrong = set.TalksInto(feet, now) + " instead of " + expected + " at " + ix * 0.1f + ", " + iz * 0.1f + " m of " + wall.name + ", coming from " + now;
                            }
                check(wrong == null && inside > 300, "talking begins or ends at a wrong place (" + inside + " places inside): " + wrong);
                foreach (var now in new[] { PipeMouth.None, PipeMouth.Fire, PipeMouth.Out })
                    check(set.TalksInto(set.Fire.TransformPoint(StoneSet.FireX, 0.1f, -1), now) == PipeMouth.None && set.TalksInto(set.Colours.TransformPoint(0, 0.1f, -1.2f), now) == PipeMouth.None &&
                        set.TalksInto(set.Colours.TransformPoint(-0.89f, 0.1f, -1), now) == PipeMouth.None, "a survivor before the flames, the symbols or the listening end speaks into a pipe");

                // A knock only with a look at the metal from within reach, and then the host agrees, also when it sees the body and
                // the eye 0.1 m beside that.
                int offered = 0, refused = 0, wide = 0; string first = null;
                foreach (var (end, wall, pipe, place, room) in ends)
                {
                    var board = Board(place);
                    foreach (float x in new[] { -2.4f, -1.4f, -0.7f, 0, 0.7f, 1.2f, 1.7f, 2.4f })
                        foreach (float z in new[] { -0.6f, -0.9f, -1.3f, -1.7f })
                        {
                            Vector3 feet = wall.TransformPoint(x, 0.1f, z);
                            if (!Room(feet)) continue;
                            for (int lx = -16; lx <= 16; lx++)
                                for (int ly = 2; ly <= 24; ly++)
                                {
                                    var view = View(feet, wall.TransformPoint(lx * 0.1f, ly * 0.1f, lx % 3 * -0.1f));
                                    var aim = Knock(board, view, feet);
                                    if (aim == PipeMouth.None) continue;
                                    offered++;
                                    var metal = ends.First(e => e.end == aim && (e.place == 0 || e.place == place)).pipe;
                                    float beside = Enumerable.Range(0, 31).Min(i => { var on = metal.TransformPoint(0, 0, -0.01f * i); return Vector3.Cross(view.direction, on - view.origin).magnitude; });
                                    if (beside > 0.15f || Apart(feet, metal.Find("Opening").position) > StoneRules.Reach + 0.001f) wide++;
                                    foreach (var aside in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                                        if (set.Knocks(board, aim, new Ray(view.origin + aside * 0.1f, view.direction), feet + aside * 0.1f, StoneSet.Slack) < 0)
                                        { refused++; first ??= aim + " from " + x + ", " + z + " m at " + wall.name + " in " + room; }
                                }
                        }
                }
                check(offered > 400 && refused == 0 && wide == 0, "of " + offered + " knocks that a computer offers the host refuses " + refused + " (the first: " + first + "), and " + wide + " are offered beside the metal or from too far away");
                // From where a survivor works, a look at the work is no knock.
                var papers = Enumerable.Range(0, StonePuzzleDeal.Symbols).Select(i => (set.Fire.TransformPoint(StoneSet.PaperHome(i).x, 0.1f, -1), set.Fire.TransformPoint(StoneSet.PaperHome(i))));
                var work = papers.Append((set.Fire.TransformPoint(StoneSet.FireX, 0.1f, -1), set.Fire.TransformPoint(StoneSet.FireX, 0.5f, 0))).Select(w => (w.Item1, w.Item2, 0)).ToList();
                for (int i = 0; i < set.Places.Length; i++)
                    for (int column = 0; column < StonePuzzleDeal.Symbols; column++)
                        for (int row = 0; row < StonePuzzleDeal.Symbols; row++)
                        {
                            var square = StoneSet.SquareMiddle(column, row); var hanging = set.SheetPose(set.Places[i], true); var lying = set.SheetPose(set.Places[i], false);
                            work.Add((set.Places[i].TransformPoint(square.x, 0.1f, -1.2f), hanging.position + hanging.rotation * square, i + 1));
                            work.Add((set.Places[i].TransformPoint(0, 0.1f, -2.6f), lying.position + lying.rotation * square, i + 1));
                        }
                var knocked = work.Where(w => Knock(Board(w.Item3), View(w.Item1, w.Item2), w.Item1) != PipeMouth.None).ToList();
                check(knocked.Count == 0, knocked.Count + " looks at a paper, the flames or a square are knocks" + (knocked.Count > 0 ? ", the first at " + knocked[0].Item2 : ""));

                // Without one of the three ends that always show, the floor is not valid.
                var copy = Object.Instantiate(set);
                try
                {
                    copy.gameObject.hideFlags = HideFlags.HideAndDontSave;
                    check(copy.IsValid, "a copy of the stone set is not valid");
                    foreach (var piece in new[] { copy.Fire.Find("Pipe"), copy.Colours.Find("Pipe in"), copy.Colours.Find("Pipe out"), copy.Fist != null ? copy.Fist.Find("Skin") : null, copy.Fist != null ? copy.Fist.Find("Sleeve") : null })
                    {
                        if (piece == null) { check(false, "the floor has no fist"); continue; }
                        string was = piece.name; piece.name = "Taken away";
                        check(!copy.IsValid, "a floor without " + was + " in " + piece.parent.name + " is valid");
                        piece.name = was;
                    }
                }
                finally { Object.DestroyImmediate(copy.gameObject); }
                if (set.Fist != null) CheckKnocks(set, ends.Select(e => (e.end, e.pipe, Board(e.place), e.place)).ToList(), check);
            });
        }

        // The game's own StonePipesView, step by step and without a sound: the fist goes to the rim and back within one knock, the
        // metal trembles from a knock and from a voice and comes to rest, and afterwards everything stands as it was saved.
        private static void CheckKnocks(StoneSet set, List<(PipeMouth end, Transform pipe, StoneBoard board, int place)> ends, Action<bool, string> check)
        {
            const float step = 0.017f;       // not a part of any of the view's seconds
            var parts = ends.ToDictionary(e => e.pipe, e => new[] { "Tube", "Rim", "Opening" }.Select(e.pipe.Find).ToArray());
            var saved = parts.ToDictionary(p => p.Key, p => p.Value.Select(t => t.localPosition).ToArray());
            float Off(Transform pipe) => Enumerable.Range(0, 3).Max(i => Vector3.Distance(parts[pipe][i].localPosition, saved[pipe][i]));
            var others = ends.Select(e => e.pipe).ToList();
            bool silent = ChaseSounds.Silent; ChaseSounds.Silent = true;
            var hands = new StonePipesView(set);
            try
            {
                foreach (var (end, pipe, board, place) in ends)
                    foreach (bool monster in new[] { false, true })
                    {
                        string name = (monster ? "the monster's knock on " : "a survivor's knock on ") + end + (place > 0 ? " " + place : "");
                        Vector3 rim = pipe.TransformPoint(0, 0, -0.265f), eye = pipe.TransformPoint(-0.35f, 0, -0.9f); eye.y = 1.65f;
                        var view = new Pose(eye, Quaternion.LookRotation(rim - eye));
                        void Show(bool own = true) => hands.Show(board, step, view, own, monster);
                        Show();
                        check(!set.Fist.gameObject.activeSelf && Off(pipe) == 0, name + ": a fist shows or the metal moves before it");
                        hands.Knock(end); hands.Ring(end);
                        float nearest = 99, most = 0, last = 0, first = -1, start = 0; int elsewhere = 0;
                        for (int i = 1; i <= 100; i++)
                        {
                            Show();
                            if (set.Fist.gameObject.activeSelf)
                            {
                                float away = Vector3.Distance(set.Fist.position, rim);
                                if (first < 0) { first = i * step; start = away; }
                                nearest = Mathf.Min(nearest, away); last = i * step;
                            }
                            if (Off(pipe) > 0.0005f && most == 0) check(nearest < 0.2f, name + ": the metal trembles before the fist is there");
                            most = Mathf.Max(most, Off(pipe));
                            elsewhere += others.Count(o => o != pipe && Off(o) > 0);
                        }
                        check(first == step && start > 0.3f && last > 0.28f && last < 0.37f, name + ": the fist shows from " + first + " s to " + last + " s and begins " + start + " m away");
                        check(nearest > 0.08f && nearest < 0.12f, name + ": the knuckles come to " + nearest + " m of the rim's middle; its edge is 0.095 m from it");
                        check(most > 0.003f && most < 0.009f && Off(pipe) == 0 && elsewhere == 0, name + ": the metal moves " + most + " m and rests " + Off(pipe) + " m off its place; other ends moved " + elsewhere + " times");
                        // A voice: a smaller trembling, as long as it lasts.
                        most = 0;
                        for (int i = 1; i <= 40; i++) { if (i <= 20 && i % 2 == 0) hands.Speak(end); Show(); if (i <= 20) most = Mathf.Max(most, Off(pipe)); }
                        check(most > 0.0008f && most < 0.003f && Off(pipe) == 0, name + ": a voice moves the metal " + most + " m, and " + Off(pipe) + " m after it");
                        // Not with the paper map before the eyes, and not from across the map.
                        hands.Knock(end); hands.Ring(end); Show(false);
                        check(!set.Fist.gameObject.activeSelf && Off(pipe) > 0, name + ": the fist shows over the raised map, or the metal stands still");
                        for (int i = 0; i < 100; i++) Show();
                        hands.Knock(end); hands.Show(board, step, new Pose(eye + Vector3.up * 40, view.rotation), true, monster);
                        check(!set.Fist.gameObject.activeSelf, name + ": the fist flies across the map");
                        for (int i = 0; i < 100; i++) Show();
                    }
                // A round ends in the middle of a knock: everything stands as it was saved.
                foreach (bool away in new[] { false, true })
                {
                    var (end, pipe, board, _) = ends[ends.Count - 1];
                    Vector3 eye = pipe.TransformPoint(0, 0.2f, -0.9f); var view = new Pose(eye, Quaternion.LookRotation(pipe.position - eye));
                    hands.Show(board, step, view, true, false); hands.Knock(end); hands.Ring(end);
                    for (int i = 0; i < 9; i++) hands.Show(board, step, view, true, false);
                    bool shows = set.Fist.gameObject.activeSelf && Off(pipe) > 0;
                    if (away) hands.Dispose(); else hands.Show(default, step, view, true, false);
                    check(shows && !set.Fist.gameObject.activeSelf && others.All(o => Off(o) == 0), "a round that ends in the middle of a knock leaves a fist or moved metal (" + away + ")");
                }
            }
            finally { hands.Dispose(); ChaseSounds.Silent = silent; }
        }
    }
}
