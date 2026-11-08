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
        private ulong returningParticipant;

        private bool StepJourneyProgression()
        {
            if (!command.StartsWith("journey-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (command == "journey-return") return StepJourneyReturn(local);
            if (command == "journey-interrupt" && slot == 1)
            {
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
                    if (!Run.PvpRunning || Elapsed < 0.5) return true;
                    monsterSlot = command == "journey-start-client-monster" ? 1 : 0;
                    journeyRejoinCase = command == "journey-start-return";
                    targetSlot = 1;
                    firstFloor = Run.Lobby;
                    previousJourneyResult = Run.LastResult;
                    firstFloorPuzzle = Run.Terminal.PuzzleId;
                    firstFloorStamp = Run.Stamp;
                    firstFloorLife = local.Life.Epoch;
                    Require(firstFloor.Floor == 1 && firstFloor.Monster == ids[monsterSlot] && !Run.Terminal.IsSolved,
                        "Floor 1 initial state");
                    break;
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
                            PuzzleMapping.Answer(Run.Terminal.PuzzleId), 180);
                    }
                    if (Elapsed < 0.9 || !stale && !Run.Finale.Started) return true;
                    Require(Run.Terminal.IsSolved != stale && Run.Exit.IsOpen != stale && Run.Finale.Started != stale,
                        "floor-local code or escape deadline");
                    break;
                case "journey-land":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        for (int i = 0; i < 4; i++)
                        {
                            var player = Player(i);
                            if (Run.AssignedRole(ids[i]) == VoiceRole.Survivor && player.Life.IsFree)
                                player.ResetForRunOnServer(new Vector3(17.3f, 0.1f, (i - 2) * 0.7f));
                        }
                    }
                    if (Run.PvpRunning || Elapsed < 0.6) return true;
                    if (Run.LastResult.Floor == 2 && Run.Lobby.Reason == PvpStopReason.SurvivorsWon) break;
                    Require(Run.BetweenFloors && Run.JourneyInProgress && !Run.GameplayOpen && Run.Lobby.Floor == 1 &&
                        Run.Stamp == firstFloorStamp + 2 && Run.LastResult.Equals(previousJourneyResult) &&
                        !local.CanAttack && !local.CctvAllowed &&
                        !local.SpectatingAllowed && local.LocalCamera.cullingMask == 0, "intermission boundaries");
                    if (slot == 0) Require(!Run.TryStartPvpRound() && !Run.TryStartJourney(), "intermission allowed a new roster");
                    break;
                case "journey-arrived":
                    if (!acted && Elapsed > (journeyRejoinCase ? 0.7 : 11))
                    {
                        acted = true;
                        if (slot == 0)
                        {
                            Require(Run.BetweenFloors, "journey advanced without host approval");
                            Require(Run.TryContinueJourney() && !Run.TryContinueJourney(), "host approval was not applied exactly once");
                        }
                        else Require(!Run.TryContinueJourney(), "client advanced the journey");
                    }
                    if (Run.BetweenFloors || Elapsed < 0.5) return true;
                    if (!Run.PvpRunning || Run.Lobby.Floor != 2) throw new InvalidOperationException("Floor 2 did not start");
                    if (local.InputStamp != Run.Stamp || voice.CommunicationContext.Stamp != Run.Stamp ||
                        voice.CommunicationContext.Scope != VoiceScope.Round) return true;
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
                            session.Rooms.PvpEntries.TryGetPosition(Run.Lobby, manager.LocalClientId, out var feet) &&
                            Vector3.Distance(feet, local.transform.position) < 0.3f, "Floor 2 health, captures or spawn");
                    }
                    break;
                case "journey-final-result":
                    Require(!Run.JourneyInProgress && Run.LastResult.Floor == 2 && Run.LastResult.Count == 4 &&
                        Run.LastResult.Monster == firstFloor.Monster && Run.LastResult.Round == firstFloor.Round &&
                        Run.LastResult.Reason == PvpStopReason.SurvivorsWon, "final escape snapshot");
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
