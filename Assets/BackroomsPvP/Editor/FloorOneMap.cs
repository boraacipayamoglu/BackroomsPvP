using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The new Floor 1 drawing (Docs/FloorOneMap.json, metres, 0.5 m grid) and what follows from it: the 0.42 m walls
    // around the drawn floor, the visible surfaces on the drawn lines and the walking ways of a player's body.
    // A cell (i, j) covers x [i, i + 1) * 0.5 and z [j, j + 1) * 0.5.
    [Serializable] internal sealed class FloorOneMap
    {
        internal const string DrawingPath = "Docs/FloorOneMap.json";
        internal const float Cell = 0.5f, WallThickness = 0.42f;
        private const float WayGap = 1.2f;
        internal const float MinCeiling = 2.5f, MaxCeiling = 8f;
        // Landmarks the test floor can build. The three road kinds stand in a road against the nearest wall, without light or collider.
        internal static readonly string[] LandmarkKinds = { "flickering tube", "slow red lamp", "hanging cables", "dripping water", "pipes", "rubble", "warning lamp" };
        internal static readonly string[] RoadKinds = { "pipes", "rubble", "warning lamp" };
        internal static bool IsRoadLandmark(string name) => Array.IndexOf(RoadKinds, name) >= 0;
        // How far a rubble pile may reach into a road this wide: 0.9 m where 1.5 m stays free beside it, else 0.6 m.
        internal static float RubbleDepth(float across) => across - 0.9f >= 1.5f - 0.001f ? 0.9f : 0.6f;

        [Serializable] internal sealed class Room { public string n, color, light; public float[] r; public float h; }   // light: dark, normal, bright; h: ceiling
        [Serializable] internal sealed class Block { public float[] r; public bool full; public float h; }               // full: up to the ceiling of its room; h: height
        [Serializable] internal sealed class Spot { public string n; public float[] at; }
        [Serializable] internal sealed class Door { public string n, k; public float[] at, r; }          // k: card, shifting; r: the opening
        [Serializable] internal sealed class Gate { public string n; public float[] r; }
        [Serializable] internal sealed class Bar { public string n; public float[] r; public bool locked; }     // an iron-bar gate across an opening
        [Serializable] internal sealed class Doorway { public string n; public float[] r; }   // an open doorway: a frame and the wall above 2.4 m
        // A place at a wall: the free floor in front of it, and the side of that floor where the wall is (N, E, S or W).
        [Serializable] internal sealed class WallPlace { public string n, side; public float[] r; }
        [Serializable] internal sealed class Sector { public string n; public float[] r; }   // a radio sector as drawn: A, B or C
        // A camera of the game: a floor point at the wall it hangs on, and the floor point it looks at. n is its name on the screen.
        [Serializable] internal sealed class Cam { public string n; public float[] at, look; }
        [Serializable] internal sealed class Picture { public string file; public float x0, y0, k; }     // pixel = (x0 + x*k, y0 - z*k) from the top left
        public Room[] rooms; public Block[] solids, mesh; public Spot[] items, landmarks; public Door[] doors; public Gate[] gates; public Bar[] bars; public Doorway[] doorways; public Picture[] picture;
        public Sector[] sectors;
        public WallPlace[] stones, exitdoor;      // the stone puzzle: the five walls one of which hides the stones, and the door of the Exit hall
        public Cam[] cameras; public Spot[] zone; // the game's cameras and the middle of its slow zone; the test floor has neither

        // A camera hangs on a wall bracket: its eye this far in front of the wall at this height (the game takes no eye above
        // 2.9 m, and the ceilings are 3.6 m and more). Its warning lamp hangs on the wall under it, this far in front of the
        // wall: behind the eye, so the 0.4 m bulb is never in the camera's own picture.
        internal const float CameraHeight = 2.7f, CameraReach = 0.45f, CameraSubjectHeight = 1f, LampOut = 0.25f, LampHeight = 2.3f;

        // Where a drawn camera hangs: the point on its wall, the way into the room, its eye and aim, and its warning lamp.
        internal (Vector3 wall, Vector3 into, Vector3 eye, Quaternion aim, Vector3 lamp) Mount(Cam cam)
        {
            var at = new Vector3(cam.at[0], 0, cam.at[1]);
            var (side, distance) = NearestWall(at);
            var into = new Vector3(-side.x, 0, -side.y);
            var wall = at - into * distance + Vector3.up * CameraHeight;
            var eye = wall + into * CameraReach;
            var subject = new Vector3(cam.look[0], CameraSubjectHeight, cam.look[1]);
            return (wall, into, eye, Quaternion.LookRotation(subject - eye), wall + into * LampOut + Vector3.up * (LampHeight - CameraHeight));
        }

        internal readonly struct Face
        {
            public readonly Vector3 From, To, Normal; public readonly float Height; public readonly Room Look;
            public Face(Vector3 from, Vector3 to, Vector3 normal, float height, Room look) { From = from; To = to; Normal = normal; Height = height; Look = look; }
        }

        [NonSerialized] private Dictionary<Vector2Int, Room> roomOf;
        [NonSerialized] private HashSet<Vector2Int> solid, full, grate, cardDoor;
        [NonSerialized] private HashSet<Vector2Int> body;
        [NonSerialized] private Dictionary<Vector2Int, Block> blockOf;

        internal static FloorOneMap Load(string path = DrawingPath)
        {
            if (!File.Exists(path)) throw new InvalidOperationException("New Floor 1 drawing: " + path + " is missing");
            return Parse(File.ReadAllText(path));
        }

        internal static FloorOneMap Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidOperationException("New Floor 1 drawing: the drawing is empty");
            FloorOneMap map;
            try { map = JsonUtility.FromJson<FloorOneMap>(json); }
            catch (ArgumentException e) { throw new InvalidOperationException("New Floor 1 drawing: not readable JSON: " + e.Message); }
            if (map == null || map.rooms == null || map.rooms.Length == 0) throw new InvalidOperationException("New Floor 1 drawing: there are no rooms");
            map.solids ??= new Block[0]; map.mesh ??= new Block[0]; map.items ??= new Spot[0]; map.landmarks ??= new Spot[0];
            map.doors ??= new Door[0]; map.gates ??= new Gate[0]; map.bars ??= new Bar[0]; map.doorways ??= new Doorway[0]; map.picture ??= new Picture[0];
            map.stones ??= new WallPlace[0]; map.exitdoor ??= new WallPlace[0]; map.cameras ??= new Cam[0]; map.zone ??= new Spot[0];
            foreach (var room in map.rooms)
            {
                Grid(room.r, "room " + room.n);
                if (!ColorUtility.TryParseHtmlString(room.color, out _)) throw new InvalidOperationException("New Floor 1 drawing: room " + room.n + " has no colour");
                if (room.light != "dark" && room.light != "normal" && room.light != "bright")
                    throw new InvalidOperationException("New Floor 1 drawing: room " + room.n + " has light '" + room.light + "', not dark, normal or bright");
                if (!(room.h >= MinCeiling && room.h <= MaxCeiling))
                    throw new InvalidOperationException("New Floor 1 drawing: room " + room.n + " has ceiling height " + room.h + ", not " + MinCeiling + " to " + MaxCeiling + " m");
            }
            foreach (var block in map.solids)
            {
                Grid(block.r, "a solid");
                if (!(block.h > 0 && block.h <= MaxCeiling))
                    throw new InvalidOperationException("New Floor 1 drawing: the solid at " + string.Join(", ", block.r) + " has height " + block.h + ", not 0 to " + MaxCeiling + " m");
            }
            foreach (var block in map.mesh) Grid(block.r, "a mesh piece");
            foreach (var door in map.doors) Grid(door.r, "door " + door.n);
            foreach (var gate in map.gates) Grid(gate.r, "gate " + gate.n);
            foreach (var bar in map.bars) Grid(bar.r, "iron-bar gate " + bar.n);
            foreach (var doorway in map.doorways) Grid(doorway.r, "doorway " + doorway.n);
            foreach (var place in map.stones.Concat(map.exitdoor))
            {
                Grid(place.r, "wall place " + place.n);
                if (Array.IndexOf(new[] { "N", "E", "S", "W" }, place.side) < 0)
                    throw new InvalidOperationException("New Floor 1 drawing: wall place " + place.n + " has side '" + place.side + "', not N, E, S or W");
            }
            foreach (var spot in map.items.Concat(map.landmarks).Concat(map.zone))
                if (spot.at == null || spot.at.Length != 2) throw new InvalidOperationException("New Floor 1 drawing: " + spot.n + " needs two numbers [x, z]");
            foreach (var cam in map.cameras)
                if (string.IsNullOrWhiteSpace(cam.n) || cam.n.Length > 48 || cam.at == null || cam.at.Length != 2 || cam.look == null || cam.look.Length != 2 ||
                    map.cameras.Count(other => string.Equals(other.n, cam.n, StringComparison.OrdinalIgnoreCase)) != 1)
                    throw new InvalidOperationException("New Floor 1 drawing: camera " + cam.n + " needs its own name of at most 48 letters, a place [x, z] and a look point [x, z]");
            map.Prepare();
            foreach (var cam in map.cameras)
                if (!map.IsFree(CellAt(new Vector3(cam.at[0], 0, cam.at[1]))) || !map.IsFree(CellAt(new Vector3(cam.look[0], 0, cam.look[1]))))
                    throw new InvalidOperationException("New Floor 1 drawing: camera " + cam.n + " does not hang over free floor and look at free floor");
            foreach (var spot in map.zone)
                if (!map.IsFree(CellAt(new Vector3(spot.at[0], 0, spot.at[1]))))
                    throw new InvalidOperationException("New Floor 1 drawing: the middle of " + spot.n + " is not on free floor");
            return map;
        }

        // The same drawing with one more room, on ground no room has yet (the game's exit landing).
        internal FloorOneMap With(Room room)
        {
            Grid(room.r, "room " + room.n);
            if (Cells(room.r).Any(IsCarved)) throw new InvalidOperationException("New Floor 1 drawing: the added room " + room.n + " lies on drawn floor");
            var copy = JsonUtility.FromJson<FloorOneMap>(JsonUtility.ToJson(this));
            copy.rooms = copy.rooms.Append(room).ToArray();
            return Parse(JsonUtility.ToJson(copy));
        }

        private static void Grid(float[] r, string what)
        {
            if (r == null || r.Length != 4) throw new InvalidOperationException("New Floor 1 drawing: " + what + " needs four numbers [x0, z0, x1, z1]");
            foreach (float v in r)
                if (float.IsNaN(v) || Mathf.Abs(v / Cell - Mathf.Round(v / Cell)) > 0.001f)
                    throw new InvalidOperationException("New Floor 1 drawing: " + what + " is off the 0.5 m grid: " + string.Join(", ", r));
            if (r[2] <= r[0] || r[3] <= r[1]) throw new InvalidOperationException("New Floor 1 drawing: " + what + " is empty or reversed");
        }

        internal static IEnumerable<Vector2Int> Cells(float[] r)
        {
            for (int i = Mathf.RoundToInt(r[0] / Cell); i < Mathf.RoundToInt(r[2] / Cell); i++)
                for (int j = Mathf.RoundToInt(r[1] / Cell); j < Mathf.RoundToInt(r[3] / Cell); j++)
                    yield return new Vector2Int(i, j);
        }

        private void Prepare()
        {
            roomOf = new Dictionary<Vector2Int, Room>();
            foreach (var room in rooms) foreach (var c in Cells(room.r)) roomOf[c] = room;
            solid = new HashSet<Vector2Int>(); full = new HashSet<Vector2Int>(); grate = new HashSet<Vector2Int>();
            blockOf = new Dictionary<Vector2Int, Block>();
            foreach (var block in solids) foreach (var c in Cells(block.r)) { solid.Add(c); blockOf[c] = block; if (block.full) full.Add(c); }
            foreach (var block in mesh) foreach (var c in Cells(block.r)) { solid.Add(c); grate.Add(c); }
            cardDoor = new HashSet<Vector2Int>(doors.Where(d => d.k == "card").SelectMany(d => Cells(d.r)));
        }

        // The drawn floor's frame, from the rooms: x from xMin to xMax, z from yMin to yMax.
        internal Rect Extent => Rect.MinMaxRect(rooms.Min(r => r.r[0]), rooms.Min(r => r.r[1]), rooms.Max(r => r.r[2]), rooms.Max(r => r.r[3]));

        internal static Vector2Int CellAt(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x / Cell), Mathf.FloorToInt(world.z / Cell));
        internal static Vector3 Centre(Vector2Int cell) => new Vector3((cell.x + 0.5f) * Cell, 0, (cell.y + 0.5f) * Cell);
        internal bool IsCarved(Vector2Int cell) => roomOf.ContainsKey(cell);
        internal bool IsFree(Vector2Int cell) => roomOf.ContainsKey(cell) && !solid.Contains(cell);
        internal bool IsCardDoor(Vector2Int cell) => cardDoor.Contains(cell);
        internal Room RoomAt(Vector2Int cell) => roomOf.TryGetValue(cell, out var room) ? room : null;
        internal IEnumerable<Vector2Int> CarvedCells => roomOf.Keys;
        internal static string LookOf(Room room) => room.color + " " + room.light;
        internal bool IsFull(Vector2Int cell) => full.Contains(cell);
        internal bool IsGrate(Vector2Int cell) => grate.Contains(cell);
        internal bool IsLowBlock(Vector2Int cell) => blockOf.ContainsKey(cell) && !full.Contains(cell);

        // The ceiling over a drawn cell (its room's h); 0 outside the drawing.
        internal float Ceiling(Vector2Int cell) => roomOf.TryGetValue(cell, out var room) ? room.h : 0;

        // How high a solid stands: a low one its h; a full one (and a mesh piece) up to the highest ceiling it stands under or
        // touches, so no face beside it is higher than its collider.
        internal float Top(Block block)
        {
            if (!block.full && Array.IndexOf(mesh, block) < 0) return block.h;
            float top = 0;
            foreach (var c in Cells(block.r))
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                        top = Mathf.Max(top, Ceiling(c + new Vector2Int(a, b)));
            return top;
        }

        // The top of a low block cell; the ceiling for a full one; 0 for free floor.
        internal float BlockTop(Vector2Int cell) => blockOf.TryGetValue(cell, out var block) ? Top(block) : 0;

        // A wall collider is as high as the highest ceiling of the drawn floor it touches (also only at a corner).
        internal float WallTop(Rect wall)
        {
            float top = 0;
            const float e = 0.001f;
            for (int i = Mathf.FloorToInt((wall.xMin + e) / Cell) - 1; i <= Mathf.FloorToInt((wall.xMax - e) / Cell) + 1; i++)
                for (int j = Mathf.FloorToInt((wall.yMin + e) / Cell) - 1; j <= Mathf.FloorToInt((wall.yMax - e) / Cell) + 1; j++)
                    top = Mathf.Max(top, Ceiling(new Vector2Int(i, j)));
            return top;
        }

        // The long side of an iron-bar gate's rectangle is its width; the gate stands across the short side.
        internal static bool AlongX(float[] r) => r[2] - r[0] >= r[3] - r[1];

        // Free cells whose eight neighbours are free: the centre is at least 0.75 m from anything solid.
        internal List<Vector2Int> BodyPlaces() => new List<Vector2Int>(Body());

        // Body places outside every gateway: where a body can be put while the gates are closed.
        internal List<Vector2Int> PlacesBesideGates()
        {
            var gate = new HashSet<Vector2Int>(bars.SelectMany(b => Cells(b.r)));
            return Body().Where(c => !gate.Contains(c)).ToList();
        }

        private HashSet<Vector2Int> Body()
        {
            if (body != null) return body;
            body = new HashSet<Vector2Int>();
            foreach (var c in roomOf.Keys)
            {
                bool ok = true;
                for (int a = -1; a <= 1 && ok; a++)
                    for (int b = -1; b <= 1 && ok; b++)
                        ok = IsFree(c + new Vector2Int(a, b));
                if (ok) body.Add(c);
            }
            return body;
        }

        internal Vector3 Middle(string room)
        {
            var cells = roomOf.Where(p => p.Value.n == room).Select(p => p.Key).ToList();
            if (cells.Count == 0) throw new InvalidOperationException("New Floor 1 drawing: no room is called " + room);
            return Near(room, new Vector3(cells.Average(c => Centre(c).x), 0, cells.Average(c => Centre(c).z)));
        }

        // The place in a room nearest to a point where a body fits, never in a gateway, where a closed gate stands.
        internal Vector3 Near(string room, Vector3 point)
        {
            var gate = new HashSet<Vector2Int>(bars.SelectMany(b => Cells(b.r)));
            return Centre(Nearest(Body().Where(c => roomOf[c].n == room && !gate.Contains(c)).DefaultIfEmpty(Nearest(Body(), point)), point));
        }

        // Toward the wall of a wall place, as a step on the grid.
        internal static Vector2Int SideOf(WallPlace p) => p.side == "N" ? Vector2Int.up : p.side == "S" ? Vector2Int.down : p.side == "E" ? Vector2Int.right : Vector2Int.left;

        // The middle of the wall's foot, on the drawn line, and the direction from the wall into the room.
        internal (Vector3 foot, Vector3 into) Wall(WallPlace p)
        {
            var side = SideOf(p);
            var foot = new Vector3(side.x == 0 ? (p.r[0] + p.r[2]) / 2 : side.x > 0 ? p.r[2] : p.r[0], 0, side.y == 0 ? (p.r[1] + p.r[3]) / 2 : side.y > 0 ? p.r[3] : p.r[1]);
            return (foot, new Vector3(-side.x, 0, -side.y));
        }

        // The item places a survivor reaches from the start without the card and without a key, and how long the walk is.
        internal List<Spot> OpenItems() => OpenWalks().Select(w => w.spot).ToList();

        private List<(Spot spot, float walk)> openWalks;
        internal List<(Spot spot, float walk)> OpenWalks()
        {
            if (openWalks != null) return openWalks;
            var start = Middle("Start"); var found = new List<(Spot, float)>();
            foreach (var item in items.Where(i => i.n == "Item"))
            {
                var way = Way(start, new Vector3(item.at[0], 0, item.at[1]), false, true);
                float walk = 0;
                for (int i = 1; i < way.Count; i++) walk += Vector3.Distance(way[i - 1], way[i]);
                if (way.Count > 0) found.Add((item, walk));
            }
            return openWalks = found;
        }

        private static Vector2Int Nearest(IEnumerable<Vector2Int> cells, Vector3 point) =>
            cells.OrderBy(c => (Centre(c) - new Vector3(point.x, 0, point.z)).sqrMagnitude).ThenBy(c => c.x).ThenBy(c => c.y).First();

        // Free floor from a point in one of the four sides (unit x or z) up to the border of the first cell that is not free; 0
        // when the point itself is not on free floor.
        internal float FreeRun(Vector3 at, Vector2Int side)
        {
            var c = CellAt(at);
            if (!IsFree(c)) return 0;
            for (int k = 0; k < 2000 && IsFree(c + side); k++) c += side;
            float border = side.x != 0 ? (c.x + (side.x > 0 ? 1 : 0)) * Cell : (c.y + (side.y > 0 ? 1 : 0)) * Cell;
            return Mathf.Abs(border - (side.x != 0 ? at.x : at.z));
        }

        internal static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        // The nearest wall (or block) of a point on free floor: the side it lies to and how far its face is.
        internal (Vector2Int side, float distance) NearestWall(Vector3 at)
        {
            var best = (side: Sides[0], distance: float.MaxValue);
            foreach (var s in Sides)
            {
                float d = FreeRun(at, s);
                if (d < best.distance - 0.001f) best = (s, d);
            }
            return best;
        }

        // Every cell beside drawn floor (also only at a corner) is solid. Neighbouring solid cells in a line make one wall
        // through their centres; each end goes on to the centre of the next such cell, so corners close.
        internal List<Rect> Walls()
        {
            var ring = new HashSet<Vector2Int>();
            foreach (var c in roomOf.Keys)
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                        if (!IsCarved(c + new Vector2Int(a, b))) ring.Add(c + new Vector2Int(a, b));
            float t = WallThickness / 2;
            var walls = new List<Rect>();
            for (int axis = 0; axis < 2; axis++)
            {
                // axis 0: walls along x, beside floor to the north or south. axis 1: along z.
                Vector2Int Make(int along, int across) => axis == 0 ? new Vector2Int(along, across) : new Vector2Int(across, along);
                var lines = new SortedDictionary<int, List<int>>();
                foreach (var c in ring)
                {
                    int along = axis == 0 ? c.x : c.y, across = axis == 0 ? c.y : c.x;
                    if (!IsCarved(Make(along, across + 1)) && !IsCarved(Make(along, across - 1))) continue;
                    if (!lines.TryGetValue(across, out var list)) lines[across] = list = new List<int>();
                    list.Add(along);
                }
                foreach (var line in lines)
                {
                    var v = line.Value; v.Sort();
                    int s = v[0], p = v[0];
                    for (int i = 1; i <= v.Count; i++)
                    {
                        if (i < v.Count && v[i] == p + 1) { p = v[i]; continue; }
                        int a = ring.Contains(Make(s - 1, line.Key)) ? s - 1 : s;
                        int b = ring.Contains(Make(p + 1, line.Key)) ? p + 1 : p;
                        float lo = (a + 0.5f) * Cell - t, hi = (b + 0.5f) * Cell + t, m = (line.Key + 0.5f) * Cell;
                        walls.Add(axis == 0 ? Rect.MinMaxRect(lo, m - t, hi, m + t) : Rect.MinMaxRect(m - t, lo, m + t, hi));
                        if (i < v.Count) s = p = v[i];
                    }
                }
            }
            return walls;
        }

        // The border between a drawn cell and its neighbour, closed from the cell's floor (or block top) up to its own ceiling
        // except where the neighbour is open: its free floor up to its ceiling, or the space between a low block's top and the
        // ceiling. So a wall is as high as the ceiling it faces, and above an opening into a higher room the wall from the lower
        // ceiling up to the higher one faces the higher room. Joined in a line while the direction, the heights and the look of
        // the cell's side stay the same. Mesh pieces get no faces: one sees through them.
        internal List<Face> Faces()
        {
            var sides = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            var faces = new List<Face>();
            for (int d = 0; d < 4; d++)
            {
                var s = sides[d];
                bool alongZ = s.x != 0;
                var lines = new Dictionary<(int line, float bottom, float height, string look), List<int>>();
                var lookRoom = new Dictionary<string, Room>();
                foreach (var c in roomOf.Keys)
                {
                    if (full.Contains(c) || grate.Contains(c)) continue;
                    var n = c + s;
                    if (grate.Contains(n)) continue;
                    // Above a low block only the part from its top to the ceiling shows.
                    float bottom = IsFree(c) ? 0 : BlockTop(c), top = Ceiling(c), openLo = 0, openHi = 0;
                    if (IsFree(n)) openHi = Ceiling(n);
                    else if (IsLowBlock(n)) { openLo = BlockTop(n); openHi = Ceiling(n); }
                    var room = roomOf[c];
                    string look = LookOf(room);
                    void Add(float lo, float hi)
                    {
                        if (hi - lo < 0.001f) return;
                        if (!lookRoom.ContainsKey(look)) lookRoom[look] = room;
                        var key = (alongZ ? c.x : c.y, lo, hi - lo, look);
                        if (!lines.TryGetValue(key, out var list)) lines[key] = list = new List<int>();
                        list.Add(alongZ ? c.y : c.x);
                    }
                    if (openHi <= openLo) Add(bottom, top);
                    else { Add(bottom, Mathf.Min(top, openLo)); Add(Mathf.Max(bottom, openHi), top); }
                }
                foreach (var line in lines.OrderBy(l => l.Key.line).ThenBy(l => l.Key.look).ThenBy(l => l.Key.bottom).ThenBy(l => l.Key.height))
                {
                    var v = line.Value; v.Sort();
                    float border = (line.Key.line + (s.x + s.y > 0 ? 1 : 0)) * Cell;
                    var normal = new Vector3(-s.x, 0, -s.y);
                    int start = v[0], prev = v[0];
                    for (int i = 1; i <= v.Count; i++)
                    {
                        if (i < v.Count && v[i] == prev + 1) { prev = v[i]; continue; }
                        float a = start * Cell, b = (prev + 1) * Cell;
                        float y = line.Key.bottom;
                        var from = alongZ ? new Vector3(border, y, a) : new Vector3(a, y, border);
                        var to = alongZ ? new Vector3(border, y, b) : new Vector3(b, y, border);
                        faces.Add(new Face(from, to, normal, line.Key.height, lookRoom[line.Key.look]));
                        if (i < v.Count) start = prev = v[i];
                    }
                }
            }
            return faces;
        }

        // Shortest way over body places in eight directions, without cutting corners. It starts at the body place nearest to
        // from and ends at the reachable one nearest to the target; there is no way when that one is more than 1.2 m away.
        internal List<Vector3> Way(Vector3 from, Vector3 to, bool cardDoorsOpen, bool lockedGatesShut = false)
        {
            var shut = lockedGatesShut ? new HashSet<Vector2Int>(bars.Where(b => b.locked).SelectMany(b => Cells(b.r))) : new HashSet<Vector2Int>();
            var places = new HashSet<Vector2Int>(Body().Where(c => (cardDoorsOpen || !cardDoor.Contains(c)) && !shut.Contains(c)));
            var way = new List<Vector3>();
            if (places.Count == 0) return way;
            var start = Nearest(places, from);
            var distance = new Dictionary<Vector2Int, float> { [start] = 0 };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var open = new SortedSet<(float d, int x, int y)> { (0, start.x, start.y) };
            var done = new HashSet<Vector2Int>();
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top);
                var c = new Vector2Int(top.x, top.y);
                if (!done.Add(c)) continue;
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                    {
                        if (a == 0 && b == 0) continue;
                        var n = new Vector2Int(c.x + a, c.y + b);
                        if (!places.Contains(n) || done.Contains(n)) continue;
                        if (a != 0 && b != 0 && (!places.Contains(new Vector2Int(c.x + a, c.y)) || !places.Contains(new Vector2Int(c.x, c.y + b)))) continue;
                        float d = top.d + (a != 0 && b != 0 ? 1.41421356f : 1f) * Cell;
                        if (distance.TryGetValue(n, out float old) && old <= d) continue;
                        if (distance.ContainsKey(n)) open.Remove((old, n.x, n.y));
                        distance[n] = d; previous[n] = c; open.Add((d, n.x, n.y));
                    }
            }
            var end = Nearest(done, to);
            if (Vector3.Distance(Centre(end), new Vector3(to.x, 0, to.z)) > WayGap) return way;
            for (var c = end; ; c = previous[c])
            {
                way.Add(Centre(c));
                if (c == start) break;
            }
            way.Reverse();
            return way;
        }
    }
}
