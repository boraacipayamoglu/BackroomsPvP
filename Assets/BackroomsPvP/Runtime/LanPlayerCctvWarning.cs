using Unity.Netcode;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        public bool TryTriggerCctvWarning()
        {
            var run = RoomTestRun.Active;
            if (!CctvAllowed || run == null || !run.WarningReady) return false;
            CctvWarningRpc(cctvCamera, run.Stamp, Life.Epoch, run.Station.Epoch); return true;
        }
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void CctvWarningRpc(int camera, uint stamp, uint epoch, uint stationEpoch, RpcParams rpcParams = default)
        {
            var run = RoomTestRun.Active;
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || run == null || stamp != run.Stamp ||
                epoch != Life.Epoch || !UsingCctvStation || !run.Station.Matches(OwnerClientId, stationEpoch) || camera != run.Station.Camera) return;
            run.TriggerCctvWarningOnServer(camera);
        }
#if UNITY_EDITOR || DEBUG
        public void SendTestCctvWarning(int camera, uint stamp, uint epoch, uint? stationEpoch = null)
        { if (UnityEngine.Debug.isDebugBuild && IsSpawned && IsOwner) CctvWarningRpc(camera, stamp, epoch, stationEpoch ?? RoomTestRun.Active.Station.Epoch); }
#endif
    }
}
