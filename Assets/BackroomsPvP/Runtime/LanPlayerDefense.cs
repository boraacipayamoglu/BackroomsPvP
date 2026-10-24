using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private DefenseTarget lookedAtDefense;
        private bool CanReachDefense(DefenseTargetKind kind, float yaw, float pitch)
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpRunning || !AttackGeometry.ValidAim(yaw, pitch)) return false;
            Vector3 origin = transform.TransformPoint(cameraOffset);
            if (!Physics.Raycast(origin, Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward, out var hit,
                InteractionReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            var target = hit.collider.GetComponent<DefenseTarget>();
            return target != null && target.Run == run && target.Kind == kind;
        }
        private bool CanRepairDefense(RoomTestRun run) => run == RoomTestRun.Active && run.PvpRunning &&
            PuzzleInteractionAllowed && run.Defense.Broken && run.Defense.Epoch == rescueTargetEpoch &&
            CanReachDefense(DefenseTargetKind.Fuse, serverYaw, flashlightPitch.Value);
        private void DrawDefensePrompt()
        {
            if (lookedAtDefense == null || lookedAtDefense.Run != RoomTestRun.Active || !RoomTestRun.Active.PvpRunning) return;
            var run = lookedAtDefense.Run;
            string text;
            if (CanAttack) text = lookedAtDefense.Kind == DefenseTargetKind.Fuse ? "LMB: disable defense fuse (2 m reach)" : "Survivor switch";
            else if (!PuzzleInteractionAllowed) return;
            else if (lookedAtDefense.Kind == DefenseTargetKind.Fuse)
                text = run.Defense.Broken ? "Hold E: repair fuse (2 s)\n" + Mathf.RoundToInt(RescueProgress * 100) + "% | Keep aiming" : "Defense fuse is online";
            else text = run.Defense.Broken ? "Repair the Room 2 fuse first" : run.Defense.Ready(NetworkManager.ServerTime.Time) ?
                "E: slow monster in marked Room 3 zone (8 s)" : "Defense cooling down";
            GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 28, 380, 50), text);
        }
#if UNITY_EDITOR || DEBUG
        private double testRepairExpires;
        public void HoldTestDefenseRepair()
        { if (Debug.isDebugBuild && IsOwner && IsSpawned) testRepairExpires = Time.realtimeSinceStartupAsDouble + 0.15; }
        public void SendTestDefenseHold(uint stamp, uint defenseEpoch)
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned && RoomTestRun.Active != null)
                SubmitInputRpc(Vector2.zero, 180, 0, stamp, Life.Epoch, RoomTestRun.Active.NetworkObjectId, defenseEpoch);
        }
#endif
    }
}
