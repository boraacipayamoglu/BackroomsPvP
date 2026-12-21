using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    // Step 1c of the new floor plan: one whole round on the new Floor 1 (card, card doors, capture, rescue, a survivor
    // who returns as a spectator, the code, the escape), then a round on today's floor with its shifting wall and test
    // panel back. Scripts/NewFloorRoundFixtureCommands.txt. The host is the monster; client 1 is caught.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 walkFrom;

        private bool StepNewFloorRound()
        {
            if (!command.StartsWith("floor-", StringComparison.Ordinal)) return false;
            const int leaver = 3, reader = 2;
            if (command == "floor-leave" && slot == leaver)
            {
                if (!acted && File.Exists(Path.Combine(folder, sequence + "-server-disconnect.ok")))
                {
                    acted = true;
                    if (manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
                }
                if (Offline()) Ack();
                return true;
            }
            if (command == "floor-return" && slot == leaver && !acted)
            {
                acted = true;
                Require(session.StartTestSession(false), "return with the saved LAN profile");
            }
            var local = Local;
            if (Run == null || local == null) return true;
            var rooms = session.Rooms;
            var floor = rooms.NewFloorLayout;
            Require(floor != null, "the scene has the new Floor 1");
            switch (command)
            {
                case "floor-start":
                    monsterSlot = 0; targetSlot = 1;
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        int index = Array.FindIndex(new[] { Run.Lobby.Player0, Run.Lobby.Player1, Run.Lobby.Player2, Run.Lobby.Player3 },
                            id => id == ids[monsterSlot]);
                        Require(Run.StartTestPvpRound(index, FloorLayouts.NewFloorOne), "the new floor round was refused");
                    }
                    if (!Run.PvpRunning || Elapsed < 0.5 || voice.CommunicationContext.Scope != VoiceScope.Round ||
                        voice.CommunicationContext.Stamp != Run.Stamp || !voice.CommunicationContext.IsUsable) return true;
                    Require(Run.Lobby.Monster == ids[monsterSlot], "the host is the monster");
                    break;
                case "floor-check-off":
                    if (Elapsed < 0.5) return true;
                    RequireWallAndPanelOff(floor);
                    if (slot == 0) Require(!Run.TryShiftWall(), "the host's button moved a shifting wall on the new floor");
                    break;
                case "floor-check-map":
                    if (Elapsed < 0.5) return true;
                    RequireNewFloorMap(floor);
                    break;
                case "floor-check-places":
                    // The test moves players by hand, so it would not notice a place in solid rock. The host looks at every
                    // place the round uses while nobody stands there: inside a room, on floor, free for a body.
                    if (Elapsed < 0.5) return true;
                    if (slot == 0)
                    {
                        RequireStand(Run.Terminal.StandingFeet, "the place in front of the code terminal");
                        for (int i = 0; i < 3; i++)
                        {
                            Require(rooms.TryGetHoldingPosition(i, out var hold), "Holding spot " + (i + 1));
                            RequireStand(hold, "Holding spot " + (i + 1));
                            RequireStand(hold + Vector3.back * 1.5f, "the rescuer's place at Holding spot " + (i + 1));
                        }
                        RequireStand(floor.MapHome.position + floor.MapHome.forward * 1.1f, "the place in front of the paper map");
                        RequireStand(Run.Security.Card.transform.position + Vector3.back * 1.55f, "the place in front of the card");
                        foreach (var door in Run.Security.Doors)
                            RequireStand(door.transform.position + door.transform.forward * 1.55f, "the place in front of " + door.name);
                        for (int lane = -1; lane <= 1; lane++)
                            RequireStand(Run.Exit.transform.TransformPoint(new Vector3(13.15f, 0.1f, lane * 0.8f)), "the place in front of the exit door");
                        RequireStand(Run.Exit.transform.TransformPoint(new Vector3(17.3f, 0.1f, 0)), "the exit landing");
                    }
                    break;
                case "floor-read-map":
                {
                    // A survivor takes the paper map from its shelf and reads it.
                    var pickup = Run.MapPickup;
                    Require(pickup != null && floor.MapHome != null, "the map and its home");
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        var feet = floor.MapHome.position + floor.MapHome.forward * 1.1f;
                        feet.y = 0.1f;
                        Player(reader).ResetForRunOnServer(feet);
                    }
                    if (!sampled && slot == reader && Elapsed > 0.6)
                    {
                        var aim = Quaternion.LookRotation(pickup.transform.position - local.PhysicalEye).eulerAngles;
                        sampled = local.SendTestInteraction(Run.NetworkObject, aim.y, Mathf.DeltaAngle(0, aim.x));
                    }
                    if (!Run.HasFloorMap(ids[reader]) || pickup.gameObject.activeSelf) return true;
                    if (!selected) { selected = true; local.TestReadMap = true; began = Time.realtimeSinceStartupAsDouble; return true; }
                    if (Elapsed < 1.2) return true;
                    Require(local.TestMapVisible == (slot == reader), "only the carrier sees the new floor's map in the hand");
                    local.TestReadMap = false;
                    break;
                }
                case "floor-place-attack": case "floor-place-rescue":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        // The Start room's south strip is free floor: 1.5 m apart, the victim east of the monster.
                        Vector3 strip = floor.Entries[1].position + Vector3.back * 2.3f;
                        for (int i = 0; i < 4; i++)
                        {
                            Require(floor.TryGetEntry(Run.Lobby, ids[i], out var pos), "entry of player " + i);
                            if (command == "floor-place-attack")
                            {
                                if (i == monsterSlot) pos = strip + Vector3.left * 0.75f;
                                if (i == targetSlot) pos = strip + Vector3.right * 0.75f;
                            }
                            else
                            {
                                // The capture itself put the victim in Holding: the test checks that and never moves them.
                                if (i == targetSlot)
                                {
                                    Require(!Player(i).Life.IsFree && Vector3.Distance(Player(i).transform.position, Run.HoldingPosition(ids[i])) < 0.3f,
                                        "the capture put the survivor in Holding: " + Player(i).transform.position + " against " + Run.HoldingPosition(ids[i]));
                                    continue;
                                }
                                if (i == 2) pos = Run.HoldingPosition(ids[targetSlot]) + Vector3.back * 1.5f;
                            }
                            Player(i).ResetForRunOnServer(pos);
                        }
                    }
                    local.SubmitTestInput(Vector2.zero, 90);
                    if (Elapsed < 0.8) return true;
                    if (command == "floor-place-rescue")
                        Require(!Player(targetSlot).Life.IsFree && Vector3.Distance(Player(targetSlot).transform.position,
                            Run.HoldingPosition(ids[targetSlot])) < 0.3f, "the caught survivor stands in Holding: " + Player(targetSlot).transform.position);
                    break;
                case "floor-walk-out":
                    // The rescued survivor walks away from the Holding spot on their own feet.
                    if (!acted) { acted = true; walkFrom = Player(targetSlot).transform.position; }
                    if (slot == targetSlot) local.SubmitTestInput(Elapsed < 3 ? Vector2.up : Vector2.zero, 90);
                    if (Elapsed < 3.4) return true;
                    Require(Player(targetSlot).Life.IsFree && Vector3.Distance(Player(targetSlot).transform.position, walkFrom) > 1.5f,
                        "the rescued survivor could not walk out of the Holding spot: " + walkFrom + " to " + Player(targetSlot).transform.position);
                    break;
                case "floor-leave":
                    if (slot == 0 && !acted)
                    {
                        acted = true;
                        manager.DisconnectClient(ids[leaver]);
                        File.WriteAllText(Path.Combine(folder, sequence + "-server-disconnect.ok"), "disconnected");
                    }
                    if (RejoinPlayer(ids[leaver]) != null || Elapsed < 0.8) return true;
                    Require(Run.PvpRunning && rooms.ShownLayout == floor, "the round goes on after one survivor left");
                    break;
                case "floor-return":
                {
                    // The survivor comes back as a spectator while the new floor shows: the late join gets the same floor.
                    string binding = Path.Combine(folder, sequence + "-returning.id");
                    if (slot == leaver && Elapsed > 0.8 && !File.Exists(binding)) File.WriteAllText(binding, manager.LocalClientId.ToString());
                    if (!File.Exists(binding) || !ulong.TryParse(File.ReadAllText(binding), out ulong connection)) return true;
                    var player = RejoinPlayer(connection);
                    if (player == null || Elapsed < 1.5) return true;
                    Require(connection != ids[leaver] && player.RejoinedSpectator && Run.PvpRunning, "the survivor is back as a spectator");
                    ids[leaver] = connection;
                    if (slot == leaver)
                    {
                        Require(rooms.ShownLayout == floor && floor.gameObject.activeSelf && !floor.BaseGeometry.activeSelf, "the late join shows the new floor");
                        RequireWallAndPanelOff(floor);
                        RequireNewFloorMap(floor, false);
                        foreach (var placement in floor.Placements)
                            Require(Vector3.Distance(placement.Target.position, placement.Pose.position) < 0.001f &&
                                Quaternion.Angle(placement.Target.rotation, placement.Pose.rotation) < 0.05f,
                                "the late join has " + placement.Target.name + " at its new-floor place");
                    }
                    break;
                }
                case "floor-escape":
                {
                    // The free survivors stand 2 m in front of the open exit door and walk through it on their own feet.
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Require(Run.Exit.IsOpen && Run.Finale.Started, "the exit is open");
                        int lane = 0;
                        for (int i = 1; i < 4; i++)
                            if (Run.AssignedRole(ids[i]) == VoiceRole.Survivor && Player(i).Life.IsFree)
                                Player(i).ResetForRunOnServer(Run.Exit.transform.TransformPoint(new Vector3(13.15f, 0.1f, (lane++ - 1) * 0.8f)));
                        Require(lane >= 2, "two free survivors are left");
                    }
                    bool walker = Run.PvpRunning && Run.AssignedRole(manager.LocalClientId) == VoiceRole.Survivor && local.Life.IsFree;
                    float east = Quaternion.LookRotation(Run.Exit.transform.right).eulerAngles.y;
                    if (walker) local.SubmitTestInput(Elapsed > 0.8 ? Vector2.up : Vector2.zero, east);
                    if (Run.PvpRunning) return true;
                    local.SubmitTestInput(Vector2.zero, 90);
                    break;
                }
                case "floor-check-result":
                    if (Run.PvpRunning || Elapsed < 0.5) return true;
                    Require(Run.Lobby.Reason == PvpStopReason.SurvivorsWon && Run.LastResult.Reason == PvpStopReason.SurvivorsWon &&
                        Run.LastResult.Floor == 0 && Run.LastResult.Content.ToString().Contains("new-floor-one"),
                        "the survivors won a one-floor round on the new floor: " + Run.Lobby.Reason + " " + Run.LastResult.Content);
                    break;
                case "floor-check-on":
                    if (!Run.PvpRunning || Elapsed < 0.5) return true;
                    Require(Run.Lobby.Layout == FloorLayouts.Base && rooms.ShownLayout == null, "a round on today's Floor 1");
                    Require(Run.TestWallShown && Run.HasWallPresentation, "today's floor has its shifting wall");
                    Require(Run.Panel.transform.position.y > 0 && Run.Panel.gameObject.activeInHierarchy, "today's floor has its test panel: " + Run.Panel.transform.position);
                    if (slot == 0) Require(Run.TryShiftWall(), "the host's button moves the shifting wall on today's floor");
                    break;
                default: throw new InvalidOperationException("unknown new floor command " + command);
            }
            Ack();
            return true;
        }

        // A room has a ceiling (the rock between the rooms has none), floor under the feet and room for a body.
        private static void RequireStand(Vector3 feet, string what)
        {
            feet.y = 0.1f;
            Require(Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore), what + " is not inside a room: " + feet);
            Require(Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), what + " has no floor: " + feet);
            Require(!Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                what + " is not free for a body: " + feet);
        }

        // Decision 129: the new floor has no shifting wall and no test panel.
        private void RequireWallAndPanelOff(JourneyFloorLayout floor)
        {
            Require(Run.PvpRunning && session.Rooms.ShownLayout == floor, "the new floor shows");
            Require(!Run.TestWallShown, "the shifting wall shows on the new floor");
            Require(Run.Panel.IsSpawned && Run.Panel.transform.position.y < -10, "the test panel is in reach on the new floor: " + Run.Panel.transform.position);
        }

        // The paper map of the new floor lies at its drawn place and shows the new walls, without a shifting wall mark.
        private void RequireNewFloorMap(JourneyFloorLayout floor, bool atHome = true)
        {
            var sheet = Run.MapSheet;
            Require(sheet != null && sheet.IsFor(FloorLayouts.NewFloorOne), "the paper map is not the new floor's sheet: " + (sheet != null ? sheet.name : "none"));
            foreach (var print in sheet.Prints)
                Require(print.Text.IndexOf("SHIFTING", StringComparison.OrdinalIgnoreCase) < 0, "the new floor's map names a shifting wall");
            Require(floor.MapHome != null, "the new floor has a place for its paper map");
            if (atHome) Require(Run.MapPickup != null && Run.MapPickup.gameObject.activeSelf &&
                Vector3.Distance(Run.MapPickup.transform.position, floor.MapHome.position) < 0.05f,
                "the paper map lies at its drawn place: " + (Run.MapPickup != null ? Run.MapPickup.transform.position.ToString() : "none"));
        }
#endif
    }
}
