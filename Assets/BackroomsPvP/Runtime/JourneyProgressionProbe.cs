using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private PvpLobbyState firstFloor;
        private RoundResult previousJourneyResult;
        private uint firstFloorStamp, firstFloorLife;
        private int firstFloorPuzzle;
        private bool journeyRejoinCase;
        private float firstShaftHeight;
        private ulong returningParticipant;
        private ulong firstFloorTopology;
        private long journeyVoiceReceived, journeyVoiceDropped, journeyVoiceForwarded;
        private double journeyVoiceBegan, nextJourneyVoiceFrame;
        private readonly byte[] journeyVoicePcm = new byte[VoiceAudioBuffer.FrameBytes];

        private bool StepJourneyProgression()
        {
            if (!command.StartsWith("journey-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (command == "journey-return") return StepJourneyReturn(local);
            if ((command == "journey-interrupt" || command == "journey-last-rider-leaves") && slot == 1)
            {
                if (command == "journey-last-rider-leaves" && !acted)
                {
                    Require(Run.BetweenFloors && !local.ElevatorReadyFor(Run.Stamp), "departing survivor already voted");
                    acted = true;
                    manager.Shutdown();
                }
                if (Offline()) Ack();
                return true;
            }
            if (Run == null || local == null) return true;
            const int codeActor = 2;
            switch (command)
            {
                case "journey-start": case "journey-start-client-monster": case "journey-start-return":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        monsterSlot = command == "journey-start-client-monster" ? 1 : 0;
                        int index = Array.FindIndex(new[] { Run.Lobby.Player0, Run.Lobby.Player1,
                            Run.Lobby.Player2, Run.Lobby.Player3 }, id => id == ids[monsterSlot]);
                        Require(Run.StartTestJourney(index), "two-floor start denied");
                    }
                    if (!Run.PvpRunning || Elapsed < 0.5 || voice.CommunicationContext.Scope != VoiceScope.Round ||
                        voice.CommunicationContext.Stamp != Run.Stamp || !voice.CommunicationContext.IsUsable) return true;
                    monsterSlot = command == "journey-start-client-monster" ? 1 : 0;
                    journeyRejoinCase = command == "journey-start-return";
                    targetSlot = 1;
                    firstFloor = Run.Lobby;
                    previousJourneyResult = Run.LastResult;
                    firstFloorPuzzle = Run.Terminal.PuzzleId;
                    firstFloorStamp = Run.Stamp;
                    firstFloorTopology = voice.CommunicationContext.Topology;
                    firstFloorLife = local.Life.Epoch;
                    Require(firstFloor.Floor == 1 && firstFloor.Monster == ids[monsterSlot] && !Run.Terminal.IsSolved,
                        "Floor 1 initial state");
                    Require(!session.Rooms.FloorTwoSigns.activeSelf &&
                        !session.Rooms.FloorTwoLayout.gameObject.activeSelf &&
                        session.Rooms.FloorTwoLayout.BaseGeometry.activeSelf &&
                        session.Rooms.TryGetVoiceProfile(new Vector3(38, 0.1f, 47), FloorLayouts.Base, out int firstSector, out _) &&
                        firstSector == 3, "Floor 1 inherited Floor 2 voice or signs");
                    break;
                case "journey-voice-prime": case "journey-voice-stale": case "journey-voice-fresh":
                    return StepJourneyVoice();
                case "journey-radio-a": return StepJourneyVoice(1);
                case "journey-radio-b": return StepJourneyVoice(2);
                case "journey-radio-c": return StepJourneyVoice(3);
                case "journey-radio-d": return StepJourneyVoice(4);
                case "journey-radio-d-to-c": return StepJourneyVoice(4, 3);
                case "journey-radio-c-to-d": return StepJourneyVoice(3, 4);
                case "journey-code-position":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Player(codeActor).ResetForRunOnServer(Run.Terminal.StandingFeet);
                    }
                    if (Elapsed < 0.6) return true;
                    break;
                case "journey-solve": case "journey-stale-code":
                    bool stale = command == "journey-stale-code";
                    if (!acted && slot == codeActor && Elapsed > 0.35)
                    {
                        acted = true;
                        local.SendTestStaleCode(stale ? firstFloorStamp : Run.Stamp, Run.Terminal.NetworkObject,
                            PuzzleMapping.Answer(Run.Terminal.PuzzleId), Run.Terminal.transform.eulerAngles.y + 180f);
                    }
                    if (Elapsed < 0.9 || !stale && !Run.Finale.Started) return true;
                    Require(Run.Terminal.IsSolved != stale && Run.Exit.IsOpen != stale && Run.Finale.Started != stale,
                        "floor-local code or escape deadline");
                    break;
                case "journey-partial-boarding":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        for (int i = 1; i <= 2; i++)
                            Player(i).ResetForRunOnServer(Run.Exit.transform.TransformPoint(new Vector3(17.3f, 0.1f, i - 1)));
                    }
                    if (Elapsed < 1) return true;
                    Require(Run.PvpRunning && Run.Lobby.Floor == 1 && Run.Exit.IsOpen && !Run.BetweenFloors,
                        "elevator departed with a free survivor outside");
                    if (slot == 0) Require(Run.Exit.ContainsLanding(Player(1).transform.position) &&
                        Run.Exit.ContainsLanding(Player(2).transform.position) &&
                        !Run.Exit.ContainsLanding(Player(3).transform.position), "partial boarding positions");
                    break;
                case "journey-land":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        for (int i = 0; i < 4; i++)
                        {
                            var player = Player(i);
                            if (Run.AssignedRole(ids[i]) == VoiceRole.Survivor && player.Life.IsFree)
                                player.ResetForRunOnServer(Run.Exit.transform.TransformPoint(new Vector3(17.3f, 0.1f, (i - 2) * 0.7f)));
                        }
                    }
                    if (Run.PvpRunning || Elapsed < 0.6) return true;
                    if (Run.LastResult.Floor == 2 && Run.Lobby.Reason == PvpStopReason.SurvivorsWon) break;
                    Require(Run.BetweenFloors && Run.JourneyInProgress && !Run.GameplayOpen && Run.Lobby.Floor == 1 &&
                        Run.Stamp == firstFloorStamp + 2 && Run.LastResult.Equals(previousJourneyResult) &&
                        !local.CanAttack && !local.CctvAllowed &&
                        !local.SpectatingAllowed && local.LocalCamera.cullingMask == Run.Elevator.ViewMask, "intermission boundaries");
                    if (slot == 0) Require(!Run.TryStartPvpRound() && !Run.TryStartJourney(), "intermission allowed a new roster");
                    break;
                case "journey-vote-before-return":
                    if (!acted && slot == 3)
                    {
                        local.ConfirmElevatorReady();
                        acted = true;
                    }
                    if (Run.ElevatorReadyCount != 1) return true;
                    break;
                case "journey-ready-except-one":
                    if (!acted && slot != 1)
                    {
                        acted = true;
                        local.ConfirmElevatorReady();
                    }
                    if (Run.ElevatorReadyCount != 3) return true;
                    Require(Run.BetweenFloors && local.ElevatorReadyFor(Run.Stamp) == (slot != 1), "three connected votes");
                    break;
                case "journey-last-rider-leaves":
                    if (Run.BetweenFloors) return true;
                    Require(Run.PvpRunning && Run.Lobby.Floor == 2 && Run.Stamp == firstFloorStamp + 4 &&
                        Run.Lobby.Monster == firstFloor.Monster && Run.LastResult.Equals(previousJourneyResult),
                        "last unready survivor leaving did not advance the original journey");
                    Require(!Run.HasSecurityCard(ids[1]) && !Run.Security.Card.enabled, "departed rider supplied a card");
                    break;
                case "journey-arrived":
                    // Leave one participant unready past the old automatic delay.
                    // The returning spectator is the last confirmation in the rejoin case.
                    int last = journeyRejoinCase ? 3 : 1;
                    if (Run.BetweenFloors && !acted && slot != last && Elapsed > 0.6)
                    {
                        acted = true;
                        local.ConfirmElevatorReady();
                        local.ConfirmElevatorReady();
                    }
                    if (slot == last && !acted && Elapsed > (journeyRejoinCase ? 2 : 11))
                    {
                        Require(Run.BetweenFloors && !local.ElevatorReadyFor(Run.Stamp), "last rider received an automatic confirmation");
                        if (Run.ElevatorReadyCount != 3) return true;
                        Require(Run.Elevator.Shaft.activeInHierarchy && Run.DescentSeconds > 1, "waiting elevator stopped");
                        var height = Run.Elevator.ShaftBands[0].localPosition.y;
                        if (!sampled)
                        {
                            sampled = true;
                            firstShaftHeight = height;
                            return true;
                        }
                        if (Mathf.Abs(firstShaftHeight - height) < 0.1f) return true;
                        local.ConfirmElevatorReady();
                        acted = true;
                    }
                    if (Run.BetweenFloors || Elapsed < 0.5) return true;
                    if (!Run.PvpRunning || Run.Lobby.Floor != 2) throw new InvalidOperationException("Floor 2 did not start");
                    if (local.InputStamp != Run.Stamp || voice.CommunicationContext.Stamp != Run.Stamp ||
                        voice.CommunicationContext.Scope != VoiceScope.Round || !voice.CommunicationContext.IsUsable) return true;
                    Require(voice.CommunicationContext.Topology != firstFloorTopology, "new floor reused the previous voice topology");
                    Require(session.Rooms.FloorTwoSigns.activeSelf &&
                        session.Rooms.FloorTwoLayout.gameObject.activeSelf &&
                        !session.Rooms.FloorTwoLayout.BaseGeometry.activeSelf &&
                        session.Rooms.TryGetCommunication(2, out var floorTwo) && floorTwo.RoomCount == 4,
                        "Floor 2 signs or graph did not activate");
                    Require(Run.Lobby.Round == firstFloor.Round && Run.Lobby.Monster == firstFloor.Monster &&
                        Run.Stamp == firstFloorStamp + 4 && Run.LastResult.Equals(previousJourneyResult) &&
                        Run.Terminal.PuzzleId != firstFloorPuzzle && !Run.Terminal.IsSolved && !Run.Exit.IsOpen &&
                        !Run.Finale.Started && !Run.Station.Occupied && !voice.PartyVoice, "Floor 2 reset, roster or voice");
                    if (journeyRejoinCase && slot == 3)
                    {
                        if (local.SpectatorTargetId == ulong.MaxValue) return true;
                        Require(local.RejoinedSpectator && local.SpectatingAllowed && !local.BodyRenderer.enabled &&
                            Run.AssignedRole(manager.LocalClientId) == VoiceRole.Unknown && !voice.TestCanSetupMicrophone() &&
                            local.SpectatorTargetId != ids[monsterSlot], "returning spectator acquired play or monster view on Floor 2");
                    }
                    else if (!journeyRejoinCase && slot == 1)
                    {
                        Require(local.Life.Condition == SurvivorCondition.Eliminated && local.Life.Captures == 2 &&
                            local.SpectatingAllowed && !local.BodyRenderer.enabled, "eliminated survivor returned to play");
                    }
                    else
                    {
                        Require(local.Life.Condition == SurvivorCondition.Healthy && local.Life.Captures == 0 &&
                            local.Life.Epoch > firstFloorLife && !local.IsProtected &&
                            session.Rooms.FloorTwoLayout.TryGetEntry(Run.Lobby, manager.LocalClientId, out var feet) &&
                            Vector3.Distance(feet, local.transform.position) < 0.3f, "Floor 2 health, captures or spawn");
                    }
                    break;
                case "journey-final-result":
                    Require(!Run.JourneyInProgress && Run.LastResult.Floor == 2 && Run.LastResult.Count == 4 &&
                        Run.LastResult.Monster == firstFloor.Monster && Run.LastResult.Round == firstFloor.Round &&
                        Run.LastResult.Reason == PvpStopReason.SurvivorsWon &&
                        Run.LastResult.Content.ToString() == "ventilation-maze" &&
                        !session.Rooms.FloorTwoLayout.gameObject.activeSelf &&
                        session.Rooms.FloorTwoLayout.BaseGeometry.activeSelf, "final escape snapshot or layout reset");
                    break;
                case "journey-interrupt":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Require(Run.BetweenFloors && Run.Lobby.Monster == ids[1], "interrupt fixture setup");
                        manager.DisconnectClient(ids[1]);
                    }
                    if (Run.JourneyInProgress || Run.Lobby.Count != 3 || Elapsed < 0.6) return true;
                    Require(Run.LastResult.Floor == 1 && Run.LastResult.Reason == PvpStopReason.PlayerLeft &&
                        Run.LastResult.Monster == ids[1] && Run.LastResult.Departed == ids[1], "intermission monster departure");
                    break;
                default: throw new InvalidOperationException("Unknown journey command " + command);
            }
            Ack();
            return true;
        }

        private bool StepJourneyVoice(int radioSector = 0, int crossedSector = 0)
        {
            const int speaker = 2, listener = 3;
            bool prime = command == "journey-voice-prime";
            bool stale = command == "journey-voice-stale";
            var channel = radioSector == 0 ? VoiceChannel.Proximity : VoiceChannel.Radio;
            int senderSector = radioSector == 0 ? 1 : radioSector;
            int listenerSector = crossedSector == 0 ? senderSector : crossedSector;
            bool blocked = stale || crossedSector != 0;
            var current = voice.CommunicationContext;
            if (!current.IsUsable || current.Scope != VoiceScope.Round || current.Stamp != Run.Stamp) return true;
            Require((current.Topology == firstFloorTopology) == prime, "wrong floor voice context in replay fixture");
            if (!acted && slot == 0)
            {
                acted = true;
                Player(speaker).ResetForRunOnServer(JourneyVoicePosition(senderSector, false, prime));
                Player(listener).ResetForRunOnServer(JourneyVoicePosition(listenerSector, true, prime));
            }
            if (!sampled && Elapsed >= 1 &&
                voice.Profiles.TryGetValue(ids[speaker], out var senderProfile) &&
                senderProfile.Room == senderSector && senderProfile.Area == senderSector &&
                voice.Profiles.TryGetValue(ids[listener], out var listenerProfile) &&
                listenerProfile.Room == listenerSector && listenerProfile.Area == listenerSector)
            {
                sampled = true;
                if (stale && slot == listener)
                    Require(voice.TestStreamIdentity(ids[speaker], VoiceChannel.Proximity) == null, "Floor 1 playback survived arrival");
                journeyVoiceReceived = voice.ReceivedPackets;
                journeyVoiceDropped = voice.DroppedPackets;
                journeyVoiceForwarded = voice.ForwardedPackets;
                File.WriteAllText(Path.Combine(folder, sequence + "-voice-" + slot), "ready");
            }
            if (!sampled) return true;
            for (int i = 0; i < 4; i++)
                if (!File.Exists(Path.Combine(folder, sequence + "-voice-" + i))) return true;
            double now = Time.realtimeSinceStartupAsDouble;
            if (!selected)
            {
                selected = true;
                journeyVoiceBegan = nextJourneyVoiceFrame = now;
            }
            if (now >= nextJourneyVoiceFrame && now - journeyVoiceBegan < 1)
            {
                nextJourneyVoiceFrame = now + 0.03;
                // Use the new floor's current stamp and profile revision to isolate the topology check.
                var old = new VoiceContext(current.Session, current.Scope, current.Stamp, firstFloorTopology);
                if (slot == speaker)
                {
                    if (stale) voice.SendTestRevisionFrame(voice.Revision, VoiceChannel.Proximity, journeyVoicePcm, old);
                    else voice.SendTestFrame(channel, journeyVoicePcm);
                }
                if (stale && slot == 0)
                    voice.SendTestOldDown(ids[listener], ids[speaker], voice.Revision, journeyVoicePcm, old);
            }
            if (now - journeyVoiceBegan < 1.7) return true;
            if (blocked && slot == 0)
                Require(voice.DroppedPackets > journeyVoiceDropped + 5 && voice.ForwardedPackets == journeyVoiceForwarded,
                    "host forwarded voice with a stale topology or across sectors");
            if (slot == listener)
            {
                Require(blocked ? voice.ReceivedPackets == journeyVoiceReceived &&
                    voice.TestStreamIdentity(ids[speaker], channel) == null :
                    voice.ReceivedPackets > journeyVoiceReceived + 5 && voice.TestPlaybackExists(ids[speaker], channel),
                    "client floor voice playback did not match topology or sector");
                Debug.Log("[BPVP-FLOOR-VOICE] PASS " + command + " topology=" + current.Topology);
            }
            Ack();
            return true;
        }

        private static Vector3 JourneyVoicePosition(int sector, bool listener, bool firstFloor)
        {
            float offset = listener ? 1.2f : 0;
            if (firstFloor) return new Vector3(-12 + offset, 0.1f, -2);
            return sector switch
            {
                1 => new Vector3(-24 + offset, 0.1f, 30),
                2 => new Vector3(24 + offset, 0.1f, 30),
                3 => new Vector3(-24 + offset, 0.1f, 66),
                4 => new Vector3(24 + offset, 0.1f, 66),
                _ => throw new ArgumentOutOfRangeException(nameof(sector))
            };
        }

        private bool StepJourneyReturn(LanPlayer local)
        {
            string left = Path.Combine(folder, sequence + "-left.ok");
            string joined = Path.Combine(folder, sequence + "-joined.id");
            if (slot == 0 && !acted)
            {
                acted = true;
                Require(Run.BetweenFloors && session.TryGetParticipantId(ids[3], out returningParticipant), "rejoin fixture setup");
                manager.DisconnectClient(ids[3]);
                File.WriteAllText(left, "left");
            }
            if (slot == 3 && File.Exists(left))
            {
                if (!acted)
                {
                    acted = true;
                    if (manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
                }
                if (!selected && Offline())
                {
                    selected = true;
                    Require(session.StartTestSession(false), "saved profile could not attempt rejoin");
                }
                if (local != null && local.OwnerClientId != ids[3]) File.WriteAllText(joined, local.OwnerClientId.ToString());
            }
            if (local == null || Run == null || !File.Exists(joined) || !ulong.TryParse(File.ReadAllText(joined), out ulong id)) return true;
            var player = RejoinPlayer(id);
            if (player == null || !voice.PartyVoice || voice.Profiles.Count != 4) return true;
            if (Run.ElevatorReadyCount != 0 || player.ElevatorReadyFor(Run.Stamp)) return true;
            Require(Run.BetweenFloors && Run.Stamp == firstFloorStamp + 2 && player.RejoinedSpectator &&
                !player.BodyRenderer.enabled, "intermission rejoin changed the transition or restored play");
            if (slot == 0) Require(session.TryGetParticipantId(id, out ulong participant) && participant == returningParticipant,
                "intermission rejoin changed participant identity");
            Ack();
            return true;
        }
#endif
    }
}
