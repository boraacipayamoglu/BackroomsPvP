using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The fire room, the colour room and the glasses on the saved new Floor 1 (Docs/NewFloorCluesBuildPlan.md, task 2).
    public static partial class NewFloorOneAssets
    {
        // Every paper can be taken and put into the fire from in front of it and from nowhere else, the glasses can lie at each
        // of their places, and a thing that is changed for another one lies in reach on free floor.
        private static void CheckClues(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            const float eyeHeight = 1.65f;
            var set = floor.Stones;
            if (set == null || !set.IsValid) return;     // CheckStones has said it
            HandheldMapAssets.OnLayout(floor, () =>
            {
                bool Room(Vector3 feet) => map.IsFree(FloorOneMap.CellAt(feet)) &&
                    !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, BodyRadius, ~0, QueryTriggerInteraction.Ignore);
                Ray View(Vector3 feet, Vector3 at) => new Ray(feet + Vector3.up * eyeHeight, (at - feet - Vector3.up * eyeHeight).normalized);
                var far = Vector3.down * 100;
                var start = new StoneBoard
                {
                    Active = true, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody,
                    Doer = StoneBoard.Nobody, SheetAt = far, GlassesAt = far,
                };
                // One hand, client 7: what it carries on this board.
                StoneBoard With(StoneBoard board, StoneThing thing, int paper = 0)
                {
                    if (thing == StoneThing.Sheet) board.SheetCarrier = 7;
                    else if (thing == StoneThing.Glasses) board.GlassesCarrier = 7;
                    else if (thing == StoneThing.Paper) board.Papers[paper] = new StonePaper { Place = PaperPlace.Hand, Carrier = 7 };
                    return board;
                }

                // The fire stands at a block in Station 3 and the symbols hang on one in Station 1, both with room in front.
                foreach (var (wall, station, name) in new[] { (set.Fire, "Station 3", "the fire"), (set.Colours, "Station 1", "the symbols' wall") })
                {
                    var room = map.RoomAt(FloorOneMap.CellAt(wall.TransformPoint(0, 0, -0.5f)));
                    check(room != null && room.n == station, name + " is not in " + station);
                    check(Physics.Raycast(wall.TransformPoint(0, 1.2f, -0.5f), wall.forward, out var block, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                        Mathf.Abs(block.distance - 0.5f) < 0.03f, name + " does not stand at a solid block");
                    foreach (float x in new[] { -0.9f, 0, 0.9f }) check(Room(wall.TransformPoint(x, 0.1f, -1.2f)), "nobody can stand " + x + " m along " + name);
                }
                for (int slot = 0; slot < StonePuzzleDeal.Symbols; slot++)
                {
                    var symbol = set.Colours.Find("Symbol " + slot);
                    check(StoneSet.Clear(set.Colours.TransformPoint(0, 1.75f, -1.5f), symbol.position) && symbol.localPosition.z < -0.008f, "symbol " + slot + " does not show from in front");
                }

                Vector3 flames = set.Fire.TransformPoint(StoneSet.FireX, 0.5f, 0), before = set.Fire.TransformPoint(StoneSet.FireX, 0.1f, -1),
                    away = set.Fire.TransformPoint(2.42f, 0.1f, -1.4f), behind = set.Fire.TransformPoint(StoneSet.FireX, 0.1f, 3);
                check(Room(away), "nobody can stand in the corner beside the fire, 1.8 m from it");
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
                {
                    var home = set.Fire.TransformPoint(StoneSet.PaperHome(i));
                    Vector3 feet = set.Fire.TransformPoint(StoneSet.PaperHome(i).x, 0.1f, -1);
                    var view = View(feet, home); var carried = With(start, StoneThing.Paper, i);
                    var aim = set.Aim(start, StoneThing.None, StoneAct.None, view, feet, null, 0);
                    check(Room(feet) && aim.Thing == StoneThing.Paper && aim.Paper == i && set.Sees(start, StoneThing.Paper, view, feet, StoneSet.Slack / 2, i) >= 0,
                        "paper " + i + " cannot be taken from one metre in front of it: " + aim.Line);
                    check(set.Sees(start, StoneThing.Paper, view, feet, StoneSet.Slack / 2, 7 - i) < 0, "a look at paper " + i + " takes paper " + (7 - i));
                    check(set.Sees(carried, StoneThing.Paper, view, feet, StoneSet.Slack / 2, i) < 0 && set.Aim(carried, StoneThing.None, StoneAct.None, view, feet, null, 0).Line == null,
                        "paper " + i + " can be taken while somebody carries it");
                    foreach (var (stand, where) in new[] { (away, "the corner 1.8 m from the fire"), (behind, "behind the block") })
                        check(set.Aim(start, StoneThing.None, StoneAct.None, View(stand, home), stand, null, 0).Line == null &&
                            set.Sees(start, StoneThing.Paper, View(stand, home), stand, StoneSet.Slack / 2, i) < 0, "paper " + i + " can be taken from " + where);
                    check(set.Aim(carried, StoneThing.Paper, StoneAct.None, View(before, flames), before, null, 0).Act == StoneAct.PutPaper, "paper " + i + " does not go into the fire");
                }
                var paper0 = With(start, StoneThing.Paper);
                check(set.Reaches(paper0, StoneAct.PutPaper, 0, 0, View(before, flames), before, null), "the host does not take a paper at the flames");
                check(!set.Reaches(paper0, StoneAct.PutPaper, 0, 0, View(before, set.Fire.TransformPoint(StoneSet.PaperHome(0))), before, null) &&
                    !set.Reaches(paper0, StoneAct.PutPaper, 0, 0, View(away, flames), away, null) && !set.Reaches(paper0, StoneAct.PutPaper, 0, 0, View(behind, flames), behind, null),
                    "a paper goes into the fire with a look at the wall above it, from too far away or from behind the block");
                check(set.Aim(start, StoneThing.None, StoneAct.None, View(before, flames), before, null, 0).Line == "Take a paper first.", "the flames do not ask for a paper");
                var hot = set.Aim(paper0, StoneThing.Paper, StoneAct.None, View(before, flames), before, null, 0, 3.2);
                check(hot.Act == StoneAct.None && hot.Line == "Your hand is hot. It cools down in 4 s.", "a hot hand goes into the fire: " + hot.Line);
                var done = start;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++) done.Papers[i] = new StonePaper { Place = i < 4 ? PaperPlace.Burned : PaperPlace.Survived };
                check(set.Aim(done, StoneThing.None, StoneAct.None, View(before, flames), before, null, 0).Line == null &&
                    set.Aim(done, StoneThing.None, StoneAct.None, View(before, set.Fire.TransformPoint(StoneSet.PaperHome(1))), before, null, 0).Line == null &&
                    set.Aim(done, StoneThing.None, StoneAct.None, View(before, set.Fire.TransformPoint(StoneSet.PaperHome(5))), before, null, 0).Line == "The fire does not burn this paper.",
                    "after the last paper the fire still asks for one, or a surviving paper says nothing");

                // Whatever a survivor's own computer offers at the fire, the host takes: the same stand and the same look.
                int offered = 0, refused = 0; string first = null;
                var lying = start; lying.Papers[3] = new StonePaper { Place = PaperPlace.Floor, At = set.Fire.TransformPoint(0.4f, StoneSet.PaperLift, -0.8f) };
                foreach (var (board, carrying) in new[] { (start, StoneThing.None), (With(start, StoneThing.Sheet), StoneThing.Sheet), (With(start, StoneThing.Glasses), StoneThing.Glasses),
                    (paper0, StoneThing.Paper), (lying, StoneThing.None), (With(lying, StoneThing.Paper, 6), StoneThing.Paper) })
                    foreach (float x in new[] { -2.4f, -1.5f, -0.8f, -0.2f, 0.5f, 1.2f, 2.2f })
                        foreach (float z in new[] { -0.5f, -0.8f, -1.2f, -1.45f })
                        {
                            Vector3 feet = set.Fire.TransformPoint(x, 0.1f, z);
                            if (!Room(feet)) continue;
                            for (float at = -1.2f; at < 1.25f; at += 0.2f)
                                for (float high = 0.05f; high < 2.3f; high += 0.15f)
                                {
                                    var view = View(feet, set.Fire.TransformPoint(at, high, high < 0.1f ? -0.8f : 0));
                                    var aim = set.Aim(board, carrying, StoneAct.None, view, feet, null, 0);
                                    if (aim.Act == StoneAct.None && aim.Thing == StoneThing.None) continue;
                                    offered++;
                                    if (aim.Act != StoneAct.None ? set.Reaches(board, aim.Act, aim.A, aim.B, view, feet, null) :
                                        set.Sees(board, aim.Thing, view, feet, StoneSet.Slack / 2, aim.Paper) >= 0) continue;
                                    refused++;
                                    if (first == null) first = aim.Line + " from " + x + ", " + z + " m at the fire";
                                }
                        }
                check(offered > 1000 && refused == 0, "of " + offered + " acts that a survivor's own computer offers at the fire the host refuses " + refused + "; the first: " + first);

                // The glasses at each of the 15 item places.
                for (int i = 0; i < set.Spots.Length; i++)
                {
                    var at = start; at.GlassesAt = set.Spot(i);
                    bool taken = false;
                    for (int turn = 0; turn < 8 && !taken; turn++)
                    {
                        Vector3 feet = at.GlassesAt + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f + Vector3.up * 0.1f;
                        var view = View(feet, at.GlassesAt + Vector3.up * 0.17f);
                        taken = Room(feet) && set.Aim(at, StoneThing.None, StoneAct.None, view, feet, null, 0).Thing == StoneThing.Glasses && set.Sees(at, StoneThing.Glasses, view, feet, 0) >= 0;
                    }
                    check(taken, "the glasses' place " + i + " at " + at.GlassesAt + " cannot be reached from 0.9 m away on any side");
                }

                // A thing that is changed for a paper on the wall, or for the key in its hole, lies on free floor in reach of the
                // same stand.
                void Changed(StoneBoard board, StoneThing taken, int paper, Vector3 feet, string where)
                {
                    var place = set.ChangePlace(board, taken, paper);
                    bool ground = Physics.Raycast(place + Vector3.up * 0.5f, Vector3.down, out var floorHit, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floorHit.point.y < 0.05f;
                    var after = board; after.SheetCarrier = after.GlassesCarrier = StoneBoard.Nobody; after.SheetAt = far; after.GlassesAt = place;
                    check(ground && map.IsFree(FloorOneMap.CellAt(place)) && !Physics.CheckBox(place + Vector3.up * 0.5f, new Vector3(0.1f, 0.4f, 0.1f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore) &&
                        Room(feet) && set.Sees(after, StoneThing.Glasses, View(feet, place + Vector3.up * 0.17f), feet, 0) >= 0, "a thing changed " + where + " does not lie in reach on free floor: " + place);
                }
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++) Changed(start, StoneThing.Paper, i, before, "for paper " + i);
                for (int i = 0; i < set.Places.Length; i++)
                    foreach (int column in new[] { 0, 3, 7 })
                    {
                        var open = start; open.Pipe = (byte)(i + 1); open.Sheet = SheetState.Hanging; open.Solved = open.KeyOut = open.KeyInWall = true; open.Column = (byte)column; open.Row = 4;
                        open.KeyAt = set.KeyInWall(set.Places[i], column, 4);
                        Changed(open, StoneThing.ExitKey, 0, set.Places[i].TransformPoint(StoneSet.SquareMiddle(column, 4).x, 0.1f, -1.1f), "for the key in column " + column + " in " + set.PlaceNames[i]);
                    }
                check(!set.Glasses.gameObject.activeSelf && !set.Hand.gameObject.activeSelf && set.Fist != null && !set.Fist.gameObject.activeSelf, "the glasses, a survivor's hand or a fist show before a round");
            });
        }

        // Pictures of the fire room, the colour room and what survivors carry, drawn by the game's own StoneRoomsView. Needs
        // graphics: -executeMethod BackroomsPvP.Editor.NewFloorOneAssets.ClueViews -> TestResults/NewFloorClues/*.jpg
        public static void ClueViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-CLUES] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorClues");
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
            const int width = 960, height = 540;
            const ulong own = 7;                    // the survivor whose eyes a picture shows; the bodies are 0 to 3
            const double now = 100;
            var camera = new GameObject("Clue view").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.fieldOfView = 75; camera.nearClipPlane = 0.05f; camera.farClipPlane = 200;
            var torch = FloorOneDraftViews.Flashlight(camera.transform);
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BackroomsPvP/Prefabs/LanPlayer.prefab").transform.Find("Body").gameObject;
            var bodies = new Transform[4];
            StoneRoomsView view = null; StoneView stones = null; StonePipesView pipes = null; int pictures = 0;
            bool silent = ChaseSounds.Silent; ChaseSounds.Silent = true;
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                var set = floor.Stones;
                view = new StoneRoomsView(set);
                for (int i = 0; i < bodies.Length; i++)
                {
                    bodies[i] = new GameObject("Survivor " + i).transform;
                    Object.Instantiate(player, bodies[i]).name = "Body";
                    bodies[i].gameObject.SetActive(false);
                }
                var deal = StonePuzzleDeal.Create(20261223, StoneRules.Spots);
                var start = new StoneBoard
                {
                    Active = true, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody, Doer = StoneBoard.Nobody,
                    SheetAt = set.Spot(deal.SheetSpot), GlassesAt = set.Spot(deal.GlassesSpot),
                };
                int told = 0;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++) { start.Wall |= (uint)deal.WallSymbol(i) << i * 3; told |= (int)deal.Colour(i) << i * 2; }
                StonePaper InHand(ulong who) => new StonePaper { Place = PaperPlace.Hand, Carrier = who };
                void Shoot(string name, StoneBoard board, Vector3 eye, Vector3 at, ulong eyes = StoneBoard.Nobody, float reach = 0, float hot = 0, bool lit = false)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); torch.enabled = lit;
                    view.Show(default, now, 1, default, _ => null);         // nothing glides from the last picture
                    var seen = EyesOf(eyes, eye, at - eye, board.Carried(eyes) == StoneThing.None || board.Carried(eyes) == StoneThing.Glasses ? HandRules.Empty : HandRules.Puzzle);
                    seen.Colours = (ushort)told; seen.Reach = reach; seen.Hot = hot;
                    view.Show(board, now, 1, seen, who => who < (ulong)bodies.Length && bodies[who].gameObject.activeSelf ? bodies[who] : null, _ => HandRules.Puzzle);
                    FloorOneDraftViews.Save(FloorOneDraftViews.Render(camera, width, height), System.IO.Path.Combine(folder, (++pictures).ToString("00") + " " + name + ".jpg"));
                }
                Object.DestroyImmediate(FloorOneDraftViews.Render(camera, 64, 64));

                Vector3 Fire(float x, float y, float z) => set.Fire.TransformPoint(x, y, z);
                Vector3 stand = Fire(-0.2f, 1.65f, -1), flames = Fire(StoneSet.FireX, 0.6f, 0), wall = Fire(-0.2f, 1.3f, 0);
                Shoot("the fire", start, Fire(1.1f, 1.65f, -1.7f), Fire(-0.2f, 1, 0));
                Shoot("the fire from one metre", start, stand, wall);
                var paper = start; paper.Papers[2] = InHand(own);
                Shoot("a paper in the hand", paper, stand, wall, own);
                Shoot("the hand goes to the flames", paper, stand, flames, own, 0.6f);
                Shoot("the hand in the flames", paper, stand, flames, own, 1);
                Shoot("a hot hand", start, stand, flames, own, 0, 0.8f);
                var burning = start;
                burning.Papers[0] = new StonePaper { Place = PaperPlace.Fire, Since = now - 0.4 }; burning.Papers[3] = new StonePaper { Place = PaperPlace.Fire, Since = now - 1.2 };
                burning.Papers[5] = new StonePaper { Place = PaperPlace.Burned, Since = now - FireRules.BurnSeconds - 0.4 };
                Shoot("three papers in the fire", burning, stand, flames);
                var after = start;
                for (int i = 0; i < StonePuzzleDeal.Symbols; i++) after.Papers[i] = new StonePaper { Place = deal.Survives(i) ? PaperPlace.Survived : PaperPlace.Burned };
                Shoot("four papers survived", after, stand, wall);
                var floorPaper = start; floorPaper.Papers[1] = new StonePaper { Place = PaperPlace.Floor, At = Fire(0.5f, StoneSet.PaperLift, -0.8f), Turn = 60 };
                Shoot("a paper on the floor", floorPaper, Fire(-0.3f, 1.65f, -1.4f), Fire(0.4f, 0.2f, -0.8f));

                // In a big lit room: what a survivor's own hand holds, and the four bodies with their things from both sides.
                var (eye0, look) = FloorOneDraftViews.LongestView(GameMap(), "Start");
                look.y = 0; look.Normalize(); var aside = Vector3.Cross(Vector3.up, look);
                var sheet = start; sheet.SheetCarrier = own;
                Shoot("the sheet in the hand", sheet, eye0, eye0 + look, own);
                var key = start; key.Pipe = 1; key.KeyOut = true; key.KeyCarrier = own;
                Shoot("the key in the hand", key, eye0, eye0 + look, own);
                var all = start; all.SheetCarrier = 0; all.Papers[2] = InHand(1); all.Pipe = 1; all.KeyOut = true; all.KeyCarrier = 2; all.GlassesCarrier = 3;
                foreach (var (turn, name) in new[] { (155f, "in front"), (0f, "behind"), (90f, "the side") })
                {
                    for (int i = 0; i < bodies.Length; i++)
                    {
                        var feet = eye0 + look * 2.6f + aside * ((i - 1.5f) * 1.15f); feet.y = 0;
                        bodies[i].SetPositionAndRotation(feet, Quaternion.LookRotation(look) * Quaternion.Euler(0, turn, 0)); bodies[i].gameObject.SetActive(true);
                    }
                    Shoot("sheet, paper, key and glasses from " + name, all, eye0, eye0 + look * 2.6f + Vector3.down * 0.45f);
                }
                foreach (var body in bodies) body.gameObject.SetActive(false);

                Vector3 before = set.Colours.TransformPoint(0, 1.65f, -1.6f), symbols = set.Colours.TransformPoint(0, 1.5f, 0);
                Shoot("the symbols", start, before, symbols);
                var worn = start; worn.GlassesCarrier = own;
                Shoot("the symbols through the glasses", worn, before, symbols, own);

                // The glasses where they lie, from the first side with room, with the flashlight.
                Physics.SyncTransforms();
                Vector3 lying = start.GlassesAt, from = lying + Vector3.forward * 0.9f;
                for (int turn = 0; turn < 8; turn++)
                {
                    var side = lying + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f;
                    if (Physics.CheckCapsule(side + Vector3.up * 0.4f, side + Vector3.up * 1.5f, BodyRadius, ~0, QueryTriggerInteraction.Ignore)) continue;
                    from = side; break;
                }
                Shoot("the glasses on the floor", start, from + Vector3.up * 1.65f, lying + Vector3.up * 0.1f, StoneBoard.Nobody, 0, 0, true);

                // A fist that knocks on a pipe: at the fire, at the symbols, and at the stone wall in a dark room with the flashlight.
                pipes = new StonePipesView(set); stones = new StoneView(set);
                void Knocking(string name, StoneBoard board, PipeMouth end, float seconds, bool monster = false, bool lit = false)
                {
                    stones.Show(board, now, 1, null, default);
                    var pipe = set.PipeOf(board, end);
                    Vector3 eye = pipe.TransformPoint(0.15f, 0.2f, -0.9f), rim = pipe.TransformPoint(0, 0, -0.265f);
                    var eyes = new Pose(eye, Quaternion.LookRotation(rim - eye));
                    pipes.Show(board, 1, eyes, true, monster); pipes.Knock(end);
                    for (int i = 0; i < Mathf.RoundToInt(seconds * 100); i++) pipes.Show(board, 0.01f, eyes, true, monster);
                    Shoot(name, board, eye, rim, StoneBoard.Nobody, 0, 0, lit);
                }
                Knocking("a fist on its way to the pipe", start, PipeMouth.Fire, 0.09f);
                Knocking("a fist on the pipe", start, PipeMouth.Fire, 0.15f);
                Knocking("the monster's fist on the pipe", start, PipeMouth.In, 0.15f, true);
                var found = start; found.Pipe = (byte)(deal.Place + 1);
                Knocking("a fist on the pipe at the stone wall", found, PipeMouth.Stone, 0.15f, false, true);
            }
            finally
            {
                if (view != null) view.Dispose();
                if (pipes != null) { pipes.Dispose(); stones.Dispose(); }
                ChaseSounds.Silent = silent;
                foreach (var body in bodies) if (body != null) Object.DestroyImmediate(body.gameObject);
                Object.DestroyImmediate(camera.gameObject); ShaderUtil.allowAsyncCompilation = async; floor.Preview(false);
            }
            Debug.Log("[BPVP-NEW-FLOOR-CLUES] " + pictures + " pictures in TestResults/NewFloorClues");
        }
    }
}
