using UnityEngine;
using Unity.Netcode;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        public JourneyElevatorCabin Elevator;
        private readonly NetworkVariable<double> descentStarted = new();
        private readonly NetworkVariable<byte> elevatorReady = new();
        private readonly NetworkVariable<byte> elevatorParty = new();
        public double DescentSeconds => BetweenFloors ? System.Math.Max(0, NetworkManager.ServerTime.Time - descentStarted.Value) : 0;
        public byte ElevatorReadyCount => elevatorReady.Value;

        private void BeginFloorIntermission()
        {
            var next = Lobby;
            next.Phase = PvpPhase.Intermission;
            transitionInProgress = true;
            try
            {
                CloseFloorInteractions();
                descentStarted.Value = NetworkManager.ServerTime.Time;
                elevatorReady.Value = 0;
                elevatorParty.Value = (byte)acceptedJourneyRoster.BoundCount;
                stamp.Value = unchecked(Stamp + 2);
                lobby.Value = next;
                Debug.Log("[BPVP-JOURNEY] Floor 1 cleared. Elevator descending.");
            }
            finally { transitionInProgress = false; }
        }

        internal bool CanConfirmElevator(ulong connection) =>
            IsServer && BetweenFloors && !transitionInProgress &&
            acceptedJourneyRoster != null && acceptedJourneyRoster.TryGetConnection(connection, out _) &&
            Session.IsPlayerReady(connection);

        private bool ElevatorPartyReady()
        {
            int party = acceptedJourneyRoster.BoundCount;
            int ready = 0;
            for (int i = 0; i < JourneyRoster.Capacity; i++)
            {
                var member = acceptedJourneyRoster.MemberAt(i);
                if (member.Mode != JourneyConnectionMode.Disconnected &&
                    NetworkManager.ConnectedClients.TryGetValue(member.ConnectionId, out var client) &&
                    client.PlayerObject != null && client.PlayerObject.TryGetComponent<LanPlayer>(out var player) &&
                    player.ElevatorReadyFor(Stamp)) ready++;
            }
            elevatorParty.Value = (byte)party;
            elevatorReady.Value = (byte)ready;
            return party > 0 && ready == party;
        }

        private void AdvanceJourney()
        {
            var next = Lobby;
            next.Floor = 2;
            next.Phase = PvpPhase.Running;
            if (!ResetTestWorld(next, nextFloor: true))
            {
                EndPvpRound(PvpStopReason.FloorUnavailable, ulong.MaxValue);
                return;
            }
            stamp.Value = unchecked(Stamp + 2);
            lobby.Value = next;
            Debug.Log("[BPVP-JOURNEY] Floor 2 started with the same roster and monster.");
        }
    }
}
