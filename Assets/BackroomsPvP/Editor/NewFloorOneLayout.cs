using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The new Floor 1 in the game scene (Docs/NewFloorPlan.md, steps 1b to 1d): a layout beside Floor 2 with the saved
    // floor, its content, entries, light and voice areas. What a round needs is fitted to the walls (NewFloorOneFit.cs):
    // the round's things, the ten cameras, the Security seat, the slow zone with its switch and fuse.
    public static partial class NewFloorOneAssets
    {
        internal const string LayoutName = "New Floor 1 - layout", FloorId = "new-floor-one";
        private const string ContentPath = "Assets/BackroomsPvP/Settings/NewFloorOneContent.asset";
        // What the new floor does not have lies this far below its place, out of reach: the test panel (decision 129), the
        // security card, the card doors, the code terminal and the clues (decision 130). They stay spawned for the other floors.
        private const float PanelDepth = 50, MapShelfHeight = 1.1f, MapShelfDepth = 0.20f;
        // Holding's first spot (Docs/NewFloorBuildPlan.md, step 1c); the others follow 3 m apart to the north.
        private static readonly Vector3 HoldingFirst = new Vector3(-45.5f, 0, 63f);
        // Step 1d: the Security seat's screen hangs on Security's east wall and its user stands here; the slow zone's switch
        // hangs on Power's east wall beside this place. The fuse hangs on the wall nearest to its drawn spot.
        private static readonly Vector3 SeatAt = new Vector3(45.6f, 0, 22.5f), SwitchAt = new Vector3(24.35f, 0, 100.5f);
        // The seat's stand is 0.4 m deep, the switch and the fuse 0.2 m: each back lies 1 cm in front of its wall.
        internal const float StationDepth = 0.21f;

        [MenuItem("BackroomsPvP/Level/Put New Floor 1 Into The Scene")]
        public static void Author()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            var map = GameMap();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException(PrefabPath + " is missing. Run BackroomsPvP > Level > Save New Floor 1.");
            var regions = VoiceRegions(map);
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            // Again from the start: an older new floor and its voice areas go first.
            if (rooms.NewFloorLayout != null) Object.DestroyImmediate(rooms.NewFloorLayout.gameObject);
            if (rooms.NewFloorVoiceBounds != null) Object.DestroyImmediate(rooms.NewFloorVoiceBounds.gameObject);

            var root = new GameObject(LayoutName);
            var floor = root.AddComponent<JourneyFloorLayout>();
            floor.BaseGeometry = rooms.Level.gameObject;
            floor.FloorId = FloorId;
            floor.Content = AssetDatabase.LoadAssetAtPath<FloorContentAsset>(ContentPath);
            if (floor.Content == null)
            {
                floor.Content = ScriptableObject.CreateInstance<FloorContentAsset>();
                JsonUtility.FromJsonOverwrite("{\"floorId\":\"" + FloorId + "\",\"layoutId\":\"base\"}", floor.Content);
                floor.Content.OnAfterDeserialize();
                AssetDatabase.CreateAsset(floor.Content, ContentPath);
            }
            floor.OwnLight = true; floor.Ambient = FloorOneDraft.Ambient; floor.MonsterAmbient = FloorDraftWalker.DarkSightAmbient;
            floor.Reflections = 0; floor.HidesCameras = false; floor.HidesShiftingWall = true;
            floor.SceneLights = SunsOutside(floor);
            PrefabUtility.InstantiatePrefab(prefab, root.transform);
            floor.Gates = root.GetComponentInChildren<FloorGateSet>(true);
            floor.Stones = root.GetComponentInChildren<StoneSet>(true);
            floor.Finds = root.GetComponentInChildren<FindSet>(true);

            var assignments = new List<JourneyFloorLayout.Placement>();
            var poses = new GameObject("Floor placements").transform;
            poses.SetParent(root.transform, false);
            Transform Anchor(string name, Vector3 position, Quaternion rotation)
            {
                var anchor = new GameObject(name).transform;
                anchor.SetParent(poses, false);
                anchor.SetPositionAndRotation(position, rotation);
                return anchor;
            }
            void Place(Transform target, Vector3 point, Quaternion? rotation = null) =>
                assignments.Add(new JourneyFloorLayout.Placement { Target = target, Pose = Anchor(target.name, point, rotation ?? target.rotation) });
            Vector3 At(Vector3 p, float y) => new Vector3(p.x, y, p.z);
            Vector3 Spot(string name, float y) { var s = map.items.First(i => i.n == name); return new Vector3(s.at[0], y, s.at[1]); }
            Vector3 Mid(float[] r, float y) => new Vector3((r[0] + r[2]) / 2, y, (r[1] + r[3]) / 2);
            // A thing's middle on the wall that lies to this side of a point on free floor, this far in front of the wall's face.
            Vector3 OnWall(Vector3 from, Vector2Int side, float depth, float y)
            {
                float reach = map.FreeRun(from, side) - depth;
                return new Vector3(from.x + side.x * reach, y, from.z + side.y * reach);
            }
            // Doors and walls across an opening: turned like Floor 2's, by the opening's direction.
            Quaternion Across(float[] r) => FloorOneMap.AlongX(r) ? Quaternion.identity : Quaternion.Euler(0, 90, 0);

            // Three survivors 2 m apart in the Start room, the monster in its own start room.
            var start = map.Middle("Start");
            floor.Entries = new[]
            {
                Anchor("Survivor entry 1", At(map.Near("Start", start + Vector3.left * 2), 0.1f), Quaternion.identity),
                Anchor("Survivor entry 2", At(start, 0.1f), Quaternion.identity),
                Anchor("Survivor entry 3", At(map.Near("Start", start + Vector3.right * 2), 0.1f), Quaternion.identity),
                Anchor("Monster entry", At(map.Middle("Monster start"), 0.1f), Quaternion.identity)
            };

            // What a round needs, fitted to the walls (step 1c; CheckFit looks at each).
            // Decision 130: no code terminal and no codes. The terminal and the two clues lie out of reach under the floor.
            var below = Vector3.down * PanelDepth;
            Place(run.Terminal.transform, run.Terminal.transform.position + below);
            foreach (string clue in new[] { "Room 1 symbol clue", "Room 1 symbol clue text", "Room 2 translation key", "Room 2 translation key text" })
                Place(run.PrivateClues.Find(clue), run.PrivateClues.Find(clue).position + below);
            // Decision 129: no test panel. It stays spawned (the round start and other labels need it), 50 m below its place.
            Place(run.Panel.transform, run.Panel.transform.position + Vector3.down * PanelDepth);
            var (exitFoot, exitInto) = map.Wall(map.exitdoor[0]);
            // The exit faces its landing with its right side. Its door closes the drawn opening from behind the wall's line, and
            // its landing is the room GameMap adds beyond the door.
            var leaf = run.Exit.DoorLeaf.transform;
            float leafFace = run.Exit.transform.InverseTransformPoint(leaf.position).x - leaf.lossyScale.x / 2;
            Place(run.Exit.transform, exitFoot + exitInto * (leafFace - ExitInset), Quaternion.FromToRotation(Vector3.right, -exitInto));
            // Holding: the three spots in a column along the Holding room's west side, 3 m apart to the north.
            var captures = rooms.Captures.transform;
            var column = Quaternion.Euler(0, -90, 0);
            var firstSpot = captures.InverseTransformPoint(captures.GetChild(0).position);
            var holding = HoldingFirst - column * new Vector3(firstSpot.x, 0, firstSpot.z);
            Place(captures, new Vector3(holding.x, captures.position.y, holding.z), column);
            // Step 1d. The Security seat: the screen on the wall, its front to the user's place.
            Place(run.Devices.CctvUse, At(SeatAt, run.Devices.CctvUse.position.y));
            Place(run.Devices.CctvPose, OnWall(SeatAt, Vector2Int.right, StationDepth, run.Devices.CctvPose.position.y), Quaternion.LookRotation(Vector3.left));
            // The switch and the fuse hang on walls, their fronts to the room.
            void HangDevice(Transform anchor, DefenseTarget body, Vector3 from, Vector2Int side)
            {
                var front = Quaternion.LookRotation(new Vector3(-side.x, 0, -side.y));
                Place(anchor, OnWall(from, side, DeviceBox(run, front, body).size.z / 2 + 0.01f, anchor.position.y), front);
            }
            HangDevice(run.Devices.DefenseSwitch, run.DefensePrefab.SwitchTarget, SwitchAt, Vector2Int.right);
            var fuse = Spot("Fuse", 0);
            HangDevice(run.Devices.DefenseFuse, run.DefensePrefab.FuseTarget, fuse, map.NearestWall(fuse).side);
            if (map.zone.Length != 1) throw new InvalidOperationException("The drawing has " + map.zone.Length + " slow zones; the game has one.");
            floor.DefenseZone = Anchor("Electrical slow zone", new Vector3(map.zone[0].at[0], run.DefensePrefab.Zone.transform.position.y, map.zone[0].at[1]), Quaternion.identity);
            // The ten cameras: each eye on its wall bracket, its warning lamp ahead of it. Their names follow the drawing.
            var feeds = rooms.CctvCameras.Feeds;
            if (map.cameras.Length != feeds.Length) throw new InvalidOperationException("The drawing has " + map.cameras.Length + " cameras; the game has " + feeds.Length + ".");
            for (int i = 0; i < feeds.Length; i++)
            {
                var mount = map.Mount(map.cameras[i]);
                Place(feeds[i].Pose, mount.eye, mount.aim);
                Place(feeds[i].Signal, mount.lamp);
            }
            floor.CameraNames = map.cameras.Select(c => c.n).ToArray();

            // Decision 130: no security card and no card doors. The card's place, its stand and the labels lie out of reach
            // under the floor. Each door lies under its drawn opening, turned across it; the opening is a plain doorway.
            var security = run.Security.transform;
            var card = run.Security.Card.transform;
            floor.CardStand = Anchor("Security card", card.position + below, Quaternion.identity);
            var cardDoors = map.doors.Where(d => d.k == "card").ToArray();
            if (cardDoors.Length != run.Security.Doors.Length) throw new InvalidOperationException("The drawing has " + cardDoors.Length + " card doors.");
            var away = new HashSet<Transform> { card };
            for (int i = 0; i < cardDoors.Length; i++)
            {
                var door = run.Security.Doors[i].transform;
                var target = Mid(cardDoors[i].r, 1.2f) + below;
                var rotation = Across(cardDoors[i].r);
                var turn = rotation * Quaternion.Inverse(door.rotation);
                foreach (Transform item in security)
                    if (item.name.StartsWith("SECURITY DOOR " + (i + 1) + " label", StringComparison.Ordinal) && away.Add(item))
                        Place(item, target + turn * (item.position - door.position), turn * item.rotation);
                if (away.Add(door)) Place(door, target, rotation);
            }
            foreach (Transform item in security)
                if (away.Add(item)) Place(item, item.position + below);
            // The paper map lies on a shelf at the wall nearest to its drawn spot, turned into the room.
            var paper = Spot("Paper map", 0);
            var paperWall = map.NearestWall(paper);
            var paperInto = new Vector3(-paperWall.side.x, 0, -paperWall.side.y);
            floor.MapHome = Anchor("Paper map shelf", paper - paperInto * (paperWall.distance - MapShelfDepth) + Vector3.up * MapShelfHeight, Quaternion.LookRotation(paperInto));
            floor.Placements = assignments.ToArray();

            rooms.NewFloorLayout = floor;
            rooms.NewFloorCommunication = Communication();
            var bounds = Object.Instantiate(rooms.VoiceBounds, rooms.transform);
            bounds.name = "New Floor 1 voice bounds";
            bounds.ConfigureRegions(regions);
            rooms.NewFloorVoiceBounds = bounds;
            root.SetActive(false);
            EditorUtility.SetDirty(rooms);
            // The paper map of this floor is drawn from the walls as they stand now.
            HandheldMapAssets.RegenerateNewFloor(run);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the scene.");
            AssetDatabase.SaveAssets();
            CheckLayout();
            HandheldMapAssets.CheckWiring();
        }

        // Three sectors with an area each and no radio: friends talk nearby and through the pipes (decision 135).
        private static FloorCommunicationAsset Communication()
        {
            const string path = "Assets/BackroomsPvP/Settings/NewFloorCommunication.asset";
            var asset = AssetDatabase.LoadAssetAtPath<FloorCommunicationAsset>(path);
            if (asset == null)
            {
                if (!FloorCommunicationAssets.CanCreateAtPath(path)) throw new InvalidOperationException("Something else lies at " + path + ".");
                asset = ScriptableObject.CreateInstance<FloorCommunicationAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            JsonUtility.FromJsonOverwrite("{\"roomIds\":[1,2,3],\"acousticRegions\":[{\"room\":1,\"area\":1},{\"room\":2,\"area\":2},{\"room\":3,\"area\":3}],\"radioLinks\":[]}", asset);
            asset.OnAfterDeserialize();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // With graphics: the new floor in the game scene is as dark as the test floor. The same plain camera looks from the
        // Walk's picture places, as a survivor and with the monster's dark sight, at the game and at the test floor's game
        // shell under the test light: the same parts, so only the light can differ. The full test floor, with its glowing
        // test things, is logged beside them. Batch only: it opens scenes.
        public static void CheckDarkness()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-DARKNESS] FAIL: needs graphics (run without -nographics).");
            var map = FloorOneMap.Load();
            var spots = new[] { ("survivor-lit", "Cell Row", false), ("survivor-dark", "Dark Ward", false), ("monster-dark-sight", "Pillar Ring", true) };
            var test = new float[spots.Length]; var shell = new float[spots.Length]; var saved = new float[spots.Length]; var game = new float[spots.Length];
            void TestFloor(string kind, float[] into)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (kind == "test") FloorOneDraft.Build(map);
                else if (kind == "shell") { FloorOneDraft.ApplyTestLight(); FloorOneDraft.BuildShell(GameMap(), FloorOneDraft.Shell.Game); }
                else { FloorOneDraft.ApplyTestLight(); PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)); }
                var normal = RenderSettings.ambientLight;
                for (int i = 0; i < spots.Length; i++)
                {
                    RenderSettings.ambientLight = spots[i].Item3 ? FloorDraftWalker.DarkSightAmbient : normal;
                    into[i] = Brightness(map, spots[i].Item2, kind + "-" + spots[i].Item1);
                }
            }
            TestFloor("test", test);
            TestFloor("shell", shell);
            TestFloor("saved", saved);
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            floor.Preview(true);
            try
            {
                for (int i = 0; i < spots.Length; i++) { floor.PreviewLight(spots[i].Item3); game[i] = Brightness(map, spots[i].Item2, "game-" + spots[i].Item1); }
            }
            finally { floor.Preview(false); }
            var lines = new List<string>(); bool same = true;
            for (int i = 0; i < spots.Length; i++)
            {
                bool near = Mathf.Abs(game[i] - shell[i]) <= Mathf.Max(0.01f, 0.2f * shell[i]);
                same &= near;
                lines.Add(spots[i].Item1 + " in " + spots[i].Item2 + " game=" + game[i].ToString("0.000") + " shell=" + shell[i].ToString("0.000") + " saved=" + saved[i].ToString("0.000") +
                    " (test floor with its things " + test[i].ToString("0.000") + ")" + (near ? "" : " (too far)"));
            }
            if (!same) throw new InvalidOperationException("[BPVP-NEW-FLOOR-DARKNESS] FAIL: " + string.Join("; ", lines));
            Debug.Log("[BPVP-NEW-FLOOR-DARKNESS] PASS " + string.Join("; ", lines));
        }

        // With graphics: what each of the ten cameras shows on the new floor in the game scene, under the floor's own light as
        // a survivor at the Security seat has it. The pictures go to TestResults/NewFloorCameras; the seat, the switch and
        // the fuse are missing in them, because the game builds those when it runs. Batch only: it opens the scene and saves
        // nothing.
        // With graphics: the three doorways where card doors stood (decision 130), each from both sides with a lamp at the
        // eye, to TestResults/NewFloorDoorways. A person looks at them: nothing of a door or its frame shows.
        public static void DoorwayViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-DOORWAYS] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorDoorways");
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            int pictures = 0;
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                foreach (var door in GameMap().doors.Where(d => d.k == "card"))
                {
                    var mid = new Vector3((door.r[0] + door.r[2]) / 2, 0, (door.r[1] + door.r[3]) / 2);
                    var through = FloorOneMap.AlongX(door.r) ? Vector3.forward : Vector3.right;
                    foreach (float side in new[] { 1f, -1f })
                    {
                        var eye = new GameObject("Doorway view").AddComponent<Camera>();
                        eye.fieldOfView = 70; eye.nearClipPlane = 0.05f; eye.farClipPlane = 60;
                        eye.transform.position = mid + through * side * 3.2f + Vector3.up * 1.6f;
                        eye.transform.rotation = Quaternion.LookRotation(mid + Vector3.up * 1.3f - eye.transform.position);
                        var lamp = eye.gameObject.AddComponent<Light>();
                        lamp.type = LightType.Point; lamp.range = 14; lamp.intensity = 3;
                        try
                        {
                            string name = door.n.Replace(":", "") + (side > 0 ? " from one side" : " from the other side");
                            FloorOneDraftViews.Save(FloorOneDraftViews.Render(eye, 960, 540), System.IO.Path.Combine(folder, name + ".jpg"));
                            pictures++;
                        }
                        finally { Object.DestroyImmediate(eye.gameObject); }
                    }
                }
            }
            finally { floor.Preview(false); }
            Debug.Log("[BPVP-NEW-FLOOR-DOORWAYS] " + pictures + " pictures in TestResults/NewFloorDoorways");
        }

        public static void CameraViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-CAMERAS] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var rooms = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms;
            var floor = rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorCameras");
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            var lines = new List<string>();
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                for (int i = 0; i < CctvRules.CameraCount; i++)
                {
                    if (!rooms.TryGetCctvPose(i, out var position, out var rotation))
                        throw new InvalidOperationException("[BPVP-NEW-FLOOR-CAMERAS] FAIL: camera " + (i + 1) + " has no pose on the new floor.");
                    var eye = new GameObject("Camera view").AddComponent<Camera>();
                    eye.fieldOfView = CctvRules.FieldOfView; eye.nearClipPlane = CctvRules.NearClip; eye.farClipPlane = CctvRules.FarClip;
                    eye.transform.SetPositionAndRotation(position, rotation);
                    try
                    {
                        var image = FloorOneDraftViews.Render(eye, 960, 540);
                        string name = (i + 1).ToString("00") + " " + floor.CameraNames[i];
                        lines.Add(name + " " + FloorOneDraftViews.Brightness(image).ToString("0.000"));
                        FloorOneDraftViews.Save(image, System.IO.Path.Combine(folder, name + ".jpg"));   // Save destroys the picture.
                    }
                    finally { Object.DestroyImmediate(eye.gameObject); }
                }
            }
            finally { floor.Preview(false); }
            Debug.Log("[BPVP-NEW-FLOOR-CAMERAS] " + lines.Count + " pictures in TestResults/NewFloorCameras; brightness: " + string.Join("; ", lines));
        }

        // Mean brightness of a 960 x 540 view from the room's longest view at eye height; the picture goes to
        // TestResults/NewFloorDarkness.
        private static float Brightness(FloorOneMap map, string room, string picture)
        {
            var (at, look) = FloorOneDraftViews.LongestView(map, room);
            var eye = new GameObject("Darkness eye").AddComponent<Camera>();
            eye.transform.SetPositionAndRotation(new Vector3(at.x, FloorDraftWalker.StandEye, at.z),
                Quaternion.Euler(0, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0));
            try
            {
                var image = FloorOneDraftViews.Render(eye, 960, 540);
                float brightness = FloorOneDraftViews.Brightness(image);
                string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorDarkness");
                System.IO.Directory.CreateDirectory(folder);
                FloorOneDraftViews.Save(image, System.IO.Path.Combine(folder, picture + ".jpg"));
                return brightness;
            }
            finally { Object.DestroyImmediate(eye.gameObject); }
        }

        // Every directional light in the scene outside the layout, shown or hidden.
        private static Light[] SunsOutside(JourneyFloorLayout floor) =>
            Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Directional && !l.transform.IsChildOf(floor.transform)).OrderBy(l => l.name).ToArray();

        // The voice areas follow the rooms: each room belongs to the drawn sector that holds most of its floor, and the whole
        // Pillar Ring belongs to A. Boxes grow over solid cells, never over a cell of another sector, so 64 boxes suffice.
        internal static RoomVoiceBounds.Region[] VoiceRegions(FloorOneMap map)
        {
            var owner = SectorOwners(map);
            var own = new Dictionary<Vector2Int, int>();
            foreach (var cell in map.CarvedCells) own[cell] = owner[map.RoomAt(cell).n];
            float x0 = map.sectors.Min(s => s.r[0]), z0 = map.sectors.Min(s => s.r[1]), x1 = map.sectors.Max(s => s.r[2]), z1 = map.sectors.Max(s => s.r[3]);
            var low = FloorOneMap.CellAt(new Vector3(x0, 0, z0) + Vector3.one * 0.01f);
            var high = FloorOneMap.CellAt(new Vector3(x1, 0, z1) - Vector3.one * 0.01f);
            var used = new HashSet<Vector2Int>();
            var regions = new List<RoomVoiceBounds.Region>();
            foreach (var cell in own.Keys.OrderBy(c => c.y).ThenBy(c => c.x))
            {
                if (used.Contains(cell)) continue;
                int sector = own[cell];
                bool Free(int x, int y) => x >= low.x && x <= high.x && y >= low.y && y <= high.y && !used.Contains(new Vector2Int(x, y)) &&
                    (!own.TryGetValue(new Vector2Int(x, y), out int other) || other == sector);
                int right = cell.x, top = cell.y;
                while (Free(right + 1, cell.y)) right++;
                while (Enumerable.Range(cell.x, right - cell.x + 1).All(x => Free(x, top + 1))) top++;
                var inside = new List<Vector2Int>();
                for (int x = cell.x; x <= right; x++)
                    for (int y = cell.y; y <= top; y++)
                        if (own.TryGetValue(new Vector2Int(x, y), out int s) && s == sector) inside.Add(new Vector2Int(x, y));
                int ax = inside.Min(c => c.x), bx = inside.Max(c => c.x), ay = inside.Min(c => c.y), by = inside.Max(c => c.y);
                for (int x = ax; x <= bx; x++) for (int y = ay; y <= by; y++) used.Add(new Vector2Int(x, y));
                regions.Add(new RoomVoiceBounds.Region(sector, sector, new Vector3(ax * FloorOneMap.Cell, -1, ay * FloorOneMap.Cell),
                    new Vector3((bx + 1) * FloorOneMap.Cell, 4, (by + 1) * FloorOneMap.Cell)));
            }
            if (regions.Count > 64) throw new InvalidOperationException("The new Floor 1 needs " + regions.Count + " voice boxes; at most 64 fit.");
            return regions.ToArray();
        }

        // Sector 1, 2 or 3 (A, B, C) of each room.
        internal static Dictionary<string, int> SectorOwners(FloorOneMap map)
        {
            int SectorAt(Vector3 p)
            {
                for (int i = 0; i < map.sectors.Length; i++)
                {
                    var r = map.sectors[i].r;
                    if (p.x >= r[0] && p.x < r[2] && p.z >= r[1] && p.z < r[3]) return i + 1;
                }
                return 0;
            }
            var count = new Dictionary<string, int[]>();
            foreach (var cell in map.CarvedCells)
            {
                string room = map.RoomAt(cell).n;
                if (!count.TryGetValue(room, out var n)) count[room] = n = new int[map.sectors.Length + 1];
                n[SectorAt(FloorOneMap.Centre(cell))]++;
            }
            return count.ToDictionary(p => p.Key, p => p.Key == "Pillar Ring" ? 1 : Array.IndexOf(p.Value, p.Value.Skip(1).Max(), 1));
        }

        // The switch or the fuse as the game hangs it on an anchor turned like this (RoomTestRun.PlaceDefense): its size along
        // the anchor's right, up and front, and its turn.
        internal static (Vector3 size, Quaternion turn) DeviceBox(RoomTestRun run, Quaternion anchor, DefenseTarget body)
        {
            var box = body.GetComponent<BoxCollider>();
            var turn = anchor * Quaternion.Inverse(run.DefensePrefab.transform.rotation) * body.transform.rotation;
            var own = Vector3.Scale(box.size, body.transform.lossyScale);
            var size = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
            {
                var along = Quaternion.Inverse(anchor) * (turn * (Vector3.right * own.x * (axis == 0 ? 1 : 0) + Vector3.up * own.y * (axis == 1 ? 1 : 0) + Vector3.forward * own.z * (axis == 2 ? 1 : 0)));
                size += new Vector3(Mathf.Abs(along.x), Mathf.Abs(along.y), Mathf.Abs(along.z));
            }
            return (size, turn);
        }

        // Both checks of the new floor without a room build, on the saved scene. Writes nothing.
        [MenuItem("BackroomsPvP/Level/Check New Floor 1")]
        public static void Check()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            CheckSaved(); CheckLayout();
        }

        // The room build's check of the new floor in the scene. Writes nothing.
        public static void CheckLayout()
        {
            void Require(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException("[BPVP-NEW-FLOOR-LAYOUT] FAIL: " + message);
            }
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            Require(run != null && run.Session != null && run.Session.Rooms != null, "the room scene is open");
            var rooms = run.Session.Rooms;
            var floor = rooms.NewFloorLayout;
            Require(floor != null && floor.name == LayoutName && !floor.gameObject.activeSelf, "the hidden new Floor 1 layout is in the scene");
            Require(floor.HasBindings(rooms) && floor.FloorId == FloorId && rooms.LayoutFor(FloorLayouts.NewFloorOne) == floor &&
                rooms.IdOf(floor) == FloorLayouts.NewFloorOne, "its content, entries, card stand, slow zone and placements are valid");
            Require(floor.OwnLight && floor.Ambient == FloorOneDraft.Ambient && floor.MonsterAmbient == FloorDraftWalker.DarkSightAmbient &&
                floor.Reflections == 0, "it carries the test floor's light and dark sight");
            Require(floor.SceneLights != null && floor.SceneLights.All(l => l != null && l.type == LightType.Directional) &&
                new HashSet<Light>(floor.SceneLights).SetEquals(SunsOutside(floor)), "it switches off every directional light outside it (the sun)");
            var instances = floor.transform.Cast<Transform>().Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToList();
            Require(instances.Count == 1 && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(instances[0].gameObject)) == PrefabPath &&
                !PrefabUtility.HasPrefabInstanceAnyOverrides(instances[0].gameObject, false), "it holds the saved floor, unchanged");
            Require(EditorUtility.IsPersistent(rooms.NewFloorCommunication) && rooms.NewFloorCommunication != rooms.Communication &&
                rooms.TryGetCommunication(FloorLayouts.NewFloorOne, out var sectors) && sectors.RoomCount == 3 && sectors.RadioLinkCount == 0,
                "its voice has three sectors with their own areas and no radio (decision 135)");
            var map = GameMap();
            var owner = SectorOwners(map);
            int cells = 0;
            foreach (var cell in map.CarvedCells)
            {
                var room = map.RoomAt(cell).n;
                Require(rooms.TryGetVoiceProfile(FloorOneMap.Centre(cell) + Vector3.up * 0.1f, FloorLayouts.NewFloorOne, out int sector, out _) &&
                    sector == owner[room] && (room != "Pillar Ring" || sector == 1), "the floor at " + FloorOneMap.Centre(cell) + " in " + room + " has its sector");
                cells++;
            }
            // Every shared object Floor 2 moves moves here too, the cameras with their lamps among them.
            var placed = new HashSet<Transform>(floor.Placements.Select(p => p.Target));
            foreach (var p in rooms.FloorTwoLayout.Placements)
                Require(placed.Contains(p.Target) || p.Target == run.WallFrame, p.Target.name + " would stay at its place on today's floor");
            // Decision 129: no shifting wall and no test panel on the new floor.
            Require(floor.HidesShiftingWall && !placed.Contains(run.WallFrame), "it hides the shifting wall and leaves its doorway anchor alone");
            // The paper map: its own sheet (HandheldMapAssets.CheckWiring looks at the picture) and a shelf at the drawn spot.
            var spot = map.items.First(i => i.n == "Paper map");
            Require(run.NewFloorMap != null && run.NewFloorMap.IsFor(HandheldMapAssets.NewFloor), "it has its own paper map sheet");
            Require(floor.MapHome != null && floor.MapHome.IsChildOf(floor.transform) &&
                Vector2.Distance(new Vector2(floor.MapHome.position.x, floor.MapHome.position.z), new Vector2(spot.at[0], spot.at[1])) <
                    map.NearestWall(new Vector3(spot.at[0], 0, spot.at[1])).distance + 0.01f &&
                Mathf.Abs(floor.MapHome.position.y - MapShelfHeight) < 0.01f, "the paper map lies on a shelf at the wall beside its drawn spot");
            // Every gate of the drawing, first the ones that players lift, then the locked ones, each closed and at its drawn place.
            var drawn = map.bars.OrderBy(b => b.locked).ToArray();
            var gates = floor.Gates;
            Require(gates != null && gates.transform.IsChildOf(instances[0]) && gates.IsValid && gates.Count == drawn.Length && gates.Count <= GateRules.MaxGates,
                "it has the drawing's " + drawn.Length + " gates as its gate set, not " + (gates != null ? gates.Count : 0));
            for (int i = 0; i < drawn.Length; i++)
            {
                var gate = gates.Gates[i]; var r = drawn[i].r; var opening = gates.Opening(i);
                Require(gate.Name == drawn[i].n && Vector3.Distance(opening.center, new Vector3((r[0] + r[2]) / 2, GateRules.Height / 2, (r[1] + r[3]) / 2)) < 0.001f &&
                    Vector3.Distance(opening.size, new Vector3(r[2] - r[0], GateRules.Height, r[3] - r[1])) < 0.001f, "gate " + i + " is " + drawn[i].n + " at its drawn opening");
                Require(gates.BarsLift(i) == 0 && gates.StopsLift(i) == 0 && gate.Bars.GetComponent<Collider>() == null &&
                    gate.Stops.GetComponentsInChildren<Collider>(true).All(c => c.enabled && !c.isTrigger), gate.Name + " stands closed");
                Require(gate.Locked == drawn[i].locked && (gate.Locked ? i >= drawn.Length - 6 : gate.Locks == null && gate.Bent == null), gate.Name + " is locked as it is drawn");
            }
            Require(gates.KeySectors.Length == floor.Stones.Spots.Length, "each of the stone puzzle's item places says whether a gate key may lie there");
            Require(floor.Stones != null && floor.Stones.transform.IsChildOf(instances[0]) && floor.Stones.IsValid &&
                floor.Stones.Places.Length == map.stones.Length, "it has the stone puzzle's pieces at the drawing's " + map.stones.Length + " stone walls as its stone set");
            Require(floor.Finds != null && floor.Finds.transform.IsChildOf(instances[0]) && floor.Finds.IsValid && floor.Finds.Continues(floor.Stones),
                "it has the things to find, with the stone puzzle's item places first, as its find set");
            var panel = floor.Placements.First(p => p.Target == run.Panel.transform);
            Require(Mathf.Abs(panel.Pose.position.y - (run.Panel.transform.position.y - PanelDepth)) < 0.01f, "the test panel lies " + PanelDepth + " m below its place, out of reach");
            CheckFit(run, map);
            Debug.Log("[BPVP-NEW-FLOOR-LAYOUT] PASS placements=" + floor.Placements.Length + " floor cells=" + cells + " in " +
                VoiceRegions(map).Length + " voice boxes; light, dark sight and entries set; the round's things, the cameras and the slow zone fit the walls.");
        }
    }
}
