using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The handheld paper maps. Each floor's sheet is drawn from that floor's fixed wall collision, so the printed
    // walls, the open corridors and the carrier's dot share one scale. Redraw the sheets after any wall change:
    //   -executeMethod BackroomsPvP.Editor.HandheldMapAssets.Apply   (LabyrinthWallFixAssets.Apply does it too)
    public static class HandheldMapAssets
    {
        // Sheet 1 is today's Floor 1, sheet 2 is Floor 2 and sheet 3 the new Floor 1 (its layout number; its title says FLOOR 1).
        internal const int NewFloor = FloorLayouts.NewFloorOne;
        private static string PicturePath(int floor) => "Assets/BackroomsPvP/Materials/" +
            (floor == 2 ? "FloorTwoMap.png" : floor == NewFloor ? "NewFloorOneMap.png" : "FloorOneMap.png");
        private static string SheetPath(int floor) => "Assets/BackroomsPvP/Settings/" +
            (floor == 2 ? "FloorTwoMapSheet.asset" : floor == NewFloor ? "NewFloorOneMapSheet.asset" : "FloorOneMapSheet.asset");
        private static string NameOf(int floor) => floor == NewFloor ? "the new floor 1" : "floor " + floor;
        private static int TitleOf(int floor) => floor == NewFloor ? 1 : floor;
        private static JourneyFloorLayout LayoutOf(RoomLayout rooms, int floor) => floor == 2 ? rooms.FloorTwoLayout : floor == NewFloor ? rooms.NewFloorLayout : null;
        // The new Floor 1 is about 130 m wide. A taller sheet with a narrower blank band keeps its wall lines 2.2 px wide at 1080p.
        private const float NewSheetHeight = 0.30f, NewWorldMargin = 0.5f;
        private static float MarginOf(int floor) => floor == NewFloor ? NewWorldMargin : WorldMargin;
        // A sheet's heights. Each value is one constant the compiler works out, as before the new floor's sheet: worked out
        // while running, the last digit differs and today's two sheets would change.
        private readonly struct Sizes
        {
            public readonly float Height, Usable, WindowFoot, TitleLine, LegendLine;
            public Sizes(float height, float usable, float windowFoot, float titleLine, float legendLine)
            { Height = height; Usable = usable; WindowFoot = windowFoot; TitleLine = titleLine; LegendLine = legendLine; }
        }
        private static Sizes SizesOf(int floor) => floor == NewFloor
            ? new Sizes(NewSheetHeight, NewSheetHeight - Header - Footer, -NewSheetHeight / 2 + Footer, NewSheetHeight / 2 - Header / 2, -NewSheetHeight / 2 + Footer / 2)
            : new Sizes(SheetHeight, SheetHeight - Header - Footer, -SheetHeight / 2 + Footer, SheetHeight / 2 - Header / 2, -SheetHeight / 2 + Footer / 2);

        // Sheet layout in metres, as it looks at the reading distance.
        private const float SheetHeight = 0.28f, Header = 0.026f, Footer = 0.020f, Side = 0.013f, MinWidth = 0.22f, MaxWidth = 0.36f;
        private const float WorldMargin = 1.2f; // blank band around the outer walls, in world metres
        private const int PictureHeight = 1536;
        private const float TitleHeight = 0.0075f, LetterHeight = 0.010f, LegendHeight = 0.0055f;
        private const float FrameLine = 0.0005f, PaperEdge = 0.0007f, DotEdge = 0.00055f;
        // The provisional shifting-wall symbol, in world metres: a ring around the doorway and dashes along the moving wall.
        private const float RingRadius = 2.4f, RingLine = 0.45f, Doorway = 3f;
        private const float ReferenceGap = 0.006f; // paper distance from a check point to its open-floor and wall samples

        private sealed class Plan
        {
            public int Floor, PictureWidth;
            public (int x0, int z0, int x1, int z1)[] Walls; // millimetres
            public int[] X, Z;
            public bool[,] Wall, Open;
            public Rect World, Window;
            public Vector2 Paper, Shift, ShiftAxis;
            public bool HasShift; // false on a floor without a shifting wall: no symbol, and Shift lies far outside the floor
            public float Scale;
            public FloorMapSheet.Print[] Prints;
            public FloorMapSheet.Reference[] References;
            public string Fingerprint;

            public Vector2 OnPaper(Vector2 world) => new Vector2(Window.xMin + (world.x - World.xMin) * Scale,
                Window.yMin + (world.y - World.yMin) * Scale);

            private static int Lower(int[] edges, int value)
            {
                int i = Array.BinarySearch(edges, value);
                if (i < 0) i = ~i - 1;
                return Mathf.Clamp(i, 0, edges.Length - 2);
            }
            private static int Upper(int[] edges, int value)
            {
                int i = Array.BinarySearch(edges, value);
                return i < 0 ? ~i : i;
            }
            public bool Every(float x0, float z0, float x1, float z1, Func<int, int, bool> test)
            {
                int a = Millimetres(x0), b = Millimetres(x1), c = Millimetres(z0), d = Millimetres(z1);
                if (a < X[0] || b > X[X.Length - 1] || c < Z[0] || d > Z[Z.Length - 1]) return false;
                int i1 = Upper(X, b), j0 = Lower(Z, c), j1 = Upper(Z, d);
                for (int i = Lower(X, a); i < i1; i++)
                for (int j = j0; j < j1; j++)
                    if (!test(i, j)) return false;
                return true;
            }
            public bool IsOpen(float x0, float z0, float x1, float z1) => Every(x0, z0, x1, z1, (i, j) => Open[i, j]);
            public bool IsSolid(float x0, float z0, float x1, float z1) => Every(x0, z0, x1, z1, (i, j) => !Open[i, j] && !Wall[i, j]);
            public bool OpenAt(Vector2 p) => p.x > World.xMin && p.x < World.xMax && p.y > World.yMin && p.y < World.yMax &&
                Open[Lower(X, Millimetres(p.x)), Lower(Z, Millimetres(p.y))];
        }

        private static int Millimetres(float metres) => Mathf.RoundToInt(metres * 1000f);

        [MenuItem("BackroomsPvP/Level/Redraw Handheld Maps")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before redrawing the handheld maps.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            Regenerate(Object.FindAnyObjectByType<RoomTestRun>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            CheckWiring();
        }

        // Redraws every sheet from the open scene and binds them to the run. The caller saves the scene.
        internal static void Regenerate(RoomTestRun run)
        {
            var rooms = run.Session.Rooms;
            run.FloorOneMap = Save(Survey(run, 1));
            if (rooms.FloorTwoLayout != null) OnLayout(rooms.FloorTwoLayout, () => run.FloorTwoMap = Save(Survey(run, 2)));
            RegenerateNewFloor(run);
            Debug.Log("[BPVP-HANDHELD-MAP] Redrew the floor sheets from the fixed walls.");
        }

        // Redraws only the new Floor 1's sheet (NewFloorOneAssets.Author, after it placed the floor's objects).
        internal static void RegenerateNewFloor(RoomTestRun run)
        {
            var rooms = run.Session.Rooms;
            if (rooms.NewFloorLayout != null) OnLayout(rooms.NewFloorLayout, () => run.NewFloorMap = Save(Survey(run, NewFloor)));
            else run.NewFloorMap = null;
            EditorUtility.SetDirty(run);
        }

        // Floor 2 and the new Floor 1 share the scene. Show one for the survey, then put every moved object back exactly as it was saved.
        internal static void OnLayout(JourneyFloorLayout floor, Action work)
        {
            var saved = floor.Placements.Select(p => (p.Target, p.Target.localPosition, p.Target.localRotation)).ToArray();
            floor.Preview(true);
            Physics.SyncTransforms();
            try { work(); }
            finally
            {
                floor.Preview(false);
                foreach (var (target, position, rotation) in saved) { target.localPosition = position; target.localRotation = rotation; }
                Physics.SyncTransforms();
            }
        }

        private static bool IsFixedWall(RoomTestRun run, BoxCollider box, int floor) =>
            FloorMapSheet.IsFixedWall(box, run.Exit != null && run.Exit.DoorLeaf != null ? run.Exit.DoorLeaf.transform : null, floor == NewFloor);

        private static bool Square(Transform t) => Mathf.Abs(t.up.y) > 0.9999f &&
            Mathf.Abs(Mathf.Abs(t.right.x) + Mathf.Abs(t.right.z) - 1) < 0.001f;

        // Reads the shown floor: walls, walkable cells, sheet frame, labels and check points.
        // With sourcesOnly it stops after the walls and the fingerprint.
        private static Plan Survey(RoomTestRun run, int floor, bool sourcesOnly = false)
        {
            var rooms = run.Session.Rooms;
            var sectors = floor == 2 ? rooms.FloorTwoVoiceBounds : floor == NewFloor ? rooms.NewFloorVoiceBounds : rooms.VoiceBounds;
            var layout = LayoutOf(rooms, floor);
            if (sectors == null || !sectors.TryGetMapExtent(0, out var footprint) || !Square(sectors.transform))
                throw new InvalidOperationException("Handheld map: " + NameOf(floor) + " needs authored sector regions square to the world axes.");
            Rect Area(Bounds local)
            {
                Vector3 a = sectors.transform.TransformPoint(local.min), b = sectors.transform.TransformPoint(local.max);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
            Physics.SyncTransforms();
            var area = Area(footprint);
            var plan = new Plan { Floor = floor };
            var walls = new List<(int x0, int z0, int x1, int z1)>();
            foreach (var box in Object.FindObjectsByType<BoxCollider>())
            {
                if (!IsFixedWall(run, box, floor)) continue;
                var b = box.bounds;
                if (b.max.x < area.xMin - 1 || b.min.x > area.xMax + 1 || b.max.z < area.yMin - 1 || b.min.z > area.yMax + 1) continue;
                if (!Square(box.transform))
                    throw new InvalidOperationException("Handheld map: wall is not square to the world axes: " + box.name + " " + b.center);
                walls.Add((Millimetres(b.min.x), Millimetres(b.min.z), Millimetres(b.max.x), Millimetres(b.max.z)));
            }
            if (walls.Count == 0) throw new InvalidOperationException("Handheld map: " + NameOf(floor) + " has no fixed walls.");
            plan.Walls = walls.Distinct().OrderBy(w => w.x0).ThenBy(w => w.z0).ThenBy(w => w.x1).ThenBy(w => w.z1).ToArray();

            // A saved sheet is stale when one of its sources changes: a wall, the shifting-wall doorway or a sector region.
            plan.HasShift = layout == null || !layout.HidesShiftingWall;
            if (plan.HasShift)
            {
                if (!run.HasWallFrame) throw new InvalidOperationException("Handheld map: the shifting-wall doorway anchor is missing.");
                plan.Shift = Flat(run.WallFrame.position);
                plan.ShiftAxis = Flat(run.WallFrame.forward).normalized;
            }
            else { plan.Shift = Vector2.one * 1e6f; plan.ShiftAxis = Vector2.right; }
            var regions = new List<(int id, Rect area)>();
            for (int id = 1; id <= FloorCommunicationDefinition.MaximumId; id++)
                if (sectors.TryGetMapExtent(id, out var extent)) regions.Add((id, Area(extent)));
            if (regions.Count == 0) throw new InvalidOperationException("Handheld map: " + NameOf(floor) + " has no sectors.");
            using (var hash = SHA256.Create())
            {
                string source = "floor " + floor + "\n" + string.Join("\n", plan.Walls.Select(w => w.x0 + "," + w.z0 + "," + w.x1 + "," + w.z1)) +
                    (plan.HasShift ? "\nshift " + Millimetres(plan.Shift.x) + "," + Millimetres(plan.Shift.y) + "," + Millimetres(plan.ShiftAxis.x) + "," + Millimetres(plan.ShiftAxis.y) :
                        "\nno shifting wall") +
                    "\n" + string.Join("\n", regions.Select(r => r.id + ":" + Millimetres(r.area.xMin) + "," + Millimetres(r.area.yMin) + "," +
                        Millimetres(r.area.xMax) + "," + Millimetres(r.area.yMax)));
                plan.Fingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(source))).Replace("-", "");
            }
            if (sourcesOnly) return plan;

            // Compressed grid: every wall edge is a cell edge, so the drawing has no rounding gaps.
            int margin = Millimetres(MarginOf(floor));
            int left = plan.Walls.Min(w => w.x0) - margin, right = plan.Walls.Max(w => w.x1) + margin;
            int bottom = plan.Walls.Min(w => w.z0) - margin, top = plan.Walls.Max(w => w.z1) + margin;
            plan.X = plan.Walls.SelectMany(w => new[] { w.x0, w.x1 }).Concat(new[] { left, right }).Distinct().OrderBy(v => v).ToArray();
            plan.Z = plan.Walls.SelectMany(w => new[] { w.z0, w.z1 }).Concat(new[] { bottom, top }).Distinct().OrderBy(v => v).ToArray();
            plan.World = Rect.MinMaxRect(left / 1000f, bottom / 1000f, right / 1000f, top / 1000f);
            int width = plan.X.Length - 1, depth = plan.Z.Length - 1;
            plan.Wall = new bool[width, depth];
            plan.Open = new bool[width, depth];
            foreach (var w in plan.Walls)
            {
                int i1 = Array.BinarySearch(plan.X, w.x1), j0 = Array.BinarySearch(plan.Z, w.z0), j1 = Array.BinarySearch(plan.Z, w.z1);
                for (int i = Array.BinarySearch(plan.X, w.x0); i < i1; i++)
                for (int j = j0; j < j1; j++) plan.Wall[i, j] = true;
            }

            // Walkable floor is what a survivor can reach from the entry. Everything else inside the frame is solid ground.
            var entries = Enumerable.Range(0, 4).Select(i => layout != null ? layout.Entries[i] : rooms.PvpEntries.Anchor(i))
                .Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
            (int i, int j) Cell(Vector2 p)
            {
                int i = Array.BinarySearch(plan.X, Millimetres(p.x)), j = Array.BinarySearch(plan.Z, Millimetres(p.y));
                return (Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, width - 1), Mathf.Clamp(j < 0 ? ~j - 1 : j, 0, depth - 1));
            }
            var start = Cell(entries[0]);
            if (plan.Wall[start.i, start.j]) throw new InvalidOperationException("Handheld map: a survivor entry of " + NameOf(floor) + " stands in a wall.");
            var frontier = new Stack<(int i, int j)>();
            plan.Open[start.i, start.j] = true;
            frontier.Push(start);
            while (frontier.Count > 0)
            {
                var (i, j) = frontier.Pop();
                if (i == 0 || j == 0 || i == width - 1 || j == depth - 1)
                    throw new InvalidOperationException("Handheld map: the walls of " + NameOf(floor) + " do not enclose the walkable area near x=" +
                        plan.X[i] / 1000f + " z=" + plan.Z[j] / 1000f + ".");
                Visit(i + 1, j); Visit(i - 1, j); Visit(i, j + 1); Visit(i, j - 1);
            }
            void Visit(int i, int j)
            {
                if (plan.Wall[i, j] || plan.Open[i, j]) return;
                plan.Open[i, j] = true;
                frontier.Push((i, j));
            }
            var stands = entries.Concat(new[] { Flat(run.Terminal.StandingFeet), Flat(run.CctvStationUsePosition) }).ToArray();
            foreach (var stand in stands)
                if (!plan.OpenAt(stand)) throw new InvalidOperationException("Handheld map: an authored standing place on " + NameOf(floor) +
                    " is outside the drawn walkable area: " + stand);

            // Sheet frame: one scale for both axes.
            var sizes = SizesOf(floor);
            plan.Scale = Mathf.Min(sizes.Usable / plan.World.height, (MaxWidth - 2 * Side) / plan.World.width);
            var window = new Vector2(plan.World.width, plan.World.height) * plan.Scale;
            plan.Paper = new Vector2(Mathf.Max(MinWidth, window.x + 2 * Side), sizes.Height);
            plan.Window = new Rect(-window.x / 2, sizes.WindowFoot + (sizes.Usable - window.y) / 2, window.x, window.y);
            plan.PictureWidth = Mathf.RoundToInt(plan.Paper.x / plan.Paper.y * PictureHeight / 4f) * 4;

            // Printed text. Each sector letter sits on solid ground, where the dot never goes.
            var prints = new List<FloorMapSheet.Print>
            {
                new FloorMapSheet.Print { Text = "SECTOR MAP  /  FLOOR " + TitleOf(floor), Height = TitleHeight, Anchor = TextAnchor.MiddleLeft,
                    Position = new Vector2(-plan.Paper.x / 2 + Side, sizes.TitleLine) },
                new FloorMapSheet.Print { Text = "N", Height = TitleHeight, Anchor = TextAnchor.MiddleRight,
                    Position = new Vector2(plan.Paper.x / 2 - Side - 0.010f, sizes.TitleLine) },
                new FloorMapSheet.Print { Text = "YOU", Height = LegendHeight, Anchor = TextAnchor.MiddleLeft,
                    Position = new Vector2(LegendDot + 0.007f, sizes.LegendLine) },
            };
            if (plan.HasShift)
                prints.Add(new FloorMapSheet.Print { Text = "SHIFTING WALL", Height = LegendHeight, Anchor = TextAnchor.MiddleLeft,
                    Position = new Vector2(LegendRing + 0.008f, sizes.LegendLine) });
            foreach (var (id, region) in regions)
            {
                var shown = Rect.MinMaxRect(Mathf.Max(region.xMin, plan.World.xMin), Mathf.Max(region.yMin, plan.World.yMin),
                    Mathf.Min(region.xMax, plan.World.xMax), Mathf.Min(region.yMax, plan.World.yMax));
                if (shown.width <= 1 || shown.height <= 1)
                    throw new InvalidOperationException("Handheld map: sector " + (char)('A' + id - 1) + " lies outside the walls of " + NameOf(floor) + ".");
                prints.Add(new FloorMapSheet.Print { Text = ((char)('A' + id - 1)).ToString(), Height = LetterHeight, Anchor = TextAnchor.MiddleCenter,
                    Position = plan.OnPaper(LetterPlace(plan, rooms, id, shown)) });
            }
            plan.Prints = prints.ToArray();
            plan.References = References(plan, entries);
            return plan;
        }

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        private const float LegendDot = -0.058f, LegendRing = -0.010f;

        // The clearest solid spot for a sector letter: as near the middle of the sector as the walls allow.
        private static Vector2 LetterPlace(Plan plan, RoomLayout rooms, int sector, Rect shown)
        {
            float height = LetterHeight / plan.Scale;
            foreach (float pad in new[] { 2f, 1.4f, 0.8f, 0.3f })
            {
                float halfWidth = 0.5f * height + pad, halfHeight = 0.5f * height + pad;
                float best = float.PositiveInfinity;
                var place = Vector2.zero;
                for (float x = Mathf.Ceil((shown.xMin + 0.5f) * 2) / 2; x <= shown.xMax - 0.5f; x += 0.5f)
                for (float z = Mathf.Ceil((shown.yMin + 0.5f) * 2) / 2; z <= shown.yMax - 0.5f; z += 0.5f)
                {
                    float distance = (new Vector2(x, z) - shown.center).sqrMagnitude;
                    if (distance >= best || !plan.IsSolid(x - halfWidth, z - halfHeight, x + halfWidth, z + halfHeight) ||
                        !rooms.TryGetVoiceProfile(new Vector3(x, 0.1f, z), plan.Floor, out int room, out _) || room != sector) continue;
                    best = distance;
                    place = new Vector2(x, z);
                }
                if (!float.IsPositiveInfinity(best)) return place;
            }
            throw new InvalidOperationException("Handheld map: no solid ground for the sector " + (char)('A' + sector - 1) + " letter on " + NameOf(plan.Floor) + ".");
        }

        // Four walkable check points per floor, spread over the sheet: two in corridors and two at junctions.
        // They are chosen from the walls, so they move with a wall change.
        private static FloorMapSheet.Reference[] References(Plan plan, Vector2[] entries)
        {
            var directions = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            float Arm(Vector2 p, Vector2 d)
            {
                const float step = 0.25f, half = 0.4f;
                int n = 0;
                while (n < 48)
                {
                    var end = p + d * ((n + 1) * step);
                    bool open = d.x != 0 ? plan.IsOpen(Mathf.Min(p.x, end.x), p.y - half, Mathf.Max(p.x, end.x), p.y + half)
                        : plan.IsOpen(p.x - half, Mathf.Min(p.y, end.y), p.x + half, Mathf.Max(p.y, end.y));
                    if (!open) break;
                    n++;
                }
                return n * step;
            }
            float Diagonal(Vector2 p, Vector2 d)
            {
                int n = 0;
                while (n < 40 && plan.OpenAt(p + d * ((n + 1) * 0.25f))) n++;
                return n * 0.25f * Mathf.Sqrt(2);
            }
            var corridors = new List<(Vector2 p, int along)>();
            var junctions = new List<(Vector2 p, int along)>();
            var world = plan.World;
            for (float x = Mathf.Ceil(world.xMin * 2) / 2; x <= world.xMax; x += 0.5f)
            for (float z = Mathf.Ceil(world.yMin * 2) / 2; z <= world.yMax; z += 0.5f)
            {
                var p = new Vector2(x, z);
                // Fixture targets stay clear of the shifting wall's swept path and of the round-start places.
                if (!plan.IsOpen(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f) || (p - plan.Shift).magnitude < 6 ||
                    entries.Any(e => (p - e).magnitude < 4)) continue;
                // The new Floor 1 has low blocks that are no walls: a check point is a place where a body stands free.
                if (plan.Floor == NewFloor && Physics.CheckCapsule(new Vector3(x, 0.55f, z), new Vector3(x, 1.75f, z), 0.35f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var arms = directions.Select(d => Arm(p, d)).ToArray();
                int longest = 0;
                for (int i = 1; i < 4; i++) if (arms[i] > arms[longest]) longest = i;
                int blocked = new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) }.Count(d => Diagonal(p, d) <= 6);
                if (arms.Count(a => a >= 6) >= 3 && blocked >= 3) junctions.Add((p, longest));
                bool east = arms[0] >= 6 && arms[1] >= 6 && arms[2] + arms[3] <= 8 && Mathf.Abs(arms[2] - arms[3]) <= 0.5f;
                bool north = arms[2] >= 6 && arms[3] >= 6 && arms[0] + arms[1] <= 8 && Mathf.Abs(arms[0] - arms[1]) <= 0.5f;
                if (east || north) corridors.Add((p, longest));
            }
            var chosen = new List<FloorMapSheet.Reference>();
            foreach (var (name, junction, u, v) in new[] { ("Junction south-west", true, 0.25f, 0.25f), ("Corridor south-east", false, 0.75f, 0.25f),
                ("Corridor north-west", false, 0.25f, 0.75f), ("Junction north-east", true, 0.75f, 0.75f) })
            {
                var pool = junction ? junctions : corridors;
                if (pool.Count == 0) throw new InvalidOperationException("Handheld map: " + NameOf(plan.Floor) + " has no " + (junction ? "junction" : "corridor") + " to check the dot at.");
                var target = new Vector2(world.xMin + world.width * u, world.yMin + world.height * v);
                var pick = pool.OrderBy(c => (c.p - target).sqrMagnitude).ThenBy(c => c.p.x).ThenBy(c => c.p.y).First();
                float gap = ReferenceGap / plan.Scale;
                chosen.Add(new FloorMapSheet.Reference { Name = name, Junction = junction, World = pick.p, Paper = plan.OnPaper(pick.p),
                    OpenPaper = plan.OnPaper(pick.p + directions[pick.along] * gap), WallPaper = plan.OnPaper(WallBeside(plan, pick.p, gap)) });
            }
            return chosen.ToArray();
        }

        // The nearest point on a wall's centre line that the dot does not cover.
        private static Vector2 WallBeside(Plan plan, Vector2 p, float gap)
        {
            float best = float.PositiveInfinity;
            var place = Vector2.zero;
            foreach (var w in plan.Walls)
            {
                bool east = w.x1 - w.x0 >= w.z1 - w.z0;
                float lo = (east ? w.x0 : w.z0) / 1000f + 0.5f, hi = (east ? w.x1 : w.z1) / 1000f - 0.5f;
                float line = (east ? w.z0 + w.z1 : w.x0 + w.x1) / 2000f, along = east ? p.x : p.y, across = (east ? p.y : p.x) - line;
                if (hi - lo < 0.2f) continue;
                var stops = new List<float> { Mathf.Clamp(along, lo, hi) };
                if (Mathf.Abs(across) < gap)
                {
                    float slide = Mathf.Sqrt(gap * gap - across * across) + 0.001f;
                    stops.Add(along + slide); stops.Add(along - slide);
                }
                foreach (float stop in stops)
                {
                    if (stop < lo || stop > hi) continue;
                    var q = east ? new Vector2(stop, line) : new Vector2(line, stop);
                    float distance = (q - p).magnitude;
                    if (distance < gap || distance >= best || (q - plan.Shift).magnitude < RingRadius + 1.1f) continue;
                    best = distance;
                    place = q;
                }
            }
            if (float.IsPositiveInfinity(best)) throw new InvalidOperationException("Handheld map: no wall beside the check point " + p);
            return place;
        }

        // ---- Drawing. Layers hold coverage (0..1) per pixel; rows run bottom to top like the sheet's UVs.
        private sealed class Canvas
        {
            public readonly int Width, Height;
            public readonly float[] Ground, Ink, Symbol, Dot;
            private readonly float sx, sy, halfX, halfY;

            public Canvas(int width, int height, Vector2 paper)
            {
                Width = width; Height = height;
                sx = width / paper.x; sy = height / paper.y; halfX = paper.x / 2; halfY = paper.y / 2;
                Ground = new float[width * height]; Ink = new float[width * height];
                Symbol = new float[width * height]; Dot = new float[width * height];
            }

            public float U(float x) => (x + halfX) * sx;
            public float V(float y) => (y + halfY) * sy;

            // Exact area coverage of an axis-aligned box given in pixels. Boxes that share an edge add up to one.
            public void Pixels(float[] layer, float u0, float v0, float u1, float v1)
            {
                u0 = Mathf.Max(u0, 0); v0 = Mathf.Max(v0, 0); u1 = Mathf.Min(u1, Width); v1 = Mathf.Min(v1, Height);
                if (u1 <= u0 || v1 <= v0) return;
                int c0 = Mathf.FloorToInt(u0), c1 = Mathf.CeilToInt(u1), r0 = Mathf.FloorToInt(v0), r1 = Mathf.CeilToInt(v1);
                for (int r = r0; r < r1; r++)
                {
                    float rows = Mathf.Min(v1, r + 1) - Mathf.Max(v0, r);
                    for (int c = c0; c < c1; c++)
                        layer[r * Width + c] = Mathf.Min(1, layer[r * Width + c] + rows * (Mathf.Min(u1, c + 1) - Mathf.Max(u0, c)));
                }
            }

            public void Box(float[] layer, float x0, float y0, float x1, float y1) => Pixels(layer, U(x0), V(y0), U(x1), V(y1));

            // A smooth-edged shape from its distance function (paper metres, negative inside).
            private void Shape(float[] layer, Vector2 min, Vector2 max, Func<Vector2, float> distance)
            {
                float scale = (sx + sy) / 2;
                int c0 = Mathf.Max(0, Mathf.FloorToInt(U(min.x)) - 1), c1 = Mathf.Min(Width, Mathf.CeilToInt(U(max.x)) + 1);
                int r0 = Mathf.Max(0, Mathf.FloorToInt(V(min.y)) - 1), r1 = Mathf.Min(Height, Mathf.CeilToInt(V(max.y)) + 1);
                for (int r = r0; r < r1; r++)
                for (int c = c0; c < c1; c++)
                {
                    float cover = Mathf.Clamp01(0.5f - distance(new Vector2((c + 0.5f) / sx - halfX, (r + 0.5f) / sy - halfY)) * scale);
                    if (cover > layer[r * Width + c]) layer[r * Width + c] = cover;
                }
            }

            public void Disc(float[] layer, Vector2 centre, float radius) =>
                Shape(layer, centre - Vector2.one * radius, centre + Vector2.one * radius, p => (p - centre).magnitude - radius);

            public void Ring(float[] layer, Vector2 centre, float radius, float line) =>
                Shape(layer, centre - Vector2.one * (radius + line), centre + Vector2.one * (radius + line),
                    p => Mathf.Abs((p - centre).magnitude - radius) - line / 2);

            // A straight stroke with round or square ends.
            public void Line(float[] layer, Vector2 a, Vector2 b, float line, bool round)
            {
                var along = (b - a).normalized;
                float length = (b - a).magnitude;
                var pad = Vector2.one * line;
                Shape(layer, Vector2.Min(a, b) - pad, Vector2.Max(a, b) + pad, p =>
                {
                    float t = Vector2.Dot(p - a, along), side = Mathf.Abs((p - a).x * along.y - (p - a).y * along.x);
                    if (round) return (p - (a + along * Mathf.Clamp(t, 0, length))).magnitude - line / 2;
                    return Mathf.Max(side - line / 2, Mathf.Max(-t, t - length));
                });
            }

            public Color32[] Compose()
            {
                var pixels = new Color32[Width * Height];
                Color paper = FloorMapSheet.PaperColor, ground = FloorMapSheet.GroundColor, ink = FloorMapSheet.InkColor,
                    symbol = FloorMapSheet.SymbolColor, dot = FloorMapSheet.DotColor;
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.Lerp(Color.Lerp(Color.Lerp(Color.Lerp(paper, ground, Ground[i]), ink, Ink[i]), symbol, Symbol[i]), dot, Dot[i]);
                return pixels;
            }
        }

        private static Color32[] Draw(Plan plan)
        {
            var canvas = new Canvas(plan.PictureWidth, PictureHeight, plan.Paper);
            float halfX = plan.Paper.x / 2, halfY = plan.Paper.y / 2;
            // A slightly darker paper edge.
            canvas.Box(canvas.Ground, -halfX, -halfY, halfX, -halfY + PaperEdge);
            canvas.Box(canvas.Ground, -halfX, halfY - PaperEdge, halfX, halfY);
            canvas.Box(canvas.Ground, -halfX, -halfY + PaperEdge, -halfX + PaperEdge, halfY - PaperEdge);
            canvas.Box(canvas.Ground, halfX - PaperEdge, -halfY + PaperEdge, halfX, halfY - PaperEdge);

            // The floor: walls in ink, solid ground shaded, walkable floor left as blank paper.
            var u = plan.X.Select(x => canvas.U(plan.OnPaper(new Vector2(x / 1000f, 0)).x)).ToArray();
            var v = plan.Z.Select(z => canvas.V(plan.OnPaper(new Vector2(0, z / 1000f)).y)).ToArray();
            for (int i = 0; i < u.Length - 1; i++)
            for (int j = 0; j < v.Length - 1; j++)
            {
                if (plan.Wall[i, j]) canvas.Pixels(canvas.Ink, u[i], v[j], u[i + 1], v[j + 1]);
                else if (!plan.Open[i, j]) canvas.Pixels(canvas.Ground, u[i], v[j], u[i + 1], v[j + 1]);
            }
            var w = plan.Window;
            float h = FrameLine / 2;
            canvas.Box(canvas.Ink, w.xMin - h, w.yMin - h, w.xMax + h, w.yMin + h);
            canvas.Box(canvas.Ink, w.xMin - h, w.yMax - h, w.xMax + h, w.yMax + h);
            canvas.Box(canvas.Ink, w.xMin - h, w.yMin + h, w.xMin + h, w.yMax - h);
            canvas.Box(canvas.Ink, w.xMax - h, w.yMin + h, w.xMax + h, w.yMax - h);

            // Shifting wall: a ring around the doorway and three dashes where the wall moves.
            var shift = plan.OnPaper(plan.Shift);
            if (plan.HasShift) canvas.Ring(canvas.Symbol, shift, RingRadius * plan.Scale, RingLine * plan.Scale);
            for (int dash = 0; plan.HasShift && dash < 3; dash++)
            {
                float start = (-Doorway / 2 + dash * Doorway * 0.4f) * plan.Scale, end = start + Doorway * 0.2f * plan.Scale;
                canvas.Line(canvas.Symbol, shift + plan.ShiftAxis * start, shift + plan.ShiftAxis * end, LabyrinthWallFixAssets.Thickness * plan.Scale, false);
            }

            // North arrow beside the printed N.
            float arrowX = halfX - Side - 0.004f, tip = halfY - 0.005f, tail = halfY - Header + 0.005f;
            canvas.Line(canvas.Ink, new Vector2(arrowX, tail), new Vector2(arrowX, tip), 0.0009f, true);
            canvas.Line(canvas.Ink, new Vector2(arrowX, tip), new Vector2(arrowX - 0.0032f, tip - 0.0052f), 0.0009f, true);
            canvas.Line(canvas.Ink, new Vector2(arrowX, tip), new Vector2(arrowX + 0.0032f, tip - 0.0052f), 0.0009f, true);

            // Legend samples: the carrier's dot and the shifting-wall symbol.
            float legendY = -halfY + Footer / 2;
            var sample = new Vector2(LegendDot, legendY);
            canvas.Disc(canvas.Ink, sample, FloorMapSheet.DotDiameter / 2 + DotEdge);
            canvas.Disc(canvas.Dot, sample, FloorMapSheet.DotDiameter / 2);
            sample = new Vector2(LegendRing, legendY);
            if (plan.HasShift) canvas.Ring(canvas.Symbol, sample, 0.0034f, 0.0009f);
            for (int dash = -1; plan.HasShift && dash <= 1; dash++)
                canvas.Box(canvas.Symbol, sample.x - 0.00045f, sample.y + dash * 0.0017f - 0.0005f, sample.x + 0.00045f, sample.y + dash * 0.0017f + 0.0005f);
            return canvas.Compose();
        }

        private static FloorMapSheet Save(Plan plan)
        {
            string picturePath = PicturePath(plan.Floor), sheetPath = SheetPath(plan.Floor);
            var texture = new Texture2D(plan.PictureWidth, PictureHeight, TextureFormat.RGB24, false);
            byte[] png;
            try
            {
                texture.SetPixels32(Draw(plan));
                texture.Apply();
                png = texture.EncodeToPNG();
            }
            finally { Object.DestroyImmediate(texture); }
            if (!File.Exists(picturePath) || !File.ReadAllBytes(picturePath).SequenceEqual(png)) File.WriteAllBytes(picturePath, png);
            AssetDatabase.ImportAsset(picturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(picturePath);
            if (!Imported(importer))
            {
                // Mip maps and trilinear filtering keep the thin wall lines smooth at every window size.
                importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None; importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            var sheet = AssetDatabase.LoadAssetAtPath<FloorMapSheet>(sheetPath);
            if (sheet == null)
            {
                sheet = ScriptableObject.CreateInstance<FloorMapSheet>();
                AssetDatabase.CreateAsset(sheet, sheetPath);
            }
            sheet.Floor = plan.Floor;
            sheet.Picture = AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath);
            sheet.PaperSize = plan.Paper; sheet.World = plan.World; sheet.Window = plan.Window; sheet.ShiftingWall = plan.HasShift ? plan.Shift : Vector2.zero;
            sheet.Prints = plan.Prints; sheet.References = plan.References; sheet.WallFingerprint = plan.Fingerprint;
            EditorUtility.SetDirty(sheet);
            Debug.Log($"[BPVP-HANDHELD-MAP] {(plan.Floor == NewFloor ? "The new Floor 1" : "Floor " + plan.Floor)}: {plan.Walls.Length} walls, sheet {plan.Paper.x * 1000:F0} x {plan.Paper.y * 1000:F0} mm, " +
                $"{plan.Scale * 1000:F2} mm per metre, picture {plan.PictureWidth} x {PictureHeight}.");
            return sheet;
        }

        private static bool Imported(TextureImporter importer) => importer.textureType == TextureImporterType.Default && importer.sRGBTexture &&
            importer.alphaSource == TextureImporterAlphaSource.None && importer.npotScale == TextureImporterNPOTScale.None &&
            importer.mipmapEnabled && importer.filterMode == FilterMode.Trilinear && importer.anisoLevel == 4 &&
            importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize == 4096 &&
            importer.textureCompression == TextureImporterCompression.CompressedHQ;

        // ---- Checks.
        [MenuItem("BackroomsPvP/Checks/Run Handheld Map Checks")]
        public static void CheckWiring()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Handheld map: " + why); }
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            Check(run.HasMapSheets && run.FloorOneMap != run.FloorTwoMap, "both floor sheets are bound and valid");
            bool newFloor = rooms.NewFloorLayout != null;
            if (newFloor)
            {
                // The new Floor 1 has its own sheet: another floor's sheet or none stops every round.
                var three = run.NewFloorMap;
                Check(three != null && three != run.FloorOneMap && three != run.FloorTwoMap && three.IsFor(NewFloor), "the new Floor 1 has its own sheet (run BackroomsPvP > Level > Put New Floor 1 Into The Scene)");
                run.NewFloorMap = run.FloorOneMap;
                bool refused = !run.HasMapSheets;
                run.NewFloorMap = null;
                refused &= !run.HasMapSheets;
                run.NewFloorMap = three;
                Check(refused && run.HasMapSheets, "a missing or wrong-floor sheet for the new Floor 1 is rejected");
            }
            var two = run.FloorTwoMap;
            run.FloorTwoMap = run.FloorOneMap;
            bool rejected = !run.HasMapSheets;
            run.FloorTwoMap = null;
            rejected &= !run.HasMapSheets;
            run.FloorTwoMap = two;
            Check(rejected && run.HasMapSheets, "a missing or wrong-floor sheet is rejected");
            string summary = Verify(run, 1, run.FloorOneMap, Check);
            OnLayout(rooms.FloorTwoLayout, () => summary += "; " + Verify(run, 2, run.FloorTwoMap, Check));
            if (newFloor) OnLayout(rooms.NewFloorLayout, () => summary += "; " + Verify(run, NewFloor, run.NewFloorMap, Check));
            Debug.Log("[BPVP-HANDHELD-MAP-CHECKS] PASS checks=" + checks + "; " + summary +
                ". Pictures match the fixed walls, the dot frame matches the pictures, and a changed wall makes a sheet stale. Human readability remains separate.");
        }

        private static string Verify(RoomTestRun run, int floor, FloorMapSheet sheet, Action<bool, string> check)
        {
            string name = NameOf(floor) + ": ";
            const string redraw = " (run BackroomsPvP > Level > Redraw Handheld Maps)";
            var plan = Survey(run, floor);
            check(sheet.WallFingerprint == plan.Fingerprint, name + "sheet was drawn from the current walls, sectors and shifting wall" + redraw);
            // Control: a fixed wall that grows by ten centimetres makes the saved sheet stale. The wall is put back at once.
            var grown = Object.FindObjectsByType<BoxCollider>().First(box => IsFixedWall(run, box, floor) && plan.Walls.Contains(
                (Millimetres(box.bounds.min.x), Millimetres(box.bounds.min.z), Millimetres(box.bounds.max.x), Millimetres(box.bounds.max.z))));
            Vector3 size = grown.size, stretch = grown.transform.lossyScale;
            string changed;
            try
            {
                grown.size = size + (Mathf.Abs(size.x * stretch.x) > Mathf.Abs(size.z * stretch.z)
                    ? Vector3.right / Mathf.Abs(stretch.x) : Vector3.forward / Mathf.Abs(stretch.z)) * 0.1f;
                Physics.SyncTransforms();
                changed = Survey(run, floor, true).Fingerprint;
            }
            finally { grown.size = size; Physics.SyncTransforms(); }
            check(changed != sheet.WallFingerprint && Survey(run, floor, true).Fingerprint == sheet.WallFingerprint,
                name + "a wall that grows by ten centimetres makes the saved sheet stale");
            bool Near(Vector2 a, Vector2 b) => (a - b).magnitude < 1e-5f;
            bool Same(Rect a, Rect b) => Near(a.min, b.min) && Near(a.max, b.max);
            check(Near(sheet.PaperSize, plan.Paper) && Same(sheet.World, plan.World) && Same(sheet.Window, plan.Window) &&
                Mathf.Abs(sheet.Scale - plan.Scale) < 1e-7f, name + "saved frame matches the walls" + redraw);
            check(Mathf.Abs(sheet.Window.height / sheet.World.height - sheet.Window.width / sheet.World.width) < 1e-7f,
                name + "one scale on both axes");
            check(sheet.PaperSize.y <= 0.30f && sheet.PaperSize.x <= MaxWidth + 0.0001f, name + "sheet fits the first-person view");
            if (plan.HasShift) check(Near(sheet.ShiftingWall, Flat(run.WallFrame.position)), name + "shifting-wall symbol sits on the doorway anchor");
            else check(sheet.ShiftingWall == Vector2.zero && !sheet.Prints.Any(p => p.Text.Contains("SHIFTING")), name + "no shifting wall is printed (decision 129)" + redraw);
            check(sheet.Prints.Length == plan.Prints.Length && sheet.Prints.Zip(plan.Prints, (a, b) => a.Text == b.Text && a.Anchor == b.Anchor &&
                Near(a.Position, b.Position) && Mathf.Abs(a.Height - b.Height) < 1e-6f).All(same => same), name + "printed labels match" + redraw);
            check(sheet.References.Length == 4 && sheet.References.Zip(plan.References, (a, b) => a.Name == b.Name && a.Junction == b.Junction &&
                Near(a.World, b.World) && Near(a.Paper, b.Paper) && Near(a.OpenPaper, b.OpenPaper) && Near(a.WallPaper, b.WallPaper)).All(same => same),
                name + "check points match" + redraw);

            // The saved picture is exactly what the generator draws from the walls now.
            string path = AssetDatabase.GetAssetPath(sheet.Picture);
            check(path == PicturePath(floor) && Imported((TextureImporter)AssetImporter.GetAtPath(path)), name + "picture asset and import settings");
            var decoded = new Texture2D(2, 2, TextureFormat.RGB24, false);
            Color32[] saved;
            try
            {
                check(decoded.LoadImage(File.ReadAllBytes(path)) && decoded.width == plan.PictureWidth && decoded.height == PictureHeight,
                    name + "picture size" + redraw);
                saved = decoded.GetPixels32();
            }
            finally { Object.DestroyImmediate(decoded); }
            var drawn = Draw(plan);
            int different = 0;
            for (int i = 0; i < drawn.Length; i++)
                if (drawn[i].r != saved[i].r || drawn[i].g != saved[i].g || drawn[i].b != saved[i].b) different++;
            check(different == 0, name + different + " picture pixels differ from the current walls" + redraw);
            check(sheet.Picture.width == plan.PictureWidth && sheet.Picture.height == PictureHeight && sheet.Picture.mipmapCount > 1,
                name + "imported picture keeps its size and mip maps");

            // From here on only the saved sheet is used, the way the player uses it: world -> paper -> picture.
            bool Is(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;
            Color32 Printed(Vector2 paper) => saved[
                Mathf.Clamp(Mathf.FloorToInt((paper.y / sheet.PaperSize.y + 0.5f) * PictureHeight), 0, PictureHeight - 1) * plan.PictureWidth +
                Mathf.Clamp(Mathf.FloorToInt((paper.x / sheet.PaperSize.x + 0.5f) * plan.PictureWidth), 0, plan.PictureWidth - 1)];
            Vector2 ToWorld(Vector2 paper) => sheet.World.min + (paper - sheet.Window.min) / sheet.Scale;
            Vector3 Feet(Vector2 world) => new Vector3(world.x, 0.1f, world.y);
            bool InWall(Vector2 world) => Physics.OverlapSphere(new Vector3(world.x, 1.5f, world.y), 0.001f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => IsFixedWall(run, c as BoxCollider, floor));
            // The nearest fixed wall ahead of a walker 0.8 m wide.
            float WallAhead(Vector2 world, Vector2 direction) => new[] { -0.4f, 0f, 0.4f }.Min(side =>
                Physics.RaycastAll(new Vector3(world.x - direction.y * side, 1.5f, world.y + direction.x * side), new Vector3(direction.x, 0, direction.y), 12f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(hit => IsFixedWall(run, hit.collider as BoxCollider, floor)).Select(hit => hit.distance).DefaultIfEmpty(12f).Min());
            Physics.SyncTransforms();

            // Every sampled place: ink on the picture means a wall collider there, and blank or shaded paper means none.
            // A sample counts when the pixels around it agree, which keeps it a pixel away from every drawn edge.
            int ink = 0, clear = 0;
            float pixel = sheet.PaperSize.y / PictureHeight;
            var collision = new List<bool>();
            // Counts the sampled places where the picture, read through misprint, disagrees with the wall collision.
            int Disagreements(Func<Vector2, Vector2> misprint)
            {
                bool first = collision.Count == 0;
                int differ = 0, sample = 0;
                // The step does not divide the half-metre wall lines, so the samples fall inside walls, beside them and far from them.
                for (float x = sheet.World.xMin + 0.61f; x < sheet.World.xMax - 0.6f; x += 0.37f)
                for (float z = sheet.World.yMin + 0.61f; z < sheet.World.yMax - 0.6f; z += 0.37f)
                {
                    var world = new Vector2(x, z);
                    if (first) collision.Add(InWall(world));
                    bool wall = collision[sample++];
                    var paper = misprint(sheet.OnPaper(Feet(world)));
                    var colour = Printed(paper);
                    bool printedWall = Is(colour, FloorMapSheet.InkColor);
                    if (!printedWall && !Is(colour, FloorMapSheet.PaperColor) && !Is(colour, FloorMapSheet.GroundColor)) continue; // symbol or frame
                    bool even = true;
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++) even &= Is(colour, Printed(paper + new Vector2(dx, dy) * pixel));
                    if (!even) continue;
                    if (first) { if (printedWall) ink++; else clear++; }
                    if (printedWall != wall) differ++;
                }
                return differ;
            }
            int wrong = Disagreements(paper => paper);
            check(ink > 200 && clear > 5000 && wrong == 0, name + wrong + " of " + (ink + clear) + " sampled places disagree between the picture and the wall collision");
            // Control: the same samples catch a sheet printed half a metre out of place, and one printed two percent too large.
            int shifted = Disagreements(paper => paper + Vector2.right * (0.5f * sheet.Scale));
            int enlarged = Disagreements(paper => sheet.Window.center + (paper - sheet.Window.center) * 1.02f);
            check(shifted >= ink / 10 && enlarged >= ink / 10, name + "a misprinted sheet must be caught: half a metre out of place disagrees at " + shifted +
                " places and two percent too large at " + enlarged + ", with " + ink + " wall samples");

            foreach (var reference in sheet.References)
            {
                string point = name + reference.Name + " ";
                check(Near(sheet.OnPaper(Feet(reference.World)), reference.Paper), point + "is saved where the dot is drawn");
                check(Is(Printed(reference.Paper), FloorMapSheet.PaperColor) && Is(Printed(reference.OpenPaper), FloorMapSheet.PaperColor),
                    point + "lies on blank walkable paper");
                check(Is(Printed(reference.WallPaper), FloorMapSheet.InkColor) && InWall(ToWorld(reference.WallPaper)), point + "has its wall line on a real wall");
                check((reference.Paper - reference.WallPaper).magnitude >= ReferenceGap - 1e-5f && (reference.Paper - reference.OpenPaper).magnitude >= ReferenceGap - 1e-5f,
                    point + "keeps its samples clear of the dot");
                var feet = Feet(reference.World);
                check(!Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.65f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                    point + "is a clear place to stand");
                var reach = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }.Select(d => WallAhead(reference.World, d)).ToArray();
                bool corridor = reach[0] >= 5 && reach[1] >= 5 && reach[2] + reach[3] <= 9 || reach[2] >= 5 && reach[3] >= 5 && reach[0] + reach[1] <= 9;
                check(reference.Junction ? reach.Count(d => d >= 5) >= 3 : corridor, point + "is a " + (reference.Junction ? "junction" : "corridor") + " between the real walls");
                check(!plan.HasShift || (reference.World - sheet.ShiftingWall).magnitude >= 6, point + "stays clear of the shifting wall");
            }
            check(sheet.References.Count(r => r.Junction) == 2 && sheet.References.Select(r => r.World).Distinct().Count() == 4, name + "two corridor and two junction check points");

            // Symbols and letters.
            float ring = RingRadius * sheet.Scale;
            var centre = sheet.OnPaper(Feet(sheet.ShiftingWall));
            if (plan.HasShift)
            {
                check(new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }.All(d => Is(Printed(centre + d * ring), FloorMapSheet.SymbolColor)),
                    name + "shifting-wall ring is printed around the doorway");
                check(!InWall(sheet.ShiftingWall), name + "shifting-wall symbol marks an opening in the fixed walls");
            }
            else check(!saved.Any(pixel => Is(pixel, FloorMapSheet.SymbolColor)), name + "no shifting-wall symbol is printed");
            var letters = sheet.Prints.Where(p => p.Text.Length == 1 && p.Text != "N").ToArray();
            check(letters.Length == (floor == 2 ? 4 : 3) && letters.Select((p, i) => p.Text == ((char)('A' + i)).ToString()).All(ok => ok),
                name + "one letter for each sector");
            foreach (var letter in letters)
            {
                var world = ToWorld(letter.Position);
                // The whole letter lies on shaded ground, so the dot and the wall lines never run under it.
                bool ground = sheet.Window.Contains(letter.Position);
                for (int a = -4; a <= 4; a++)
                for (int b = -4; b <= 4; b++)
                    ground &= Is(Printed(letter.Position + new Vector2(a, b) * (letter.Height / 8)), FloorMapSheet.GroundColor);
                check(ground, name + "sector " + letter.Text + " letter sits on solid ground");
                check(run.Session.Rooms.TryGetVoiceProfile(Feet(world), floor, out int room, out _) && room == letter.Text[0] - 'A' + 1,
                    name + "sector " + letter.Text + " letter sits in its own sector");
            }
            check(sheet.Prints.Any(p => p.Text == "N") && sheet.Prints.Any(p => p.Text.Contains("FLOOR " + TitleOf(floor))), name + "north mark and floor title");

            // Size at normal first-person size: the sheet's design distance and the 75 degree view.
            float perMetre = 1080 / (2 * 0.28f * Mathf.Tan(37.5f * Mathf.Deg2Rad));
            float wallLine = LabyrinthWallFixAssets.Thickness * sheet.Scale * perMetre;
            check(wallLine >= 2.2f && LetterHeight * perMetre >= 20 && FloorMapSheet.DotDiameter * perMetre >= 12,
                name + "wall lines, letters and the dot are large enough at 1080p");
            return NameOf(floor) + " " + plan.Walls.Length + " walls at " + (sheet.Scale * 1000).ToString("F2") + " mm per metre (wall line " +
                wallLine.ToString("F1") + " px at 1080p), " + (ink + clear) + " places agree, a print 0.5 m off is caught at " + shifted +
                " places and a print 2% too large at " + enlarged;
        }
    }
}
