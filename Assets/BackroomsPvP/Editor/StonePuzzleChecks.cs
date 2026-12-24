using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The engine-free rules of the stone puzzle (Docs/StonePuzzlePlan.md): what a game deals, and what the sheet, the stones and
    // the curse allow. The test floor uses them now; the game uses the same rules later.
    public static class StonePuzzleChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Stone Puzzle Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Stone puzzle: " + why); }
            Deals(Check);
            Wall(Check);
            Curse(Check);
            Fire(Check);
            Drawings(Check);
            Wishes(Check);
            FirePlaces(Check);
            Debug.Log("[BPVP-STONE-PUZZLE] PASS checks=" + checks);
        }

        // What a player's computer sends while E is held at the puzzle (StoneRules.Pack).
        private static void Wishes(Action<bool, string> Check)
        {
            var seconds = new[] { 0f, 3, 1, 3, 3, 1.5f, 1.5f, 1, 0.7f };
            for (int act = 0; act <= (int)StoneAct.PutPaper; act++)
                Check(StoneRules.Seconds((StoneAct)act) == seconds[act], "E is held " + seconds[act] + " s for " + (StoneAct)act);
            Check(StoneRules.AtSheet(StoneAct.LayDown) && StoneRules.AtSheet(StoneAct.Cut) && StoneRules.AtSheet(StoneAct.HangUp) && StoneRules.AtSheet(StoneAct.TakeDown) &&
                StoneRules.AtSheet(StoneAct.Pull) && !StoneRules.AtSheet(StoneAct.Search) && !StoneRules.AtSheet(StoneAct.OpenExit) && !StoneRules.AtSheet(StoneAct.PutPaper) &&
                !StoneRules.AtSheet(StoneAct.None),
                "five acts have the hands on the sheet");
            int wishes = 0;
            for (int wish = 0; wish <= ushort.MaxValue; wish++)
            {
                StoneRules.Unpack((ushort)wish, out var act, out int a, out int b);
                if (act == StoneAct.None) { if (a != 0 || b != 0) Check(false, "a wish that is nothing carries numbers: " + wish); continue; }
                wishes++;
                if (StoneRules.Pack(act, a, b) != wish) Check(false, "wish " + wish + " does not pack to itself");
            }
            // Five walls, 64 squares to cut and 64 to pull, and one each of the five others.
            Check(wishes == 5 + 64 + 64 + 5, "138 wishes exist: " + wishes);
            Check(StoneRules.Pack(StoneAct.None, 0, 0) == 0 && StoneRules.Pack(StoneAct.Search, 5, 0) == 0 && StoneRules.Pack(StoneAct.Search, 0, 1) == 0 &&
                StoneRules.Pack(StoneAct.Cut, 8, 0) == 0 && StoneRules.Pack(StoneAct.Pull, 0, 8) == 0 && StoneRules.Pack(StoneAct.Cut, -1, 0) == 0 &&
                StoneRules.Pack(StoneAct.LayDown, 1, 0) == 0 && StoneRules.Pack(StoneAct.PutPaper, 1, 0) == 0 && StoneRules.Pack((StoneAct)9, 0, 0) == 0,
                "a wish out of range is nothing");
            StoneRules.Unpack(StoneRules.Pack(StoneAct.Pull, 7, 5), out var pull, out int column, out int row);
            Check(pull == StoneAct.Pull && column == 7 && row == 5, "a pull keeps its column and row");
        }

        // The places at the fire that the test floor and the game share: eight papers over the hearth that do not touch, and
        // eight places in the flames.
        private static void FirePlaces(Action<bool, string> Check)
        {
            float half = StoneSet.PaperSize / 2;
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                Vector3 home = StoneSet.PaperHome(i), inside = StoneSet.InFire(i);
                Check(home.y - half > StoneSet.FlamesTop && home.y + half < StoneSet.WallTop && Mathf.Abs(home.x) + half < StoneSet.FireHalf, "paper " + i + " hangs over the hearth: " + home);
                Check(Mathf.Abs(inside.x - StoneSet.FireX) + half < StoneSet.FlamesHalf && inside.y + half < StoneSet.FlamesTop && inside.y - half > 0, "paper " + i + " burns in the flames: " + inside);
                for (int k = 0; k < i; k++)
                    Check(Mathf.Max(Mathf.Abs(home.x - StoneSet.PaperHome(k).x), Mathf.Abs(home.y - StoneSet.PaperHome(k).y)) > StoneSet.PaperSize, "papers " + k + " and " + i + " do not touch");
            }
        }

        private static string Text(StonePuzzleDeal d)
        {
            var all = Enumerable.Range(0, StonePuzzleDeal.Symbols).ToList();
            return string.Concat(all.Select(s => d.Survives(s) ? "+" : "-")) + " " + string.Concat(all.Select(s => d.Colour(s).ToString()[0])) + " " +
                (d.RedIsColumns ? "red columns " : "blue columns ") + string.Concat(all.Select(d.ColumnSymbol)) + " " + string.Concat(all.Select(d.RowSymbol)) + " " +
                string.Concat(all.Select(d.WallSymbol)) + " square " + d.Column + "," + d.Row + " place " + d.Place + " glasses " + d.GlassesSpot + " sheet " + d.SheetSpot;
        }

        private static void Deals(Action<bool, string> Check)
        {
            // The game's 64-bit deals: a small number deals as before, and the upper 32 bits count.
            bool Same(StonePuzzleDeal a, StonePuzzleDeal b) => a.Place == b.Place && a.Column == b.Column && a.Row == b.Row && a.SheetSpot == b.SheetSpot &&
                a.GlassesSpot == b.GlassesSpot && a.RedIsColumns == b.RedIsColumns &&
                Enumerable.Range(0, StonePuzzleDeal.Symbols).All(i => a.ColumnSymbol(i) == b.ColumnSymbol(i) && a.RowSymbol(i) == b.RowSymbol(i) && a.WallSymbol(i) == b.WallSymbol(i));
            Check(Same(StonePuzzleDeal.Create(7, 15), StonePuzzleDeal.Create(7UL, 15)) && Same(StonePuzzleDeal.Create(-3, 15), StonePuzzleDeal.Create(unchecked((ulong)-3L), 15)),
                "a 32-bit seed deals as the same 64-bit number");
            int other = 0;
            for (ulong high = 1; high <= 200; high++)
                if (!Same(StonePuzzleDeal.Create(7UL, 15), StonePuzzleDeal.Create(7UL | high << 32, 15))) other++;
            Check(other >= 199, "the upper 32 bits of a seed change the deal: " + other + " of 200");
            var all = Enumerable.Range(0, StonePuzzleDeal.Symbols).ToList();
            var places = new HashSet<int>(); var squares = new HashSet<(int, int)>(); int redColumns = 0;
            for (int seed = 0; seed < 2000; seed++)
            {
                var d = StonePuzzleDeal.Create(seed, 15);
                var alive = all.Where(d.Survives).ToList();
                var red = all.Where(s => d.Colour(s) == SymbolColour.Red).ToList(); var blue = all.Where(s => d.Colour(s) == SymbolColour.Blue).ToList();
                Check(alive.Count == 4 && red.Count == 3 && blue.Count == 3 && alive.Count(s => d.Colour(s) == SymbolColour.White) == 2, "four symbols survive, two of them false (seed " + seed + ")");
                Check(alive.Count(red.Contains) == 1 && alive.Count(blue.Contains) == 1, "one red and one blue symbol survive (seed " + seed + ")");
                foreach (var strip in new Func<int, int>[] { d.ColumnSymbol, d.RowSymbol, d.WallSymbol })
                    Check(all.Select(strip).OrderBy(s => s).SequenceEqual(all), "every strip shows all eight symbols (seed " + seed + ")");
                int r = alive.Single(red.Contains), b = alive.Single(blue.Contains);
                Check(d.ColumnSymbol(d.Column) == (d.RedIsColumns ? r : b) && d.RowSymbol(d.Row) == (d.RedIsColumns ? b : r), "the clues alone give the right square (seed " + seed + ")");
                Check(d.GlassesSpot != d.SheetSpot && d.GlassesSpot >= 0 && d.GlassesSpot < 15 && d.SheetSpot >= 0 && d.SheetSpot < 15, "the glasses and the sheet lie in two different spots (seed " + seed + ")");
                // Skipping a room: every ordered pair of survivors without the colours, every red with every blue without the fire.
                var onColumns = all.Select(d.ColumnSymbol).ToArray(); var onRows = all.Select(d.RowSymbol).ToArray();
                var withoutColours = new HashSet<(int, int)>(from x in alive from y in alive where x != y select (Array.IndexOf(onColumns, x), Array.IndexOf(onRows, y)));
                var withoutFire = new HashSet<(int, int)>(from x in red from y in blue select d.RedIsColumns ? (Array.IndexOf(onColumns, x), Array.IndexOf(onRows, y)) : (Array.IndexOf(onColumns, y), Array.IndexOf(onRows, x)));
                Check(withoutColours.Contains((d.Column, d.Row)) && withoutFire.Contains((d.Column, d.Row)), "the right square is among them (seed " + seed + ")");
                Check(withoutColours.Count == 12 && withoutFire.Count == 9, "12 squares stay possible without the colours and 9 without the fire (seed " + seed + ")");
                places.Add(d.Place); squares.Add((d.Column, d.Row)); if (d.RedIsColumns) redColumns++;
            }
            Check(places.SetEquals(Enumerable.Range(0, StonePuzzleDeal.Places)), "every one of the five places comes up");
            Check(squares.Count == 64, "every stone can be the right one (" + squares.Count + " of 64)");
            Check(redColumns > 900 && redColumns < 1100, "red means columns in about half of the games (" + redColumns + " of 2000)");
            foreach (int seed in new[] { 0, 1, -1, int.MinValue, int.MaxValue })
                Check(Text(StonePuzzleDeal.Create(seed, 15)) == Text(StonePuzzleDeal.Create(seed, 15)) && StonePuzzleDeal.Create(seed, 15).Seed == seed, "the same seed deals the same game (" + seed + ")");
            // Written down from the first green run. The host and every client must deal the same game, so this never changes.
            string fixedDeal = Text(StonePuzzleDeal.Create(1, 15));
            Check(fixedDeal == SeedOne, "seed 1 still deals the same game: " + fixedDeal);
            for (int seed = 0; seed < 50; seed++) { var d = StonePuzzleDeal.Create(seed, 2); Check(d.GlassesSpot + d.SheetSpot == 1, "two spots are enough"); }
            foreach (int spots in new[] { int.MinValue, -1, 0, 1 })
            {
                bool refused = false;
                try { StonePuzzleDeal.Create(1, spots); } catch (ArgumentOutOfRangeException) { refused = true; }
                Check(refused, spots + " spots are refused");
            }
        }

        private const string SeedOne = "++-+---+ RWRBBBRW blue columns 60413752 72053641 54726103 square 4,2 place 4 glasses 8 sheet 9";

        private static void Wall(Action<bool, string> Check)
        {
            var d = StonePuzzleDeal.Create(7, 15);
            int wrongColumn = (d.Column + 1) % 8;
            var w = new StoneWallRules(d);
            Check(!w.PipeOut && w.Sheet == SheetState.Away && !w.Solved && w.StuckLeft(0) == 0, "a new wall has nothing out, no sheet and no stuck stones");
            Check(!w.LayDown() && w.Sheet == SheetState.Away, "the sheet cannot be laid down before the pipe is out");
            for (int p = -1; p <= StonePuzzleDeal.Places; p++) if (p != d.Place) Check(!w.Search(p) && !w.PipeOut, "nothing is behind place " + p);
            Check(w.Search(d.Place) && w.PipeOut, "the pipe is at the deal's place");
            Check(!w.CanCut(0, 0) && !w.Cut(0, 0) && !w.HangUp() && !w.TakeDown(), "without a sheet there is nothing to cut, hang or take down");
            Check(w.LayDown() && w.Sheet == SheetState.OnFloor && !w.LayDown(), "the sheet is laid down once");
            Check(!w.HangUp() && w.Sheet == SheetState.OnFloor, "a sheet without a hole is not hung up");
            foreach (var (c, r) in new[] { (-1, 0), (0, -1), (8, 0), (0, 8) }) Check(!w.CanCut(c, r) && !w.Cut(c, r) && !w.IsCut(c, r), "there is no square " + c + "," + r);
            Check(w.CanCut(wrongColumn, d.Row) && w.Cut(wrongColumn, d.Row) && w.IsCut(wrongColumn, d.Row), "a square is cut out");
            Check(!w.CanCut(d.Column, d.Row) && !w.Cut(d.Column, d.Row) && !w.IsCut(d.Column, d.Row), "only one square is cut before the sheet is hung up");
            Check(w.Pull(wrongColumn, d.Row, 5) == PullResult.Nothing, "no stone is pulled while the sheet lies on the floor");
            Check(w.HangUp() && w.Sheet == SheetState.Hanging && !w.Cut(d.Column, d.Row), "the sheet hangs, and nothing is cut on the wall");
            Check(w.Pull(d.Column, d.Row, 9) == PullResult.Nothing && w.StuckLeft(9) == 0, "even the right stone needs a hole in front of it");
            Check(w.Pull(wrongColumn, d.Row, 10) == PullResult.Wrong && !w.Solved, "a wrong stone does not come out");
            Check(Math.Abs(w.StuckLeft(10) - 20) < 1e-9 && Math.Abs(w.StuckLeft(25) - 5) < 1e-9, "all stones are stuck for 20 seconds");
            Check(w.Pull(wrongColumn, d.Row, 29.9) == PullResult.Stuck && Math.Abs(w.StuckLeft(29.9) - 0.1) < 1e-6, "stuck at 19.9 s, and a try does not start the time again");
            Check(w.TakeDown() && w.Sheet == SheetState.OnFloor, "the sheet comes down while the stones are stuck");
            Check(!w.CanCut(wrongColumn, d.Row) && w.IsCut(wrongColumn, d.Row), "the old hole stays and is not cut twice");
            Check(w.Cut(d.Column, d.Row) && w.HangUp(), "a second square is cut after the sheet was taken down");
            Check(w.Pull(d.Column, d.Row, 29.9) == PullResult.Stuck, "the right stone is stuck too");
            Check(w.Pull(d.Column, d.Row, 30) == PullResult.Right && w.Solved, "at 20 s the right stone comes out");
            Check(!w.TakeDown() && w.Pull(d.Column, d.Row, 31) == PullResult.Nothing && w.Pull(wrongColumn, d.Row, 31) == PullResult.Nothing, "after that the wall is done");
        }

        // The eight line drawings, as thick as on the sheet, on a grid of 32 x 32: every one is there, and no two are the same.
        private static void Drawings(Action<bool, string> Check)
        {
            const int size = 32; const float half = 0.055f;
            var pictures = new List<HashSet<int>>();
            for (int s = 0; s < StonePuzzleDeal.Symbols; s++)
            {
                var lines = StoneSymbols.Lines(s);
                Check(lines.Length > 0 && lines.All(l => l.Length >= 4 && l.Length % 2 == 0 && l.All(v => v >= 0 && v <= 1)), "symbol " + s + " is drawn inside its square");
                var cells = new HashSet<int>();
                for (int i = 0; i < size * size; i++)
                {
                    var p = new Vector2((i % size + 0.5f) / size, (i / size + 0.5f) / size);
                    foreach (var l in lines)
                        for (int k = 2; k < l.Length; k += 2)
                        {
                            Vector2 a = new Vector2(l[k - 2], l[k - 1]), b = new Vector2(l[k], l[k + 1]);
                            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(1e-6f, (b - a).sqrMagnitude));
                            if (Vector2.Distance(p, a + (b - a) * t) <= half) cells.Add(i);
                        }
                }
                pictures.Add(cells);
            }
            for (int a = 0; a < pictures.Count; a++)
                for (int b = a + 1; b < pictures.Count; b++)
                {
                    int differ = pictures[a].Except(pictures[b]).Count() + pictures[b].Except(pictures[a]).Count();
                    Check(differ >= 12, "symbols " + a + " and " + b + " differ in " + differ + " cells");
                }
        }

        private static void Fire(Action<bool, string> Check)
        {
            Check(FireRules.BurnSeconds <= 1.5, "a paper burns quickly (Bora 2026-12-20), not in " + FireRules.BurnSeconds + " s");
            double burn = FireRules.BurnSeconds;
            for (int seed = 0; seed < 200; seed++)
            {
                var d = StonePuzzleDeal.Create(seed, 15); var fire = new FireRules(d); double now = 100;
                for (int s = 0; s < StonePuzzleDeal.Symbols; s++)
                {
                    Check(fire.State(s, now) == PaperState.Waiting && fire.Put(s, now), "seed " + seed + ": paper " + s + " goes into the fire, also while others burn");
                    Check(fire.State(s, now + burn - 0.1) == PaperState.Burning && !fire.Put(s, now + 0.1), "a burning paper is in the fire already");
                    Check(fire.State(s, now + burn) == (d.Survives(s) ? PaperState.Survived : PaperState.Burned) && fire.State(s, now + 1000) == fire.State(s, now + burn) && !fire.Put(s, now + 1000), "seed " + seed + ": then paper " + s + " has burned or survived, for good");
                    now += 0.3;
                }
                Check(!fire.Put(-1, now) && !fire.Put(StonePuzzleDeal.Symbols, now), "there are only eight papers");
            }
            // The hand: once in the fire warms it, twice in a row makes it hot.
            var hand = default(HandHeat); Check(hand.HotLeft(0) == 0, "a hand is cool at first");
            hand.Reach(10); Check(hand.HotLeft(10) == 0, "once in the fire is fine");
            hand.Reach(12); Check(Math.Abs(hand.HotLeft(12) - HandHeat.HotSeconds) < 1e-9 && hand.HotLeft(12 + HandHeat.HotSeconds) == 0, "twice in a row makes the hand hot, and it cools again");
            double cool = 12 + HandHeat.HotSeconds; hand.Reach(cool); Check(hand.HotLeft(cool) == 0, "a cooled hand starts anew");
            hand.Reach(cool + HandHeat.WarmSeconds); Check(hand.HotLeft(cool + HandHeat.WarmSeconds) == 0, "with a pause between the papers the hand never gets hot");
        }

        private static void Curse(Action<bool, string> Check)
        {
            var hand = default(HandCurse);
            Check(hand.Left(0) == 0 && hand.Left(1000) == 0, "a hand is not cursed at first");
            hand.Start(100);
            Check(Math.Abs(hand.Left(100) - 20) < 1e-9 && Math.Abs(hand.Left(119.9) - 0.1) < 1e-6 && hand.Left(120) == 0 && hand.Left(500) == 0, "the curse lasts 20 seconds");
        }
    }
}
