using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The locked gates and the gate keys on the saved new Floor 1 (Docs/NewFloorMovingBuildPlan.md, task 2).
    public static partial class NewFloorOneAssets
    {
        // A key is found on a walk, not beside the start: the drawing's own rule for keys (FloorOneMapChecks).
        internal const float KeyWalk = 30;

        // Broken, a locked gate lets every body and every ray pass. Its lock boxes hang on both sides of the bars, their
        // keyholes to the player, and nothing stands between a player at the gate and the box. Its picture shows one kind of
        // bars at a time. The caller shows the floor.
        private static void CheckLocks(FloorGateSet set, FloorOneMap map, Func<Bounds, float, (int bodies, int lanes, int rays, int lines)> passing, Action<bool, string> check)
        {
            int locked = 0;
            for (int i = 0; i < set.Count; i++)
            {
                var gate = set.Gates[i];
                if (!gate.Locked) continue;
                locked++;
                var opening = set.Opening(i);
                try
                {
                    set.Apply(i, 0, true); Physics.SyncTransforms();
                    foreach (float height in new[] { 0.3f, 1.2f, 2.1f })
                    {
                        var open = passing(opening, height);
                        check(open.bodies == open.lanes && open.rays == open.lines, gate.Name + " broken lets only " + open.bodies + " of " + open.lanes + " bodies and " + open.rays + " of " + open.lines + " rays pass at " + height + " m");
                    }
                    set.Apply(i, 0); Physics.SyncTransforms();
                    var shut = passing(opening, 1.2f);
                    check(shut.bodies == 0 && shut.rays == 0, gate.Name + " stays open after it was shown broken");
                }
                finally { set.Apply(i, 0); Physics.SyncTransforms(); }

                Transform gateRoot = gate.Bars.parent;
                foreach (var (box, side) in new[] { (gate.Locks.GetChild(0), 1f), (gate.Locks.GetChild(1), -1f) })
                {
                    var local = gateRoot.InverseTransformPoint(box.position);
                    check(local.z * side > 0.03f && local.z * side < 0.1f && local.y > 0.9f && local.y < 1.3f && Vector3.Dot(gateRoot.InverseTransformDirection(box.forward), Vector3.forward * side) > 0.99f,
                        gate.Name + ": " + box.name + " hangs at " + local + " and does not look at its side");
                    var face = box.position + box.forward * 0.04f;
                    var feet = new Vector3(face.x, 0.1f, face.z) + gateRoot.forward * (side * 0.8f);
                    // A body as wide as a player, with a free line to the box and with the gate in reach.
                    bool room = !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
                    var eye = feet + Vector3.up * GateRules.StandEye;
                    check(room && StoneSet.Clear(eye, face) && set.HoldDistance(i, feet, eye, (face - eye).normalized) > 0, gate.Name + ": nobody can stand at " + box.name + " with a free look at it");
                    // The rule's own place of the lock is where the boxes hang. A hand reaches it from here, and not from the other end of
                    // the gate.
                    float width = Mathf.Max(gate.Size.x, gate.Size.z);
                    var end = gateRoot.TransformPoint(0.35f - width / 2, 0, side * 0.8f);
                    check(Mathf.Abs(gateRoot.InverseTransformPoint(set.LockAt(i)).x - local.x) < 0.01f && Mathf.Abs(set.LockAt(i).y - box.position.y) < 0.01f, gate.Name + ": the rule has the lock at " + set.LockAt(i) + " and " + box.name + " hangs at " + box.position);
                    check(set.LockInReach(i, feet) && !set.LockInReach(i, end), gate.Name + ": the lock is in reach at " + box.name + ": " + set.LockInReach(i, feet) + ", and at the other end: " + set.LockInReach(i, end));
                }

                // The picture: straight, bent by one to three punches to either side, broken, and straight again.
                var bars = gate.Bars.GetComponent<Renderer>();
                string Shown() => (bars.enabled ? "straight " : "") + string.Concat(gate.Bends.Select((b, k) => b.gameObject.activeSelf ? "bent " + (k + 1) + " " : "")) + (gate.Bent.gameObject.activeSelf ? "broken" : "");
                float Bow(Transform bent)
                {
                    // How far the bars bow out, on the gate's front (+) or behind it (-).
                    var points = bent.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => gateRoot.InverseTransformPoint(bent.TransformPoint(v)).z).ToArray();
                    return points.Max() > -points.Min() ? points.Max() : points.Min();
                }
                try
                {
                    check(Shown() == "straight ", gate.Name + " does not show straight bars before a round: " + Shown());
                    float before = 0;
                    for (int bend = 1; bend <= GateRules.Punches; bend++)
                        foreach (bool front in new[] { true, false })
                        {
                            set.Show(i, 0, bend, false, front);
                            float bow = Bow(gate.Bends[bend - 1]) * (front ? 1 : -1);
                            check(Shown() == "bent " + bend + " " && bow > before + 0.03f, gate.Name + " after punch " + bend + ": " + Shown() + ", its bars bow " + bow + " m");
                            if (!front) before = bow;
                            set.Show(i, 1, bend, false, front);
                            check(Mathf.Abs(Bow(gate.Bends[bend - 1])) < 0.25f, gate.Name + " pulled up after punch " + bend + " sticks out of the wall piece: " + Bow(gate.Bends[bend - 1]));
                        }
                    foreach (bool front in new[] { true, false })
                    {
                        set.Show(i, 0, GateRules.Punches, true, front);
                        check(Shown() == "broken" && Bow(gate.Bent) * (front ? 1 : -1) > 0.15f, gate.Name + " broken shows " + Shown() + ", its bars bow " + Bow(gate.Bent) + " m");
                    }
                }
                finally { set.Show(i, 0); }
                check(Shown() == "straight " && gate.Bends.All(b => b.localScale == Vector3.one || !b.gameObject.activeSelf), gate.Name + " does not show straight bars again: " + Shown());
                check(gate.Locks.GetComponentsInChildren<Collider>(true).Length == 0 && gate.Bent.GetComponentsInChildren<Collider>(true).Length == 0 && gate.Bars.GetComponentsInChildren<Collider>(true).Length == 0,
                    gate.Name + ": a lock box or a picture of the bars has a collider");
            }
            check(Enumerable.Range(0, set.Count).All(i => set.Gates[i].Locked || !set.LockInReach(i, set.LockAt(i))), "a gate without a lock has one in reach");
            check(locked == 6 && map.bars.Count(b => b.locked) == 6, "the floor has " + locked + " locked gates, not six");
        }

        // The four gate keys (decision 136): hidden before a round, each allowed place far enough from the start and in reach,
        // without a card or a key; every sector has places, and the floor is not valid without a key or without its places.
        private static void CheckKeys(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            var set = floor.Gates; var stones = floor.Stones;
            if (set == null || !set.IsValid || stones == null || !stones.IsValid) return;     // CheckGates and CheckStones have said it
            var owner = SectorOwners(map); var walks = map.OpenWalks();
            check(set.Keys.Length == GateRules.Keys && set.Keys.All(k => !k.gameObject.activeSelf && k.GetComponentsInChildren<Collider>(true).Length == 0), "the gate keys show or have a collider before a round");
            check(set.KeySectors.Length == walks.Count && stones.Spots.Length == walks.Count, "there are " + set.KeySectors.Length + " places for " + walks.Count + " drawn ones");
            var near = Enumerable.Range(0, walks.Count).Where(i => set.KeySectors[i] == 0).Select(i => stones.SpotNames[i]).OrderBy(n => n).ToArray();
            check(near.SequenceEqual(new[] { "Cages", "Wash Block" }), "no key lies in " + string.Join(", ", near) + "; it should be only the two rooms beside the start, Cages and Wash Block");
            HandheldMapAssets.OnLayout(floor, () =>
            {
                for (int i = 0; i < walks.Count; i++)
                {
                    string name = "the key's place " + i + " in " + stones.SpotNames[i];
                    bool far = walks[i].walk > KeyWalk;
                    check(set.KeySectors[i] == (far ? owner[stones.SpotNames[i]] : 0), name + " has sector " + set.KeySectors[i] + ", " + walks[i].walk.ToString("0") + " m from the start");
                    if (!far) continue;
                    Vector3 at = stones.Spot(i); int sides = 0, taken = 0;
                    for (int turn = 0; turn < 8; turn++)
                    {
                        Vector3 feet = at + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f + Vector3.up * 0.1f, eye = feet + Vector3.up * GateRules.StandEye;
                        if (!map.IsFree(FloorOneMap.CellAt(feet)) || Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, BodyRadius, ~0, QueryTriggerInteraction.Ignore) ||
                            !StoneSet.Clear(eye, at + Vector3.up * FloorGateSet.KeyLift)) continue;
                        sides++;
                        var look = new Ray(eye, (at + Vector3.up * FloorGateSet.KeyLift - eye).normalized);
                        if (FloorGateSet.SeesKey(at, look, feet, 0) > 0 && FloorGateSet.SeesKey(at, new Ray(eye, -look.direction), feet, 0) < 0 &&
                            FloorGateSet.SeesKey(at, look, feet + (feet - at).normalized * 2, 0) < 0) taken++;
                    }
                    check(sides > 0 && taken == sides, name + " is reached from " + taken + " of " + sides + " free sides");
                }
            });
            // A copy without a key, a lock box, a bend, the broken bars or its places is not valid.
            var copy = Object.Instantiate(set);
            try
            {
                copy.gameObject.hideFlags = HideFlags.HideAndDontSave;
                check(copy.IsValid, "a copy of the gate set is not valid");
                int g = Enumerable.Range(0, copy.Count).First(i => copy.Gates[i].Locked);
                var whole = copy.Gates[g]; var keys = copy.Keys; var sectors = copy.KeySectors;
                void Without(string what, Func<FloorGateSet.Gate, FloorGateSet.Gate> change)
                {
                    copy.Gates[g] = change(whole);
                    check(!copy.IsValid, "a locked gate without " + what + " is valid");
                    copy.Gates[g] = whole;
                }
                Without("its lock boxes", x => { x.Locks = null; return x; });
                Without("its broken bars", x => { x.Bent = null; return x; });
                Without("one of its bends", x => { x.Bends = x.Bends.Take(2).ToArray(); return x; });
                Without("its stops", x => { x.Stops = null; return x; });
                copy.Keys = keys.Take(3).ToArray(); check(!copy.IsValid, "a floor with three gate keys is valid"); copy.Keys = keys;
                copy.KeySectors = new byte[sectors.Length]; check(!copy.IsValid, "a floor without a place for the gate keys is valid");
                copy.KeySectors = sectors; check(copy.IsValid, "the copy is not valid again");
            }
            finally { Object.DestroyImmediate(copy.gameObject); }
        }

        // Pictures of a locked gate, its bars after each punch, broken, its lock box, the four keys and the hands at a lock (drawn by
        // the game's own GateView), in TestResults/NewFloorKeys.
        [MenuItem("BackroomsPvP/Level/Save Pictures Of The Gate Keys")]
        public static void KeyViews()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-KEYS] FAIL: needs graphics (run without -nographics).");
            EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath, OpenSceneMode.Single);
            var floor = Object.FindAnyObjectByType<RoomTestRun>().Session.Rooms.NewFloorLayout;
            string folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "TestResults", "NewFloorKeys");
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            bool async = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false;
            const int width = 960, height = 540;
            var camera = new GameObject("Key view").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.fieldOfView = 75; camera.nearClipPlane = 0.05f; camera.farClipPlane = 200;
            var torch = FloorOneDraftViews.Flashlight(camera.transform);
            GateView view = null; Transform friend = null; bool silent = ChaseSounds.Silent; ChaseSounds.Silent = true;
            int pictures = 0;
            floor.Preview(true);
            try
            {
                floor.PreviewLight(false);
                var set = floor.Gates; var stones = floor.Stones;
                Object.DestroyImmediate(FloorOneDraftViews.Render(camera, 64, 64));     // the first picture after a start is grey
                void Shoot(string name, Vector3 eye, Vector3 at, bool lit)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); torch.enabled = lit;
                    FloorOneDraftViews.Save(FloorOneDraftViews.Render(camera, width, height), System.IO.Path.Combine(folder, (++pictures).ToString("00") + " " + name.Replace(" / ", " and ") + ".jpg"));
                }
                foreach (int g in Enumerable.Range(0, set.Count).Where(i => set.Gates[i].Locked))
                {
                    var root = set.Gates[g].Bars.parent; string name = set.Gates[g].Name;
                    foreach (int side in new[] { 1, -1 })
                        Shoot(name + (side > 0 ? " from its front" : " from behind"), root.TransformPoint(0.6f * side, 1.65f, 2.2f * side), root.TransformPoint(0, 1.2f, 0), false);
                }
                int one = Enumerable.Range(0, set.Count).First(i => set.Gates[i].Locked);
                var gate = set.Gates[one]; var bars = gate.Bars.parent;
                for (int bend = 1; bend <= GateRules.Punches; bend++)
                {
                    set.Show(one, 0, bend);
                    Shoot("after punch " + bend, bars.TransformPoint(1.4f, 1.65f, 1.6f), bars.TransformPoint(0, 1.2f, 0), false);
                }
                set.Show(one, 0, GateRules.Punches, true);
                Shoot("broken, from its front", bars.TransformPoint(1.4f, 1.65f, 1.9f), bars.TransformPoint(0, 1.2f, 0), false);
                Shoot("broken, from behind", bars.TransformPoint(-0.4f, 1.65f, -2.2f), bars.TransformPoint(0, 1.2f, 0), false);
                set.Show(one, 1, GateRules.Punches);
                Shoot("bent and pulled up", bars.TransformPoint(0.4f, 1.65f, 2.2f), bars.TransformPoint(0, 1.8f, 0), false);
                set.Show(one, 0);
                foreach (int side in new[] { 1, -1 })
                {
                    var box = gate.Locks.GetChild(side > 0 ? 0 : 1);
                    Shoot(side > 0 ? "the lock box" : "the lock box behind", box.position + box.forward * 0.75f + Vector3.up * 0.45f, box.position, false);
                    Shoot((side > 0 ? "the lock box" : "the lock box behind") + " with the flashlight", box.position + box.forward * 0.75f + Vector3.up * 0.45f, box.position, true);
                }
                // The four keys lie side by side in a lit and in a dark place.
                foreach (var (spot, lit) in new[] { (5, false), (3, true) })
                {
                    Vector3 at = stones.Spot(spot);
                    for (int k = 0; k < set.Keys.Length; k++)
                    {
                        set.Keys[k].gameObject.SetActive(true);
                        set.Keys[k].SetPositionAndRotation(at + new Vector3((k - 1.5f) * 0.18f, 0.02f, 0), Quaternion.Euler(0, 20 * k, 0));
                    }
                    Shoot("the keys in " + stones.SpotNames[spot] + ", standing", at + new Vector3(0, 1.65f, -0.9f), at, lit);
                    Shoot("the keys in " + stones.SpotNames[spot] + ", close", at + new Vector3(0, 0.5f, -0.35f), at, lit);
                }

                // The hands. A picture runs its action from the beginning, in steps of a hundredth of a second.
                const ulong own = 7, mate = 1;
                view = new GateView(set, stones);
                friend = new GameObject("Survivor").transform;
                Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BackroomsPvP/Prefabs/LanPlayer.prefab").transform.Find("Body").gameObject, friend).name = "Body";
                GateKeyBoard Keys(ulong carrier, int count, int inLock)
                {
                    var keys = new GateKeyBoard { Active = true };
                    for (int k = 0; k < GateRules.Keys; k++) keys[k] = k < count ? new GateKey { Carrier = carrier, Lock = (byte)(k == 0 ? inLock : 0) } : new GateKey { Carrier = StoneBoard.Nobody, At = stones.Spot(4 + k) };
                    return keys;
                }
                void Work(string name, GateAction action, float seconds, Vector3 from, Vector3 to, ulong who = own, bool lit = false)
                {
                    Vector3 eye = bars.TransformPoint(from), at = bars.TransformPoint(to);
                    var eyes = new StoneEyes { Client = own, View = new Pose(eye, Quaternion.LookRotation(at - eye)) };
                    bool front = from.z > 0, turns = action == GateAction.Unlock;
                    view.Show(default, default, 1, eyes, false, (-1, GateAction.None, 0), _ => null);
                    int steps = Mathf.RoundToInt(seconds * 100);
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i * 0.01f; int punches = 0;
                        while (!turns && punches < GateRules.Punches && t >= GateRules.PunchAt(punches + 1) - 0.0001f) punches++;
                        bool off = turns ? t >= GateRules.UnlockSeconds : t >= GateRules.BreakSeconds, broken = off && !turns;
                        var motion = new GateMotion { Locked = !off, Broken = broken, Punches = (byte)punches };
                        var board = default(GateBoard);
                        for (int g = 0; g < set.Count; g++) board = board.With(g, g == one ? motion : new GateMotion { Locked = set.Gates[g].Locked }, g == one && turns && !off ? t / GateRules.UnlockSeconds : 0);
                        set.Show(one, 0, punches, broken, !front);
                        view.Show(board.WithKey(one, front).WithBow(one, !front), Keys(turns && off ? StoneBoard.Nobody : who, turns ? 1 : 0, turns ? one + 1 : 0), 0.01f, eyes, who == own,
                            off ? (-1, GateAction.None, 0) : (one, action, t), _ => null);
                    }
                    Shoot(name, eye, at, lit);
                    set.Show(one, 0);
                }
                Vector3 lockBox = new Vector3(0.95f, FloorGateSet.LockHeight, 0.06f), atLock = new Vector3(0.75f, 1.65f, 0.95f), atBars = new Vector3(0, 1.65f, 0.95f), middle = new Vector3(0, 1.35f, 0);
                Work("the hand brings the key to the lock", GateAction.Unlock, 0.12f, atLock, lockBox);
                Work("the key is in the lock", GateAction.Unlock, 0.3f, atLock, lockBox);
                Work("the hand turns the key", GateAction.Unlock, 0.65f, atLock, lockBox);
                Work("the key is almost round", GateAction.Unlock, 0.97f, atLock, lockBox);
                Work("the box falls off", GateAction.Unlock, 1.2f, atLock, lockBox);
                Work("the boxes lie on the floor", GateAction.Unlock, 2, new Vector3(0.6f, 1.65f, 1.5f), new Vector3(0.95f, 0, 0.1f));
                Work("a friend turns a key", GateAction.Unlock, 0.65f, new Vector3(0.2f, 1.65f, 1.5f), lockBox, mate);
                Work("the fist comes up", GateAction.Break, 0.3f, atBars, middle);
                Work("the fist winds up", GateAction.Break, 0.87f, atBars, middle);
                Work("the first punch", GateAction.Break, 1.02f, atBars, middle);
                Work("the second punch", GateAction.Break, 2.22f, atBars, middle);
                Work("the third punch", GateAction.Break, 3.42f, atBars, middle);
                Work("the last push", GateAction.Break, 3.99f, atBars, middle);
                Work("the gate is broken, from behind", GateAction.Break, 5, new Vector3(0.3f, 1.65f, -1.4f), new Vector3(0.2f, 1, 0));
                // One key and four keys at a friend's belt, from four sides, before the lit gate.
                foreach (int count in new[] { 1, GateRules.Keys })
                    foreach (var (turn, side) in new[] { (180f, "the front"), (270f, "the left"), (0f, "behind") })
                    {
                        Vector3 eye = bars.TransformPoint(0, 1.65f, 2.6f), feet = bars.TransformPoint(0, 0, 0.9f);
                        friend.SetPositionAndRotation(new Vector3(feet.x, 0, feet.z), Quaternion.LookRotation(-bars.forward) * Quaternion.Euler(0, turn, 0));
                        var board = default(GateBoard);
                        for (int g = 0; g < set.Count; g++) board = board.With(g, new GateMotion { Locked = set.Gates[g].Locked });
                        view.Show(default, default, 1, default, false, (-1, GateAction.None, 0), _ => null);
                        view.Show(board, Keys(mate, count, 0), 1, new StoneEyes { Client = own, View = new Pose(eye, Quaternion.identity) }, true, (-1, GateAction.None, 0), who => who == mate ? friend : null);
                        Shoot((count == 1 ? "a key" : count + " keys") + " at a friend's belt, from " + side, eye, feet + Vector3.up * 0.95f, false);
                    }
            }
            finally
            {
                if (view != null) view.Dispose();
                if (friend != null) Object.DestroyImmediate(friend.gameObject);
                ChaseSounds.Silent = silent;
                foreach (var key in floor.Gates.Keys) key.gameObject.SetActive(false);
                Object.DestroyImmediate(camera.gameObject); ShaderUtil.allowAsyncCompilation = async; floor.Preview(false);
            }
            Debug.Log("[BPVP-NEW-FLOOR-KEYS] " + pictures + " pictures in TestResults/NewFloorKeys");
        }
    }
}
