using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Builds the new Floor 1 test floor from the drawing into a new, unsaved scene (Docs/FloorOneBuildPlan.md). Invisible
    // 0.42 m walls give the collision; visible surfaces lie on the drawn lines and glow with the light of their area, so a
    // lit room never shines into a dark one. Meshes and materials live only in memory; nothing is saved under Assets/.
    internal static partial class FloorOneDraft
    {
        internal const string RootName = "New Floor 1 test";
        internal static Func<bool> MayLeaveScene = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo;
        internal static string Drawing = FloorOneMap.DrawingPath;

        internal static readonly Color Ambient = new Color(0.14f, 0.14f, 0.17f);
        // Emission from each material's own texture in a lit area; the bright hall gets Bright times as much, a dark area none.
        internal static float FloorGlow = 0.38f, NorthSouthGlow = 0.34f, EastWestGlow = 0.25f, CeilingGlow = 0.12f, Bright = 1.5f;
        private const float UvMetres = 3.2f, ThingSize = 0.25f;
        private const string Materials = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth/";

        private static Mesh box;

        [MenuItem("BackroomsPvP/Level/Open New Floor 1 Test")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // All before anything changes: a broken drawing leaves the open scene alone.
            var map = FloorOneMap.Load(Drawing);
            foreach (string name in new[] { "Start", "Monster start", "Station 1", "Station 2", "Station 3" }) map.Middle(name);
            ChaseNumbers();
            // The test floor itself is never worth saving, so opening it again does not ask.
            bool testFloorOpen = string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && GameObject.Find(RootName) != null;
            if (!testFloorOpen && !MayLeaveScene()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddWalker(map, Build(map));
            Debug.Log("[BPVP-FLOOR1] Built the new Floor 1 test floor from " + Drawing + ". Press Play to walk; it is not saved.");
        }

        // Which pieces a build gets (Docs/NewFloorPlan.md, step 1a). The test floor walks alone with its card doors, working
        // gates, marks, things and puzzle. The game gets the shell that the game's own objects go into later, with all 26
        // gates and the gate keys in one FloorGateSet.
        internal enum Shell { TestFloor, Game }
        internal const string GameRootName = "New Floor 1";

        internal static Transform Build(FloorOneMap map)
        {
            ApplyTestLight();
            return BuildShell(map, Shell.TestFloor);
        }

        // The test floor's light: only the ambient light, no fog, sun or reflections. A shell never touches it.
        internal static void ApplyTestLight()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 0;
        }

        internal static Transform BuildShell(FloorOneMap map, Shell shell)
        {
            bool test = shell == Shell.TestFloor;
            var root = new GameObject(test ? RootName : GameRootName).transform;
            Transform Part(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }
            var floor = Part("Floor"); var walls = Part("Walls"); var blocks = Part("Blocks"); var surfaces = Part("Surfaces");
            var ceilings = Part("Ceilings"); var cardDoors = test ? Part("Card doors") : null; var marks = test ? Part("Marks") : null;
            var things = test ? Part("Things") : null;
            var signs = Part("Signs"); var landmarks = Part("Landmarks"); var gates = Part("Gates"); var doorways = Part("Doorways"); var stops = Part("Ceiling stops");
            box = UnitBox();
            var looks = new Dictionary<string, Look>();
            Look LookOf(FloorOneMap.Room room)
            {
                string key = FloorOneMap.LookOf(room);
                if (!looks.TryGetValue(key, out var look)) looks[key] = look = new Look(room);
                return look;
            }

            // Collision: one floor box with its top at y 0, the walls, the blocks.
            var carved = map.CarvedCells.ToList();
            var min = new Vector2(carved.Min(c => c.x), carved.Min(c => c.y)) * FloorOneMap.Cell - Vector2.one * 2;
            var max = new Vector2(carved.Max(c => c.x) + 1, carved.Max(c => c.y) + 1) * FloorOneMap.Cell + Vector2.one * 2;
            var floorCollider = floor.gameObject.AddComponent<BoxCollider>();
            floorCollider.center = new Vector3((min.x + max.x) / 2, -0.5f, (min.y + max.y) / 2);
            floorCollider.size = new Vector3(max.x - min.x, 1, max.y - min.y);
            int n = 0;
            foreach (var w in map.Walls()) Collider(walls, "Wall " + n++, w, 0, map.WallTop(w));
            n = 0;
            foreach (var b in map.solids)
            {
                var r = Rect.MinMaxRect(b.r[0], b.r[1], b.r[2], b.r[3]);
                Collider(blocks, (b.full ? "Pillar " : "Block ") + n++, r, 0, map.Top(b));
            }
            n = 0;
            foreach (var b in map.mesh)
            {
                var r = Rect.MinMaxRect(b.r[0], b.r[1], b.r[2], b.r[3]);
                var piece = Collider(blocks, "Mesh piece " + n++, r, 0, map.Top(b));
                var look = LookOf(map.RoomAt(FloorOneMap.CellAt(new Vector3(r.center.x, 0, r.center.y))));
                Show(piece, "Bars", Grate(r, map.Top(b)), look.Ceiling).transform.position = Vector3.zero;
            }

            // Surfaces: per look one mesh with the floor, the walls facing north or south (and block tops) and the walls facing
            // east or west; the ceiling of each look is its own object on the roof layer.
            var parts = new Dictionary<Look, (MeshParts surface, MeshParts ceiling)>();
            (MeshParts surface, MeshParts ceiling) PartsOf(Look look)
            {
                if (!parts.TryGetValue(look, out var p)) parts[look] = p = (new MeshParts(3), new MeshParts(1));
                return p;
            }
            foreach (var strip in Strips(map))
            {
                var p = PartsOf(LookOf(strip.room));
                float x0 = strip.from * FloorOneMap.Cell, x1 = strip.to * FloorOneMap.Cell, z0 = strip.row * FloorOneMap.Cell, z1 = z0 + FloorOneMap.Cell;
                p.surface.Flat(0, x0, z0, x1, z1, 0, Vector3.up);
                p.ceiling.Flat(0, x0, z0, x1, z1, strip.room.h, Vector3.down);
            }
            foreach (var face in map.Faces())
                PartsOf(LookOf(face.Look)).surface.Upright(face.Normal.z != 0 ? 1 : 2, face.From, face.To, face.Height, face.Normal);
            // Block tops at their own height; pillars get one at the ceiling too, seen only from above (the picture without ceilings).
            foreach (var b in map.solids)
            {
                var room = map.RoomAt(FloorOneMap.CellAt(new Vector3(b.r[0] + 0.25f, 0, b.r[1] + 0.25f)));
                PartsOf(LookOf(room)).surface.Flat(1, b.r[0], b.r[1], b.r[2], b.r[3], map.Top(b), Vector3.up);
            }
            foreach (var pair in parts.OrderBy(p => p.Key.Name))
            {
                Show(surfaces, "Surface " + pair.Key.Name, pair.Value.surface.ToMesh("Surface " + pair.Key.Name), pair.Key.Floor, pair.Key.NorthSouth, pair.Key.EastWest);
                var ceiling = Show(ceilings, "Ceiling " + pair.Key.Name, pair.Value.ceiling.ToMesh("Ceiling " + pair.Key.Name), pair.Key.Ceiling);
                ceiling.layer = PrototypeLevelLayout.RoofLayer;
            }

            bool Dark(Vector3 at) => map.RoomAt(FloorOneMap.CellAt(at))?.light == "dark";
            foreach (var door in test ? map.doors : new FloorOneMap.Door[0])
            {
                var r = Rect.MinMaxRect(door.r[0], door.r[1], door.r[2], door.r[3]);
                var at = new Vector3(r.center.x, 0, r.center.y);
                if (door.k == "card")
                {
                    // Up to the (highest) ceiling over the doorway.
                    float top = FloorOneMap.Cells(door.r).Max(c => map.Ceiling(c));
                    var d = Collider(cardDoors, door.n, r, 0, top);
                    var panel = Show(d, "Panel", box, Plain("Card door", new Color(0.95f, 0.78f, 0.1f), Dark(at) ? 0 : 0.35f));
                    panel.transform.localScale = new Vector3(r.width, top, r.height);
                }
                else Mark(marks, door.n, r, LowestCeiling(map, door.r) - 0.1f, Plain("Shifting wall mark", new Color(0.15f, 0.4f, 1f), 1.2f));
            }
            // Iron-bar gates across the openings, closed; the walker lifts, pulls down and breaks them (FloorDraftWalker.Gate).
            // Each face of the wall piece wears the walls of the side it faces (the walls beside the opening on that side); its
            // underside wears the opening's own walls, like the plain wall sides of the opening.
            Look SideLook(float[] r, float s)
            {
                bool alongX = FloorOneMap.AlongX(r);
                var across = (alongX ? Vector3.forward : Vector3.right) * s; var along = alongX ? Vector3.right : Vector3.forward;
                float a0 = alongX ? r[0] : r[1], a1 = alongX ? r[2] : r[3];
                var mid = new Vector3((r[0] + r[2]) / 2, 0, (r[1] + r[3]) / 2);
                // The cells just beside the opening's ends on that side (their walls go on in the piece's plane), then the one
                // straight across (a road or niche as wide as the opening, its walls meeting the piece square).
                var at = new[] { mid + along * (a0 - Vector3.Dot(mid, along) - FloorOneMap.Cell / 2), mid + along * (a1 - Vector3.Dot(mid, along) + FloorOneMap.Cell / 2), mid }
                    .Select(p => FloorOneMap.CellAt(p + across * FloorOneMap.Cell)).Where(c => map.IsCarved(c) && !map.IsFull(c)).DefaultIfEmpty(FloorOneMap.CellAt(mid)).First();
                return LookOf(map.RoomAt(at));
            }
            (Look plus, Look minus, Look under) PieceLooks(float[] r) => (SideLook(r, 1), SideLook(r, -1), LookOf(map.RoomAt(FloorOneMap.CellAt(Mid(r)))));
            Vector3 Mid(float[] r) => new Vector3((r[0] + r[2]) / 2, 0, (r[1] + r[3]) / 2);
            // In the game the locked gates come last, so the others keep the numbers they had before there were locks.
            var working = new List<FloorGateSet.Gate>();
            foreach (var bar in test ? map.bars : map.bars.OrderBy(b => b.locked).ToArray())
                if (test) BuildGate(map, gates, bar, PieceLooks(bar.r), Dark(Mid(bar.r)));
                else working.Add(BuildWorkingGate(map, gates, bar, PieceLooks(bar.r), Dark(Mid(bar.r))));
            if (!test)
            {
                var set = gates.gameObject.AddComponent<FloorGateSet>();
                set.Gates = working.ToArray();
                BuildGateKeys(map, gates, set);
            }
            // Open doorways (Bora 2026-12-19): only the wall piece above 2.4 m, no frame; the sides of the opening are plain wall.
            foreach (var doorway in map.doorways) BuildOpening(map, doorways, doorway.n, doorway.r, PieceLooks(doorway.r), Dark(Mid(doorway.r)), false);
            // The game has no card doors (decision 130). Their drawn openings are plain doorways there, like the open doorways:
            // only the wall piece above 2.4 m, no frame and no side pieces.
            if (!test)
            {
                foreach (var door in map.doors.Where(d => d.k == "card"))
                    BuildOpening(map, doorways, door.n, door.r, PieceLooks(door.r), Dark(Mid(door.r)), false);
                // The game's cameras hang on steel wall brackets: a plate on the wall, an arm to above the eye and a short drop
                // to the camera. The bracket stands at the wall point and looks into the room. No collider: nobody reaches it.
                var brackets = Part(CameraBrackets);
                foreach (var cam in map.cameras)
                {
                    var (wall, into, _, _, _) = map.Mount(cam);
                    var steel = GateMaterial("Gate frame", new Color(0.13f, 0.13f, 0.14f), 0.4f, Dark(new Vector3(cam.at[0], 0, cam.at[1])));
                    var bracket = new GameObject(CameraBracket + cam.n).transform;
                    bracket.SetParent(brackets, false);
                    bracket.SetPositionAndRotation(wall, Quaternion.LookRotation(into));
                    void Piece(string name, Vector3 at, Vector3 size)
                    {
                        var piece = Show(bracket, name, box, steel);
                        piece.transform.localPosition = at; piece.transform.localScale = size;
                    }
                    Piece("Plate", new Vector3(0, BracketRise, 0.015f), new Vector3(0.2f, 0.2f, 0.03f));
                    Piece("Arm", new Vector3(0, BracketRise, FloorOneMap.CameraReach / 2), new Vector3(0.05f, 0.05f, FloorOneMap.CameraReach));
                    Piece("Drop", new Vector3(0, BracketRise / 2 + 0.03f, FloorOneMap.CameraReach - 0.025f), new Vector3(0.05f, BracketRise - 0.06f, 0.05f));
                }
            }
            // Ceilings stop a jumping body: boxes 0.5 m thick on every ceiling, on the Ignore Raycast layer like the gates, so
            // they stop bodies and no view test.
            n = 0;
            foreach (var (r, h) in CeilingRects(map))
            {
                var stop = Collider(stops, "Ceiling stop " + n++, r, h, h + 0.5f);
                stop.layer = BodyOnlyLayer;
            }
            foreach (var gate in test ? map.gates : new FloorOneMap.Gate[0])
                Mark(marks, "Later gate: " + gate.n, Rect.MinMaxRect(gate.r[0], gate.r[1], gate.r[2], gate.r[3]), LowestCeiling(map, gate.r) - 0.1f,
                    Plain("Gate mark", new Color(1f, 0.3f, 0.7f), 1.2f));

            var thingLooks = new Dictionary<string, Material>();
            foreach (var spot in test ? map.items : new FloorOneMap.Spot[0])
            {
                var at = new Vector3(spot.at[0], 0, spot.at[1]);
                var colour = spot.n == "Item" ? new Color(1f, 0.45f, 0.08f) : spot.n == "Stun gun spot" ? Color.white : spot.n == "Key" ? new Color(0.05f, 0.8f, 0.7f) :
                    spot.n == "Card spot" ? new Color(1f, 0.85f, 0.1f) : new Color(0.15f, 0.4f, 1f);
                string key = spot.n + (Dark(at) ? " dark" : "");
                if (!thingLooks.TryGetValue(key, out var material)) thingLooks[key] = material = Plain(key, colour, Dark(at) ? 0 : 0.6f);
                var thing = Show(things, spot.n, box, material);
                thing.transform.SetPositionAndRotation(at + Vector3.up * ThingSize / 2, Quaternion.identity);
                thing.transform.localScale = Vector3.one * ThingSize;
                if (spot.n == "Key") { thing.transform.position = at + Vector3.up * 0.04f; thing.transform.localScale = new Vector3(0.3f, 0.08f, 0.14f); }
                if (spot.n != "Item" && spot.n != "Stun gun spot" && spot.n != "Card spot" && spot.n != "Key")
                    Label(signs, spot.n + " label", spot.n, at + Vector3.up * 0.7f, 0.2f, Plain("Label", Color.white, Dark(at) ? 0 : 0.8f));
            }
            for (int i = 1; i <= 3; i++)
                // On the block in the middle, so that it hides nothing that hangs there.
                Label(signs, "Station " + i, i.ToString(), BlockIn(map, "Station " + i) + Vector3.up * 3f, 0.9f,
                    Plain("Sign", new Color(0.95f, 0.95f, 0.9f), 0.8f));
            BuildLandmarks(map, landmarks, at => LookOf(map.RoomAt(FloorOneMap.CellAt(at))));
            if (test) BuildPuzzle(map, Part("Puzzle")); else { BuildGamePuzzle(map, Part("Puzzle")); BuildFinds(map, Part("Finds")); }
            return root;
        }

        // The gates of a built floor in the drawing's order, as the walker uses them.
        internal static FloorDraftWalker.Gate[] Gates(FloorOneMap map, Transform root)
        {
            var part = root.Find("Gates");
            if (part == null) return new FloorDraftWalker.Gate[0];
            var list = new List<FloorDraftWalker.Gate>();
            for (int i = 0; i < Mathf.Min(part.childCount, map.bars.Length); i++) list.Add(GateOf(map.bars[i], part.GetChild(i)));
            return list.ToArray();
        }

        private static FloorDraftWalker.Gate GateOf(FloorOneMap.Bar b, Transform t)
        {
            var bars = t.Find("Bars");
            var g = new FloorDraftWalker.Gate
            {
                Name = b.n, LockedAtStart = b.locked, Bars = bars, Bent = t.Find("Bent"), Locks = bars != null ? bars.Find("Locks") : null,
                Bends = bars == null ? new Transform[0] : Enumerable.Range(1, FloorDraftWalker.BreakJolts).Select(k => bars.Find("Bend " + k)).Where(x => x != null).ToArray(),
                Opening = new Bounds(new Vector3((b.r[0] + b.r[2]) / 2, FloorDraftWalker.GateHeight / 2, (b.r[1] + b.r[3]) / 2),
                    new Vector3(b.r[2] - b.r[0], FloorDraftWalker.GateHeight, b.r[3] - b.r[1])),
            };
            if (g.Bars != null && g.Bent != null && g.Locks != null && g.Bends.Length == FloorDraftWalker.BreakJolts) g.Reset();
            return g;
        }

        // A gate across a free stretch of floor, built like the drawn ones, for the checks only (the drawing has no 3 m gate).
        // The caller adds it to the walker's gates and destroys it afterwards.
        internal static FloorDraftWalker.Gate TestGate(FloorOneMap map, Transform parent, string name, float[] rect)
        {
            if (box == null) box = UnitBox();
            var bar = new FloorOneMap.Bar { n = name, r = rect, locked = false };
            var at = new Vector3((rect[0] + rect[2]) / 2, 0, (rect[1] + rect[3]) / 2);
            var room = map.RoomAt(FloorOneMap.CellAt(at));
            var look = new Look(room);
            BuildGate(map, parent, bar, (look, look, look), room?.light == "dark");
            return GateOf(bar, parent.GetChild(parent.childCount - 1));
        }

        // Body stops (gate bars, wall pieces, ceilings) are on the Ignore Raycast layer: bodies collide with them, default rays
        // and views pass.
        internal const int BodyOnlyLayer = 2;
        private const float BarThick = GateRules.BarThickness, BarGap = 0.12f;

        // One gate across an opening: local x along its width, z across. The frame and wall piece (BuildFrame), the bars (2.4 m,
        // 3 cm, about 12 cm apart, two cross bars) with one collider each, a lock box on both sides when locked, the bars bent a
        // little more at each of the monster's jolts (hidden, inside Bars so they lift with it) and the bent bars of a broken gate.
        private static void BuildGate(FloorOneMap map, Transform parent, FloorOneMap.Bar bar, (Look plus, Look minus, Look under) looks, bool dark)
        {
            var gate = BuildOpening(map, parent, bar.n, bar.r, looks, dark, true);
            float width = FloorOneMap.AlongX(bar.r) ? bar.r[2] - bar.r[0] : bar.r[3] - bar.r[1], h = FloorDraftWalker.GateHeight;
            var iron = GateMaterial("Iron bars", new Color(0.24f, 0.24f, 0.25f), 0.55f, dark);
            var brass = GateMaterial("Lock box", new Color(0.62f, 0.12f, 0.07f), 0.9f, dark);
            var bars = Show(gate, "Bars", Bars(width, 0), iron);
            bars.layer = BodyOnlyLayer;
            int count = Mathf.RoundToInt(width / BarGap);
            for (int i = 0; i < count; i++)
            {
                var c = bars.AddComponent<BoxCollider>();
                c.center = new Vector3(-width / 2 + (i + 0.5f) * width / count, h / 2, 0); c.size = new Vector3(BarThick, h, BarThick);
            }
            // The cross bars have no collider: a body must not step or stand on the bottom one (0.25 m, under the 0.3 m step).
            var locks = new GameObject("Locks").transform; locks.SetParent(bars.transform, false);
            foreach (float s in new[] { -1f, 1f })
            {
                var lockBox = Show(locks, "Lock box", box, brass);
                lockBox.transform.localPosition = new Vector3(width / 2 - 0.3f, 1.1f, s * 0.055f);
                lockBox.transform.localScale = new Vector3(0.14f, 0.18f, 0.06f);
            }
            locks.gameObject.SetActive(bar.locked);
            for (int k = 1; k <= FloorDraftWalker.BreakJolts; k++)
            {
                var bend = Show(bars.transform, "Bend " + k, Bars(width, (float)k / (FloorDraftWalker.BreakJolts + 1)), iron);
                bend.layer = BodyOnlyLayer;
                bend.SetActive(false);
            }
            var bent = Show(gate, "Bent", Bars(width, 1), iron);
            bent.SetActive(false);
        }

        // The game's gate: the frame and wall piece, the bars as a picture, and beside them what stops: one collider per bar for
        // bodies, on the Ignore Raycast layer, and one box across the opening on the default layer, so nothing reaches between
        // closed bars (decision 131). The host lifts the stops, each computer the picture. A locked gate also has a lock box on
        // both sides, which falls off when it opens, and the pictures of its bent and broken bars. The answer is the gate as the
        // floor's gate set lists it.
        private static FloorGateSet.Gate BuildWorkingGate(FloorOneMap map, Transform parent, FloorOneMap.Bar bar, (Look plus, Look minus, Look under) looks, bool dark)
        {
            var gate = BuildOpening(map, parent, bar.n, bar.r, looks, dark, true);
            float width = FloorOneMap.AlongX(bar.r) ? bar.r[2] - bar.r[0] : bar.r[3] - bar.r[1], h = GateRules.Height;
            var iron = GateMaterial("Iron bars", new Color(0.24f, 0.24f, 0.25f), 0.55f, dark);
            var bars = Show(gate, "Bars", Bars(width, 0), iron);
            var stops = new GameObject("Stops");
            stops.transform.SetParent(gate, false);
            stops.layer = BodyOnlyLayer;
            int count = Mathf.RoundToInt(width / BarGap);
            for (int i = 0; i < count; i++)
            {
                var c = stops.AddComponent<BoxCollider>();
                c.center = new Vector3(-width / 2 + (i + 0.5f) * width / count, h / 2, 0); c.size = new Vector3(BarThick, h, BarThick);
            }
            var blocker = new GameObject("Blocker");
            blocker.transform.SetParent(stops.transform, false);
            var across = blocker.AddComponent<BoxCollider>();
            across.center = new Vector3(0, h / 2, 0); across.size = new Vector3(width, h, 0.1f);
            var listed = new FloorGateSet.Gate
            {
                Name = bar.n, Bars = bars.transform, Stops = stops.transform, Locked = bar.locked, Bends = new Transform[0],
                Centre = new Vector3((bar.r[0] + bar.r[2]) / 2, h / 2, (bar.r[1] + bar.r[3]) / 2), Size = new Vector3(bar.r[2] - bar.r[0], h, bar.r[3] - bar.r[1]),
            };
            if (!bar.locked) return listed;
            listed.Bends = Enumerable.Range(1, GateRules.Punches)
                .Select(k => Hidden(Show(bars.transform, "Bend " + k, Bars(width, (float)k / (GateRules.Punches + 1)), iron)).transform).ToArray();
            listed.Bent = Hidden(Show(gate, "Bent", Bars(width, 1), iron)).transform;
            listed.Locks = new GameObject("Locks").transform;
            listed.Locks.SetParent(gate, false);
            foreach (float s in new[] { 1f, -1f })
            {
                var box = Show(listed.Locks, s > 0 ? "Lock front" : "Lock back", LockBox(), GateMaterial("Lock box", new Color(0.62f, 0.12f, 0.07f), 0.9f, dark), GateMaterial("Keyhole", new Color(0.05f, 0.05f, 0.05f), 0, dark));
                box.transform.localPosition = new Vector3(width / 2 - FloorGateSet.LockFromEnd, FloorGateSet.LockHeight, s * 0.055f);
                box.transform.localRotation = s > 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);     // its keyhole to the player
            }
            return listed;
        }

        // The gate keys of a round, hidden until they lie somewhere, and where they may lie (decision 136): in the item places
        // that are a walk from the start, with the sector of their room. A key lies along its own z with the bit in front; its
        // origin is where the shaft goes into a lock.
        private static void BuildGateKeys(FloorOneMap map, Transform gates, FloorGateSet set)
        {
            var teal = GateMaterial("Gate key", new Color(0.05f, 0.8f, 0.7f), 0.6f, false);
            set.Keys = Enumerable.Range(0, GateRules.Keys).Select(k => Hidden(Show(gates, "Gate key " + k, KeyMesh(), teal)).transform).ToArray();
            var owner = NewFloorOneAssets.SectorOwners(map);
            set.KeySectors = map.OpenWalks().Select(w => w.walk <= NewFloorOneAssets.KeyWalk ? (byte)0 :
                (byte)owner[map.RoomAt(FloorOneMap.CellAt(new Vector3(w.spot.at[0], 0, w.spot.at[1]))).n]).ToArray();
        }

        private static Mesh LockBox() => GateMesh("Lock box", () =>
        {
            var parts = new MeshParts(2);
            parts.Box(Vector3.zero, new Vector3(0.14f, 0.18f, 0.06f));
            foreach (var (low, high, half) in new[] { (-0.035f, 0.012f, 0.008f), (0.004f, 0.036f, 0.016f) })     // the slot and the round part over it
                parts.Quad(1, new Vector3(-half, low, 0.031f), new Vector3(half, low, 0.031f), new Vector3(half, high, 0.031f), new Vector3(-half, high, 0.031f), Vector3.forward, v => Vector2.zero);
            return parts;
        });

        private static Mesh KeyMesh() => GateMesh("Gate key", () =>
        {
            var parts = new MeshParts(1);
            parts.Beam(new Vector3(0, 0, -0.11f), new Vector3(0, 0, 0.05f), 0.022f);
            parts.Box(new Vector3(0.024f, 0, 0.012f), new Vector3(0.03f, 0.014f, 0.014f)); parts.Box(new Vector3(0.029f, 0, 0.04f), new Vector3(0.04f, 0.014f, 0.016f));
            Vector3 Ring(int i) => new Vector3(Mathf.Sin(i * Mathf.PI / 4) * 0.045f, 0, -0.155f + Mathf.Cos(i * Mathf.PI / 4) * 0.045f);
            for (int i = 0; i < 8; i++) parts.Beam(Ring(i), Ring(i + 1), 0.018f);
            return parts;
        });

        // An opening: the wall piece from 2.4 m up to the highest ceiling over the opening (a body stop on the Ignore Raycast
        // layer) and, for a gate, its frame: two posts and a beam at 2.4 m. Local x along the opening's width, z across.
        private static Transform BuildOpening(FloorOneMap map, Transform parent, string name, float[] rect, (Look plus, Look minus, Look under) looks, bool dark, bool withFrame)
        {
            bool alongX = FloorOneMap.AlongX(rect);
            float width = alongX ? rect[2] - rect[0] : rect[3] - rect[1], h = FloorDraftWalker.GateHeight;
            float top = FloorOneMap.Cells(rect).Max(c => map.Ceiling(c));
            var gate = new GameObject(name).transform;
            gate.SetParent(parent, false);
            gate.SetPositionAndRotation(new Vector3((rect[0] + rect[2]) / 2, 0, (rect[1] + rect[3]) / 2), alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0));
            if (withFrame)
            {
                var steel = GateMaterial("Gate frame", new Color(0.13f, 0.13f, 0.14f), 0.4f, dark);
                var frame = new GameObject("Frame").transform; frame.SetParent(gate, false);
                foreach (float s in new[] { -1f, 1f })
                {
                    var post = Show(frame, "Post", box, steel);
                    post.transform.localPosition = new Vector3(s * (width / 2 - 0.03f), h / 2, 0);
                    post.transform.localScale = new Vector3(0.06f, h, 0.14f);
                }
                var beam = Show(frame, "Beam", box, steel);
                beam.transform.localPosition = new Vector3(0, h - 0.04f, 0);
                beam.transform.localScale = new Vector3(width, 0.08f, 0.16f);
            }

            // The wall piece in world space, as deep as the opening's row, so its two faces lie in the planes of the walls beside
            // the opening, and textured like them (Upright and Flat, as the joined surfaces), so no edge or step shows. Only the
            // faces one can see: the two sides and the underside; its ends sit against the walls, its top against the ceiling.
            var r = Rect.MinMaxRect(rect[0], rect[1], rect[2], rect[3]);
            var size = new Vector3(r.width, top - h, r.height);
            var centre = new Vector3(r.center.x, (h + top) / 2, r.center.y);
            var pieceMesh = new MeshParts(3);
            if (alongX)
            {
                pieceMesh.Upright(0, new Vector3(r.xMin, h, r.yMax), new Vector3(r.xMax, h, r.yMax), top - h, Vector3.forward);
                pieceMesh.Upright(1, new Vector3(r.xMin, h, r.yMin), new Vector3(r.xMax, h, r.yMin), top - h, Vector3.back);
            }
            else
            {
                pieceMesh.Upright(0, new Vector3(r.xMax, h, r.yMin), new Vector3(r.xMax, h, r.yMax), top - h, Vector3.right);
                pieceMesh.Upright(1, new Vector3(r.xMin, h, r.yMin), new Vector3(r.xMin, h, r.yMax), top - h, Vector3.left);
            }
            pieceMesh.Flat(2, r.xMin, r.yMin, r.xMax, r.yMax, h, Vector3.down);
            Material Wall(Look look, bool northSouth) => northSouth ? look.NorthSouth : look.EastWest;
            var piece = Show(gate, "Wall piece", pieceMesh.ToMesh("Wall piece"), Wall(looks.plus, alongX), Wall(looks.minus, alongX), Wall(looks.under, !alongX));
            piece.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var pieceStop = piece.AddComponent<BoxCollider>(); pieceStop.center = centre; pieceStop.size = size;
            piece.layer = BodyOnlyLayer;
            return gate;
        }

        // The game's camera brackets: their part of the floor, each bracket's name before its camera's, and how far the arm
        // lies above the eye.
        internal const string CameraBrackets = "Camera brackets", CameraBracket = "Camera bracket ";
        private const float BracketRise = 0.14f;
        private static readonly float[] CrossBars = { 0.25f, 2.25f };
        private static readonly Dictionary<string, Material> gateMaterials = new Dictionary<string, Material>();
        // The meshes that gates of one width share: the bars at each bend are large.
        private static readonly Dictionary<string, Mesh> gateMeshes = new Dictionary<string, Mesh>();
        private static Mesh GateMesh(string name, Func<MeshParts> build)
        {
            if (!gateMeshes.TryGetValue(name, out var mesh) || mesh == null) gateMeshes[name] = mesh = build().ToMesh(name);
            return mesh;
        }
        private static Material GateMaterial(string name, Color colour, float glow, bool dark)
        {
            string key = name + (dark ? " dark" : "");
            if (!gateMaterials.TryGetValue(key, out var material) || material == null) gateMaterials[key] = material = Plain(key, colour, dark ? 0 : glow);
            return material;
        }

        // The bars at a bend from 0 (straight) to 1 (broken open by the monster: the bars of the middle 1.1 m torn from the
        // bottom rail and pushed aside and outward, still held by the top rail; the bottom rail broken in the middle). Between,
        // after each of the monster's jolts: the middle bars bowed outward and a little apart, the bottom rail bent with them.
        private static Mesh Bars(float width, float bend) =>
            GateMesh((bend >= 1 ? "Bent bars " : bend > 0 ? "Bending bars " + bend.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " : "Bars ") +
                width.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), () => BarParts(width, bend));

        private static MeshParts BarParts(float width, float bend)
        {
            var parts = new MeshParts(1);
            float h = FloorDraftWalker.GateHeight, hole = 0.55f;
            bool broken = bend >= 1;
            int count = Mathf.RoundToInt(width / BarGap);
            for (int i = 0; i < count; i++)
            {
                float x = -width / 2 + (i + 0.5f) * width / count;
                if (bend <= 0 || Mathf.Abs(x) >= hole) { parts.Beam(new Vector3(x, 0, 0), new Vector3(x, h, 0), BarThick); continue; }
                float side = x < 0 ? -1 : 1, push = 0.3f * (1 - Mathf.Abs(x) / hole) * (0.7f + 0.3f * (i * 37 % 5) / 4f);
                Vector3 Point(float y)
                {
                    if (!broken)
                    {
                        // Bowed between the floor and the top rail, most at about 1 m.
                        float bow = Mathf.Sin(Mathf.PI * Mathf.Clamp01(y / CrossBars[1])) * bend;
                        return new Vector3(x + side * (hole + 0.05f - Mathf.Abs(x)) * 0.35f * bow, y, (push + 0.08f) * 1.2f * bow);
                    }
                    float g = y <= 1.9f ? 1 : y >= 2.35f ? 0 : (2.35f - y) / 0.45f;
                    return new Vector3(x + side * (hole + 0.05f - Mathf.Abs(x)) * 0.9f * g, y, push * g);
                }
                float[] ys = { 0.05f, 0.4f, 0.8f, 1.2f, 1.6f, 1.9f, 2.05f, 2.2f, 2.35f, h };
                for (int k = 1; k < ys.Length; k++) parts.Beam(Point(ys[k - 1]), Point(ys[k]), BarThick);
            }
            parts.Beam(new Vector3(-width / 2 + 0.01f, CrossBars[1], 0), new Vector3(width / 2 - 0.01f, CrossBars[1], 0), 0.04f);
            float railBow = 0.38f * Mathf.Sin(Mathf.PI * CrossBars[0] / CrossBars[1]) * bend;   // the bottom rail goes out with the bars
            if (!broken)
                foreach (float s in new[] { -1f, 1f })
                {
                    parts.Beam(new Vector3(s * (width / 2 - 0.01f), CrossBars[0], 0), new Vector3(s * hole, CrossBars[0], 0), 0.04f);
                    parts.Beam(new Vector3(s * hole, CrossBars[0], 0), new Vector3(0, CrossBars[0], railBow), 0.04f);
                }
            else
                foreach (float s in new[] { -1f, 1f })
                {
                    parts.Beam(new Vector3(s * (width / 2 - 0.01f), CrossBars[0], 0), new Vector3(s * (hole + 0.1f), CrossBars[0], 0), 0.04f);
                    parts.Beam(new Vector3(s * (hole + 0.1f), CrossBars[0], 0), new Vector3(s * (hole - 0.1f), CrossBars[0] + 0.12f, 0.28f), 0.04f);
                }
            return parts;
        }

        // The drawn floor's ceilings as few rectangles: cells grouped by height, grown along x, then along z.
        internal static List<(Rect r, float h)> CeilingRects(FloorOneMap map)
        {
            var result = new List<(Rect, float)>();
            foreach (var group in map.CarvedCells.GroupBy(map.Ceiling))
            {
                var left = new HashSet<Vector2Int>(group);
                foreach (var c in group.OrderBy(c => c.y).ThenBy(c => c.x))
                {
                    if (!left.Contains(c)) continue;
                    int x1 = c.x; while (left.Contains(new Vector2Int(x1 + 1, c.y))) x1++;
                    int y1 = c.y;
                    while (Enumerable.Range(c.x, x1 - c.x + 1).All(x => left.Contains(new Vector2Int(x, y1 + 1)))) y1++;
                    for (int x = c.x; x <= x1; x++) for (int y = c.y; y <= y1; y++) left.Remove(new Vector2Int(x, y));
                    result.Add((Rect.MinMaxRect(c.x * FloorOneMap.Cell, c.y * FloorOneMap.Cell, (x1 + 1) * FloorOneMap.Cell, (y1 + 1) * FloorOneMap.Cell), group.Key));
                }
            }
            return result;
        }

        // A strip hangs under the lowest ceiling over it, so it never cuts into a lower one.
        private static float LowestCeiling(FloorOneMap map, float[] r) => FloorOneMap.Cells(r).Min(c => map.Ceiling(c));

        private static ChaseTuning ChaseNumbers()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ChaseSettings>("Assets/BackroomsPvP/Settings/ChaseSettings.asset");
            if (settings == null || !settings.IsValid) throw new InvalidOperationException("New Floor 1 test: Settings/ChaseSettings.asset is missing or invalid");
            return settings.Tuning.Copy();
        }

        // The player for the test walk, beside the root: the game's body, eye, flashlight and chase numbers, at the start, looking north.
        internal static FloorDraftWalker AddWalker(FloorOneMap map, Transform root)
        {
            var body = new GameObject("New Floor 1 walker");
            body.transform.SetPositionAndRotation(map.Middle("Start"), Quaternion.identity);
            var controller = body.AddComponent<CharacterController>();
            controller.height = 2; controller.radius = 0.35f; controller.center = new Vector3(0, 1, 0);
            controller.stepOffset = 0.3f; controller.skinWidth = 0.08f;
            var eye = new GameObject("Eye") { tag = "MainCamera" };
            eye.transform.SetParent(body.transform, false);
            eye.transform.localPosition = new Vector3(0, 1.65f, 0);
            var camera = eye.AddComponent<Camera>();
            camera.fieldOfView = 75; camera.nearClipPlane = 0.05f; camera.farClipPlane = 200;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            eye.AddComponent<AudioListener>();
            var walker = body.AddComponent<FloorDraftWalker>();
            walker.Tuning = ChaseNumbers();
            walker.SurvivorStart = map.Middle("Start");
            walker.MonsterStart = map.Middle("Monster start");
            walker.Areas = map.rooms.Select(r => new FloorDraftWalker.Area { Name = r.n, Rect = Rect.MinMaxRect(r.r[0], r.r[1], r.r[2], r.r[3]) }).ToArray();
            walker.Things = root.Find("Things"); walker.CardDoors = root.Find("Card doors");
            walker.Gates = Gates(map, root);
            walker.Landmarks = root.Find("Landmarks"); walker.Signs = root.Find("Signs");
            walker.Eye = camera;
            var water = map.landmarks.FirstOrDefault(l => l.n == "dripping water");
            if (water != null) walker.DropFrom = map.Ceiling(FloorOneMap.CellAt(new Vector3(water.at[0], 0, water.at[1]))) - 0.05f;
            walker.Flashlight = FloorOneDraftViews.Flashlight(eye.transform);
            if (map.picture.Length > 0)
            {
                var picture = map.picture[0];
                walker.MapFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Drawing), picture.file));
                walker.MapPlace = new Vector3(picture.x0, picture.y0, picture.k);
            }
            walker.Puzzle = AddPuzzle(map, root, walker);
            return walker;
        }

        // Landmarks by name (FloorDraftWalker animates the tube, the red lamp, the drop and the warning lamps by these names):
        // the flickering tube (Pillar Ring), the slow red lamp, hanging cables and dripping water in their rooms, and three small
        // road kinds against the nearest wall, without light or collider: pipes, rubble and a warning lamp.
        private static void BuildLandmarks(FloorOneMap map, Transform landmarks, Func<Vector3, Look> lookAt)
        {
            roadMaterials.Clear();
            foreach (var spot in map.landmarks)
            {
                var at = new Vector3(spot.at[0], 0, spot.at[1]);
                bool dark = map.RoomAt(FloorOneMap.CellAt(at))?.light == "dark";
                float ceiling = map.Ceiling(FloorOneMap.CellAt(at));   // what hangs, hangs under the local ceiling
                var mark = new GameObject(spot.n).transform;
                mark.SetParent(landmarks, false);
                mark.position = at;
                switch (spot.n)
                {
                    case "flickering tube":
                    {
                        var tube = Show(mark, "Tube", box, Plain("Tube", new Color(0.9f, 0.95f, 1f), 2.5f));
                        tube.transform.localPosition = new Vector3(0, ceiling - 0.06f, 0);
                        tube.transform.localScale = new Vector3(1.2f, 0.05f, 0.1f);
                        PointLight(mark, Color.white, ceiling - 0.3f);
                        break;
                    }
                    case "slow red lamp":
                    {
                        var lamp = Show(mark, "Lamp", box, Plain("Red lamp", new Color(1f, 0.09f, 0.05f), 2f));
                        lamp.transform.localPosition = new Vector3(0, ceiling - 0.1f, 0);
                        lamp.transform.localScale = new Vector3(0.25f, 0.15f, 0.25f);
                        PointLight(mark, new Color(1f, 0.1f, 0.05f), ceiling - 0.3f);
                        break;
                    }
                    case "hanging cables":
                    {
                        var random = new System.Random(9);
                        var cable = Plain("Cable", new Color(0.09f, 0.09f, 0.09f), dark ? 0 : 0.2f);
                        var free = map.BodyPlaces().Select(FloorOneMap.Centre).Where(c => Vector3.Distance(c, at) < 2.2f)
                            .OrderBy(c => Vector3.Distance(c, at)).ToList();
                        for (int i = 0; i < 9 && free.Count > 0; i++)
                        {
                            var p = free[random.Next(free.Count)] + new Vector3((float)random.NextDouble() - 0.5f, 0, (float)random.NextDouble() - 0.5f) * 0.4f;
                            float end = 1.2f + (float)random.NextDouble(), from = map.Ceiling(FloorOneMap.CellAt(p));
                            var c = Show(mark, "Cable " + i, box, cable);
                            c.transform.position = new Vector3(p.x, (end + from) / 2, p.z);
                            c.transform.localScale = new Vector3(0.04f, from - end, 0.04f);
                        }
                        break;
                    }
                    case "dripping water":
                    {
                        // A darker, shiny copy of the room's own floor, so the patch is lit like the room around it.
                        var floor = lookAt(at).Floor;
                        var wet = new Material(floor) { name = "Wet patch" };
                        wet.SetColor("_BaseColor", floor.GetColor("_BaseColor") * 0.45f);
                        if (wet.IsKeywordEnabled("_EMISSION")) wet.SetColor("_EmissionColor", floor.GetColor("_EmissionColor") * 0.55f);
                        wet.SetFloat("_Smoothness", 0.95f);
                        var patch = new MeshParts(1);
                        patch.Flat(0, at.x - 1.5f, at.z - 1f, at.x + 1.5f, at.z + 1f, 0.005f, Vector3.up);
                        Show(mark, "Wet patch", patch.ToMesh("Wet patch"), wet).transform.position = Vector3.zero;
                        var drop = Show(mark, "Drop", box, Plain("Drop", new Color(0.6f, 0.7f, 0.8f), dark ? 0 : 0.8f));
                        drop.transform.localPosition = new Vector3(0, ceiling - 0.05f, 0);
                        drop.transform.localScale = new Vector3(0.03f, 0.06f, 0.03f);
                        break;
                    }
                    case "pipes": case "rubble": case "warning lamp":
                        RoadLandmark(map, mark, spot.n, at, dark, lookAt(at));
                        break;
                }
            }
        }

        // Materials of the road landmarks, made once per build and per dark or lit road.
        private static readonly Dictionary<string, Material> roadMaterials = new Dictionary<string, Material>();

        // Forgets the materials, the shared meshes and the box kept between builds, after the builds' meshes and materials were removed or saved.
        internal static void Forget() { gateMaterials.Clear(); gateMeshes.Clear(); roadMaterials.Clear(); box = null; }

        private static Material RoadMaterial(string name, Color colour, float glow, bool dark)
        {
            string key = name + (dark ? " dark" : "");
            if (!roadMaterials.TryGetValue(key, out var material) || material == null)
                roadMaterials[key] = material = Plain(key, colour, dark ? 0 : glow);
            return material;
        }

        // A small landmark in a road, against the nearest wall. Its parts are placed in world space from the wall face.
        private static void RoadLandmark(FloorOneMap map, Transform mark, string kind, Vector3 at, bool dark, Look look)
        {
            var (side, distance) = map.NearestWall(at);
            var outward = new Vector3(side.x, 0, side.y);            // toward the wall
            var along = new Vector3(Mathf.Abs(side.y), 0, Mathf.Abs(side.x));
            var face = at + outward * distance;                       // on the wall face, at floor height
            var turn = Quaternion.LookRotation(-outward);              // local z points into the road, x along the wall
            // How far the same wall face runs on each side of the spot, up to 1.5 m.
            float Run(float sign)
            {
                float t = 0;
                while (t < 1.5f - 0.001f)
                {
                    var q = at + along * sign * (t + 0.25f);
                    if (!map.IsFree(FloorOneMap.CellAt(q)) || Mathf.Abs(map.FreeRun(q, side) - distance) > 0.01f) break;
                    t += 0.25f;
                }
                return t;
            }
            float lo = -Run(-1), hi = Run(1);
            var random = new System.Random(Mathf.RoundToInt(at.x * 4) * 7919 + Mathf.RoundToInt(at.z * 4));
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            GameObject Part(string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
            {
                var go = Show(mark, name, mesh, material);
                go.transform.SetPositionAndRotation(position, rotation);
                go.transform.localScale = scale;
                return go;
            }
            switch (kind)
            {
                case "pipes":
                {
                    var pipeMetal = RoadMaterial("Pipe", new Color(0.46f, 0.47f, 0.48f), 0.3f, dark);
                    var rustMetal = RoadMaterial("Rusty pipe", new Color(0.5f, 0.3f, 0.18f), 0.3f, dark);
                    var bracketMetal = RoadMaterial("Pipe bracket", new Color(0.16f, 0.16f, 0.17f), 0.15f, dark);
                    float length = hi - lo, middle = (lo + hi) / 2;
                    float[] radius = { 0.06f, 0.045f, 0.05f };
                    float[] height = { 2.67f, 2.86f, 3.04f };   // 2.6 to 3.1 m: above a later jump, below the 3.6 m road ceiling
                    for (int i = 0; i < 3; i++)
                    {
                        var mesh = Cylinder(radius[i], length);
                        var centre = face + along * middle - outward * (0.05f + 0.06f) + Vector3.up * height[i];
                        Part("Pipe " + i, mesh, i == 1 ? rustMetal : pipeMetal, centre, Quaternion.FromToRotation(Vector3.right, along), Vector3.one);
                    }
                    for (float t = lo + 0.3f; t <= hi - 0.3f + 0.001f; t += Mathf.Max(0.6f, (length - 0.6f) / 2))
                        Part("Bracket", box, bracketMetal, face + along * t - outward * 0.09f + Vector3.up * 2.85f, turn, new Vector3(0.05f, 0.5f, 0.18f));
                    break;
                }
                case "rubble":
                {
                    // A real pile, up to 0.8 m high: a big chunk and a slab leaning on the wall, chunks spilling out up to 0.9 m into
                    // the road (0.6 m where the road would be narrower than 1.5 m beside it), two pieces on top and small bits.
                    // Pale broken concrete and dark chunks, so the pile stands out against the grey road.
                    var pale = RoadMaterial("Rubble pale", new Color(0.56f, 0.53f, 0.48f), 0.35f, dark);
                    var chunk = RoadMaterial("Rubble dark", new Color(0.2f, 0.19f, 0.18f), 0.2f, dark);
                    const float top = 0.8f;
                    float reach = FloorOneMap.RubbleDepth(map.FreeRun(at, side) + map.FreeRun(at, -side));
                    int middles = 4 + random.Next(2);
                    float firstAt = 0, firstTop = 0;
                    var kinds = new List<string> { "base", "slab" };
                    for (int i = 0; i < middles; i++) kinds.Add(i == 0 ? "toe" : "middle");
                    kinds.AddRange(new[] { "top", "top", "bit", "bit", "bit" });
                    for (int i = 0; i < kinds.Count; i++)
                    {
                        string piece = kinds[i];
                        var size = piece == "base" ? new Vector3(R(0.8f, 0.95f), R(0.4f, 0.48f), R(0.42f, 0.5f)) :
                            piece == "slab" ? new Vector3(R(0.6f, 0.75f), R(0.8f, 0.9f), 0.09f) :
                            piece == "top" ? new Vector3(R(0.22f, 0.34f), R(0.14f, 0.22f), R(0.18f, 0.28f)) :
                            piece == "bit" ? Vector3.one * R(0.07f, 0.14f) + new Vector3(R(0, 0.05f), 0, R(0, 0.05f)) :
                            new Vector3(R(0.25f, 0.42f), R(0.16f, 0.3f), R(0.2f, 0.34f));
                        var rotation = piece == "slab" ? Quaternion.Euler(-R(16, 24), R(-10, 10), R(-6, 6)) * turn :
                            piece == "base" ? Quaternion.Euler(R(-4, 4), R(-12, 12), R(-4, 4)) * turn : Quaternion.Euler(R(-15, 15), R(-35, 35), R(-15, 15)) * turn;
                        var m = Matrix4x4.Rotate(rotation);
                        float Half(Vector3 axis) => Mathf.Abs(Vector3.Dot(m.GetColumn(0), axis)) * size.x / 2 + Mathf.Abs(Vector3.Dot(m.GetColumn(1), axis)) * size.y / 2 +
                            Mathf.Abs(Vector3.Dot(m.GetColumn(2), axis)) * size.z / 2;
                        float deep = Half(outward);
                        if (deep > reach / 2) { size *= reach / 2 / deep; deep = Half(outward); }   // no piece reaches past the pile's edge
                        float up = Half(Vector3.up);
                        if (2 * up > top - 0.02f) { size *= (top - 0.02f) / (2 * up); deep = Half(outward); up = Half(Vector3.up); }
                        // From the wall face to the centre: the base, the slab and the top pieces touch the wall; the toe reaches the edge.
                        float into = piece == "base" || piece == "slab" || piece == "top" ? deep : piece == "toe" ? reach - deep :
                            R(deep, Mathf.Max(deep, reach - deep));
                        float t = piece == "base" ? Mathf.Clamp(R(-0.3f, 0.3f), lo + 0.45f, hi - 0.45f) : piece == "top" ? firstAt + R(-0.25f, 0.25f) :
                            piece == "slab" ? Mathf.Clamp(firstAt + R(0.35f, 0.6f) * (random.Next(2) * 2 - 1), lo + 0.35f, hi - 0.35f) :
                            Mathf.Clamp(R(-1.1f, 1.1f), lo + 0.2f, hi - 0.2f);
                        // The top pieces rest on the base, never higher than the pile's top.
                        float y = piece == "top" ? Mathf.Min(firstTop + up - 0.05f, top - up) : up - 0.02f;
                        if (piece == "base") { firstAt = t; firstTop = 2 * up - 0.02f; }
                        Part("Block " + i, box, i % 2 == 0 ? pale : chunk, face + along * t - outward * into + Vector3.up * y, rotation, size);
                    }
                    break;
                }
                case "warning lamp":
                {
                    var lampPlate = RoadMaterial("Lamp plate", new Color(0.12f, 0.12f, 0.12f), 0, dark);
                    var warningGlow = RoadMaterial("Warning lamp", new Color(1f, 0.42f, 0.02f), 1.2f, false);   // glows also in the dark
                    Part("Plate", box, lampPlate, face - outward * 0.015f + Vector3.up * 2.2f, turn, new Vector3(0.3f, 0.22f, 0.03f));
                    Part("Lamp", box, warningGlow, face - outward * 0.08f + Vector3.up * 2.2f, turn, new Vector3(0.2f, 0.13f, 0.1f));
                    break;
                }
            }
        }

        // A closed round pipe along local x, centred.
        private static Mesh Cylinder(float radius, float length)
        {
            var parts = new MeshParts(1);
            const int sides = 12;
            Vector3 Ring(int i) => new Vector3(0, Mathf.Cos(i * Mathf.PI * 2 / sides), Mathf.Sin(i * Mathf.PI * 2 / sides)) * radius;
            var a = Vector3.left * length / 2; var b = Vector3.right * length / 2;
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = Ring(i), q = Ring(i + 1), n = (p + q).normalized;
                parts.Quad(0, a + p, b + p, b + q, a + q, n, v => new Vector2(v.x, 0));
                parts.Quad(0, a, a + p, a + q, a, Vector3.left, v => Vector2.zero);
                parts.Quad(0, b, b + q, b + p, b, Vector3.right, v => Vector2.zero);
            }
            return parts.ToMesh("Pipe");
        }

        private static void PointLight(Transform parent, Color colour, float y)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = new Vector3(0, y, 0);
            light.type = LightType.Point; light.range = 8; light.intensity = 2; light.color = colour;
            light.shadows = LightShadows.Soft; // Without shadows the lamp would shine through walls into the next area.
        }

        private sealed class Look
        {
            public readonly string Name;
            public readonly Material Floor, NorthSouth, EastWest, Ceiling;

            public Look(FloorOneMap.Room room)
            {
                Name = FloorOneMap.LookOf(room);
                ColorUtility.TryParseHtmlString(room.color, out var colour);
                float k = room.light == "dark" ? 0 : room.light == "bright" ? Bright : 1;
                Floor = Copy("Worn Concrete Floor", "Floor " + Name, c => colour, FloorGlow * k);
                NorthSouth = Copy("Cast Concrete", "Wall N-S " + Name, c => Color.Lerp(c, colour, 0.7f), NorthSouthGlow * k);
                EastWest = Copy("Cast Concrete", "Wall E-W " + Name, c => Color.Lerp(c, colour, 0.7f), EastWestGlow * k);
                Ceiling = Copy("Steel Ceiling", "Ceiling " + Name, c => c, CeilingGlow * k);
            }

            private static Material Copy(string source, string name, Func<Color, Color> tint, float glow)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>(Materials + source + ".mat");
                if (original == null) throw new InvalidOperationException("New Floor 1 test: material " + source + " is missing");
                var material = new Material(original) { name = name };
                var colour = tint(original.GetColor("_BaseColor"));
                colour.a = 1;
                material.SetColor("_BaseColor", colour);
                Glow(material, material.GetTexture("_BaseMap"), colour, glow);
                return material;
            }
        }

        private static void Glow(Material material, Texture map, Color colour, float glow)
        {
            if (glow <= 0)
            {
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                material.DisableKeyword("_EMISSION"); material.SetColor("_EmissionColor", Color.black); return;
            }
            // URP keeps _EMISSION on a loaded material only with an emissive light flag. Realtime GI is off in the game scene
            // and the test floor, so the emission still shows on the surface itself only, never in a neighbouring area.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", map);
            material.SetColor("_EmissionColor", colour * glow);
        }

        // A plain lit colour for marks and things, glowing by the given amount.
        private static Material Plain(string name, Color colour, float glow)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.2f);
            Glow(material, null, colour, glow);
            return material;
        }

        private static GameObject Collider(Transform parent, string name, Rect r, float y0, float y1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(r.center.x, (y0 + y1) / 2, r.center.y);
            go.AddComponent<BoxCollider>().size = new Vector3(r.width, y1 - y0, r.height);
            return go;
        }

        private static GameObject Show(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private static GameObject Show(GameObject parent, string name, Mesh mesh, params Material[] materials) => Show(parent.transform, name, mesh, materials);

        private static void Mark(Transform parent, string name, Rect r, float y, Material material)
        {
            var mark = Show(parent, name, box, material);
            mark.transform.position = new Vector3(r.center.x, y, r.center.y);
            mark.transform.localScale = new Vector3(r.width, 0.06f, r.height);
            mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Block letters, 3 x 5 cells each, for the station numbers and the names of the blue things. TextMesh glyphs are not
        // reliable in Editor renders; geometry is. FloorDraftWalker turns the signs toward the player.
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['1'] = ".#. ##. .#. .#. ###", ['2'] = "##. ..# .#. #.. ###", ['3'] = "##. ..# .#. ..# ##.", ['A'] = ".#. #.# ### #.# #.#",
            ['C'] = ".## #.. #.. #.. .##", ['E'] = "### #.. ##. #.. ###", ['F'] = "### #.. ##. #.. #..", ['H'] = "#.# #.# ### #.# #.#",
            ['I'] = "### .#. .#. .#. ###", ['M'] = "#.# ### ### #.# #.#", ['O'] = ".#. #.# #.# #.# .#.", ['P'] = "##. #.# ##. #.. #..",
            ['R'] = "##. #.# ##. #.# #.#", ['S'] = ".## #.. .#. ..# ##.", ['T'] = "### .#. .#. .#. .#.", ['U'] = "#.# #.# #.# #.# ###",
            ['W'] = "#.# #.# ### ### #.#", [' '] = "... ... ... ... ...",
        };

        private static void Label(Transform parent, string name, string text, Vector3 centre, float height, Material material)
        {
            float cell = height / 5;
            text = text.ToUpperInvariant();
            var parts = new MeshParts(1);
            float width = (text.Length * 4 - 1) * cell;
            for (int k = 0; k < text.Length; k++)
            {
                if (!Glyphs.TryGetValue(text[k], out var glyph)) glyph = "### ### ### ### ###"; // A new name in the drawing must not stop the build.
                glyph = glyph.Replace(" ", "");
                for (int p = 0; p < 15; p++)
                    if (glyph[p] == '#')
                        parts.Box(new Vector3(-width / 2 + (k * 4 + p % 3 + 0.5f) * cell, (4 - p / 3 + 0.5f) * cell - height / 2, 0), new Vector3(cell, cell, 0.03f));
            }
            var label = Show(parent, name, parts.ToMesh(name), material);
            label.transform.position = centre;
            label.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Drawn floor in runs along x, one row of cells at a time, split where the look or the ceiling height changes.
        private static IEnumerable<(int row, int from, int to, FloorOneMap.Room room)> Strips(FloorOneMap map)
        {
            foreach (var row in map.CarvedCells.GroupBy(c => c.y).OrderBy(g => g.Key))
            {
                var xs = row.Select(c => c.x).OrderBy(x => x).ToList();
                int start = xs[0];
                var room = map.RoomAt(new Vector2Int(start, row.Key));
                for (int i = 1; i <= xs.Count; i++)
                {
                    var next = i < xs.Count ? map.RoomAt(new Vector2Int(xs[i], row.Key)) : null;
                    if (i < xs.Count && xs[i] == xs[i - 1] + 1 && FloorOneMap.LookOf(next) == FloorOneMap.LookOf(room) && next.h == room.h) continue;
                    yield return (row.Key, start, xs[i - 1] + 1, room);
                    if (i < xs.Count) { start = xs[i]; room = next; }
                }
            }
        }

        // Bars 4 cm wide and 15 cm apart along the long side of a mesh piece, with a rail at the top and the bottom.
        private static Mesh Grate(Rect r, float h)
        {
            var parts = new MeshParts(1);
            bool alongX = r.width >= r.height;
            float length = alongX ? r.width : r.height;
            var centre = new Vector3(r.center.x, 0, r.center.y);
            var along = alongX ? Vector3.right : Vector3.forward;
            int bars = Mathf.Max(1, Mathf.FloorToInt((length - 0.04f) / 0.15f) + 1);
            float first = -(bars - 1) * 0.15f / 2;
            for (int i = 0; i < bars; i++)
                parts.Box(centre + along * (first + i * 0.15f) + Vector3.up * h / 2, new Vector3(0.04f, h, 0.04f));
            var rail = alongX ? new Vector3(length, 0.04f, 0.04f) : new Vector3(0.04f, 0.04f, length);
            parts.Box(centre + Vector3.up * 0.02f, rail);
            parts.Box(centre + Vector3.up * (h - 0.02f), rail);
            return parts.ToMesh("Grate");
        }

        private static Mesh UnitBox()
        {
            var parts = new MeshParts(1);
            parts.Box(Vector3.zero, Vector3.one);
            return parts.ToMesh("Box");
        }

        // Quads in world space with UVs in metres / 3.2, so textures line up across neighbouring pieces.
        private sealed class MeshParts
        {
            private readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int>[] triangles;

            public MeshParts(int submeshes) { triangles = Enumerable.Range(0, submeshes).Select(_ => new List<int>()).ToArray(); }

            public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Func<Vector3, Vector2> uv)
            {
                int i = vertices.Count;
                foreach (var v in new[] { a, b, c, d }) { vertices.Add(v); normals.Add(normal); uvs.Add(uv(v)); }
                // Unity draws the side of a triangle (p, q, r) that cross(q - p, r - p) points to.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0) triangles[sub].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                else triangles[sub].AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            public void Flat(int sub, float x0, float z0, float x1, float z1, float y, Vector3 normal) =>
                Quad(sub, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), normal,
                    v => new Vector2(v.x, v.z) / UvMetres);

            public void Upright(int sub, Vector3 from, Vector3 to, float height, Vector3 normal)
            {
                bool alongX = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.z - from.z);
                Quad(sub, from, to, to + Vector3.up * height, from + Vector3.up * height, normal,
                    v => new Vector2(alongX ? v.x : v.z, v.y) / UvMetres);
            }

            public void Box(Vector3 centre, Vector3 size)
            {
                var e = size / 2;
                foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    Vector3 u = n.y != 0 ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u);
                    Vector3 c = centre + Vector3.Scale(n, e), du = Vector3.Scale(u, e), dw = Vector3.Scale(w, e);
                    Quad(0, c - du - dw, c + du - dw, c + du + dw, c - du + dw, n,
                        v => new Vector2(Vector3.Dot(v - centre, u.x + u.y + u.z > 0 ? u : -u), Vector3.Dot(v - centre, w)) + Vector2.one * 0.5f);
                }
            }

            // A square beam of this thickness from a to b, any direction. high: another thickness across the first one, up for a
            // level beam.
            public void Beam(Vector3 a, Vector3 b, float thick, int sub = 0, float high = 0)
            {
                var d = (b - a).normalized;
                var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * thick / 2;
                var v = Vector3.Cross(d, u).normalized * (high > 0 ? high : thick) / 2;
                Vector2 Zero(Vector3 p) => Vector2.zero;
                foreach (var (p, q) in new[] { (u, v), (v, -u), (-u, -v), (-v, u) })
                    Quad(sub, a + p - q, b + p - q, b + p + q, a + p + q, p.normalized, Zero);
                Quad(sub, a - u - v, a + u - v, a + u + v, a - u + v, -d, Zero);
                Quad(sub, b - u - v, b + u - v, b + u + v, b - u + v, d, Zero);
            }

            // A round piece from a to b with these radii and an even number of sides. ends: with its two flat ends.
            public void Round(int sub, Vector3 a, Vector3 b, float ra, float rb, int sides, bool ends = false)
            {
                var d = (b - a).normalized;
                var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(d, u);
                Vector3 Out(float i) => u * Mathf.Cos(i / sides * Mathf.PI * 2) + v * Mathf.Sin(i / sides * Mathf.PI * 2);
                Vector2 Zero(Vector3 p) => Vector2.zero;
                for (int i = 0; i < sides; i++)
                    Quad(sub, a + Out(i) * ra, b + Out(i) * rb, b + Out(i + 1) * rb, a + Out(i + 1) * ra, Out(i + 0.5f), Zero);
                for (int i = 0; ends && i < sides; i += 2)
                {
                    Quad(sub, a, a + Out(i) * ra, a + Out(i + 1) * ra, a + Out(i + 2) * ra, -d, Zero);
                    Quad(sub, b, b + Out(i) * rb, b + Out(i + 1) * rb, b + Out(i + 2) * rb, d, Zero);
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs);
                mesh.subMeshCount = triangles.Length;
                for (int s = 0; s < triangles.Length; s++) mesh.SetTriangles(triangles[s], s);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
