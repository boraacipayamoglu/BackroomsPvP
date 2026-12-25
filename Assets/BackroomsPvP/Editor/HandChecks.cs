using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The bar with what a survivor carries, the mouse wheel and the right hand (decision 138): the rules without a round.
    public static class HandChecks
    {
        private static int checks;
        private static void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Hand: " + name); checks++; }

        [MenuItem("BackroomsPvP/Checks/Run Hand Checks")]
        public static void Run()
        {
            checks = 0;
            Bar(); Lines(); Wheel(); Pick(); Motion(); Press();
            Debug.Log("[BPVP-HAND] PASS checks=" + checks);
        }

        // ---- The bar on the screen ----

        private static readonly (int W, int H)[] Windows = { (960, 600), (700, 900), (1000, 780), (1400, 700), (1280, 720), (1920, 1080), (2560, 1440), (3024, 1964), (1900, 560) };

        private static void Bar()
        {
            foreach (var (w, h) in Windows)
                foreach (int loops in new[] { 1, 2 })
                {
                    string name = "the bar with " + loops + " loops in a window of " + w + "x" + h;
                    var bar = ItemBar.Lay(w, h, loops); var window = new Rect(0, 0, w, h); var hand = ItemBar.HandArea(w, h);
                    Check(bar.Items.Length == loops + 1, name + " has " + bar.Items.Length + " places");
                    var parts = new List<(string Name, Rect At)> { ("the keys", bar.Keys), ("the map", bar.Map), ("the line", bar.Line) };
                    for (int i = 0; i < bar.Items.Length; i++) parts.Add(("place " + i, bar.Items[i]));
                    // What stands there already: the life box and what is under it, and the rows of E in the middle.
                    var boxes = new List<(string, Rect)>
                    {
                        ("the life box", new Rect(10, h - 170, LanPlayer.LifeBoxWidth, 78)), ("the row of keys", LanPlayer.KeyRow(h)), ("the frame rate", LanSession.TimingBox(h, true)), ("all of the frame rate", LanSession.TimingBox(h, false)),
                        ("the row of E", new Rect(w * 0.5f - 190, h * 0.5f + 28, 380, 50)), ("the row for news", new Rect(w * 0.5f - 190, h * 0.5f + 82, 380, 70)),
                    };
                    foreach (var (part, at) in parts)
                    {
                        Check(at.width > 0 && at.height > 0 && at.xMin >= 355 && at.xMax <= w - 5 && at.yMin >= 0 && at.yMax <= h - 8, name + ": " + part + " stands at " + at);
                        Check(bar.All.Contains(at.min) && at.xMax <= bar.All.xMax && at.yMax <= bar.All.yMax, name + ": " + part + " is not a part of " + bar.All);
                        foreach (var (box, there) in boxes) Check(!at.Overlaps(there), name + ": " + part + " at " + at + " covers " + box);
                        foreach (var (other, there) in parts) Check(other == part || !at.Overlaps(there), name + ": " + part + " and " + other + " cover each other");
                    }
                    float size = bar.Items[0].width;
                    Check(bar.Items.All(at => at.width == size && at.height == size && at.y == bar.Items[0].y) && size >= 48 && (size == 48 || size <= h / 15f + 1), name + " has places of " + size);
                    float loose = bar.Items[loops].x - bar.Items[loops - 1].xMax, between = loops > 1 ? bar.Items[1].x - bar.Items[0].xMax : 6;
                    Check(between > 2 && loose > between * 2, name + ": the puzzle's place stands apart: " + between + ", " + loose);
                    // It is in the middle, except where the boxes at the bottom left push it aside.
                    float middle = (bar.Items[0].x + bar.Items[loops].xMax) / 2;
                    Check(Mathf.Abs(middle - w / 2f) < 1 || Mathf.Abs(bar.Items[0].x - 355) < 1 && middle > w / 2f, name + " has its middle at " + middle);

                    // The place of a thing in the hand, from the camera's field of view, is never behind the voice panel while the mouse is captured.
                    var seen = new Vector2(w / 2f + 0.27f / 0.62f / Mathf.Tan(37.5f * Mathf.Deg2Rad) * h / 2, h / 2f + 0.2f / 0.62f / Mathf.Tan(37.5f * Mathf.Deg2Rad) * h / 2);
                    Check(hand.Contains(seen) && hand.width >= h * 0.2f && hand.height >= h * 0.25f, name + ": a thing in the hand shows at " + seen + ", not in " + hand);
                    Rect old = LanVoice.PanelFor(w, h, false, true, loops), captured = LanVoice.PanelFor(w, h, true, true, loops), open = LanVoice.PanelFor(w, h, true, false, loops);
                    Check(old == LanVoice.PanelFor(w, h, false, false, loops) && old == new Rect(Mathf.Max(365, w - 445), 10, 435, Mathf.Min(650, h - 20)), name + ": without a bar the voice panel stays as it was: " + old);
                    Check(!captured.Overlaps(hand) && !captured.Overlaps(bar.All) && captured.height >= 80, name + ": the voice panel at " + captured + " covers the hand or the bar");
                    Check(!open.Overlaps(bar.All) && open.height >= 300 && open.width == old.width && open.x == old.x, name + ": the open voice panel at " + open + " covers the bar at " + bar.All);
                    if (w >= 1920) Check(captured == old && open == old, name + ": the voice panel changes in a large window");
                }
        }

        // Every line has room in its box: a box does not wrap, and the strip above the bar has one row in a window that is wide enough.
        private static void Lines()
        {
            foreach (var (_, h) in Windows)
            {
                Rect keys = LanPlayer.KeyRow(h), timing = LanSession.TimingBox(h, true), life = new Rect(10, h - 170, LanPlayer.LifeBoxWidth, 78);
                Check(!keys.Overlaps(timing) && !keys.Overlaps(life) && !timing.Overlaps(life) && timing.yMax <= h, "in a window of " + h + " the keys at " + keys + " and the frame rate at " + timing + " cover each other");
                // At the Security seat the panel on the left goes farther down.
                var rows = RoomTestRun.SeatPanel(h); rows.height = Mathf.Min(rows.height, RoomTestRun.SeatRows);
                Check(!LanSession.TimingShows(h, true) || !timing.Overlaps(rows), "in a window of " + h + " the frame rate at " + timing + " covers the rows at the Security seat, " + rows);
                Check(LanSession.TimingShows(h, false), "in a window of " + h + " a round shows no frame rate");
            }
            var skin = UnityEditor.EditorGUIUtility.GetBuiltinSkin(UnityEditor.EditorSkin.Game);
            void Fits(string text, GUIStyle style, float wide, float high, string where)
            {
                var size = style.CalcSize(new GUIContent(text));
                Check(size.x > 60 && size.x <= wide && size.y <= high, where + " is " + size + " large and has " + wide + " x " + high + ": " + text);
            }
            foreach (string keys in new[] { LanPlayer.SurvivorKeys(true, true), LanPlayer.SurvivorKeys(true, false), LanPlayer.SurvivorKeys(false, false) }) Fits(keys, skin.box, LanPlayer.KeyRow(600).width, LanPlayer.KeyRow(600).height, "the row of keys");
            Fits(LanSession.SmallTiming("1000 FPS | 100.0 ms avg | 1000.0 ms worst", true, true), skin.box, LanSession.TimingBox(600, true).width, LanSession.TimingBox(600, true).height, "the frame rate");
            var bold = new GUIStyle(skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
            for (var kind = FindKind.Drink; kind <= FindKind.StunGun; kind++) Fits(LanPlayer.BarLine(kind, StoneThing.None, true), bold, ItemBar.Lay(1280, 720, 2).Line.width, ItemBar.Lay(1280, 720, 2).Line.height, "the line above the bar");
            for (var thing = StoneThing.Sheet; thing <= StoneThing.Paper; thing++) Fits(LanPlayer.BarLine(FindKind.None, thing, true), bold, ItemBar.Lay(1280, 720, 2).Line.width, ItemBar.Lay(1280, 720, 2).Line.height, "the line above the bar");
            // What E says of a find with a full belt, for every kind, also for wedges with punches in them.
            var board = new FindBoard { Active = true };
            for (int find = 0; find < FindRules.Total; find++) board[find] = new Find { State = FindState.Floor, Hits = (byte)(FindRules.KindOf(find) == FindKind.Wedge ? find % 3 : 0) };
            for (int found = 0; found < FindRules.Total; found++)
                for (int put = -1; put < FindRules.Total; put++)
                    for (int other = -1; other < FindRules.Total; other++)
                        if (found != put && found != other && (put < 0) == (other < 0) && (put < 0 || put != other)) Fits(LanPlayer.TakeLine(board, found, put, other), skin.box, 380, 50, "the line at a find");
        }

        // ---- The wheel ----

        // Moves the wheel through these frames and counts the steps.
        private static int Turned(double frame, params float[] moves) => Turned(frame, moves, false);
        private static int Turned(double frame, float[] moves, bool sideways)
        {
            var wheel = default(WheelTurn); int steps = 0;
            for (int i = 0; i < moves.Length; i++) steps += wheel.Step(100 + i * frame, sideways ? moves[i] : 0, sideways ? 0 : moves[i]);
            return steps;
        }
        private static float[] Still(int frames) => new float[frames];

        private static void Wheel()
        {
            // Down (below 0) is one place to the right, up one to the left.
            Check(Turned(1 / 60.0, -1) == 1 && Turned(1 / 60.0, 1) == -1 && Turned(1 / 60.0, 0, 0, 0) == 0, "one notch is one step");
            Check(Turned(1 / 60.0, -0.1f) == 1 && Turned(1 / 60.0, -0.01f) == 1, "a slow notch on a Mac is one step too");
            Check(Turned(1 / 60.0, new[] { -1f }, true) == 1 && Turned(1 / 60.0, new[] { 1f }, true) == -1, "the wheel turns sideways with Shift on a Mac");
            var both = default(WheelTurn); Check(both.Step(1, 0.2f, -1) == 1, "the larger of the two directions counts");
            foreach (int rate in new[] { 20, 60, 144, 240 })
            {
                double frame = 1.0 / rate;
                // Notches of a mouse, each in one frame, with still frames between them.
                foreach (double gap in new[] { 0.08, 0.12, 0.2, 0.5 })
                {
                    var moves = new List<float>();
                    for (int n = 0; n < 5; n++) { moves.Add(-1); moves.AddRange(Still(Mathf.Max(1, Mathf.RoundToInt((float)(gap / frame)) - 1))); }
                    Check(Turned(frame, moves.ToArray()) == 5, "five notches " + gap + " s apart at " + rate + " frames are " + Turned(frame, moves.ToArray()) + " steps");
                }
                // A swipe on a trackpad: many small moves in a row that get weaker for a second, with a hole now and then at its end.
                foreach (float strength in new[] { 0.3f, 1, 4 })
                {
                    var swipe = new List<float>(); int frames = rate;
                    for (int i = 0; i < frames; i++) { float left = 1 - i / (float)frames; swipe.Add(left < 0.35f && i % 3 == 1 ? 0 : -strength * left * left); }
                    swipe.AddRange(Still(rate / 4 + 1));
                    Check(Turned(frame, swipe.ToArray()) == 1, "a swipe of strength " + strength + " at " + rate + " frames is " + Turned(frame, swipe.ToArray()) + " steps");
                    var twice = swipe.Concat(swipe).ToArray();
                    Check(Turned(frame, twice) == 2, "two swipes are " + Turned(frame, twice) + " steps");
                    Check(Turned(frame, swipe.Concat(swipe.Select(m => -m)).ToArray()) == 0, "a swipe there and one back end where they began");
                }
            }
            var broken = default(WheelTurn);
            Check(broken.Step(1, float.NaN, float.NaN) == 0 && broken.Step(2, 0, -1) == 1, "a wheel that sends no number moves nothing");
        }

        // ---- What the survivor has chosen ----

        private static void Pick()
        {
            Check(HandRules.Empty == 0 && HandRules.Puzzle == FindRules.MaxFinds + 1, "the thing of the puzzle has the number after the finds");
            for (int find = 0; find < FindRules.MaxFinds; find++) Check(HandRules.Of(find) == find + 1 && HandRules.FindIn(HandRules.Of(find)) == find, "find " + find + " has a number of its own");
            Check(HandRules.Of(-1) == HandRules.Empty && HandRules.Of(FindRules.MaxFinds) == HandRules.Empty, "no find is an empty hand");
            foreach (byte none in new byte[] { HandRules.Empty, HandRules.Puzzle, 14, 0x80, 255 }) Check(HandRules.FindIn(none) == -1, "the number " + none + " is a find");

            const byte can = 1, wedge = 9, gun = 12, puzzle = HandRules.Puzzle;
            // What is carried, in the order of the bar.
            byte[] Bar(byte first, byte second, int thing) => new[] { first, second, thing != 0 ? puzzle : (byte)0 };
            foreach (byte first in new byte[] { 0, can })
                foreach (byte second in new byte[] { 0, gun })
                    foreach (int thing in new[] { 0, 5 })
                    {
                        var bar = Bar(first, second, thing); var carried = bar.Where(t => t != 0).ToArray(); string what = "with " + string.Join(", ", bar);
                        var pick = default(HandPick);
                        Check(pick.Follow(first, second, thing) == carried.Length > 0 && (carried.Length == 0 ? pick.Thing == 0 : carried.Contains(pick.Thing)), what + " the hand holds " + pick.Thing);
                        Check(!pick.Follow(first, second, thing), what + " nothing is new the second time");
                        for (int step = -1; step <= 1; step += 2)
                        {
                            // Every turn goes on to the next carried thing, all the way round.
                            var seen = new List<byte>(); var turning = pick;
                            for (int n = 0; n < carried.Length; n++)
                            {
                                byte before = turning.Thing, next = turning.Next(step);
                                bool turned = turning.Turn(step);
                                Check(turned == carried.Length > 1 && turning.Thing == (carried.Length > 1 ? next : before) && (!turned || turning.Thing != before), what + " a turn from " + before + " ends at " + turning.Thing);
                                if (turned) Check(bar[turning.Place] == turning.Thing, what + " the frame is at place " + turning.Place);
                                if (carried.Length > 1) { int at = Array.IndexOf(carried, before); Check(turning.Thing == carried[(at + step + carried.Length) % carried.Length], what + " a turn passes something over"); }
                                seen.Add(turning.Thing);
                            }
                            Check(carried.Length < 2 || seen.Distinct().Count() == carried.Length && turning.Thing == pick.Thing, what + " the turns do not go round");
                            if (carried.Length < 2) Check(pick.Next(step) == 0, what + " there is something else");
                        }
                    }

            // What is new comes into the hand, and what is gone leaves it empty.
            var hand = default(HandPick);
            hand.Follow(can, 0, 0); Check(hand.Thing == can && hand.Place == 0, "a can that was taken is in the hand");
            Check(hand.Follow(can, gun, 0) && hand.Thing == gun && hand.Place == 1, "the gun comes into the hand and the can to the belt");
            Check(!hand.Follow(0, gun, 0) && hand.Thing == gun, "a can that goes away changes nothing in the hand");
            Check(hand.Follow(0, 0, 0) && hand.Thing == 0 && hand.Place == 1, "after the shot the hand is empty");
            Check(!hand.Turn(1) && hand.Thing == 0, "with nothing at the belt a turn brings nothing");
            hand.Follow(can, 0, 3); Check(hand.Thing == puzzle, "of two new things one is in the hand");
            hand.Turn(1); Check(hand.Thing == can && hand.Follow(can, 0, 4) && hand.Thing == puzzle, "another thing of the puzzle is new");
            Check(!hand.Follow(can, 0, 4) && hand.Follow(can, 0, 0) && hand.Thing == 0, "a paper that went into the fire leaves the hand empty");
            Check(hand.Turn(1) && hand.Thing == can, "the next turn brings the can");
            Check(hand.Follow(wedge, 0, 0) && hand.Thing == wedge, "a wedge that was changed for the can is in the hand");
            // An empty hand goes on from the place that it held last.
            hand = default; hand.Follow(can, wedge, 7); hand.Turn(1); while (hand.Thing != wedge) hand.Turn(1);
            hand.Follow(can, 0, 7); Check(hand.Thing == 0 && hand.Next(1) == puzzle && hand.Next(-1) == can, "after the wedge a turn goes on to its neighbours: " + hand.Next(1) + ", " + hand.Next(-1));
            // The same kind twice: two different finds.
            hand = default; hand.Follow(9, 0, 0); Check(hand.Follow(9, 10, 0) && hand.Thing == 10 && hand.Turn(1) && hand.Thing == 9, "two wedges are two things");
            Check(!hand.Follow(9, 10, 0) && hand.Follow(9, 11, 0) && hand.Thing == 11, "a wedge for a wedge is new");
            // The glasses go onto the face: the hand keeps what it has, and only the wheel comes to their place.
            hand = default; hand.Follow(gun, 0, 0);
            Check(!hand.Follow(gun, 0, 3, true) && hand.Thing == gun, "the glasses take the gun out of the hand");
            Check(hand.Turn(1) && hand.Thing == puzzle && hand.Place == 2 && hand.Turn(1) && hand.Thing == gun, "the wheel passes the glasses over");
            hand = default; Check(!hand.Follow(0, 0, 3, true) && hand.Thing == 0 && hand.Next(1) == puzzle, "the glasses alone come into the hand");
            hand = default; hand.Follow(gun, 0, 5); Check(hand.Follow(gun, 0, 3, true) && hand.Place == 2 && hand.Thing == puzzle, "the glasses for the paper in the hand leave the frame where it is");
            Check(hand.Follow(gun, 0, 6) && hand.Thing == puzzle, "a paper for the glasses is in the hand");
        }

        // ---- The hand on its way ----

        private static void Motion()
        {
            foreach (int rate in new[] { 20, 50, 60, 240 })
            {
                float dt = 1f / rate; string at = " at " + rate + " steps a second";
                float Takes(ref HandMotion hand, byte wants)
                {
                    int steps = 0;
                    while (!hand.Holds(wants) && steps < 1000) { hand.Step(wants, dt); steps++; Check(hand.Way >= 0 && hand.Way <= 1, "the way is " + hand.Way); }
                    return steps * dt;
                }
                bool Near(float seconds, float wanted) => seconds > wanted - dt * 0.6f - 0.001f && seconds < wanted + dt * 1.6f + 0.001f;
                var hand = default(HandMotion);
                Check(hand.Holds(HandRules.Empty) && !hand.Holds(1), "an empty hand holds nothing" + at);
                float up = Takes(ref hand, 1); Check(Near(up, HandRules.HalfChange), "the first thing is up after " + up + " s" + at);
                hand.Step(1, dt); Check(hand.Holds(1) && !hand.Holds(2) && !hand.Holds(0), "it stays up" + at);
                float change = Takes(ref hand, 2); Check(Near(change, HandRules.HalfChange * 2), "a change takes " + change + " s" + at);
                float down = Takes(ref hand, HandRules.Empty); Check(Near(down, HandRules.HalfChange) && hand.Thing == 0, "the hand is empty after " + down + " s" + at);
                // Never two things at once: on the way down it is the old one, on the way up the new one.
                Takes(ref hand, 1); bool switched = false; float last = 1;
                for (int i = 0; i < 1000 && !hand.Holds(2); i++)
                {
                    byte before = hand.Thing; hand.Step(2, dt);
                    if (hand.Thing != before) { Check(!switched && before == 1 && hand.Thing == 2, "the thing changes once" + at); switched = true; }
                    else Check(switched ? hand.Way >= last : hand.Way <= last, "the hand goes down and then up" + at);
                    last = hand.Way;
                }
                // A turn back on the way down comes back sooner.
                hand = default; Takes(ref hand, 1); hand.Step(2, 0.05f); Check(hand.Thing == 1 && hand.Way < 1, "the hand is on its way down");
                float back = Takes(ref hand, 1); Check(back < HandRules.HalfChange, "a turn back takes " + back + " s" + at);
            }
            // The picture jumps to other eyes: nothing is on its way.
            var jump = default(HandMotion); jump.Step(1, 0.05f); jump.Put(2); Check(jump.Holds(2), "a hand that was put is up"); jump.Put(HandRules.Empty); Check(jump.Holds(HandRules.Empty) && jump.Way == 0, "an empty hand was put");
            var still = default(HandMotion); still.Step(1, 10); still.Step(1, 0); Check(still.Holds(1), "a long step ends at the top"); still.Step(2, 0); Check(still.Thing == 1 && still.Way == 1, "a step without time changes nothing");
        }

        // ---- One press of the button ----

        private static void Press()
        {
            const byte can = 1, gun = 12;
            foreach (int rate in new[] { 20, 60, 240 })
            {
                double dt = 1.0 / rate; string at = " at " + rate + " frames a second";
                // Runs one press through a change of the hand. The button goes down at 0 and up at let. The chosen thing is up at up. turn: when the
                // wheel chooses another thing. The answer: when the use began, whether the button was down then, and whether the click was too short.
                (double Began, bool Down, bool Early, byte Thing) Run(byte chosen, double up, double let, bool click = false, double turn = 99, bool busy = false)
                {
                    var press = default(HandPress); double began = -1; bool down = false, early = false; byte thing = 0;
                    for (int i = 0; i * dt < 1.5; i++)
                    {
                        double now = i * dt; bool held = now < let || i == 0; byte wants = now >= turn ? (byte)7 : chosen;
                        bool starts = press.Step(i == 0, held, wants, now >= up && wants == chosen, busy && i == 0, click);
                        early |= press.Early;
                        Check(!starts || began < 0, "one press begins twice" + at);
                        if (starts) { began = now; down = held; thing = press.Thing; }
                        Check(!(press.Waits && press.Runs) && (press.Waits || press.Runs) == (press.Thing != 0), "a press waits or runs, and then it is for a thing" + at);
                        Check(!press.Runs || click || held, "a use goes on after the button is up" + at);
                    }
                    return (began, down, early, thing);
                }
                var one = Run(can, 0, 1); Check(one.Began == 0 && one.Down && one.Thing == can && !one.Early, "a press with the can up begins at once" + at + ": " + one);
                one = Run(can, 0.3, 1); Check(one.Began >= 0.3 && one.Began < 0.3 + dt * 1.01 && one.Down && one.Thing == can, "a press on the way waits for the can" + at + ": " + one);
                one = Run(can, 0.3, 0.15); Check(one.Began < 0 && one.Early, "a click that is too short drinks nothing and says so" + at + ": " + one);
                one = Run(gun, 0.3, 0.08, true); Check(one.Began >= 0.3 && !one.Down && !one.Early && one.Thing == gun, "a short click fires the gun when it is up" + at + ": " + one);
                one = Run(gun, 0.3, 1, true, 0.1); Check(one.Began < 0 && !one.Early, "the wheel ends a press that waits" + at + ": " + one);
                one = Run(can, 0, 1, false, 0.5); Check(one.Began == 0 && one.Thing == can, "the wheel leaves a use alone" + at + ": " + one);
                one = Run(can, 0, 1, false, 99, true); Check(one.Began < 0 && !one.Early, "a press of hands at work begins later" + at + ": " + one);
                one = Run(HandRules.Empty, 0, 1); Check(one.Began < 0 && !one.Early, "a press with an empty hand begins something" + at + ": " + one);
                one = Run(HandRules.Puzzle, 0, 1); Check(one.Began < 0 && !one.Early, "the button uses a thing of the puzzle" + at + ": " + one);
            }
            // A button that stays down after the use, or through a turn, starts nothing. The next press does.
            var hand = default(HandPress);
            Check(hand.Step(true, true, can, true, false, false) && hand.Runs, "the use begins"); hand.End(); Check(!hand.Runs && !hand.Waits && !hand.Step(false, true, can, true, false, false) && !hand.Step(false, true, gun, true, false, true), "the button that is still down begins the next use");
            hand.Step(false, false, gun, true, false, true); Check(hand.Step(true, true, gun, true, false, true) && hand.Thing == gun, "the next press begins nothing");
            // The gun runs on after the button is up, until its owner ends it. Another click in that time is nothing.
            Check(!hand.Step(false, false, gun, true, false, true) && hand.Runs && !hand.Step(true, true, can, true, false, false) && hand.Runs && hand.Thing == gun, "a click after the shot begins something");
        }
    }
}
