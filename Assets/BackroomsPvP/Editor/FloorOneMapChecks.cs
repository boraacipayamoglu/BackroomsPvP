using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Checks of the new Floor 1 drawing reader: a small example counted by hand, then the whole drawing.
    // Not part of the room build; the test floor is a draft.
    public static class FloorOneMapChecks
    {
        // Two rooms joined by a passage, with one block. Counted by hand.
        // Ceilings 3.6 m, the block 2.4 m.
        private const string Sample = @"{""rooms"":[{""n"":""A"",""r"":[0,0,4,4],""color"":""#808080"",""light"":""normal"",""h"":3.6},
 {""n"":""Passage"",""r"":[4,1,7,3.5],""color"":""#808080"",""light"":""normal"",""h"":3.6},{""n"":""B"",""r"":[7,0,10,3],""color"":""#808080"",""light"":""normal"",""h"":3.6}],
 ""solids"":[{""r"":[1,1,2,2],""full"":false,""h"":2.4}],""mesh"":[],""items"":[],""landmarks"":[],""doors"":[],""gates"":[],""picture"":[]}";

        // The ceilings Bora chose (2026-12-18); every other area, road, nook and station: 3.6 m.
        internal static readonly Dictionary<string, float> Ceilings = new Dictionary<string, float>
        {
            ["Boiler Plant"] = 5.4f, ["Pump Hall"] = 5.0f, ["Power"] = 4.8f, ["Shelves"] = 4.8f, ["Dock"] = 4.8f, ["Pillar Ring"] = 4.6f, ["Cages"] = 4.4f,
        };
        internal const float RoadCeiling = 3.6f;

        [MenuItem("BackroomsPvP/Checks/Run New Floor 1 Map Checks")]
        public static void Run()
        {
            int checks = 0;
            // With -allChecks on the command line every failed check is logged and the run fails at the end.
            bool all = Environment.GetCommandLineArgs().Contains("-allChecks"); var failed = new List<string>();
            void Check(bool ok, string why)
            {
                if (!ok && !all) throw new InvalidOperationException("New Floor 1 map: " + why);
                if (!ok) { failed.Add(why); Debug.Log("[BPVP-FLOOR1-MAP] FAIL " + why); }
                checks++;
            }

            var sample = FloorOneMap.Parse(Sample);
            Check(sample.Walls().Count == 12, "the example has 12 walls, not " + sample.Walls().Count);
            Check(Mathf.Abs(sample.Walls().Sum(w => Mathf.Max(w.width, w.height)) - 37.04f) < 0.01f, "the example walls are 37.04 m long");
            Check(HasWall(sample, 4.04f, 3.54f, 7.46f, 3.96f), "the passage's north wall also closes the corner at room B");
            Check(HasWall(sample, 4.04f, -0.46f, 4.46f, 0.96f), "room A's east wall stops at the passage");
            Check(sample.Faces().Count == 16 && Mathf.Abs(sample.Faces().Sum(f => Vector3.Distance(f.From, f.To)) - 34f) < 0.01f, "the example shows 16 surfaces, 34 m");
            Check(sample.Faces().Count(f => f.From.y == 0 && Mathf.Abs(f.Height - 2.4f) < 0.001f) == 4, "the block has four sides, 2.4 m high");
            // A block in a corner: the wall above it, from 2.4 m to the ceiling, must be closed too.
            var corner = FloorOneMap.Parse(Sample.Replace("[1,1,2,2]", "[0,0,1,1]")).Faces();
            Check(corner.Count(f => Mathf.Abs(f.From.y - 2.4f) < 0.001f && Mathf.Abs(f.Height - 1.2f) < 0.001f) == 2, "the wall above a low block in a corner is closed");
            Check(Holes(sample).Count == 0, "the example is closed: " + string.Join(" | ", Holes(sample).Take(4)));

            // Heights from the drawing. Room A 5 m high with a 1 m block; then room B 5 m high instead. Each room has its own
            // colour here, so a face's look names its room.
            string coloured = Sample.Replace(@"""n"":""Passage"",""r"":[4,1,7,3.5],""color"":""#808080""", @"""n"":""Passage"",""r"":[4,1,7,3.5],""color"":""#707070""")
                .Replace(@"""n"":""B"",""r"":[7,0,10,3],""color"":""#808080""", @"""n"":""B"",""r"":[7,0,10,3],""color"":""#909090""");
            string tallA = coloured.Replace(@"""r"":[0,0,4,4],""color"":""#808080"",""light"":""normal"",""h"":3.6", @"""r"":[0,0,4,4],""color"":""#808080"",""light"":""normal"",""h"":5")
                .Replace(@"""full"":false,""h"":2.4", @"""full"":false,""h"":1");
            string tallB = coloured.Replace(@"""r"":[7,0,10,3],""color"":""#909090"",""light"":""normal"",""h"":3.6", @"""r"":[7,0,10,3],""color"":""#909090"",""light"":""normal"",""h"":5");
            Check(tallA != coloured && tallB != coloured && coloured != Sample, "the examples with a higher room differ from the first one");
            var a5 = FloorOneMap.Parse(tallA); var b5 = FloorOneMap.Parse(tallB);
            Check(a5.Ceiling(new Vector2Int(1, 7)) == 5 && a5.Ceiling(new Vector2Int(9, 3)) == 3.6f && b5.Ceiling(new Vector2Int(15, 1)) == 5, "a room's ceiling is its h");
            Check(a5.Faces().Where(f => f.Look.n == "A" && f.From.y == 0 && f.Height > 1.001f).All(f => Mathf.Abs(f.Height - 5) < 0.001f) &&
                a5.Faces().Where(f => f.Look.n == "Passage").All(f => f.From.y + f.Height <= 3.6f + 0.001f),
                "the walls of a room are as high as its ceiling, the passage's as high as its own");
            Check(a5.Faces().Count(f => f.From.y == 0 && Mathf.Abs(f.Height - 1) < 0.001f) == 4, "a 1 m block has four sides, 1 m high");
            // The opening from the 3.6 m passage into the 5 m room is closed above, facing the higher room; both ways round.
            bool Above(FloorOneMap m, float x, Vector3 normal, float z0, float z1) => m.Faces().Any(f => Mathf.Abs(f.From.x - x) < 0.001f &&
                f.Normal == normal && Mathf.Abs(f.From.y - 3.6f) < 0.001f && Mathf.Abs(f.Height - 1.4f) < 0.001f &&
                Mathf.Min(f.From.z, f.To.z) <= z0 + 0.001f && Mathf.Max(f.From.z, f.To.z) >= z1 - 0.001f);
            Check(Above(a5, 4, Vector3.left, 1, 3.5f), "the wall over the opening from the passage into the higher room A is closed, facing A");
            Check(Above(b5, 7, Vector3.right, 1, 3), "the wall over the opening from the passage into the higher room B is closed, facing B");
            Check(Holes(a5).Count == 0 && Holes(b5).Count == 0, "the examples with a higher room are closed: " + string.Join(" | ", Holes(a5).Concat(Holes(b5)).Take(4)));
            var cornerA5 = FloorOneMap.Parse(tallA.Replace("[1,1,2,2]", "[0,0,1,1]")).Faces();
            Check(cornerA5.Count(f => Mathf.Abs(f.From.y - 1) < 0.001f && Mathf.Abs(f.Height - 4) < 0.001f) == 2, "the wall above a 1 m block in the corner of a 5 m room is closed up to 5 m");
            var a5walls = a5.Walls();
            Check(Mathf.Abs(a5.WallTop(a5walls.First(w => w.xMax < 0.01f)) - 5) < 0.001f && Mathf.Abs(a5.WallTop(a5walls.First(w => w.xMin > 9.9f)) - 3.6f) < 0.001f,
                "a wall collider is as high as the higher side it touches");
            Check(Says(() => FloorOneMap.Parse(Sample.Replace(@",""h"":3.6}", "}")), "ceiling height") &&
                Says(() => FloorOneMap.Parse(Sample.Replace(@",""h"":2.4}", "}")), "has height"), "a drawing without heights is named");

            Check(sample.Extent == Rect.MinMaxRect(0, 0, 10, 4), "the example's frame is 0..10 by 0..4, not " + sample.Extent);
            // -drawing <path> checks another drawing (to watch the gate checks fail on one without gates).
            var args = Environment.GetCommandLineArgs();
            int drawingArg = Array.IndexOf(args, "-drawing");
            string drawingPath = drawingArg >= 0 && drawingArg + 1 < args.Length ? args[drawingArg + 1] : FloorOneMap.DrawingPath;
            var map = FloorOneMap.Load(drawingPath);
            // Every room and item of the text is read: as many as the text names.
            string text = System.IO.File.ReadAllText(drawingPath);
            int Mentions(string words) => System.Text.RegularExpressions.Regex.Matches(text, words).Count;
            Check(map.rooms.Length == Mentions("\"color\"\\s*:") &&
                map.items.Length + map.landmarks.Length + map.cameras.Length + map.zone.Length == Mentions("\"at\"\\s*:") - map.doors.Length,
                "the whole drawing is read (" + map.rooms.Length + " rooms, " + map.items.Length + " things, " + map.landmarks.Length + " landmarks, " +
                map.cameras.Length + " cameras, " + map.zone.Length + " slow zone)");
            var extent = map.Extent;
            Check(map.CarvedCells.All(c => extent.Contains(new Vector2(FloorOneMap.Centre(c).x, FloorOneMap.Centre(c).z))) &&
                map.rooms.Any(r => r.r[0] == extent.xMin) && map.rooms.Any(r => r.r[3] == extent.yMax), "the frame " + extent + " holds the whole drawing");
            var walls = map.Walls();
            Check(walls.TrueForAll(w => CellsUnder(w).TrueForAll(c => !map.IsCarved(c))), "no wall stands on drawn floor");
            Check(!Leaks(map, walls), "nobody gets out between two walls");
            foreach (var name in new[] { "Station 1", "Station 2", "Station 3", "Dark Ward" })
                Check(map.RoomAt(FloorOneMap.CellAt(map.Middle(name))).n == name, "the middle of " + name + " lies in it");
            // A solid reaches the ceiling when it is a pillar of the ring or a wall of a station (outside it, touching it); no other does.
            bool Station(Vector2Int c) => map.RoomAt(c)?.n.StartsWith("Station ") == true;
            var wrongHeight = map.solids.Where(b =>
            {
                var cells = FloorOneMap.Cells(b.r).ToList();
                bool pillar = cells.Any(c => map.RoomAt(c)?.n == "Pillar Ring");
                bool stationWall = !cells.Any(Station) && cells.Any(c => FloorOneMap.Sides.Any(s => Station(c + s)));
                return b.full != (pillar || stationWall);
            }).Select(b => string.Join(",", b.r)).ToList();
            Check(map.solids.Count(b => b.full) > 0 && wrongHeight.Count == 0, "the pillars of the ring and the walls of the stations reach the ceiling, " +
                "nothing else does; wrong: " + string.Join(" | ", wrongHeight));

            // Heights: the ceilings Bora chose, a full solid as high as its room's ceiling, every other solid lower than it.
            var wrongCeiling = map.rooms.Where(r => Mathf.Abs(r.h - (Ceilings.TryGetValue(r.n, out float h) ? h : RoadCeiling)) > 0.001f).Select(r => r.n + " " + r.h).Distinct().ToList();
            Check(wrongCeiling.Count == 0 && Ceilings.Keys.All(n => map.rooms.Any(r => r.n == n)), "every area has the ceiling Bora chose; wrong: " + string.Join(", ", wrongCeiling));
            float RoomCeiling(FloorOneMap.Block b) => FloorOneMap.Cells(b.r).Max(c => map.Ceiling(c));
            var wrongSolid = map.solids.Where(b => b.full ? Mathf.Abs(b.h - RoomCeiling(b)) > 0.001f || Mathf.Abs(map.Top(b) - b.h) > 0.001f : b.h >= RoomCeiling(b) || map.Top(b) != b.h)
                .Select(b => string.Join(",", b.r) + " h " + b.h).ToList();
            Check(wrongSolid.Count == 0 && map.solids.Select(b => b.h).Distinct().Count() > 5, "every solid has its own height: a full one its room's ceiling, the others lower; wrong: " + string.Join(" | ", wrongSolid));
            // Wherever floor with a lower ceiling meets floor with a higher one, the wall above is closed; no face is missing anywhere.
            int steps = map.CarvedCells.Count(c => map.IsFree(c) && FloorOneMap.Sides.Any(s => map.IsFree(c + s) && map.Ceiling(c + s) > map.Ceiling(c) + 0.001f));
            var holes = Holes(map);
            Check(steps > 20 && holes.Count == 0, "the whole drawing is closed, also above the " + steps + " openings from a lower into a higher ceiling; open: " + string.Join(" | ", holes.Take(5)));
            var walls2 = map.Walls();
            var lowWalls = walls2.Where(w => CellsNear(w).Any(c => map.Ceiling(c) > map.WallTop(w) + 0.001f) || map.WallTop(w) < RoadCeiling - 0.001f).Take(3).ToList();
            Check(lowWalls.Count == 0, "every wall collider is as high as the highest ceiling beside it; not " + string.Join(" ", lowWalls));

            // Landmarks: known kinds; the Pillar Ring has exactly one, the flickering tube; road landmarks stand on free floor
            // against a wall and leave the road 1.5 m wide beside their deepest part (rubble, 0.6 m).
            var unknown = map.landmarks.Where(l => Array.IndexOf(FloorOneMap.LandmarkKinds, l.n) < 0).Select(l => l.n).ToList();
            Check(unknown.Count == 0, "every landmark is a kind the test floor builds; not " + string.Join(", ", unknown));
            var inRing = map.landmarks.Where(l => map.RoomAt(FloorOneMap.CellAt(At(l)))?.n == "Pillar Ring").Select(l => l.n).ToList();
            Check(inRing.Count == 1 && inRing[0] == "flickering tube", "the Pillar Ring holds only the flickering tube, not " + string.Join(", ", inRing));
            foreach (var l in map.landmarks.Where(l => FloorOneMap.IsRoadLandmark(l.n)))
            {
                var (side, distance) = map.NearestWall(At(l));
                float across = map.FreeRun(At(l), side) + map.FreeRun(At(l), -side);
                Check(map.IsFree(FloorOneMap.CellAt(At(l))) && distance <= FloorOneMap.Cell && across - RoadLandmarkDepth >= 1.5f,
                    l.n + " at " + At(l) + " stands on free floor next to a wall (" + distance + " m) in a road " + across + " m wide");
            }
            Vector3 start = map.Middle("Start");
            foreach (var spot in map.items)
            {
                Vector3 at = new Vector3(spot.at[0], 0, spot.at[1]);
                var room = map.RoomAt(FloorOneMap.CellAt(at));
                bool locked = room != null && room.n == "Supplies";
                Check(map.Way(start, at, true).Count > 0, spot.n + " at " + at + " can be reached with the card");
                Check(map.Way(start, at, false).Count > 0 == !locked, spot.n + " at " + at + (locked ? " needs the card" : " needs no card"));
            }
            CheckGates(map, Check);
            CheckStonePuzzle(map, Check);
            Check(Says(() => FloorOneMap.Load("Docs/none.json"), "Docs/none.json") && Says(() => FloorOneMap.Parse(""), "empty") &&
                Says(() => FloorOneMap.Parse("{}"), "rooms"), "a missing or empty drawing is named");
            Check(Says(() => FloorOneMap.Parse(Sample.Replace("[1,1,2,2]", "[1,1,2.2,2]")), "grid") &&
                Says(() => FloorOneMap.Parse(Sample.Replace("[0,0,4,4]", "[0,0,4]")), "four numbers"), "a wrong drawing is named");
            if (failed.Count > 0) throw new InvalidOperationException("New Floor 1 map: " + failed.Count + " checks failed: " + string.Join(" | ", failed));
            Debug.Log("[BPVP-FLOOR1-MAP] PASS checks=" + checks + "; walls=" + walls.Count + " faces=" + map.Faces().Count +
                " body places=" + map.BodyPlaces().Count);
        }

        internal static readonly string[] StoneRooms = { "Lockers", "Pillar Ring", "Offices", "Boiler Plant", "Laundry" };

        // The stone puzzle's places (Docs/StonePuzzlePlan.md): five ordinary walls and the exit door, each with free floor in front
        // and solid wall behind; a survivor reaches them, and every place of the glasses and the sheet, without a card or a key.
        private static void CheckStonePuzzle(FloorOneMap map, Action<bool, string> check)
        {
            check(map.stones.Select(s => s.n).SequenceEqual(StoneRooms) && map.stones.Length == StonePuzzleDeal.Places, "the stones can be in five rooms, not " + string.Join(", ", map.stones.Select(s => s.n)));
            check(map.exitdoor.Length == 1, "there is one exit door, not " + map.exitdoor.Length);
            var start = map.Middle("Start");
            foreach (var p in map.stones.Concat(map.exitdoor))
            {
                string room = map.exitdoor.Contains(p) ? "Exit" : p.n;
                var cells = FloorOneMap.Cells(p.r).ToList();
                check(cells.TrueForAll(c => map.IsFree(c) && map.RoomAt(c).n == room), "the floor in front of the wall of " + p.n + " is free and in " + room);
                var side = FloorOneMap.SideOf(p);
                var last = cells.Where(c => !cells.Contains(c + side)).ToList();
                float width = last.Count * FloorOneMap.Cell;
                check(Mathf.Abs(width - (room == "Exit" ? 2.5f : 3)) < 0.001f && cells.Count * FloorOneMap.Cell / last.Count >= (room == "Exit" ? 2.5f : 3) - 0.001f, p.n + " has a wall of " + width + " m with as much floor in front");
                check(last.TrueForAll(c => !map.IsCarved(c + side)), "behind the whole wall of " + p.n + " there is no floor");
                var inside = Rect.MinMaxRect(p.r[0], p.r[1], p.r[2], p.r[3]);
                var there = map.items.Concat(map.landmarks).Where(i => inside.Contains(new Vector2(i.at[0], i.at[1]))).Select(i => i.n).ToList();
                var openings = map.bars.Select(b => (b.n, b.r)).Concat(map.doorways.Select(d => (d.n, d.r))).Concat(map.doors.Select(d => (d.n, d.r))).Concat(map.gates.Select(g => (g.n, g.r)))
                    .Where(o => FloorOneMap.Cells(o.r).Any(cells.Contains)).Select(o => o.n).ToList();
                check(there.Count == 0 && openings.Count == 0, "nothing stands in front of the wall of " + p.n + ", not " + string.Join(", ", there.Concat(openings)));
                check(map.Way(start, new Vector3(inside.center.x, 0, inside.center.y), false, true).Count > 0, "the wall of " + p.n + " is reached without a card or a key");
                var (foot, into) = map.Wall(p);
                check(map.IsFree(FloorOneMap.CellAt(foot + into * 0.25f)) && !map.IsCarved(FloorOneMap.CellAt(foot - into * 0.25f)) && foot.y == 0, "the wall of " + p.n + " lies on the drawn line, looking into the room");
            }
            check(map.OpenItems().Count == 15, "the glasses and the sheet have 15 places without a card or a key, not " + map.OpenItems().Count);
            check(map.OpenItems().TrueForAll(i => map.RoomAt(FloorOneMap.CellAt(new Vector3(i.at[0], 0, i.at[1]))).n != "Supplies"), "no place of the glasses or the sheet is in the Supplies");
            const string place = @"""exitdoor"":[{""n"":""Way out"",""r"":[0,0,2,2],""side"":""S""}],""picture"":[]";
            string with = Sample.Replace(@"""picture"":[]", place);
            check(FloorOneMap.Parse(with).exitdoor.Length == 1 && FloorOneMap.Parse(with).Wall(FloorOneMap.Parse(with).exitdoor[0]) == (new Vector3(1, 0, 0), Vector3.forward), "the example's exit door is in its south wall");
            check(Says(() => FloorOneMap.Parse(with.Replace(@"""side"":""S""", @"""side"":""X""")), "Way out") && Says(() => FloorOneMap.Parse(with.Replace("[0,0,2,2]", "[0,0,2.2,2]")), "Way out"), "a wrong wall place is named");
        }

        internal const float RoadLandmarkDepth = 0.6f;

        // The areas whose every door or entrance has a gate (Bora 2026-12-19); elsewhere only the six locked gates.
        // Bora 2026-12-19: a bit more gates, at every entrance of the Dark Ward and the Laundry.
        internal static readonly string[] GatedAreas = { "Station 1", "Station 2", "Station 3", "Holding", "Security", "Exit", "Dark Ward", "Laundry" };

        // Iron-bar gates, open doorways and keys (Bora 2026-12-18 and 12-19). Which openings exist follows from road, nook and
        // room kinds that only the drawing tools know; check5.py checks that every one is a gate or a doorway. Here: every gate
        // and doorway stands across one opening between two areas, in its wall line, away from card doors and the shifting wall;
        // a gate stands only at a door of a station or Holding, an entrance of Security or the Exit, or is one of the six locked
        // ones, and every such door and entrance has one; no doorway is at those places. With the locked gates shut and no
        // card, every place a round needs is reached from both starts and no walk between stations is more than 25% longer; four keys.
        private static void CheckGates(FloorOneMap map, Action<bool, string> check)
        {
            check(map.bars.Length > 0, "the drawing has iron-bar gates");
            check(map.doorways.Length > 0, "the drawing has open doorways");
            var names = map.bars.Select(b => b.n).Concat(map.doorways.Select(d => d.n)).ToList();
            check(names.Distinct().Count() == names.Count, "every gate and doorway has its own name");
            var used = new HashSet<Vector2Int>();
            List<string> Misplaced(IEnumerable<(string n, float[] r)> openings)
            {
                var wrong = new List<string>();
                foreach (var (n, r) in openings)
                {
                    var cells = FloorOneMap.Cells(r).ToList();
                    bool alongX = FloorOneMap.AlongX(r);
                    var across = alongX ? Vector2Int.up : Vector2Int.right; var along = alongX ? Vector2Int.right : Vector2Int.up;
                    float depth = alongX ? r[3] - r[1] : r[2] - r[0];
                    var first = cells.OrderBy(c => c.x + c.y).First(); var last = cells.OrderBy(c => c.x + c.y).Last();
                    string area = map.RoomAt(first)?.n;
                    // One side of the row belongs to its own area, the other side to another area, over the whole width.
                    bool sameA = cells.All(c => map.IsFree(c + across) && map.RoomAt(c + across).n == area), sameB = cells.All(c => map.IsFree(c - across) && map.RoomAt(c - across).n == area);
                    bool otherA = cells.All(c => map.IsFree(c + across) && map.RoomAt(c + across).n != area), otherB = cells.All(c => map.IsFree(c - across) && map.RoomAt(c - across).n != area);
                    bool ok = Mathf.Abs(depth - FloorOneMap.Cell) < 0.001f && cells.All(map.IsFree) && cells.All(c => map.RoomAt(c).n == area) &&
                        !map.IsFree(first - along) && !map.IsFree(last + along) && ((sameA && otherB) || (sameB && otherA)) && cells.All(used.Add);
                    var centre = new Vector2((r[0] + r[2]) / 2, (r[1] + r[3]) / 2);
                    ok &= map.doors.All(d => Vector2.Distance(centre, new Vector2(d.at[0], d.at[1])) > 2f);
                    if (!ok) wrong.Add(n);
                }
                return wrong;
            }
            var wrongGates = Misplaced(map.bars.Select(b => (b.n, b.r)));
            check(wrongGates.Count == 0, "every gate is 0.5 m deep across one opening between two areas, in its wall line, on its own and away from the card doors and the shifting wall; not " +
                string.Join(", ", wrongGates.Take(4)));
            var wrongDoorways = Misplaced(map.doorways.Select(d => (d.n, d.r)));
            check(wrongDoorways.Count == 0, "every open doorway is 0.5 m deep across one opening between two areas, in its wall line, on no gate and away from the card doors and the shifting wall; not " +
                string.Join(", ", wrongDoorways.Take(4)));
            bool Touches(float[] r, string room) => FloorOneMap.Cells(r).Any(c => map.RoomAt(c).n == room || FloorOneMap.Sides.Any(s => map.IsFree(c + s) && map.RoomAt(c + s).n == room));
            bool Important(float[] r) => GatedAreas.Any(n => Touches(r, n));
            var stray = map.bars.Where(b => !b.locked && !Important(b.r)).Select(b => b.n).ToList();
            check(stray.Count == 0, "a gate stands only at a door of a station or Holding, an entrance of Security, the Exit, the Dark Ward or the Laundry, or is locked; not " + string.Join(", ", stray.Take(4)));
            var gatedDoorways = map.doorways.Where(d => Important(d.r)).Select(d => d.n).ToList();
            check(gatedDoorways.Count == 0, "no open doorway is a door of a station or Holding or an entrance of Security, the Exit, the Dark Ward or the Laundry; not " + string.Join(", ", gatedDoorways.Take(4)));
            // Every border between free floor of such an area and free floor of another area, away from the card doors and the
            // shifting wall, is closed by a gate. A nook (an area whose rectangles are all at most 4 by 4 m) opens without one.
            bool Nook(string area) => map.rooms.Where(r => r.n == area).All(r => r.r[2] - r.r[0] <= 4 && r.r[3] - r.r[1] <= 4);
            var gateCells = new HashSet<Vector2Int>(map.bars.SelectMany(b => FloorOneMap.Cells(b.r)));
            var ungated = new List<string>();
            foreach (var c in map.CarvedCells.Where(c => map.IsFree(c) && GatedAreas.Contains(map.RoomAt(c).n)))
                foreach (var side in FloorOneMap.Sides)
                {
                    var n = c + side;
                    if (!map.IsFree(n) || map.RoomAt(n).n == map.RoomAt(c).n || Nook(map.RoomAt(n).n)) continue;
                    var border = (FloorOneMap.Centre(c) + FloorOneMap.Centre(n)) / 2;
                    if (map.doors.Any(d => Vector2.Distance(new Vector2(border.x, border.z), new Vector2(d.at[0], d.at[1])) <= 2f)) continue;
                    if (!gateCells.Contains(c) && !gateCells.Contains(n)) ungated.Add(map.RoomAt(c).n + " at " + border);
                }
            check(ungated.Count == 0, "every door of the stations and Holding and every entrance of Security, the Exit, the Dark Ward and the Laundry has a gate; open: " + string.Join(", ", ungated.Take(4)));
            var doorsOf = GatedAreas.ToDictionary(n => n, n => map.bars.Count(b => Touches(b.r, n)));
            check(doorsOf["Station 1"] == 2 && doorsOf["Station 2"] == 2 && doorsOf["Station 3"] == 2 && doorsOf["Holding"] == 3 && doorsOf["Security"] > 0 && doorsOf["Exit"] > 0 && doorsOf["Dark Ward"] == 7 && doorsOf["Laundry"] == 2,
                "both doors of each station, the three doors of Holding, the entrances of Security and the Exit, the seven of the Dark Ward and the two of the Laundry have a gate: " + string.Join(", ", doorsOf.Select(p => p.Key + " " + p.Value)));
            var locked = map.bars.Where(b => b.locked).ToList();
            check(locked.Count == 6, "exactly six gates are locked, not " + locked.Count);
            check(locked.All(b => !new[] { "Station 1", "Station 2", "Station 3", "Holding", "Exit", "Start", "Monster start" }.Any(n => Touches(b.r, n))), "no station, Holding, exit or start door is locked");

            // With the six locked gates shut and no card.
            Vector3 P(float[] a) => new Vector3(a[0], 0, a[1]);
            var places = new Dictionary<string, Vector3>();
            foreach (var n in new[] { "Station 1", "Station 2", "Station 3", "Holding", "Security", "Exit" }) places[n] = map.Middle(n);
            foreach (var spot in map.items.Where(i => i.n == "Fuse" || i.n == "Power switch" || i.n == "Card spot" || i.n == "Key").Select((i, k) => (i, k)))
                places[spot.i.n + " " + spot.k] = P(spot.i.at);
            foreach (var from in new[] { "Start", "Monster start" })
            {
                var lost = places.Where(p => map.Way(map.Middle(from), p.Value, false, true).Count == 0).Select(p => p.Key).ToList();
                check(lost.Count == 0, "with the locked gates shut and no card everything a round needs is reached from " + from + "; lost " + string.Join(", ", lost));
            }
            float Length(List<Vector3> way) { float m = 0; for (int i = 1; i < way.Count; i++) m += Vector3.Distance(way[i - 1], way[i]); return m; }
            var longer = new List<string>();
            foreach (var (a, b) in new[] { ("Station 1", "Station 2"), ("Station 2", "Station 3"), ("Station 1", "Station 3") })
            {
                float open = Length(map.Way(map.Middle(a), map.Middle(b), false)), shut = Length(map.Way(map.Middle(a), map.Middle(b), false, true));
                longer.Add(a + "-" + b + " " + open.ToString("0") + " -> " + shut.ToString("0") + " m");
                check(open > 0 && shut <= 1.25f * open + 0.01f, "locked gates make the walk " + a + " to " + b + " at most 25% longer: " + open.ToString("0") + " -> " + shut.ToString("0") + " m");
            }
            Debug.Log("[BPVP-FLOOR1-MAP] gates=" + map.bars.Length + " locked=" + locked.Count + " doorways=" + map.doorways.Length + "; " + string.Join("; ", longer) +
                "; gates: " + string.Join(", ", map.bars.Select(b => b.n + (b.locked ? " (locked)" : ""))));

            // Keys: four, not in a road (a corner of a room or a nook), on no gate, more than 30 m walk from the start with the locked gates shut.
            var keys = map.items.Where(i => i.n == "Key").ToList();
            var start = map.Middle("Start");
            var badKeys = keys.Where(k =>
            {
                var c = FloorOneMap.CellAt(P(k.at));
                var way = map.Way(start, P(k.at), false, true);
                bool corner = (!map.IsFree(c + Vector2Int.right) || !map.IsFree(c + Vector2Int.left)) && (!map.IsFree(c + Vector2Int.up) || !map.IsFree(c + Vector2Int.down));
                return !map.IsFree(c) || map.bars.Any(b => FloorOneMap.Cells(b.r).Contains(c)) || way.Count == 0 || Length(way) <= 30 || (!corner && map.RoomAt(c).r.Length == 4 &&
                    !(map.RoomAt(c).r[2] - map.RoomAt(c).r[0] <= 4 && map.RoomAt(c).r[3] - map.RoomAt(c).r[1] <= 4));
            }).Select(k => k.at[0] + "," + k.at[1]).ToList();
            check(keys.Count == 4 && badKeys.Count == 0, "four keys in corners or small nooks, reached without the card or a locked gate, more than 30 m from the start; " +
                keys.Count + " keys, wrong " + string.Join(" | ", badKeys));
        }

        // Cells within one cell of a wall (also at a corner).
        private static IEnumerable<Vector2Int> CellsNear(Rect wall) =>
            CellsUnder(wall).SelectMany(c => Enumerable.Range(-1, 3).SelectMany(a => Enumerable.Range(-1, 3).Select(b => c + new Vector2Int(a, b)))).Distinct();

        // Every border of a drawn cell must be closed from the cell's own floor (or block top) up to its ceiling, except where
        // the neighbour is open: free floor up to its ceiling, the space over a low block, or a see-through mesh piece.
        // Returns the borders that no face of map.Faces() closes.
        internal static List<string> Holes(FloorOneMap map)
        {
            var faces = map.Faces();
            var at = new Dictionary<(int nx, int nz, int line), List<FloorOneMap.Face>>();
            foreach (var f in faces)
            {
                var key = (Mathf.RoundToInt(f.Normal.x), Mathf.RoundToInt(f.Normal.z), Mathf.RoundToInt((f.Normal.x != 0 ? f.From.x : f.From.z) / FloorOneMap.Cell));
                if (!at.TryGetValue(key, out var list)) at[key] = list = new List<FloorOneMap.Face>();
                list.Add(f);
            }
            var holes = new List<string>();
            foreach (var c in map.CarvedCells)
            {
                if (map.IsFull(c) || map.IsGrate(c)) continue;
                float bottom = map.IsFree(c) ? 0 : map.BlockTop(c), top = map.Ceiling(c);
                foreach (var s in FloorOneMap.Sides)
                {
                    var n = c + s;
                    if (map.IsGrate(n)) continue;
                    float openLo = 0, openHi = 0;
                    if (map.IsFree(n)) { openLo = 0; openHi = map.Ceiling(n); }
                    else if (map.IsLowBlock(n)) { openLo = map.BlockTop(n); openHi = map.Ceiling(n); }
                    var need = new List<(float lo, float hi)>();
                    if (openHi <= openLo) need.Add((bottom, top));
                    else { need.Add((bottom, Mathf.Min(top, openLo))); need.Add((Mathf.Max(bottom, openHi), top)); }
                    need.RemoveAll(p => p.hi - p.lo < 0.001f);
                    if (need.Count == 0) continue;
                    int line = s.x != 0 ? c.x + (s.x > 0 ? 1 : 0) : c.y + (s.y > 0 ? 1 : 0);
                    float a = (s.x != 0 ? c.y : c.x) * FloorOneMap.Cell, b = a + FloorOneMap.Cell;
                    at.TryGetValue((-s.x, -s.y, line), out var here);
                    var spans = (here ?? new List<FloorOneMap.Face>()).Where(f =>
                    {
                        float p = s.x != 0 ? f.From.z : f.From.x, q = s.x != 0 ? f.To.z : f.To.x;
                        return Mathf.Min(p, q) <= a + 0.001f && Mathf.Max(p, q) >= b - 0.001f;
                    }).Select(f => (lo: f.From.y, hi: f.From.y + f.Height)).OrderBy(p => p.lo).ToList();
                    foreach (var (lo, hi) in need)
                    {
                        float reached = lo;
                        foreach (var span in spans) if (span.lo <= reached + 0.001f) reached = Mathf.Max(reached, span.hi);
                        if (reached < hi - 0.001f) holes.Add(FloorOneMap.Centre(c) + " side " + s + " open from " + reached.ToString("0.00") + " to " + hi.ToString("0.00"));
                    }
                }
            }
            return holes;
        }
        private static Vector3 At(FloorOneMap.Spot spot) => new Vector3(spot.at[0], 0, spot.at[1]);

        private static bool HasWall(FloorOneMap map, float x0, float z0, float x1, float z1) =>
            map.Walls().Any(w => Mathf.Abs(w.xMin - x0) < 0.01f && Mathf.Abs(w.yMin - z0) < 0.01f &&
                Mathf.Abs(w.xMax - x1) < 0.01f && Mathf.Abs(w.yMax - z1) < 0.01f);

        // The drawing cells that a wall overlaps with some area.
        internal static List<Vector2Int> CellsUnder(Rect wall)
        {
            var cells = new List<Vector2Int>();
            const float e = 0.001f;
            for (int i = Mathf.FloorToInt((wall.xMin + e) / FloorOneMap.Cell); i <= Mathf.FloorToInt((wall.xMax - e) / FloorOneMap.Cell); i++)
                for (int j = Mathf.FloorToInt((wall.yMin + e) / FloorOneMap.Cell); j <= Mathf.FloorToInt((wall.yMax - e) / FloorOneMap.Cell); j++)
                    cells.Add(new Vector2Int(i, j));
            return cells;
        }

        // Floods a 0.1 m grid from the start, stopped only by the walls. True when it reaches a place that is neither
        // drawn floor nor beside it.
        private static bool Leaks(FloorOneMap map, List<Rect> walls)
        {
            const float step = 0.1f;
            // More places than the frame with its 1 m border holds means the flood is outside.
            var extent = map.Extent;
            int limit = Mathf.CeilToInt((extent.width + 2) * (extent.height + 2) / (step * step));
            var blocked = new HashSet<long>();
            long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
            foreach (var w in walls)
                for (int x = Mathf.CeilToInt(w.xMin / step - 0.5f); (x + 0.5f) * step <= w.xMax; x++)
                    for (int z = Mathf.CeilToInt(w.yMin / step - 0.5f); (z + 0.5f) * step <= w.yMax; z++)
                        blocked.Add(Key(x, z));
            Vector3 start = map.Middle("Start");
            var first = new Vector2Int(Mathf.FloorToInt(start.x / step), Mathf.FloorToInt(start.z / step));
            var seen = new HashSet<long> { Key(first.x, first.y) };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(first);
            var sides = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                if (seen.Count > limit) throw new InvalidOperationException("New Floor 1 map: the leak flood passed " + limit + " places");
                var c = queue.Dequeue();
                var cell = FloorOneMap.CellAt(new Vector3((c.x + 0.5f) * step, 0, (c.y + 0.5f) * step));
                bool near = false;
                for (int a = -1; a <= 1 && !near; a++)
                    for (int b = -1; b <= 1 && !near; b++)
                        near = map.IsCarved(cell + new Vector2Int(a, b));
                if (!near) return true;
                foreach (var s in sides)
                {
                    var n = c + s;
                    long key = Key(n.x, n.y);
                    if (blocked.Contains(key) || !seen.Add(key)) continue;
                    queue.Enqueue(n);
                }
            }
            return false;
        }

        private static bool Says(Action action, string words)
        {
            try { action(); }
            catch (InvalidOperationException e) { return e.Message.Contains(words); }
            return false;
        }
    }
}
