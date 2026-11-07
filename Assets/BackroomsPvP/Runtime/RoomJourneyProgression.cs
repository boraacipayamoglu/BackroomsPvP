using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private const double IntermissionSeconds = 10;

        private void BeginFloorIntermission()
        {
            var next = Lobby;
            next.Phase = PvpPhase.Intermission;
            next.NextFloorAt = NetworkManager.ServerTime.Time + IntermissionSeconds;
            transitionInProgress = true;
            try
            {
                CloseFloorInteractions();
                stamp.Value = unchecked(Stamp + 2);
                lobby.Value = next;
                Debug.Log("[BPVP-JOURNEY] Floor 1 cleared; starting 10-second intermission.");
            }
            finally { transitionInProgress = false; }
        }

        private void AdvanceJourneyWhenDue()
        {
            var next = Lobby;
            if (NetworkManager.ServerTime.Time < next.NextFloorAt) return;
            next.Floor = 2;
            next.Phase = PvpPhase.Running;
            next.NextFloorAt = 0;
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
