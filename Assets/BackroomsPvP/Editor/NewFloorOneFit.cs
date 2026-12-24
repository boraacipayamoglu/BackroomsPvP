using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The new Floor 1 in the game, steps 1c and 1d (Docs/NewFloorBuildPlan.md): what a round needs fits the floor's walls.
    // The exit closes the drawn door and its landing is a room of the floor and Holding lies in the Holding room. Decision 130:
    // no security card, no card doors, no code terminal and no clues; each drawn card opening is a plain, empty doorway.
    // Each camera hangs on its wall bracket and sees its subject and its lamp; the Security seat, the switch and the fuse
    // hang on walls with a place in front; the slow zone lies on one piece of free floor.
    public static partial class NewFloorOneAssets
    {
        internal const string LandingRoom = "Exit landing";
        // The landing beyond the exit door: as wide as the drawn door, as long and high as the exit's own landing walls.
        internal const float LandingDepth = 4.5f, LandingHeight = 3f;
        // The closed exit door's face lies this far behind the wall's line, so it does not flicker against the wall.
        private const float ExitInset = 0.02f, BodyRadius = 0.3f;

        // The drawing as the game builds it: with the landing beyond the exit door, a room only the game has. The test floor
        // ends at the door (the stone puzzle opens it), so the drawing itself has no landing.
        internal static FloorOneMap GameMap()
        {
            var map = FloorOneMap.Load();
            var door = map.exitdoor[0];
            if (door.side != "E")
                throw new InvalidOperationException("The exit landing is built beyond a door in an east wall; the drawn exit door is on side " + door.side + ".");
            var hall = map.RoomAt(FloorOneMap.CellAt(new Vector3(door.r[2] - FloorOneMap.Cell / 2, 0, (door.r[1] + door.r[3]) / 2)));
            if (hall == null) throw new InvalidOperationException("The drawn exit door does not lie in a room.");
            return map.With(new FloorOneMap.Room
                { n = LandingRoom, color = hall.color, light = hall.light, r = new[] { door.r[2], door.r[1], door.r[2] + LandingDepth, door.r[3] }, h = LandingHeight });
        }

        // The room build's check that the round's objects fit the floor. It shows the floor, looks with the physics a body
        // and a view meet in the game, and puts everything back. All failures come in one message. Writes nothing.
        // The gates (decision 131). Closed: no body passes on any lane and no ray passes at any height, every 5 cm across the
        // opening, so nothing reaches between the bars. Fully up: bodies and rays pass. Half up: a ray passes under the bars
        // and stops at them. The six locked gates stand closed in the same way. The floor shows only for the look.
        private static void CheckGates(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            const int bodies = ~0;
            int views = Physics.DefaultRaycastLayers;
            var set = floor.Gates;
            if (set == null || !set.IsValid) { check(false, "the new floor has no valid gate set"); return; }
            HandheldMapAssets.OnLayout(floor, () =>
            {
                // From 0.9 m before the opening's middle line to 0.9 m behind it, `off` metres along the opening.
                bool Body(Bounds opening, bool alongX, float off)
                {
                    Vector3 along = alongX ? Vector3.right : Vector3.forward, across = alongX ? Vector3.forward : Vector3.right;
                    var from = new Vector3(opening.center.x, 0.1f, opening.center.z) + along * off - across * 0.9f;
                    return !Physics.CheckCapsule(from + Vector3.up * 0.4f, from + Vector3.up * 1.5f, BodyRadius, bodies, QueryTriggerInteraction.Ignore) &&
                        !Physics.CapsuleCast(from + Vector3.up * 0.4f, from + Vector3.up * 1.5f, BodyRadius, across, 1.8f, bodies, QueryTriggerInteraction.Ignore);
                }
                bool Ray(Bounds opening, bool alongX, float off, float height)
                {
                    Vector3 along = alongX ? Vector3.right : Vector3.forward, across = alongX ? Vector3.forward : Vector3.right;
                    var from = new Vector3(opening.center.x, height, opening.center.z) + along * off - across * 0.6f;
                    return !Physics.Raycast(from, across, 1.2f, views, QueryTriggerInteraction.Ignore) &&
                        !Physics.Raycast(from + across * 1.2f, -across, 1.2f, views, QueryTriggerInteraction.Ignore);
                }
                // How many of the lanes a body passes and how many of the rays pass at this height.
                (int bodies, int lanes, int rays, int lines) Passing(Bounds opening, float height)
                {
                    bool alongX = opening.size.x > opening.size.z;
                    float width = alongX ? opening.size.x : opening.size.z;
                    int passed = 0, lanes = 0, rays = 0, lines = 0;
                    foreach (float lane in new[] { -(width / 2 - BodyRadius - 0.12f), 0, width / 2 - BodyRadius - 0.12f }) { lanes++; if (Body(opening, alongX, lane)) passed++; }
                    for (float off = -(width / 2 - 0.08f); off <= width / 2 - 0.08f + 0.0001f; off += 0.05f) { lines++; if (Ray(opening, alongX, off, height)) rays++; }
                    return (passed, lanes, rays, lines);
                }
                for (int i = 0; i < set.Count; i++)
                {
                    string name = set.Gates[i].Name;
                    var opening = set.Opening(i);
                    try
                    {
                        foreach (float height in new[] { 0.3f, 1.2f, 2.1f })
                        {
                            var closed = Passing(opening, height);
                            check(closed.bodies == 0 && closed.rays == 0, name + " closed lets " + closed.bodies + " bodies and " + closed.rays + " of " + closed.lines + " rays pass at " + height + " m");
                        }
                        // A player 0.9 m before the gate, on either side, takes hold of it. Through a wall nobody does.
                        bool gateAlongX = opening.size.x > opening.size.z;
                        Vector3 gateAcross = gateAlongX ? Vector3.forward : Vector3.right;
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var feet = new Vector3(opening.center.x, 0.1f, opening.center.z) + gateAcross * (0.9f * side);
                            Vector3 eye = feet + Vector3.up * GateRules.StandEye, look = -gateAcross * side;
                            float distance = set.HoldDistance(i, feet, eye, look);
                            check(distance > 0.45f && set.Clear(i, eye, look, distance), name + " cannot be taken from " + feet + ": distance " + distance);
                            var wall = new GameObject("Test wall", typeof(BoxCollider));
                            try
                            {
                                wall.transform.position = eye + look * 0.4f;
                                wall.transform.localScale = gateAlongX ? new Vector3(1, 1, 0.05f) : new Vector3(0.05f, 1, 1);
                                Physics.SyncTransforms();
                                check(!set.Clear(i, eye, look, distance), name + " can be taken through a wall from " + feet);
                            }
                            finally { UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms(); }
                        }
                        set.Apply(i, 1); Physics.SyncTransforms();
                        var open = Passing(opening, 1.2f);
                        check(open.bodies == open.lanes && open.rays == open.lines, name + " fully up lets only " + open.bodies + " of " + open.lanes + " bodies and " + open.rays + " of " + open.lines + " rays pass");
                        set.Apply(i, 0.5f); Physics.SyncTransforms();
                        var low = Passing(opening, 0.3f); var high = Passing(opening, 2.1f);
                        check(low.bodies == 0 && low.rays == low.lines && high.rays == 0, name + " half up: " + low.bodies + " bodies pass, " + low.rays + " of " + low.lines +
                            " rays pass under the bars, " + high.rays + " pass at the bars");
                    }
                    finally { set.Apply(i, 0); set.Show(i, 0); Physics.SyncTransforms(); }
                }
                foreach (var bar in map.bars.Where(b => b.locked))
                {
                    var opening = new Bounds(new Vector3((bar.r[0] + bar.r[2]) / 2, GateRules.Height / 2, (bar.r[1] + bar.r[3]) / 2),
                        new Vector3(bar.r[2] - bar.r[0], GateRules.Height, bar.r[3] - bar.r[1]));
                    var closed = Passing(opening, 1.2f);
                    check(closed.bodies == 0 && closed.rays == 0, "the locked gate " + bar.n + " lets " + closed.bodies + " bodies and " + closed.rays + " rays pass");
                }
            });
        }

        // The stone puzzle's pieces (Docs/NewFloorStonesBuildPlan.md): every wall can be searched from in front of it and not
        // through it, the sheet can lie and be taken at each of its places, and nothing shows or stops a body before a round.
        private static void CheckStones(JourneyFloorLayout floor, FloorOneMap map, Action<bool, string> check)
        {
            const int bodies = ~0;
            const float eyeHeight = 1.65f;
            var set = floor.Stones;
            if (set == null || !set.IsValid) { check(false, "the new floor has no valid stone set"); return; }
            HandheldMapAssets.OnLayout(floor, () =>
            {
                bool Room(Vector3 feet) => map.IsFree(FloorOneMap.CellAt(feet)) &&
                    !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, BodyRadius, bodies, QueryTriggerInteraction.Ignore);
                check(set.GetComponentsInChildren<Collider>(true).Length == 0, "a piece of the stone puzzle has a collider");
                check(set.Places.Length == map.stones.Length, "the saved floor has " + set.Places.Length + " stone walls for " + map.stones.Length + " drawn ones");
                var nothing = new StoneBoard { Active = true, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody, GlassesCarrier = StoneBoard.Nobody, Doer = StoneBoard.Nobody,
                    SheetAt = Vector3.down * 100, GlassesAt = Vector3.down * 100 };
                for (int i = 0; i < set.Places.Length && i < map.stones.Length; i++)
                {
                    var place = set.Places[i]; string name = "the stone wall in " + map.stones[i].n;
                    var (foot, into) = map.Wall(map.stones[i]);
                    check(Vector3.Distance(place.position, set.transform.TransformPoint(foot)) < 0.001f && Vector3.Angle(place.forward, -into) < 0.05f &&
                        set.PlaceNames[i] == map.stones[i].n, name + " does not stand at its drawn wall");
                    foreach (string piece in StoneSet.HiddenPieces)
                        check(!place.Find(piece).gameObject.activeSelf, name + " shows its " + piece + " before a round");
                    foreach (float off in new[] { -1f, 0, 1f })
                    {
                        // From one metre in front of the wall, a look at the wall searches this wall.
                        Vector3 feet = place.TransformPoint(off, 0.1f, -1), eye = feet + Vector3.up * eyeHeight, at = place.TransformPoint(off, 1.2f, 0);
                        var view = new Ray(eye, (at - eye).normalized);
                        var aim = set.Aim(nothing, StoneThing.None, StoneAct.None, view, feet, null, 0);
                        check(Room(feet), name + " has no standing room " + off + " m along it");
                        check(aim.Act == StoneAct.Search && aim.A == i && set.Reaches(nothing, StoneAct.Search, i, 0, view, feet, null),
                            name + " cannot be searched from one metre in front, " + off + " m along it: " + aim.Act + " " + aim.A);
                        // From three metres away it is out of reach, also with the host's slack.
                        Vector3 far = place.TransformPoint(off, 0.1f, -3), farEye = far + Vector3.up * eyeHeight;
                        var farView = new Ray(farEye, (at - farEye).normalized);
                        check(set.Aim(nothing, StoneThing.None, StoneAct.None, farView, far, null, 0).Act == StoneAct.None &&
                            !set.Reaches(nothing, StoneAct.Search, i, 0, farView, far, null), name + " can be searched from three metres away");
                        // From behind the wall nothing reaches it.
                        Vector3 behind = place.TransformPoint(off, 0.1f, 1), behindEye = behind + Vector3.up * eyeHeight;
                        var behindView = new Ray(behindEye, (at - behindEye).normalized);
                        check(set.Aim(nothing, StoneThing.None, StoneAct.None, behindView, behind, null, 0).Act == StoneAct.None &&
                            !set.Reaches(nothing, StoneAct.Search, i, 0, behindView, behind, null), name + " can be searched from behind");
                    }
                    // With the pipe out, the sheet is laid down there, and each corner square can be cut and pulled from the sheet's foot.
                    var open = nothing; open.Pipe = (byte)(i + 1); open.SheetCarrier = 7;
                    Vector3 stand = place.TransformPoint(0, 0.1f, -1), standEye = stand + Vector3.up * eyeHeight;
                    var wallView = new Ray(standEye, (place.TransformPoint(0, 1.2f, 0) - standEye).normalized);
                    check(set.Aim(open, StoneThing.Sheet, StoneAct.None, wallView, stand, null, 0).Act == StoneAct.LayDown &&
                        set.Reaches(open, StoneAct.LayDown, 0, 0, wallView, stand, null), "the sheet cannot be laid down at " + name);
                    foreach (bool hanging in new[] { false, true })
                    {
                        var sheet = open; sheet.Sheet = hanging ? SheetState.Hanging : SheetState.OnFloor; sheet.SheetCarrier = StoneBoard.Nobody; sheet.Holes = ulong.MaxValue * (hanging ? 1ul : 0);
                        var pose = set.SheetPose(place, hanging);
                        Vector3 from = place.TransformPoint(0, 0.1f, hanging ? -1.2f : -2.3f), fromEye = from + Vector3.up * eyeHeight;
                        foreach (int column in new[] { 0, 7 })
                            foreach (int row in new[] { 0, 7 })
                            {
                                var square = pose.position + pose.rotation * StoneSet.SquareMiddle(column, row);
                                var look = new Ray(fromEye, (square - fromEye).normalized);
                                var aim = set.Aim(sheet, StoneThing.None, StoneAct.None, look, from, null, 0);
                                var wanted = hanging ? StoneAct.Pull : StoneAct.Cut;
                                check(aim.Act == wanted && aim.A == column && aim.B == row && set.Reaches(sheet, wanted, column, row, look, from, null),
                                    "square " + column + " " + row + " of the " + (hanging ? "hanging" : "lying") + " sheet at " + name + " is out of reach: " + aim.Act + " " + aim.A + " " + aim.B);
                                check(!set.Reaches(sheet, wanted, 7 - column, 7 - row, look, from, null), "the host takes a look at one corner of the sheet at " + name + " for the opposite corner");
                            }
                    }
                }
                // Whatever a survivor's own computer offers, the host takes: the same stand and the same look.
                int offered = 0;
                for (int i = 0; i < set.Places.Length; i++)
                {
                    var place = set.Places[i]; string name = "the stone wall in " + set.PlaceNames[i];
                    var open = nothing; open.Pipe = (byte)(i + 1); open.SheetCarrier = 7;
                    var lying = open; lying.Sheet = SheetState.OnFloor; lying.SheetCarrier = StoneBoard.Nobody; lying.Holes = 1;
                    var hanging = lying; hanging.Sheet = SheetState.Hanging; hanging.Holes = ulong.MaxValue;
                    Pose onFloor = set.SheetPose(place, false), onWall = set.SheetPose(place, true);
                    var looks = new List<Vector3>();
                    foreach (float x in new[] { -1.4f, 0, 1.4f }) foreach (float y in new[] { 0.3f, 1.2f, 2.3f }) looks.Add(place.TransformPoint(x, y, 0));
                    foreach (float x in new[] { -0.95f, -0.5f, 0, 0.5f, 0.95f })
                        foreach (float y in new[] { -0.95f, -0.5f, 0, 0.5f, 0.95f })
                        { looks.Add(onFloor.position + onFloor.rotation * new Vector3(x, y, 0)); looks.Add(onWall.position + onWall.rotation * new Vector3(x, y, 0)); }
                    int refused = 0; string first = null;
                    foreach (float x in new[] { -3.4f, -2, -1, 0, 1, 2, 3.4f })
                        foreach (float z in new[] { -0.6f, -1.2f, -2.4f, -3.2f, -3.6f, -4.4f })
                        {
                            Vector3 feet = place.TransformPoint(x, 0.1f, z), eye = feet + Vector3.up * eyeHeight;
                            if (!Room(feet)) continue;
                            foreach (var look in looks)
                                foreach (var (board, carrying) in new[] { (nothing, StoneThing.None), (open, StoneThing.Sheet), (lying, StoneThing.None), (hanging, StoneThing.None) })
                                {
                                    var view = new Ray(eye, (look - eye).normalized);
                                    var aim = set.Aim(board, carrying, StoneAct.None, view, feet, null, 0);
                                    if (aim.Act == StoneAct.None) continue;
                                    offered++;
                                    if (set.Reaches(board, aim.Act, aim.A, aim.B, view, feet, null)) continue;
                                    refused++;
                                    if (first == null) first = aim.Act + " from " + x + ", " + z + " m at the wall";
                                }
                        }
                    check(refused == 0, "at " + name + " the host refuses " + refused + " acts that the survivor's own computer offers; the first: " + first);
                }
                check(offered > 500, "the stands and looks at the stone walls offer only " + offered + " acts");
                var drawn = map.OpenItems();
                check(set.Spots.Length == StoneRules.Spots && drawn.Count == StoneRules.Spots, "the sheet has " + set.Spots.Length + " places, the drawing " + drawn.Count);
                for (int i = 0; i < set.Spots.Length && i < drawn.Count; i++)
                {
                    var spot = set.Spot(i); string name = "the sheet's place " + i + " at " + spot;
                    check(Vector3.Distance(set.Spots[i], new Vector3(drawn[i].at[0], 0, drawn[i].at[1])) < 0.001f && map.IsFree(FloorOneMap.CellAt(spot)) &&
                        Physics.Raycast(spot + Vector3.up * 0.5f, Vector3.down, out var ground, 1f, bodies, QueryTriggerInteraction.Ignore) && ground.point.y < 0.05f,
                        name + " is not a drawn item place on free floor");
                    // Somebody who stands 0.9 m away takes it with a look at its middle.
                    var lying = nothing; lying.SheetAt = spot;
                    bool taken = false;
                    for (int turn = 0; turn < 8 && !taken; turn++)
                    {
                        Vector3 feet = spot + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f + Vector3.up * 0.1f, eye = feet + Vector3.up * eyeHeight;
                        var view = new Ray(eye, (spot + Vector3.up * 0.4f - eye).normalized);
                        taken = Room(feet) && set.Aim(lying, StoneThing.None, StoneAct.None, view, feet, null, 0).Thing == StoneThing.Sheet &&
                            set.Sees(lying, StoneThing.Sheet, view, feet, 0) >= 0;
                    }
                    check(taken, name + " cannot be taken from 0.9 m away on any side");
                }
                check(!set.Sheet.Find("Roll").gameObject.activeSelf && !set.Sheet.Find("Flat").gameObject.activeSelf, "the sheet shows before a round");
                check(set.Trail.Cast<Transform>().All(mark => !mark.gameObject.activeSelf), "a mark of the trail shows before a round");
            });
        }

        internal static void CheckFit(RoomTestRun run, FloorOneMap map)
        {
            var rooms = run.Session.Rooms;
            var floor = rooms.NewFloorLayout;
            var failures = new List<string>();
            int checks = 0;
            void Check(bool ok, string what) { checks++; if (!ok) failures.Add(what); }
            // A body stops at everything solid, also at the Ignore Raycast layer (wall pieces, gate bars); a view does not.
            const int bodies = ~0;
            int views = Physics.DefaultRaycastLayers;
            var up = Vector3.up;
            // A wall's collider lies this far behind its visible face (the drawn line).
            const float wallInset = (FloorOneMap.Cell - FloorOneMap.WallThickness) / 2;

            HandheldMapAssets.OnLayout(floor, () =>
            {
                string RoomOf(Vector3 p) { var room = map.RoomAt(FloorOneMap.CellAt(p)); return room != null ? room.n : "solid rock"; }
                Vector3 Feet(Vector3 p) => new Vector3(p.x, 0.1f, p.z);
                // A standing body: drawn free floor, the floor under it, a ceiling over it, nothing in it.
                bool Stands(Vector3 p)
                {
                    var feet = Feet(p);
                    return map.IsFree(FloorOneMap.CellAt(feet)) &&
                        Physics.Raycast(feet + up * 0.5f, Vector3.down, 1f, bodies, QueryTriggerInteraction.Ignore) &&
                        Physics.Raycast(feet + up * 0.5f, up, FloorOneMap.MaxCeiling + 1, bodies, QueryTriggerInteraction.Ignore) &&
                        !Physics.CheckCapsule(feet + up * 0.4f, feet + up * 1.5f, BodyRadius, bodies, QueryTriggerInteraction.Ignore);
                }
                // A body walks straight from one place to the other.
                bool Walks(Vector3 from, Vector3 to)
                {
                    from = Feet(from); to = Feet(to);
                    var low = from + up * 0.4f; var high = from + up * 1.5f; var step = to - from;
                    return !Physics.CheckCapsule(low, high, BodyRadius, bodies, QueryTriggerInteraction.Ignore) &&
                        !Physics.CapsuleCast(low, high, BodyRadius, step.normalized, step.magnitude, bodies, QueryTriggerInteraction.Ignore);
                }
                // A box hangs on a wall: behind both ends and the middle its back is on drawn free floor (in front of the visible
                // face) and at most 3 cm from that face, and nothing stands in the board. A wall's collider lies 4 cm behind its
                // face; a ceiling-high block's face is its collider. The answer says what is wrong, or nothing.
                // The same for a box the game builds when it runs (the Security seat, the switch, the fuse): its size along
                // its own right, up and front.
                string HangsBox(Vector3 centre, Vector3 size, Quaternion turn, Vector3 front, Func<Collider, bool> own)
                {
                    var right = turn * Vector3.right;
                    foreach (float o in new[] { -(size.x / 2 - 0.05f), 0, size.x / 2 - 0.05f })
                    {
                        if (!Physics.Raycast(centre + right * o, -front, out var wall, size.z / 2 + wallInset + 0.03f, views, QueryTriggerInteraction.Ignore))
                            return "no wall behind it at " + (centre + right * o);
                        if (wall.distance < size.z / 2 - 0.005f || own(wall.collider) ||
                            !map.IsFree(FloorOneMap.CellAt(centre + right * o - front * (size.z / 2 - 0.001f))))
                            return "it stands in " + wall.collider.name + " (" + wall.distance.ToString("0.000") + " m behind its middle)";
                    }
                    var inside = Physics.OverlapBox(centre, size / 2 - Vector3.one * 0.005f, turn, bodies, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !own(c));
                    return inside != null ? inside.name + " stands in it" : null;
                }

                // The exit: the closed door fills the drawn opening, behind it lies the landing room, and the open door lets a body in.
                var exit = run.Exit;
                var leaf = exit.DoorLeaf.GetComponent<BoxCollider>();
                var drawnDoor = map.exitdoor[0];
                var (foot, into) = map.Wall(drawnDoor);
                var along = Vector3.Cross(up, into);
                float half = (FloorOneMap.SideOf(drawnDoor).x != 0 ? drawnDoor.r[3] - drawnDoor.r[1] : drawnDoor.r[2] - drawnDoor.r[0]) / 2;
                var hall = foot + into * 1.2f; var landing = foot - into * 2.3f;
                var lb = leaf.bounds;
                float behind = Vector3.Dot(lb.center - foot, -into) - Mathf.Abs(Vector3.Dot(lb.extents, into));
                Check(Mathf.Abs(Vector3.Dot(lb.center - foot, along)) + half <= Mathf.Abs(Vector3.Dot(lb.extents, along)) + 0.001f &&
                    behind >= 0 && behind <= 0.1f && lb.min.y <= 0.01f && lb.max.y >= FloorDraftWalker.GateHeight,
                    "the exit door does not close the drawn opening at " + foot + " (it stands at " + lb.center + ")");
                Check(RoomOf(landing) == LandingRoom, "behind the exit door lies " + RoomOf(landing) + ", not the landing room");
                bool closed = true, open = true, standing = true;
                foreach (float lane in new[] { -0.8f, 0, 0.8f }) closed &= !Walks(hall + along * lane, landing + along * lane);
                Check(closed, "a body passes the closed exit door");
                foreach (var way in new[] { -into, along, -along })
                    closed &= Physics.Raycast(Feet(landing) + up, way, LandingDepth + 1, views, QueryTriggerInteraction.Ignore);
                Check(closed, "the exit landing is open to another side than its door");
                exit.DoorLeaf.SetActive(false);
                Physics.SyncTransforms();
                try { foreach (float lane in new[] { -0.8f, 0, 0.8f }) open &= Walks(hall + along * lane, landing + along * lane); }
                finally { exit.DoorLeaf.SetActive(true); Physics.SyncTransforms(); }
                Check(open, "no body walks through the open exit door onto the landing");
                var volume = exit.Landing;
                Check(volume != null && exit.ContainsLanding(Feet(landing)), "the place behind the exit door is not on the escape landing");
                if (volume != null)
                    foreach (float x in new[] { volume.LocalMin.x + BodyRadius + 0.02f, volume.LocalMax.x - BodyRadius - 0.02f })
                        foreach (float z in new[] { volume.LocalMin.z + BodyRadius + 0.02f, 0, volume.LocalMax.z - BodyRadius - 0.02f })
                        {
                            var corner = exit.transform.TransformPoint(new Vector3(x, 0.1f, z));
                            // Beside the drawn room the landing volume may reach into the wall; where a body fits, it stands in the room.
                            if (map.IsFree(FloorOneMap.CellAt(corner)) && !Physics.CheckCapsule(Feet(corner) + up * 0.4f, Feet(corner) + up * 1.5f, BodyRadius, bodies, QueryTriggerInteraction.Ignore))
                                standing &= RoomOf(corner) == LandingRoom && Stands(corner);
                            else standing &= z != 0;
                        }
                Check(standing, "the escape landing does not lie in the landing room");
                bool hallVoice = rooms.TryGetVoiceProfile(Feet(hall), FloorLayouts.NewFloorOne, out int hallSector, out _);
                bool landingVoice = rooms.TryGetVoiceProfile(Feet(landing), FloorLayouts.NewFloorOne, out int landingSector, out _);
                Check(hallVoice && landingVoice && landingSector != 0 && landingSector == hallSector, "the exit landing has no voice sector of its own hall");

                // Decision 130: no security card, no card doors, no code terminal and no codes. The game's shared objects for
                // them lie out of reach under the floor.
                const float gone = -40;
                Check(run.Terminal.transform.position.y < gone, "the code terminal is still on the new floor at " + run.Terminal.transform.position);
                foreach (string clue in new[] { "Room 1 symbol clue", "Room 1 symbol clue text", "Room 2 translation key", "Room 2 translation key text" })
                    Check(run.PrivateClues.Find(clue).position.y < gone, clue + " is still on the new floor at " + run.PrivateClues.Find(clue).position);
                Check(floor.CardStand != null && floor.CardStand.position.y < gone, "the security card still has a place on the new floor");
                // The card itself is placed by the host when a round starts, at the card's place above.
                foreach (Transform item in run.Security.transform)
                    if (item != run.Security.Card.transform)
                        Check(item.position.y < gone, item.name + " is still on the new floor at " + item.position);

                // Holding: three free places in the Holding room, each with a free place for a rescuer 1.5 m south.
                for (int i = 0; i < 3; i++)
                {
                    bool has = rooms.TryGetHoldingPosition(i, out var hold);
                    var rescuer = hold + Vector3.back * 1.5f;
                    Check(has && RoomOf(hold) == "Holding" && Stands(hold), "Holding spot " + (i + 1) + " is not free floor in the Holding room (" + hold + " is in " + RoomOf(hold) + ")");
                    Check(has && RoomOf(rescuer) == "Holding" && Stands(rescuer) && !Physics.Linecast(Feet(rescuer) + up * 1.2f, Feet(hold) + up * 1.2f, views, QueryTriggerInteraction.Ignore),
                        "no rescuer stands 1.5 m south of Holding spot " + (i + 1) + " with a free view (" + rescuer + " is in " + RoomOf(rescuer) + ")");
                }

                // Each drawn card opening is a plain doorway (decision 130): nothing of a door or its frame is left. Every body
                // lane and every view passes, nothing solid stands in the opening and no shown piece reaches into it.
                var drawn = map.doors.Where(d => d.k == "card").ToArray();
                Check(drawn.Length == run.Security.Doors.Length, "the drawing has " + drawn.Length + " card openings, the game " + run.Security.Doors.Length + " doors to put away");
                Check(!floor.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Card door frames" || t.name == "Side piece"), "the saved floor still has card door frames");
                var shown = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(piece => piece.enabled).ToArray();
                foreach (var door in drawn)
                {
                    var r = door.r; string name = "the doorway of " + door.n;
                    bool alongX = FloorOneMap.AlongX(r);
                    var mid = new Vector3((r[0] + r[2]) / 2, 0, (r[1] + r[3]) / 2);
                    var through = alongX ? Vector3.forward : Vector3.right; var across = alongX ? Vector3.right : Vector3.forward;
                    float halfWidth = (alongX ? r[2] - r[0] : r[3] - r[1]) / 2, halfDepth = (alongX ? r[3] - r[1] : r[2] - r[0]) / 2;
                    var before = mid + through * 1.2f; var after = mid - through * 1.2f;
                    bool lanes = Stands(mid) && Stands(mid + through * 1.6f) && Stands(mid - through * 1.6f), passes = true, clear = true;
                    for (float o = -(halfWidth - BodyRadius - 0.01f); o <= halfWidth - BodyRadius; o += 0.1f)
                    {
                        lanes &= Stands(before + across * o) && Stands(after + across * o);
                        passes &= Walks(before + across * o, after + across * o);
                    }
                    var near = Feet(mid + through * 0.45f); var far = Feet(mid - through * 0.45f);
                    for (float o = -(halfWidth - 0.02f); o <= halfWidth - 0.02f; o += 0.05f)
                        foreach (float h in new[] { 0.2f, 1.1f, 2.2f })
                            clear &= !Physics.Linecast(near + across * o + up * h, far + across * o + up * h, bodies, QueryTriggerInteraction.Ignore);
                    Check(lanes, name + " has no free floor in it and on both sides across its whole width");
                    Check(passes, "a body does not pass " + name + " across its whole width");
                    Check(clear, "something solid stands in " + name);
                    // The opening itself and 0.3 m in front of it on both sides, 3 cm inside its sides, from above the floor to
                    // under the wall piece over it: no face of a shown piece lies there.
                    var inside = new Bounds(mid + up * (FloorDraftWalker.GateHeight / 2 + 0.05f),
                        (across * (halfWidth - 0.03f) + through * (halfDepth + 0.3f)) * 2 + up * (FloorDraftWalker.GateHeight - 0.3f));
                    string reaching = null;
                    foreach (var piece in shown)
                    {
                        if (reaching != null || !piece.bounds.Intersects(inside)) continue;
                        var filter = piece.GetComponent<MeshFilter>();
                        if (filter == null || filter.sharedMesh == null) { if (inside.Contains(piece.bounds.center)) reaching = piece.name; continue; }
                        // Face by face: a face whose own box touches the opening shows there (walls and pieces are upright or flat).
                        var toWorld = piece.transform.localToWorldMatrix;
                        var corners = filter.sharedMesh.vertices; var faces = filter.sharedMesh.triangles;
                        for (int f = 0; f < faces.Length && reaching == null; f += 3)
                        {
                            var face = new Bounds(toWorld.MultiplyPoint3x4(corners[faces[f]]), Vector3.zero);
                            face.Encapsulate(toWorld.MultiplyPoint3x4(corners[faces[f + 1]])); face.Encapsulate(toWorld.MultiplyPoint3x4(corners[faces[f + 2]]));
                            if (face.Intersects(inside)) reaching = piece.name + " of " + (piece.transform.parent != null ? piece.transform.parent.name : "the scene");
                        }
                    }
                    Check(reaching == null, "a shown piece reaches into " + name + ": " + reaching);
                }

                // The paper map on its shelf: free to walk up to.
                var home = floor.MapHome;
                Check(home != null && Physics.Raycast(home.position, -home.forward, MapShelfDepth + 0.05f, views, QueryTriggerInteraction.Ignore) && Stands(home.position + home.forward * 1.1f),
                    "the paper map's shelf is not at a wall with a place in front");

                // Step 1d. The ten cameras: on, named as drawn, each on its bracket at a wall, seeing its subject and its lamp.
                var set = rooms.CctvCameras;
                var sectorOf = SectorOwners(map);
                int Sector(Vector3 p) { var room = map.RoomAt(FloorOneMap.CellAt(p)); return room != null ? sectorOf[room.n] : 0; }
                Check(!floor.HidesCameras && set.IsValid && map.cameras.Length == set.Feeds.Length, "the cameras are off on the new floor");
                var bracketRoots = floor.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(FloorOneDraft.CameraBracket, StringComparison.Ordinal)).ToArray();
                Check(bracketRoots.Length == map.cameras.Length, "the saved floor has " + bracketRoots.Length + " camera brackets for " + map.cameras.Length + " cameras");
                var eyes = new List<Vector3>();
                for (int i = 0; i < Mathf.Min(map.cameras.Length, set.Feeds.Length); i++)
                {
                    var cam = map.cameras[i]; var feed = set.Feeds[i];
                    string name = "camera " + (i + 1) + " (" + cam.n + ")";
                    var (wall, toRoom, eye, aim, lamp) = map.Mount(cam);
                    var subject = new Vector3(cam.look[0], FloorOneMap.CameraSubjectHeight, cam.look[1]);
                    Check(floor.CameraNames != null && floor.CameraNames.Length == set.Feeds.Length && floor.CameraNames[i] == cam.n, name + " does not carry its drawn name");
                    var eyePlace = floor.Placements.FirstOrDefault(p => p.Target == feed.Pose); var lampPlace = floor.Placements.FirstOrDefault(p => p.Target == feed.Signal);
                    Check(eyePlace.Pose != null && lampPlace.Pose != null && Vector3.Distance(eyePlace.Pose.position, eye) < 0.001f &&
                        Quaternion.Angle(eyePlace.Pose.rotation, aim) < 0.05f && Vector3.Distance(lampPlace.Pose.position, lamp) < 0.001f,
                        name + " and its lamp are not placed as drawn");
                    Check(CctvCameraSet.ValidPose(i, eye, aim) && eye.y >= 2.5f && eye.y <= 2.9f && lamp.y >= 0.2f && lamp.y <= 2.9f, name + " hangs outside 2.5 to 2.9 m or does not look down");
                    Check(map.IsFree(FloorOneMap.CellAt(eye)) && Physics.Raycast(eye, -toRoom, out var back, FloorOneMap.CameraReach + wallInset + 0.02f, views, QueryTriggerInteraction.Ignore) &&
                        back.distance >= FloorOneMap.CameraReach - 0.01f, name + " has no wall " + FloorOneMap.CameraReach + " m behind its eye at " + eye);
                    Check(bracketRoots.Any(b => b.name == FloorOneDraft.CameraBracket + cam.n && Vector3.Distance(b.position, wall) < 0.001f && Vector3.Angle(b.forward, toRoom) < 0.05f),
                        name + " has no bracket at its wall point " + wall);
                    Check(!Physics.CheckBox(eye - aim * Vector3.forward * CctvRules.HousingBackOffset, CctvRules.HousingSize / 2, aim, bodies, QueryTriggerInteraction.Ignore),
                        name + " hangs in something solid");
                    bool hidden = Physics.Linecast(eye, subject, out var blocked, views, QueryTriggerInteraction.Ignore);
                    Check(Stands(subject) && !hidden,
                        name + " does not see its subject at " + subject + (hidden ? " (" + blocked.collider.name + " at " + blocked.point + " is in the way)" : " (nobody can stand there)"));
                    // The lamp's bulb is 0.4 m wide and shows in every camera picture. It hangs outside its own camera's
                    // picture, also at the edge of the user's aim and on a wide screen.
                    Check(Vector3.Angle(aim * Vector3.forward, lamp - eye) > 75, name + " has its warning lamp in its own picture, " +
                        Vector3.Angle(aim * Vector3.forward, lamp - eye).ToString("0") + " degrees from its aim");
                    Check(map.IsFree(FloorOneMap.CellAt(lamp)) && !Physics.CheckSphere(lamp, 0.2f, bodies, QueryTriggerInteraction.Ignore) &&
                        !Physics.Linecast(eye, lamp, views, QueryTriggerInteraction.Ignore) && Sector(eye) != 0 && Sector(eye) == Sector(lamp),
                        name + " does not see its warning lamp in its own sector at " + lamp);
                    Check(eyes.All(other => Vector3.Distance(other, eye) > 5), name + " hangs within 5 m of another camera");
                    eyes.Add(eye);
                }

                // The Security seat: the screen and its stand on a wall, the user's place in front, the screen in reach.
                Check(run.HasDeviceLayout, "the seat, the switch or the fuse has no valid anchor");
                var screen = run.Devices.CctvPose; var use = run.Devices.CctvUse.position;
                var screenSize = new Vector3(1.5f, 1.25f, StationDepth * 2 - 0.02f);
                string seatFault = HangsBox(screen.position, screenSize, screen.rotation, screen.forward, c => false);
                Check(seatFault == null, "the Security seat does not hang on a wall: " + seatFault);
                float standHeight = screen.position.y - screenSize.y / 2;
                Check(!Physics.CheckBox(new Vector3(screen.position.x, standHeight / 2 + 0.01f, screen.position.z), new Vector3(0.4f, standHeight / 2 - 0.01f, 0.195f), screen.rotation, bodies, QueryTriggerInteraction.Ignore),
                    "something stands in the Security seat's stand");
                var userEye = Feet(use) + up * 1.55f; var screenFront = screen.position + screen.forward * 0.16f;
                Check(Stands(use) && Vector3.Dot(screen.forward, (Feet(use) - Feet(screen.position)).normalized) > 0.95f &&
                    Vector3.Distance(userEye, screenFront) <= LanPlayer.InteractionReach - 0.3f && !Physics.Linecast(userEye, screenFront, views, QueryTriggerInteraction.Ignore),
                    "the Security seat's user does not stand free in front of the screen within reach (" + use + " in " + RoomOf(use) + ")");

                // The switch and the fuse: on a wall, a free place 1.65 m in front, in reach from there.
                foreach (var (anchor, body, what) in new[] { (run.Devices.DefenseSwitch, run.DefensePrefab.SwitchTarget, "the slow zone's switch"), (run.Devices.DefenseFuse, run.DefensePrefab.FuseTarget, "the fuse") })
                {
                    var (size, _) = DeviceBox(run, anchor.rotation, body);
                    string fault = HangsBox(anchor.position, size, anchor.rotation, anchor.forward, c => false);
                    Check(fault == null, what + " does not hang on a wall: " + fault);
                    var place = anchor.position + anchor.forward * 1.65f; var eye = Feet(place) + up * 1.55f; var face = anchor.position + anchor.forward * (size.z / 2 + 0.01f);
                    Check(Stands(place) && Vector3.Distance(eye, face) <= LanPlayer.InteractionReach - 0.3f && !Physics.Linecast(eye, face, views, QueryTriggerInteraction.Ignore),
                        what + " has no free place in front within reach (" + place + " in " + RoomOf(place) + ")");
                }

                // The slow zone: its middle as drawn, on one piece of free floor with no block in it.
                var area = run.DefensePrefab.Area;
                var zone = floor.DefenseZone.position;
                float halfX = (area.LocalMax.x - area.LocalMin.x) / 2, halfZ = (area.LocalMax.z - area.LocalMin.z) / 2;
                Check(map.zone.Length == 1 && Mathf.Abs(zone.x - map.zone[0].at[0]) < 0.001f && Mathf.Abs(zone.z - map.zone[0].at[1]) < 0.001f && Stands(zone),
                    "the slow zone's middle is not the drawn place on free floor (" + zone + " in " + RoomOf(zone) + ")");
                var inZone = new List<Vector2Int>();
                var lowCell = FloorOneMap.CellAt(new Vector3(zone.x - halfX, 0, zone.z - halfZ)); var highCell = FloorOneMap.CellAt(new Vector3(zone.x + halfX, 0, zone.z + halfZ));
                for (int x = lowCell.x; x <= highCell.x; x++)
                    for (int z = lowCell.y; z <= highCell.y; z++)
                    {
                        var centre = FloorOneMap.Centre(new Vector2Int(x, z));
                        if (Mathf.Abs(centre.x - zone.x) < halfX && Mathf.Abs(centre.z - zone.z) < halfZ) inZone.Add(new Vector2Int(x, z));
                    }
                var blockedCell = inZone.Where(c => map.IsCarved(c) && !map.IsFree(c)).Select(c => (Vector2Int?)c).FirstOrDefault();
                Check(blockedCell == null, "a block stands in the slow zone at " + (blockedCell != null ? FloorOneMap.Centre(blockedCell.Value).ToString() : ""));
                var freeCells = new HashSet<Vector2Int>(inZone.Where(map.IsFree));
                var reached = new HashSet<Vector2Int> { FloorOneMap.CellAt(zone) };
                var queue = new Queue<Vector2Int>(reached);
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    foreach (var side in FloorOneMap.Sides)
                        if (freeCells.Contains(cell + side) && reached.Add(cell + side)) queue.Enqueue(cell + side);
                }
                Check(freeCells.Count >= 8 && reached.Count == freeCells.Count, "the slow zone covers " + freeCells.Count + " free cells in more than one piece (" + reached.Count + " lie with its middle)");
            });
            CheckGates(floor, map, Check);
            CheckStones(floor, map, Check);
            CheckClues(floor, map, Check);
            CheckPipes(floor, map, Check);
            if (failures.Count > 0) throw new InvalidOperationException("[BPVP-NEW-FLOOR-FIT] FAIL (" + failures.Count + " of " + checks + "): " + string.Join("; ", failures));
            Debug.Log("[BPVP-NEW-FLOOR-FIT] PASS checks=" + checks + "; the exit and its landing, Holding, three plain doorways without card doors, the paper map, " +
                "the ten cameras, the Security seat, the switch, the fuse and the slow zone fit the walls; no card, terminal or clues; " +
                "the gates stop bodies and rays when closed and let them pass when up; the five stone walls and the sheet's 15 places are in reach.");
        }
    }
}
