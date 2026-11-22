using Unity.Netcode;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private readonly NetworkVariable<uint> elevatorReadyStamp = new();
        internal bool ElevatorReadyFor(uint stamp) => stamp != 0 && elevatorReadyStamp.Value == stamp;

        public void ConfirmElevatorReady()
        {
            var run = RoomTestRun.Active;
            if (IsSpawned && IsOwner && run != null && run.BetweenFloors && !ElevatorReadyFor(run.Stamp))
                ConfirmElevatorReadyRpc(run.Stamp);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ConfirmElevatorReadyRpc(uint stamp, RpcParams rpc = default)
        {
            var run = RoomTestRun.Active;
            if (rpc.Receive.SenderClientId == OwnerClientId && run != null &&
                stamp == run.Stamp && run.CanConfirmElevator(OwnerClientId))
                elevatorReadyStamp.Value = stamp;
        }
    }
}
