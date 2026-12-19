using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Pictures of the new Floor 1 test floor: one from above without the ceiling, and one at eye height per area (plus one with
    // the flashlight per dark area), joined into sheets of 5 x 5. Throws when a lit area is too dark or too bright, or a dark
    // area is not dark. Run with graphics (no -nographics):
    //   -executeMethod BackroomsPvP.Editor.FloorOneDraftViews.Capture   -> TestResults/FloorOneDraft/*.jpg
    public static class FloorOneDraftViews
    {
        internal const string Folder = "TestResults/FloorOneDraft";
        private const int Width = 480, Height = 270, Columns = 5, Rows = 5, AboveSize = 2000;
        private const float LitMin = 0.20f, LitMax = 0.65f, DarkMax = 0.12f, Eye = 1.65f;

        [MenuItem("BackroomsPvP/Level/Capture New Floor 1 Views")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var map = FloorOneMap.Load();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = FloorOneDraft.Build(map);
            Directory.CreateDirectory(Folder);
            foreach (var old in Directory.GetFiles(Folder, "*.jpg")) File.Delete(old);
            bool asyncCompilation = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            var cameraObject = new GameObject("View camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200;
            camera.fieldOfView = 75;
            var flashlight = Flashlight(camera.transform);
            var lamps = root.GetComponentsInChildren<Light>().Where(l => l != flashlight).ToList();
            var problems = new List<string>();
            try
            {
                Physics.SyncTransforms();

                // From above: orthographic, without the ceilings, in full flat ambient light so every area shows its colour.
                // Square, around the drawing's frame with 1.5 m to spare, north up.
                var extent = map.Extent;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(extent.width, extent.height) / 2 + 1.5f;
                camera.cullingMask = ~(1 << PrototypeLevelLayout.RoofLayer);
                camera.transform.SetPositionAndRotation(new Vector3(extent.center.x, 40, extent.center.y), Quaternion.Euler(90, 0, 0));
                RenderSettings.ambientLight = Color.white;
                var ceilings = root.Find("Ceilings").gameObject;
                ceilings.SetActive(false);
                try
                {
                    // The first render after building draws every surface with one material's values; the second is right.
                    Object.DestroyImmediate(Render(camera, 64, 64));
                    Save(Render(camera, AboveSize, AboveSize), Path.Combine(Folder, "from-above.jpg"));
                }
                finally { RenderSettings.ambientLight = FloorOneDraft.Ambient; ceilings.SetActive(true); }
                camera.orthographic = false;
                camera.cullingMask = ~0;

                // Eye height, with the two ring lamps off for the measurement.
                foreach (var lamp in lamps) lamp.enabled = false;
                var names = map.rooms.Select(r => r.n).Distinct().Where(n => n.IndexOf("passage", StringComparison.OrdinalIgnoreCase) < 0).ToList();
                var tiles = new List<(string name, Texture2D image)>();
                foreach (string name in names)
                {
                    var room = map.rooms.First(r => r.n == name);
                    bool dark = room.light == "dark";
                    var (eye, look) = LongestView(map, name);
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look));
                    flashlight.enabled = false;
                    var image = Render(camera, Width, Height);
                    float brightness = Brightness(image);
                    string verdict = dark ? (brightness <= DarkMax ? "ok" : "TOO BRIGHT") :
                        brightness < LitMin ? "TOO DARK" : brightness > LitMax ? "TOO BRIGHT" : "ok";
                    Debug.Log($"[BPVP-FLOOR1-VIEWS] #{tiles.Count + 1} {name} ({room.light}) brightness={brightness:0.000} {verdict}");
                    if (verdict != "ok") problems.Add($"{name} {brightness:0.000} {verdict}");
                    tiles.Add((name, image));
                    if (!dark) continue;
                    flashlight.enabled = true;
                    image = Render(camera, Width, Height);
                    Debug.Log($"[BPVP-FLOOR1-VIEWS] #{tiles.Count + 1} {name} with the flashlight brightness={Brightness(image):0.000}");
                    tiles.Add((name + " + flashlight", image));
                }
                for (int sheet = 0; sheet * Columns * Rows < tiles.Count; sheet++)
                {
                    var part = tiles.Skip(sheet * Columns * Rows).Take(Columns * Rows).ToList();
                    var joined = new Texture2D(Width * Columns, Height * Rows, TextureFormat.RGB24, false);
                    joined.SetPixels32(Enumerable.Repeat(new Color32(20, 20, 20, 255), joined.width * joined.height).ToArray());
                    for (int i = 0; i < part.Count; i++)
                        joined.SetPixels(i % Columns * Width, (Rows - 1 - i / Columns) * Height, Width, Height, part[i].image.GetPixels());
                    joined.Apply();
                    string file = Path.Combine(Folder, $"sheet-{sheet + 1}.jpg");
                    Save(joined, file);
                    Debug.Log($"[BPVP-FLOOR1-VIEWS] {file}: " + string.Join(" | ", part.Select(p => p.name)));
                }
                foreach (var tile in tiles) Object.DestroyImmediate(tile.image);

                // Every landmark from a few metres, lamps on; with the flashlight in a dark area.
                foreach (var lamp in lamps) lamp.enabled = true;
                var shots = new List<(string name, Texture2D image)>();
                foreach (var spot in map.landmarks)
                {
                    var (eye, target) = LandmarkView(map, root, spot);
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                    flashlight.enabled = map.RoomAt(FloorOneMap.CellAt(target))?.light == "dark";
                    shots.Add((spot.n, Render(camera, Width, Height)));
                }
                flashlight.enabled = false;
                if (shots.Count > 0)
                {
                    int rows = (shots.Count + Columns - 1) / Columns;
                    var joined = new Texture2D(Width * Columns, Height * rows, TextureFormat.RGB24, false);
                    joined.SetPixels32(Enumerable.Repeat(new Color32(20, 20, 20, 255), joined.width * joined.height).ToArray());
                    for (int i = 0; i < shots.Count; i++)
                        joined.SetPixels(i % Columns * Width, (rows - 1 - i / Columns) * Height, Width, Height, shots[i].image.GetPixels());
                    joined.Apply();
                    string file = Path.Combine(Folder, "landmarks.jpg");
                    Save(joined, file);
                    Debug.Log($"[BPVP-FLOOR1-VIEWS] {file}: " + string.Join(" | ", shots.Select(p => p.name)));
                    foreach (var shot in shots) Object.DestroyImmediate(shot.image);
                }

                // Each room with a raised ceiling from inside, looking at an opening to a lower road: the ceiling edge and the
                // wall above the opening. Then the low objects of the Offices, the Dark Ward, the Laundry and the Wash Block.
                var raised = new List<(string name, Texture2D image)>();
                foreach (string name in names.Where(n => map.rooms.Any(r => r.n == n && r.h > 3.6f + 0.001f)))
                    foreach (var (eye, target) in OpeningViews(map, name))
                    {
                        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                        flashlight.enabled = map.rooms.First(r => r.n == name).light == "dark";
                        raised.Add((name, Render(camera, Width, Height)));
                    }
                var objects = new List<(string name, Texture2D image)>();
                foreach (string name in new[] { "Offices", "Dark Ward", "Laundry", "Wash Block" })
                    foreach (var b in map.solids.Where(b => !b.full && b.h < 2.0f + 0.001f && map.RoomAt(FloorOneMap.CellAt(new Vector3(b.r[0] + 0.25f, 0, b.r[1] + 0.25f)))?.n == name).Take(4))
                    {
                        var (eye, target) = ObjectView(map, b);
                        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                        flashlight.enabled = map.rooms.First(r => r.n == name).light == "dark";
                        objects.Add((name + " " + b.h + " m", Render(camera, Width, Height)));
                    }
                // A pipe run and two rubble piles from 2 m down the road.
                foreach (var spot in map.landmarks.Where(l => l.n == "pipes").Take(1).Concat(map.landmarks.Where(l => l.n == "rubble").Take(2)))
                {
                    var at = new Vector3(spot.at[0], 0, spot.at[1]);
                    var (_, target) = LandmarkView(map, root, spot);
                    var (side, _) = map.NearestWall(at);
                    var along = new Vector3(Mathf.Abs(side.y), 0, Mathf.Abs(side.x));
                    var inward = -new Vector3(side.x, 0, side.y) * Mathf.Min(map.FreeRun(at, -side) - 0.5f, 1.2f);
                    var eye = new[] { 2f, -2f, 1.5f, -1.5f }.Select(t => at + along * t + inward + Vector3.up * Eye).FirstOrDefault(e => map.IsFree(FloorOneMap.CellAt(e)) && !Physics.Linecast(e, target));
                    if (eye == default) eye = at + inward + along * 2 + Vector3.up * Eye;
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                    objects.Add((spot.n + " close", Render(camera, Width, Height)));
                }
                // The gates (Bora 2026-12-19): closed from a road, grabbing, mid-pull, latched, held at the duck height seen crouched,
                // the monster mid-lift; an open
                // doorway from the road and the wall piece over one from a tall hall; a locked nook with its item behind the bars; a
                // locked gate jolted twice by the monster and then broken; and a crouched view behind the Security counter.
                var gateShots = new List<(string name, Texture2D image)>();
                var gates = FloorOneDraft.Gates(map, root);
                FloorDraftWalker.Gate Named(string n) => gates.First(g => g.Name == n);
                void Shoot(string name, Vector3 eye, Vector3 target, bool torch = false)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                    flashlight.enabled = torch || map.RoomAt(FloorOneMap.CellAt(eye))?.light == "dark" || map.RoomAt(FloorOneMap.CellAt(target))?.light == "dark";
                    gateShots.Add((name, Render(camera, Width, Height)));
                }
                var road = Named("Security / Shower passage");
                var (roadEye, _) = GateEye(map, road.Opening, "Shower passage", 3.5f);
                Shoot("closed, from the road", roadEye, road.Opening.center);
                // The survivor's lift as the survivor sees it, 1.1 m from the bars: grabbing low, the gate still closed; mid-pull, the
                // eye rising with the gate; then latched.
                var (nearEye, _) = GateEye(map, road.Opening, "Shower passage", 1.1f);
                var bottom = new Vector3(road.Opening.center.x, 0.3f, road.Opening.center.z);
                Shoot("grabbing (" + FloorDraftWalker.GrabSeconds + " s): eye " + FloorDraftWalker.CrouchEye + " m, gate closed", new Vector3(nearEye.x, FloorDraftWalker.CrouchEye, nearEye.z), bottom);
                const float mid = 0.95f;
                road.Set(FloorDraftWalker.SurvivorLift(mid));
                float midEye = FloorDraftWalker.SurvivorEye(mid);
                Shoot("mid-pull (" + mid + " s): eye " + midEye.ToString("0.00") + " m, bars' lower edge " + (road.Lift * FloorDraftWalker.GateHeight).ToString("0.00") + " m",
                    new Vector3(nearEye.x, midEye, nearEye.z), bottom + Vector3.up * (road.Lift * FloorDraftWalker.GateHeight));
                road.Set(1);
                Shoot("latched", roadEye, road.Opening.center);
                road.Set(FloorDraftWalker.DuckLift);
                var (lowEye, _) = GateEye(map, road.Opening, "Shower passage", 1.6f);
                lowEye.y = FloorDraftWalker.CrouchEye;
                Shoot("holding at the duck height (" + FloorDraftWalker.DuckHeight.ToString("0.00") + " m), seen crouched", lowEye, road.Opening.center + Vector3.down * 0.3f);
                // The monster mid-lift as it sees it, 1.1 m from the bars: one hand under the lower bar, the eye rising with the gate.
                const float monsterMid = 0.6f;
                road.Set(FloorDraftWalker.MonsterLift(monsterMid));
                float monsterEye = FloorDraftWalker.MonsterEye(monsterMid);
                Shoot("monster mid-lift (" + monsterMid + " s): eye " + monsterEye.ToString("0.00") + " m, bars' lower edge " + (road.Lift * FloorDraftWalker.GateHeight).ToString("0.00") + " m",
                    new Vector3(nearEye.x, monsterEye, nearEye.z), bottom + Vector3.up * (road.Lift * FloorDraftWalker.GateHeight));
                road.Set(0);
                var doorway = map.doorways.First(d => d.n == "Boiler Plant / Boiler passage");
                var doorwayOpening = new Bounds(new Vector3((doorway.r[0] + doorway.r[2]) / 2, FloorDraftWalker.GateHeight / 2, (doorway.r[1] + doorway.r[3]) / 2),
                    new Vector3(doorway.r[2] - doorway.r[0], FloorDraftWalker.GateHeight, doorway.r[3] - doorway.r[1]));
                var (doorwayEye, _) = GateEye(map, doorwayOpening, "Boiler passage", 4f);
                Shoot("open doorway, from the road", doorwayEye, doorwayOpening.center);
                var (hallEye, _) = GateEye(map, doorwayOpening, "Boiler Plant", 5f);
                Shoot("Boiler Plant doorway, wall piece", hallEye, doorwayOpening.center + Vector3.up * 1.6f);
                // A doorway in a long room wall, where the wall piece goes on in the plane of the walls beside it: from 2.5 m in the room.
                var inWall = map.doorways.First(d => d.n == "Start / Locker passage");
                var inWallOpening = new Bounds(new Vector3((inWall.r[0] + inWall.r[2]) / 2, FloorDraftWalker.GateHeight / 2, (inWall.r[1] + inWall.r[3]) / 2),
                    new Vector3(inWall.r[2] - inWall.r[0], FloorDraftWalker.GateHeight, inWall.r[3] - inWall.r[1]));
                var (inWallEye, _) = GateEye(map, inWallOpening, "Start", 2.5f);
                Shoot("open doorway in a room wall (Start), the wall piece", inWallEye, inWallOpening.center + Vector3.up * 0.9f);
                // More gates (Bora 2026-12-19): a Dark Ward gate from the road with the flashlight, a Laundry gate from its passage.
                var ward = Named("Cell passage / Dark Ward");
                var (wardEye, _) = GateEye(map, ward.Opening, "Cell passage", 3.5f);
                Shoot("Dark Ward gate from the road, flashlight", wardEye, ward.Opening.center, true);
                var laundry = Named("Laundry / Laundry passage");
                var (laundryEye, _) = GateEye(map, laundry.Opening, "Laundry passage", 3.5f);
                Shoot("Laundry gate from its passage", laundryEye, laundry.Opening.center);
                var sump = Named("Pump passage / Sump");
                var loot = root.Find("Things").Cast<Transform>().Where(t => t.name == "Item" || t.name == "Stun gun spot")
                    .OrderBy(t => Vector3.Distance(t.position, sump.Opening.center)).First();
                var (sumpEye, _) = GateEye(map, sump.Opening, "Pump passage", 2.5f);
                Shoot("locked Sump, item behind", sumpEye, loot.position);
                var bent = Named("Boiler Plant / Pipe passage");
                var (bentEye, bentNormal) = GateEye(map, bent.Opening, "Pipe passage", 3f);
                bent.Bend(2);
                // From the side, so the bars bowed out of the gate's plane show.
                var aside = Vector3.Cross(bentNormal, Vector3.up);
                var sideEye = new[] { 1.4f, -1.4f, 0.9f, -0.9f }.Select(t => new Vector3(bent.Opening.center.x, 0, bent.Opening.center.z) + bentNormal * 1.8f + aside * t + Vector3.up * Eye)
                    .FirstOrDefault(e => map.IsFree(FloorOneMap.CellAt(e)));
                Shoot("locked, punched twice by the monster", sideEye == default ? bentEye : sideEye, bent.Opening.center + Vector3.down * 0.2f);
                bent.Break();
                Shoot("broken", bentEye, bent.Opening.center);
                bent.Reset();
                var counter = map.solids.First(b => !b.full && Mathf.Abs(b.h - 1.1f) < 0.001f && map.RoomAt(FloorOneMap.CellAt(new Vector3(b.r[0] + 0.25f, 0, b.r[1] + 0.25f)))?.n == "Security");
                var counterMiddle = new Vector3((counter.r[0] + counter.r[2]) / 2, 0, (counter.r[1] + counter.r[3]) / 2);
                var behind = map.PlacesBesideGates().Select(FloorOneMap.Centre).Where(c => map.RoomAt(FloorOneMap.CellAt(c))?.n == "Security" &&
                    c.z < counter.r[1] - 0.4f && c.z > counter.r[1] - 1.2f && c.x > counter.r[0] && c.x < counter.r[2])
                    .OrderBy(c => Mathf.Abs(c.x - counterMiddle.x)).First();
                Shoot("crouched behind the 1.1 m counter", behind + Vector3.up * FloorDraftWalker.CrouchEye, behind + Vector3.up * FloorDraftWalker.CrouchEye + Vector3.forward * 5);
                flashlight.enabled = false;
                Sheet(gateShots, "gates.jpg");
                Sheet(raised, "raised.jpg");
                Sheet(objects, "low-objects.jpg");
                if (problems.Count > 0) throw new InvalidOperationException("New Floor 1 views: " + string.Join("; ", problems));
                Debug.Log($"[BPVP-FLOOR1-VIEWS] PASS pictures={tiles.Count + 1} areas={names.Count} folder={Folder}");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncCompilation;
                foreach (var lamp in lamps) if (lamp != null) lamp.enabled = true;
                Object.DestroyImmediate(cameraObject);
            }
        }

        private static void Sheet(List<(string name, Texture2D image)> shots, string name)
        {
            if (shots.Count == 0) return;
            int rows = (shots.Count + Columns - 1) / Columns;
            var joined = new Texture2D(Width * Columns, Height * rows, TextureFormat.RGB24, false);
            joined.SetPixels32(Enumerable.Repeat(new Color32(20, 20, 20, 255), joined.width * joined.height).ToArray());
            for (int i = 0; i < shots.Count; i++)
                joined.SetPixels(i % Columns * Width, (rows - 1 - i / Columns) * Height, Width, Height, shots[i].image.GetPixels());
            joined.Apply();
            string file = Path.Combine(Folder, name);
            Save(joined, file);
            Debug.Log($"[BPVP-FLOOR1-VIEWS] {file}: " + string.Join(" | ", shots.Select(p => p.name)));
            foreach (var shot in shots) Object.DestroyImmediate(shot.image);
        }

        // Up to two views per raised room: from 4 to 7 m inside, at eye height, toward the top of an opening into a lower
        // ceiling, so the picture shows the room's ceiling edge and the wall closed above the opening.
        private static IEnumerable<(Vector3 eye, Vector3 target)> OpeningViews(FloorOneMap map, string room)
        {
            var openings = map.CarvedCells.Where(c => map.IsFree(c) && map.RoomAt(c).n == room)
                .SelectMany(c => FloorOneMap.Sides.Where(s => map.IsFree(c + s) && map.Ceiling(c + s) < map.Ceiling(c) - 0.001f).Select(s => (c, s)))
                .OrderBy(o => o.c.x).ThenBy(o => o.c.y).ToList();
            var used = new List<Vector3>();
            foreach (var (c, s) in openings)
            {
                var border = FloorOneMap.Centre(c) + new Vector3(s.x, 0, s.y) * FloorOneMap.Cell / 2;
                if (used.Any(u => Vector3.Distance(u, border) < 6)) continue;
                var target = border + Vector3.up * (map.Ceiling(c + s) + 0.4f);
                var eye = map.BodyPlaces().Where(b => map.RoomAt(b).n == room).Select(b => FloorOneMap.Centre(b) + Vector3.up * Eye)
                    .Where(e => { float d = Vector2.Distance(new Vector2(e.x, e.z), new Vector2(border.x, border.z)); return d > 4 && d < 7 && Vector3.Dot(e - border, new Vector3(s.x, 0, s.y)) < -2; })
                    .Where(e => !Physics.Linecast(e, border + Vector3.up * Eye))
                    .OrderBy(e => Mathf.Abs(Vector3.Dot((e - border).normalized, -new Vector3(s.x, 0, s.y)) - 1)).FirstOrDefault();
                if (eye == default) continue;
                used.Add(border);
                yield return (eye, target);
                if (used.Count == 2) yield break;
            }
        }

        // An eye on the given room's side of an opening, straight out from its middle, as far as the floor allows up to this distance.
        private static (Vector3 eye, Vector3 normal) GateEye(FloorOneMap map, Bounds opening, string room, float distance)
        {
            var centre = new Vector3(opening.center.x, 0, opening.center.z);
            var normal = opening.size.x < opening.size.z ? Vector3.right : Vector3.forward;
            if (map.RoomAt(FloorOneMap.CellAt(centre + normal * 1f))?.n != room) normal = -normal;
            for (float d = distance; d > 0.9f; d -= 0.25f)
            {
                var at = centre + normal * d;
                if (map.IsFree(FloorOneMap.CellAt(at))) return (at + Vector3.up * Eye, normal);
            }
            return (centre + normal + Vector3.up * Eye, normal);
        }

        // A low object from 3 to 5 m at eye height, looking at its middle.
        private static (Vector3 eye, Vector3 target) ObjectView(FloorOneMap map, FloorOneMap.Block b)
        {
            var target = new Vector3((b.r[0] + b.r[2]) / 2, b.h / 2, (b.r[1] + b.r[3]) / 2);
            var room = map.RoomAt(FloorOneMap.CellAt(target))?.n;
            var eye = map.BodyPlaces().Where(c => map.RoomAt(c).n == room).Select(c => FloorOneMap.Centre(c) + Vector3.up * Eye)
                .Where(e => { float d = Vector2.Distance(new Vector2(e.x, e.z), new Vector2(target.x, target.z)); return d > 3 && d < 5.5f; })
                .Where(e => !Physics.Linecast(e, target + Vector3.up * (b.h / 2 + 0.05f)))
                .OrderBy(e => Mathf.Abs(Vector2.Distance(new Vector2(e.x, e.z), new Vector2(target.x, target.z)) - 4)).FirstOrDefault();
            return (eye == default ? target + new Vector3(0, Eye, -4) : eye, target);
        }

        // The game's flashlight: spot, range 18, intensity 60, 50 and 30 degrees, soft shadows, at eye + (0.18, -0.12, 0.5).
        internal static Light Flashlight(Transform eye)
        {
            var light = new GameObject("Flashlight").AddComponent<Light>();
            light.transform.SetParent(eye, false);
            light.transform.localPosition = new Vector3(0.18f, -0.12f, 0.5f);
            light.type = LightType.Spot; light.color = new Color(1f, 0.96f, 0.86f);
            light.range = 18; light.intensity = 60; light.spotAngle = 50; light.innerSpotAngle = 30;
            light.shadows = LightShadows.Soft; light.shadowStrength = 1; light.renderMode = LightRenderMode.ForcePixel;
            light.enabled = false;
            return light;
        }

        // The body place of the room with the longest free view inside the room at eye height, and that direction (16 directions).
        internal static (Vector3 eye, Vector3 look) LongestView(FloorOneMap map, string room)
        {
            var places = map.BodyPlaces().Where(c => map.RoomAt(c).n == room).ToList();
            if (places.Count == 0)
            {
                var middle = map.Middle(room);
                places.Add(FloorOneMap.CellAt(middle));
            }
            float best = -1; Vector3 eye = default, look = Vector3.forward;
            foreach (var c in places)
            {
                var at = FloorOneMap.Centre(c) + Vector3.up * Eye;
                for (int d = 0; d < 16; d++)
                {
                    var direction = Quaternion.Euler(0, d * 22.5f, 0) * Vector3.forward;
                    float length = Physics.Raycast(at, direction, out var hit, 80) ? hit.distance : 80;
                    // Only the part of the view that stays in this area counts: a dark area is judged by itself, not by a lit
                    // passage beyond its door.
                    for (float t = 0.25f; t < length; t += 0.25f)
                        if (map.RoomAt(FloorOneMap.CellAt(at + direction * t))?.n != room) { length = t; break; }
                    if (length > best + 0.01f) { best = length; eye = at; look = direction; }
                }
            }
            return (eye, Quaternion.AngleAxis(6, Vector3.Cross(look, Vector3.up)) * look);
        }

        // An eye place a few metres from a landmark with a clear view of it: down the road for the road kinds, else the body
        // place of its room nearest to 4 m away.
        private static (Vector3 eye, Vector3 target) LandmarkView(FloorOneMap map, Transform root, FloorOneMap.Spot spot)
        {
            var at = new Vector3(spot.at[0], 0, spot.at[1]);
            var built = root.Find("Landmarks").Cast<Transform>().First(t => t.name == spot.n && (t.position - at).sqrMagnitude < 0.0001f);
            var parts = built.GetComponentsInChildren<Renderer>();
            var target = parts.Length > 0 ? parts.Select(r => r.bounds.center).Aggregate((a, b) => a + b) / parts.Length : at + Vector3.up * 2;
            bool Clear(Vector3 eye) => map.IsFree(FloorOneMap.CellAt(eye)) && !Physics.Linecast(eye, target);
            var candidates = new List<Vector3>();
            if (FloorOneMap.IsRoadLandmark(spot.n))
            {
                var (side, distance) = map.NearestWall(at);
                var inward = -new Vector3(side.x, 0, side.y);
                var along = new Vector3(Mathf.Abs(side.y), 0, Mathf.Abs(side.x));
                float across = Mathf.Min(map.FreeRun(at, -side) - 0.5f, 1.8f);
                foreach (float t in new[] { 3f, -3f, 2.5f, -2.5f, 2f, -2f, 1.5f, -1.5f, 0f })
                    candidates.Add(at + along * t + inward * across + Vector3.up * Eye);
            }
            else
            {
                var room = map.RoomAt(FloorOneMap.CellAt(at))?.n;
                candidates.AddRange(map.BodyPlaces().Where(c => map.RoomAt(c).n == room).Select(c => FloorOneMap.Centre(c) + Vector3.up * Eye)
                    .Where(p => { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(at.x, at.z)); return d > 2.5f && d < 6f; })
                    .OrderBy(p => Mathf.Abs(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(at.x, at.z)) - 4f)));
            }
            var eyePlace = candidates.FirstOrDefault(Clear);
            if (eyePlace == default) eyePlace = candidates.Count > 0 ? candidates[0] : at + new Vector3(0, Eye, -3);
            return (eyePlace, target);
        }

        internal static Texture2D Render(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var previous = RenderTexture.active;
            try
            {
                camera.aspect = (float)width / height;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                return image;
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
            }
        }

        internal static void Save(Texture2D image, string path)
        {
            File.WriteAllBytes(path, image.EncodeToJPG(88));
            Object.DestroyImmediate(image);
        }

        // Mean luma, 0 to 1, of the stored picture.
        internal static float Brightness(Texture2D image)
        {
            double sum = 0;
            var pixels = image.GetPixels32();
            foreach (var p in pixels) sum += 0.2126 * p.r + 0.7152 * p.g + 0.0722 * p.b;
            return (float)(sum / pixels.Length / 255);
        }
    }
}
