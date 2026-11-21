using Unity.Netcode;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<RoundResult> lastResult = new NetworkVariable<RoundResult>(default,
            NetworkVariableReadPermission.Everyone,NetworkVariableWritePermission.Server);
        public RoundResult LastResult => IsSpawned ? lastResult.Value : default;
        private bool transitionInProgress;
        private FloorContentIdentity acceptedContent;
        internal FloorContentIdentity AcceptedContent => acceptedContent;
        private int acceptedPuzzleId = -1;

        private void InitializeRoundLifecycle()
        {
            ClearJourneyRoster();
            transitionInProgress = false;acceptedContent=null;acceptedPuzzleId=-1;
            if (IsServer) lastResult.Value = default;
        }

        private bool EndPvpRound(PvpStopReason reason, ulong departed)
        {
            if (!IsServer || transitionInProgress || NetworkManager.ShutdownInProgress ||
                acceptedContent==null ||
                !RoundLifecycleRules.TryStop(Lobby,Stamp,reason,departed,out var stopped,out uint nextStamp) ||
                !RoundResult.TryCreate(Lobby,Stamp,reason,departed,acceptedPuzzleId,
                    LanSession.RoomProtocol,acceptedContent.ResultTag,out var result)) return false;
            transitionInProgress = true;
            try
            {
                acceptedJourneyRoster?.Close();
                lastResult.Value = result;
                stamp.Value = nextStamp;
                // Capture before this roster changes. Puzzle state stays until an explicit new start.
                lobby.Value = ReadRoster(stopped,departed);
                CloseFloorInteractions();
                UnityEngine.Debug.Log("[BPVP-LOBBY] Returned to lobby: " + reason + "; departed=" + departed);
                return true;
            }
            finally { transitionInProgress = false; }
        }

        private void CloseFloorInteractions()
        {
            station.Value = Station.Change(ulong.MaxValue);
            if (Wall.Pending) shiftingWall.Value = Wall.Cancel();
            ResetWallCrossings();
        }

        private bool ResetTestWorld(PvpLobbyState? startingRoster = null, bool nextFloor = false)
        {
            if (!IsServer || transitionInProgress || Terminal == null || !Terminal.IsSpawned || Panel == null || !Panel.IsSpawned ||
                Exit == null || !Exit.HasValidLanding || !HasValidPuzzleBindings || !HasCapturePositions || !HasDefensePresentation || !HasWallPresentation ||
                Session == null || Session.Rooms == null || !Session.Rooms.HasValidVoiceBounds || !Session.Rooms.HasValidCommunication ||
                !Session.Rooms.TryGetContentIdentity(out var content)) return false;
            RoomResetPlan plan;
            if (nextFloor)
            {
                if (!startingRoster.HasValue || acceptedContent == null || !content.ResultTag.Equals(acceptedContent.ResultTag) ||
                    !Session.Rooms.TryGetCommunication(startingRoster.Value.Floor, out _) ||
                    !RoomResetPlan.TryCreateForNextFloor(Session, NetworkManager, startingRoster.Value, acceptedJourneyRoster, out plan)) return false;
            }
            else if (!RoomResetPlan.TryCreate(Session,NetworkManager,out plan,startingRoster)) return false;
            transitionInProgress = true;
            try
            {
                if(startingRoster.HasValue)acceptedContent=content;
                // Preserve the characterized order: move players before closing the exit/wall.
                plan.ApplyPlayers();
                Terminal.ResetOnServer(); Panel.ResetOnServer();
                defense.Value = Defense.Reset(); warning.Value = default;
                station.Value = Station.Change(ulong.MaxValue);
                shiftingWall.Value = Wall.Reset(); ResetWallCrossings();
                ResetSecurityAccess();
                escapeFinale.Value = Finale.Reset();
                if(startingRoster.HasValue)acceptedPuzzleId=Terminal.PuzzleId;
                return true;
            }
            finally { transitionInProgress = false; }
        }
    }
}
