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
            // A monster with a gate in the hand lets go first (decision 131).
            // One that the stun gun holds does not strike either, and its click costs no wait after that.
            if (!IsOwner || !CanAttack || Stunned || gateHold.Value.Gate != 0 || !AttackGeometry.ValidAim(yaw, pitch) ||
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
            // Nor one with a gate in the hand (decision 131).
            if (now < nextServerAttack || MonsterStopped || lunge.Busy || HoldingGate >= 0) return;
            nextServerAttack = now + AttackCooldown; // A missed swing also consumes the cooldown.
            Vector3 eye = PhysicalEye;
            Vector3 aim = Quaternion.Euler(pitch, yaw % 360, 0) * Vector3.forward;
            var result = StrikeOnServer(eye, aim, true, out var target);
            StopAfterSeenInjury(result, target);
            AttackFeedbackRpc(result, target != null ? target.OwnerClientId : ulong.MaxValue, false, stamp);
            if (target != null) target.AttackFeedbackRpc(result, OwnerClientId, true, stamp);
        }

        // One strike from this point along aim. Shared by the attack and each step of a lunge's dash; the lunge cannot break
        // the defense fuse. crouchedOnly: it finds only a crouched survivor.
        private AttackTestResult StrikeOnServer(Vector3 from, Vector3 aim, bool allowFuse, out LanPlayer target, bool crouchedOnly = false)
        {
            var result = AttackTestResult.Miss;
            target = null;
            if (!Physics.Raycast(from, aim, out var hit, AttackReach * LongStrike, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return result;
            var fuse = hit.distance <= AttackReach ? hit.collider.GetComponent<DefenseTarget>() : null;
            if (allowFuse && fuse != null && fuse.Kind == DefenseTargetKind.Fuse && fuse.Run == RoomTestRun.Active &&
                AttackGeometry.InReach(fuse.transform.position - from, AttackReach) && fuse.Run.BreakDefenseOnServer())
                result = AttackTestResult.FuseDisabled;
            var candidate = StruckOnServer(hit, from, crouchedOnly);
            if (candidate == null) return result;
            bool seen = SeenOnServer(candidate, from);
            if(candidate.IsProtected){target=candidate;result=AttackTestResult.Protected;}
            else if(candidate.ReceiveHitOnServer(seen))
            { target=candidate;result=seen?AttackTestResult.HitSeen:AttackTestResult.HitUnseen; }
            return result;
        }

        // The survivor that the strike line meets first, when this player reaches them, or null. On the monster's own level its
        // eye must come within reach of theirs. A crouched survivor's eye is lower, and one on a desk or in a jump has it higher, so
        // there the distance across the floor counts: a place that is in reach of a standing body is in reach of theirs too (decision
        // 136).
        private LanPlayer StruckOnServer(RaycastHit hit, Vector3 from, bool crouchedOnly)
        {
            var candidate = hit.collider.GetComponentInParent<LanPlayer>();
            if (candidate == null || candidate == this || !candidate.IsSpawned || !candidate.Life.IsFree || crouchedOnly && !candidate.Crouched ||
                RoomTestRun.Active.AssignedRole(candidate.OwnerClientId) != VoiceRole.Survivor) return null;
            return (OffLevel(candidate) ? AttackGeometry.InReachFlat(candidate.transform.position - transform.position, AttackReach) :
                hit.distance <= AttackReach && AttackGeometry.InReach(candidate.PhysicalEye - from, AttackReach)) ? candidate : null;
        }

        // Whether the survivor sees this player, who strikes from this point. Use the latest accepted survivor look, including pitch, not
        // cosmetic camera FOV. One on the monster's level sees it when its eye is in view. Somebody who is lower or higher looks past a
        // monster's eye at arm's length, so for them any part of its body counts.
        private bool SeenOnServer(LanPlayer survivor, Vector3 from)
        {
            Vector3 eye = survivor.PhysicalEye, view = Quaternion.Euler(survivor.flashlightPitch.Value, survivor.serverYaw, 0) * Vector3.forward;
            if (!OffLevel(survivor)) return AttackGeometry.InsideView(from - eye, view, SurvivorViewAngle) && SeenFromOnServer(eye, from, AttackReach);
            for (int part = 0; part <= BodyParts; part++)
            {
                Vector3 at = transform.position + Vector3.up * Mathf.Lerp(RayEnd, BodyRules.StandHeight - RayEnd, part / (float)BodyParts);
                if (AttackGeometry.InsideView(at - eye, view, SurvivorViewAngle) && SeenFromOnServer(eye, at, AttackReach * LongStrike)) return true;
            }
            return false;
        }
        private const float LongStrike = 1.5f;           // of AttackReach: as far as a strike line to somebody lower or higher can be
        private const int BodyParts = 4;
        private const float RayEnd = 0.2f;               // a ray meets the host's bodies only from here to as far under the top of the head: Unity makes them smaller for rays
        private const float Raised = 0.3f;
        // Host: this survivor's eye is not on this player's level: crouched, on top of something or in a jump.
        private bool OffLevel(LanPlayer survivor) => survivor.Crouched || survivor.transform.position.y - transform.position.y > Raised;

        // Whether a survivor's eye has this point of this player's body in sight. Players see through the bars of a gate (decision
        // 131): the box that stops a hit between the bars does not stop sight, so a hit under a half-lifted gate is a seen one.
        private bool SeenFromOnServer(Vector3 from, Vector3 at, float left)
        {
            var set = RoomTestRun.Active != null ? RoomTestRun.Active.GateSet : null;
            Vector3 direction = (at - from).normalized;
            for (int i = 0; i < 4 && left > 0; i++)
            {
                if (!Physics.Raycast(from, direction, out var sight, left, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
                if (set == null || !set.Holds(sight.collider))
                    return sight.collider.GetComponentInParent<LanPlayer>() == this;
                // On from just inside the bars' box: a ray does not meet the box it starts in.
                float step = sight.distance + 0.01f;
                from += direction * step; left -= step;
            }
            return false;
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

        // The box with the keys at the bottom left, between the life box and the frame rate (LanSession.TimingBox).
        public static Rect KeyRow(int height) => new Rect(10, height - 89, 340, 57);
        public static string SurvivorKeys(bool body, bool bar) => "Seen hit: injury. Unseen hit: capture." +
            (body ? "\nShift: sprint | Ctrl or C: crouch | Space: jump" : "") + (bar ? "\nWheel or Q: next thing | LMB: use it | G: lay down" : "");

        private void DrawAttackFeedback()
        {
            if (RoomTestRun.Active == null || !RoomTestRun.Active.PvpRunning) return;
            bool news = Time.realtimeSinceStartupAsDouble < attackFeedbackUntil;
            string text = CanAttack ? "LMB: attack | " + AttackReach.ToString("0.#") + " m | cooldown " +
                AttackCooldown.ToString("0.#") + " s\n" + LungeHudText() : SurvivorKeys(BodyAllowed, !news && StoneAllowed && HasBar);
            if (news)
            {
                string detail = LastAttackResult == AttackTestResult.Miss ? "Miss" : LastAttackResult == AttackTestResult.FuseDisabled ? "Defense fuse disabled" : LastAttackResult == AttackTestResult.Protected ? "Rescue protection blocked the hit" :
                    (receivedAttack ? "Player " + attackOther + " hit you" : "Hit Player " + attackOther) +
                    (LastAttackResult == AttackTestResult.HitSeen ? " | SEEN" : " | UNSEEN");
                text += "\n" + detail;
            }
            GUI.Box(KeyRow(Screen.height), text);
        }

#if UNITY_EDITOR || DEBUG
        public bool SendTestAttack(float yaw, float pitch = 0) => Debug.isDebugBuild && RequestAttack(yaw, pitch);
        public void SendTestRawAttack(float yaw, float pitch, uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsOwner) AttackRpc(yaw, pitch, stamp, Life.Epoch); }
        public void SendTestAttackFeedback(uint stamp)
        { if (Debug.isDebugBuild && IsSpawned && IsServer) AttackFeedbackRpc(AttackTestResult.HitSeen, 12345, true, stamp); }
        // Host: whom this player would strike with this aim, and whether they would see it. Nobody is hurt. low: the lunge's second line.
        internal LanPlayer TestStruck(float yaw, float pitch, out bool seen, bool low = false)
        {
            seen = false;
            Vector3 from = low ? transform.position + Vector3.up * LowStrike : PhysicalEye, aim = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            if (!Debug.isDebugBuild || !IsServer || !Physics.Raycast(from, aim, out var hit, AttackReach * LongStrike, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            var struck = StruckOnServer(hit, from, low);
            seen = struck != null && SeenOnServer(struck, from);
            return struck;
        }
#endif
    }
}
