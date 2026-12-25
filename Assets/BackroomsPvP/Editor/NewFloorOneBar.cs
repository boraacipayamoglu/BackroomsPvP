using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The pictures on the survivor's bar (decision 138), drawn from the saved floor's models. Needs graphics.
    public static partial class NewFloorOneAssets
    {
        [MenuItem("BackroomsPvP/Level/Save Pictures Of The Bar")]
        public static void BarViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("[BPVP-NEW-FLOOR-BAR] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "NewFloorBar");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            int before = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            using (new ItemPictures(floor.Finds, floor.Stones, floor.Gates)) { }          // the first picture after a start is grey
            using (var pictures = new ItemPictures(floor.Finds, floor.Stones, floor.Gates))
            {
                if (pictures.Picture == null) throw new InvalidOperationException("[BPVP-NEW-FLOOR-BAR] FAIL: no pictures");
                File.WriteAllBytes(System.IO.Path.Combine(folder, "things.png"), pictures.Picture.EncodeToPNG());
                int checks = CheckPictures(pictures.Picture);
                if (Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length != before) throw new InvalidOperationException("[BPVP-NEW-FLOOR-BAR] FAIL: a model of the pictures stayed in the scene");
                Debug.Log("[BPVP-NEW-FLOOR-BAR] PASS checks=" + (checks + 1) + "; the pictures are in TestResults/NewFloorBar.");
            }
        }

        // Eyes whose right hand holds this thing (HandRules), or is free for another hand.
        private static StoneEyes EyesOf(ulong client, Vector3 eye, Vector3 look, byte thing = HandRules.Empty)
        {
            var hand = new HandMotion(); hand.Put(thing);
            return new StoneEyes { Client = client, View = new Pose(eye, Quaternion.LookRotation(look)), Hand = hand, Wanted = thing != HandRules.Empty, Down = thing == HandRules.Empty };
        }

        // Every thing in the hand, not in use: before the eyes in a lit and in a dark place, and at a body from three sides. Needs graphics. Before the eyes it
        // shows where the screen has kept a place for it (ItemBar.HandArea), and also in the dark without a flashlight.
        [MenuItem("BackroomsPvP/Level/Save Pictures Of The Hand")]
        public static void HandViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("[BPVP-NEW-FLOOR-HAND] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "NewFloorHand");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            bool async = ShaderUtil.allowAsyncCompilation, silent = ChaseSounds.Silent; ShaderUtil.allowAsyncCompilation = false; ChaseSounds.Silent = true;
            const int width = 960, height = 540; const ulong own = 7, mate = 1; int pictures = 0, checks = 0;
            var wrong = new System.Collections.Generic.List<string>();
            void Check(bool value, string name) { if (!value) wrong.Add(name); checks++; }
            var camera = new GameObject("Hand view").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; camera.fieldOfView = 75; camera.nearClipPlane = 0.05f; camera.farClipPlane = 200;
            var torch = FloorOneDraftViews.Flashlight(camera.transform);
            FindView finds = null; StoneRoomsView rooms = null; StoneView walls = null; Transform friend = null;
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                finds = new FindView(floor.Finds, floor.Stones, floor.Gates); rooms = new StoneRoomsView(floor.Stones); walls = new StoneView(floor.Stones);
                friend = new GameObject("Survivor").transform;
                Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BackroomsPvP/Prefabs/LanPlayer.prefab").transform.Find("Body").gameObject, friend).name = "Body";
                Object.DestroyImmediate(FloorOneDraftViews.Render(camera, 64, 64));     // the first picture after a start is grey
                Color32[] Shoot(string name, Vector3 eye, Vector3 look, bool lit, bool save = true)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look)); torch.enabled = lit;
                    var picture = FloorOneDraftViews.Render(camera, width, height); var pixels = picture.GetPixels32();
                    if (save) FloorOneDraftViews.Save(picture, System.IO.Path.Combine(folder, (++pictures).ToString("00") + " " + name + ".jpg")); else Object.DestroyImmediate(picture);
                    return pixels;
                }
                // What this survivor carries: finds with these numbers, and one thing of the puzzle.
                (FindBoard, StoneBoard) Carrying(ulong who, StoneThing thing, params int[] at)
                {
                    var found = new FindBoard { Active = true }; foreach (int k in at) found[k] = new Find { State = FindState.Belt, Carrier = who };
                    var stones = new StoneBoard { Active = true, Doer = StoneBoard.Nobody, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody };
                    if (thing == StoneThing.Sheet) stones.SheetCarrier = who; else if (thing == StoneThing.Glasses) stones.GlassesCarrier = who;
                    else if (thing == StoneThing.Paper) stones.Papers[2] = new StonePaper { Place = PaperPlace.Hand, Carrier = who };
                    else if (thing == StoneThing.ExitKey) { stones.Pipe = 1; stones.KeyOut = true; stones.KeyCarrier = who; }
                    return (found, stones);
                }
                void Show((FindBoard Finds, StoneBoard Stones) boards, StoneEyes eyes, byte hand)
                {
                    Func<ulong, Transform> body = who => who == mate ? friend : null; Func<ulong, byte> handOf = who => who == mate ? hand : HandRules.Empty;
                    finds.Show(default, 1, default, _ => default, _ => null); rooms.Show(default, 100, 1, default, _ => null);      // nothing glides from the last picture
                    for (int i = 0; i < 2; i++) { finds.Show(boards.Finds, 1, eyes, _ => default, body, default, handOf); rooms.Show(boards.Stones, 100, 1, eyes, body, handOf); walls.Show(boards.Stones, 100, 1, null, default); walls.RollInHand(rooms.HoldsRoll); }
                }

                var things = new (string Name, int Find, StoneThing Thing)[]
                {
                    ("the can", 0, StoneThing.None), ("the bandage", FirstFind(FindKind.Bandage), StoneThing.None), ("the wedge", FirstFind(FindKind.Wedge), StoneThing.None), ("the stun gun", FirstFind(FindKind.StunGun), StoneThing.None),
                    ("the sheet", -1, StoneThing.Sheet), ("the exit key", -1, StoneThing.ExitKey), ("a paper", -1, StoneThing.Paper),
                };
                Vector3 stand = floor.transform.TransformPoint(20, 0, 74), dark = floor.Stones.Spot(3); dark.y = stand.y;
                var area = ItemBar.HandArea(width, height);
                foreach (var (name, find, thing) in things)
                {
                    byte hand = find >= 0 ? HandRules.Of(find) : HandRules.Puzzle; friend.position = stand + Vector3.left * 5;
                    foreach (bool lit in new[] { true, false })
                    {
                        Vector3 eye = (lit ? stand : dark + Vector3.back * 3.2f) + Vector3.up * 1.65f, look = lit ? Vector3.right : Vector3.forward; string where = name + " in the hand" + (lit ? "" : ", in the dark");
                        Show(Carrying(own, StoneThing.None), EyesOf(own, eye, look), HandRules.Empty);
                        var empty = Shoot(null, eye, look, false, false);
                        Show(find >= 0 ? Carrying(own, thing, find) : Carrying(own, thing), EyesOf(own, eye, look, hand), HandRules.Empty);
                        var full = Shoot(where, eye, look, false);
                        int count = 0; float left = width, right = 0, top = 0;
                        for (int i = 0; i < full.Length; i++) if (Mathf.Abs(full[i].r - empty[i].r) + Mathf.Abs(full[i].g - empty[i].g) + Mathf.Abs(full[i].b - empty[i].b) >= 24) count++;
                        // Where the thing itself is, without the arm.
                        var piece = find >= 0 ? floor.Finds.transform.Find("Find " + find) : thing == StoneThing.Sheet ? floor.Stones.Sheet.Find("Roll") : thing == StoneThing.Paper ? floor.Stones.Fire.Find("Paper 2") : floor.Stones.Places[0].Find("Exit key");
                        camera.aspect = (float)width / height;
                        foreach (var mesh in piece.GetComponentsInChildren<MeshFilter>())
                            foreach (var point in mesh.sharedMesh.vertices)
                            {
                                var at = camera.WorldToViewportPoint(mesh.transform.TransformPoint(point));
                                if (at.y < 0) continue;
                                left = Mathf.Min(left, at.x * width); right = Mathf.Max(right, at.x * width); top = Mathf.Max(top, at.y * height);
                            }
                        Debug.Log("[BPVP-NEW-FLOOR-HAND] " + where + ": " + count + " pixels, x " + left + " to " + right + ", up to " + top + "; its place: x " + area.xMin + " to " + area.xMax + ", up to " + (height - area.yMin));
                        Check(count > 1500, where + " shows in only " + count + " pixels");
                        // The thing without the arm is bright enough, in a dark room too.
                        piece.gameObject.SetActive(false); var arm = Shoot(null, eye, look, false, false); piece.gameObject.SetActive(true);
                        var its = Enumerable.Range(0, full.Length).Where(i => Mathf.Abs(full[i].r - arm[i].r) + Mathf.Abs(full[i].g - arm[i].g) + Mathf.Abs(full[i].b - arm[i].b) >= 24).ToArray();
                        float bright = its.Length == 0 ? 0 : (float)its.Average(i => Mathf.Max(full[i].r, Mathf.Max(full[i].g, full[i].b)));
                        Debug.Log("[BPVP-NEW-FLOOR-HAND] " + where + ": " + its.Length + " pixels of its own, brightness " + bright.ToString("0"));
                        Check(its.Length > 300 && bright > 70, where + " has " + its.Length + " pixels of its own with a brightness of " + bright);
                        Check(left >= area.xMin && right <= area.xMax && top <= height - area.yMin, where + " leaves its place on the screen: x " + left + " to " + right + ", up to " + top);
                    }
                    foreach (var (turn, side) in new[] { (180f, "the front"), (90f, "the right"), (0f, "behind") })
                    {
                        friend.SetPositionAndRotation(stand + Vector3.right * 2, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(0, turn, 0)); Vector3 eye = stand + Vector3.up * 1.65f, look = friend.position + Vector3.up * 0.95f - eye;
                        Show(find >= 0 ? Carrying(mate, thing, find) : Carrying(mate, thing), EyesOf(own, eye, look), hand);
                        Shoot("a friend with " + name + " in the hand, from " + side, eye, look, false);
                        Show(find >= 0 ? Carrying(mate, thing, find) : Carrying(mate, thing), EyesOf(own, eye, look), HandRules.Empty);
                        Shoot("a friend with " + name + " at the belt, from " + side, eye, look, false);
                    }
                    // In a dark room nobody else sees a thing that somebody carries.
                    friend.SetPositionAndRotation(dark + Vector3.back * 1.2f, Quaternion.LookRotation(Vector3.back)); Vector3 there = dark + Vector3.back * 3.2f + Vector3.up * 1.65f, at2 = friend.position + Vector3.up * 0.95f - there;
                    foreach (byte held in new[] { hand, HandRules.Empty })
                    {
                        string where = "a friend with " + name + (held == hand ? " in the hand" : " at the belt") + ", in the dark";
                        Show(Carrying(mate, StoneThing.None), EyesOf(own, there, at2), HandRules.Empty); var without = Shoot(null, there, at2, false, false);
                        Show(find >= 0 ? Carrying(mate, thing, find) : Carrying(mate, thing), EyesOf(own, there, at2), held); var with = Shoot(where, there, at2, false);
                        int bright = Enumerable.Range(0, with.Length).Count(i => with[i].r + with[i].g + with[i].b - without[i].r - without[i].g - without[i].b >= 240);
                        Debug.Log("[BPVP-NEW-FLOOR-HAND] " + where + ": " + bright + " bright pixels"); Check(bright < 30, where + " glows in " + bright + " pixels");
                    }
                }
                friend.position = stand + Vector3.left * 5;
                var hot = EyesOf(own, stand + Vector3.up * 1.65f, Vector3.right, HandRules.Of(0)); hot.Hot = 0.8f;
                Show(Carrying(own, StoneThing.None, 0), hot, HandRules.Empty); Shoot("a hot hand with the can", hot.View.position, Vector3.right, false);
            }
            finally
            {
                if (finds != null) finds.Dispose(); if (rooms != null) rooms.Dispose(); if (walls != null) walls.Dispose(); if (friend != null) Object.DestroyImmediate(friend.gameObject);
                Object.DestroyImmediate(camera.gameObject); ShaderUtil.allowAsyncCompilation = async; ChaseSounds.Silent = silent; floor.Preview(false);
            }
            if (wrong.Count > 0) throw new InvalidOperationException("[BPVP-NEW-FLOOR-HAND] FAIL: " + string.Join("; ", wrong));
            Debug.Log("[BPVP-NEW-FLOOR-HAND] PASS checks=" + checks + "; " + pictures + " pictures in TestResults/NewFloorHand.");
        }
        private static int FirstFind(FindKind kind) => Enumerable.Range(0, FindRules.Total).First(k => FindRules.KindOf(k) == kind);

        // Every thing has a picture that shows it: bright enough on its ground, whole, and unlike every other one.
        private static int CheckPictures(Texture2D sheet)
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("[BPVP-NEW-FLOOR-BAR] FAIL: " + name); checks++; }
            int total = ItemPictures.Papers + StonePuzzleDeal.Symbols; var cells = new Color32[total][];
            Color32 ground = ItemPictures.Ground; int size = ItemPictures.Cell;
            int Off(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            for (int i = 0; i < total; i++)
            {
                var part = ItemPictures.PartOf(i); int x = Mathf.RoundToInt(part.x * sheet.width), y = Mathf.RoundToInt(part.y * sheet.height);
                cells[i] = sheet.GetPixels(x, y, size, size).Select(c => (Color32)c).ToArray();
                string name = "the picture of " + ItemPictures.NameOf(i); var cell = cells[i];
                float shows = cell.Count(c => Off(c, ground) > 40) / (float)cell.Length;
                int edge = Enumerable.Range(0, size).Count(k => Off(cell[k], ground) > 40 || Off(cell[k * size], ground) > 40 || Off(cell[k * size + size - 1], ground) > 40 || Off(cell[(size - 1) * size + k], ground) > 40);
                float bright = cell.Where(c => Off(c, ground) > 40).Select(c => Mathf.Max(c.r, c.g, c.b) / 255f).DefaultIfEmpty(0).Average();
                Debug.Log("[BPVP-NEW-FLOOR-BAR] " + name + ": " + shows.ToString("P0") + " of its cell, brightness " + bright.ToString("0.00") + ", at the edge " + edge);
                Check(shows > 0.06f && shows < 0.8f, name + " covers " + shows.ToString("P0") + " of its cell");
                Check(edge == 0, name + " touches the edge at " + edge + " places");
                Check(bright > 0.3f && bright < 0.98f, name + " has a brightness of " + bright);
                for (int k = 0; k < i; k++) Check(cell.Zip(cells[k], Off).Count(d => d > 60) > cell.Length / 120, name + " looks like the picture of " + ItemPictures.NameOf(k));
            }
            return checks;
        }
    }
}
