using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private CctvStationTarget lookedAtStation;
        internal Vector3 PhysicalEye => transform.TransformPoint(cameraOffset);
        public bool UsingCctvStation
        {
            get
            {
                var run = RoomTestRun.Active;
                return run != null && CctvRules.Allowed(IsSpawned, true, run.PvpRunning,
                    run.AssignedRole(OwnerClientId), Life.Condition, run.Station.Occupied && run.Station.Operator == OwnerClientId);
            }
        }
        private bool CanReachCctvStation(float yaw, float pitch)
        {
            var run = RoomTestRun.Active;
            return run != null && AttackGeometry.ValidAim(yaw, pitch) &&
                Physics.Raycast(transform.TransformPoint(cameraOffset), Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward,
                    out var hit, InteractionReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.TryGetComponent<CctvStationTarget>(out var target) && target.Run == run;
        }
        public bool TryLeaveCctvStation()
        {
            var run = RoomTestRun.Active;
            if (!CctvAllowed || run == null) return false;
            LeaveCctvStationRpc(run.Stamp, Life.Epoch, run.Station.Epoch); return true;
        }
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void LeaveCctvStationRpc(uint stamp, uint epoch, uint stationEpoch, RpcParams rpcParams = default)
        {
            var run = RoomTestRun.Active;
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || run == null || stamp != run.Stamp ||
                epoch != Life.Epoch || !run.Station.Matches(OwnerClientId, stationEpoch)) return;
            run.ReleaseCctvStationOnServer(OwnerClientId);
        }
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SelectCctvCameraRpc(int camera, uint stamp, uint epoch, uint stationEpoch, RpcParams rpcParams = default)
        {
            var run = RoomTestRun.Active;
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || run == null || stamp != run.Stamp ||
                epoch != Life.Epoch || !UsingCctvStation || !run.Station.Matches(OwnerClientId, stationEpoch)) return;
            run.SelectCctvCameraOnServer(camera);
        }
        private void DrawCctvStationPrompt()
        {
            if (lookedAtStation == null || !PuzzleInteractionAllowed) return;
            GUI.Box(new Rect(Screen.width * 0.5f - 170, Screen.height * 0.5f + 28, 340, 40),
                lookedAtStation.Run.Station.Occupied ? "CCTV station is in use" : "E: use CCTV station");
        }
#if UNITY_EDITOR || DEBUG
        public void SendTestStationLeave(uint stamp, uint epoch, uint stationEpoch)
        { if (Debug.isDebugBuild && IsOwner && IsSpawned) LeaveCctvStationRpc(stamp, epoch, stationEpoch); }
        public void SendTestCameraSelection(int camera, uint stamp, uint epoch, uint stationEpoch)
        { if (Debug.isDebugBuild && IsOwner && IsSpawned) SelectCctvCameraRpc(camera, stamp, epoch, stationEpoch); }
#endif
    }
}
