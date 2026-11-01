namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // Server-only accepted roster. Existing replicated lobby/results remain unchanged.
        private JourneyRoster acceptedJourneyRoster;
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
        private void CloseJourneyRoster(ulong departed)
        {
            if (acceptedJourneyRoster == null) return;
            if (departed != ulong.MaxValue) acceptedJourneyRoster.TryDisconnect(departed, out _);
            acceptedJourneyRoster.Close();
        }
        private void ClearJourneyRoster()
        {
            acceptedJourneyRoster?.Close(); acceptedJourneyRoster = null;
        }
    }
}
