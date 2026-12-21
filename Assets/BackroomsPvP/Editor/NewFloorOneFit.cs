using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // The new Floor 1 in the game, step 1c (Docs/NewFloorBuildPlan.md): what a round needs fits the floor's walls. The exit
    // closes the drawn door and its landing is a room of the floor, the code terminal and the two clues hang on walls with
    // a place to stand in front, Holding lies in the Holding room, and each card door closes its drawn opening.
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
                // A board hangs on a wall: behind both ends and the middle its back is on drawn free floor (in front of the visible
                // face) and at most 3 cm from that face, and nothing stands in the board. A wall's collider lies 4 cm behind its
                // face; a ceiling-high block's face is its collider. The answer says what is wrong, or nothing.
                string Hangs(BoxCollider board, Vector3 front, Transform owner)
                {
                    var size = Vector3.Scale(board.size, board.transform.lossyScale);
                    var centre = board.transform.TransformPoint(board.center);
                    foreach (float o in new[] { -(size.x / 2 - 0.05f), 0, size.x / 2 - 0.05f })
                    {
                        if (!Physics.Raycast(centre + board.transform.right * o, -front, out var wall, size.z / 2 + wallInset + 0.03f, views, QueryTriggerInteraction.Ignore))
                            return "no wall behind it at " + (centre + board.transform.right * o);
                        if (wall.distance < size.z / 2 - 0.005f || wall.collider.transform.IsChildOf(owner) ||
                            !map.IsFree(FloorOneMap.CellAt(centre + board.transform.right * o - front * (size.z / 2 - 0.001f))))
                            return "it stands in " + wall.collider.name + " (" + wall.distance.ToString("0.000") + " m behind its middle)";
                    }
                    var inside = Physics.OverlapBox(centre, size / 2 - Vector3.one * 0.005f, board.transform.rotation, bodies, QueryTriggerInteraction.Ignore)
                        .FirstOrDefault(c => c != board && !c.transform.IsChildOf(owner));
                    return inside != null ? inside.name + " stands in it" : null;
                }
                // From a standing place the eye sees the thing itself first.
                bool Sees(Vector3 feet, Collider thing) =>
                    Physics.Linecast(Feet(feet) + up * 1.5f, thing.bounds.center, out var seen, views, QueryTriggerInteraction.Ignore) && seen.collider == thing;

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

                // The code terminal on a wall of the Exit hall.
                var terminal = run.Terminal.GetComponentInChildren<BoxCollider>();
                string hangs = Hangs(terminal, run.Terminal.transform.forward, run.Terminal.transform);
                Check(hangs == null, "the code terminal does not hang on a wall (it stands at " + run.Terminal.transform.position + "): " + hangs);
                var typist = run.Terminal.StandingFeet;
                Check(RoomOf(typist) == "Exit" && Stands(typist) && Sees(typist, terminal),
                    "nobody stands in front of the code terminal in the Exit hall (the place " + typist + " is in " + RoomOf(typist) + ")");

                // The two clues on walls of their stations.
                foreach (var (name, room) in new[] { ("Room 1 symbol clue", "Station 1"), ("Room 2 translation key", "Station 2") })
                {
                    var board = run.PrivateClues.Find(name).GetComponent<BoxCollider>();
                    var text = run.PrivateClues.Find(name + " text");
                    var front = text.position - board.transform.position; front.y = 0; front.Normalize();
                    var reader = board.transform.position + front * 1.2f;
                    hangs = Hangs(board, front, board.transform);
                    Check(hangs == null && Vector3.Dot(text.forward, -front) > 0.999f, name + " does not hang on a wall with its text to the room (it stands at " + board.transform.position + "): " + hangs);
                    Check(RoomOf(reader) == room && Stands(reader) && Sees(reader, board), "nobody reads " + name + " in " + room + " (the place " + reader + " is in " + RoomOf(reader) + ")");
                }

                // Holding: three free places in the Holding room, each with a free place for a rescuer 1.5 m south.
                for (int i = 0; i < 3; i++)
                {
                    bool has = rooms.TryGetHoldingPosition(i, out var hold);
                    var rescuer = hold + Vector3.back * 1.5f;
                    Check(has && RoomOf(hold) == "Holding" && Stands(hold), "Holding spot " + (i + 1) + " is not free floor in the Holding room (" + hold + " is in " + RoomOf(hold) + ")");
                    Check(has && RoomOf(rescuer) == "Holding" && Stands(rescuer) && !Physics.Linecast(Feet(rescuer) + up * 1.2f, Feet(hold) + up * 1.2f, views, QueryTriggerInteraction.Ignore),
                        "no rescuer stands 1.5 m south of Holding spot " + (i + 1) + " with a free view (" + rescuer + " is in " + RoomOf(rescuer) + ")");
                }

                // Each card door closes its drawn opening: no body and no view passes beside or over the closed door, and a
                // body passes the open one.
                var drawn = map.doors.Where(d => d.k == "card").ToArray();
                for (int i = 0; i < run.Security.Doors.Length && i < drawn.Length; i++)
                {
                    var door = run.Security.Doors[i]; var r = drawn[i].r; string name = "door " + (i + 1) + " (" + drawn[i].n + ")";
                    bool alongX = FloorOneMap.AlongX(r);
                    var mid = new Vector3((r[0] + r[2]) / 2, 0, (r[1] + r[3]) / 2);
                    var through = door.transform.forward; var across = door.transform.right;
                    float halfWidth = (alongX ? r[2] - r[0] : r[3] - r[1]) / 2;
                    float top = FloorOneMap.Cells(r).Max(c => map.Ceiling(c));
                    var before = mid + through * 1.2f; var after = mid - through * 1.2f;
                    Check(Vector3.Distance(Feet(door.bounds.center), Feet(mid)) < 0.01f && Mathf.Abs(Vector3.Dot(across, alongX ? Vector3.right : Vector3.forward)) > 0.999f,
                        name + " does not stand across its drawn opening at " + mid);
                    Check(Stands(before) && Stands(after), name + " has no free place on both sides");
                    // The door is as wide as the opening its side pieces leave and as high as the wall piece over it starts.
                    float doorWidth = alongX ? door.bounds.size.x : door.bounds.size.z;
                    Check(Mathf.Abs(doorWidth - FloorOneDraft.CardDoorWidth) < 0.005f && Mathf.Abs(door.bounds.max.y - FloorDraftWalker.GateHeight) < 0.005f && door.bounds.min.y < 0.01f,
                        name + " is " + doorWidth + " m wide and reaches " + door.bounds.max.y + " m; its frame leaves " + FloorOneDraft.CardDoorWidth + " m up to " + FloorDraftWalker.GateHeight + " m");
                    // Every body lane across the opening starts and ends on free floor and is blocked between.
                    bool lanes = true, shut = true, blind = true;
                    for (float o = -(halfWidth - BodyRadius - 0.01f); o <= halfWidth - BodyRadius; o += 0.1f)
                    {
                        lanes &= Stands(before + across * o) && Stands(after + across * o);
                        shut &= !Walks(before + across * o, after + across * o);
                    }
                    // A view every 5 cm across the whole opening, at three heights below the door's top and one above it.
                    var near = Feet(mid + through * 0.45f); var far = Feet(mid - through * 0.45f);
                    for (float o = -(halfWidth - 0.02f); o <= halfWidth - 0.02f; o += 0.05f)
                    {
                        foreach (float h in new[] { 0.2f, 1.1f, 2.2f })
                            blind &= Physics.Linecast(near + across * o + up * h, far + across * o + up * h, views, QueryTriggerInteraction.Ignore);
                        float over = (FloorDraftWalker.GateHeight + top) / 2 - 0.1f;
                        blind &= Physics.Linecast(near + across * o + up * over, far + across * o + up * over, bodies, QueryTriggerInteraction.Ignore);
                    }
                    Check(lanes, name + " has no free floor on both sides across its whole opening");
                    Check(shut, "a body passes beside the closed " + name);
                    Check(blind, "the closed " + name + " leaves a gap beside or over it");
                    door.enabled = false;
                    bool passes;
                    try { passes = Walks(before, after); }
                    finally { door.enabled = true; }
                    Check(passes, "no body passes the open " + name);
                }
                Check(drawn.Length == run.Security.Doors.Length, "the drawing has " + drawn.Length + " card doors, the game " + run.Security.Doors.Length);

                // The card on its stand and the paper map on its shelf: free to walk up to.
                // The card itself is placed by the host when a round starts; in the scene only its stand moves.
                var card = floor.CardStand.position;
                var stand = run.Security.transform.Cast<Transform>().First(t => t.name.StartsWith("Security card stand", StringComparison.Ordinal)).GetComponent<BoxCollider>();
                Check(map.IsFree(FloorOneMap.CellAt(card)) && Stands(card + Vector3.back * 1.55f) &&
                    Physics.OverlapBox(stand.bounds.center, stand.bounds.extents - Vector3.one * 0.01f, stand.transform.rotation, bodies, QueryTriggerInteraction.Ignore)
                        .All(c => c == stand || c.transform == run.Security.Card.transform),
                    "the security card's stand does not stand free with a place in front (" + card + " in " + RoomOf(card) + ")");
                var home = floor.MapHome;
                Check(home != null && Physics.Raycast(home.position, -home.forward, MapShelfDepth + 0.05f, views, QueryTriggerInteraction.Ignore) && Stands(home.position + home.forward * 1.1f),
                    "the paper map's shelf is not at a wall with a place in front");
            });
            if (failures.Count > 0) throw new InvalidOperationException("[BPVP-NEW-FLOOR-FIT] FAIL (" + failures.Count + " of " + checks + "): " + string.Join("; ", failures));
            Debug.Log("[BPVP-NEW-FLOOR-FIT] PASS checks=" + checks + "; the exit and its landing, the code terminal, both clues, Holding, the three card doors, the card and the paper map fit the walls.");
        }
    }
}
