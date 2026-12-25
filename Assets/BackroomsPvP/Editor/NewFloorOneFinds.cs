using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The things to find on the saved new Floor 1 (Docs/NewFloorFindsBuildPlan.md).
    public static partial class NewFloorOneAssets
    {
        // One hidden model of each kind, every drawn item place in the list, each place in reach from every free side, a find in
        // each nook behind a locked gate, and no valid floor without one of these.
        private static void CheckFinds(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            var set = floor.Finds; var stones = floor.Stones;
            if (set == null || !set.IsValid || stones == null || !stones.IsValid) { check(false, "the new floor has no valid find set"); return; }
            check(set.GetComponentsInChildren<Collider>(true).Length == 0 && set.Pieces.All(p => !p.gameObject.activeSelf), "a find shows or has a collider before a round");
            for (var kind = FindKind.Drink; kind <= FindKind.StunGun; kind++)
            {
                var piece = set.Piece(kind); var size = piece.GetComponent<MeshFilter>().sharedMesh.bounds;
                // It lies on the floor, not in it and not over it, and it is small enough for a hand and large enough to be seen.
                var lies = FindSet.OnFloor(kind, Vector3.zero, 0);
                float low = piece.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => (lies.position + lies.rotation * v).y);
                check(piece.name == "Find " + kind && low > -0.002f && low < 0.02f, piece.name + " lies " + low + " m over the floor");
                check(size.size.magnitude > 0.12f && size.size.magnitude < 0.4f, piece.name + " is " + size.size + " m large");
            }
            var drawn = map.items.Where(i => i.n == "Item").ToArray(); var guns = map.items.Where(i => i.n == "Stun gun spot").ToArray();
            bool Drawn(FloorOneMap.Spot[] list, Vector3[] places) => list.Length == places.Length && list.All(i => places.Any(p => Near(p, new Vector3(i.at[0], 0, i.at[1]))));
            var nook = guns.Where(g => FloorOneDraft.LockedNook(map, g)).ToArray();
            check(nook.Length == 1 && Drawn(drawn.Concat(nook).ToArray(), set.Places), "the finds have " + set.Places.Length + " places for " + drawn.Length + " drawn items and " + nook.Length + " locked place of the gun");
            check(Drawn(guns, set.GunPlaces) && guns.Length == 4, "the stun gun has " + set.GunPlaces.Length + " places for " + guns.Length + " drawn ones");
            check(set.Sure.Select(i => set.PlaceNames[i]).OrderBy(n => n).SequenceEqual(new[] { "Battery locker", "Coal bunker", "Sump" }), "a find lies for sure in " + string.Join(", ", set.Sure.Select(i => set.PlaceNames[i])));
            check(set.GunPlaceNames.Count(n => n == "Battery locker") == 1, "the stun gun's places are in " + string.Join(", ", set.GunPlaceNames));
            HandheldMapAssets.OnLayout(floor, () =>
            {
                foreach (var (at, name) in Enumerable.Range(0, set.Places.Length - 1).Select(i => (set.Place(i), "the find's place " + i + " in " + set.PlaceNames[i]))
                    .Concat(Enumerable.Range(0, set.GunPlaces.Length).Select(i => (set.GunPlace(i), "the stun gun's place in " + set.GunPlaceNames[i]))))
                {
                    int sides = 0, taken = 0;
                    for (int turn = 0; turn < 8; turn++)
                    {
                        Vector3 feet = at + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f + Vector3.up * 0.1f, eye = feet + Vector3.up * GateRules.StandEye, middle = at + Vector3.up * FindSet.Lift;
                        if (!map.IsFree(FloorOneMap.CellAt(feet)) || Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, BodyRadius, ~0, QueryTriggerInteraction.Ignore) || !StoneSet.Clear(eye, middle)) continue;
                        sides++;
                        var look = new Ray(eye, (middle - eye).normalized);
                        if (FindSet.Sees(at, look, feet, 0) > 0 && FindSet.Sees(at, new Ray(eye, -look.direction), feet, 0) < 0 && FindSet.Sees(at, look, feet + (feet - at).normalized * 2, 0) < 0) taken++;
                    }
                    check(sides > 0 && taken == sides, name + " is reached from " + taken + " of " + sides + " free sides");
                    // A find lies on the floor and not in a block, and no body has to stand in it.
                    check(!Physics.CheckBox(at + Vector3.up * 0.12f, new Vector3(0.12f, 0.1f, 0.12f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore), name + " is in a wall or a block");
                }
            });
            var copy = Object.Instantiate(set);
            try
            {
                copy.gameObject.hideFlags = HideFlags.HideAndDontSave;
                check(copy.IsValid && copy.Continues(stones), "a copy of the find set is not valid");
                void Without(string what, Action change, Action back) { change(); check(!copy.IsValid, "a floor without " + what + " is valid"); back(); check(copy.IsValid, "the copy is not valid again after " + what); }
                var pieces = copy.Pieces; var places = copy.Places; var names = copy.PlaceNames; var gunPlaces = copy.GunPlaces; var sure = copy.Sure;
                Without("the stun gun's model", () => copy.Pieces = pieces.Take(3).ToArray(), () => copy.Pieces = pieces);
                Without("a model", () => copy.Pieces = new[] { pieces[0], null, pieces[2], pieces[3] }, () => copy.Pieces = pieces);
                Without("the names of the places", () => copy.PlaceNames = names.Take(5).ToArray(), () => copy.PlaceNames = names);
                Without("places for the stun gun", () => copy.GunPlaces = new Vector3[0], () => copy.GunPlaces = gunPlaces);
                Without("its sure places", () => copy.Sure = null, () => copy.Sure = sure);
                Without("a place of its own for a sure find", () => copy.Sure = new[] { 0, 1 }, () => copy.Sure = sure);
                copy.Places = places.Skip(1).Concat(places.Take(1)).ToArray(); check(!copy.Continues(stones), "places in another order continue the stone puzzle's"); copy.Places = places;
            }
            finally { Object.DestroyImmediate(copy.gameObject); }
        }

        // The wedge's place at every gate: between the last bar and the post, where a survivor on either side reaches it with a free look.
        // And wherever the wedges of a round stand, the monster gets everywhere: it breaks one after another.
        private static void CheckWedges(FloorGateSet set, FloorOneMap map, Action<bool, string> check)
        {
            for (int g = 0; g < set.Count; g++)
            {
                string name = set.Gates[g].Name; var root = set.Gates[g].Bars.parent; float half = Mathf.Max(set.Gates[g].Size.x, set.Gates[g].Size.z) / 2; Vector3 at = set.WedgeAt(g), local = root.InverseTransformPoint(at);
                check(Mathf.Abs(local.x - (half - 0.06f)) < 0.001f && Mathf.Abs(local.z) < 0.001f && local.y > 0.9f && local.y < 1.3f, name + ": the wedge's place is at " + local);
                foreach (float side in new[] { -1f, 1f })
                {
                    var pose = set.WedgePose(g, side > 0, 0); Vector3 end = pose.position - pose.rotation * Vector3.forward * (FindSet.WedgeLength / 2);
                    check(root.InverseTransformPoint(end).z * side > 0.1f && Vector3.Distance(set.WedgePose(g, side > 0, 0.1f).position, pose.position + root.forward * (side * 0.1f)) < 0.001f, name + ": the wedge's thick end is at " + root.InverseTransformPoint(end));
                    Vector3 feet = root.TransformPoint((half - 0.06f) * 0.7f, 0, side * 0.9f), far = root.TransformPoint(-(half - 0.06f) * 0.7f, 0, side * 0.9f), eye = feet + Vector3.up * GateRules.StandEye;
                    bool room = !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                    check(room && StoneSet.Clear(eye, end) && set.HoldDistance(g, feet, eye, (at - eye).normalized) > 0, name + ": nobody can stand at the wedge's place with a free look at it, on side " + side);
                    check(set.WedgeInReach(g, feet) && !set.WedgeInReach(g, far), name + ": the wedge is in reach here: " + set.WedgeInReach(g, feet) + ", and at the far end: " + set.WedgeInReach(g, far));
                }
            }
            check(!set.WedgeInReach(-1, Vector3.zero) && !set.WedgeInReach(set.Count, Vector3.zero), "a wedge's place at no gate is in reach");

            // The parts of the floor that only gates connect.
            var part = new System.Collections.Generic.Dictionary<Vector2Int, int>(); int parts = 0;
            var shut = new System.Collections.Generic.HashSet<Vector2Int>();
            var openings = Enumerable.Range(0, set.Count).Select(set.Opening).ToArray();
            foreach (var cell in map.CarvedCells)
            {
                var middle = FloorOneMap.Centre(cell);
                if (openings.Any(o => Mathf.Abs(middle.x - o.center.x) < o.extents.x && Mathf.Abs(middle.z - o.center.z) < o.extents.z)) shut.Add(cell);
            }
            foreach (var cell in map.CarvedCells)
            {
                if (!map.IsFree(cell) || part.ContainsKey(cell) || shut.Contains(cell)) continue;
                var queue = new System.Collections.Generic.Queue<Vector2Int>(); queue.Enqueue(cell); part[cell] = parts;
                while (queue.Count > 0)
                {
                    var from = queue.Dequeue();
                    foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                        if (map.IsFree(from + step) && !shut.Contains(from + step) && !part.ContainsKey(from + step)) { part[from + step] = parts; queue.Enqueue(from + step); }
                }
                parts++;
            }
            var ends = new (int A, int B)[set.Count];
            for (int g = 0; g < set.Count; g++)
            {
                var across = set.Gates[g].Bars.parent.forward * 0.75f;
                bool a = part.TryGetValue(FloorOneMap.CellAt(openings[g].center + across), out ends[g].A), b = part.TryGetValue(FloorOneMap.CellAt(openings[g].center - across), out ends[g].B);
                check(a && b, set.Gates[g].Name + " has no floor on both sides");
            }
            // The fewest things that the monster has to break between any two parts, with three wedges in any three gates. A locked gate counts too.
            int wedges = FindRules.Dealt(FindKind.Wedge), most = 0, sets = 0; string worst = "";
            int main = Enumerable.Range(0, parts).OrderByDescending(p => part.Values.Count(v => v == p)).First();
            var free = Enumerable.Range(0, set.Count).Where(g => !set.Gates[g].Locked).ToArray();
            check(wedges == 3, "the check is written for three wedges and not for " + wedges);
            for (int i = 0; i < free.Length; i++)
                for (int j = i + 1; j < free.Length; j++)
                    for (int k = j + 1; k < free.Length; k++)
                    {
                        sets++;
                        var cost = Enumerable.Repeat(99, parts).ToArray(); cost[main] = 0;
                        for (int round = 0; round < parts; round++)
                            for (int g = 0; g < set.Count; g++)
                            {
                                int more = set.Gates[g].Locked || g == free[i] || g == free[j] || g == free[k] ? 1 : 0;
                                cost[ends[g].A] = Mathf.Min(cost[ends[g].A], cost[ends[g].B] + more); cost[ends[g].B] = Mathf.Min(cost[ends[g].B], cost[ends[g].A] + more);
                            }
                        int here = ends.Max(e => Mathf.Max(cost[e.A], cost[e.B]));
                        if (here > most) { most = here; worst = set.Gates[free[i]].Name + ", " + set.Gates[free[j]].Name + " and " + set.Gates[free[k]].Name; }
                    }
            check(most >= 1 && most < 4, "with wedges in " + worst + " the monster has to break " + most + " things to get somewhere");
            Debug.Log("[BPVP-NEW-FLOOR-FINDS] " + parts + " parts of the floor between gates, " + sets + " ways to set three wedges; the monster breaks at most " + most + " wedges or locks on its way to any place: " + most * GateRules.BreakSeconds + " s (" + worst + ")");
        }

        // Pictures of each find on the floor and at a belt, and of the hands that use one (drawn by the game's own FindView), in
        // TestResults/NewFloorFinds.
        [MenuItem("BackroomsPvP/Level/Save Pictures Of The Finds")]
        public static void FindViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-FINDS] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorFinds");
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
            const int width = 960, height = 540;
            var camera = new GameObject("Find view").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.fieldOfView = 75; camera.nearClipPlane = 0.05f; camera.farClipPlane = 200;
            var torch = FloorOneDraftViews.Flashlight(camera.transform);
            FindView view = null; StunView stun = null; Transform friend = null; bool silent = ChaseSounds.Silent; ChaseSounds.Silent = true;
            int pictures = 0;
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                var set = floor.Finds; var stones = floor.Stones;
                Object.DestroyImmediate(FloorOneDraftViews.Render(camera, 64, 64));     // the first picture after a start is grey
                void Shoot(string name, Vector3 eye, Vector3 at, bool lit = false)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); torch.enabled = lit;
                    FloorOneDraftViews.Save(FloorOneDraftViews.Render(camera, width, height), System.IO.Path.Combine(folder, (++pictures).ToString("00") + " " + name + ".jpg"));
                }
                const ulong own = 7, mate = 1;
                view = new FindView(set, stones, floor.Gates);
                friend = new GameObject("Survivor").transform;
                Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BackroomsPvP/Prefabs/LanPlayer.prefab").transform.Find("Body").gameObject, friend).name = "Body";
                int First(FindKind kind) => Enumerable.Range(0, FindRules.Total).First(k => FindRules.KindOf(k) == kind);
                FindBoard With(int find, Find what) { var board = new FindBoard { Active = true }; board[find] = what; return board; }

                var dealt = Enumerable.Range(0, FindRules.Total).Select(FindRules.KindOf).Distinct().ToArray();
                // The kinds of a round side by side on the floor, in a lit and in a dark place.
                foreach (int spot in new[] { 5, 3 })
                {
                    Vector3 at = stones.Spot(spot); var board = new FindBoard { Active = true };
                    foreach (var kind in dealt) board[First(kind)] = new Find { State = FindState.Floor, At = at + Vector3.right * (((int)kind - 2.5f) * 0.28f) };
                    view.Show(board, 1, default, _ => default, _ => null);
                    Shoot("the finds in " + stones.SpotNames[spot] + ", standing", at + new Vector3(0, 1.65f, -0.9f), at, spot == 3);
                    if (spot == 3) Shoot("the finds in " + stones.SpotNames[spot] + ", from 4 m", at + new Vector3(0, 1.65f, -4), at, spot == 3);
                    Shoot("the finds in " + stones.SpotNames[spot] + ", close", at + new Vector3(0, 0.45f, -0.5f), at, spot == 3);
                }

                // Before the eyes and at a friend, in the lit Cell Row. A picture runs its action from the beginning.
                Vector3 stand = new Vector3(20, floor.transform.position.y, 74) + Vector3.right * floor.transform.position.x + Vector3.forward * floor.transform.position.z;
                void Use(string name, FindKind kind, float seconds, float whole, ulong who = own, float turn = 180, ulong? patient = null)
                {
                    int find = First(kind); Vector3 eye = stand + Vector3.up * 1.65f;
                    var eyes = EyesOf(own, eye, Vector3.right, who == own ? HandRules.Of(find) : HandRules.Empty);
                    friend.SetPositionAndRotation(stand + Vector3.right * 1.5f, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(0, turn, 0));
                    view.Show(default, 1, default, _ => default, _ => null);
                    var belt = With(find, new Find { State = FindState.Belt, Carrier = who });
                    view.Show(belt, 1, eyes, _ => default, c => c == mate ? friend : null);
                    for (int i = 0; i * 0.01f <= seconds; i++)
                    {
                        float t = i * 0.01f; bool over = t >= whole;
                        view.Show(over ? With(find, default) : belt, 0.01f, eyes, c => c == who && !over ? new FindInHands { Kind = kind, Find = find, Seconds = t, For = patient ?? who } : default, c => c == mate ? friend : null);
                    }
                    Shoot(name, eye, eye + (who == own ? Vector3.right : new Vector3(1, -0.12f, 0)));
                }
                foreach (float t in new[] { 0.12f, 0.35f, 0.6f, 1.1f, 1.62f }) Use("the own can after " + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s", FindKind.Drink, t, FindRules.DrinkSeconds);
                foreach (var (turn, side) in new[] { (180f, "the front"), (270f, "the left"), (90f, "the right") })
                {
                    Use("a friend opens a can, from " + side, FindKind.Drink, 0.35f, FindRules.DrinkSeconds, mate, turn);
                    Use("a friend drinks, from " + side, FindKind.Drink, 1.1f, FindRules.DrinkSeconds, mate, turn);
                }
                foreach (float t in new[] { 0.15f, 0.5f, 1.2f, 2.6f, 4.9f, 5.12f }) Use("the own arm after " + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s", FindKind.Bandage, t, FindRules.BandageSeconds);
                foreach (float t in new[] { 0.5f, 1.3f, 2.4f })
                {
                    string after = " after " + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s";
                    Use("a friend's arm" + after, FindKind.Bandage, t, FindRules.FriendBandageSeconds, own, 180, mate);
                    Use("a friend winds at the own arm" + after, FindKind.Bandage, t, FindRules.FriendBandageSeconds, mate, 180, own);
                }
                foreach (var (turn, side) in new[] { (180f, "the front"), (270f, "the left"), (90f, "the right") }) Use("a friend winds a bandage, from " + side, FindKind.Bandage, 2.6f, FindRules.BandageSeconds, mate, turn);
                // Two finds at a friend's belt.
                foreach (var (one, two) in new[] { (First(FindKind.Drink), First(FindKind.Drink) + 1), (First(FindKind.Bandage), First(FindKind.StunGun)), (First(FindKind.Wedge), First(FindKind.Drink)) })
                    foreach (var (turn, side) in new[] { (180f, "the front"), (0f, "behind"), (90f, "the right") })
                    {
                        friend.SetPositionAndRotation(stand + Vector3.right * 1.5f, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(0, turn, 0));
                        var pair = With(one, new Find { State = FindState.Belt, Carrier = mate }); pair[two] = new Find { State = FindState.Belt, Carrier = mate, Loop = 1 };
                        view.Show(pair, 1, EyesOf(own, stand + Vector3.up * 1.65f, Vector3.right, HandRules.Empty), _ => default, c => c == mate ? friend : null);
                        Shoot("finds " + one + " and " + two + " at a friend's belt, from " + side, stand + Vector3.up * 1.65f, stand + Vector3.up * 1.65f + new Vector3(1, -0.4f, 0));
                    }
                // A wedge at a gate: the own hand that brings it, knocks it in and pulls it out, a friend's wedge that goes in, the monster's punches in it, and
                // its splinters on the floor.
                {
                    int find = First(FindKind.Wedge); const int gate = 0; var gates = floor.Gates; var root = gates.Gates[gate].Bars.parent; float along = gates.WedgeAt(gate).x;
                    string S(float t) => t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    Vector3 Feet(float side, float back, float off = 0) => root.TransformPoint(root.InverseTransformPoint(gates.WedgeAt(gate)).x * 0.7f - off, 0, side * back);
                    void Gate(string name, GateAction action, float seconds, float side, bool front, byte hits = 0)
                    {
                        Vector3 eye = Feet(side, 0.8f) + Vector3.up * 1.65f, at = gates.WedgeAt(gate);
                        var eyes = EyesOf(own, eye, at - eye, action == GateAction.WedgeIn ? HandRules.Of(find) : HandRules.Empty); bool goesIn = action == GateAction.WedgeIn;
                        var board = With(find, goesIn ? new Find { State = FindState.Belt, Carrier = own } : new Find { State = FindState.Gate, Gate = gate, Front = front, Hits = hits });
                        view.Show(default, 1, default, _ => default, _ => null); view.Show(board, 1, eyes, _ => default, _ => null);
                        for (int i = 0; i * 0.01f <= seconds; i++)
                        {
                            float t = i * 0.01f;
                            view.Show(board, 0.01f, eyes, c => goesIn && c == own ? new FindInHands { Kind = FindKind.Wedge, Find = find, Seconds = t, For = gate } : default, _ => null, action == GateAction.None ? default : (gate, action, t));
                        }
                        Shoot(name, eye, at, true);
                    }
                    foreach (float t in new[] { 0.12f, 0.3f, 0.6f, 0.72f, 1.0f, 1.45f }) Gate("a wedge goes in, after " + S(t) + " s", GateAction.WedgeIn, t, 1, true);
                    foreach (float t in new[] { 0.3f, 0.9f }) { Gate("a wedge comes out, after " + S(t) + " s", GateAction.WedgeOut, t, 1, true); Gate("a wedge comes out from the other side, after " + S(t) + " s", GateAction.WedgeOut, t, -1, true); }
                    foreach (byte hits in new byte[] { 0, 1, 2, 3 }) foreach (float side in new[] { 1f, -1f }) Gate("a wedge with " + hits + " punches, from " + (side > 0 ? "the front" : "behind"), GateAction.None, 0.1f, side, true, hits);
                    // From a few steps away, and a friend who knocks one in.
                    Shoot("a wedged gate from 3 m", Feet(1, 3, 0.6f) + Vector3.up * 1.65f, gates.WedgeAt(gate) - root.right * 0.5f, true);
                    friend.SetPositionAndRotation(Feet(1, 0.8f), Quaternion.LookRotation(-root.forward));
                    var mates = With(find, new Find { State = FindState.Belt, Carrier = mate });
                    view.Show(default, 1, default, _ => default, _ => null);
                    for (int i = 0; i <= 60; i++) { float t = i * 0.01f; view.Show(mates, 0.01f, new StoneEyes { Client = own }, _ => new FindInHands { Kind = FindKind.Wedge, Find = find, Seconds = t, For = gate }, _ => friend); }
                    Shoot("a friend knocks a wedge in", Feet(1, 0.45f, 1.5f) + Vector3.up * 1.65f, gates.WedgeAt(gate), true);
                    // Broken: it falls and lies there.
                    friend.position = stand;
                    view.Show(With(find, new Find { State = FindState.Gate, Gate = gate, Front = true, Hits = 3 }), 1, new StoneEyes { Client = own }, _ => default, _ => null);
                    for (int i = 0; i < 100; i++) view.Show(new FindBoard { Active = true }, 0.01f, new StoneEyes { Client = own }, _ => default, _ => null);
                    Shoot("a broken wedge on the floor", Feet(1, 1.4f) + Vector3.up * 1.65f, Feet(1, 0) + Vector3.up * 0.1f, true);
                }
                // The stun gun: the own hand that raises it, a friend's raised gun, the bolt, and the sparks on a monster in the light and in the dark.
                foreach (float t in new[] { 0.06f, 0.14f, 0.3f }) Use("the own stun gun after " + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s", FindKind.StunGun, t, 9);
                foreach (var (turn, side) in new[] { (180f, "the front"), (270f, "the left"), (90f, "the right") }) Use("a friend raises the stun gun, from " + side, FindKind.StunGun, 0.6f, 9, mate, turn);
                {
                    int find = First(FindKind.StunGun); stun = new StunView(set);
                    Vector3 dark = stones.Spot(3); dark.y = stand.y;
                    foreach (bool lit in new[] { true, false })
                    {
                        Vector3 eye = (lit ? stand : dark + Vector3.back * 3.2f) + Vector3.up * 1.65f, way = lit ? Vector3.right : Vector3.forward; string where = lit ? ", in the light" : ", in the dark";
                        var eyes = EyesOf(own, eye, way, HandRules.Of(find)); var board = With(find, new Find { State = FindState.Belt, Carrier = own });
                        friend.SetPositionAndRotation(eye + way * 3.2f + Vector3.down * 1.65f, Quaternion.LookRotation(-way));
                        view.Show(default, 1, default, _ => default, _ => null);
                        for (int i = 0; i < 40; i++) view.Show(board, 0.01f, eyes, _ => new FindInHands { Kind = FindKind.StunGun, Find = find, Seconds = i * 0.01f, For = own }, _ => null);
                        stun.Shoot(view.Muzzle(find), friend, Vector3.up * 1.3f - way * 0.35f); stun.Show(0.03f, friend, 3);
                        Shoot("the bolt" + where, eye, eye + way);
                        view.Show(default, 1, default, _ => default, _ => null); stun.Show(1, null, 0);
                        foreach (float left in new[] { 2.4f, 0.5f })
                        {
                            stun.Show(0.31f, friend, left);
                            Shoot("sparks on the monster with " + left.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s left" + where, eye, eye + way + Vector3.down * 0.1f);
                        }
                        stun.Show(1, null, 0);
                    }
                }
                foreach (var kind in dealt)
                    foreach (var (turn, side) in new[] { (180f, "the front"), (90f, "the right"), (0f, "behind") })
                    {
                        friend.SetPositionAndRotation(stand + Vector3.right * 2, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(0, turn, 0));
                        view.Show(default, 1, default, _ => default, _ => null);
                        view.Show(With(First(kind), new Find { State = FindState.Belt, Carrier = mate }), 1, new StoneEyes { Client = own }, _ => default, _ => friend);
                        Shoot("a friend with " + FindSet.NameOf(kind) + ", from " + side, stand + Vector3.up * 1.65f, friend.position + Vector3.up * 0.95f);
                    }
            }
            finally
            {
                if (stun != null) stun.Dispose();
                if (view != null) view.Dispose();
                if (friend != null) Object.DestroyImmediate(friend.gameObject);
                Object.DestroyImmediate(camera.gameObject);
                ChaseSounds.Silent = silent; ShaderUtil.allowAsyncCompilation = async;
                floor.Preview(false);
            }
            Debug.Log("[BPVP-NEW-FLOOR-FINDS] " + pictures + " pictures in " + folder);
        }
    }
}
