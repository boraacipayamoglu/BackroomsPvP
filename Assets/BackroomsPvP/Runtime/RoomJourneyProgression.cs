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

        internal void CheckPvpOutcome()
        {
            if (!IsServer || !JourneyInProgress || transitionInProgress || NetworkManager.ShutdownInProgress ||
                acceptedJourneyRoster == null || !acceptedJourneyRoster.IsOpen) return;
            int free = 0, arrived = 0;
            bool monsterPresent = false;
            for (int i = 0; i < JourneyRoster.Capacity; i++)
            {
                var member = acceptedJourneyRoster.MemberAt(i);
                if (member.Mode != JourneyConnectionMode.RoundPlayer) continue;
                ulong id = member.ConnectionId;
                // Let the disconnect callback remove an original player before evaluating the reduced roster.
                if (!Session.IsPlayerReady(id) || !NetworkManager.ConnectedClients.TryGetValue(id, out var client) ||
                    client.PlayerObject == null || !client.PlayerObject.IsSpawned ||
                    !client.PlayerObject.TryGetComponent<LanPlayer>(out var player)) return;
                if (member.OriginalRole == JourneyRosterRole.Monster) { monsterPresent = true; continue; }
                if (!player.Life.IsFree) continue;
                free++;
                if (PvpRunning && Exit != null && Exit.ContainsLanding(player.GroundOnServer)) arrived++;   // also in the middle of a jump
            }
            if (!monsterPresent) return;
            if (BetweenFloors)
            {
                CheckElevatorDeparture(free);
                return;
            }
            bool open = FloorExitReady && Exit != null && Exit.IsOpen;
            var outcome = Finale.Outcome(NetworkManager.ServerTime.Time, open, JourneyRoster.Capacity - 1, free, arrived);
            if (outcome == PvpStopReason.SurvivorsWon && Lobby.Floor == 1) BeginFloorIntermission();
            else if (outcome != PvpStopReason.None) EndPvpRound(outcome, ulong.MaxValue);
        }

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

        private void CheckElevatorDeparture(int freeSurvivors)
        {
            if (freeSurvivors == 0)
            {
                EndPvpRound(PvpStopReason.MonsterWon, ulong.MaxValue);
                return;
            }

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
            if (party > 0 && ready == party) AdvanceJourney();
        }

        private void AdvanceJourney()
        {
            var next = Lobby;
            next.Floor = 2;
            next.Layout = FloorLayouts.Ventilation;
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
