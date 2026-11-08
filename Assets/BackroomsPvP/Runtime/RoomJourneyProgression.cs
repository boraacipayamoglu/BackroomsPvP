using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private void BeginFloorIntermission()
        {
            var next = Lobby;
            next.Phase = PvpPhase.Intermission;
            transitionInProgress = true;
            try
            {
                CloseFloorInteractions();
                stamp.Value = unchecked(Stamp + 2);
                lobby.Value = next;
                Debug.Log("[BPVP-JOURNEY] Floor 1 cleared; waiting for the host.");
            }
            finally { transitionInProgress = false; }
        }

        public bool TryContinueJourney()
        {
            if (!IsHost || !BetweenFloors) return false;
            CheckPvpOutcome(continueJourney: true);
            return PvpRunning && Lobby.Floor == 2;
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
