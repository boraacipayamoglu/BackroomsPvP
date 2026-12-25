using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        public const double RescueHoldSeconds = 2;
        private LanPlayer lookedAtPrisoner;
        private ulong rescueTarget = ulong.MaxValue;
        private uint rescueTargetEpoch;
        private readonly NetworkVariable<double> rescueBegan = new NetworkVariable<double>(-1,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        public float RescueProgress => rescueBegan.Value < 0 ? 0 :
            Mathf.Clamp01((float)((NetworkManager.ServerTime.Time - rescueBegan.Value) / RescueHoldSeconds));

        private void ReadRescueInput(out ulong target, out uint epoch)
        {
            target = ulong.MaxValue; epoch = 0;
            if (GateAtHand >= 0) return;      // hands at a gate stay there
            LanPlayer prisoner = null;
            bool held = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.eKey.isPressed;
            if (held) prisoner = lookedAtPrisoner;
#if UNITY_EDITOR || DEBUG
            if (Time.realtimeSinceStartupAsDouble < testRescueExpires) prisoner = testRescueTarget;
#endif
            bool repair = held && lookedAtDefense != null && lookedAtDefense.Kind == DefenseTargetKind.Fuse;
#if UNITY_EDITOR || DEBUG
            repair |= Time.realtimeSinceStartupAsDouble < testRepairExpires;
#endif
            var run = RoomTestRun.Active;
            if (PuzzleInteractionAllowed && repair && run != null && run.PvpRunning && run.Defense.Broken)
            { target = run.NetworkObjectId; epoch = run.Defense.Epoch; return; }
            if (!PuzzleInteractionAllowed || prisoner == null || !prisoner.IsSpawned ||
                prisoner.Life.Condition != SurvivorCondition.Imprisoned) return;
            target = prisoner.NetworkObjectId; epoch = prisoner.Life.Epoch;
        }

        private void SetRescueInput(ulong target, uint epoch)
        {
            if (target == rescueTarget && epoch == rescueTargetEpoch) return;
            CancelRescueOnServer(); rescueTarget = target; rescueTargetEpoch = epoch;
        }

        private void CancelRescueOnServer()
        {
            rescueTarget = ulong.MaxValue; rescueTargetEpoch = 0;
            if (IsServer) rescueBegan.Value = -1;
        }

        private bool CanRescue(LanPlayer target)
        {
            var run = RoomTestRun.Active;
            if (!PuzzleInteractionAllowed || CursedOnServer || run == null || !run.PvpRunning || target == null || target == this ||
                !target.IsSpawned || target.Life.Condition != SurvivorCondition.Imprisoned ||
                target.Life.Epoch != rescueTargetEpoch || run.AssignedRole(target.OwnerClientId) != VoiceRole.Survivor) return false;
            Vector3 eye = transform.TransformPoint(cameraOffset), other = target.transform.TransformPoint(target.cameraOffset);
            return AttackGeometry.InReach(other - eye, InteractionReach) &&
                CanReachInteraction(new NetworkObjectReference(target.NetworkObject), serverYaw, flashlightPitch.Value, out _, out _);
        }

        private void UpdateRescueOnServer()
        {
            if (!IsServer || !IsSpawned) return;
            if (Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout ||
                !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(rescueTarget, out var obj))
            { CancelRescueOnServer(); return; }
            bool repair = obj.TryGetComponent<RoomTestRun>(out var defenseRun);
            if (repair ? !CanRepairDefense(defenseRun) : !CanRescue(obj.GetComponent<LanPlayer>()))
            { CancelRescueOnServer(); return; }
            double now = NetworkManager.ServerTime.Time;
            if (rescueBegan.Value < 0) rescueBegan.Value = now;
            if (now - rescueBegan.Value < RescueHoldSeconds) return;
            if (repair) defenseRun.RepairDefenseOnServer(rescueTargetEpoch);
            else obj.GetComponent<LanPlayer>().RescueOnServer();
            CancelRescueOnServer();
        }

        private void DrawRescuePrompt()
        {
            if (lookedAtPrisoner == null || !lookedAtPrisoner.IsSpawned ||
                lookedAtPrisoner.Life.Condition != SurvivorCondition.Imprisoned || !PuzzleInteractionAllowed) return;
            GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 28, 380, 50),
                "Hold E: rescue Player " + lookedAtPrisoner.OwnerClientId + " (2 s)\n" +
                Mathf.RoundToInt(RescueProgress * 100) + "% | Stay close and keep aiming");
        }

#if UNITY_EDITOR || DEBUG
        private LanPlayer testRescueTarget;
        private double testRescueExpires;
        public void HoldTestRescue(LanPlayer target)
        {
            if (!Debug.isDebugBuild || !IsOwner || !IsSpawned) return;
            testRescueTarget = target; testRescueExpires = Time.realtimeSinceStartupAsDouble + 0.15;
        }
        public void SendTestLifeInput(uint stamp, uint epoch, Vector2 axes, float yaw, LanPlayer target, uint targetEpoch)
        {
            if (Debug.isDebugBuild && IsSpawned && IsOwner)
                SubmitInput(axes, yaw, 0, stamp, epoch, target != null ? target.NetworkObjectId : ulong.MaxValue, targetEpoch);
        }
#endif
    }
}
