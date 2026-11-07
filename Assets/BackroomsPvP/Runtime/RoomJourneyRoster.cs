namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // Server-only accepted roster. Existing replicated lobby/results remain unchanged.
        private JourneyRoster acceptedJourneyRoster;

        internal bool CanRejoinAsSpectator(ulong participant)
        {
            if (!IsServer || !JourneyInProgress || transitionInProgress || NetworkManager.ShutdownInProgress ||
                acceptedJourneyRoster == null || !acceptedJourneyRoster.IsOpen ||
                !acceptedJourneyRoster.TryGetParticipant(participant, out var member) ||
                member.OriginalRole != JourneyRosterRole.Survivor) return false;
            return FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, true,
                member.Mode != JourneyConnectionMode.Disconnected, acceptedJourneyRoster.BoundCount);
        }

        internal bool TryRejoinAsSpectator(ulong participant, ulong connection) =>
            CanRejoinAsSpectator(participant) && acceptedJourneyRoster.TryRejoinAsSpectator(participant, connection);

        internal bool IsRejoinedSpectatorConnection(ulong connection) =>
            IsServer && acceptedJourneyRoster != null && acceptedJourneyRoster.IsOpen &&
            acceptedJourneyRoster.TryGetConnection(connection, out var member) &&
            member.Mode == JourneyConnectionMode.RejoinedSpectator;

        private void PvpDisconnected(ulong connection)
        {
            if (!IsServer || !JourneyInProgress || NetworkManager.ShutdownInProgress || acceptedJourneyRoster == null ||
                !acceptedJourneyRoster.TryGetConnection(connection, out var member) ||
                !acceptedJourneyRoster.TryDisconnect(connection, out _)) return;

            ReleaseCctvStationOnServer(connection);
            wallCrossings.Remove(connection);
            if (member.OriginalRole == JourneyRosterRole.Monster)
            {
                EndPvpRound(PvpStopReason.PlayerLeft, connection);
                return;
            }
            if (member.Mode == JourneyConnectionMode.RoundPlayer) CheckPvpOutcome();
        }

        private bool TryPrepareJourneyRoster(PvpLobbyState starting, out JourneyRoster roster)
        {
            roster = null;
            if (!IsServer || Session == null || starting.Phase != PvpPhase.Running) return false;
            var participants = new ulong[JourneyRoster.Capacity];
            var connections = new ulong[JourneyRoster.Capacity];
            int monsterIndex = -1;
            for (int i = 0; i < connections.Length; i++)
            {
                connections[i] = starting.PlayerAt(i);
                if (!Session.TryGetParticipantId(connections[i], out participants[i])) return false;
                if (connections[i] == starting.Monster) monsterIndex = i;
            }
            return JourneyRoster.TryCreate(participants, connections, monsterIndex, out roster);
        }
        private void ClearJourneyRoster()
        {
            acceptedJourneyRoster?.Close(); acceptedJourneyRoster = null;
        }
    }
}
