using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Checks of the new Floor 1 test scene. Not part of the room build; the test floor is a draft.
    public static partial class FloorOneDraftChecks
    {
        private const float Radius = 0.35f;

        [MenuItem("BackroomsPvP/Checks/Run New Floor 1 Scene Checks")]
        public static void Scene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int checks = 0;
            // With -allChecks on the command line every failed check is logged and the run fails at the end.
            bool all = Environment.GetCommandLineArgs().Contains("-allChecks"); var failed = new List<string>();
            void Check(bool ok, string why)
            {
                if (!ok && !all) throw new InvalidOperationException("New Floor 1 scene: " + why);
                if (!ok) { failed.Add(why); Debug.Log("[BPVP-FLOOR1-SCENE] FAIL " + why); }
                checks++;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Work in the open scene");
            var map = FloorOneMap.Load();
            var mayLeave = FloorOneDraft.MayLeaveScene;
            string drawing = FloorOneDraft.Drawing;
            try
            {
                FloorOneDraft.MayLeaveScene = () => false; FloorOneDraft.Open();
                Check(GameObject.Find(FloorOneDraft.RootName) == null && GameObject.Find("Work in the open scene") != null, "Cancel keeps the open scene");
                FloorOneDraft.MayLeaveScene = () => true; FloorOneDraft.Drawing = "Docs/none.json";
                bool named = false;
                try { FloorOneDraft.Open(); } catch (InvalidOperationException e) { named = e.Message.Contains("Docs/none.json"); }
                Check(named && GameObject.Find(FloorOneDraft.RootName) == null && GameObject.Find("Work in the open scene") != null,
                    "a missing drawing is named and leaves the open scene alone");
                FloorOneDraft.Drawing = "TestResults/floor-without-station-3.json";
                System.IO.File.WriteAllText(FloorOneDraft.Drawing, System.IO.File.ReadAllText(FloorOneMap.DrawingPath).Replace("\"Station 3\"", "\"Nurse\""));
                named = false;
                try { FloorOneDraft.Open(); } catch (InvalidOperationException e) { named = e.Message.Contains("Station 3"); }
                Check(named && GameObject.Find(FloorOneDraft.RootName) == null && GameObject.Find("Work in the open scene") != null,
                    "a drawing without station 3 is named and leaves the open scene alone");
            }
            finally { FloorOneDraft.MayLeaveScene = mayLeave; FloorOneDraft.Drawing = drawing; }

            var root = FloorOneDraft.Build(map);
            int Count(string part) => root.Find(part) == null ? -1 : root.Find(part).childCount;
            int Things(string name) => root.Find("Things").Cast<Transform>().Count(t => t.name == name);
            foreach (string part in new[] { "Floor", "Walls", "Blocks", "Surfaces", "Ceilings", "Ceiling stops", "Card doors", "Gates", "Doorways", "Marks", "Things", "Signs", "Landmarks", "Puzzle" })
                Check(root.Find(part) != null, "the root has a part called " + part);
            Check(Count("Walls") == map.Walls().Count && root.Find("Walls").GetComponentsInChildren<Renderer>().Length == 0, "every wall is an invisible collider");
            // The strips for the shifting wall and the later gates hang just under the (lowest) ceiling over them.
            float CeilingOver(Bounds b) => FloorOneMap.Cells(new[] { Snap(b.min.x), Snap(b.min.z), Snap(b.max.x), Snap(b.max.z) }).Min(c => map.Ceiling(c));
            var lowMarks = root.Find("Marks").GetComponentsInChildren<Renderer>().Where(m => Mathf.Abs(m.bounds.max.y - (CeilingOver(m.bounds) - 0.07f)) > 0.02f).Select(m => m.name).ToList();
            Check(root.Find("Marks").childCount > 0 && lowMarks.Count == 0, "every mark hangs just under the ceiling, not " + string.Join(", ", lowMarks));
            Physics.SyncTransforms();
            CheckHeights(root, map, Check);
            CheckGates(root, map, Check);
            CheckDoorways(root, map, Check);
            CheckPuzzleObjects(root, map, Check);
            var doors = map.doors.Where(d => d.k == "card").Select(d => Rect.MinMaxRect(d.r[0], d.r[1], d.r[2], d.r[3])).ToList();
            bool InCardDoor(Vector2Int c) => doors.Any(r => Distance(r, FloorOneMap.Centre(c)) < Radius + 0.01f);
            var misfits = map.BodyPlaces().Where(c => !Fits(c) && !InCardDoor(c)).Take(5).ToList();
            Check(misfits.Count == 0, "the player's body fits wherever the drawing says so; not at " + string.Join(" ", misfits.Select(c => FloorOneMap.Centre(c))));
            var open = Beside(map).Where(c => !Physics.CheckSphere(FloorOneMap.Centre(c) + Vector3.up, 0.1f)).Take(5).ToList();
            Check(open.Count == 0, "every wall in the drawing stops a player; not at " + string.Join(" ", open.Select(c => FloorOneMap.Centre(c))));
            var doorCells = map.doors.Where(d => d.k == "card").SelectMany(d => FloorOneMap.Cells(d.r)).ToList();
            Check(Count("Card doors") == map.doors.Count(d => d.k == "card") && Count("Card doors") > 0 && doorCells.TrueForAll(c => !Fits(c)),
                "closed card doors leave no gap");
            var missingThings = map.items.GroupBy(i => i.n).Where(g => Things(g.Key) != g.Count()).Select(g => g.Key).ToList();
            Check(missingThings.Count == 0 && Count("Things") == map.items.Length, "all things are there; not " + string.Join(", ", missingThings));
            var lights = root.GetComponentsInChildren<Light>();
            Check(lights.Length == 3 && lights.Count(l => l.transform.parent.name == "Fire") == 1 && lights.Count(l => l.transform.parent.name == "flickering tube") == 1 &&
                lights.Count(l => l.transform.parent.name == "slow red lamp") == 1 && lights.All(l => l.shadows == LightShadows.Soft),
                "only the flickering tube, the slow red lamp and the fire are real lights, with soft shadows; not " + string.Join(", ", lights.Select(l => l.transform.parent.name)));
            float Emission(string room) => AverageEmission(root, map, room);
            var names = map.rooms.Select(r => r.n).Distinct().ToList();
            string LightOf(string room) => map.rooms.First(r => r.n == room).light;
            var darkGlow = names.Where(r => LightOf(r) == "dark").Select(Emission).DefaultIfEmpty(0).Max();
            var normalGlow = names.Where(r => LightOf(r) == "normal").Select(Emission).ToList();
            var brightGlow = names.Where(r => LightOf(r) == "bright").Select(Emission).ToList();
            Check(darkGlow == 0 && normalGlow.Count > 0 && normalGlow.Min() > 0 && brightGlow.Count > 0 && brightGlow.Min() > normalGlow.Max(),
                "dark places are dark and the hall is bright");
            CheckLandmarks(root, map, Check);
            var renderers = root.GetComponentsInChildren<Renderer>();
            Check(root.GetComponentsInChildren<MeshFilter>().All(f => f.sharedMesh != null && f.GetComponent<Renderer>().sharedMaterial != null),
                "every surface has a mesh and a material");
            Check(renderers.SelectMany(r => r.sharedMaterials).Concat(root.GetComponentsInChildren<MeshFilter>().Select(f => (Object)f.sharedMesh))
                .All(o => o != null && !AssetDatabase.Contains(o)), "no mesh or material is saved as an asset");
            Check(root.Find("Ceilings").GetComponentsInChildren<Renderer>().All(r => r.gameObject.layer == PrototypeLevelLayout.RoofLayer) &&
                root.Find("Ceilings").childCount > 0, "the ceilings are on the roof layer");
            Check(string.IsNullOrEmpty(root.gameObject.scene.path), "the scene is not saved");
            if (failed.Count > 0) throw new InvalidOperationException("New Floor 1 scene: " + failed.Count + " checks failed: " + string.Join(" | ", failed));
            Debug.Log("[BPVP-FLOOR1-SCENE] PASS checks=" + checks + "; walls=" + Count("Walls") + " blocks=" + Count("Blocks") +
                " surfaces=" + Count("Surfaces") + " renderers=" + renderers.Length);
        }

        // The test walk in Play mode, in batch: -executeMethod BackroomsPvP.Editor.FloorOneDraftChecks.Walk (without -quit).
        // Part 1 follows the round with the walker's own movement code; parts 2 to 5 drive it directly in steps of 0.02 s.
        private const float Step = 0.02f, StallSeconds = 3, RealLimit = 300;
        private static readonly string[] Stops = { "Start", "Station 1", "Station 2", "Station 3", "Exit" };
        private static string phase;
        private static double began;
        private static int code, lastIndex, checks;
        private static float lastProgress;
        private static int lowPushes, roundGates;
        private static FloorOneMap walkMap;
        private static FloorDraftWalker walker;
        private static List<int> legEnds;
        private static List<(float seconds, float metres)> legs;
        private static readonly List<string> errors = new List<string>();

        public static void Walk()
        {
            errors.Clear(); checks = 0; code = 2; phase = "enter"; walkFailed = 0;
            walkAll = Environment.GetCommandLineArgs().Contains("-allChecks");
            Application.logMessageReceived -= Observe; Application.logMessageReceived += Observe;
            walkMap = FloorOneMap.Load();
            FloorOneDraft.MayLeaveScene = () => true;
            FloorOneDraft.Open();
            began = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Observe(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
        }

        private static bool walkAll;
        private static int walkFailed;
        private static void Check(bool ok, string why)
        {
            if (!ok && !walkAll) throw new InvalidOperationException(why);
            if (!ok) { walkFailed++; Debug.Log("[BPVP-FLOOR1-WALK] FAIL " + why); }
            checks++;
        }

        private static void Tick()
        {
            try
            {
                if (phase == "exit")
                {
                    if (EditorApplication.isPlaying) return;
                    EditorApplication.update -= Tick;
                    Application.logMessageReceived -= Observe;
                    EditorApplication.Exit(code);
                    return;
                }
                if (EditorApplication.timeSinceStartup - began > RealLimit)
                    throw new InvalidOperationException("the walk took more than " + RealLimit + " real seconds" + (walker != null ? ", at " + walker.transform.position : ""));
                if (phase == "enter")
                {
                    if (!EditorApplication.isPlaying) return;
                    walker = Object.FindAnyObjectByType<FloorDraftWalker>();
                    if (walker == null) return;
                    Time.captureDeltaTime = Step;
                    if (onlyPuzzle)
                    {
                        walker.enabled = false; StonePuzzle(walkMap);
                        Check(errors.Count == 0, "Play mode logs no error: " + string.Join(" | ", errors));
                        if (walkFailed > 0) throw new InvalidOperationException(walkFailed + " walk checks failed");
                        Debug.Log("[BPVP-FLOOR1-WALK] PASS only the stone puzzle, checks=" + checks);
                        End(0); return;
                    }
                    LiveStart();
                    phase = "live";
                    return;
                }
                if (phase == "live")
                {
                    if (!LiveTick()) return;
                    walker.Restart(false);
                    var route = new List<Vector3>();
                    legEnds = new List<int>(); legs = new List<(float, float)>();
                    for (int i = 1; i < Stops.Length; i++)
                    {
                        // Through the gates the survivor can lift; not through a locked one.
                        var way = walkMap.Way(walkMap.Middle(Stops[i - 1]), walkMap.Middle(Stops[i]), false, true);
                        Check(way.Count > 0, "there is a way from " + Stops[i - 1] + " to " + Stops[i] + " without the card or a locked gate");
                        route.AddRange(route.Count > 0 ? way.Skip(1) : way);
                        legEnds.Add(route.Count - 1);
                    }
                    walker.Route = route.ToArray();
                    lastIndex = -1; lastProgress = Time.time;
                    phase = "round";
                    return;
                }
                if (phase == "round")
                {
                    if (walker.RouteIndex > lastIndex) { lastIndex = walker.RouteIndex; lastProgress = Time.time; }
                    while (legs.Count < legEnds.Count && (walker.RouteIndex > legEnds[legs.Count] || walker.RouteDone))
                        legs.Add((walker.Seconds, walker.Metres));
                    if (walker.RouteDone) { Finish(); return; }
                    if (Time.time - lastProgress > StallSeconds && walkAll)
                    {
                        Check(false, "the round goes on; it got no closer for " + StallSeconds + " s at " + walker.transform.position + ", way point " + walker.RouteIndex + " of " + walker.Route.Length);
                        Finish(); return;
                    }
                    if (Time.time - lastProgress > StallSeconds)
                        throw new InvalidOperationException("the walker reaches the exit past all three stations; it got no closer for " + StallSeconds +
                            " s at " + walker.transform.position + ", way point " + walker.RouteIndex + " of " + walker.Route.Length);
                }
            }
            catch (Exception e)
            {
                Debug.Log("[BPVP-FLOOR1-WALK] FAIL " + e.Message + "\n" + e.StackTrace);
                End(2);
            }
        }

        // The duck-under pass once more in real Play-mode frames (physics stepping between them), one Step per frame through the
        // player's controls: from both sides of a 2.5 m gate, E held throughout.
        private static FloorDraftWalker.Gate liveGate;
        private static int liveSide, liveFrame, liveStill, liveStops;
        private static string livePart;
        private static float liveLast, liveEnter, liveTime;
        private static List<string> liveTrace, liveResults;
        private static Vector3 liveBefore;
        private static float LiveHalf => Mathf.Min(liveGate.Opening.size.x, liveGate.Opening.size.z) / 2;
        private static Vector3 LiveNormal => liveGate.Opening.size.x < liveGate.Opening.size.z ? Vector3.right : Vector3.forward;
        private static float LiveP => -liveSide * Vector3.Dot(walker.transform.position - new Vector3(liveGate.Opening.center.x, 0, liveGate.Opening.center.z), LiveNormal);

        private static void LiveStart()
        {
            var body = new HashSet<Vector2Int>(walkMap.PlacesBesideGates());
            bool Has(FloorDraftWalker.Gate g, float side)
            {
                var n = g.Opening.size.x < g.Opening.size.z ? Vector3.right : Vector3.forward;
                return body.Contains(FloorOneMap.CellAt(new Vector3(g.Opening.center.x, 0, g.Opening.center.z) + n * side));
            }
            liveGate = walker.Gates.First(g => !g.LockedAtStart && Has(g, -1.2f) && Has(g, 1.2f));
            liveSide = -1; liveResults = new List<string>();
            walker.enabled = false;
            LiveBegin();
        }

        private static void LiveBegin()
        {
            walker.Restart(false);
            var look = -LiveNormal * liveSide;
            walker.PlaceAt(new Vector3(liveGate.Opening.center.x, 0, liveGate.Opening.center.z) + LiveNormal * liveSide, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            livePart = "settle"; liveFrame = 0; liveStill = 0; liveLast = -1; liveEnter = -1; liveTime = 0; liveStops = 0; liveTrace = new List<string>();
        }

        // One frame; true when the live passes are done.
        private static bool LiveTick()
        {
            float dt = Time.deltaTime; liveFrame++;
            var c = new FloorDraftWalker.Controls { Crouch = true, Use = true };
            switch (livePart)
            {
                case "settle":
                    walker.Move(Vector2.zero, false, dt);
                    if (liveFrame >= 5) { livePart = "hold"; liveFrame = 0; }
                    return false;
                case "hold":
                    walker.Step(c, dt);
                    liveStill = Mathf.Abs(liveGate.Lift - liveLast) < 1e-5f && liveGate.Lift > 0.3f ? liveStill + 1 : 0; liveLast = liveGate.Lift;
                    if (liveStill >= 10 || liveFrame > 200) { livePart = "walk"; liveFrame = 0; }
                    return false;
                case "walk":
                {
                    c.Axes = Vector2.up;
                    var before = new Vector3(walker.transform.position.x, 0, walker.transform.position.z);
                    walker.Step(c, dt); liveTime += dt;
                    var now = new Vector3(walker.transform.position.x, 0, walker.transform.position.z);
                    float p = LiveP;
                    if (liveEnter < 0 && p >= -LiveHalf - Radius) liveEnter = liveTime;
                    if (Vector3.Distance(before, now) < 0.2f * FloorDraftWalker.CrouchSpeed * dt) liveStops++;
                    if (liveFrame % 5 == 0) liveTrace.Add(p.ToString("0.00") + "@" + (liveGate.Lift * FloorDraftWalker.GateHeight).ToString("0.00") + (walker.Lifting ? "L" : ""));
                    bool through = p >= LiveHalf + 1;
                    if (!through && liveTime < 6) return false;
                    float seconds = through ? liveTime - liveEnter : -1, expected = (2 * LiveHalf + Radius + 1) / FloorDraftWalker.CrouchSpeed;
                    liveResults.Add("side " + liveSide + ": " + (through ? seconds.ToString("0.00") + " s" : "not through") + ", stops " + liveStops);
                    Check(through && Mathf.Abs(seconds - expected) <= 0.05f * expected + 2 * dt && liveStops == 0,
                        "in real frames, crouched with E held, a body passes under the held gate " + liveGate.Name + " from side " + liveSide + " at the crouch speed: " +
                        (2 * LiveHalf + Radius + 1).ToString("0.00") + " m in " + expected.ToString("0.00") + " s, not " + seconds.ToString("0.00") + " s with " + liveStops + " stopped frames; trace " + string.Join(" ", liveTrace));
                    if (liveSide == -1) { liveSide = 1; LiveBegin(); return false; }
                    Debug.Log("[BPVP-FLOOR1-WALK] live duck under, E held, " + liveGate.Name + ": " + string.Join("; ", liveResults));
                    walker.enabled = true;
                    return true;
                }
            }
            return true;
        }

        private static void End(int exitCode)
        {
            code = exitCode; phase = "exit";
            Time.captureDeltaTime = 0;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }

        private static void Finish()
        {
            var map = walkMap;
            // 1. The whole round without a card.
            Check(walker.RouteDone, "the walker reaches the exit past all three stations");
            // The walker follows the shortest way of the drawing; it may only cut the 0.5 m grid's corners, never walk more.
            float wayMetres = 0;
            for (int i = 1; i < walker.Route.Length; i++) wayMetres += Vector3.Distance(walker.Route[i - 1], walker.Route[i]);
            Check(walker.Metres > 0.9f * wayMetres && walker.Metres < wayMetres + 1, "the round is as long as the drawing's way, " + wayMetres.ToString("0") +
                " m (cut corners down to 90%), not " + walker.Metres.ToString("0"));
            float moving = walker.Seconds - walker.HoldSeconds;
            Check(Mathf.Abs(walker.Metres / moving - 4f) < 0.1f, "a survivor walks 4 m/s while not holding E, not " + walker.Metres / moving);
            // The walker lifts every gate on its way, with E, like a player, each to its latch.
            var onWay = walker.Gates.Where(g => walker.Route.Any(p => g.Opening.Contains(new Vector3(p.x, 1, p.z)))).ToList();
            Check(onWay.Count > 0 && walker.GatesOpened == onWay.Count && onWay.All(g => g.Open && !g.LockedAtStart) &&
                Mathf.Abs(walker.HoldSeconds - onWay.Count * FloorDraftWalker.LatchSeconds) < onWay.Count * Step + 0.01f,
                "the round lifts every gate on its way (" + onWay.Count + "), " + FloorDraftWalker.LatchSeconds + " s each to the latch, none locked; lifted " + walker.GatesOpened + " in " + walker.HoldSeconds.ToString("0.00") + " s");
            roundGates = onWay.Count;
            var report = new List<string>();
            for (int i = 0; i < legs.Count; i++)
            {
                var before = i == 0 ? (0f, 0f) : legs[i - 1];
                report.Add($"{Stops[i]} -> {Stops[i + 1]}: {legs[i].metres - before.Item2:0} m, {legs[i].seconds - before.Item1:0.0} s");
            }
            float roundMetres = walker.Metres;
            Debug.Log("[BPVP-FLOOR1-WALK] round " + walker.Metres.ToString("0") + " m (way on the grid " + wayMetres.ToString("0") + " m) in " + walker.Seconds.ToString("0.0") + " s, of which " +
                walker.HoldSeconds.ToString("0.0") + " s lifting " + walker.GatesOpened + " gates; " + string.Join("; ", report));
            float roundSeconds = walker.Seconds;

            // 2. Speeds, one second each, in Cell Row, driven directly.
            walker.enabled = false;
            var row = map.BodyPlaces().Where(c => map.RoomAt(c).n == "Cell Row").ToList();
            float rowX = (float)row.Average(r => r.x), rowZ = (float)row.Average(r => r.y);
            var west = row.OrderBy(c => c.x).ThenBy(c => Mathf.Abs(c.y - rowZ)).First();
            var middle = FloorOneMap.Centre(row.OrderBy(c => Mathf.Abs(c.x - rowX) + Mathf.Abs(c.y - rowZ)).First());
            float SpeedOf(Vector2 axes, bool sprint, bool monster)
            {
                walker.Restart(monster);
                walker.PlaceAt(middle, 90);
                for (int i = 0; i < 5; i++) walker.Move(Vector2.zero, false, Step); // settle on the floor
                walker.PlaceAt(new Vector3(middle.x, walker.transform.position.y, middle.z), 90);
                Vector3 from = walker.transform.position;
                for (int i = 0; i < 50; i++) walker.Move(axes, sprint, Step);
                var moved = walker.transform.position - from; moved.y = 0;
                return moved.magnitude;
            }
            void Near(float expected, float actual, string what) => Check(Mathf.Abs(expected - actual) < 0.05f, what + " moves " + expected + " m/s, not " + actual);
            Near(5.5f, SpeedOf(Vector2.up, true, false), "a sprinting survivor");
            Near(2.4f, SpeedOf(Vector2.down, true, false), "a survivor walking backwards with Shift");
            Near(4f, SpeedOf(Vector2.up, false, false), "a walking survivor");
            Near(4.8f, SpeedOf(Vector2.up, true, true), "the monster with Shift");
            walker.Restart(false);
            walker.PlaceAt(FloorOneMap.Centre(west), 90);
            int sprintSteps = 0;
            for (int i = 0; i < 400 && (i == 0 || walker.Sprinting); i++) { walker.Move(Vector2.up, true, Step); if (walker.Sprinting) sprintSteps++; }
            Check(Mathf.Abs(sprintSteps * Step - 3f) < 0.05f, "a full bar lasts 3 seconds, not " + sprintSteps * Step);

            // 3. Pushing: at the middle of every area, one second of sprint in each of eight directions.
            var pushes = new List<(string room, Vector3 at)>();
            foreach (string name in map.rooms.Select(r => r.n).Distinct())
                for (int d = 0; d < 8; d++)
                {
                    walker.Restart(false);
                    walker.PlaceAt(map.Middle(name), d * 45);
                    for (int i = 0; i < 50; i++) walker.Move(Vector2.up, true, Step);
                    pushes.Add((name + " " + d * 45, walker.transform.position));
                }
            var lost = pushes.Where(p => !map.IsFree(FloorOneMap.CellAt(p.at)) || Mathf.Abs(p.at.y) >= 0.1f).Take(5).ToList();
            Check(lost.Count == 0, "pushing into walls never leaves the floor: " + string.Join(" ", lost.Select(p => p.room + " " + p.at.ToString("F2"))));
            // Low things are cover for later, not steps: sprinting into each one for a second from its nearest body place, from
            // every side, the body neither climbs it nor gets into it.
            var controller = walker.GetComponent<CharacterController>();
            Check(controller.stepOffset <= 0.3f + 0.0001f, "the body's step stays 0.3 m, not " + controller.stepOffset);
            var low = map.solids.Where(b => !b.full && b.h < 2.0f + 0.001f).ToList();
            var climbed = new List<string>();
            lowPushes = 0;
            foreach (var b in low)
            {
                var rect = Rect.MinMaxRect(b.r[0], b.r[1], b.r[2], b.r[3]);
                var centre = new Vector3(rect.center.x, 0, rect.center.y);
                foreach (var side in FloorOneMap.Sides)
                {
                    // The body place nearest to the middle of this side of the block, within 1.5 m of it.
                    var mid = centre + new Vector3(side.x * rect.width / 2, 0, side.y * rect.height / 2);
                    var places = map.PlacesBesideGates().Where(c => Vector3.Distance(FloorOneMap.Centre(c), mid) < 1.5f).OrderBy(c => Vector3.Distance(FloorOneMap.Centre(c), mid)).ToList();
                    if (places.Count == 0) continue;
                    var from = FloorOneMap.Centre(places[0]);
                    var look = new Vector3(Mathf.Clamp(from.x, rect.xMin, rect.xMax), 0, Mathf.Clamp(from.z, rect.yMin, rect.yMax)) - from;
                    if (look.sqrMagnitude < 0.0001f) continue;
                    walker.Restart(false);
                    walker.PlaceAt(from, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                    for (int i = 0; i < 50; i++) walker.Move(Vector2.up, true, Step);
                    lowPushes++;
                    var p = walker.transform.position;
                    bool inside = p.x > rect.xMin - 0.3f && p.x < rect.xMax + 0.3f && p.z > rect.yMin - 0.3f && p.z < rect.yMax + 0.3f;
                    if (p.y > 0.1f || inside) climbed.Add(string.Join(",", b.r) + " h " + b.h + " from " + side + " at " + p.ToString("F2"));
                }
            }
            Check(low.Count > 0 && lowPushes >= low.Count && climbed.Count == 0, "the body gets onto or into no low object (" + low.Count + " objects, " + lowPushes +
                " pushes); not " + string.Join(" | ", climbed.Take(4)));

            // 4. Things.
            walker.Restart(false);
            var things = walker.Things.Cast<Transform>().ToList();
            var item = things.First(t => t.name == "Item");
            var itemAt = item.position;
            var startPlace = map.BodyPlaces().Where(c => map.RoomAt(c).n == "Start" && !map.IsCarved(c + new Vector2Int(0, 2)) &&
                map.IsFree(FloorOneMap.CellAt(FloorOneMap.Centre(c) + new Vector3(1.1f, 0, 0)))).OrderBy(c => c.x).First();
            var spot = FloorOneMap.Centre(startPlace);
            walker.PlaceAt(spot, 0);
            item.position = spot + new Vector3(1.1f, 0.125f, 0);
            bool takeAlongWall = walker.CanTake(item);
            item.position = spot + new Vector3(0, 0.125f, 1.1f);
            bool takeThroughWall = walker.CanTake(item);
            item.position = itemAt;
            Check(takeAlongWall && !takeThroughWall, "an item cannot be taken through a wall (along the wall " + takeAlongWall + ", through it " + takeThroughWall + ")");
            var doors = walker.CardDoors.Cast<Transform>().ToList();
            var door = doors[0];
            var doorBox = door.GetComponent<BoxCollider>().bounds;
            var beside = map.BodyPlaces().Select(FloorOneMap.Centre).Where(p => !map.IsCardDoor(FloorOneMap.CellAt(p)))
                .OrderBy(p => Vector3.Distance(new Vector3(p.x, doorBox.center.y, p.z), doorBox.ClosestPoint(new Vector3(p.x, doorBox.center.y, p.z)))).First();
            walker.Restart(false);
            walker.PlaceAt(beside, 0);
            walker.Move(Vector2.zero, false, Step);
            bool doorClosedWithoutCard = door.gameObject.activeSelf;
            walker.HasCard = true;
            walker.Move(Vector2.zero, false, Step);
            bool doorOpenWithCard = !door.gameObject.activeSelf;
            bool otherDoorsStillClosed = doors.Skip(1).All(d => d.gameObject.activeSelf);
            Check(doorClosedWithoutCard && doorOpenWithCard && otherDoorsStillClosed, "the card opens only the door in front of the walker (" +
                doorClosedWithoutCard + " " + doorOpenWithCard + " " + otherDoorsStillClosed + ")");
            walker.Restart(true);
            walker.PlaceAt(FloorOneMap.Centre(map.BodyPlaces().OrderBy(c => Vector3.Distance(FloorOneMap.Centre(c), new Vector3(itemAt.x, 0, itemAt.z))).First()), 0);
            walker.Move(Vector2.zero, false, Step);
            bool monsterLightOff = !walker.ToggleFlashlight() && !walker.FlashlightOn;
            Check(walker.ItemsFound == 0 && item.gameObject.activeSelf && monsterLightOff, "the monster takes nothing and has no flashlight");
            walker.Restart(false);
            int Shown(string name) => things.Count(t => t.name == name && t.gameObject.activeSelf);
            Check(Shown("Stun gun spot") == 1 && Shown("Card spot") == 1 && Shown("Item") == map.items.Count(i => i.n == "Item") - walker.Puzzle.PlacesUsed, "one stun gun and one card per round, and the sheet in the place of one item");
            Check(walker.ToggleFlashlight() && walker.FlashlightOn && walker.ToggleFlashlight() && !walker.FlashlightOn, "a survivor's F turns the flashlight on and off");

            // 5. Landmarks move: every warning lamp blinks slowly (glow only), the red lamp swells, the water drips.
            walker.AnimateLandmarks(0.3f); float lampOn = walker.WarningGlow, redLow = walker.RedLampLight;
            walker.AnimateLandmarks(1.7f); float lampOff = walker.WarningGlow, redHigh = walker.RedLampLight;
            walker.AnimateLandmarks(2.9f); float lampAgain = walker.WarningGlow;
            var drop = walker.Landmarks.Find("dripping water/Drop");
            walker.AnimateLandmarks(0.1f); float dropHigh = drop != null ? drop.localPosition.y : 0;
            walker.AnimateLandmarks(0.6f); float dropLow = drop != null ? drop.localPosition.y : 0;
            Check(walker.WarningLamps == map.landmarks.Count(l => l.n == "warning lamp") && lampOn > 10 * lampOff && Mathf.Abs(lampAgain - lampOn) < 0.001f,
                "every warning lamp blinks slowly (" + walker.WarningLamps + " lamps, on " + lampOn + ", off " + lampOff + ")");
            Check(redHigh > 1.5f && redLow < 0.5f && dropHigh > dropLow + 0.5f, "the red lamp swells and the water drips");
            walker.AnimateLandmarks(0f); float dropStart = drop != null ? drop.localPosition.y : 0;
            float dropCeiling = drop != null ? map.Ceiling(FloorOneMap.CellAt(drop.parent.position)) : 0;
            Check(drop != null && Mathf.Abs(dropStart - (dropCeiling - 0.05f)) < 0.01f && Mathf.Abs(walker.DropFrom - (dropCeiling - 0.05f)) < 0.01f,
                "the water drop starts at the local ceiling (" + dropCeiling + " m), not at " + dropStart);

            // 6. The map on M: square picture, 90% of the view's height, drawn 1:1 (sharp), the dot on the right room of the picture.
            foreach (var view in new[] { new Vector2Int(1920, 1080), new Vector2Int(2880, 1800) })
            {
                Check(walker.MapFor(view.x, view.y, out var frame), "the map picture " + walker.MapFile + " is loaded");
                var shown = walker.MapShown;
                Check(Mathf.Abs(frame.height - 0.9f * view.y) <= 1 && shown.width == (int)frame.width && shown.height == (int)frame.height,
                    "the map fills 90% of a " + view + " view and is drawn pixel for pixel (" + frame + ", picture " + shown.width + "x" + shown.height + ")");
                foreach (string name in new[] { "Start", "Exit", "Cell Row", "Pump Hall", "Offices", "Monster start" })
                {
                    ColorUtility.TryParseHtmlString(map.rooms.First(r => r.n == name).color, out var colour);
                    var places = map.BodyPlaces().Where(c => map.RoomAt(c).n == name).ToList();
                    var sample = Enumerable.Range(0, 20).Select(i => places[i * places.Count / 20]).ToList();
                    int same = sample.Count(c =>
                    {
                        var dot = walker.MapDot(frame, FloorOneMap.Centre(c));
                        var pixel = shown.GetPixel(Mathf.FloorToInt(dot.x - frame.x), shown.height - 1 - Mathf.FloorToInt(dot.y - frame.y));
                        return Mathf.Abs(pixel.r - colour.r) + Mathf.Abs(pixel.g - colour.g) + Mathf.Abs(pixel.b - colour.b) < 0.15f;
                    });
                    Check(same >= 12, "the map dot lies on " + name + " in the picture (" + same + " of 20 places in its colour)");
                }
            }

            GatesKeysJumpCrouch(map);
            StonePuzzle(map);

            // 7. Play mode keeps the scene whole and the log quiet.
            var root = GameObject.Find(FloorOneDraft.RootName).transform;
            Check(root.GetComponentsInChildren<MeshFilter>().All(f => f.sharedMesh != null && f.GetComponent<Renderer>().sharedMaterial != null),
                "no surface is lost when Play mode starts");
            Check(errors.Count == 0, "Play mode logs no error: " + string.Join(" | ", errors));
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) PlayPictures(map);
            walker.enabled = true;
            if (walkFailed > 0) throw new InvalidOperationException(walkFailed + " walk checks failed");
            Debug.Log("[BPVP-FLOOR1-WALK] PASS checks=" + checks + "; round " + roundMetres.ToString("0") + " m in " + roundSeconds.ToString("0.0") + " s through " + roundGates + " gates; pushes=" + pushes.Count +
                " highest y=" + pushes.Max(p => p.at.y).ToString("0.000") + "; low objects pushed " + lowPushes + " times");
            End(0);
        }

        // 8. Gates, keys, jump and crouch, driven directly in steps of 0.02 s through the walker's own controls.
        private static void GatesKeysJumpCrouch(FloorOneMap map)
        {
            var gates = walker.Gates;
            var controller = walker.GetComponent<CharacterController>();
            Check(gates.Length == map.bars.Length && gates.Length > 0, "the walker knows every gate (" + gates.Length + " of " + map.bars.Length + ")");
            if (gates.Length == 0) gates = new FloorDraftWalker.Gate[0];
            var body = new HashSet<Vector2Int>(map.PlacesBesideGates());
            Vector3 Normal(FloorDraftWalker.Gate g) => g.Opening.size.x < g.Opening.size.z ? Vector3.right : Vector3.forward;
            Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
            bool Has(FloorDraftWalker.Gate g, float side) => body.Contains(FloorOneMap.CellAt(Flat(g.Opening.center) + Normal(g) * side));
            float Across(FloorDraftWalker.Gate g) => Vector3.Dot(walker.transform.position - Flat(g.Opening.center), Normal(g));
            void Face(FloorDraftWalker.Gate g, float side, float distance = 1f)
            {
                var at = Flat(g.Opening.center) + Normal(g) * side * distance;
                var look = -Normal(g) * side;
                walker.PlaceAt(at, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                for (int i = 0; i < 5; i++) walker.Move(Vector2.zero, false, Step);
                walker.Interact(false, Step);
            }
            int Hold(int most, Func<bool> done, Action every = null)
            {
                for (int i = 1; i <= most; i++) { walker.Interact(true, Step); every?.Invoke(); if (done()) return i; }
                return -1;
            }
            bool Took(int steps, float seconds) => steps > 0 && Mathf.Abs(steps * Step - seconds) <= Step + 0.001f;
            void Forward(int steps) { for (int i = 0; i < steps; i++) walker.Move(Vector2.up, false, Step); }
            bool CollidersOn(FloorDraftWalker.Gate g) => g.Bars.GetComponents<BoxCollider>().All(c => c.enabled);
            bool CollidersOff(FloorDraftWalker.Gate g) => g.Bars.GetComponents<BoxCollider>().All(c => !c.enabled);

            // Jump: the feet rise about 1 m; onto a 0.8 m desk, not onto a 1.1 m thing.
            var row = map.BodyPlaces().Where(c => map.RoomAt(c).n == "Cell Row").ToList();
            var middle = FloorOneMap.Centre(row.OrderBy(c => Mathf.Abs(c.x - (float)row.Average(r => r.x)) + Mathf.Abs(c.y - (float)row.Average(r => r.y))).First());
            walker.Restart(false); walker.PlaceAt(middle, 90);
            for (int i = 0; i < 10; i++) walker.Move(Vector2.zero, false, Step);
            float ground = walker.transform.position.y, apex = ground;
            bool jumped = walker.Jump(), twice = true;
            for (int i = 0; i < 80; i++) { walker.Move(Vector2.zero, false, Step); apex = Mathf.Max(apex, walker.transform.position.y); if (i == 5) twice = walker.Jump(); }
            Check(jumped && !twice && Mathf.Abs(apex - ground - FloorDraftWalker.JumpApex) < 0.05f, "a jump lifts the feet " + (apex - ground).ToString("0.000") + " m, about " + FloorDraftWalker.JumpApex + ", once until landing");
            int Onto(FloorOneMap.Block b, out int tries)
            {
                var rect = Rect.MinMaxRect(b.r[0], b.r[1], b.r[2], b.r[3]); int landed = 0; tries = 0;
                foreach (var side in FloorOneMap.Sides)
                {
                    var mid = new Vector3(rect.center.x + side.x * rect.width / 2, 0, rect.center.y + side.y * rect.height / 2);
                    var places = body.Where(c => Vector3.Distance(FloorOneMap.Centre(c), mid) < 1.5f).OrderBy(c => Vector3.Distance(FloorOneMap.Centre(c), mid)).ToList();
                    if (places.Count == 0) continue;
                    var from = FloorOneMap.Centre(places[0]);
                    var look = new Vector3(Mathf.Clamp(from.x, rect.xMin, rect.xMax), 0, Mathf.Clamp(from.z, rect.yMin, rect.yMax)) - from;
                    if (look.sqrMagnitude < 0.0001f) continue;
                    walker.Restart(false); walker.PlaceAt(from, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                    Forward(30); walker.Jump(); tries++;
                    // Landed: standing on its top at some step of the next 1.2 s.
                    for (int i = 0; i < 60; i++)
                    {
                        walker.Move(Vector2.up, false, Step);
                        var p = walker.transform.position;
                        if (walker.Grounded && rect.Contains(new Vector2(p.x, p.z)) && Mathf.Abs(p.y - b.h) < 0.15f) { landed++; break; }
                    }
                }
                return landed;
            }
            var desks = map.solids.Where(b => !b.full && Mathf.Abs(b.h - 0.8f) < 0.001f).ToList();
            var high = map.solids.Where(b => !b.full && Mathf.Abs(b.h - 1.1f) < 0.001f).ToList();
            int deskTries = 0, highTries = 0, highLanded = 0;
            var deskLanded = desks.Select(b => { int l = Onto(b, out int t); deskTries += t; return l; }).ToList();
            foreach (var b in high) { highLanded += Onto(b, out int t); highTries += t; }
            Check(desks.Count > 0 && deskLanded.All(l => l > 0) && high.Count > 0 && highTries > 0 && highLanded == 0, "a jump lands on every 0.8 m desk (" + string.Join(", ", deskLanded) + " of " + deskTries +
                " tries) and on no 1.1 m thing (" + highLanded + " of " + highTries + ")");

            // Crouch: 1.1 m body, eye at 0.9 m, 2 m/s, no sprint; standing up only where there is room.
            walker.Restart(false); walker.PlaceAt(middle, 90);
            for (int i = 0; i < 5; i++) walker.Move(Vector2.zero, false, Step);
            bool down = walker.SetCrouch(true);
            var from0 = walker.transform.position;
            for (int i = 0; i < 50; i++) walker.Move(Vector2.up, true, Step);
            float crouchSpeed = Vector3.Distance(Flat(from0), Flat(walker.transform.position));
            Check(down && walker.Crouching && Mathf.Abs(controller.height - FloorDraftWalker.CrouchHeight) < 0.001f && Mathf.Abs(walker.Eye.transform.localPosition.y - FloorDraftWalker.CrouchEye) < 0.001f &&
                Mathf.Abs(crouchSpeed - FloorDraftWalker.CrouchSpeed) < 0.05f && !walker.Sprinting, "crouching: body " + controller.height + " m, eye " + walker.Eye.transform.localPosition.y + " m, " +
                crouchSpeed.ToString("0.00") + " m/s with Shift held, no sprint");
            Check(walker.SetCrouch(false) && !walker.Crouching && Mathf.Abs(controller.height - FloorDraftWalker.StandHeight) < 0.001f && Mathf.Abs(walker.Eye.transform.localPosition.y - FloorDraftWalker.StandEye) < 0.001f,
                "standing up again in the open");
            // Nothing on the floor itself hangs low enough to crawl under; the low places are the tops of tall blocks under a
            // ceiling. A crouched body put on one cannot stand up there.
            var shelf = map.solids.FirstOrDefault(b => !b.full && b.h >= 2f && b.r[2] - b.r[0] >= 1f && b.r[3] - b.r[1] >= 1f &&
                FloorOneMap.Cells(b.r).Max(c => map.Ceiling(c)) - b.h < FloorDraftWalker.StandHeight && FloorOneMap.Cells(b.r).Max(c => map.Ceiling(c)) - b.h > FloorDraftWalker.CrouchHeight + 0.1f);
            Check(shelf != null, "there is a block top under a ceiling lower than a standing body");
            walker.Restart(false); walker.SetCrouch(true);
            walker.PlaceAt(new Vector3((shelf.r[0] + shelf.r[2]) / 2, shelf.h + 0.02f, (shelf.r[1] + shelf.r[3]) / 2), 0);
            for (int i = 0; i < 10; i++) walker.Move(Vector2.zero, false, Step);
            bool stood = walker.SetCrouch(false);
            Check(!stood && walker.Crouching && Mathf.Abs(controller.height - FloorDraftWalker.CrouchHeight) < 0.001f, "standing up is refused under a ceiling " +
                (FloorOneMap.Cells(shelf.r).Max(c => map.Ceiling(c)) - shelf.h).ToString("0.0") + " m above a block top (" + string.Join(",", shelf.r) + ")");
            Debug.Log("[BPVP-FLOOR1-WALK] no low overhang stands on the floor itself; the stand-up test uses the top of the " + shelf.h + " m block at " + string.Join(",", shelf.r));

            // No way out by jumping: against every solid from every side, jumping whenever on the ground, and from the top of every
            // low block a body fits on, in eight directions. The body stays over drawn floor and under the local ceiling.
            int moves = 0; float highest = 0; var outside = new List<string>();
            void Watch(string what)
            {
                var p = walker.transform.position; var cell = FloorOneMap.CellAt(p); moves++;
                highest = Mathf.Max(highest, p.y);
                if (!map.IsCarved(cell) || p.y + controller.height > map.Ceiling(cell) + 0.05f || p.y < -0.1f) outside.Add(what + " at " + p.ToString("F2"));
            }
            void Spring(string what, int steps)
            {
                for (int i = 0; i < steps && outside.Count < 5; i++) { if (walker.Grounded) walker.Jump(); walker.Move(Vector2.up, true, Step); Watch(what); }
            }
            foreach (var b in map.solids)
            {
                var rect = Rect.MinMaxRect(b.r[0], b.r[1], b.r[2], b.r[3]);
                foreach (var side in FloorOneMap.Sides)
                {
                    var mid = new Vector3(rect.center.x + side.x * rect.width / 2, 0, rect.center.y + side.y * rect.height / 2);
                    var places = body.Where(c => Vector3.Distance(FloorOneMap.Centre(c), mid) < 1.5f).OrderBy(c => Vector3.Distance(FloorOneMap.Centre(c), mid)).ToList();
                    if (places.Count == 0) continue;
                    var from = FloorOneMap.Centre(places[0]);
                    var look = new Vector3(Mathf.Clamp(from.x, rect.xMin, rect.xMax), 0, Mathf.Clamp(from.z, rect.yMin, rect.yMax)) - from;
                    walker.Restart(false); walker.PlaceAt(from, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                    Spring("against " + string.Join(",", b.r) + " h " + map.Top(b), 75);
                }
                float ceiling = FloorOneMap.Cells(b.r).Max(c => map.Ceiling(c));
                if (b.full || rect.width < 0.8f || rect.height < 0.8f || ceiling - b.h < FloorDraftWalker.StandHeight + 0.1f) continue;
                for (int d = 0; d < 8; d++)
                {
                    walker.Restart(false); walker.PlaceAt(new Vector3(rect.center.x, b.h + 0.02f, rect.center.y), d * 45);
                    Spring("from the top of " + string.Join(",", b.r) + " h " + b.h, 75);
                }
            }
            Check(moves > 10000 && outside.Count == 0, "no jump leaves the floor or rises through a ceiling (" + moves + " steps, highest feet " + highest.ToString("0.00") + " m); out: " + string.Join(" | ", outside));
            Debug.Log("[BPVP-FLOOR1-WALK] jump tour: " + moves + " steps, highest feet " + highest.ToString("0.00") + " m");
            walker.Restart(false);
            GatesAndKeys(map, gates, body, controller, Normal, Flat, Has, Across, Face, Hold, Took, Forward, CollidersOn, CollidersOff);
        }

        private static void GatesAndKeys(FloorOneMap map, FloorDraftWalker.Gate[] gates, HashSet<Vector2Int> body, CharacterController controller,
            Func<FloorDraftWalker.Gate, Vector3> Normal, Func<Vector3, Vector3> Flat, Func<FloorDraftWalker.Gate, float, bool> Has, Func<FloorDraftWalker.Gate, float> Across,
            Action<FloorDraftWalker.Gate, float, float> Face3, Func<int, Func<bool>, Action, int> Hold3, Func<int, float, bool> Took, Action<int> Forward,
            Func<FloorDraftWalker.Gate, bool> CollidersOn, Func<FloorDraftWalker.Gate, bool> CollidersOff)
        {
            void Face(FloorDraftWalker.Gate g, float side) => Face3(g, side, 1f);
            int Hold(int most, Func<bool> done, Action every = null) => Hold3(most, done, every);
            void Release(int steps) { for (int i = 0; i < steps; i++) walker.Interact(false, Step); }
            const float H = FloorDraftWalker.GateHeight;
            bool Shut(FloorDraftWalker.Gate g) => g.Lift == 0 && !g.Open && CollidersOn(g) && Mathf.Abs(g.Bars.localPosition.y) < 0.001f;
            var open = gates.First(g => !g.LockedAtStart && Has(g, -1.2f) && Has(g, 1.2f));
            Debug.Log("[BPVP-FLOOR1-WALK] gate tests at " + open.Name + ", locked gate tests at " + gates.First(g => g.LockedAtStart && Has(g, -1.2f) && Has(g, 1.2f)).Name);
            DuckUnder(map, gates, open, Normal, Flat, Has, Across, Face3);

            // Survivor (Bora 2026-12-19): the body does the work, seen as the eye height. Down to the crouch to grab the lower bar
            // (the gate does not move), then the gate comes up with the eye, slow at first and faster as the legs straighten, on
            // over the head into the latch at about 1.5 s. No shake and no tilt: the view direction stays as the mouse left it.
            walker.Restart(false); Face(open, -1);
            var view = walker.Eye.transform.rotation;
            var curve = new List<float>(); var eyes = new List<float>(); var heights = new List<float>();
            float turned = 0, barsAside = 0;
            int n = Hold(200, () => open.Open, () =>
            {
                curve.Add(open.Lift); eyes.Add(walker.EyeHeight); heights.Add(controller.height);
                turned = Mathf.Max(turned, Quaternion.Angle(view, walker.Eye.transform.rotation));
                barsAside = Mathf.Max(barsAside, Mathf.Abs(open.Bars.localPosition.x) + Mathf.Abs(open.Bars.localPosition.z));
            });
            float At(List<float> list, float seconds) => list.Count == 0 ? -1 : list[Mathf.Clamp(Mathf.RoundToInt(seconds / Step) - 1, 0, list.Count - 1)];
            int firstUp = curve.FindIndex(v => v > 0), low = eyes.FindIndex(e => e <= FloorDraftWalker.CrouchEye + 0.005f), stood = eyes.FindIndex(e => e >= FloorDraftWalker.StandEye - 0.001f);
            Check(n > 0 && turned < 0.01f && barsAside < 0.0001f, "no shake and no tilt while a survivor lifts: the view turns " + turned.ToString("0.000") + " degrees, the bars move " + barsAside.ToString("0.0000") + " m aside");
            Check(n > 0 && low >= 0 && Mathf.Abs((low + 1) * Step - FloorDraftWalker.GrabSeconds) <= Step + 0.001f && firstUp >= low && Mathf.Abs(At(heights, FloorDraftWalker.GrabSeconds) - FloorDraftWalker.CrouchHeight) < 0.01f,
                "the survivor first goes down to the crouch (eye " + FloorDraftWalker.CrouchEye + " m after " + ((low + 1) * Step).ToString("0.00") + " s, body " + At(heights, FloorDraftWalker.GrabSeconds).ToString("0.00") +
                " m) and only then does the gate move (" + ((firstUp + 1) * Step).ToString("0.00") + " s)");
            bool together = true;
            for (int i = Mathf.Max(1, firstUp + 1); i < Mathf.Max(1, stood); i++) together &= eyes[i] > eyes[i - 1] && curve[i] > curve[i - 1];
            float pull = FloorDraftWalker.PullEnd - FloorDraftWalker.GrabSeconds, third = pull / 3, g0 = FloorDraftWalker.GrabSeconds;
            float firstThird = At(curve, g0 + third), middleThird = At(curve, g0 + 2 * third) - At(curve, g0 + third);
            Check(n > 0 && stood > firstUp && together && Mathf.Abs(At(curve, (stood + 1) * Step) - FloorDraftWalker.StandUpLift) < 0.03f && Mathf.Abs(heights[stood] - FloorDraftWalker.StandHeight) < 0.01f,
                "then the eye and the gate rise together until the body stands (" + ((stood + 1) * Step).ToString("0.00") + " s, gate " + At(curve, (stood + 1) * Step).ToString("0.00") + ", body " + (stood >= 0 ? heights[stood] : 0).ToString("0.00") + " m)");
            Check(n > 0 && middleThird > 1.5f * firstThird, "slow at first, faster as the legs straighten: the middle third of the pull lifts " + middleThird.ToString("0.00") + ", the first " + firstThird.ToString("0.00"));
            Check(n > 0 && Mathf.Abs(n * Step - FloorDraftWalker.LatchSeconds) <= 0.05f && curve.Max() > 1.005f && open.Lift == 1 && CollidersOff(open) &&
                Mathf.Abs(open.Bars.localPosition.y - H) < 0.001f, "it goes over the head into the latch (up to " + (curve.Count > 0 ? curve.Max() : 0).ToString("0.000") + ") and is latched after " + (n * Step).ToString("0.00") +
                " s, about " + FloorDraftWalker.LatchSeconds + ", fully in the wall piece, collider off");
            Release(40);
            Check(open.Open && open.Lift == 1 && Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f, "a latched gate stays up when E is let go; the survivor stands");
            Forward(50);
            Check(Across(open) > 0.3f, "a survivor walks through the latched gate");
            var numbers = new List<string> { "survivor: eye at the crouch " + ((low + 1) * Step).ToString("0.00") + " s, gate moves " + ((firstUp + 1) * Step).ToString("0.00") + " s, standing " + ((stood + 1) * Step).ToString("0.00") +
                " s at lift " + At(curve, (stood + 1) * Step).ToString("0.00") + ", pull thirds " + firstThird.ToString("0.00") + "/" + middleThird.ToString("0.00") + "/" + (1 - At(curve, g0 + 2 * third)).ToString("0.00") +
                ", peak " + curve.Max().ToString("0.000") + ", latched " + (n * Step).ToString("0.00") + " s" };
            // A standing body in the opening keeps a released gate up; it falls once the body has left.
            walker.PlaceAt(Flat(open.Opening.center), Mathf.Atan2(Normal(open).x, Normal(open).z) * Mathf.Rad2Deg);
            walker.Interact(false, Step);
            n = Hold(40, () => !open.Open);
            float lowest = open.Lift;
            for (int i = 0; i < 60; i++) { walker.Interact(false, Step); lowest = Mathf.Min(lowest, open.Lift); }
            Check(n > 0 && !open.Open && lowest >= 1 - 0.0001f, "a released gate stays up over a standing body in its opening (lowest " + (lowest * H).ToString("0.00") + " m)");
            Forward(50); Release(60);
            Check(Across(open) > 0.3f && Shut(open) && !open.Locked, "and falls shut once the body has left (" + (open.Lift * H).ToString("0.00") + " m; body " + Across(open).ToString("0.00") + " m across, rest " + (open.RestOnBody() * H).ToString("0.00") + ")");
            // Let go at 60%: it falls back by its weight, fast, and the body goes back to standing.
            Face(open, -1);
            n = Hold(200, () => open.Lift >= 0.6f);
            int fell = 0; walker.Interact(false, Step);
            for (fell = 1; fell < 100 && open.Lift > 0; fell++) walker.Interact(false, Step);
            Release(20);
            Check(n > 0 && Shut(open) && fell * Step < 0.8f && Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f && Mathf.Abs(controller.height - FloorDraftWalker.StandHeight) < 0.001f,
                "let go at 60% the gate falls shut by its weight in " + (fell * Step).ToString("0.00") + " s and the body stands again (eye " + walker.EyeHeight.ToString("0.00") + ")");
            numbers.Add("fall from 60% " + (fell * Step).ToString("0.00") + " s");
            // Let go while grabbing: the body comes back up; crouch held, it stays crouched.
            Face(open, -1); Hold(10, () => false); float half = walker.EyeHeight; Release(30);
            Check(open.Lift == 0 && half < FloorDraftWalker.StandEye - 0.1f && Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f, "let go while grabbing, the gate has not moved and the body comes back up (" + half.ToString("0.00") + " -> " + walker.EyeHeight.ToString("0.00") + ")");
            // Going down and pulling: at most 1.5 m/s, no sprint, no jump.
            Face(open, -1);
            float fastest = 0, floorY = walker.transform.position.y; bool sprinted = false, jumpedLifting = false;
            for (int i = 0; i < 25; i++)
            {
                var before = Flat(walker.transform.position);
                walker.Step(new FloorDraftWalker.Controls { Use = true, Sprint = true, Jump = i == 10, Axes = new Vector2(1, 0) }, Step);
                if (i == 10) jumpedLifting |= !walker.Lifting;
                jumpedLifting |= walker.transform.position.y > floorY + 0.2f;   // a jump would rise 1 m within the next steps
                fastest = Mathf.Max(fastest, Vector3.Distance(before, Flat(walker.transform.position)) / Step); sprinted |= walker.Sprinting;
            }
            bool cappedStill = walker.Lifting;
            Release(60);
            Check(cappedStill && fastest <= FloorDraftWalker.LiftMoveSpeed + 0.05f && fastest > 0.5f && !sprinted && !jumpedLifting, "going down and pulling, a survivor moves at most " + FloorDraftWalker.LiftMoveSpeed + " m/s (" +
                fastest.ToString("0.00") + "), cannot sprint (" + sprinted + ") or jump (" + jumpedLifting + ")");
            // Crouch held: the gate stops at the duck height and the eye stays low; let go of crouch with E held and the body stands
            // up with the gate to the latch. Holding at the duck height there is no speed cap.
            Face(open, -1);
            var crouchHeld = new FloorDraftWalker.Controls { Use = true, Crouch = true };
            float eyeHigh = 0; int held = -1;
            for (int i = 1; i <= 120 && held < 0; i++) { walker.Step(crouchHeld, Step); eyeHigh = Mathf.Max(eyeHigh, walker.EyeHeight); if (walker.Holding) held = i; }
            Hold(20, () => false);   // (Interact alone: the crouch key stays as it was)
            Check(held > 0 && Mathf.Abs(open.Lift - FloorDraftWalker.DuckLift) < 0.001f && eyeHigh <= FloorDraftWalker.CrouchEye + 0.001f && !open.Open && walker.Holding,
                "crouch held, the gate stops at the duck height " + (open.Lift * H).ToString("0.00") + " m after " + (held * Step).ToString("0.00") + " s and stays; the eye stays at " + eyeHigh.ToString("0.00") + " m");
            float holdSpeed = 0;
            for (int i = 0; i < 10; i++)
            {
                var before = Flat(walker.transform.position);
                walker.Step(new FloorDraftWalker.Controls { Use = true, Crouch = true, Axes = new Vector2(1, 0) }, Step);
                holdSpeed = Mathf.Max(holdSpeed, Vector3.Distance(before, Flat(walker.transform.position)) / Step);
            }
            bool stillHolding = walker.Holding && !walker.Lifting;
            Face(open, -1);
            for (int i = 0; i < 120 && !walker.Holding; i++) walker.Step(crouchHeld, Step);
            n = -1;
            for (int i = 1; i <= 60 && n < 0; i++) { walker.Step(new FloorDraftWalker.Controls { Use = true }, Step); if (open.Open) n = i; }
            Release(30);
            Check(stillHolding && Mathf.Abs(holdSpeed - FloorDraftWalker.CrouchSpeed) < 0.05f, "holding at the duck height there is no speed cap: " + holdSpeed.ToString("0.00") + " m/s crouched");
            Check(n > 0 && open.Lift == 1 && n * Step <= FloorDraftWalker.LatchSeconds - FloorDraftWalker.PullEnd + 0.4f && Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f,
                "let go of crouch with E held: the body stands up and the gate goes on to the latch (" + n * Step + " s more)");
            numbers.Add("duck height " + (FloorDraftWalker.DuckLift * H).ToString("0.00") + " m held after " + (held * Step).ToString("0.00") + " s, on to the latch " + (n * Step).ToString("0.00") + " s; lifting speed " + fastest.ToString("0.00") + ", holding speed " + holdSpeed.ToString("0.00") + " m/s");
            // Pulling down: a tug shorter than 0.3 s does nothing; a 0.3 s tug frees the latch and the gate falls by its weight; no shake.
            Face(open, -1);
            Hold(8, () => false); Release(10);
            bool stays = open.Open && open.Lift == 1;
            float tugAside = 0;
            n = Hold(60, () => !open.Open, () => tugAside = Mathf.Max(tugAside, Mathf.Abs(open.Bars.localPosition.x) + Mathf.Abs(open.Bars.localPosition.z)));
            for (fell = 0; fell < 100 && open.Lift > 0; fell++) walker.Interact(false, Step);
            numbers.Add("tug " + (n * Step).ToString("0.00") + " s, then a fall from the top " + (fell * Step).ToString("0.00") + " s");
            Check(stays && Took(n, FloorDraftWalker.TugSeconds) && Shut(open) && fell * Step < 0.8f && tugAside < 0.0001f, "a short tug does not free the latch (" + stays + "); a " + FloorDraftWalker.TugSeconds + " s tug does (" +
                n * Step + " s), without a shake, and the gate falls shut in " + (fell * Step).ToString("0.00") + " s");
            Face(open, -1); walker.SetCrouch(true); Forward(60);
            float crouched = Across(open); walker.SetCrouch(false);
            Face(open, -1);
            for (int k = 0; k < 4; k++) { walker.Jump(); Forward(40); }
            Check(crouched < -0.3f && Across(open) < -0.3f, "nobody passes a closed gate crouching (" + crouched.ToString("0.00") + ") or jumping (" + Across(open).ToString("0.00") + ")");
            open.Set(FloorDraftWalker.DuckLift);
            Face(open, -1); Forward(60);
            float standing = Across(open);
            walker.SetCrouch(true); Face(open, -1); Forward(80);
            float ducked = Across(open); walker.SetCrouch(false);
            open.Set(0);
            Check(standing < -0.3f && ducked > 0.3f, "under a gate at the duck height a standing body stops (" + standing.ToString("0.00") + ") and a crouched one passes (" + ducked.ToString("0.00") + ")");

            // Monster (Bora 2026-12-19): punch only. Dark sight on from the start.
            walker.Restart(true);
            bool sightAtStart = walker.DarkSight, off = !walker.SetDarkSight(!walker.DarkSight), on = walker.SetDarkSight(!walker.DarkSight);
            Check(sightAtStart && off && on, "the monster starts with dark sight on; N turns it off and on again");
            // An unlocked gate (Bora 2026-12-19: "it crouches and lifts it up with one hand a bit faster than the survivor"): down
            // to the crouch with the gate still, then eye and gate rise together, over the head into the latch at about 1.1 s,
            // more evenly than the survivor's pull. Quiet, undamaged, no shake, no tilt.
            // Evenness: the fastest step of the rise over the slowest, from the gate's first move until it reaches the top, the
            // first and last moving steps left out (they hold part of a step).
            float Unevenness(List<float> lifts)
            {
                int first = lifts.FindIndex(v => v > 0), top = lifts.FindIndex(v => v >= 1);
                float most = 0, least = float.MaxValue;
                for (int i = first + 2; first >= 0 && i < top; i++) { float d = lifts[i] - lifts[i - 1]; most = Mathf.Max(most, d); least = Mathf.Min(least, d); }
                return least > 0 && least < float.MaxValue ? most / least : float.MaxValue;
            }
            float survivorUneven = Unevenness(curve);
            Face(open, -1);
            var monsterView = walker.Eye.transform.rotation;
            var mCurve = new List<float>(); var mEyes = new List<float>(); var texts = new List<string>();
            float viewTurn = 0, monsterAside = 0;
            n = Hold(200, () => open.Open, () =>
            {
                mCurve.Add(open.Lift); mEyes.Add(walker.EyeHeight); texts.Add(walker.GateText);
                viewTurn = Mathf.Max(viewTurn, Quaternion.Angle(monsterView, walker.Eye.transform.rotation));
                monsterAside = Mathf.Max(monsterAside, Mathf.Abs(open.Bars.localPosition.x) + Mathf.Abs(open.Bars.localPosition.z));
            });
            float latched = n * Step;
            int mUp = mCurve.FindIndex(v => v > 0), mLow = mEyes.Count == 0 ? -1 : mEyes.IndexOf(mEyes.Min()), mStood = mEyes.FindIndex(e => e >= FloorDraftWalker.StandEye - 0.001f);
            bool mTogether = true;
            for (int i = Mathf.Max(1, mUp + 1); i < Mathf.Max(1, mStood); i++) mTogether &= mEyes[i] > mEyes[i - 1] && mCurve[i] > mCurve[i - 1];
            float monsterUneven = Unevenness(mCurve);
            Check(n > 0 && Mathf.Abs(latched - FloorDraftWalker.MonsterLatchSeconds) <= 0.05f && latched <= FloorDraftWalker.LatchSeconds - 0.3f && latched >= 0.6f + 0.3f,
                "the monster lifts an unlocked gate into its latch in " + latched.ToString("0.00") + " s, about " + FloorDraftWalker.MonsterLatchSeconds + ": well under the survivor's " + FloorDraftWalker.LatchSeconds + " s, well over the old punch's 0.6 s");
            // (0.25 s is 12.5 steps of 50 Hz, so the eye's lowest point may stay up to one step's glide over the crouch.)
            Check(n > 0 && mLow >= 0 && mEyes[mLow] <= FloorDraftWalker.CrouchEye + 0.02f && Mathf.Abs((mLow + 1) * Step - FloorDraftWalker.MonsterGrabSeconds) <= Step + 0.001f && mUp >= mLow,
                "the monster first goes down to the crouch (eye " + (mLow >= 0 ? mEyes[mLow] : -1).ToString("0.000") + " m after " + ((mLow + 1) * Step).ToString("0.00") + " s) and only then does the gate move (" + ((mUp + 1) * Step).ToString("0.00") + " s)");
            Check(n > 0 && mStood > mUp && mTogether && mCurve.Max() > 1.005f, "then its eye and the gate rise together until it stands (" + ((mStood + 1) * Step).ToString("0.00") + " s) and the gate goes over the head into the latch (up to " +
                (mCurve.Count > 0 ? mCurve.Max() : 0).ToString("0.000") + ")");
            Check(n > 0 && monsterUneven < 2.5f && monsterUneven * 4 < survivorUneven, "the monster's rise is more even: fastest step over slowest " + monsterUneven.ToString("0.00") + ", the survivor's " + survivorUneven.ToString("0.00"));
            Check(n > 0 && viewTurn < 0.01f && monsterAside < 0.0001f, "no shake and no tilt while the monster lifts: the view turns " + viewTurn.ToString("0.000") + " degrees, the bars move " + monsterAside.ToString("0.0000") + " m aside");
            Release(30);
            texts.Add(walker.GateText);
            Check(open.Open && open.Lift == 1 && !open.Broken && open.Jolts == 0 && open.Bars.gameObject.activeSelf && open.Bars.GetComponent<Renderer>().enabled && CollidersOff(open) &&
                Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f, "the lifted gate is latched and undamaged, and the monster stands");
            Check(texts.Count > 0 && texts.All(t => !t.ToLowerInvariant().Contains("hear")) && texts.Any(t => t.Contains("Grabbing")) && texts.Any(t => t.Contains("one hand")) && texts.Any(t => t.StartsWith("Latched")) &&
                FloorDraftWalker.PartNames(true).SequenceEqual(new[] { "grabbing", "lifting with one hand", "latched" }),
                "the lift is quiet, nobody hears it; its text and bar say grabbing, lifting with one hand, latched (" + string.Join(" | ", texts.Distinct()) + ")");
            numbers.Add("monster lift: eye at the crouch " + ((mLow + 1) * Step).ToString("0.00") + " s, gate moves " + ((mUp + 1) * Step).ToString("0.00") + " s, standing " + ((mStood + 1) * Step).ToString("0.00") +
                " s, latched " + latched.ToString("0.00") + " s; unevenness " + monsterUneven.ToString("0.00") + " (survivor " + survivorUneven.ToString("0.00") + ")");
            n = Hold(60, () => !open.Open);
            Check(n < 0 && open.Open && open.Lift == 1, "the monster cannot pull an open gate down (" + walker.GateText + ")");
            Release(1);
            walker.Monster = false; Face(open, -1);
            n = Hold(60, () => !open.Open); Release(60);
            Check(Took(n, FloorDraftWalker.TugSeconds) && Shut(open), "a survivor pulls a gate the monster lifted down again");
            // Let go before the latch: the gate falls shut by its weight and the monster stands again.
            walker.Restart(true); Face(open, -1);
            n = Hold(200, () => open.Lift >= 0.6f);
            for (fell = 1; fell < 100 && open.Lift > 0; fell++) walker.Interact(false, Step);
            Release(20);
            Check(n > 0 && Shut(open) && fell * Step < 0.8f && walker.GatesOpened == 0 && Mathf.Abs(walker.EyeHeight - FloorDraftWalker.StandEye) < 0.001f,
                "the monster lets go at 60%: the gate falls shut in " + (fell * Step).ToString("0.00") + " s and the monster stands again");
            // The crouch key does not hold the monster's lift at the duck height: it goes on to the latch.
            Face(open, -1);
            bool everHeld = false; n = -1;
            for (int i = 1; i <= 200 && n < 0; i++) { walker.Step(new FloorDraftWalker.Controls { Use = true, Crouch = true }, Step); everHeld |= walker.Holding; if (open.Open) n = i; }
            walker.Step(new FloorDraftWalker.Controls(), Step); Release(30);
            Check(!everHeld && Took(n, FloorDraftWalker.MonsterLatchSeconds), "with the crouch key held the monster's lift does not stop at the duck height; latched in " + (n * Step).ToString("0.00") + " s");
            walker.Monster = false; Face(open, -1); Hold(60, () => !open.Open); Release(60);
            // Lifting, the monster moves at most the lifting speed, no jump.
            walker.Restart(true); Face(open, -1);
            float mFastest = 0, mFloor = walker.transform.position.y; bool mJumped = false;
            for (int i = 0; i < 25; i++)
            {
                var before = Flat(walker.transform.position);
                walker.Step(new FloorDraftWalker.Controls { Use = true, Sprint = true, Jump = i == 10, Axes = new Vector2(1, 0) }, Step);
                if (i == 10) mJumped |= !walker.Lifting;
                mJumped |= walker.transform.position.y > mFloor + 0.2f;
                mFastest = Mathf.Max(mFastest, Vector3.Distance(before, Flat(walker.transform.position)) / Step);
            }
            bool mCapped = walker.Lifting;
            Release(60);
            Check(mCapped && mFastest <= FloorDraftWalker.LiftMoveSpeed + 0.05f && mFastest > 0.5f && !mJumped, "lifting, the monster moves at most " + FloorDraftWalker.LiftMoveSpeed + " m/s (" + mFastest.ToString("0.00") + ") and cannot jump (" + mJumped + ")");
            if (open.Open) { walker.Monster = false; Face(open, -1); Hold(60, () => !open.Open); Release(60); }
            open.Reset();
            int steps;

            // Locked: no key, a key from the floor, unlocked for good; the monster breaks it in three punches and it stays broken.
            var locked = gates.First(g => g.LockedAtStart && Has(g, -1.2f) && Has(g, 1.2f));
            walker.Restart(false); Face(locked, -1);
            n = Hold(100, () => locked.Open || !locked.Locked);
            Check(n < 0 && locked.Locked && !locked.Open && walker.GateText.ToLowerInvariant().Contains("key"), "a survivor without a key cannot open a locked gate (" + walker.GateText + ")");
            var key = walker.Things.Cast<Transform>().First(t => t.name == "Key");
            var keyAt = FloorOneMap.Centre(body.OrderBy(c => Vector3.Distance(FloorOneMap.Centre(c), Flat(key.position))).First());
            walker.PlaceAt(keyAt, 0); walker.Move(Vector2.zero, false, Step);
            Check(walker.Keys == 1 && !key.gameObject.activeSelf, "a survivor picks up a key like an item (" + walker.Keys + " keys)");
            Face(locked, -1);
            walker.Interact(true, Step);
            bool unlocked = walker.Keys == 0 && !locked.Locked && !locked.Locks.gameObject.activeSelf;
            n = Hold(200, () => locked.Open);
            Check(unlocked && Took(n + 1, FloorDraftWalker.LatchSeconds), "a key unlocks the gate at once, is used up, and the gate lifts as usual (" + (n + 1) * Step + " s)");
            walker.Interact(false, Step);
            n = Hold(200, () => !locked.Open); Release(60);
            int again = Hold(200, () => locked.Open);
            Check(Took(n, FloorDraftWalker.TugSeconds) && Took(again, FloorDraftWalker.LatchSeconds) && walker.Keys == 0 && !locked.Locked, "the gate stays unlocked: pulled down and lifted again without a key");
            walker.Restart(true); Face(locked, -1);
            var heard = new List<string>(); var jolts = new List<float>(); steps = 0; bool bends = true, stood2 = true; float breakShake = 0;
            n = Hold(400, () => locked.Broken, () =>
            {
                steps++;
                if (!locked.Broken && !CollidersOn(locked)) stood2 = false;
                breakShake = Mathf.Max(breakShake, Mathf.Abs(locked.Bars.localPosition.x));
                if (locked.Jolts > jolts.Count)
                {
                    jolts.Add(steps * Step); heard.Add(walker.GateText);
                    bends &= locked.Bends.Length == FloorDraftWalker.BreakJolts && locked.Bends[locked.Jolts - 1].gameObject.activeSelf && !locked.Bars.GetComponent<Renderer>().enabled &&
                        locked.Bends.Count(b => b.gameObject.activeSelf) == 1;
                }
            });
            bool onTime = jolts.Count == FloorDraftWalker.BreakJolts && jolts.Zip(FloorDraftWalker.BreakJoltTimes, (a, b) => Mathf.Abs(a - b) <= Step + 0.001f).All(x => x);
            Check(Took(n, FloorDraftWalker.MonsterBreakSeconds) && onTime && bends && stood2 && locked.Open && CollidersOff(locked) && !locked.Bars.gameObject.activeSelf && locked.Bent.gameObject.activeSelf &&
                heard.Count == FloorDraftWalker.BreakJolts && heard.All(h => h.Contains(FloorDraftWalker.BreakHeardMetres.ToString("0") + " m")) && breakShake <= FloorDraftWalker.JoltShakeMetres + 0.0001f,
                "the monster breaks a locked gate in " + FloorDraftWalker.MonsterBreakSeconds + " s with three punches at " + string.Join(", ", jolts.Select(j => j.ToString("0.00"))) +
                " s, the bars bending at each and holding until they give, shaking at most " + breakShake.ToString("0.000") + " m; each punch is heard within " + FloorDraftWalker.BreakHeardMetres + " m (" + string.Join(" | ", heard) + ")");
            numbers.Add("break " + (n * Step).ToString("0.00") + " s, punches at " + string.Join("/", jolts.Select(j => j.ToString("0.00"))) + " s");
            Debug.Log("[BPVP-FLOOR1-WALK] gates: " + string.Join("; ", numbers));
            walker.Interact(false, Step); Forward(60);
            Check(Across(locked) > 0.3f, "the monster walks through the broken gate");
            walker.Monster = false; Face(locked, 1);
            n = Hold(60, () => !locked.Open);
            Check(n < 0 && locked.Broken && locked.Open && walker.GateText.ToLowerInvariant().Contains("broken"), "a broken gate cannot be pulled down (" + walker.GateText + ")");
            walker.Restart(true); walker.PlaceAt(keyAt, 0); walker.Move(Vector2.zero, false, Step);
            Check(walker.Keys == 0 && key.gameObject.activeSelf, "the monster cannot take a key");
            walker.Restart(false);
        }

        // Duck under (Bora 2026-12-19: "when still pressing e you go very slowly under the gate or get stuck"). By the player's
        // own controls (FloorDraftWalker.Step): crouched, hold E at a closed gate until it holds still, then walk through with E
        // held. From both sides, at a 2.0 m, a 2.5 m and a 3.0 m gate (the 3.0 m one built on free floor for the check).
        private static void DuckUnder(FloorOneMap map, FloorDraftWalker.Gate[] gates, FloorDraftWalker.Gate open, Func<FloorDraftWalker.Gate, Vector3> Normal,
            Func<Vector3, Vector3> Flat, Func<FloorDraftWalker.Gate, float, bool> Has, Func<FloorDraftWalker.Gate, float> Across, Action<FloorDraftWalker.Gate, float, float> Face)
        {
            float Width(FloorDraftWalker.Gate g) => Mathf.Max(g.Opening.size.x, g.Opening.size.z);
            var narrow = gates.First(g => Mathf.Abs(Width(g) - 2f) < 0.01f && Has(g, -1.2f) && Has(g, 1.2f));
            var wide = WideTestGate(map, gates);
            var all = new[] { narrow, open, wide };
            var saved = walker.Gates;
            walker.Gates = gates.Concat(new[] { wide }).ToArray();
            var results = new List<string>();
            foreach (var g in all)
                foreach (float side in new[] { -1f, 1f })
                    foreach (bool keepE in new[] { true, false })
                    {
                        walker.Restart(false);
                        g.Locked = false; g.Locks.gameObject.SetActive(false);   // a locked 2.0 m gate, opened with a key
                        var (seconds, stops, lowest, trace, shut) = DuckPass(g, side, Normal, Flat, Across, Face, keepE: keepE);
                        float depth = Mathf.Min(g.Opening.size.x, g.Opening.size.z), expected = (depth + Radius + 1) / FloorDraftWalker.CrouchSpeed;
                        string what = Width(g).ToString("0.0") + " m gate " + g.Name + " from side " + side + (keepE ? ", E held" : ", E let go");
                        results.Add(what + ": " + (seconds < 0 ? "not through" : seconds.ToString("0.00") + " s") + ", stops " + stops + ", lowest bars " + (lowest * FloorDraftWalker.GateHeight).ToString("0.00") + " m" + (shut ? ", shut after" : ", NOT shut after"));
                        Check(seconds > 0 && Mathf.Abs(seconds - expected) <= 0.05f * expected + 2 * Step && stops == 0,
                            "crouched, a body passes under the held " + what + " at the crouch speed: " + (depth + Radius + 1).ToString("0.00") + " m in " + expected.ToString("0.00") +
                            " s, not " + seconds.ToString("0.00") + " s with " + stops + " stopped steps; trace " + trace);
                        Check(lowest >= FloorDraftWalker.DuckLift - 0.0001f && shut, "the " + what + " stays up while the body is in its opening (lowest " + (lowest * FloorDraftWalker.GateHeight).ToString("0.00") +
                            " m) and falls shut once it has left (" + shut + ")");
                        g.Reset();
                    }
            Debug.Log("[BPVP-FLOOR1-WALK] duck under: " + string.Join("; ", results));
            // How players come at it: looking up or down, off the middle, walking at once while the gate is pulled, frame times.
            var slow = new List<string>(); int tries = 0;
            foreach (float pitch in new[] { -35f, 0f, 30f })
                foreach (float offset in new[] { 0f, 0.6f })
                    foreach (bool atOnce in new[] { false, true })
                        foreach (float dt in new[] { Step, 1 / 120f })
                        {
                            walker.Restart(false);
                            var (s, st, lo, tr, sh) = DuckPass(open, -1, Normal, Flat, Across, Face, pitch, offset, atOnce, dt);
                            float expected = (Mathf.Min(open.Opening.size.x, open.Opening.size.z) + Radius + 1) / FloorDraftWalker.CrouchSpeed; tries++;
                            if (s < 0 || (!atOnce && (Mathf.Abs(s - expected) > 0.05f * expected + 2 * dt || st > 0)) || !sh)
                                slow.Add($"pitch {pitch} offset {offset} atOnce {atOnce} dt {dt:0.000}: {(s < 0 ? "stuck" : s.ToString("0.00") + " s")} stops {st} shut {sh} [{tr}]");
                            open.Reset();
                        }
            Check(slow.Count == 0, "looking up or down, off the middle, walking at once, at 50 and 120 frames a second, a crouched body never gets stuck under a held gate: " +
                slow.Count + " of " + tries + " slow or stuck: " + string.Join(" | ", slow.Take(3)));
            // Changing its mind under the gate: halt, turn round, back out, let go of E, try to stand up; never stuck, the gate
            // up while the body is under it and shut after.
            foreach (var kind in new[] { "halt", "turn", "back", "release", "stand" })
                foreach (float dt in new[] { Step, 1 / 120f })
                {
                    walker.Restart(false);
                    var (ok, report) = DuckScenario(open, kind, dt, Normal, Flat, Across, Face);
                    results.Add(kind + " " + dt.ToString("0.000") + ": " + report);
                    Check(ok, "under a held gate a crouched body can " + kind + " and get out without stopping (" + dt.ToString("0.000") + " s frames): " + report);
                    open.Reset();
                }
            Debug.Log("[BPVP-FLOOR1-WALK] duck under, changing its mind: " + string.Join("; ", results.Skip(12)));
            walker.Gates = saved;
            walker.Restart(false);
            Object.DestroyImmediate(wide.Bars.parent.gameObject);
            Physics.SyncTransforms();
        }

        // A 3.0 m gate across free floor with 3 m of body places on both sides, at least 5 m from every drawn gate and doorway.
        private static FloorDraftWalker.Gate WideTestGate(FloorOneMap map, FloorDraftWalker.Gate[] gates)
        {
            var body = new HashSet<Vector2Int>(map.PlacesBesideGates());
            var openings = map.bars.Select(b => b.r).Concat(map.doorways.Select(d => d.r)).Select(r => new Vector3((r[0] + r[2]) / 2, 0, (r[1] + r[3]) / 2)).ToList();
            foreach (var c in body.OrderBy(c => c.x).ThenBy(c => c.y))
            {
                float x0 = c.x * FloorOneMap.Cell, z0 = c.y * FloorOneMap.Cell;
                var rect = new[] { x0, z0, x0 + 3f, z0 + 0.5f };
                var mid = new Vector3(x0 + 1.5f, 0, z0 + 0.25f);
                if (openings.Any(o => Vector3.Distance(o, mid) < 5)) continue;
                bool ok = true;
                for (float x = x0 - 0.25f; x < x0 + 3.5f && ok; x += 0.5f)
                    for (float z = z0 - 2.75f; z < z0 + 3.5f && ok; z += 0.5f)
                    {
                        var cell = FloorOneMap.CellAt(new Vector3(x, 0, z));
                        ok = body.Contains(cell) && map.Ceiling(cell) >= 3f;
                    }
                if (!ok) continue;
                var root = GameObject.Find(FloorOneDraft.RootName).transform.Find("Gates");
                return FloorOneDraft.TestGate(map, root, "Test gate 3.0 m", rect);
            }
            throw new InvalidOperationException("no free floor for a 3.0 m test gate");
        }

        // From `side`, 1 m before the gate, crouched: hold E until the gate stands still, then walk forward with E held until the
        // body is 1 m past the far side of the opening. Seconds from the near side of the opening (-1 when not through in 6 s),
        // steps without movement in between, the lowest the bars came while the body was under them, and a trace every 0.1 s.
        private static (float seconds, int stops, float lowest, string trace, bool shut) DuckPass(FloorDraftWalker.Gate g, float side, Func<FloorDraftWalker.Gate, Vector3> Normal,
            Func<Vector3, Vector3> Flat, Func<FloorDraftWalker.Gate, float> Across, Action<FloorDraftWalker.Gate, float, float> Face,
            float pitch = 0, float offset = 0, bool atOnce = false, float dt = Step, bool keepE = true)
        {
            Face(g, side, 1f);
            if (offset != 0)
            {
                var along = Vector3.Cross(Normal(g), Vector3.up);
                var look = -Normal(g) * side;
                walker.PlaceAt(walker.transform.position + along * offset, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            }
            var c = new FloorDraftWalker.Controls { Crouch = true, Use = true, LookUp = -pitch, Axes = atOnce ? Vector2.up : Vector2.zero };
            float last = -1; int still = 0;
            for (int i = 0; i < 4 / dt && still < 10 && !atOnce; i++) { walker.Step(c, dt); c.LookUp = 0; still = Mathf.Abs(g.Lift - last) < 1e-5f && g.Lift > 0.3f ? still + 1 : 0; last = g.Lift; }
            float half = Mathf.Min(g.Opening.size.x, g.Opening.size.z) / 2;
            float P() => -side * Across(g);
            c.Axes = Vector2.up;
            float enter = -1, lowest = g.Lift; int stops = 0;
            var trace = new List<string>();
            int every = Mathf.RoundToInt(0.1f / dt);
            var controller = walker.GetComponent<CharacterController>();
            bool hit = false;
            for (int k = 0; k < 6 / dt; k++)
            {
                var before = Flat(walker.transform.position);
                if (!keepE && P() >= -half - Radius) c.Use = false;   // let go of E once the body is in the opening
                walker.Step(c, dt); c.LookUp = 0;
                hit |= (controller.collisionFlags & CollisionFlags.Sides) != 0;
                float p = P(), moved = Vector3.Distance(before, Flat(walker.transform.position));
                if (enter < 0 && p >= -half - Radius) enter = k * dt;
                if (!atOnce && moved < 0.2f * FloorDraftWalker.CrouchSpeed * dt) stops++;
                if (p > -half - Radius && p < half + Radius) lowest = Mathf.Min(lowest, g.Lift);
                if (k % every == 0) { trace.Add(p.ToString("0.00") + "@" + (g.Lift * FloorDraftWalker.GateHeight).ToString("0.00") + (walker.Lifting ? "L" : "") + (walker.Aimed() == g ? "A" : "") + (hit ? "S" : "")); hit = false; }
                if (p >= half + 1)
                {
                    // Past it, facing away (E as it was): the gate falls shut within 1.5 s.
                    float seconds = (k + 1) * dt - enter;
                    c.Axes = Vector2.zero;
                    for (int i = 0; i < 1.5f / dt && g.Lift > 0; i++) walker.Step(c, dt);
                    return (seconds, stops, lowest, string.Join(" ", trace), g.Lift == 0 && !g.Open);
                }
            }
            return (-1, stops, lowest, string.Join(" ", trace), false);
        }

        // A pass that changes its mind under the gate (E held throughout unless "release"): from side -1, crouched, the gate held;
        // walk to the bars' plane, then halt 1 s and go on / turn round and walk back / back out with S / let go of E 0.5 s and go
        // on / try to stand up and go on. Reports where the body ended, how long each part took and every stopped step.
        private static (bool ok, string report) DuckScenario(FloorDraftWalker.Gate g, string kind, float dt, Func<FloorDraftWalker.Gate, Vector3> Normal,
            Func<Vector3, Vector3> Flat, Func<FloorDraftWalker.Gate, float> Across, Action<FloorDraftWalker.Gate, float, float> Face)
        {
            Face(g, -1, 1f);
            var c = new FloorDraftWalker.Controls { Crouch = true, Use = true };
            for (int i = 0; i < 1.6f / dt; i++) walker.Step(c, dt);
            float half = Mathf.Min(g.Opening.size.x, g.Opening.size.z) / 2;
            float P() => Across(g);
            var log = new List<string>();
            int stops = 0; bool through = true; float lowest = g.Lift;
            float Run(Func<bool> done, float most, bool countStops = true)
            {
                float t = 0;
                for (; t < most && !done(); t += dt)
                {
                    var before = Flat(walker.transform.position);
                    walker.Step(c, dt); c.Turn = 0;
                    if (Mathf.Abs(P()) < half + Radius) lowest = Mathf.Min(lowest, g.Lift);
                    if (countStops && c.Axes != Vector2.zero && Vector3.Distance(before, Flat(walker.transform.position)) < 0.2f * FloorDraftWalker.CrouchSpeed * dt) stops++;
                }
                through &= done() || !countStops;
                return done() ? t : -1;
            }
            c.Axes = Vector2.up;
            log.Add("to the bars " + Run(() => P() >= 0, 4).ToString("0.00"));
            switch (kind)
            {
                case "halt": c.Axes = Vector2.zero; Run(() => false, 1, false); log.Add("lift after 1 s halt " + (g.Lift * 2.4f).ToString("0.00")); c.Axes = Vector2.up; log.Add("out ahead " + Run(() => P() >= half + 1, 6).ToString("0.00")); break;
                case "turn":
                    c.Axes = Vector2.zero;
                    for (int i = 0; i < 25; i++) { c.Turn = 180f / 25; walker.Step(c, dt); }
                    c.Turn = 0; c.Axes = Vector2.up;
                    log.Add("turned, lift " + (g.Lift * 2.4f).ToString("0.00") + ", out behind " + Run(() => P() <= -half - 1, 6).ToString("0.00")); break;
                case "back": c.Axes = Vector2.down; log.Add("out behind " + Run(() => P() <= -half - 1, 6).ToString("0.00")); break;
                case "release": c.Use = false; c.Axes = Vector2.zero; Run(() => false, 0.5f, false); log.Add("released, bars at " + (g.Lift * 2.4f).ToString("0.00")); c.Axes = Vector2.up; log.Add("out ahead " + Run(() => P() >= half + 1, 6).ToString("0.00")); break;
                case "stand": c.Crouch = false; c.Axes = Vector2.zero; Run(() => false, 0.3f, false); log.Add("stand " + (walker.Crouching ? "refused" : "done") + ", bars " + (g.Lift * 2.4f).ToString("0.00")); c.Axes = Vector2.up; log.Add("out ahead " + Run(() => P() >= half + 1, 6).ToString("0.00")); break;
            }
            c.Use = false; c.Axes = Vector2.zero; Run(() => false, 1.5f, false);
            bool ok = through && stops == 0 && Mathf.Abs(P()) > half + 0.5f && g.Lift == 0 && lowest >= FloorDraftWalker.DuckLift - 0.0001f;
            return (ok, string.Join(", ", log) + ", stops " + stops + ", lowest under it " + (lowest * 2.4f).ToString("0.00") + ", at " + P().ToString("0.00") + ", gate after 1.5 s " + (g.Lift * 2.4f).ToString("0.00"));
        }

        // With graphics only: what the walker's own eye shows in Play mode, lit, dark with the flashlight, and as the monster.
        private static void PlayPictures(FloorOneMap map)
        {
            var eye = walker.Eye;
            System.IO.Directory.CreateDirectory(FloorOneDraftViews.Folder);
            Object.DestroyImmediate(FloorOneDraftViews.Render(eye, 64, 64));
            void Picture(string name, string room, Action set)
            {
                walker.Restart(name.StartsWith("monster"));
                Physics.SyncTransforms();
                var (at, look) = FloorOneDraftViews.LongestView(map, room);
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                walker.PlaceAt(new Vector3(at.x, 0, at.z), yaw);
                set();
                walker.transform.rotation = Quaternion.Euler(0, yaw, 0);
                eye.transform.localRotation = Quaternion.identity;
                var image = FloorOneDraftViews.Render(eye, 960, 540);
                Debug.Log("[BPVP-FLOOR1-WALK] picture " + name + " in " + room + " brightness=" + FloorOneDraftViews.Brightness(image).ToString("0.000"));
                FloorOneDraftViews.Save(image, System.IO.Path.Combine(FloorOneDraftViews.Folder, "play-" + name + ".jpg"));
            }
            Picture("survivor-lit", "Cell Row", () => { });
            Picture("survivor-dark", "Dark Ward", () => { });
            Picture("survivor-flashlight", "Dark Ward", () => walker.ToggleFlashlight());
            Picture("monster-dark", "Pillar Ring", () => walker.SetDarkSight(false));
            Picture("monster-dark-sight", "Pillar Ring", () => walker.SetDarkSight(true));
            walker.Restart(false);
        }

        // Every landmark of the drawing once at its place. Road landmarks: no light, no collider, against the nearest wall,
        // the road left at least 1.5 m wide beside the part below the body's height; each kind with its own shape.
        // The moved ones work in their new rooms; the Pillar Ring holds one landmark.
        private static void CheckLandmarks(Transform root, FloorOneMap map, Action<bool, string> check)
        {
            var built = root.Find("Landmarks").Cast<Transform>().ToList();
            Vector3 At(FloorOneMap.Spot l) => new Vector3(l.at[0], 0, l.at[1]);
            bool Here(Transform t, Vector3 at) => new Vector2(t.position.x - at.x, t.position.z - at.z).magnitude < 0.01f;
            var misplaced = map.landmarks.Where(l => built.Count(t => t.name == l.n && Here(t, At(l))) != 1).Select(l => l.n + " " + At(l)).ToList();
            check(built.Count == map.landmarks.Length && misplaced.Count == 0, "every landmark of the drawing is there once at its place; not " +
                string.Join(", ", misplaced) + " (" + built.Count + " built, " + map.landmarks.Length + " drawn)");
            check(built.Count(t => map.RoomAt(FloorOneMap.CellAt(t.position))?.n == "Pillar Ring") == 1, "the Pillar Ring holds exactly one landmark");
            Bounds Box(Transform t, Func<Renderer, bool> which)
            {
                var parts = t.GetComponentsInChildren<Renderer>().Where(which).ToList();
                if (parts.Count == 0) return new Bounds(t.position, Vector3.zero);
                var b = parts[0].bounds; foreach (var r in parts) b.Encapsulate(r.bounds);
                return b;
            }
            foreach (var l in map.landmarks.Where(l => FloorOneMap.IsRoadLandmark(l.n)))
            {
                var t = built.FirstOrDefault(b => b.name == l.n && Here(b, At(l)));
                if (t == null) continue;
                string what = l.n + " at " + At(l);
                check(t.GetComponentsInChildren<Light>().Length == 0 && t.GetComponentsInChildren<Collider>().Length == 0, what + " has no light and no collider");
                var renderers = t.GetComponentsInChildren<Renderer>();
                check(renderers.Length > 0, what + " shows something");
                var (side, distance) = map.NearestWall(At(l));
                var outward = new Vector3(side.x, 0, side.y);   // toward the wall
                float face = Vector3.Dot(At(l), outward) + distance;   // the wall face along that side
                var all = Box(t, r => true);
                var low = Box(t, r => r.bounds.min.y < 2f);   // the body is 2 m high
                float Gap(Bounds b) => face - Vector3.Dot(b.center, outward) - Mathf.Abs(Vector3.Dot(b.extents, outward));
                float Depth(Bounds b) => b.size == Vector3.zero ? 0 : face - (Vector3.Dot(b.center, outward) - Mathf.Abs(Vector3.Dot(b.extents, outward)));
                check(Gap(all) > -0.01f && Gap(all) < 0.06f, what + " stands against the nearest wall (gap " + Gap(all).ToString("0.000") + " m)");
                float across = map.FreeRun(At(l), side) + map.FreeRun(At(l), -side);
                check(across - Depth(low) >= 1.5f - 0.001f, what + " leaves the road " + (across - Depth(low)).ToString("0.00") + " m wide for the body, not 1.5");
                var along = new Vector3(Mathf.Abs(side.y), 0, Mathf.Abs(side.x));
                switch (l.n)
                {
                    case "pipes":
                        var pipes = t.Cast<Transform>().Where(c => c.name.StartsWith("Pipe")).Select(c => c.GetComponent<Renderer>().bounds).ToList();
                        var brackets = t.Cast<Transform>().Where(c => c.name == "Bracket").Select(c => c.GetComponent<Renderer>().bounds).ToList();
                        check(pipes.Count == 3 && pipes.All(b => b.min.y >= 2.6f - 0.001f && b.max.y <= 3.1f + 0.001f && Vector3.Dot(b.size, along) >= 2f && Vector3.Dot(b.size, along) <= 3.05f) &&
                            pipes.Select(b => Mathf.Round(b.center.y * 100)).Distinct().Count() == 3 && brackets.Count > 0 && brackets.All(b => b.min.y >= 2.55f && b.max.y <= 3.15f),
                            what + ": three parallel pipes along the wall at 2.6 to 3.1 m, up to 3 m long, on brackets");
                        break;
                    case "rubble":
                        float allowed = FloorOneMap.RubbleDepth(across);
                        Debug.Log("[BPVP-FLOOR1-SCENE] " + what + ": " + renderers.Length + " pieces, " + all.max.y.ToString("0.00") + " m high, " + Depth(all).ToString("0.00") +
                            " m deep, " + Vector3.Dot(all.size, along).ToString("0.00") + " m long, road " + across.ToString("0.0") + " m");
                        check(renderers.Length >= 9 && renderers.Length <= 16 && all.max.y >= 0.6f && all.max.y <= 0.82f && all.min.y < 0.02f && renderers.All(r => r.bounds.min.y < 0.6f) &&
                            Depth(all) <= allowed + 0.001f && Depth(all) >= allowed - 0.25f,
                            what + ": a pile of 9 to 16 pieces on the floor, 0.6 to 0.8 m high, at most " + allowed + " m into a road " + across.ToString("0.0") + " m wide (" +
                            renderers.Length + " pieces, " + all.max.y.ToString("0.00") + " m high, " + Depth(all).ToString("0.00") + " m deep)");
                        break;
                    case "warning lamp":
                        var glow = renderers.Where(r => r.sharedMaterial.IsKeywordEnabled("_EMISSION")).ToList();
                        check(glow.Count == 1 && Mathf.Abs(glow[0].bounds.center.y - 2.2f) < 0.1f && glow[0].bounds.size.magnitude < 0.5f &&
                            glow[0].sharedMaterial.GetColor("_EmissionColor").r > 2 * glow[0].sharedMaterial.GetColor("_EmissionColor").b,
                            what + ": one small amber box that glows, on the wall at 2.2 m");
                        break;
                }
            }
            // The moved landmarks in their new rooms.
            Transform One(string name) => built.FirstOrDefault(t => t.name == name);
            var lamp = One("slow red lamp");
            if (lamp != null)
                check(lamp.GetComponentInChildren<Light>()?.shadows == LightShadows.Soft && lamp.GetComponentInChildren<Light>().color.r > 0.8f, "the slow red lamp is a red light with soft shadows");
            var water = One("dripping water");
            if (water != null)
            {
                var room = map.RoomAt(FloorOneMap.CellAt(water.position));
                var wet = water.Find("Wet patch")?.GetComponent<Renderer>().sharedMaterial;
                bool glows = wet != null && wet.IsKeywordEnabled("_EMISSION");
                check(water.Find("Drop") != null && wet != null && glows == (room.light != "dark"),
                    "the dripping water has a drop and a wet patch that is lit like its room (" + room.n + ", " + room.light + ")");
            }
            var cables = One("hanging cables");
            if (cables != null)
            {
                var hanging = cables.Cast<Transform>().Where(c => c.name.StartsWith("Cable")).ToList();
                check(hanging.Count >= 5 && hanging.All(c => map.IsFree(FloorOneMap.CellAt(c.position)) &&
                    Mathf.Abs(c.GetComponent<Renderer>().bounds.max.y - map.Ceiling(FloorOneMap.CellAt(c.position))) < 0.01f && c.GetComponent<Renderer>().bounds.min.y > 1f),
                    "the cables hang from the ceiling over free floor");
            }
        }

        private static float Snap(float v) => Mathf.Round(v / FloorOneMap.Cell) * FloorOneMap.Cell;

        // Heights from the drawing, seen in the scene. Visible surfaces get temporary mesh colliders on a layer of their own,
        // so rays meet what the eye sees and not the invisible walls.
        private const int ProbeLayer = 31;
        private static void CheckHeights(Transform root, FloorOneMap map, Action<bool, string> check)
        {
            var probes = new List<GameObject>();
            var wallPieces = new[] { "Gates", "Doorways" }.Where(part => root.Find(part) != null)
                .SelectMany(part => root.Find(part).GetComponentsInChildren<MeshFilter>()).Where(f => f.name == "Wall piece").ToArray();
            foreach (var filter in new[] { "Surfaces", "Ceilings", "Card doors" }.SelectMany(part => root.Find(part).GetComponentsInChildren<MeshFilter>()).Concat(wallPieces))
                {
                    var probe = new GameObject("Probe " + filter.name) { layer = ProbeLayer };
                    probe.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                    probe.transform.localScale = filter.transform.lossyScale;
                    probe.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    probes.Add(probe);
                }
            Physics.SyncTransforms();
            const int mask = 1 << ProbeLayer;
            // A little off the cell centre, so a ray never runs along the diagonal edge of a quad.
            float Up(Vector3 from) => Physics.Raycast(from + new Vector3(0.013f, 0, 0.007f), Vector3.up, out var hit, 20, mask) ? hit.point.y : -1;
            try
            {
                // Each room's ceiling at its own height, over every cell of it (under a gate or doorway the wall piece comes first; see the gates).
                var underGate = new HashSet<Vector2Int>(map.bars.Select(g => g.r).Concat(map.doorways.Select(d => d.r)).SelectMany(FloorOneMap.Cells));
                var wrong = map.CarvedCells.Where(c => !map.IsFull(c) && !map.IsGrate(c) && !underGate.Contains(c))
                    .Where(c => Mathf.Abs(Up(FloorOneMap.Centre(c) + Vector3.up * 0.05f) - map.Ceiling(c)) > 0.01f).Take(4).ToList();
                check(wrong.Count == 0, "every room's ceiling is at its h; not over " + string.Join(" ", wrong.Select(c => map.RoomAt(c).n + " " + FloorOneMap.Centre(c) +
                    " (" + Up(FloorOneMap.Centre(c) + Vector3.up * 0.05f).ToString("0.00") + ", not " + map.Ceiling(c) + ")")));
                // Every wall collider as high as the highest ceiling it touches.
                var walls = map.Walls(); var colliders = root.Find("Walls").GetComponentsInChildren<BoxCollider>();
                var lowWalls = Enumerable.Range(0, walls.Count).Where(i => Mathf.Abs(colliders[i].bounds.max.y - map.WallTop(walls[i])) > 0.01f || colliders[i].bounds.min.y > 0.01f)
                    .Take(3).Select(i => walls[i] + " top " + colliders[i].bounds.max.y.ToString("0.00") + " not " + map.WallTop(walls[i])).ToList();
                check(colliders.Length == walls.Count && lowWalls.Count == 0, "every wall collider is as high as the higher side; not " + string.Join(", ", lowWalls));

                // Openings from a lower into a higher ceiling: from the higher side the wall above the opening is right at the border,
                // and no ray from either side leaves the floor through it.
                bool Ends(Vector3 from, Vector3 direction) => Physics.Raycast(from, direction, 250, mask);
                var openings = map.CarvedCells.Where(map.IsFree).SelectMany(h => FloorOneMap.Sides.Where(s => map.IsFree(h + s) && map.Ceiling(h + s) < map.Ceiling(h) - 0.001f)
                    .Select(s => (high: h, side: s))).ToList();
                var open = new List<string>();
                foreach (var (high, side) in openings)
                {
                    var low = high + side; var toward = new Vector3(side.x, 0, side.y);
                    float lowCeiling = map.Ceiling(low), highCeiling = map.Ceiling(high);
                    foreach (float y in new[] { lowCeiling + 0.05f, (lowCeiling + highCeiling) / 2, highCeiling - 0.05f })
                        if (!Physics.Raycast(FloorOneMap.Centre(high) + Vector3.up * y, toward, out var hit, 0.3f, mask) || Mathf.Abs(hit.distance - FloorOneMap.Cell / 2) > 0.02f)
                            open.Add(map.RoomAt(high).n + " at " + FloorOneMap.Centre(high) + " toward " + map.RoomAt(low).n + " at " + y.ToString("0.00") + " m");
                    foreach (float slope in new[] { 0f, 30, 60, 80 })
                    {
                        var up = Mathf.Tan(slope * Mathf.Deg2Rad);
                        var back = (-toward + Vector3.up * up).normalized;   // from the lower side toward the higher room
                        if (!Ends(FloorOneMap.Centre(low) + Vector3.up * (lowCeiling - 0.1f), back))
                            open.Add("from " + map.RoomAt(low).n + " at " + FloorOneMap.Centre(low) + " up " + slope);
                        if (!Ends(FloorOneMap.Centre(low) + Vector3.up * 1.65f, back))
                            open.Add("from " + map.RoomAt(low).n + " at " + FloorOneMap.Centre(low) + " eye, up " + slope);
                        if (!Ends(FloorOneMap.Centre(high) + Vector3.up * 1.65f, (toward + Vector3.up * up).normalized))
                            open.Add("from " + map.RoomAt(high).n + " at " + FloorOneMap.Centre(high) + " eye, up " + slope);
                    }
                }
                check(openings.Count > 20 && open.Count == 0, "the walls above all " + openings.Count + " openings into a higher ceiling are closed from both sides; open: " +
                    string.Join(" | ", open.Take(4)));
                // Nothing in any area looks out into the void: rays from places in every area, eight ways, flat to steep.
                var leaks = new List<string>();
                foreach (var group in map.BodyPlaces().GroupBy(c => map.RoomAt(c).n))
                {
                    var places = group.OrderBy(c => c.x).ThenBy(c => c.y).ToList();
                    for (int k = 0; k < Mathf.Min(8, places.Count); k++)
                    {
                        var eye = FloorOneMap.Centre(places[k * places.Count / Mathf.Min(8, places.Count)]) + Vector3.up * 1.65f;
                        for (int d = 0; d < 8; d++)
                            foreach (float slope in new[] { 0f, 25, 50, 75 })
                            {
                                var direction = Quaternion.Euler(-slope, d * 45, 0) * Vector3.forward;
                                if (!Ends(eye, direction)) leaks.Add(group.Key + " " + eye + " yaw " + d * 45 + " up " + slope);
                            }
                    }
                }
                check(leaks.Count == 0, "no view from any area runs into the void; open: " + string.Join(" | ", leaks.Take(4)));

                // Every solid: a collider as high as the drawing says, and a top face at that height.
                var blocks = root.Find("Blocks").Cast<Transform>().ToList();
                var wrongSolids = new List<string>();
                for (int n = 0; n < map.solids.Length; n++)
                {
                    var b = map.solids[n]; float top = map.Top(b);
                    var t = blocks.FirstOrDefault(x => x.name == (b.full ? "Pillar " : "Block ") + n);
                    var box = t != null ? t.GetComponent<BoxCollider>().bounds : default;
                    bool fits = t != null && Mathf.Abs(box.max.y - top) < 0.01f && box.min.y < 0.01f && Mathf.Abs(box.min.x - b.r[0]) < 0.01f && Mathf.Abs(box.max.z - b.r[3]) < 0.01f;
                    var centre = new Vector3((b.r[0] + b.r[2]) / 2, top + 0.2f, (b.r[1] + b.r[3]) / 2);
                    bool lid = b.full || (Physics.Raycast(centre, Vector3.down, out var hit, 0.3f, mask) && Mathf.Abs(hit.point.y - top) < 0.01f);
                    if (!fits || !lid) wrongSolids.Add(string.Join(",", b.r) + " h " + top + (fits ? "" : " collider " + box.max.y.ToString("0.00")) + (lid ? "" : " no top"));
                }
                check(wrongSolids.Count == 0, "every object has its height from the drawing, with its top and its collider; not " + string.Join(" | ", wrongSolids.Take(4)));
                var mesh = blocks.Where(x => x.name.StartsWith("Mesh piece")).ToList();
                check(mesh.Count == map.mesh.Length && mesh.All(x => Mathf.Abs(x.GetComponent<BoxCollider>().bounds.max.y - map.Ceiling(FloorOneMap.CellAt(x.position))) < 0.01f &&
                    Mathf.Abs(x.GetComponentInChildren<Renderer>().bounds.max.y - map.Ceiling(FloorOneMap.CellAt(x.position))) < 0.01f), "the wire mesh reaches the local ceiling");

                // What hangs under a ceiling follows the local one.
                var marks = root.Find("Landmarks").Cast<Transform>().ToList();
                var hanging = new List<string>();
                foreach (var m in marks)
                {
                    float ceiling = map.Ceiling(FloorOneMap.CellAt(m.position));
                    var light = m.GetComponentInChildren<Light>();
                    if (light != null && Mathf.Abs(light.transform.position.y - (ceiling - 0.3f)) > 0.01f) hanging.Add(m.name + " light at " + light.transform.position.y);
                    foreach (string part in new[] { "Tube", "Lamp" })
                    {
                        var r = m.name == "warning lamp" ? null : m.Find(part)?.GetComponent<Renderer>();
                        if (r != null && (r.bounds.max.y > ceiling + 0.001f || r.bounds.max.y < ceiling - 0.1f)) hanging.Add(m.name + " " + part + " top " + r.bounds.max.y.ToString("0.00") + " under " + ceiling);
                    }
                    var drop = m.Find("Drop");
                    if (drop != null && Mathf.Abs(drop.position.y - (ceiling - 0.05f)) > 0.01f) hanging.Add("drop at " + drop.position.y.ToString("0.00") + " under " + ceiling);
                    foreach (Transform c in m)
                        if (c.name.StartsWith("Cable") && Mathf.Abs(c.GetComponent<Renderer>().bounds.max.y - map.Ceiling(FloorOneMap.CellAt(c.position))) > 0.01f)
                            hanging.Add(c.name + " top " + c.GetComponent<Renderer>().bounds.max.y.ToString("0.00"));
                }
                foreach (Transform door in root.Find("Card doors"))
                {
                    float ceiling = map.Ceiling(FloorOneMap.CellAt(door.position));
                    var panel = door.GetComponentInChildren<Renderer>().bounds; var shut = door.GetComponent<BoxCollider>().bounds;
                    if (Mathf.Abs(panel.max.y - ceiling) > 0.01f || Mathf.Abs(shut.max.y - ceiling) > 0.01f) hanging.Add(door.name + " up to " + panel.max.y.ToString("0.00") + " under " + ceiling);
                }
                check(hanging.Count == 0, "the lamps, the tube, the cables, the drop and the card doors follow the local ceiling; not " + string.Join(" | ", hanging.Take(4)));

                // Above every gate and open doorway the opening is closed from 2.4 m up to the ceiling, seen from both sides: rays toward
                // it from 0.75 m on each side, at three places across and every 0.25 m from 2.45 m up to that side's ceiling, meet a surface.
                var gateParts = new[] { "Gates", "Doorways" }.Where(part => root.Find(part) != null).SelectMany(part => root.Find(part).Cast<Transform>()).ToList();
                var gaps = new List<string>();
                foreach (var bar in map.bars.Select(b => (b.n, b.r)).Concat(map.doorways.Select(d => (d.n, d.r))))
                {
                    var t = gateParts.FirstOrDefault(g => g.name == bar.n);
                    if (t == null) { gaps.Add(bar.n + " missing"); continue; }
                    float width = FloorOneMap.AlongX(bar.r) ? bar.r[2] - bar.r[0] : bar.r[3] - bar.r[1];
                    foreach (float side in new[] { -1f, 1f })
                        foreach (float x in new[] { -width / 2 + 0.2f, 0, width / 2 - 0.2f })
                        {
                            var floor = t.TransformPoint(new Vector3(x, 0, side * 0.75f));
                            float ceiling = map.Ceiling(FloorOneMap.CellAt(floor));
                            for (float y = 2.45f; y < ceiling - 0.04f; y = Mathf.Min(y + 0.25f, Mathf.Max(y + 0.01f, ceiling - 0.05f)))
                                if (!Physics.Raycast(floor + Vector3.up * y, -side * t.forward, 1.0f, mask)) { gaps.Add(bar.n + " side " + side + " at " + y.ToString("0.00") + " m under " + ceiling); break; }
                        }
                }
                check(map.bars.Length > 0 && map.doorways.Length > 0 && gaps.Count == 0, "above every gate and open doorway the wall piece closes the opening up to the local ceiling from both sides; open: " + string.Join(" | ", gaps.Take(4)));
            }
            finally { foreach (var probe in probes) Object.DestroyImmediate(probe); Physics.SyncTransforms(); }
        }

        // Every gate of the drawing once, closed, with its bars (3 cm, 12 cm apart, 2.4 m), frame, wall piece and colliders; a ray
        // passes between two bars and stops at a bar, a body-sized capsule stops at the bars. Every ceiling stops a body.
        private static void CheckGates(Transform root, FloorOneMap map, Action<bool, string> check)
        {
            var built = root.Find("Gates") == null ? new List<Transform>() : root.Find("Gates").Cast<Transform>().ToList();
            var gates = FloorOneDraft.Gates(map, root);
            check(built.Count == map.bars.Length && gates.Length == map.bars.Length && map.bars.All(b => built.Count(t => t.name == b.n) == 1),
                "every gate of the drawing is built once: " + built.Count + " built, " + gates.Length + " known to the walker, " + map.bars.Length + " drawn");
            var wrong = new List<string>(); var see = new List<string>(); var pass = new List<string>(); var unflush = new List<string>();
            var faces = map.Faces();
            const int all = ~0;
            for (int i = 0; i < Mathf.Min(gates.Length, map.bars.Length); i++)
            {
                var bar = map.bars[i]; var g = gates[i];
                var t = built.FirstOrDefault(x => x.name == bar.n);
                var piece = t?.Find("Wall piece");
                var colliders = g.Bars != null ? g.Bars.GetComponents<BoxCollider>() : new BoxCollider[0];
                var upright = colliders.Where(c => c.size.y > 2).OrderBy(c => c.center.x).ToList();
                float top = FloorOneMap.Cells(bar.r).Max(c => map.Ceiling(c));
                var stop = piece != null ? piece.GetComponent<BoxCollider>() : null;
                float width = FloorOneMap.AlongX(bar.r) ? bar.r[2] - bar.r[0] : bar.r[3] - bar.r[1];
                var gaps = upright.Zip(upright.Skip(1), (a, b) => b.center.x - a.center.x).ToList();
                bool ok = t != null && g.Name == bar.n && g.Bars != null && g.Bars.GetComponent<MeshFilter>()?.sharedMesh != null && Mathf.Abs(g.Bars.localPosition.y) < 0.001f &&
                    !g.Open && !g.Broken && g.Locked == bar.locked && colliders.Length == upright.Count && colliders.All(c => c.enabled) &&
                    upright.Count >= 10 && upright.All(c => Mathf.Abs(c.size.x - 0.03f) < 0.001f && Mathf.Abs(c.size.y - FloorDraftWalker.GateHeight) < 0.001f) &&
                    gaps.All(d => Mathf.Abs(d - 0.12f) < 0.01f) && upright.First().center.x - upright.First().size.x / 2 < -width / 2 + 0.12f && upright.Last().center.x + upright.Last().size.x / 2 > width / 2 - 0.12f &&
                    g.Bent != null && !g.Bent.gameObject.activeSelf && g.Locks != null && g.Locks.gameObject.activeSelf == bar.locked && g.Locks.childCount == 2 &&
                    t.Find("Frame") != null && t.Find("Frame").GetComponentsInChildren<Renderer>().Length >= 2 &&
                    stop != null && piece.GetComponent<Renderer>() != null && Mathf.Abs(stop.bounds.min.y - FloorDraftWalker.GateHeight) < 0.01f && Mathf.Abs(stop.bounds.max.y - top) < 0.01f &&
                    Mathf.Abs(stop.bounds.size.x * stop.bounds.size.z - width * FloorOneMap.Cell) < 0.02f;
                if (!ok) { wrong.Add(bar.n); continue; }
                var uneven = PieceProblem(map, faces, bar.r, piece.GetComponent<Renderer>());
                if (uneven != null) unflush.Add(bar.n + ": " + uneven);
                float between = (upright[upright.Count / 2].center.x + upright[upright.Count / 2 - 1].center.x) / 2, onBar = upright[upright.Count / 2].center.x;
                bool Hits(float x) => Physics.RaycastAll(t.TransformPoint(new Vector3(x, 1.2f, -0.6f)), t.forward, 1.2f, all, QueryTriggerInteraction.Ignore).Any(h => h.collider.transform == g.Bars);
                if (Hits(between) || !Hits(onBar)) see.Add(bar.n);
                bool blocked = Physics.CapsuleCast(t.TransformPoint(new Vector3(0, 0.4f, -1.2f)), t.TransformPoint(new Vector3(0, 1.65f, -1.2f)), 0.35f, t.forward, out var hit, 2.4f, all, QueryTriggerInteraction.Ignore) &&
                    hit.collider.transform == g.Bars;
                bool back = Physics.CapsuleCast(t.TransformPoint(new Vector3(0, 0.4f, 1.2f)), t.TransformPoint(new Vector3(0, 1.65f, 1.2f)), 0.35f, -t.forward, out var hit2, 2.4f, all, QueryTriggerInteraction.Ignore) &&
                    hit2.collider.transform == g.Bars;
                if (!blocked || !back) pass.Add(bar.n + (blocked ? "" : " (front: " + (hit.collider != null ? hit.collider.name : "nothing") + ")") + (back ? "" : " (back: " + (hit2.collider != null ? hit2.collider.name : "nothing") + ")"));
            }
            check(gates.Length > 0 && wrong.Count == 0, "every gate is closed, with bars 3 cm thick and 12 cm apart, 2.4 m high, a frame, a wall piece from 2.4 m to the ceiling, colliders and a lock box on both sides when locked; not " + string.Join(", ", wrong.Take(4)));
            check(gates.Length > 0 && unflush.Count == 0, "every gate's wall piece lies flush (1 cm) with the walls beside it, in their material: " + string.Join(" | ", unflush.Take(3)));
            check(gates.Length > 0 && see.Count == 0, "a ray passes between two bars and stops at a bar; not at " + string.Join(", ", see.Take(4)));
            check(gates.Length > 0 && pass.Count == 0, "a body-sized capsule stops at the bars from both sides; not at " + string.Join(", ", pass.Take(4)));
            // The ceilings stop a body: straight up from every free cell, the first thing on the body-stop layer is the ceiling.
            var gateCells = new HashSet<Vector2Int>(map.bars.Select(b => b.r).Concat(map.doorways.Select(d => d.r)).SelectMany(FloorOneMap.Cells));
            var stops = map.CarvedCells.Where(c => map.IsFree(c) && !gateCells.Contains(c)).Where(c => !Physics.Raycast(FloorOneMap.Centre(c) + Vector3.up * 1f, Vector3.up, out var h, 10, 1 << 2, QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(h.point.y - map.Ceiling(c)) > 0.01f).Take(4).ToList();
            check(root.Find("Ceiling stops") != null && root.Find("Ceiling stops").childCount > 0 && stops.Count == 0, "every ceiling stops a jumping body; not over " + string.Join(" ", stops.Select(FloorOneMap.Centre)));
        }

        // Every open doorway of the drawing once (Bora 2026-12-19): only a wall piece from 2.4 m to the ceiling over it, flush with
        // the walls beside it and in their material (no frame, posts or corners of a gate), nothing a body meets in the opening,
        // and a body-sized capsule passes it from both sides.
        private static void CheckDoorways(Transform root, FloorOneMap map, Action<bool, string> check)
        {
            var built = root.Find("Doorways") == null ? new List<Transform>() : root.Find("Doorways").Cast<Transform>().ToList();
            check(map.doorways.Length > 0 && built.Count == map.doorways.Length && map.doorways.All(d => built.Count(t => t.name == d.n) == 1),
                "every open doorway of the drawing is built once: " + built.Count + " built, " + map.doorways.Length + " drawn");
            var wrong = new List<string>(); var filled = new List<string>(); var blocked = new List<string>(); var parts = new List<string>(); var unflush = new List<string>();
            var faces = map.Faces();
            foreach (var d in map.doorways)
            {
                var t = built.FirstOrDefault(x => x.name == d.n);
                if (t == null) continue;
                float width = FloorOneMap.AlongX(d.r) ? d.r[2] - d.r[0] : d.r[3] - d.r[1];
                float top = FloorOneMap.Cells(d.r).Max(c => map.Ceiling(c));
                var piece = t.Find("Wall piece"); var stop = piece != null ? piece.GetComponent<BoxCollider>() : null;
                bool ok = t.Find("Bars") == null && t.Find("Bent") == null && stop != null && piece.GetComponent<Renderer>() != null &&
                    Mathf.Abs(stop.bounds.min.y - FloorDraftWalker.GateHeight) < 0.01f && Mathf.Abs(stop.bounds.max.y - top) < 0.01f &&
                    Mathf.Abs(stop.bounds.size.x * stop.bounds.size.z - width * FloorOneMap.Cell) < 0.02f && piece.gameObject.layer == FloorOneDraft.BodyOnlyLayer;
                if (!ok) wrong.Add(d.n);
                // Nothing of a gate: the wall piece is the only thing drawn and its box the only collider, all above 2.4 m.
                var others = t.GetComponentsInChildren<Renderer>(true).Where(x => piece == null || x.transform != piece).Select(x => x.name)
                    .Concat(t.GetComponentsInChildren<Collider>(true).Where(c => c != stop || c.bounds.min.y < FloorDraftWalker.GateHeight - 0.01f).Select(c => c.name + " collider")).ToList();
                if (others.Count > 0) parts.Add(d.n + " (" + string.Join(", ", others.Distinct().Take(3)) + ")");
                if (piece != null && piece.GetComponent<Renderer>() != null) { var uneven = PieceProblem(map, faces, d.r, piece.GetComponent<Renderer>()); if (uneven != null) unflush.Add(d.n + ": " + uneven); }
                var centre = new Vector3((d.r[0] + d.r[2]) / 2, 0, (d.r[1] + d.r[3]) / 2);
                var inside = Physics.OverlapBox(centre + Vector3.up * 1.2f, new Vector3((d.r[2] - d.r[0]) / 2 - 0.02f, 1.15f, (d.r[3] - d.r[1]) / 2 - 0.02f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                if (inside.Length > 0) filled.Add(d.n + " (" + inside[0].name + ")");
                var normal = FloorOneMap.AlongX(d.r) ? Vector3.forward : Vector3.right;
                foreach (float side in new[] { -1f, 1f })
                {
                    // A body-sized capsule from 1 m before the doorway to 1 m past it meets nothing in the doorway's 0.5 m row (what
                    // stands beyond it, like a pillar of the ring, is not the doorway's).
                    var from = centre - normal * side * 1f;
                    var hits = Physics.CapsuleCastAll(from + Vector3.up * 0.4f, from + Vector3.up * 1.65f, Radius, normal * side, 2f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(h => h.distance > 0 && Mathf.Abs(Vector3.Dot(h.point - centre, normal)) < FloorOneMap.Cell / 2 + 0.05f).ToList();
                    if (hits.Count > 0) blocked.Add(d.n + " side " + side + " (" + hits[0].collider.name + ")");
                }
            }
            check(map.doorways.Length > 0 && wrong.Count == 0, "every open doorway has a wall piece from 2.4 m to the ceiling, as deep as the wall, and no bars; not " + string.Join(", ", wrong.Take(4)));
            check(map.doorways.Length > 0 && parts.Count == 0, "an open doorway shows nothing of a gate: no renderer but its wall piece and no collider in the opening; not " + string.Join(" | ", parts.Take(4)));
            check(map.doorways.Length > 0 && unflush.Count == 0, "every open doorway's wall piece lies flush (1 cm) with the walls beside it, in their material: " + string.Join(" | ", unflush.Take(3)));
            check(map.doorways.Length > 0 && filled.Count == 0, "nothing stands in an open doorway below 2.35 m; not " + string.Join(", ", filled.Take(4)));
            check(map.doorways.Length > 0 && blocked.Count == 0, "a body passes every open doorway from both sides; not " + string.Join(", ", blocked.Take(4)));
        }

        // The wall piece over an opening against the walls beside it. On each side and at each end of the opening, at 2.45 m:
        // either a wall of the drawing goes on in the plane of the piece's face (it must lie within 1 cm of it), or a wall meets
        // the piece's face square at that end (a road or niche as wide as the opening runs into it: an inside corner, no step);
        // anything else leaves an edge. The face wears the material of that wall; the piece spans the opening's width and no more.
        // Null when right.
        internal static string PieceProblem(FloorOneMap map, List<FloorOneMap.Face> faces, float[] r, Renderer piece)
        {
            bool alongX = FloorOneMap.AlongX(r);
            float a0 = alongX ? r[0] : r[1], a1 = alongX ? r[2] : r[3], lo = alongX ? r[1] : r[0], hi = alongX ? r[3] : r[2];
            var b = piece.bounds; var problems = new List<string>();
            float Across(Vector3 v) => alongX ? v.z : v.x; float Along(Vector3 v) => alongX ? v.x : v.z;
            Vector3 acrossDir = alongX ? Vector3.forward : Vector3.right, alongDir = alongX ? Vector3.right : Vector3.forward;
            const float y = 2.45f;
            bool Covers(FloorOneMap.Face f, float along, float across) =>
                f.From.y <= y && f.From.y + f.Height >= y &&
                Mathf.Min(Along(f.From), Along(f.To)) - 0.001f <= along && Mathf.Max(Along(f.From), Along(f.To)) + 0.001f >= along &&
                Mathf.Min(Across(f.From), Across(f.To)) - 0.001f <= across && Mathf.Max(Across(f.From), Across(f.To)) + 0.001f >= across;
            if (Mathf.Abs(Along(b.min) - a0) > 0.01f || Mathf.Abs(Along(b.max) - a1) > 0.01f) problems.Add("spans " + Along(b.min).ToString("0.00") + " to " + Along(b.max).ToString("0.00") + ", not the opening");
            var mesh = piece.GetComponent<MeshFilter>().sharedMesh; var normals = mesh.normals;
            foreach (int s in new[] { -1, 1 })
            {
                var normal = acrossDir * s;
                float plane = s > 0 ? hi : lo, face = s > 0 ? Across(b.max) : Across(b.min);
                int sub = Enumerable.Range(0, mesh.subMeshCount).FirstOrDefault(k => mesh.GetTriangles(k).Length > 0 && mesh.GetTriangles(k).All(i => Vector3.Dot(normals[i], normal) > 0.99f));
                bool own = mesh.GetTriangles(sub).Length > 0 && mesh.GetTriangles(sub).All(i => Vector3.Dot(normals[i], normal) > 0.99f);
                string got = own && sub < piece.sharedMaterials.Length && piece.sharedMaterials[sub] != null ? piece.sharedMaterials[sub].name : "(no face of its own)";
                foreach (var (end, dir) in new[] { (a0, -1f), (a1, 1f) })
                {
                    string at = "side " + s + (dir < 0 ? " start" : " end");
                    var inLine = faces.Where(f => Vector3.Dot(f.Normal, normal) > 0.99f && Mathf.Abs(Across(f.From) - plane) < 0.3f && Covers(f, end + dir * 0.1f, Across(f.From))).ToList();
                    var square = faces.Where(f => Vector3.Dot(f.Normal, -alongDir * dir) > 0.99f && Mathf.Abs(Along(f.From) - end) < 0.01f && Covers(f, end, plane + s * 0.1f)).ToList();
                    FloorOneMap.Face wall;
                    if (inLine.Count > 0)
                    {
                        wall = inLine[0];
                        if (Mathf.Abs(Across(wall.From) - face) > 0.01f) problems.Add(at + ": face at " + face.ToString("0.000") + ", the wall beside at " + Across(wall.From).ToString("0.000"));
                    }
                    else if (square.Count > 0)
                    {
                        wall = square[0];
                        if (Mathf.Abs(face - plane) > 0.01f) problems.Add(at + ": face at " + face.ToString("0.000") + ", the corner at " + plane.ToString("0.000"));
                    }
                    else { problems.Add(at + ": no wall beside"); continue; }
                    string want = (normal.z != 0 ? "Wall N-S " : "Wall E-W ") + FloorOneMap.LookOf(wall.Look);
                    if (got != want) problems.Add(at + " wears " + got + ", the wall beside " + want);
                }
            }
            return problems.Count == 0 ? null : string.Join("; ", problems.Distinct().Take(3));
        }

        internal static bool Fits(Vector2Int cell)
        {
            Vector3 c = FloorOneMap.Centre(cell);
            return !Physics.CheckCapsule(c + Vector3.up * 0.45f, c + Vector3.up * 1.65f, Radius);
        }

        private static float Distance(Rect r, Vector3 p) =>
            new Vector2(Mathf.Max(r.xMin - p.x, 0, p.x - r.xMax), Mathf.Max(r.yMin - p.z, 0, p.z - r.yMax)).magnitude;

        // Cells that are not drawn floor but touch it, also only at a corner.
        internal static List<Vector2Int> Beside(FloorOneMap map)
        {
            var ring = new HashSet<Vector2Int>();
            foreach (var c in map.CarvedCells)
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                        if (!map.IsCarved(c + new Vector2Int(a, b))) ring.Add(c + new Vector2Int(a, b));
            return ring.ToList();
        }

        // The mean emission strength of the surfaces and ceiling that carry this room's look; 0 when they do not glow.
        internal static float AverageEmission(Transform root, FloorOneMap map, string room)
        {
            string look = FloorOneMap.LookOf(map.rooms.First(r => r.n == room));
            var materials = root.Find("Surfaces").Cast<Transform>().Concat(root.Find("Ceilings").Cast<Transform>())
                .Where(t => t.name.EndsWith(look)).SelectMany(t => t.GetComponent<Renderer>().sharedMaterials).ToList();
            if (materials.Count == 0) throw new InvalidOperationException("New Floor 1 scene: no surface carries the look of " + room);
            return materials.Average(m => m.IsKeywordEnabled("_EMISSION") ? m.GetColor("_EmissionColor").maxColorComponent : 0);
        }
    }
}
