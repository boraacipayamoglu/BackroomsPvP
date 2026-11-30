using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP.Editor
{
    public static class VentilationFloorAssets
    {
        private const float Cell = 6;
        private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // The twin intakes face south. The single intake faces east around the concrete return.
        private static readonly Vector3[] FanCenters = {
            new Vector3(-7.27f, 1.45f, 50.81f), new Vector3(-4.31f, 1.45f, 50.81f),
            new Vector3(-2.81f, 1.45f, 52.31f)
        };
        private const string FanHousingPath = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth/Recessed Fan Housing.asset";

        public static void Author()
        {
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            if (rooms.FloorTwoLayout != null) { CheckWiring(); return; }

            var root = new GameObject("Floor 2 - Ventilation maze");
            var floor = root.AddComponent<JourneyFloorLayout>();
            floor.BaseGeometry = rooms.Level.gameObject;
            const string contentPath = "Assets/BackroomsPvP/Settings/VentilationMazeContent.asset";
            floor.Content = AssetDatabase.LoadAssetAtPath<FloorContentAsset>(contentPath);
            if (floor.Content == null)
            {
                floor.Content = ScriptableObject.CreateInstance<FloorContentAsset>();
                JsonUtility.FromJsonOverwrite("{\"floorId\":\"ventilation-maze\",\"layoutId\":\"base\"}", floor.Content);
                floor.Content.OnAfterDeserialize();
                AssetDatabase.CreateAsset(floor.Content, contentPath);
            }
            rooms.FloorTwoLayout = floor;
            var materialRoot = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth/";
            Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(materialRoot + name + ".mat");
            var wall = Material("Cast Concrete");
            var steel = Material("Slate Steel");
            var yellow = Material("Safety Yellow");
            var carpet = Material("Worn Concrete Floor");
            var ceiling = Material("Steel Ceiling");
            var tiles = WalkableTiles();
            var walls = new GameObject("Corridor walls").transform;
            walls.SetParent(root.transform, false);

            Part("Concrete slab", root.transform, new Vector3(0, -0.25f, 42), new Vector3(90, 0.5f, 90), carpet);
            var roof = Part("Ventilation ceiling", root.transform, new Vector3(0, 3.2f, 42), new Vector3(90, 0.4f, 90), ceiling);
            roof.layer = PrototypeLevelLayout.RoofLayer;
            roof.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (var direction in Directions)
            {
                bool horizontal = direction.y != 0;
                var edges = tiles.Where(tile => !tiles.Contains(tile + direction))
                    .GroupBy(tile => horizontal ? tile.y : tile.x).OrderBy(group => group.Key);
                foreach (var edge in edges)
                {
                    var indices = edge.Select(tile => horizontal ? tile.x : tile.y).OrderBy(value => value).ToArray();
                    for (int i = 0; i < indices.Length;)
                    {
                        int first = indices[i], last = first;
                        while (++i < indices.Length && indices[i] == last + 1) last = indices[i];
                        float along = (first + last) * Cell * 0.5f;
                        float across = (edge.Key + (horizontal ? direction.y : direction.x) * 0.5f) * Cell;
                        float length = (last - first + 1) * Cell + 0.42f;
                        Part("Corridor partition", walls, new Vector3(horizontal ? along : across, 1.5f, horizontal ? across : along),
                            horizontal ? new Vector3(length, 3, 0.42f) : new Vector3(0.42f, 3, length), wall);
                    }
                }
            }
            foreach (int side in new[] { -1, 1 })
                Part("Exit door infill", walls, new Vector3(side * 2.28f, 1.5f, 75), new Vector3(1.55f, 3, 0.42f), wall);

            var fans = new GameObject("Ventilation fan bank").transform;
            fans.SetParent(root.transform, false);
            for (int iFan = 0; iFan < FanCenters.Length; iFan++)
            {
                var fan = new GameObject("Axial ventilation fan").transform;
                fan.SetParent(fans, false);
                fan.localPosition = FanCenters[iFan];
                var housing = Part("Fan duct surround", fan, fan.position, new Vector3(2.7f, 2.64f, 0.26f), steel, false);
                housing.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(FanHousingPath);
                Cylinder("Fan inset", fan, fan.position + Vector3.back * 0.16f, new Vector3(2.35f, 0.10f, 2.35f), yellow);
                Cylinder("Shroud", fan, fan.position + Vector3.back * 0.26f, new Vector3(2.14f, 0.05f, 2.14f), steel);
                for (int i = 0; i < 5; i++)
                {
                    var angle = Quaternion.Euler(0, 0, 72 * i);
                    var blade = Part("Fan blade", fan, fan.position + Vector3.back * 0.33f + angle * new Vector3(0, 0.55f, 0),
                        new Vector3(0.27f, 0.77f, 0.06f), yellow, false);
                    blade.transform.rotation = angle * Quaternion.Euler(0, 0, 19);
                }
                Cylinder("Hub", fan, fan.position + Vector3.back * 0.39f, new Vector3(0.48f, 0.09f, 0.48f), steel);
                fan.localScale = new Vector3(1, 1, 0.55f);
                if (iFan == 2) fan.localRotation = Quaternion.Euler(0, -90, 0);
            }
            foreach (var tile in tiles.OrderBy(tile => tile.y).ThenBy(tile => tile.x))
            {
                if ((tile.x + tile.y) % 3 != 0 && tile.y != 7) continue;
                var p = new Vector3(tile.x * Cell, 2.78f, tile.y * Cell);
                Part("Fluorescent fitting", root.transform, p + Vector3.up * 0.17f, new Vector3(1.25f, 0.1f, 0.23f), steel, false);
                var l = new GameObject("Corridor light").AddComponent<Light>();
                l.transform.SetParent(root.transform, false); l.transform.position = p;
                l.type = LightType.Point; l.color = new Color(0.89f, 0.96f, 1); l.intensity = 0.85f; l.range = 11;
            }

            var assignments = new List<JourneyFloorLayout.Placement>();
            var poses = new GameObject("Floor placements").transform;
            poses.SetParent(root.transform, false);
            Transform Anchor(string name, Vector3 position, Quaternion rotation = default)
            {
                var anchor = new GameObject(name).transform;
                anchor.SetParent(poses, false);
                anchor.SetPositionAndRotation(position, rotation == default ? Quaternion.identity : rotation);
                return anchor;
            }
            void Place(Transform target, Vector3 point, Quaternion? rotation = null) =>
                assignments.Add(new JourneyFloorLayout.Placement { Target = target, Pose = Anchor(target.name, point, rotation ?? target.rotation) });
            void MoveNamed(Transform parent, string name, Vector3 oldPoint, Vector3 newPoint)
            {
                foreach (Transform item in parent)
                    if (item.name.StartsWith(name, StringComparison.Ordinal)) Place(item, item.position + newPoint - oldPoint);
            }
            floor.Entries = new[] { Anchor("Survivor entry 1", Feet(-34, 6)), Anchor("Survivor entry 2", Feet(-32, 6)),
                Anchor("Survivor entry 3", Feet(-30, 6)), Anchor("Monster entry", Feet(36, 66)) };
            Place(run.Terminal.transform, new Vector3(13.85f, 1.55f, 45.4f));
            MoveNamed(run.PrivateClues, "Room 1 symbol clue", new Vector3(-30, 1.55f, 55.25f), new Vector3(-37.85f, 1.55f, 54.75f));
            MoveNamed(run.PrivateClues, "Room 2 translation key", new Vector3(0, 1.55f, 84.75f), new Vector3(37.85f, 1.55f, 32.5f));
            Place(run.Panel.transform, new Vector3(-9.36f, 1.5f, 12));
            Place(run.Exit.transform, new Vector3(0, 0, 59.85f), Quaternion.Euler(0, -90, 0));
            Place(rooms.Captures.transform, rooms.Captures.transform.position + new Vector3(0, 0, -26));
            Place(run.Devices.CctvPose, new Vector3(-33.85f, 1.65f, 30), Quaternion.Euler(0, -90, 0));
            Place(run.Devices.CctvUse, Feet(-36, 30));
            Place(run.Devices.DefenseSwitch, new Vector3(-10.2f, run.Devices.DefenseSwitch.position.y, 14));
            Place(run.Devices.DefenseFuse, new Vector3(38, run.Devices.DefenseFuse.position.y, 49.8f));
            floor.DefenseZone = Anchor("Electrical slow zone", new Vector3(12, run.DefensePrefab.Zone.transform.position.y, 54));
            Place(run.WallFrame, new Vector3(0, 0, 60), Quaternion.identity);

            var security = run.Security.transform;
            var card = run.Security.Card.transform;
            var cardPosition = new Vector3(38.1f, card.position.y, 16.3f);
            floor.CardStand = Anchor("Security card", cardPosition);
            MoveNamed(security, "Security card stand", card.position, cardPosition);
            MoveNamed(security, "SECURITY CARD label", card.position, cardPosition);
            var doorPositions = new[] { new Vector3(-6, 1.2f, 18), new Vector3(6, 1.2f, 42), new Vector3(6, 1.2f, 60) };
            for (int i = 0; i < doorPositions.Length; i++)
            {
                var door = run.Security.Doors[i].transform;
                var target = doorPositions[i];
                var rotation = Quaternion.Euler(0, 90, 0);
                var turn = rotation * Quaternion.Inverse(door.rotation);
                foreach (Transform item in security)
                    if (item.name.StartsWith("SECURITY DOOR " + (i + 1) + " label", StringComparison.Ordinal))
                        Place(item, target + turn * (item.position - door.position), turn * item.rotation);
                Place(door, target, rotation);
                foreach (int side in new[] { -1, 1 })
                    Part("Security shortcut jamb", walls, target + new Vector3(0, 0.3f, side * 2.15f), new Vector3(0.42f, 3, 1.8f), wall);
            }

            var points = new Dictionary<int, Queue<Vector2>>
            {
                [1] = new Queue<Vector2>(new[] { new Vector2(-36, 9), new Vector2(-36, 24), new Vector2(-12, 36), new Vector2(-36, 60), new Vector2(-12, 69) }),
                [2] = new Queue<Vector2>(new[] { new Vector2(0, 18), new Vector2(0, 42), new Vector2(0, 60), new Vector2(0, 72) }),
                [3] = new Queue<Vector2>(new[] { new Vector2(36, 9), new Vector2(36, 24), new Vector2(12, 36), new Vector2(36, 60), new Vector2(12, 69) })
            };
            foreach (var feed in rooms.CctvCameras.Feeds)
            {
                var point = points[feed.Sector].Dequeue();
                var eye = new Vector3(point.x, 2.71f, point.y);
                var forward = feed.Sector == 2 ? Vector3.right : Vector3.forward;
                Place(feed.Pose, eye, Quaternion.LookRotation(forward + Vector3.down * 0.38f));
                Place(feed.Signal, eye + forward * 1.3f - Vector3.up * 0.4f);
                Part("Camera ceiling stem", root.transform, eye + Vector3.up * 0.16f - forward * 0.1f,
                    new Vector3(0.07f, 0.29f, 0.07f), steel, false);
            }
            floor.Placements = assignments.ToArray();

            var baseSigns = rooms.FloorTwoSigns;
            var signRoot = new GameObject("Floor 2 sector signs");
            signRoot.transform.SetParent(root.transform, false);
            rooms.FloorTwoSigns = signRoot;
            var template = rooms.Level.Facility.transform.Find(LevelPresentationAssets.RootName).Find("SECTOR C").GetComponent<TextMesh>();
            Sign("SECTOR A", -18, 15.31f, 180);
            Sign("SECTOR B", 18, 15.31f, 180);
            Sign("SECTOR C", -18, 62.69f, 0);
            Sign("SECTOR D", 18, 62.69f, 0);
            if (baseSigns != null) UnityEngine.Object.DestroyImmediate(baseSigns);
            rooms.FloorTwoVoiceBounds.ConfigureRegions(new[]
            {
                Region(1, -45, 0, -5, 42), Region(2, 0, 45, -5, 42),
                Region(3, -45, 0, 42, 85), Region(4, 0, 45, 42, 85)
            });
            root.SetActive(false);
            CheckWiring();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            void Sign(string text, float x, float z, float yaw)
            {
                var center = new Vector3(x, 2.25f, z);
                var plate = Part(text + " plate", signRoot.transform, center, new Vector3(1.5f, 0.43f, 0.035f), steel, false);
                var q = Quaternion.Euler(0, yaw, 0);
                plate.transform.rotation = q;
                var label = UnityEngine.Object.Instantiate(template, signRoot.transform);
                label.name = text; label.text = text;
                label.transform.SetPositionAndRotation(center - q * Vector3.forward * 0.022f, q);
            }
        }

        private static HashSet<Vector2Int> WalkableTiles()
        {
            var tiles = new HashSet<Vector2Int>();
            void Horizontal(int first, int last, int z)
            { for (int x = first; x <= last; x++) tiles.Add(new Vector2Int(x, z)); }
            void Vertical(int x, int first, int last)
            { for (int z = first; z <= last; z++) tiles.Add(new Vector2Int(x, z)); }

            Vertical(-6, 1, 12); Vertical(-2, 1, 12);
            Vertical(2, 1, 12); Vertical(6, 1, 12);
            foreach (int z in new[] { 1, 3, 10, 12 }) { Horizontal(-6, -2, z); Horizontal(2, 6, z); }
            foreach (int z in new[] { 3, 7, 10, 12 }) Horizontal(-2, 2, z);
            Horizontal(-6, -4, 4);
            Horizontal(-1, 1, 8);
            tiles.Add(new Vector2Int(0, 9)); // Passage beside the single fan.
            Vertical(0, 12, 13);
            return tiles;
        }

        private static void CheckFanMargins(Transform fans)
        {
            var left = fans.GetChild(0).Find("Fan duct surround").GetComponent<Renderer>().bounds;
            var right = fans.GetChild(1).Find("Fan duct surround").GetComponent<Renderer>().bounds;
            var single = fans.GetChild(2).Find("Fan duct surround").GetComponent<Renderer>().bounds;

            // Sample the three exposed concrete faces at housing height. The west return
            // covers part of the south panel, so its visible edge differs from the box end.
            float Face(Vector3 from, Vector3 direction)
            {
                Require(Physics.Raycast(from, direction, out var hit, 6, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && Vector3.Dot(hit.normal, -direction) > 0.999f,
                    "fan wall face from " + from);
                return direction == Vector3.forward ? hit.point.z : hit.point.x;
            }
            float west = Face(left.center + Vector3.back, Vector3.left);
            float east = Face(single.center + Vector3.right, Vector3.left);
            float south = Face(right.center + Vector3.back, Vector3.forward);
            float leftMargin = left.min.x - west;
            float cornerMargin = east - right.max.x;
            float singleMargin = single.min.z - south;
            Require(cornerMargin > 0 && Mathf.Abs(leftMargin - cornerMargin) < 0.001f &&
                Mathf.Abs(singleMargin - cornerMargin) < 0.001f, "equal visible fan margins");
            Debug.Log($"[BPVP-FANS] Outer margins {leftMargin:F3}, {cornerMargin:F3}, {singleMargin:F3} m; twin gap {right.min.x-left.max.x:F3} m.");
        }

        private static Vector3 Feet(float x, float z) => new Vector3(x, 0.1f, z);
        private static RoomVoiceBounds.Region Region(int id, float left, float right, float south, float north) =>
            new RoomVoiceBounds.Region(id, id, new Vector3(left, -1, south), new Vector3(right, 4, north));

        private static GameObject Part(string name, Transform parent, Vector3 point, Vector3 size, Material material, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = point; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void Cylinder(string name, Transform parent, Vector3 point, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name; part.transform.SetParent(parent, false);
            part.transform.SetPositionAndRotation(point, Quaternion.Euler(90, 0, 0));
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        public static void CheckWiring()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            var floor = rooms.FloorTwoLayout;
            Require(floor != null && floor.HasBindings(rooms) && !floor.gameObject.activeSelf &&
                rooms.FloorTwoSigns != null && rooms.FloorTwoSigns.transform.IsChildOf(floor.transform), "saved layout bindings");
            var mask = Physics.DefaultRaycastLayers;
            floor.Preview(true);
            Physics.SyncTransforms();
            try
            {
                Require(rooms.CctvCameras.IsValid && run.HasDeviceLayout && rooms.Captures.IsValid && run.Exit.HasValidLanding, "moved devices");
                foreach (var entry in floor.Entries) Require(Walk(entry.position, entry.position), "player entry clearance");
                float expansion = (floor.transform.Find("Concrete slab").localScale.x - 90f) / 2f;
                foreach (var x in new[] { -35f - expansion, 35f + expansion })
                {
                    float inner = Mathf.Sign(x) * (11.5f + expansion);
                    Vector3[] loop = { Feet(x, 6), Feet(x, 72), Feet(inner, 72), Feet(inner, 6), Feet(x, 6) };
                    for (int i = 1; i < loop.Length; i++) Require(Walk(loop[i - 1], loop[i]), "continuous long loop " + x + " leg " + i);
                    Require(Walk(Feet(inner, 72), Feet(0, 72)), "exit approach " + x);
                }
                Require(Walk(Feet(-12, 42), Feet(5, 42)) && Walk(Feet(7, 42), Feet(12, 42)), "central crossover");
                Require(Physics.Linecast(Feet(-34 - expansion, 6) + Vector3.up * 1.55f,
                    run.Exit.Label.transform.position, mask, QueryTriggerInteraction.Ignore), "exit hidden upon entry");
                var fans = floor.transform.Find("Ventilation fan bank");
                Require(fans != null && fans.childCount == FanCenters.Length, "three mounted fan intakes");
                var housingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(FanHousingPath);
                for (int i = 0; i < FanCenters.Length; i++)
                {
                    var fan = fans.GetChild(i);
                    var forward = i == 2 ? Vector3.left : Vector3.forward;
                    Require(Vector3.Distance(fan.localPosition, FanCenters[i]) < 0.02f &&
                        Vector3.Dot(fan.forward, forward) > 0.999f && housingMesh != null &&
                        fan.Find("Fan duct surround").GetComponent<MeshFilter>().sharedMesh == housingMesh &&
                        fan.GetComponentsInChildren<Collider>().Length == 0, "fan pose and recessed housing " + i);
                    var hub = fan.Find("Hub").position;
                    var eye = i == 2 ? new Vector3(0, 1.65f, 55.5f) : new Vector3(-5, 1.65f, 44);
                    Require(!Physics.Linecast(eye, hub, mask, QueryTriggerInteraction.Ignore), "approach can see fan " + i);
                    foreach (float offset in new[] { -1.29f, 0, 1.29f })
                    {
                        var front = hub - forward * 0.3f + fan.right * offset;
                        Require(Physics.Raycast(front, forward, out var hit, 0.65f, mask, QueryTriggerInteraction.Ignore) &&
                            Vector3.Dot(hit.normal, -forward) > 0.99f, "concrete behind fan " + i);
                    }
                }
                if (expansion > 0) CheckFanMargins(fans);
                Require(Walk(Feet(12 + expansion, 48), run.Terminal.StandingFeet), "terminal reachable from its loop");
                Require(Walk(Feet(-36 - expansion, 57), Feet(-37.85f - expansion, 57)) &&
                    Walk(Feet(36 + expansion, 30), Feet(37.85f + expansion, 30)), "both clue stations reachable from their loops");
                if (expansion > 0)
                {
                    for (int slot = 0; slot < 3; slot++)
                    {
                        var holding = rooms.Captures.Anchor(slot).position;
                        Require(Walk(Feet(-36 - expansion, holding.z), holding), "west holding approach " + slot);
                    }
                    foreach (var path in new[] {
                        new[] { Feet(-12,18), Feet(-12,30), Feet(-7.8f,30), Feet(-7.8f,42) },
                        new[] { Feet(14,42), Feet(14,54), Feet(0,54), Feet(0,60) } })
                        for (int i = 1; i < path.Length; i++)
                            Require(Walk(path[i-1], path[i]), "fan junction bypass");
                    Require(rooms.TryGetVoiceProfile(Feet(-48,24),2,out int west,out _) && west == 1 &&
                        rooms.TryGetVoiceProfile(Feet(48,66),2,out int east,out _) && east == 4, "expanded outer radio coverage");
                }
                Require(Physics.Linecast(Feet(0, 72) + Vector3.up, Feet(0, 77) + Vector3.up, mask,
                    QueryTriggerInteraction.Ignore), "locked door blocks the landing");
                foreach (float side in new[] { -1f, 1f })
                    Require(!Walk(Feet(side * 2.3f, 72), Feet(side * 2.3f, 77)), "landing cannot be reached around the door");
                run.Exit.DoorLeaf.SetActive(false);
                try { Require(Walk(Feet(0, 72), Feet(0, 77)) && run.Exit.ContainsLanding(Feet(0, 77)), "open door reaches the landing"); }
                finally { run.Exit.DoorLeaf.SetActive(true); }

                bool Walk(Vector3 start, Vector3 end)
                {
                    var low = start + Vector3.up * 0.34f;
                    var high = start + Vector3.up * 1.38f;
                    var delta = end - start;
                    var overlaps = Physics.OverlapCapsule(low, high, 0.30f, mask, QueryTriggerInteraction.Ignore);
                    if (overlaps.Length != 0)
                    {
                        Debug.Log("Walk start blocked at " + start + " by " + overlaps[0].name);
                        return false;
                    }
                    if (delta.sqrMagnitude < 0.0001f || !Physics.CapsuleCast(low, high, 0.30f,
                        delta.normalized, out var hit, delta.magnitude, mask, QueryTriggerInteraction.Ignore)) return true;
                    Debug.Log("Walk path blocked from " + start + " to " + end + " by " + hit.collider.name + " at " + hit.point);
                    return false;
                }
            }
            finally { floor.Preview(false); Physics.SyncTransforms(); }
            Debug.Log("[BPVP-VENTILATION-FLOOR] PASS layout, both loops, exit approaches, station access and moved bindings.");
        }

        private static void Require(bool condition, string check)
        {
            if (!condition) throw new InvalidOperationException("Ventilation floor: " + check);
        }
    }
}
