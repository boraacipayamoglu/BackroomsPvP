using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    public static class LabyrinthFitAssets
    {
        private const string BaseGroup = "Continuous labyrinth partitions";
        private const string Finish = "Ventilation mounts and supports";
        private const int SolidLayers = Physics.DefaultRaycastLayers;
        private const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;

        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before repairing the labyrinth.");
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            var floor = rooms.FloorTwoLayout;
            var baseGroup = rooms.Level.Facility.transform.Find(BaseGroup);
            var secondGroup = floor.transform.Find("Corridor walls");
            if (floor.transform.Find(Finish) != null) { CheckWiring(); return; }

            var oldFingerprint = SecurityMapAssets.Fingerprint(run);
            LabyrinthWallSurfaces.Bake(baseGroup, LabyrinthWallSurfaces.Walls(baseGroup), "Labyrinth Wall Surfaces");
            RepairBaseMounts(run, baseGroup);
            if (SecurityMapAssets.Fingerprint(run) != oldFingerprint)
                LabyrinthLevelAssets.RefreshMap(run, rooms.Level.Facility.SecurityMap);

            floor.Preview(true);
            Physics.SyncTransforms();
            LabyrinthWallSurfaces.Bake(secondGroup, LabyrinthWallSurfaces.Walls(secondGroup), "Ventilation Wall Surfaces");
            floor.Preview(false);

            var finish = new GameObject(Finish).transform;
            finish.SetParent(floor.transform, false);
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/IndustrialLabyrinth/Slate Steel.mat");
            var wall = secondGroup.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial;
            var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/BackroomsPvP/Materials/Level_Fluorescent.mat");

            Transform Pose(Transform target) => floor.Placements.Single(p => p.Target == target).Pose;
            Pose(run.Terminal.transform).SetPositionAndRotation(new Vector3(14.69f, 1.55f, 45.4f), Quaternion.Euler(0, -90, 0));
            SetX(Pose(run.Panel.transform), -9.31f);
            SetX(Pose(run.Devices.CctvPose), -33.41f);
            SetX(Pose(run.Devices.CctvUse), -35.55f);
            Pose(run.Devices.DefenseSwitch).SetPositionAndRotation(new Vector3(-10.36f, 1.55f, 14.69f), Quaternion.Euler(0, 180, 0));
            Pose(run.Devices.DefenseFuse).SetPositionAndRotation(new Vector3(38.69f, 1.55f, 49.8f), Quaternion.Euler(0, -90, 0));

            PlaceClue(run.PrivateClues, Pose, "Room 1 symbol clue", new Vector3(-38.73f, 1.55f, 54.75f), 90);
            PlaceClue(run.PrivateClues, Pose, "Room 2 translation key", new Vector3(38.73f, 1.55f, 32.5f), 90);
            foreach (var placement in floor.Placements.Where(p => p.Target.name == "SECURITY CARD label" ||
                p.Target.name == "Security card stand"))
                placement.Pose.position += Vector3.left * 0.2f;
            floor.CardStand.position += Vector3.left * 0.2f;

            var signRoot = rooms.FloorTwoSigns.transform;
            foreach (char letter in "ABCD")
                MountSign(signRoot, "SECTOR " + letter, letter < 'C' ? 15.21f : 62.79f, Vector3.forward);

            // The moving leaf keeps its clearance below the fixed header.
            foreach (var door in run.Security.Doors)
            {
                var point = Pose(door.transform).position;
                Part(finish, door.name + " header", new Vector3(point.x, 2.72f, point.z),
                    new Vector3(0.42f, 0.56f, 2.5f), wall);
            }
            foreach (Transform fan in floor.transform.Find("Ventilation fan bank"))
                fan.position += Vector3.forward * 0.03f;

            var fixtures = floor.transform.Cast<Transform>().Where(t => t.name == "Fluorescent fitting").ToArray();
            foreach (var fixture in fixtures)
            {
                var light = floor.transform.Cast<Transform>().Single(t => t.name == "Corridor light" &&
                    HorizontalDistance(t.position, fixture.position) < 0.005f);
                // Offset the fittings from the old centerline mounts and the shortcut jamb.
                var offset = Vector3.zero;
                if (fixture.position.x == 0 && (fixture.position.z == 18 || fixture.position.z == 42))
                    offset = Vector3.forward * 1.15f;
                if (fixture.position.x == 6 && fixture.position.z == 42)
                    offset = Vector3.right * 1.15f;
                fixture.position += offset;
                light.position += offset;
                Part(fixture, "Fluorescent diffuser", fixture.position + Vector3.down * 0.06f,
                    new Vector3(1.12f, 0.02f, 0.16f), glow);
            }

            foreach (var stem in floor.transform.Cast<Transform>().Where(t => t.name == "Camera ceiling stem").ToArray())
                Object.DestroyImmediate(stem.gameObject);

            // Choose mounts using the active layout and the original ten viewing areas.
            floor.Preview(true);
            Physics.SyncTransforms();
            var walls = LabyrinthWallSurfaces.Walls(secondGroup);
            float min = float.PositiveInfinity, max = 0;
            for (int i = 0; i < rooms.CctvCameras.Feeds.Length; i++)
            {
                var feed = rooms.CctvCameras.Feeds[i];
                var eyePose = Pose(feed.Pose);
                var signalPose = Pose(feed.Signal);
                Vector3 original = eyePose.position;
                Vector3 direction = Vector3.ProjectOnPlane(eyePose.forward, Vector3.up).normalized;
                Vector3 subject = original + direction * 3.4f;
                subject.y = 1.1f;
                var mount = FindCameraMount(walls, original, subject, fixtures);
                eyePose.SetPositionAndRotation(mount.eye, mount.rotation);
                signalPose.position = mount.warning;
                float distance = Vector3.Distance(original, mount.eye);
                min = Mathf.Min(min, distance);
                max = Mathf.Max(max, distance);

                string name = $"Camera {i + 1:00}";
                var holder = new GameObject(name + " mount").transform;
                holder.SetParent(finish, false);
                var wallRotation = Quaternion.LookRotation(mount.normal);
                Part(holder, name + " wall plate", mount.wall + mount.normal * 0.0175f, new Vector3(0.2f, 0.22f, 0.035f), steel, wallRotation);
                var topOfBody = mount.eye - mount.rotation * Vector3.forward * CctvRules.HousingBackOffset;
                topOfBody.y += 0.065f;
                var pivot = new Vector3(topOfBody.x, 2.88f, topOfBody.z);
                var armStart = new Vector3(mount.wall.x, pivot.y, mount.wall.z) + mount.normal * 0.035f;
                Part(holder, name + " arm", (armStart + pivot) / 2, new Vector3(0.049f, 0.049f, Vector3.Distance(armStart, pivot)), steel,
                    Quaternion.LookRotation(pivot - armStart));
                Part(holder, name + " stem", (topOfBody + new Vector3(pivot.x, 2.97f, pivot.z)) / 2,
                    new Vector3(0.052f, 2.97f - topOfBody.y, 0.052f), steel);
                Part(holder, name + " ceiling plate", new Vector3(pivot.x, 2.985f, pivot.z), new Vector3(0.15f, 0.03f, 0.15f), steel);
                Debug.Log($"[BPVP-FLOOR-FIT] {name} Floor 2: lens={mount.eye:F2}, warning={mount.warning:F2}.");
            }
            floor.Preview(false);
            Debug.Log($"[BPVP-FLOOR-FIT] Floor 2 camera moves: {min:F2} to {max:F2} m.");
            CheckWiring();
            LevelPresentationChecks.Run();
            SecurityMapChecks.Run();
            LevelBlockoutChecks.Run();
            VentilationFloorAssets.CheckWiring();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("BackroomsPvP/Layout Trial/Rebuild Labyrinth Wall Surfaces")]
        public static void RebuildWallSurfaces()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before rebuilding the wall surfaces.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            var floor = rooms.FloorTwoLayout;
            var baseGroup = rooms.Level.Facility.transform.Find(BaseGroup);
            var secondGroup = floor.transform.Find("Corridor walls");

            Physics.SyncTransforms();
            LabyrinthWallSurfaces.Bake(baseGroup, LabyrinthWallSurfaces.Walls(baseGroup), "Labyrinth Wall Surfaces");
            floor.Preview(true);
            Physics.SyncTransforms();
            try { LabyrinthWallSurfaces.Bake(secondGroup, LabyrinthWallSurfaces.Walls(secondGroup), "Ventilation Wall Surfaces"); }
            finally { floor.Preview(false); Physics.SyncTransforms(); }
            CheckWiring();
            if (rooms.Level.Facility.SecurityMap.GeometryFingerprint != SecurityMapAssets.Fingerprint(run))
                LabyrinthLevelAssets.RefreshMap(run, rooms.Level.Facility.SecurityMap);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static void RepairBaseMounts(RoomTestRun run, Transform group)
        {
            foreach (Transform fixture in group)
            {
                if (!fixture.name.StartsWith("Fluorescent strip ", StringComparison.Ordinal)) continue;
                var suffix = fixture.name.Substring("Fluorescent strip ".Length);
                var position = fixture.position;
                if (suffix == "0 2" || suffix == "2 2" || suffix == "3 2" || suffix == "5 2")
                    position.z += 1.15f;
                position.y = 2.97f;
                fixture.position = position;
                group.Find("Ceiling light " + suffix).position = position - Vector3.up * 0.18f;
            }
            SetX(run.Devices.CctvPose, -34.575f);
            run.Terminal.transform.position += Vector3.forward * 0.095f;
            PlaceClue(run.PrivateClues, t => t, "Room 1 symbol clue", new Vector3(-30, 1.55f, 55.305f), 0);
            PlaceClue(run.PrivateClues, t => t, "Room 2 translation key", new Vector3(0, 1.55f, 84.715f), 0);
            run.Devices.DefenseSwitch.position += Vector3.forward * 0.095f;
            run.Devices.DefenseFuse.position += Vector3.forward * 0.095f;
            var signs = run.Session.Rooms.Level.Facility.transform.Find(LevelPresentationAssets.RootName);
            MountSign(signs, "SECTOR A", 31.775f, Vector3.forward);
            MountSign(signs, "SECTOR B", 0.775f, Vector3.right);
            MountSign(signs, "SECTOR C", 31.775f, Vector3.forward);
        }

        private static void PlaceClue(Transform clues, Func<Transform, Transform> pose, string name, Vector3 center, float yaw)
        {
            var board = clues.Find(name);
            var label = clues.Find(name + " text");
            var rotation = Quaternion.Euler(0, yaw, 0);
            pose(board).SetPositionAndRotation(center, rotation * board.rotation);
            pose(label).SetPositionAndRotation(center + rotation * (board.name == "Room 1 symbol clue" ? Vector3.forward : Vector3.back) * 0.08f,
                rotation * label.rotation);
        }

        private static void MountSign(Transform root, string name, float surface, Vector3 axis)
        {
            var plate = root.Find(name + " plate");
            float front = -Vector3.Dot(plate.forward, axis);
            plate.position += axis * (surface + front * plate.localScale.z / 2 - Vector3.Dot(plate.position, axis));
            root.Find(name).position = plate.position - plate.forward * (plate.localScale.z / 2 + 0.005f);
        }

        private static void SetX(Transform target, float x)
        {
            var position = target.position;
            position.x = x;
            target.position = position;
        }

        private static GameObject Part(Transform parent, string name, Vector3 point, Vector3 size, Material material, Quaternion rotation = default)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.SetPositionAndRotation(point, rotation == default ? Quaternion.identity : rotation);
            part.transform.localScale = parent.name == "Fluorescent fitting"
                ? new Vector3(size.x / parent.lossyScale.x, size.y / parent.lossyScale.y, size.z / parent.lossyScale.z)
                : size;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second) =>
            Vector2.Distance(new Vector2(first.x, first.z), new Vector2(second.x, second.z));

        private static (Vector3 wall, Vector3 normal, Vector3 eye, Quaternion rotation, Vector3 warning)
            FindCameraMount(BoxCollider[] walls, Vector3 original, Vector3 subject, Transform[] fixtures)
        {
            float best = float.PositiveInfinity;
            (Vector3 wall, Vector3 normal, Vector3 eye, Quaternion rotation, Vector3 warning) result = default;
            foreach (var collider in walls)
            {
                var b = collider.bounds;
                bool alongX = b.size.x > b.size.z;
                float from = (alongX ? b.min.x : b.min.z) + 0.48f, to = (alongX ? b.max.x : b.max.z) - 0.48f;
                for (float along = from; along <= to; along += 0.25f)
                for (int side = -1; side <= 1; side += 2)
                {
                    var normal = (alongX ? Vector3.forward : Vector3.right) * side;
                    var wall = alongX ? new Vector3(along, 2.88f, side == -1 ? b.min.z : b.max.z) :
                        new Vector3(side == -1 ? b.min.x : b.max.x, 2.88f, along);
                    var eye = wall + normal * 0.45f - Vector3.up * 0.18f;
                    float score = (original - eye).sqrMagnitude;
                    if (score >= best || score > 36) continue;
                    var direction = subject - eye;
                    if (Vector3.Dot(direction.normalized, normal) < 0.25f) continue;
                    var rotation = Quaternion.LookRotation(direction);
                    var warning = eye + direction.normalized * 1.6f;
                    warning.y = 2.3f;
                    var body = eye - rotation * Vector3.forward * CctvRules.HousingBackOffset;
                    if (Physics.CheckBox(body, CctvRules.HousingSize / 2, rotation, SolidLayers, Ignore) ||
                        Physics.CheckSphere(warning, 0.21f, SolidLayers, Ignore) ||
                        !LevelPresentationAssets.CanSee(eye, rotation, subject) ||
                        !LevelPresentationAssets.CanSee(eye, rotation, warning) ||
                        fixtures.Any(f => HorizontalDistance(f.position, body) < 0.8f)) continue;
                    best = score;
                    result = (wall, normal, eye, rotation, warning);
                }
            }
            if (float.IsPositiveInfinity(best)) throw new InvalidOperationException("No clear mount near " + original);
            return result;
        }

        public static void CheckWiring()
        {
            var run = Object.FindAnyObjectByType<RoomTestRun>();
            var rooms = run.Session.Rooms;
            var floor = rooms.FloorTwoLayout;
            var secondGroup = floor.transform.Find("Corridor walls");
            VerifyFloor(rooms.Level.Facility.transform.Find(BaseGroup), "Fluorescent strip ");
            floor.Preview(true);
            Physics.SyncTransforms();
            try
            {
                VerifyFloor(secondGroup, "Fluorescent fitting", floor.transform);
                var support = floor.transform.Find(Finish);
                for (int i = 0; i < rooms.CctvCameras.Feeds.Length; i++)
                {
                    var feed = rooms.CctvCameras.Feeds[i];
                    var eye = feed.Pose.position;
                    var rotation = feed.Pose.rotation;
                    var plate = support.Find($"Camera {i + 1:00} mount/Camera {i + 1:00} wall plate");
                    if (plate == null || !Physics.Raycast(plate.position, -plate.forward, 0.04f, SolidLayers, Ignore) ||
                        !Physics.Raycast(eye, Vector3.up, 0.32f, SolidLayers, Ignore) ||
                        Physics.CheckBox(eye - rotation * Vector3.forward * CctvRules.HousingBackOffset,
                            CctvRules.HousingSize / 2, rotation, SolidLayers, Ignore) ||
                        !LevelPresentationAssets.CanSee(eye, rotation, feed.Signal.position))
                        throw new InvalidOperationException("Obstructed camera or missing mount: " + (i + 1));
                }
                foreach (var station in new[] { run.Terminal.transform.Find("Terminal body"),
                    run.PrivateClues.Find("Room 1 symbol clue"), run.PrivateClues.Find("Room 2 translation key") })
                {
                    var bounds = station.GetComponent<Renderer>().bounds;
                    if (LabyrinthWallSurfaces.Walls(secondGroup).Any(w => Intersection(bounds, w.bounds, 0.004f)))
                        throw new InvalidOperationException("Blocked station: " + station.name);
                }
            }
            finally { floor.Preview(false); Physics.SyncTransforms(); }
            Debug.Log("[BPVP-FLOOR-FIT] PASS both wall meshes, full fixture clearance, three Floor 2 puzzle stations and ten mounted feeds.");

            void VerifyFloor(Transform group, string prefix, Transform fixtures = null)
            {
                Physics.SyncTransforms();
                var surfaces = group.Find(LabyrinthWallSurfaces.SurfaceName);
                var walls = LabyrinthWallSurfaces.Walls(group);
                if (surfaces == null || surfaces.GetComponent<MeshFilter>().sharedMesh == null ||
                    walls.Length == 0 || walls.Any(w => w.GetComponent<MeshRenderer>().enabled))
                    throw new InvalidOperationException("Joined wall surface missing: " + group.name);
                foreach (var fixture in (fixtures ?? group).Cast<Transform>().Where(t => t.name.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    var bounds = fixture.GetComponent<Renderer>().bounds;
                    if (Mathf.Abs(bounds.max.y - 3f) > 0.003f || walls.Any(w => Intersection(bounds, w.bounds, 0.015f)))
                        throw new InvalidOperationException("Ceiling fixture is detached or crosses a wall: " + fixture.name + " " + fixture.position);
                }
            }
        }

        private static bool Intersection(Bounds a, Bounds b, float tolerance) =>
            Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > tolerance &&
            Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y) > tolerance &&
            Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) > tolerance;
    }
}
