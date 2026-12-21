using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The stone puzzle on the test floor (Docs/StonePuzzlePlan.md): its objects in the built scene, and playing it in the test walk.
    public static partial class FloorOneDraftChecks
    {
        // Every check that needs no Play mode in one start of Unity: the puzzle's rules, the drawing and the built scene.
        public static void Quick()
        {
            StonePuzzleChecks.Run(); FloorOneMapChecks.Run(); Scene(); NewFloorOneAssets.CheckSavedDetectsChange();
        }

        private static void CheckPuzzleObjects(Transform root, FloorOneMap map, Action<bool, string> check)
        {
            var puzzle = root.Find("Puzzle");
            check(puzzle.GetComponentsInChildren<Collider>(true).Length == 0, "no piece of the puzzle stops a body");
            for (int i = 0; i < StonePuzzleDeal.Places; i++)
            {
                var place = puzzle.Find("Stone place " + i);
                check(place != null, "stone place " + i + " is there");
                var (foot, into) = map.Wall(map.stones[i]);
                check((place.position - foot).magnitude < 0.001f && Vector3.Dot(place.forward, -into) > 0.999f, "stone place " + i + " stands at the wall of " + map.stones[i].n);
                var missing = new[] { "Pipe", "Stones", "Rubble", "Stone", "Hole", "Exit key" }.Where(n => place.Find(n) == null).ToList();
                check(missing.Count == 0, "stone place " + i + " has every piece; not " + string.Join(", ", missing));
                check(place.GetComponentsInChildren<Renderer>().Length == 0, "nothing shows at the wall of " + map.stones[i].n + " before the pipe is out");
                var stones = place.Find("Stones").GetComponent<MeshFilter>().sharedMesh.bounds;
                check((stones.min - new Vector3(-1, 0.2f, -0.06f)).magnitude < 0.015f && (stones.max - new Vector3(1, 2.2f, -0.02f)).magnitude < 0.015f,
                    "the stones cover 2 x 2 m, 0.02 to 0.06 m in front of the wall, not " + stones.min + " to " + stones.max);
                var lowest = place.Find("Rubble").GetComponent<MeshFilter>().sharedMesh.bounds;
                check(lowest.min.y >= -0.05f && lowest.max.y < 0.4f && lowest.min.z > -0.2f, "the fallen plaster lies at the foot of the wall, beside where the sheet will lie");
            }
            var flat = puzzle.Find("Sheet/Flat");
            check(flat != null && puzzle.Find("Sheet/Roll") != null && puzzle.Find("Sheet").GetComponentsInChildren<Renderer>().Length == 0, "the sheet is there, rolled and flat, both hidden");
            var squares = new List<Bounds>();
            for (int c = 0; c < 8; c++)
                for (int r = 0; r < 8; r++)
                {
                    var square = flat.Find("Square " + c + " " + r);
                    check(square != null, "the sheet has square " + c + " " + r);
                    var size = square.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                    squares.Add(new Bounds(square.localPosition, Vector3.Scale(size, square.localScale)));
                }
            check(squares.All(b => b.size.x <= 0.2201f && b.size.x > 0.2f && b.size.y <= 0.2201f && b.size.y > 0.2f && b.min.x > -0.761f && b.max.x < 1.001f && b.min.y > -1.001f && b.max.y < 0.761f),
                "the 64 squares are 0.22 m wide and lie right of and below the strips of a 2 x 2 m sheet");
            check(Mathf.Abs(squares[8].center.x - squares[0].center.x - 0.22f) < 0.0001f && Mathf.Abs(squares[0].center.y - squares[1].center.y - 0.22f) < 0.0001f, "square 0 0 is the top left one");
            for (int i = 0; i < 8; i++)
            {
                var column = flat.Find("Column symbol " + i); var row = flat.Find("Row symbol " + i);
                check(column != null && row != null && Mathf.Abs(column.localPosition.x - squares[i * 8].center.x) < 0.001f && column.localPosition.y > 0.76f &&
                    Mathf.Abs(row.localPosition.y - squares[i].center.y) < 0.001f && row.localPosition.x < -0.76f, "symbol " + i + " of both strips stands at its column and its row");
            }
            var door = puzzle.Find("Exit door");
            var (doorFoot, doorInto) = map.Wall(map.exitdoor[0]);
            check(door != null && (door.position - doorFoot).magnitude < 0.001f && Vector3.Dot(door.forward, -doorInto) > 0.999f && door.Find("Panel") != null && door.Find("Panel").gameObject.activeSelf &&
                door.Find("Dark") != null && !door.Find("Dark").gameObject.activeSelf, "the exit door stands closed in the east wall of the Exit hall");
            // The fire and the colours, each on a side of the block in the middle of its station.
            foreach (var (name, station, piece) in new[] { ("Fire", "Station 3", "Paper "), ("Colours", "Station 1", "Symbol ") })
            {
                var wall = puzzle.Find(name); check(wall != null, name + " is there"); if (wall == null) continue;
                var room = map.rooms.First(r => r.n == station); var block = map.solids.First(s => !s.full && s.r[0] > room.r[0] && s.r[2] < room.r[2] && s.r[1] > room.r[1] && s.r[3] < room.r[3]);
                check(Mathf.Min(Mathf.Abs(wall.position.x - block.r[0]), Mathf.Abs(wall.position.x - block.r[2])) < 0.001f && map.RoomAt(FloorOneMap.CellAt(wall.position - wall.forward * 0.25f)).n == station, name + " is on a side of the block in " + station);
                var bounds = wall.GetComponentsInChildren<Renderer>().Select(r => r.bounds).ToList();
                check(bounds.All(b => b.min.z > block.r[1] - 0.01f && b.max.z < block.r[3] + 0.01f && b.min.y > -0.01f && b.max.y < block.h + 0.01f), name + " fits on its block");
                var signs = Enumerable.Range(0, 8).Select(i => wall.Find(piece + i)).ToList();
                check(signs.All(s => s != null && wall.InverseTransformPoint(s.position).y > 1 && wall.InverseTransformPoint(s.position).y < 2.2f), name + " has eight signs at the height of the eyes");
                var number = root.Find("Signs/" + station).GetComponent<Renderer>().bounds;
                check(number.min.y >= block.h && number.max.y <= room.h && block.r[0] < number.center.x && number.center.x < block.r[2] && block.r[1] < number.center.z && number.center.z < block.r[3], "the number of " + station + " stands on its block, not in front of the signs");
                check(signs.Where(s => s != null).SelectMany(a => signs.Where(b => b != a && b != null).Select(b => Vector3.Distance(a.position, b.position))).DefaultIfEmpty(0).Min() > 0.34f, "the signs of " + name + " do not touch");
            }
            check(map.rooms.Where(r => r.n == "Station 3").All(r => r.light == "dark"), "only the fire lights Station 3");
            check(puzzle.Find("Fire/Flames") != null && puzzle.Find("Fire/Pipe") != null && puzzle.Find("Colours/Pipe in") != null && puzzle.Find("Colours/Pipe out") != null, "the fire burns, and three pipe ends join the rooms");
            check(puzzle.Find("Glasses") != null && !puzzle.Find("Glasses").gameObject.activeSelf, "the glasses are there, hidden until a game deals them");
            check(puzzle.Find("Trail") != null && puzzle.Find("Trail").childCount == FloorDraftPuzzle.TrailSize && puzzle.Find("Trail").GetComponentsInChildren<Renderer>().Length == 0, "the marks of the trail are there, hidden");
        }

        // Only part 9, the stone puzzle, in Play mode: -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.WalkPuzzle (without -quit).
        private static bool onlyPuzzle;
        public static void WalkPuzzle() { onlyPuzzle = true; Walk(); }

        // 9. The stone place played through the walker's own controls, in steps of 0.02 s.
        private static void StonePuzzle(FloorOneMap map)
        {
            var puzzle = walker.Puzzle;
            Check(puzzle != null && puzzle.Spots.Length == 15 && puzzle.Spots.All(s => s != null && s.name == "Item"), "the walker has the puzzle with its 15 places");
            var root = puzzle.Root; var flat = root.Find("Sheet/Flat"); var roll = root.Find("Sheet/Roll"); var door = root.Find("Exit door");
            var paperMap = walker.Things.Find("Paper map");
            Transform PlaceOf(int i) => root.Find("Stone place " + i);
            Transform Place() => PlaceOf(puzzle.Deal.Place);
            void Steps(bool use, float seconds) { for (int i = 0, n = Mathf.RoundToInt(seconds / Step); i < n; i++) walker.Step(new FloorDraftWalker.Controls { Use = use }, Step); }
            void Game(int seed, bool monster = false) { walker.Restart(monster); puzzle.NewGame(seed); }
            // Turns the view to a point as the mouse does, without time passing.
            void Aim(Vector3 point, bool use = false)
            {
                var ray = walker.Look;
                Vector3 now = Quaternion.LookRotation(ray.direction).eulerAngles, then = Quaternion.LookRotation(point - ray.origin).eulerAngles;
                walker.Step(new FloorDraftWalker.Controls { Turn = Mathf.DeltaAngle(now.y, then.y), LookUp = -Mathf.DeltaAngle(now.x, then.x), Use = use }, 0);
            }
            void Stand(Vector3 at, Vector3 look) { walker.PlaceAt(new Vector3(at.x, 0, at.z), 0); Steps(false, 0.1f); Aim(look); Steps(false, Step); }
            void At(Transform wall, float x, float away, Vector3 look) => Stand(wall.TransformPoint(x, 0, -away), look);
            // The free body place nearest to a thing, then the view on it.
            void Beside(Vector3 thing, Vector3 look) => Stand(FloorOneMap.Centre(map.PlacesBesideGates().Where(c => walker.AreaAt(FloorOneMap.Centre(c)) == walker.AreaAt(thing))
                .OrderBy(c => Mathf.Abs(Vector3.Distance(FloorOneMap.Centre(c), new Vector3(thing.x, 0, thing.z)) - 0.8f)).First()), look);
            Vector3 OnSheet(int c, int r) => flat.TransformPoint(FloorDraftPuzzle.SquareMiddle(c, r));
            Vector3 Edge() => flat.TransformPoint(new Vector3(0.1f, 0.88f, 0));
            string Text() => "line '" + puzzle.Line + "', carrying " + puzzle.Carrying + ", sheet " + puzzle.Wall.Sheet;
            void TakeSheet() { Beside(roll.position, roll.position + Vector3.up * 0.4f); Steps(true, Step); Steps(false, Step); }
            void Search() { At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, FloorDraftPuzzle.SearchSeconds); Steps(false, Step); }
            void LayDown() { At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, FloorDraftPuzzle.LayDownSeconds); Steps(false, Step); }
            void Cut(int c, int r) { At(Place(), 0, 1.2f, OnSheet(c, r)); Steps(true, FloorDraftPuzzle.CutSeconds); Steps(false, Step); }
            void HangUp() { At(Place(), 0, 1.2f, Edge()); Steps(true, FloorDraftPuzzle.HangUpSeconds); Steps(false, Step); }
            void Pull(int c, int r) { At(Place(), 0, 1.2f, OnSheet(c, r)); Steps(true, FloorDraftPuzzle.PullSeconds); Steps(false, Step); }
            void Ready(int seed) { Game(seed); TakeSheet(); Search(); LayDown(); }     // the sheet lies at the stones
            int Seed(int place, int from = 1) => Enumerable.Range(from, 500).First(s => StonePuzzleDeal.Create(s, 15).Place == place);
            bool Shows(Transform t) => t.gameObject.activeInHierarchy;

            // The whole stone place, once at each of the five walls, with the answer from the deal.
            for (int i = 0; i < StonePuzzleDeal.Places; i++)
            {
                Game(Seed(i));
                var deal = puzzle.Deal; string name = puzzle.PlaceNames[i];
                Check(!puzzle.Mark(out _) && Shows(paperMap) && Shows(roll) && !Shows(puzzle.Spots[deal.SheetSpot]) && puzzle.Spots.Count(Shows) == 13 && PlaceOf(i).GetComponentsInChildren<Renderer>().Length == 0,
                    name + ": a new game has the sheet and the glasses in the places of two items, no mark on the map and nothing at the wall");
                Beside(paperMap.position, paperMap.position); Steps(true, Step);
                Check(puzzle.HasMap && !Shows(paperMap) && puzzle.Carrying == Carried.None && puzzle.Mark(out var mark) && Vector3.Distance(mark, map.Wall(map.stones[i]).foot) < 0.01f,
                    name + ": the paper map at Security marks the stones and does not fill the hands; " + Text());
                walker.MapFor(1920, 1080, out var frame); puzzle.Mark(out mark);
                var ring = walker.MapDot(frame, mark); var corner = walker.MapDot(frame, new Vector3(map.stones[i].r[0], 0, map.stones[i].r[1])); var other = walker.MapDot(frame, new Vector3(map.stones[i].r[2], 0, map.stones[i].r[3]));
                Check(ring.x >= corner.x - 0.5f && ring.x <= other.x + 0.5f && ring.y <= corner.y + 0.5f && ring.y >= other.y - 0.5f, name + ": the ring lies on the wall in the picture");
                TakeSheet();
                Check(puzzle.Carrying == Carried.Sheet && !Shows(roll), name + ": E takes the sheet; " + Text());
                Search();
                Check(puzzle.Wall.PipeOut && new[] { "Pipe", "Stones", "Rubble" }.All(n => Shows(Place().Find(n))), name + ": searching brings out the pipe and the stones; " + Text());
                LayDown();
                Check(puzzle.Wall.Sheet == SheetState.OnFloor && puzzle.Carrying == Carried.None && Shows(flat) && Vector3.Dot(-flat.forward, Vector3.up) > 0.999f &&
                    Vector3.Dot(flat.up, Place().forward) > 0.999f, name + ": the sheet lies on the floor, its top at the wall; " + Text());
                Cut(deal.Column, deal.Row);
                Check(puzzle.Wall.IsCut(deal.Column, deal.Row) && !Shows(flat.Find("Square " + deal.Column + " " + deal.Row)) && flat.Cast<Transform>().Count(t => t.name.StartsWith("Square ") && Shows(t)) == 63,
                    name + ": the square looked at is cut out, and no other; " + Text());
                HangUp();
                Check(puzzle.Wall.Sheet == SheetState.Hanging && Vector3.Distance(flat.position, Place().TransformPoint(0, 1.2f, -0.075f)) < 0.001f && Vector3.Dot(flat.up, Vector3.up) > 0.999f, name + ": the sheet hangs over the stones; " + Text());
                Pull(deal.Column, deal.Row);
                var key = Place().Find("Exit key");
                Check(puzzle.Wall.Solved && Shows(key) && Shows(Place().Find("Hole")) && Shows(Place().Find("Stone")) && Vector3.Distance(key.position, OnSheet(deal.Column, deal.Row)) < 0.05f, name + ": the right stone comes out, the key is in its hole; " + Text());
                Aim(key.position); Steps(true, Step); Steps(false, Step);
                Check(puzzle.Carrying == Carried.ExitKey && !Shows(key), name + ": E takes the exit key; " + Text());
                At(door, 0, 1, door.TransformPoint(0, 1.2f, 0)); Steps(true, FloorDraftPuzzle.ExitSeconds);
                Check(puzzle.Escaped && !Shows(door.Find("Panel")) && Shows(door.Find("Dark")) && puzzle.Line.StartsWith("You are out"), name + ": the key opens the exit; " + Text());
            }

            // Order: without the pipe the sheet stays in the hand; without the sheet or the key the stones and the exit only say so.
            Game(Seed(2)); TakeSheet();
            At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0));
            Check(puzzle.Line.Contains("search the wall") && puzzle.Wall.Sheet == SheetState.Away, "before the pipe is out the right wall can only be searched; " + Text());
            walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); Search();
            At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, 4);
            Check(puzzle.Wall.PipeOut && puzzle.Wall.Sheet == SheetState.Away && puzzle.Line.Contains("sheet belongs here"), "without the sheet the stones only say what is missing; " + Text());
            At(door, 0, 1, door.TransformPoint(0, 1.2f, 0)); Steps(true, 2);
            Check(!puzzle.Escaped && puzzle.Line.Contains("needs the exit key"), "without the key the exit stays shut; " + Text());

            // The four other walls: the same line before, nothing after.
            Game(Seed(2)); var lines = new HashSet<string>();
            for (int i = 0; i < StonePuzzleDeal.Places; i++)
            {
                At(PlaceOf(i), 0.8f, 1.2f, PlaceOf(i).TransformPoint(0.4f, 1.4f, 0)); lines.Add(puzzle.Line);
                if (i == puzzle.Deal.Place) continue;
                Steps(true, FloorDraftPuzzle.SearchSeconds);
                Check(!puzzle.Wall.PipeOut && puzzle.Line == "Nothing here." && PlaceOf(i).GetComponentsInChildren<Renderer>().Length == 0, "nothing is in the wall of " + puzzle.PlaceNames[i] + "; " + Text());
                Steps(false, 3);
            }
            Check(lines.Count == 1 && !lines.Contains(""), "all five walls say the same: " + string.Join(" | ", lines));

            // A wrong stone.
            Ready(Seed(3)); var right = puzzle.Deal; int wrong = (right.Column + 3) % 8;
            Cut(wrong, right.Row);
            At(Place(), 0, 1.2f, OnSheet(right.Column, right.Row)); Steps(true, 4); Steps(false, Step);
            Check(!puzzle.Wall.IsCut(right.Column, right.Row) && puzzle.Line.Contains("One square at a time"), "a second square is not cut before the sheet is hung up; " + Text());
            HangUp(); Pull(wrong, right.Row);
            Check(puzzle.Cursed && Mathf.Abs((float)puzzle.CurseLeft - 20) < 0.05f && !puzzle.Wall.Solved && !Shows(Place().Find("Exit key")), "a wrong stone curses the hand for 20 s, not " + puzzle.CurseLeft);
            Check(!walker.MayShowMap, "a cursed hand cannot hold the map");
            At(Place(), 0, 1.2f, Edge()); Steps(true, 3); Steps(false, Step);
            Check(puzzle.Wall.Sheet == SheetState.Hanging && puzzle.Line == "Your hand is cursed.", "a cursed hand cannot take the sheet down; " + Text());
            Beside(paperMap.position, paperMap.position); Steps(true, Step); Steps(false, Step);
            var item = puzzle.Spots.First(Shows); int items = walker.ItemsFound;
            walker.PlaceAt(new Vector3(item.position.x, 0, item.position.z), 0); Steps(false, 0.1f);
            Check(!puzzle.HasMap && Shows(paperMap) && Shows(item) && walker.ItemsFound == items, "a cursed hand takes nothing");
            Check(walker.ToggleFlashlight() && walker.FlashlightOn && walker.ToggleFlashlight(), "the flashlight works with a cursed hand");
            var gate = walker.Gates.First(g => !g.LockedAtStart); var across = gate.Opening.size.x < gate.Opening.size.z ? Vector3.right : Vector3.forward;
            var front = new[] { 1f, -1f }.Select(s => gate.Opening.center + across * s).First(p => map.BodyPlaces().Contains(FloorOneMap.CellAt(p)));
            Stand(front, gate.Opening.center); double before = puzzle.Now; int lifted = 0;
            while (!gate.Open && lifted < 400) { walker.Step(new FloorDraftWalker.Controls { Use = true }, Step); lifted++; }
            Check(gate.Open && Mathf.Abs(lifted * Step - 3) < 0.05f && puzzle.Cursed, "a cursed survivor lifts a gate in 3.0 s, not " + lifted * Step);
            Steps(false, (float)puzzle.CurseLeft + Step);
            Check(!puzzle.Cursed && walker.MayShowMap, "the curse ends after 20 s");
            At(Place(), 0, 1.2f, Edge()); Steps(true, FloorDraftPuzzle.TakeDownSeconds); Steps(false, Step);
            Check(puzzle.Wall.Sheet == SheetState.OnFloor && puzzle.Wall.IsCut(wrong, right.Row), "the sheet comes down with its old hole; " + Text());
            Cut(right.Column, right.Row); HangUp(); Pull(right.Column, right.Row);
            Check(puzzle.Wall.Solved, "after the curse a second cut brings out the right stone; " + Text());

            // E let go or the view turned away halfway: the next hold starts from zero.
            Game(Seed(0)); At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0));
            Steps(true, 2.9f); Check(puzzle.Progress > 0.9f, "the bar is nearly full after 2.9 s: " + puzzle.Progress);
            Steps(false, Step); Steps(true, 2.9f);
            Check(!puzzle.Wall.PipeOut, "letting go of E starts the hold from zero");
            Aim(Place().TransformPoint(0, 1.5f, -5), true); Steps(true, Step); Aim(Place().TransformPoint(0, 1.5f, 0), true); Steps(true, 2.9f);
            Check(!puzzle.Wall.PipeOut, "looking away starts the hold from zero");
            Steps(true, 0.1f); Check(puzzle.Wall.PipeOut, "held for the whole time it works; " + Text());
            Ready(Seed(0)); At(Place(), 0, 1.2f, OnSheet(2, 3)); Steps(true, 2.9f); Aim(OnSheet(3, 3), true); Steps(true, 2.9f);
            Check(!puzzle.Wall.IsCut(2, 3) && !puzzle.Wall.IsCut(3, 3), "moving on to the next square starts the cut from zero");

            // The work shows while E is held (Bora 2026-12-20): the sheet unrolls, the knife goes around the square, the sheet is pulled up
            // the wall; let go, and it is as before.
            Transform Piece(string name) { var t = flat.Find(name) ?? flat.parent.Find("Scraps/" + name); Check(t != null, "the sheet has a piece called " + name); return t; }
            bool Flat() => flat.Cast<Transform>().Where(t => t.name.StartsWith("Square ") && t.gameObject.activeSelf).All(t => Vector3.Distance(t.position, OnSheet(t.name[7] - '0', t.name[9] - '0')) < 0.002f && Quaternion.Angle(t.rotation, flat.rotation) < 0.5f);
            Game(Seed(2)); TakeSheet(); Search(); At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, 0.5f);
            Check(puzzle.Wall.Sheet == SheetState.Away && Shows(Piece("Square 0 0")) && !Shows(Piece("Square 0 7")) && Shows(Piece("Unroll")), "halfway through laying down, the upper half of the sheet lies there and the rest is still rolled up; " + Text());
            Steps(false, 0.1f); Check(!Shows(flat) && puzzle.Carrying == Carried.Sheet, "let go, the sheet is back in the hand; " + Text());
            LayDown(); Check(Flat() && !Shows(Piece("Unroll")), "the whole sheet lies flat; " + Text());
            At(Place(), 0, 1.2f, OnSheet(2, 2)); Steps(true, 0.8f); float early = Enumerable.Range(0, 4).Where(k => Shows(Piece("Cut " + k))).Sum(k => Piece("Cut " + k).localScale.x); var knife = Piece("Knife").position;
            Steps(true, 1f); float late = Enumerable.Range(0, 4).Where(k => Shows(Piece("Cut " + k))).Sum(k => Piece("Cut " + k).localScale.x);
            Check(Shows(Piece("Knife")) && !Shows(Piece("Aim")) && early > 0.1f && late > early + 0.2f && Vector3.Distance(knife, Piece("Knife").position) > 0.1f, "the knife cuts along the square, without the green frame over it: " + early.ToString("0.00") + " m, then " + late.ToString("0.00") + " m");
            Steps(true, 1.1f); Check(Quaternion.Angle(Piece("Square 2 2").rotation, flat.rotation) > 15, "at the end the cut square lifts out");
            Steps(false, 0.1f); Check(!Shows(Piece("Knife")) && !Shows(Piece("Cut 0")) && Shows(Piece("Square 2 2")) && Flat() && !puzzle.Wall.IsCut(2, 2), "let go, the square is whole again");
            Cut(2, 2); Check(!Shows(Piece("Square 2 2")) && Shows(Piece("Scrap 0")) && !Shows(Piece("Knife")), "the cut square lies beside the sheet");
            At(Place(), 0, 1.2f, Edge()); Steps(true, 1.5f);
            float high = Piece("Column symbol 3").position.y, low = Piece("Square 3 7").position.y;
            Check(high > 0.6f && high < 2f && low < 0.05f && puzzle.Wall.Sheet == SheetState.OnFloor, "halfway through hanging, the top is on the wall (" + high.ToString("0.00") + " m) and the bottom still on the floor (" + low.ToString("0.00") + " m)");
            Aim(Place().TransformPoint(0, 1.4f, 0), true); Steps(true, 1.5f); Steps(false, Step);
            Check(puzzle.Wall.Sheet == SheetState.Hanging && Flat() && Shows(Piece("Pin 0")) && Shows(Piece("Pin 1")), "one may follow the rising sheet with the eyes; it hangs flat on two pins; " + Text());
            Steps(true, 0.9f); Check(puzzle.Wall.Sheet == SheetState.Hanging && Piece("Square 3 7").position.y < 0.3f && !Shows(Piece("Pin 0")) && Piece("Column symbol 3").position.y < 2.05f, "taking it down, the pins come out and the sheet slides down");
            Steps(false, 1.5f); Check(Flat() && Shows(Piece("Pin 0")), "let go, it hangs again");
            At(Place(), 0, 1.2f, Edge()); Steps(true, FloorDraftPuzzle.TakeDownSeconds); Steps(false, Step); Check(puzzle.Wall.Sheet == SheetState.OnFloor && Flat() && !Shows(Piece("Pin 0")), "down again it lies flat; " + Text());
            At(Place(), 0, 1.2f, Edge()); Steps(true, 1.5f); Steps(false, 1.5f); Check(Flat() && puzzle.Wall.Sheet == SheetState.OnFloor, "let go while hanging it up, the sheet slides back to the floor");
            At(Place(), 0, 1.2f, Edge()); Steps(true, 1.5f); Aim(Place().TransformPoint(0, 1.5f, -6), true); Steps(true, Step); Aim(Edge(), true); Steps(true, 1.6f);
            Check(puzzle.Wall.Sheet == SheetState.OnFloor, "turning the back to it starts the hanging from zero; " + Text());
            walker.Restart(false); Check(!Shows(flat), "a new game in the middle of hanging hides the sheet");

            // The fire: all eight papers by hand, from one place, in the time the design names.
            var fire = root.Find("Fire"); var colours = root.Find("Colours"); var glasses = root.Find("Glasses");
            Transform Paper(int s) => fire.Find("Paper " + s);
            var hand = puzzle.Root.Find("Hand");
            Vector3 Flames() => fire.TransformPoint(FloorDraftPuzzle.FireX, FloorDraftPuzzle.FireY, 0);
            void Grab(int s) { Aim(Paper(s).position); Steps(false, Step); Steps(true, Step); Steps(false, FloorDraftPuzzle.TakeSeconds + Step); }
            void PutIn() { Aim(Flames()); Steps(false, Step); Steps(true, FloorDraftPuzzle.PutSeconds); Steps(false, Step); }
            void Cool() { while (puzzle.HotLeft > 0) Steps(false, Step); }
            void Burn(int s) { Cool(); Grab(s); PutIn(); }
            bool InHand(int s) => puzzle.Carrying == Carried.Paper && puzzle.HeldPaper == s && Shows(Paper(s)) && Vector3.Distance(Paper(s).position, walker.Look.origin) < 0.8f && Vector3.Dot(Paper(s).position - walker.Look.origin, walker.Look.direction) > 0.2f;
            Game(11); At(fire, -0.2f, 1.2f, Paper(0).position); double start = puzzle.Now; var home = Enumerable.Range(0, 8).Select(s => Paper(s).position).ToArray(); int hots = 0;
            bool Home(int s) => Vector3.Distance(Paper(s).position, home[s]) < 0.001f;
            for (int s = 0; s < 8; s++)
            {
                Cool(); Grab(s); Check(InHand(s), "E takes paper " + s + " into the hand, where one sees it; " + Text());
                PutIn(); Check(puzzle.Carrying == Carried.None && puzzle.Fire.State(s, puzzle.Now) == PaperState.Burning && Paper(s).position.y < home[s].y - 0.4f, "paper " + s + " is put into the fire by hand; " + Text());
                if (puzzle.HotLeft > 0) hots++;
                Check(puzzle.HotLeft > 0 == (s % 2 == 1), "every second paper in a row makes the hand hot; paper " + s + ", " + puzzle.HotLeft);
            }
            double all = puzzle.Now - start; Check(all < 30 && hots == 4, "all eight papers without a pause take " + all.ToString("0.0") + " s"); Steps(false, 3);
            Check(Enumerable.Range(0, 8).All(s => puzzle.Fire.State(s, puzzle.Now) == (puzzle.Deal.Survives(s) ? PaperState.Survived : PaperState.Burned) && Shows(Paper(s)) == puzzle.Deal.Survives(s) && (!puzzle.Deal.Survives(s) || Home(s))), "four papers hang in their places again and four are gone");
            walker.Restart(false); Check(Enumerable.Range(0, 8).All(s => puzzle.Fire.State(s, puzzle.Now) == PaperState.Waiting && Shows(Paper(s)) && Home(s)) && puzzle.HotLeft == 0, "a new game brings all papers back and cools the hand");
            // The hand is in view with a paper, on its way back and while it is hot, and only then.
            At(fire, -0.2f, 1.2f, Paper(0).position); Steps(false, 1); Check(!Shows(hand), "an empty cool hand is not in view"); Grab(0); Check(Shows(hand), "the hand holds the paper"); PutIn(); Steps(false, 1); Check(!Shows(hand), "the hand comes back from the fire");
            Burn(1); Steps(false, 1); Check(puzzle.HotLeft > 0 && Shows(hand), "a hot hand stays in view"); Cool(); Steps(false, Step); Check(!Shows(hand), "cooled, it goes");
            Grab(2); walker.Restart(true); Steps(false, Step); Check(!Shows(hand) && Home(2), "the monster has no survivor's hand"); walker.Restart(false);
            At(fire, -0.2f, 1.2f, Paper(0).position); Grab(0); Aim(Flames()); Steps(true, 0.5f); puzzle.GoTo(FloorDraftPuzzle.Shortcut.Colours); Steps(false, Step);
            Check(InHand(0) && Vector3.Distance(hand.position, walker.Look.origin) < 0.8f, "a jump takes the hand along at once; " + Vector3.Distance(hand.position, walker.Look.origin)); walker.Restart(false);
            // A hot hand: no paper goes in, everything else works.
            At(fire, -0.2f, 1.2f, Paper(0).position); Burn(0); Burn(1); Grab(2); Aim(Flames()); Steps(true, 1);
            Check(InHand(2) && puzzle.Fire.State(2, puzzle.Now) == PaperState.Waiting && puzzle.Line.Contains("hand is hot"), "a hot hand takes a paper and does not put it in; " + Text());
            Steps(true, 4.5f); Check(puzzle.Fire.State(2, puzzle.Now) != PaperState.Waiting, "cooled, it goes in; " + Text()); Steps(false, 5);
            Grab(3); PutIn(); Steps(false, (float)HandHeat.WarmSeconds); Grab(4); PutIn(); Check(puzzle.HotLeft == 0, "with a pause the hand does not get hot");
            // The way of one paper: towards the fire, back into the hand, changed, put down, taken again, carried away.
            walker.Restart(false); At(fire, -0.2f, 1.2f, Paper(2).position); Grab(2); Aim(Flames()); var inHand = Paper(2).position; Steps(true, 0.5f);
            Check(Vector3.Distance(Paper(2).position, Flames()) < Vector3.Distance(inHand, Flames()) - 0.2f, "the hand moves the paper towards the fire while E is held"); Steps(false, 1); Check(InHand(2) && puzzle.HotLeft == 0, "let go, the paper is in the hand again; " + Text());
            Grab(3); Check(InHand(3) && Home(2), "another paper from the wall: the first hangs in its place again; " + Text());
            walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); Steps(false, Step); Check(puzzle.Carrying == Carried.None && Shows(Paper(3)) && Paper(3).position.y < 0.1f, "G lays the paper on the floor; " + Text());
            Aim(Paper(3).position + walker.transform.forward * 0.02f); Steps(false, Step); Steps(true, Step); Steps(false, FloorDraftPuzzle.TakeSeconds + Step); Check(InHand(3), "it is taken up again; " + Text());
            puzzle.GoTo(FloorDraftPuzzle.Shortcut.Glasses); Steps(false, Step); var glassesAt = glasses.position; Steps(true, Step); Steps(false, Step);
            Check(puzzle.Carrying == Carried.Glasses && Vector3.Distance(Paper(3).position, glassesAt) < 0.1f, "taking the glasses leaves the paper in their place; " + Text());
            At(fire, -0.2f, 1.2f, Paper(5).position); Aim(Flames()); Steps(true, 2); Check(puzzle.Carrying == Carried.Glasses && puzzle.Line.Contains("paper"), "glasses do not go into the fire; " + Text()); Steps(false, Step);
            Grab(5); Check(InHand(5) && Shows(glasses) && Mathf.Abs(glasses.position.y) < 0.05f && fire.InverseTransformPoint(glasses.position).x > 0.6f, "the glasses stand beside the hearth, not in the fire; " + Text());
            walker.Restart(false); Check(Enumerable.Range(0, 8).All(Home) && puzzle.Carrying == Carried.None, "a new game with a paper in the hand and one on the floor hangs all in their places");
            Ready(Seed(3)); int bad = (puzzle.Deal.Column + 3) % 8; Cut(bad, puzzle.Deal.Row); HangUp();
            At(fire, -0.2f, 1.2f, Paper(0).position); Grab(0); At(Place(), 0, 1.2f, OnSheet(bad, puzzle.Deal.Row)); Steps(true, FloorDraftPuzzle.PullSeconds); Steps(false, Step);
            At(fire, -0.2f, 1.2f, Flames()); Steps(false, 3); Steps(true, 2); Check(puzzle.Cursed && InHand(0) && puzzle.Fire.State(0, puzzle.Now) == PaperState.Waiting && puzzle.Line == "Your hand is cursed.", "a cursed hand puts no paper into the fire; " + Text());

            // The trail of the cursed hand: a mark for every metre, each for 10 s.
            void Run(float seconds, bool back) { for (int i = 0, n = Mathf.RoundToInt(seconds / Step); i < n; i++) walker.Step(new FloorDraftWalker.Controls { Axes = new Vector2(0, back ? -1 : 1) }, Step); }
            int Marks() => root.Find("Trail").Cast<Transform>().Count(Shows);
            Ready(Seed(3)); Cut(bad, puzzle.Deal.Row); HangUp(); Pull(bad, puzzle.Deal.Row);
            var lane = map.PlacesBesideGates().Select(c => FloorOneMap.Centre(c)).First(c => walker.AreaAt(c) == "Offices" && Enumerable.Range(0, 13).All(k => map.BodyPlaces().Contains(FloorOneMap.CellAt(c + Vector3.forward * k * 0.5f))));
            Stand(lane, lane + Vector3.forward * 5 + Vector3.up * 1.6f); Steps(false, 0.5f);
            int none = puzzle.TrailMarks; Steps(false, 2); Check(puzzle.TrailMarks == none, "standing still leaves no marks: " + none + ", then " + puzzle.TrailMarks);
            float from = walker.Metres; while (walker.Metres - from < 5) Run(Step, false); while (walker.Metres - from < 10) Run(Step, true);
            Steps(false, Step); int made = puzzle.TrailMarks; Check(made - none >= 9 && made - none <= 11 && Marks() == made, "10 m leave 10 marks, not " + (made - none) + " (" + Marks() + " drawn)");
            Check(root.Find("Trail").Cast<Transform>().Where(Shows).All(t => t.position.y > 0 && t.position.y < 0.05f), "the marks lie on the floor");
            puzzle.ShowTrail = false; Steps(false, Step); Check(Marks() == 0 && puzzle.TrailMarks == made, "T hides the marks, and they still count"); puzzle.ShowTrail = true; Steps(false, Step);
            Steps(false, 10.1f); Check(puzzle.TrailMarks == 0 && Marks() == 0, "each mark is gone after 10 s; " + puzzle.TrailMarks);
            Steps(false, (float)puzzle.CurseLeft + Step); from = walker.Metres; while (walker.Metres - from < 3) Run(Step, false); Check(puzzle.TrailMarks == 0, "after the curse there are no new marks");
            Ready(Seed(3)); Cut(bad, puzzle.Deal.Row); HangUp(); Pull(bad, puzzle.Deal.Row); Stand(lane, lane + Vector3.forward * 5); from = walker.Metres; while (walker.Metres - from < 3) Run(Step, false);
            Check(puzzle.TrailMarks >= 2, "the trail starts again"); walker.Restart(false); Check(puzzle.TrailMarks == 0 && Marks() == 0, "a new game removes the trail");

            // The glasses and the colours.
            void TakeGlasses() { Beside(glasses.position, glasses.position + Vector3.up * 0.2f); Steps(true, Step); Steps(false, Step); }
            SymbolColour Drawn(int slot)
            {
                var look = colours.Find("Symbol " + slot).GetComponent<Renderer>().sharedMaterial;
                return look == puzzle.WallRed ? SymbolColour.Red : look == puzzle.WallBlue ? SymbolColour.Blue : SymbolColour.White;
            }
            int Sign(Transform t, Mesh[] all) => Array.IndexOf(all, t.GetComponent<MeshFilter>().sharedMesh);
            bool AllWhite() => Enumerable.Range(0, 8).All(k => Drawn(k) == SymbolColour.White && puzzle.Seen(k) == SymbolColour.White);
            Game(5); Check(AllWhite() && Enumerable.Range(0, 8).Select(k => Sign(colours.Find("Symbol " + k), puzzle.WallSymbols)).OrderBy(x => x).SequenceEqual(Enumerable.Range(0, 8)), "without the glasses the wall shows all eight symbols in white");
            Check(Shows(glasses) && Vector3.Distance(glasses.position, roll.position) > 1, "the glasses lie in another place than the sheet");
            Check(new[] { puzzle.WallWhite, puzzle.WallRed, puzzle.WallBlue, puzzle.PaperWaiting, puzzle.PaperBurning, puzzle.PaperGlowing, puzzle.Red, puzzle.Blue }.All(m => m.IsKeywordEnabled("_EMISSION")), "every colour of the puzzle glows, also the ones nobody has seen yet");
            TakeGlasses(); Check(puzzle.Carrying == Carried.Glasses && !Shows(glasses), "E takes the glasses; " + Text());
            Check(Enumerable.Range(0, 8).All(k => Drawn(k) == puzzle.Deal.Colour(Sign(colours.Find("Symbol " + k), puzzle.WallSymbols)) && puzzle.Seen(k) == puzzle.Deal.Colour(k)) &&
                Enumerable.Range(0, 8).Count(k => Drawn(k) == SymbolColour.Red) == 3 && Enumerable.Range(0, 8).Count(k => Drawn(k) == SymbolColour.Blue) == 3, "with the glasses three are red, three blue and two white");
            walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); Steps(false, Step); Check(AllWhite() && Shows(glasses), "without them everything is white again");
            TakeSheet(); var lay = glasses.position; TakeGlasses();
            Check(puzzle.Carrying == Carried.Glasses && Shows(roll) && Vector3.Distance(roll.position, lay) < 0.05f, "taking the glasses leaves the sheet in their place; " + Text());

            // The whole puzzle from what can be seen: the papers, the wall through the glasses and the edges of the sheet.
            foreach (int seed in new[] { 21, 22, 23, 24, 25 })
            {
                Game(seed); At(fire, -0.2f, 1.2f, Paper(0).position);
                for (int s = 0; s < 8; s++) { Burn(s); Steps(false, 3); }
                Steps(false, 1); var alive = Enumerable.Range(0, 8).Where(s => Shows(Paper(s))).ToList();
                TakeGlasses(); At(colours, 0, 1.4f, colours.TransformPoint(0, 1.5f, 0));
                var seen = Enumerable.Range(0, 8).ToDictionary(k => Sign(colours.Find("Symbol " + k), puzzle.WallSymbols), Drawn);
                var rights = alive.Where(s => seen[s] != SymbolColour.White).ToList();
                Beside(paperMap.position, paperMap.position); Steps(true, Step); Steps(false, Step); puzzle.Mark(out var marked); int found = Enumerable.Range(0, 5).OrderBy(i => Vector3.Distance(PlaceOf(i).position, marked)).First();
                TakeSheet(); At(PlaceOf(found), 0, 1, PlaceOf(found).TransformPoint(0, 1.5f, 0)); Steps(true, FloorDraftPuzzle.SearchSeconds); Steps(false, Step);
                Check(alive.Count == 4 && rights.Count == 2 && puzzle.Wall.PipeOut, "seed " + seed + ": the clues leave one red and one blue symbol, and the map shows the wall; " + Text());
                At(PlaceOf(found), 0, 1, PlaceOf(found).TransformPoint(0, 1.5f, 0)); Steps(true, FloorDraftPuzzle.LayDownSeconds); Steps(false, Step);
                int On(string strip) { var look = flat.Find(strip + " 0").GetComponent<Renderer>().sharedMaterial == puzzle.Red ? SymbolColour.Red : SymbolColour.Blue; return Enumerable.Range(0, 8).First(i => Sign(flat.Find(strip + " " + i), puzzle.Symbols) == rights.First(s => seen[s] == look)); }
                Check(puzzle.Wall.Sheet == SheetState.OnFloor, "seed " + seed + ": the sheet lies at the stones; " + Text());
                if (rights.Count != 2 || puzzle.Wall.Sheet != SheetState.OnFloor) continue;
                int c = On("Column symbol"), r = On("Row symbol"); Cut(c, r); HangUp(); Pull(c, r); Aim(OnSheet(c, r)); Steps(true, Step); Steps(false, Step);
                At(door, 0, 1, door.TransformPoint(0, 1.2f, 0)); Steps(true, FloorDraftPuzzle.ExitSeconds); Check(puzzle.Escaped, "seed " + seed + ": the clues alone lead out; " + Text());
            }

            // E held on: one action, then nothing until it is let go.
            Game(Seed(4)); TakeSheet(); At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, 10);
            Check(puzzle.Wall.PipeOut && puzzle.Carrying == Carried.Sheet && puzzle.Wall.Sheet == SheetState.Away, "E held for 10 s searches and does not lay the sheet down as well; " + Text());
            Steps(false, Step); walker.Step(new FloorDraftWalker.Controls { Use = true }, 5);
            Check(puzzle.Wall.Sheet == SheetState.OnFloor && !puzzle.Wall.AnyHole, "one long frame does one action; " + Text());

            // Found by the review: G during a hold, E already held when a thing comes into view, the key far from its wall, P in a new game.
            var flaws = new List<string>(); void Expect(bool ok, string why) { if (!ok) flaws.Add(why); }
            Game(Seed(2)); TakeSheet(); Search(); At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, 0.5f);
            walker.Step(new FloorDraftWalker.Controls { Use = true, PutDown = true }, Step); Steps(true, 1.5f);
            Expect(puzzle.Wall.Sheet == SheetState.Away && puzzle.Carrying == Carried.None && Shows(roll) && !Shows(flat), "G while the sheet is laid down puts down the one sheet; " + Text()); Steps(false, Step);
            Game(Seed(2)); Beside(roll.position, roll.position + Vector3.up * 3); Steps(true, 0.1f); Aim(roll.position + Vector3.up * 0.4f, true); Steps(true, 0.2f);
            Expect(puzzle.Carrying == Carried.None, "a thing that comes into view while E is held is not taken; " + Text()); Steps(false, Step); Steps(true, Step); Steps(false, Step);
            Expect(puzzle.Carrying == Carried.Sheet, "pressed anew it is taken; " + Text());
            var sheetLook = Piece("Square 0 0").GetComponent<Renderer>().sharedMaterials[0]; float Glows() => sheetLook.GetColor("_EmissionColor").maxColorComponent;
            foreach (int i in new[] { 2, 4 })
            {
                Game(Seed(i)); TakeSheet(); At(PlaceOf(i), 0, 1, PlaceOf(i).position); walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step);
                Expect(Glows() > 0 == (i == 2), "put down in " + puzzle.PlaceNames[i] + " the sheet has the light of the room: " + Glows()); TakeSheet(); Search(); LayDown();
                Expect(Glows() > 0 == (i == 2), "laid down in " + puzzle.PlaceNames[i] + " the sheet has the light of the room: " + Glows());
            }
            int blocksUsed = 0;
            for (int i = 0; i < 5; i++)
            {
                // The key is taken to a place behind the plane of its wall and on a height, and changed there for the glasses.
                Ready(Seed(i)); Cut(puzzle.Deal.Column, puzzle.Deal.Row); HangUp(); Pull(puzzle.Deal.Column, puzzle.Deal.Row); Aim(Place().Find("Exit key").position); Steps(true, Step); Steps(false, Step);
                var block = map.solids.Where(b => !b.full && b.h > 0.3f && b.h < 1.05f && Mathf.Min(b.r[2] - b.r[0], b.r[3] - b.r[1]) >= 0.9f && Place().InverseTransformPoint(new Vector3((b.r[0] + b.r[2]) / 2, 0, (b.r[1] + b.r[3]) / 2)).z > 1).FirstOrDefault();
                if (block != null) {
                blocksUsed++; var top = new Vector3((block.r[0] + block.r[2]) / 2, block.h + 0.1f, (block.r[1] + block.r[3]) / 2);
                walker.PlaceAt(top, 0); Steps(false, 0.3f); walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); var lies = Place().Find("Exit key").position;
                TakeGlasses(); walker.PlaceAt(top, 0); Steps(false, 0.3f); Aim(lies + walker.transform.forward * 0.02f); Steps(false, Step); Steps(true, Step); Steps(false, Step);
                Expect(puzzle.Carrying == Carried.ExitKey && Vector3.Distance(glasses.position, lies) < 0.1f, "changed for the key on a block, the glasses lie where the key was (wall " + i + "): " + glasses.position + ", not " + lies + "; " + Text());
                }
                // Changed at the hole, they stand clear of the stone.
                Ready(Seed(i)); Cut(puzzle.Deal.Column, puzzle.Deal.Row); HangUp(); Pull(puzzle.Deal.Column, puzzle.Deal.Row); TakeGlasses(); At(Place(), 0, 1.2f, Place().Find("Exit key").position); Steps(true, Step); Steps(false, Step);
                Expect(puzzle.Carrying == Carried.ExitKey && Shows(glasses) && Vector3.Distance(glasses.position, Place().Find("Stone").position) > 0.4f && Mathf.Abs(Place().InverseTransformPoint(glasses.position).x) < 1.3f, "changed at the hole, the glasses stand beside the stone (wall " + i + "); " + Text());
            }
            puzzle.ShowAnswer = true; walker.Restart(false); Expect(!puzzle.ShowAnswer, "a new game hides the answer");
            Expect(blocksUsed >= 2, "a block behind at least two walls, not " + blocksUsed);
            Check(flaws.Count == 0, string.Join(" || ", flaws));

            // The jump keys 3 to 0 (Bora 2026-12-20): in front of the thing, looking at it, with room for the body, wherever the game dealt it.
            flaws.Clear(); var spotsSeen = new HashSet<int>(); var own = walker.GetComponent<CharacterController>();
            bool Free() { var f = walker.transform.position; return Physics.OverlapCapsule(f + Vector3.up * 0.45f, f + Vector3.up * 1.6f, 0.34f, ~0, QueryTriggerInteraction.Ignore).All(x => x == own); }
            void Jump(FloorDraftPuzzle.Shortcut to, string line, string what)
            {
                bool went = puzzle.GoTo(to); var landed = walker.transform.position; Steps(false, 0.2f);
                Expect(went && Free() && Vector3.Distance(landed, walker.transform.position) < 0.15f && puzzle.Line.Contains(line), what + " " + to + ": " + landed + " then " + walker.transform.position + "; " + Text());
            }
            for (int seed = 1; seed <= 60; seed++)
            {
                Game(seed); spotsSeen.Add(puzzle.Deal.SheetSpot); spotsSeen.Add(puzzle.Deal.GlassesSpot); string what = "seed " + seed;
                Jump(FloorDraftPuzzle.Shortcut.Fire, "take this paper", what); Jump(FloorDraftPuzzle.Shortcut.Colours, "", what); Expect(walker.AreaAt(walker.transform.position) == "Station 1", what + ": the colour room");
                Jump(FloorDraftPuzzle.Shortcut.Stones, "search the wall", what); Expect(Vector3.Distance(walker.transform.position, Place().position) < 1.6f, what + ": at the right wall");
                Jump(FloorDraftPuzzle.Shortcut.Sheet, "take the rolled sheet", what); Jump(FloorDraftPuzzle.Shortcut.Glasses, "take the glasses", what);
                Jump(FloorDraftPuzzle.Shortcut.PaperMap, "take the paper map", what); Jump(FloorDraftPuzzle.Shortcut.Exit, "The exit door", what); Jump(FloorDraftPuzzle.Shortcut.Start, "", what);
            }
            Expect(spotsSeen.Count == 15, "the jumps were tried at all 15 item places, not " + spotsSeen.Count);
            Game(Seed(2)); puzzle.GoTo(FloorDraftPuzzle.Shortcut.Sheet); Steps(false, Step); Steps(true, Step); Steps(false, Step); var stays = walker.transform.position;
            Expect(puzzle.Carrying == Carried.Sheet && !puzzle.GoTo(FloorDraftPuzzle.Shortcut.Sheet) && walker.transform.position == stays, "there is no jump to what one carries; " + Text());
            puzzle.GoTo(FloorDraftPuzzle.Shortcut.Stones); Steps(false, Step); Expect(puzzle.Carrying == Carried.Sheet, "a jump keeps what one carries"); Steps(true, 2);
            puzzle.GoTo(FloorDraftPuzzle.Shortcut.Glasses); Steps(true, 3); Expect(!puzzle.Wall.PipeOut && puzzle.Carrying == Carried.Sheet, "a jump with E held ends the work and takes nothing; " + Text()); Steps(false, Step);
            puzzle.GoTo(FloorDraftPuzzle.Shortcut.Stones); Steps(false, Step); Steps(true, 3); Steps(false, Step); Steps(true, 1); Steps(false, Step); Expect(puzzle.Wall.Sheet == SheetState.OnFloor, "two jumps and E bring the sheet to the stones; " + Text());
            puzzle.GoTo(FloorDraftPuzzle.Shortcut.Start); puzzle.GoTo(FloorDraftPuzzle.Shortcut.Sheet); Expect(Vector3.Distance(walker.transform.position, Place().position) < 1.6f, "the sheet at the stones is reached there");
            walker.Restart(false); Stand(front, gate.Opening.center); Steps(true, 0.8f); puzzle.GoTo(FloorDraftPuzzle.Shortcut.Exit); Steps(true, 1); Expect(!gate.Open && puzzle.Line.Contains("exit door"), "a jump in the middle of a lift lets the gate go; " + Text()); Steps(false, Step);
            Check(flaws.Count == 0, flaws.Count + " faults of the jump keys: " + string.Join(" || ", flaws.Take(12)));

            // 1 in the middle of everything.
            Ready(Seed(1)); Cut((puzzle.Deal.Column + 1) % 8, 0); HangUp(); Pull((puzzle.Deal.Column + 1) % 8, 0);
            Check(puzzle.Cursed && puzzle.Wall.Sheet == SheetState.Hanging, "the sheet hangs and the hand is cursed; " + Text());
            walker.Restart(false);
            bool Clean() => !puzzle.Cursed && puzzle.Carrying == Carried.None && !puzzle.Wall.PipeOut && puzzle.Wall.Sheet == SheetState.Away && !puzzle.HasMap && !puzzle.Escaped && !Shows(flat) && Shows(roll) && Shows(paperMap) &&
                Enumerable.Range(0, 5).All(i => PlaceOf(i).GetComponentsInChildren<Renderer>().Length == 0) && Shows(door.Find("Panel")) && !Shows(door.Find("Dark")) && puzzle.Spots.Count(Shows) == 13 && walker.ItemsFound == 0 && walker.MayShowMap;
            Check(Clean(), "a new game after a wrong stone starts clean; " + Text());
            Ready(Seed(1)); Cut(puzzle.Deal.Column, puzzle.Deal.Row); HangUp(); Pull(puzzle.Deal.Column, puzzle.Deal.Row); Aim(Place().Find("Exit key").position); Steps(true, Step); Steps(false, Step);
            Check(puzzle.Carrying == Carried.ExitKey, "the exit key is in the hand; " + Text());
            walker.Restart(false); Check(Clean(), "a new game with the key in the hand starts clean; " + Text());
            Game(Seed(1)); TakeSheet(); walker.Restart(false); Check(Clean(), "a new game with the sheet in the hand starts clean; " + Text());
            var sheets = new HashSet<Vector3>(); for (int i = 0; i < 12; i++) { walker.Restart(false); sheets.Add(roll.position); }
            Check(sheets.Count > 3, "every new game deals anew (" + sheets.Count + " places of the sheet in 12 games)");

            // From the other side of a wall nothing works.
            Game(Seed(2));
            for (int i = 0; i < StonePuzzleDeal.Places; i++)
            {
                Stand(PlaceOf(i).TransformPoint(0, 0, 1.2f), PlaceOf(i).TransformPoint(0, 1.4f, 0)); Steps(true, 3.5f);
                Check(!puzzle.Wall.PipeOut && puzzle.Line == "", "behind the wall of " + puzzle.PlaceNames[i] + " there is nothing to search; " + Text());
                Steps(false, Step);
            }
            TakeSheet(); Stand(PlaceOf(0).TransformPoint(0, 0, -0.6f), PlaceOf(0).position); walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step);
            Stand(PlaceOf(0).TransformPoint(0, 0, 0.75f), roll.position + Vector3.up * 0.4f); Steps(true, 0.2f);
            Check(puzzle.Carrying == Carried.None && puzzle.Line == "", "nothing is taken through a wall; " + Text());

            // Put down anywhere, taken again: in a gate's opening, against a wall, on a desk; and the change of two things.
            void Again(string where)
            {
                walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step);
                Check(puzzle.Carrying == Carried.None && Shows(roll), "G puts the sheet down " + where + "; " + Text());
                Aim(roll.position + Vector3.up * 0.4f + walker.transform.forward * 0.02f); Steps(false, Step); Steps(true, Step); Steps(false, Step);
                Check(puzzle.Carrying == Carried.Sheet, "the sheet put down " + where + " is taken again; " + Text());
            }
            Game(Seed(2)); TakeSheet();
            Stand(front, gate.Opening.center); Steps(true, FloorDraftWalker.LatchSeconds); Steps(false, Step);
            Check(gate.Open, "the gate is open"); Stand(gate.Opening.center, gate.Opening.center + across * 3); Again("under an open gate");
            At(PlaceOf(0), 0, 0.44f, PlaceOf(0).TransformPoint(0, 1.5f, 0)); Again("against a wall");
            var desk = map.solids.First(b => !b.full && b.h < 0.95f && map.RoomAt(FloorOneMap.CellAt(new Vector3(b.r[0] + 0.25f, 0, b.r[1] + 0.25f))).n == "Offices");
            walker.PlaceAt(new Vector3((desk.r[0] + desk.r[2]) / 2, desk.h + 0.1f, (desk.r[1] + desk.r[3]) / 2), 0); Steps(false, 0.3f); Again("on a desk");
            walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step);
            Check(Mathf.Abs(roll.position.y - desk.h) < 0.02f, "on a desk the sheet stands on the desk, not at " + roll.position.y);
            Check(!puzzle.PutDown(), "empty hands put nothing down");
            Ready(Seed(1)); Cut(puzzle.Deal.Column, puzzle.Deal.Row); HangUp(); Pull(puzzle.Deal.Column, puzzle.Deal.Row); Aim(Place().Find("Exit key").position); Steps(true, Step); Steps(false, Step);
            walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); var dropped = Place().Find("Exit key");
            Aim(dropped.position + walker.transform.forward * 0.02f); Steps(false, Step); Steps(true, Step); Steps(false, Step);
            Check(puzzle.Carrying == Carried.ExitKey, "the key put down on the floor is taken again; " + Text());

            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) { Pictures(); Work(); Rooms(); }

            // What a survivor sees at a lit and at a dark stone place, the rolled sheet on the map and the exit door.
            void Pictures()
            {
                var eye = walker.Eye; System.IO.Directory.CreateDirectory(FloorOneDraftViews.Folder);
                Object.DestroyImmediate(FloorOneDraftViews.Render(eye, 64, 64));
                var shots = new List<Texture2D>();
                void Shoot(bool torch = false)
                {
                    if (walker.FlashlightOn != torch) walker.ToggleFlashlight();
                    eye.transform.SetPositionAndRotation(walker.Look.origin, Quaternion.LookRotation(walker.Look.direction));
                    shots.Add(FloorOneDraftViews.Render(eye, 800, 450));
                }
                foreach (int i in new[] { 2, 4 })
                {
                    bool torch = i == 4; var d = StonePuzzleDeal.Create(Seed(i), 15);
                    Game(Seed(i)); At(Place(), 0.3f, 2.9f, Place().TransformPoint(0, 1.3f, 0)); Shoot(torch);
                    Ready(Seed(i)); At(Place(), 0.3f, 2.9f, Place().TransformPoint(0, 1f, 0)); Shoot(torch);
                    At(Place(), 0, 1.2f, OnSheet(4, 4)); Shoot(torch);
                    // Straight at a row symbol and at the paper: neither is burnt to white, and red and blue stay red and blue.
                    foreach (string sign in new[] { "Row symbol 3", "Column symbol 4", "Square 4 4" })
                    {
                        At(Place(), 0, 1.5f, flat.Find(sign).position); Shoot(torch);
                        var shot = shots[shots.Count - 1]; shots.RemoveAt(shots.Count - 1);
                        var pixels = shot.GetPixels(388, 213, 24, 24);   // one symbol, without the bare floor beside the sheet
                        Object.DestroyImmediate(shot);
                        float white = pixels.Count(x => x.r > 0.97f && x.g > 0.97f && x.b > 0.97f) / (float)pixels.Length;
                        float red = pixels.Max(x => x.r - x.b), blue = pixels.Max(x => x.b - x.r);
                        Check(white < 0.02f, sign + " at " + puzzle.PlaceNames[i] + " is not burnt to white: " + white.ToString("0.00") + " of the middle of the view");
                        if (sign.Contains("symbol")) Check(sign.StartsWith("Row") == d.RedIsColumns ? blue > 0.25f && blue > red : red > 0.25f && red > blue, sign + " at " + puzzle.PlaceNames[i] + " shows its colour: red " + red.ToString("0.00") + ", blue " + blue.ToString("0.00"));
                    }
                    Cut(d.Column, d.Row); HangUp(); At(Place(), 0, 1.5f, OnSheet(3, 3)); Shoot(torch);
                    Pull(d.Column, d.Row); At(Place(), 0, 1.5f, OnSheet(3, 4)); Shoot(torch);
                }
                Game(Seed(2)); Beside(roll.position, roll.position + Vector3.up * 0.4f); Shoot();
                At(door, 0.4f, 2.3f, door.TransformPoint(0, 1.3f, 0)); Shoot();
                var joined = new Texture2D(1600, 450 * 6, TextureFormat.RGB24, false);
                for (int k = 0; k < shots.Count; k++) { joined.SetPixels(k % 2 * 800, (5 - k / 2) * 450, 800, 450, shots[k].GetPixels()); Object.DestroyImmediate(shots[k]); }
                joined.Apply(); FloorOneDraftViews.Save(joined, FloorOneDraftViews.Folder + "/stone-place.jpg");
            }

            // The work of the hands in pictures: laying down, cutting, hanging up and taking down.
            void Work()
            {
                var eye = walker.Eye; var shots = new List<Texture2D>();
                if (walker.FlashlightOn) walker.ToggleFlashlight();
                void Shoot() { eye.transform.SetPositionAndRotation(walker.Look.origin, Quaternion.LookRotation(walker.Look.direction)); shots.Add(FloorOneDraftViews.Render(eye, 800, 450)); }
                Game(Seed(2)); TakeSheet(); Search(); At(Place(), 0, 2.4f, Place().TransformPoint(0, 1.5f, 0));
                At(Place(), 0.3f, 1.4f, Place().TransformPoint(0, 1f, 0)); Steps(true, 0.5f); Aim(Place().TransformPoint(0, 0, -0.8f), true); Shoot();
                Steps(true, 1); Steps(false, Step); At(Place(), 0, 1.2f, OnSheet(2, 2)); Steps(true, 0.9f); Shoot(); Steps(true, 1.1f); Shoot(); Steps(true, 0.8f); Shoot(); Steps(true, 0.4f); Steps(false, 0.5f);
                At(Place(), 0.3f, 2.4f, Edge()); foreach (float part in new[] { 0.7f, 0.8f, 0.7f, 0.6f }) { Steps(true, part); Aim(Place().TransformPoint(0, 0.9f, 0), true); Shoot(); }
                var joined = new Texture2D(1600, 450 * 4, TextureFormat.RGB24, false);
                for (int k = 0; k < shots.Count; k++) { joined.SetPixels(k % 2 * 800, (3 - k / 2) * 450, 800, 450, shots[k].GetPixels()); Object.DestroyImmediate(shots[k]); }
                joined.Apply(); FloorOneDraftViews.Save(joined, FloorOneDraftViews.Folder + "/stone-work.jpg");
            }

            // The fire before, during and after; the wall of symbols without and with the glasses; the glasses; the trail in the dark.
            void Rooms()
            {
                var eye = walker.Eye; var shots = new List<Texture2D>();
                void Shoot() { eye.transform.SetPositionAndRotation(walker.Look.origin, Quaternion.LookRotation(walker.Look.direction)); shots.Add(FloorOneDraftViews.Render(eye, 800, 450)); }
                if (walker.FlashlightOn) walker.ToggleFlashlight();
                Game(21); At(fire, 0, 1.55f, fire.TransformPoint(0, 1.15f, 0)); Steps(false, 0.5f); Shoot();
                At(fire, -0.2f, 1.2f, Paper(0).position); Grab(0); Aim(fire.TransformPoint(0, 1f, 0)); Steps(false, Step); Shoot(); Aim(Flames()); Steps(true, 0.4f); Shoot(); Steps(true, 0.3f); Steps(false, 0.8f); Shoot(); Steps(false, 2);
                for (int s = 1; s < 8; s++)
                {
                    Burn(s);
                    if (s == 1)
                    {
                        Steps(false, 0.7f); Check(puzzle.HotLeft > 0 && Shows(hand), "the hot hand is in view"); Shoot();
                        var seen = shots[shots.Count - 1].GetPixels(400, 0, 400, 225); int red = seen.Count(x => x.r > 0.5f && x.g < 0.25f && x.b < 0.2f); Check(red > 1500, "the hot hand is red: " + red + " points");
                    }
                    Steps(false, 3);
                }
                Steps(false, 1); At(fire, 0, 1.55f, fire.TransformPoint(0, 1.15f, 0)); Shoot();
                At(colours, 0, 1.6f, colours.TransformPoint(0, 1.45f, 0)); Shoot(); TakeGlasses(); At(colours, 0, 1.6f, colours.TransformPoint(0, 1.45f, 0)); Shoot();
                var wall = shots[shots.Count - 1].GetPixels(); int reds = wall.Count(x => x.r - x.b > 0.4f), blues = wall.Count(x => x.b - x.r > 0.3f), whites = wall.Count(x => Mathf.Min(x.r, x.g, x.b) > 0.8f);
                Check(reds > 1000 && blues > 1000 && whites > 600, "through the glasses the wall shows red, blue and white: " + reds + ", " + blues + ", " + whites + " points");
                walker.Step(new FloorDraftWalker.Controls { PutDown = true }, Step); Beside(glasses.position, glasses.position + Vector3.up * 0.2f); Shoot();
                Ready(Seed(3)); Cut((puzzle.Deal.Column + 3) % 8, puzzle.Deal.Row); HangUp(); Pull((puzzle.Deal.Column + 3) % 8, puzzle.Deal.Row);
                var dark = map.BodyPlaces().Select(q => FloorOneMap.Centre(q)).First(q => walker.AreaAt(q) == "Dark Ward" && Enumerable.Range(0, 13).All(k => map.BodyPlaces().Contains(FloorOneMap.CellAt(q + Vector3.forward * k * 0.5f))));
                Stand(dark, dark + Vector3.forward * 5 + Vector3.up * 1.6f); while (Vector3.Distance(walker.transform.position, dark) < 5.5f) Run(Step, false); Aim(dark + Vector3.up * 0.2f); Steps(false, Step); Shoot();
                var joined = new Texture2D(1600, 450 * 5, TextureFormat.RGB24, false);
                for (int k = 0; k < shots.Count; k++) { joined.SetPixels(k % 2 * 800, (4 - k / 2) * 450, 800, 450, shots[k].GetPixels()); Object.DestroyImmediate(shots[k]); }
                joined.Apply(); FloorOneDraftViews.Save(joined, FloorOneDraftViews.Folder + "/stone-rooms.jpg");
            }

            // The monster sees no line and changes nothing.
            Game(Seed(2), true); At(Place(), 0, 1, Place().TransformPoint(0, 1.5f, 0)); Steps(true, 4);
            Check(puzzle.Line == "" && !puzzle.Wall.PipeOut && !puzzle.Mark(out _), "the monster cannot search; " + Text());
            Beside(roll.position, roll.position + Vector3.up * 0.4f); Steps(true, Step);
            Check(puzzle.Line == "" && puzzle.Carrying == Carried.None && Shows(roll), "the monster cannot take the sheet; " + Text());
            walker.Restart(false);
        }
    }
}
