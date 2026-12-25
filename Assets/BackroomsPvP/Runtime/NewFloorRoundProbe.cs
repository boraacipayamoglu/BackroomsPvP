using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    // Steps 1c and 1d of the new floor plan: one whole round on the new Floor 1 (the cameras and the Security seat, the
    // slow zone with its switch and fuse, card, card doors, capture, rescue, a survivor who returns as a spectator, the
    // code, the escape), then a round on today's floor with its shifting wall and test panel back.
    // Scripts/NewFloorRoundFixtureCommands.txt. The host is the monster; client 1 is caught.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 walkFrom;
        private int jumpStep;
        private readonly Vector3[] jumpOthers = new Vector3[4];

        // Each camera has its housing at the eye the new floor places: below 2.9 m, apart from the others, with a free
        // line to its warning lamp.
        private void RequireCameras(JourneyFloorLayout floor)
        {
            var rooms = session.Rooms;
            var eyes = new Vector3[CctvRules.CameraCount];
            for (int i = 0; i < eyes.Length; i++)
            {
                string name = "camera " + (i + 1);
                var feed = rooms.CctvCameras.Feeds[i];
                Require(rooms.TryGetCctvPose(i, out eyes[i], out var aim), name + " has a pose");
                var placed = Array.Find(floor.Placements, p => p.Target == feed.Pose);
                Require(placed.Pose != null && Vector3.Distance(eyes[i], placed.Pose.position) < 0.001f && Quaternion.Angle(aim, placed.Pose.rotation) < 0.05f,
                    name + " looks from its new-floor place: " + eyes[i]);
                Require(eyes[i].y > 2.4f && eyes[i].y <= 2.9f, name + " hangs between 2.4 and 2.9 m: " + eyes[i].y);
                Require(floor.CameraNames != null && floor.CameraNames.Length == eyes.Length && Run.CctvFeedName(i) == floor.CameraNames[i] &&
                    (i > 0 || floor.CameraNames[0] == "Exit hall"), name + " carries the new floor's name on the screen: " + Run.CctvFeedName(i));
                var led = Run.TestCameraLed(i);
                Require(led != null && led.gameObject.activeInHierarchy && Vector3.Distance(led.transform.position, eyes[i]) < 0.2f, name + " shows its housing at the eye");
                Require(!Physics.Linecast(eyes[i], feed.Signal.position, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), name + " sees its warning lamp");
                for (int j = 0; j < i; j++) Require(Vector3.Distance(eyes[i], eyes[j]) > 5, name + " hangs apart from camera " + (j + 1));
            }
        }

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
                    monsterSlot = 0; targetSlot = 1; ForgetGates();
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        int index = Array.FindIndex(new[] { Run.Lobby.Player0, Run.Lobby.Player1, Run.Lobby.Player2, Run.Lobby.Player3 },
                            id => id == ids[monsterSlot]);
                        Require(Run.StartTestPvpRound(index, FloorLayouts.NewFloorOne), "the new floor round was refused");
                    }
                    Require(!Run.PvpRunning || Run.TestHandsShown == 0, "a hand of the last round shows");
                    if (!Run.PvpRunning || Elapsed < 0.5 || voice.CommunicationContext.Scope != VoiceScope.Round ||
                        voice.CommunicationContext.Stamp != Run.Stamp || !voice.CommunicationContext.IsUsable) return true;
                    Require(Run.Lobby.Monster == ids[monsterSlot], "the host is the monster");
                    // The host's test keys say nothing of the round before, and their list is as high as it was without the pipes.
                    if (slot == 0) Require(!Run.HostJumpHelp.Contains("Player ") && !Run.HostJumpHelp.Contains("Jumped") && !Run.HostJumpHelp.Contains("Answer") && Run.HostJumpHelp.Split('\n').Length <= 3, "the host reads " + Run.HostJumpHelp);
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
                        for (int i = 0; i < 3; i++)
                        {
                            Require(rooms.TryGetHoldingPosition(i, out var hold), "Holding spot " + (i + 1));
                            RequireStand(hold, "Holding spot " + (i + 1));
                            RequireStand(hold + Vector3.back * 1.5f, "the rescuer's place at Holding spot " + (i + 1));
                        }
                        RequireStand(floor.MapHome.position + floor.MapHome.forward * 1.1f, "the place in front of the paper map");
                        // Decision 130: the three card door openings are plain doorways. A body stands in each and on both sides.
                        foreach (var door in Run.Security.Doors)
                            foreach (float along in new[] { -1.6f, 0, 1.6f })
                                RequireStand(door.transform.position + door.transform.forward * along, "the doorway where " + door.name + " was, at " + along + " m");
                        for (int lane = -1; lane <= 1; lane++)
                            RequireStand(Run.Exit.transform.TransformPoint(new Vector3(13.15f, 0.1f, lane * 0.8f)), "the place in front of the exit door");
                        RequireStand(Run.Exit.transform.TransformPoint(new Vector3(17.3f, 0.1f, 0)), "the exit landing");
                        RequireStand(Run.CctvStationUsePosition, "the place in front of the Security seat");
                        RequireStand(Run.Devices.DefenseSwitch.position + Run.Devices.DefenseSwitch.forward * 1.65f, "the place in front of the switch");
                        RequireStand(Run.Devices.DefenseFuse.position + Run.Devices.DefenseFuse.forward * 1.65f, "the place in front of the fuse");
                        RequireStand(floor.DefenseZone.position, "the middle of the slow zone");
                        RequireStand(floor.DefenseZone.position + Vector3.left * 2, "the monster's start in the slow zone");
                    }
                    break;
                case "floor-check-cameras":
                    // The ten cameras are on: every player has a housing at each placed eye.
                    if (Elapsed < 0.5) return true;
                    Require(rooms.CctvCameras.IsValid && Run.CctvReady, "the cameras are on");
                    RequireCameras(floor);
                    break;
                case "floor-check-gone":
                {
                    // Decision 130: no security card, no card doors, no code terminal and no codes on the new floor. The
                    // game's objects for them lie out of reach under the floor, nobody carries a card and the exit stays shut.
                    if (Elapsed < 0.5) return true;
                    const float gone = -40;
                    Require(Run.Terminal.transform.position.y < gone, "the code terminal is gone: " + Run.Terminal.transform.position);
                    foreach (string clue in new[] { "Room 1 symbol clue", "Room 1 symbol clue text", "Room 2 translation key", "Room 2 translation key text" })
                        Require(Run.PrivateClues.Find(clue).position.y < gone, clue + " is gone: " + Run.PrivateClues.Find(clue).position);
                    Require(Run.Security.Card.transform.position.y < gone, "the security card is gone: " + Run.Security.Card.transform.position);
                    foreach (Transform item in Run.Security.transform)
                        Require(item.position.y < gone, item.name + " is gone: " + item.position);
                    for (int i = 0; i < 4; i++) Require(!Run.HasSecurityCard(ids[i]), "player " + i + " carries no card");
                    Require(!Run.Exit.IsOpen && !Run.Finale.Started && !Run.FloorExitReady, "the exit is shut");
                    break;
                }
                case "floor-walk-doorways":
                {
                    // A survivor walks through each of the three doorways on their own feet: no door and no frame is left.
                    const float each = 3f;
                    var doors = Run.Security.Doors;
                    if (!acted) { acted = true; jumpStep = -1; }
                    int at = Mathf.Min((int)(Elapsed / each), doors.Length);
                    if (slot == 0 && at > jumpStep)
                    {
                        if (jumpStep >= 0)
                        {
                            var done = doors[jumpStep].transform;
                            float passed = Vector3.Dot(Player(reader).transform.position - done.position, done.forward);
                            Require(passed > 0.8f, "a survivor walks through the doorway where " + done.name + " was: " + passed + " m past its middle");
                        }
                        if (at < doors.Length)
                            Player(reader).ResetForRunOnServer(new Vector3(doors[at].transform.position.x, 0.1f, doors[at].transform.position.z) - doors[at].transform.forward * 1.6f);
                        jumpStep = at;
                    }
                    if (at < doors.Length)
                    {
                        float into = (float)(Elapsed - at * each);
                        if (slot == reader) local.SubmitTestInput(into > 0.8f && into < 1.6f ? Vector2.up : Vector2.zero, doors[at].transform.eulerAngles.y);
                        return true;
                    }
                    break;
                }
                case "floor-check-ended":
                    // The host ends this round; the third round ends through the exit (stone-escape).
                    if (Run.PvpRunning || Elapsed < 0.5) return true;
                    Require(Run.Lobby.Reason == PvpStopReason.HostEnded, "the host ended the round on the new floor: " + Run.Lobby.Reason);
                    break;
                case "floor-host-jumps":
                {
                    // The host's test keys: each jump lands the host at its place, facing the thing, and moves nobody else. The last
                    // one, 9, goes on with each press: the fire, the glasses, the symbols, the rolled sheet, the stone wall.
                    const float each = 0.7f;
                    int jumps = RoomTestRun.HostJumpNames.Length + 4;
                    RoomTestRun.HostJump To(int step) => (RoomTestRun.HostJump)Mathf.Min(step, (int)RoomTestRun.HostJump.Stones);
                    if (slot != 0)
                    {
                        if (!acted) { acted = true; Require(!Run.TryHostJump(RoomTestRun.HostJump.Seat), "only the host jumps"); }
                        if (Elapsed < 0.3) return true;
                        break;
                    }
                    if (!acted)
                    {
                        acted = true; jumpStep = -1;
                        for (int i = 1; i < 4; i++) jumpOthers[i] = Player(i).transform.position;
                    }
                    int at = Mathf.Min((int)(Elapsed / each), jumps);
                    if (jumpStep >= 0 && at > jumpStep)
                    {
                        string name = RoomTestRun.HostJumpNames[(int)To(jumpStep)] + " (press " + (jumpStep + 1) + ")";
                        var (feet, look) = JumpPlace(floor, To(jumpStep), jumpStep - (int)RoomTestRun.HostJump.Stones);
                        var body = Player(0).transform.position;
                        // The host lands 0.9 m beside the glasses and the rolled sheet, on a side with room: at most 1.8 m from the place north of them.
                        bool beside = jumpStep == (int)RoomTestRun.HostJump.Stones + 1 || jumpStep == (int)RoomTestRun.HostJump.Stones + 3;
                        Require(Vector2.Distance(new Vector2(body.x, body.z), new Vector2(feet.x, feet.z)) < (beside ? 1.85f : 0.3f) && body.y < 0.5f,
                            "the host stands at " + name + ": " + body + ", not " + feet);
                        var flat = look - body; flat.y = 0;
                        if (flat.magnitude > 0.5f)
                            Require(Mathf.Abs(Mathf.DeltaAngle(Player(0).transform.eulerAngles.y, Quaternion.LookRotation(flat).eulerAngles.y)) < 15,
                                "the host faces " + name + ": " + Player(0).transform.eulerAngles.y);
                        for (int i = 1; i < 4; i++)
                            Require(Vector3.Distance(Player(i).transform.position, jumpOthers[i]) < 0.05f, "player " + i + " stays where they are at " + name);
                    }
                    if (at > jumpStep && at < jumps) Require(Run.TryHostJump(To(at)), "the host jumps to " + RoomTestRun.HostJumpNames[(int)To(at)]);
                    jumpStep = at;
                    if (at < jumps) return true;
                    // P shows the answer. L takes it off again in pipe-friend, which switches it on once more for the next floor-start.
                    Run.SwitchHostAnswer(); Require(Run.HostJumpHelp.Contains("Answer: "), "P shows the answer: " + Run.HostJumpHelp);
                    break;
                }
                case "floor-place-station":
                    // Client 2 stands at the Security seat; the others wait at their entries.
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Require(floor.TryGetEntry(Run.Lobby, ids[i], out var pos), "entry of player " + i);
                            Player(i).ResetForRunOnServer(i == reader ? Run.CctvStationUsePosition : pos);
                        }
                    }
                    local.SubmitTestInput(Vector2.zero, slot == reader ? Run.CctvStationFacingYaw : 90);
                    if (Elapsed < 0.8) return true;
                    Require(Vector3.Distance(Player(reader).transform.position, Run.CctvStationUsePosition) < 0.3f, "a survivor stands at the Security seat");
                    break;
                case "floor-zone-walk":
                {
                    // The monster walks east through the slow zone while it is on: half speed, and inside the zone all the way.
                    var area = Run.GetComponentInChildren<DefensePresentation>(true).Area;
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        var from = floor.DefenseZone.position + Vector3.left * 2;
                        Player(monsterSlot).ResetForRunOnServer(new Vector3(from.x, 0.1f, from.z));
                    }
                    local.SubmitTestInput(slot == monsterSlot && Elapsed >= 0.8 && Elapsed < 1.8 ? Vector2.up : Vector2.zero, 90);
                    if (!sampled && Elapsed >= 0.45) { sampled = true; walkFrom = Player(monsterSlot).transform.position; }
                    if (Elapsed < 3.2) return true;
                    Require(Run.DefenseActive, "the slow zone is still on when the walk is measured");
                    float walked = Vector3.Distance(walkFrom, Player(monsterSlot).transform.position);
                    float scale = Run.MonsterWalk / Run.Chase.Tuning.SurvivorWalk;
                    Require(area.ContainsFeet(walkFrom) && area.ContainsFeet(Player(monsterSlot).transform.position),
                        "the monster walks inside the slow zone: from " + walkFrom + " to " + Player(monsterSlot).transform.position);
                    Require(walked >= 1.6f * scale && walked <= 2.5f * scale, "the monster walks at half speed in the slow zone: " + walked + " m in one second");
                    break;
                }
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
                    // The map marks the stone wall of this round, for its carrier alone.
                    int stoneWall = StonePuzzleDeal.Create(StoneSeed, StoneRules.Spots).Place;
                    Require(local.StoneMark == (slot == reader ? stoneWall : -1), "only the map's carrier knows the stone wall from the map: " + local.StoneMark);
                    if (slot == reader)
                    {
                        var onPaper = Run.MapSheet.OnPaper(floor.Stones.Places[stoneWall].position);
                        Require(local.TestMark != null && local.TestMark.gameObject.activeInHierarchy &&
                            Vector2.Distance(local.TestMark.localPosition, onPaper) < 0.0005f, "the map shows its mark at the stone wall");
                    }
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
                        RequireCameras(floor);
                        foreach (var placement in floor.Placements)
                            Require(Vector3.Distance(placement.Target.position, placement.Pose.position) < 0.001f &&
                                Quaternion.Angle(placement.Target.rotation, placement.Pose.rotation) < 0.05f,
                                "the late join has " + placement.Target.name + " at its new-floor place");
                        // The gates as the host has them: one that somebody left open stands open, the others closed.
                        RequireGates(floor);
                    }
                    break;
                }
                case "floor-check-on":
                    if (!Run.PvpRunning || Elapsed < 0.5) return true;
                    Require(Run.Lobby.Layout == FloorLayouts.Base && rooms.ShownLayout == null, "a round on today's Floor 1");
                    Require(local.AtPipe == PipeMouth.None, "nobody stands at a pipe of the new floor any more: " + local.AtPipe);
                    Require(Run.TestWallShown && Run.HasWallPresentation, "today's floor has its shifting wall");
                    Require(Run.Panel.transform.position.y > 0 && Run.Panel.gameObject.activeInHierarchy, "today's floor has its test panel: " + Run.Panel.transform.position);
                    Require(rooms.CctvCameras.IsValid && Run.CctvFeedName(0) == rooms.CctvCameras.Feeds[0].Name, "today's floor has its own camera names: " + Run.CctvFeedName(0));
                    Require(rooms.TryGetCctvPose(0, out var home, out _) && Run.TestCameraLed(0) != null && Vector3.Distance(Run.TestCameraLed(0).transform.position, home) < 0.2f,
                        "today's floor has camera 1 back at its own place");
                    if (slot == 0) Require(Run.TryShiftWall(), "the host's button moves the shifting wall on today's floor");
                    break;
                default: throw new InvalidOperationException("unknown new floor command " + command);
            }
            Ack();
            return true;
        }

        // A room has a ceiling (the rock between the rooms has none), floor under the feet and room for a body.
        // Where each of the host's test keys must land and what the host must face there, worked out from the round's things.
        private (Vector3 feet, Vector3 look) JumpPlace(JourneyFloorLayout floor, RoomTestRun.HostJump to, int again)
        {
            var devices = Run.Devices;
            switch (to)
            {
                case RoomTestRun.HostJump.Seat: return (Run.CctvStationUsePosition, devices.CctvPose.position);
                case RoomTestRun.HostJump.Switch: return (devices.DefenseSwitch.position + devices.DefenseSwitch.forward * 1.65f, devices.DefenseSwitch.position);
                case RoomTestRun.HostJump.Zone: return (floor.DefenseZone.position, floor.DefenseZone.position);
                case RoomTestRun.HostJump.Fuse: return (devices.DefenseFuse.position + devices.DefenseFuse.forward * 1.65f, devices.DefenseFuse.position);
                case RoomTestRun.HostJump.Holding:
                    Require(session.Rooms.TryGetHoldingPosition(0, out var hold), "Holding spot 1");
                    return (hold + Vector3.back * 1.5f, hold);
                case RoomTestRun.HostJump.PaperMap: return (floor.MapHome.position + floor.MapHome.forward * 1.1f, floor.MapHome.position);
                case RoomTestRun.HostJump.Exit:
                {
                    // One metre in front of the door leaf, so the exit key opens the door from where the jump lands.
                    var exit = Run.Exit.transform; var leaf = Run.ExitLeaf;
                    Require(leaf != null, "the exit has its door leaf");
                    Vector3 door = exit.InverseTransformPoint(leaf.GetComponentInChildren<Collider>(true).bounds.center);
                    Vector3 stand = exit.TransformPoint(new Vector3(door.x - 1, 0, door.z)); stand.y = exit.TransformPoint(new Vector3(13.15f, 0.1f, 0)).y;
                    Vector3 face = exit.TransformPoint(new Vector3(door.x, 0, door.z)); face.y = stand.y;
                    return (stand, face);
                }
                case RoomTestRun.HostJump.Camera:
                {
                    var eye = session.Rooms.CctvCameras.Anchor(0);
                    return (eye.position + eye.forward * ((eye.position.y - 1) / -eye.forward.y), eye.position);
                }
                case RoomTestRun.HostJump.Stones:
                {
                    var set = floor.Stones; var board = Run.Stones;
                    Require(board.Lies(StoneThing.Glasses) && board.Lies(StoneThing.Sheet), "the glasses and the rolled sheet lie somewhere at the start");
                    if (again == 1 || again == 3) { var thing = again == 1 ? board.GlassesAt : board.SheetAt; return (thing + Vector3.forward * 0.9f, thing); }
                    var wall = again == 0 ? set.Fire : again == 2 ? set.Colours : set.Places[Run.TestStoneDeal.Place];
                    return (wall.TransformPoint(0, 0, -1.2f), wall.position);
                }
                default:
                    Require(floor.TryGetEntry(Run.Lobby, ids[0], out var start), "the host's entry");
                    return (start, start);
            }
        }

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
