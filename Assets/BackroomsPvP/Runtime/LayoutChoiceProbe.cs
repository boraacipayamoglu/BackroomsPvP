using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BackroomsPvP
{
    // Step 0 of the new floor plan (decision 128): a round starts on a chosen layout, ends on it, and today's floor
    // comes back with every shared object at its old place. Scripts/LayoutChoiceFixtureCommands.txt.
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private readonly List<(Transform target, Vector3 position, Quaternion rotation)> layoutBase =
            new List<(Transform, Vector3, Quaternion)>();
        private Color baseAmbient;
        private float baseReflections;
        private UnityEngine.Rendering.AmbientMode baseAmbientMode;
        private int baseSuns;

        // Directional lights that are on: today's floor has its sun, the new floor none (it would shine through the ceilings).
        private static int SunsOn() => UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .Count(light => light.type == LightType.Directional && light.isActiveAndEnabled);

        private bool StepLayoutChoice()
        {
            if (!command.StartsWith("layout-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (command == "layout-monster-leaves" && slot == 1)
            {
                if (!acted) { acted = true; previousId = manager.LocalClientId; manager.Shutdown(); }
                if (Offline()) Ack();
                return true;
            }
            if (command == "layout-check-base" && slot == 1 && Offline()) { Ack(); return true; }
            if (Run == null || local == null) return true;
            var rooms = session.Rooms;
            var floorTwo = rooms.FloorTwoLayout;
            switch (command)
            {
                case "layout-record":
                    Require(!Run.PvpRunning && rooms.ShownLayout == null && floorTwo != null && !floorTwo.Showing, "the lobby shows today's floor");
                    layoutBase.Clear();
                    Require(rooms.NewFloorLayout != null, "the scene has the new Floor 1");
                    foreach (var placement in floorTwo.Placements.Concat(rooms.NewFloorLayout.Placements))
                        if (!layoutBase.Exists(p => p.target == placement.Target))
                            layoutBase.Add((placement.Target, placement.Target.position, placement.Target.rotation));
                    Require(layoutBase.Count > 0, "the layouts have placements");
                    baseAmbient = RenderSettings.ambientLight; baseReflections = RenderSettings.reflectionIntensity;
                    baseAmbientMode = RenderSettings.ambientMode;
                    baseSuns = SunsOn();
                    Require(baseSuns > 0, "today's floor has its sun");
                    Ack(); break;
                case "layout-start-ventilation": case "layout-start-base": case "layout-start-journey": case "layout-start-new-floor":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        monsterSlot = 1;
                        int index = Array.FindIndex(new[] { Run.Lobby.Player0, Run.Lobby.Player1, Run.Lobby.Player2, Run.Lobby.Player3 },
                            id => id == ids[monsterSlot]);
                        Require(!Run.StartTestPvpRound(index, 7) && !Run.PvpRunning, "an unknown layout is refused");
                        bool started = command == "layout-start-journey" ? Run.StartTestJourney(index) :
                            Run.StartTestPvpRound(index, command == "layout-start-ventilation" ? FloorLayouts.Ventilation :
                                command == "layout-start-new-floor" ? FloorLayouts.NewFloorOne : FloorLayouts.Base);
                        Require(started, command + " was refused");
                    }
                    if (!Run.PvpRunning || Elapsed < 0.5 || voice.CommunicationContext.Scope != VoiceScope.Round ||
                        voice.CommunicationContext.Stamp != Run.Stamp || !voice.CommunicationContext.IsUsable) return true;
                    if (command == "layout-start-journey")
                    {
                        Require(Run.Lobby.Floor == 1 && Run.Lobby.Layout == FloorLayouts.Base && rooms.ShownLayout == null &&
                            floorTwo.BaseGeometry.activeSelf, "a journey after a Floor 2 round starts on today's Floor 1");
                        RequireAt(rooms.PvpEntries.TryGetPosition(Run.Lobby, manager.LocalClientId, out var entry), entry, local, "journey entry");
                    }
                    Ack(); break;
                case "layout-check-shown":
                    Require(Run.Lobby.Floor == 0 && Run.Lobby.Layout == FloorLayouts.Ventilation, "a one-floor round on layout 2");
                    Require(floorTwo.Showing && floorTwo.gameObject.activeSelf && !floorTwo.BaseGeometry.activeSelf &&
                        rooms.ShownLayout == floorTwo && rooms.FloorTwoSigns.activeSelf, "Floor 2 shows alone");
                    Require(Run.Elevator == null || !Run.Elevator.gameObject.activeSelf, "no elevator in a one-floor round");
                    RequireAt(floorTwo.TryGetEntry(Run.Lobby, manager.LocalClientId, out var feet), feet, local, "Floor 2 entry");
                    Require(voice.CommunicationContext.Topology != 0 && rooms.TryGetCommunication(Run.Lobby.Layout, out var areas) &&
                        areas.RoomCount == 4, "round voice uses Floor 2's four sectors");
                    Require(rooms.TryGetCommunication(FloorLayouts.Ventilation, out var mazeAreas) &&
                        rooms.TryGetContentIdentity(FloorLayouts.Ventilation, out var maze) &&
                        voice.CommunicationContext.Topology != mazeAreas.FloorVoiceId(maze, 2), "a Floor 2 round is fenced from the journey's Floor 2");
                    if (slot == 0) Require(Run.AcceptedContent != null && Run.AcceptedContent.FloorId == "ventilation-maze", "the host accepted Floor 2's content");
                    Ack(); break;
                case "layout-check-new-floor":
                {
                    var newFloor = rooms.NewFloorLayout;
                    Require(Run.Lobby.Floor == 0 && Run.Lobby.Layout == FloorLayouts.NewFloorOne, "a one-floor round on layout 3");
                    Require(newFloor.Showing && newFloor.gameObject.activeSelf && !newFloor.BaseGeometry.activeSelf && !floorTwo.Showing &&
                        rooms.ShownLayout == newFloor && !rooms.FloorTwoSigns.activeSelf, "the new Floor 1 shows alone");
                    Require(Run.Elevator == null || !Run.Elevator.gameObject.activeSelf, "no elevator on the new floor");
                    RequireAt(newFloor.TryGetEntry(Run.Lobby, manager.LocalClientId, out var entry), entry, local, "new floor entry");
                    bool monster = Run.Lobby.Monster == manager.LocalClientId;
                    Require(RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Flat && RenderSettings.reflectionIntensity == 0 &&
                        RenderSettings.ambientLight == (monster ? newFloor.MonsterAmbient : newFloor.Ambient),
                        (monster ? "the monster's dark sight" : "the new floor's light") + " is on: " + RenderSettings.ambientLight);
                    Require(SunsOn() == 0, "no sun lights the new floor: " + SunsOn() + " directional lights are on");
                    Require(rooms.TryGetVoiceProfile(local.transform.position, FloorLayouts.NewFloorOne, out int sector, out _) && sector >= 1 && sector <= 3,
                        "a voice sector at the entry");
                    Require(voice.CommunicationContext.Topology != 0 && rooms.TryGetCommunication(Run.Lobby.Layout, out var sectors) &&
                        sectors.RoomCount == 3 && sectors.RadioLinkCount == 0 && !voice.HasRadio, "round voice uses the new floor's three sectors without a radio");
                    Require(rooms.CctvCameras.IsValid && Run.CctvReady && rooms.TryGetCctvPose(0, out _, out _), "the cameras are on");
                    Require(Run.TestCameraLed(0) != null && Run.TestCameraLed(0).gameObject.activeInHierarchy, "the cameras show");
                    if (slot == 0) Require(Run.AcceptedContent != null && Run.AcceptedContent.FloorId == "new-floor-one", "the host accepted the new floor's content");
                    Ack(); break;
                }
                case "layout-voice": return StepLayoutVoice(false);
                case "layout-voice-fenced": return StepLayoutVoice(true);
                case "layout-monster-leaves":
                    if (Run.PvpRunning || Run.Lobby.Count != 3 || Elapsed < 0.5) return true;
                    Require(Run.Lobby.Reason == PvpStopReason.PlayerLeft, "the monster's departure ended the round");
                    Ack(); break;
                case "layout-check-base":
                    if (Run.PvpRunning || Elapsed < 0.5) return true;
                    if (!sampled) { sampled = true; return true; }
                    Require(Run.Lobby.Layout == FloorLayouts.Base && Run.Lobby.Floor == 0 && rooms.ShownLayout == null &&
                        floorTwo.BaseGeometry.activeSelf && !floorTwo.gameObject.activeSelf && !rooms.FloorTwoSigns.activeSelf, "today's Floor 1 shows again");
                    Require(RenderSettings.ambientLight == baseAmbient && RenderSettings.reflectionIntensity == baseReflections &&
                        RenderSettings.ambientMode == baseAmbientMode, "today's light is back: " + RenderSettings.ambientLight);
                    Require(SunsOn() == baseSuns, "today's sun is back: " + SunsOn() + " of " + baseSuns);
                    Require(rooms.NewFloorLayout != null && !rooms.NewFloorLayout.Showing && !rooms.NewFloorLayout.gameObject.activeSelf,
                        "the new Floor 1 is hidden");
                    foreach (var (target, position, rotation) in layoutBase)
                        Require(target != null && Vector3.Distance(target.position, position) < 0.001f &&
                            Quaternion.Angle(target.rotation, rotation) < 0.05f, "back at its old place: " + (target != null ? target.name : "missing"));
                    // Only the host knows the spawn places, so it checks all four players.
                    if (slot == 0)
                        foreach (var client in manager.ConnectedClients.Values)
                            RequireAt(session.TryGetSpawnPosition(client.ClientId, out var spawn), spawn,
                                client.PlayerObject.GetComponent<LanPlayer>(), "spawn place of " + client.ClientId);
                    Ack(); break;
                case "layout-check-base-round":
                    Require(Run.Lobby.Floor == 0 && Run.Lobby.Layout == FloorLayouts.Base && rooms.ShownLayout == null &&
                        floorTwo.BaseGeometry.activeSelf, "a normal round shows today's Floor 1");
                    RequireAt(rooms.PvpEntries.TryGetPosition(Run.Lobby, manager.LocalClientId, out var start), start, local, "PvP entry");
                    Ack(); break;
                default: throw new InvalidOperationException("unknown layout command " + command);
            }
            return true;
        }

        // Voice on the shown layout with real packets: two survivors at their entries hear each other (each computer's own
        // voice context must agree with the host's), and a packet stamped with another floor's voice ID is dropped by the
        // host and never heard. Floor 2 alone is fenced from the journey's Floor 2, the new floor from today's Floor 1.
        private bool StepLayoutVoice(bool fenced)
        {
            const int speaker = 2, listener = 3;
            var rooms = session.Rooms;
            var current = voice.CommunicationContext;
            if (!current.IsUsable || current.Scope != VoiceScope.Round || current.Stamp != Run.Stamp || Elapsed < 1) return true;
            bool newFloor = Run.Lobby.Layout == FloorLayouts.NewFloorOne;
            byte otherLayout = newFloor ? FloorLayouts.Base : FloorLayouts.Ventilation;
            bool hasAreas = rooms.TryGetCommunication(otherLayout, out var otherAreas);
            bool hasContent = rooms.TryGetContentIdentity(otherLayout, out var otherContent);
            Require(hasAreas && hasContent, "the other floor's voice");
            ulong other = otherAreas.FloorVoiceId(otherContent, newFloor ? 0 : 2);
            Require(other != 0 && other != current.Topology, "the other floor has another voice ID");
            if (!sampled)
            {
                if (!voice.Profiles.TryGetValue(ids[speaker], out var said) || !voice.Profiles.TryGetValue(ids[listener], out var heard)) return true;
                Require(said.Room != 0 && said.Room == heard.Room && said.Area == heard.Area,
                    "the two survivors share a voice area at their entries: " + said.Room + "/" + heard.Room);
                sampled = true;
                journeyVoiceReceived = voice.ReceivedPackets;
                journeyVoiceDropped = voice.DroppedPackets;
                journeyVoiceForwarded = voice.ForwardedPackets;
                File.WriteAllText(Path.Combine(folder, sequence + "-voice-" + slot), "ready");
            }
            for (int i = 0; i < 4; i++)
                if (!File.Exists(Path.Combine(folder, sequence + "-voice-" + i))) return true;
            double now = Time.realtimeSinceStartupAsDouble;
            if (!selected) { selected = true; journeyVoiceBegan = nextJourneyVoiceFrame = now; }
            if (now >= nextJourneyVoiceFrame && now - journeyVoiceBegan < 1)
            {
                nextJourneyVoiceFrame = now + 0.03;
                if (slot == speaker)
                {
                    if (fenced) voice.SendTestRevisionFrame(voice.Revision, VoiceChannel.Proximity, journeyVoicePcm,
                        new VoiceContext(current.Session, current.Scope, current.Stamp, other));
                    else voice.SendTestFrame(VoiceChannel.Proximity, journeyVoicePcm);
                }
            }
            if (now - journeyVoiceBegan < 1.7) return true;
            if (fenced && slot == 0)
                Require(voice.DroppedPackets > journeyVoiceDropped + 5 && voice.ForwardedPackets == journeyVoiceForwarded,
                    "the host forwarded voice stamped with another floor");
            if (slot == listener)
                Require(fenced ? voice.ReceivedPackets == journeyVoiceReceived && voice.TestStreamIdentity(ids[speaker], VoiceChannel.Proximity) == null :
                    voice.ReceivedPackets > journeyVoiceReceived + 5 && voice.TestPlaybackExists(ids[speaker], VoiceChannel.Proximity),
                    fenced ? "voice from another floor was heard" : "voice on layout " + Run.Lobby.Layout + " was not heard");
            Ack();
            return true;
        }

        private void RequireAt(bool found, Vector3 feet, LanPlayer local, string what) =>
            Require(found && Vector3.Distance(feet, local.transform.position) < 0.3f,
                "not standing at the " + what + ": " + local.transform.position + " instead of " + feet);
#endif
    }
}
