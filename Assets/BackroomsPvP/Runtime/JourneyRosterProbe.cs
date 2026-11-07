using System;
using System.Reflection;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private JourneyRoster observedRoster;
        private RoomTestRun observedRosterRun;
        private readonly JourneyRosterMember[] originalRosterMembers = new JourneyRosterMember[4];
        private ulong rosterDepartureConnection;
        private JourneyRoster ReadJourneyRoster(RoomTestRun run) => run == null ? null : (JourneyRoster)typeof(RoomTestRun)
            .GetField("acceptedJourneyRoster", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);
        private bool StepJourneyRoster()
        {
            if (command == null || !command.StartsWith("roster-", StringComparison.Ordinal)) return false;
            if (command == "roster-cleared")
            {
                if (!Offline()) return true;
                Require(ReadJourneyRoster(observedRosterRun) == null && (observedRoster == null || !observedRoster.IsOpen), "despawn clears/ closes accepted roster");
                Ack(); return true;
            }
            if (command == "roster-departed" && slot == 1 && !manager.IsConnectedClient)
            {
                if (Offline()) Ack();
                return true;
            }
            if (Local == null || Run == null || !Run.IsSpawned) return true;
            observedRosterRun = Run;
            Local.SubmitTestInput(Vector2.zero, 90);
            if (slot != 0)
            {
                Require(ReadJourneyRoster(Run) == null, "server-only roster leaked to client"); Ack(); return true;
            }
            switch (command)
            {
                case "roster-idle":
                    Require(!Run.PvpRunning && ReadJourneyRoster(Run) == null, "fresh lobby has no accepted roster"); break;
                case "roster-guard":
                    var priorRoster = ReadJourneyRoster(Run); var priorLobby = Run.Lobby; var priorResult = Run.LastResult;
                    uint priorStamp = Run.Stamp; int priorPuzzle = Run.Terminal.PuzzleId; bool solved = Run.Terminal.IsSolved;
                    var positions = new uint[4]; var lives = new uint[4];
                    for (int i = 0; i < 4; i++) { positions[i] = Player(i).RepositionEpoch; lives[i] = Player(i).Life.Epoch; }
                    Require(session.TryGetParticipantId(ids[1], out var participant), "identity guard participant setup");
                    Require(LanLocalIdentity.TryLoad(session.LanProfileDirectory, 1, false, out var profile), "identity guard profile setup");
                    Require(IdentityRegistry.Release(ids[1]), "temporarily missing trusted mapping");
                    try
                    {
                        Require(!Run.StartTestPvpRound(0) && Run.Stamp == priorStamp && Run.Lobby.Equals(priorLobby) &&
                            Run.LastResult.Equals(priorResult) && Run.Terminal.PuzzleId == priorPuzzle && Run.Terminal.IsSolved == solved &&
                            ReferenceEquals(ReadJourneyRoster(Run), priorRoster), "identity preflight is atomic before any world reset");
                        for (int i = 0; i < 4; i++) Require(Player(i).RepositionEpoch == positions[i] && Player(i).Life.Epoch == lives[i], "identity guard preserved player state");
                    }
                    finally
                    {
                        Require(IdentityRegistry.TryBind(profile, ids[1], out var restored, out bool known) && restored == participant && known, "restore exact participant mapping");
                    }
                    break;
                case "roster-running":
                    var current = ReadJourneyRoster(Run);
                    Require(Run.PvpRunning && current != null && current.IsOpen && current.BoundCount == 4 &&
                        !ReferenceEquals(current, observedRoster) && (observedRoster == null || !observedRoster.IsOpen), "new accepted roster after successful reset");
                    observedRoster = current; rosterDepartureConnection = ids[1];
                    for (int i = 0; i < 4; i++)
                    {
                        var member = current.MemberAt(i); ulong connection = Run.Lobby.PlayerAt(i);
                        Require(session.TryGetParticipantId(connection, out var expected) && member.ParticipantId == expected && member.ConnectionId == connection &&
                            member.Mode == JourneyConnectionMode.RoundPlayer && member.OriginalRole ==
                            (connection == Run.Lobby.Monster ? JourneyRosterRole.Monster : JourneyRosterRole.Survivor), "accepted original identity/role/binding");
                        originalRosterMembers[i] = member;
                    }
                    break;
                case "roster-same": case "roster-stopped":
                    Require(ReferenceEquals(ReadJourneyRoster(Run), observedRoster) && observedRoster.BoundCount == 4 &&
                        observedRoster.IsOpen == (command == "roster-same"), "roster lifetime across life/stop transitions");
                    for (int i = 0; i < 4; i++) Require(originalRosterMembers[i].Equals(observedRoster.MemberAt(i)), "life transition/stop rewrote original facts or connections");
                    break;
                case "roster-departed":
                    bool monsterLeft = Run.LastResult.Reason == PvpStopReason.PlayerLeft;
                    Require(ReferenceEquals(ReadJourneyRoster(Run), observedRoster) && !observedRoster.IsOpen &&
                        (monsterLeft ? observedRoster.BoundCount == 3 && Run.LastResult.Departed == rosterDepartureConnection :
                            observedRoster.BoundCount == 4 && Run.LastResult.Reason == PvpStopReason.HostEnded),
                        "result retained the bindings at monster departure or explicit host end");
                    for (int i = 0; i < 4; i++)
                    {
                        var before = originalRosterMembers[i]; var after = observedRoster.MemberAt(i);
                        bool departed = monsterLeft && before.ConnectionId == rosterDepartureConnection;
                        Require(before.ParticipantId == after.ParticipantId && before.OriginalRole == after.OriginalRole &&
                            after.ConnectionId == (departed ? ulong.MaxValue : before.ConnectionId) &&
                            after.Mode == (departed ? JourneyConnectionMode.Disconnected : JourneyConnectionMode.RoundPlayer), "departure retained original roster facts");
                        if (departed) Require(!observedRoster.TryRejoinAsSpectator(after.ParticipantId, 9999), "ended round cannot be resumed through roster model");
                    }
                    break;
                default: throw new InvalidOperationException("unknown roster command");
            }
            Ack(); return true;
        }
#endif
    }
}
