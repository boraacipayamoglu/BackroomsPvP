using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        [Header("Prototype attack")]
        [Min(0.1f)] public float AttackReach = 2f;
        [Min(0.1f)] public float AttackCooldown = 1f;
        [Range(1, 180)] public float SurvivorViewAngle = 100f;
        private double nextServerAttack, nextLocalAttack, attackFeedbackUntil;
        private ulong attackOther;
        private bool receivedAttack;
        public AttackTestResult LastAttackResult { get; private set; }
        public int AttackFeedbackCount { get; private set; }
        public bool CanAttack => IsSpawned && RoomTestRun.Active != null && RoomTestRun.Active.PvpRunning &&
            RoomTestRun.Active.AssignedRole(OwnerClientId) == VoiceRole.Monster;

        private void ClearAttackFeedback()
        {
            LastAttackResult = AttackTestResult.None; AttackFeedbackCount = 0;
            attackFeedbackUntil = nextLocalAttack = 0; attackOther = ulong.MaxValue; receivedAttack = false;
        }

        private bool RequestAttack(float yaw, float pitch)
        {
            if (!IsOwner || !CanAttack || !AttackGeometry.ValidAim(yaw, pitch) ||
                Time.realtimeSinceStartupAsDouble < nextLocalAttack) return false;
            nextLocalAttack = Time.realtimeSinceStartupAsDouble + Mathf.Max(0.1f, AttackCooldown);
            AttackRpc(yaw, pitch, inputStamp, inputLifeEpoch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void AttackRpc(float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || !CanAttack || !AcceptPlayerInput(stamp, epoch) ||
                !AttackGeometry.ValidAim(yaw, pitch) || !AttackGeometry.Finite(AttackReach) || AttackReach <= 0 ||
                !AttackGeometry.Finite(AttackCooldown) || AttackCooldown < 0.1f ||
                !AttackGeometry.Finite(SurvivorViewAngle) || SurvivorViewAngle <= 0 || SurvivorViewAngle > 180) return;
            double now = Time.realtimeSinceStartupAsDouble;
            // A stopped monster cannot swing, and neither can one in the middle of a lunge (decision 097).
            if (now < nextServerAttack || MonsterStopped || lunge.Busy) return;
            nextServerAttack = now + AttackCooldown; // A missed swing also consumes the cooldown.
            Vector3 eye = transform.TransformPoint(cameraOffset);
            Vector3 aim = Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward;
            var result = StrikeOnServer(eye, aim, true, out var target);
            StopAfterSeenInjury(result, target);
            AttackFeedbackRpc(result, target != null ? target.OwnerClientId : ulong.MaxValue, false, stamp);
            if (target != null) target.AttackFeedbackRpc(result, OwnerClientId, true, stamp);
        }

        // One strike from the eye along aim, within AttackReach. Shared by the attack and each step of a lunge's dash;
        // the lunge cannot break the defense fuse.
        private AttackTestResult StrikeOnServer(Vector3 eye, Vector3 aim, bool allowFuse, out LanPlayer target)
        {
            var result = AttackTestResult.Miss;
            target = null;
            if (Physics.Raycast(eye, aim, out var hit, AttackReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var fuse = hit.collider.GetComponent<DefenseTarget>();
                if (allowFuse && fuse != null && fuse.Kind == DefenseTargetKind.Fuse && fuse.Run == RoomTestRun.Active &&
                    AttackGeometry.InReach(fuse.transform.position - eye, AttackReach) && fuse.Run.BreakDefenseOnServer())
                    result = AttackTestResult.FuseDisabled;
                var candidate = hit.collider.GetComponentInParent<LanPlayer>();
                if (candidate != null && candidate != this && candidate.IsSpawned && candidate.Life.IsFree &&
                    RoomTestRun.Active.AssignedRole(candidate.OwnerClientId) == VoiceRole.Survivor)
                {
                    Vector3 targetEye = candidate.transform.TransformPoint(candidate.cameraOffset);
                    if (AttackGeometry.InReach(targetEye - eye, AttackReach))
                    {
                        // Use the latest accepted survivor look, including pitch, not cosmetic camera FOV.
                        Vector3 view = Quaternion.Euler(candidate.flashlightPitch.Value, candidate.serverYaw, 0) * Vector3.forward;
                        bool seen = AttackGeometry.InsideView(eye - targetEye, view, SurvivorViewAngle) &&
                            Physics.Raycast(targetEye, (eye - targetEye).normalized, out var sight, AttackReach,
                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                            sight.collider.GetComponentInParent<LanPlayer>() == this;
                        if(candidate.IsProtected){target=candidate;result=AttackTestResult.Protected;}
                        else if(candidate.ReceiveHitOnServer(seen))
                        { target=candidate;result=seen?AttackTestResult.HitSeen:AttackTestResult.HitUnseen; }
                    }
                }
            }
            return result;
        }

        // A seen hit that injures stops the monster (decision 097).
        private void StopAfterSeenInjury(AttackTestResult result, LanPlayer target)
        {
            if (result == AttackTestResult.HitSeen && target != null && target.Life.Condition == SurvivorCondition.Injured &&
                RoomTestRun.Active.HasChaseSettings)
                StopMonsterOnServer(RoomTestRun.Active.Chase.Tuning.InjuryStopSeconds);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void AttackFeedbackRpc(AttackTestResult result, ulong other, bool received, uint stamp)
        {
            if (!IsOwner || RoomTestRun.Active == null || !RoomTestRun.Active.PvpRunning || !AcceptRunInput(stamp)) return;
            LastAttackResult = result; attackOther = other; receivedAttack = received;
            AttackFeedbackCount++; attackFeedbackUntil = Time.realtimeSinceStartupAsDouble + 3;
        }

        private void DrawAttackFeedback()
        {
            if (RoomTestRun.Active == null || !RoomTestRun.Active.PvpRunning) return;
            string text = CanAttack ? "LMB: attack | " + AttackReach.ToString("0.#") + " m | cooldown " +
                AttackCooldown.ToString("0.#") + " s\n" + LungeHudText() : "Seen hit: injury. Unseen hit: capture.";
            if (Time.realtimeSinceStartupAsDouble < attackFeedbackUntil)
            {
                string detail = LastAttackResult == AttackTestResult.Miss ? "Miss" : LastAttackResult == AttackTestResult.FuseDisabled ? "Defense fuse disabled" : LastAttackResult == AttackTestResult.Protected ? "Rescue protection blocked the hit" :
                    (receivedAttack ? "Player " + attackOther + " hit you" : "Hit Player " + attackOther) +
                    (LastAttackResult == AttackTestResult.HitSeen ? " | SEEN" : " | UNSEEN");
                text += "\n" + detail;
            }
            GUI.Box(new Rect(10, Screen.height - 85, 340, 72), text);
        }

#if UNITY_EDITOR || DEBUG
        public bool SendTestAttack(float yaw, float pitch = 0) => Debug.isDebugBuild && RequestAttack(yaw, pitch);
        public void SendTestRawAttack(float yaw, float pitch, uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) AttackRpc(yaw, pitch, stamp, Life.Epoch); }
        public void SendTestAttackFeedback(uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsServer) AttackFeedbackRpc(AttackTestResult.HitSeen, 12345, true, stamp); }
#endif
    }
}
