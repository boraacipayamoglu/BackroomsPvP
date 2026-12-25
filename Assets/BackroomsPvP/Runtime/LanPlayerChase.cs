using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Chase speeds, the survivor sprint and the monster's stop after an injury (decision 097). The host decides all of
    // them; clients send only the axes and whether Shift is held.
    public sealed partial class LanPlayer
    {
        private double monsterStoppedUntil;
        private bool serverSprint, sprintingNow;
        private ChaseStamina stamina = new ChaseStamina { Seconds = 1, SinceSprint = 1 };
        private readonly NetworkVariable<float> staminaFraction = new NetworkVariable<float>(1,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> sprinting = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private ChaseLunge lunge;
        private Vector3 dashDirection;
        private bool dashAimed;
        private uint lungeStamp;
        private double nextLocalLunge;
        private const float LowStrike = 0.67f;           // over the monster's feet
        private readonly NetworkVariable<double> lungeReadyAt = new NetworkVariable<double>(0,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);

        // Owner and server, in server time. The monster's HUD counts down to it.
        public double LungeReadyAt => lungeReadyAt.Value;
        // How many growls this client's own player has heard from this monster.
        public int GrowlsHeard { get; private set; }
        internal LungePhase LungePhaseOnServer => lunge.Phase;
        // Server only. How far the latest dash moved the monster across the floor.
        internal float LastDashDistanceOnServer { get; private set; }
        // The lunge runs on physics steps, so the dash always takes the same number of steps.
        private static double FixedNow => Time.fixedTimeAsDouble;

        // Owner and server. 1 is a full bar.
        public float StaminaFraction => staminaFraction.Value;
        // Everyone. True while the host moves this survivor at sprint speed.
        public bool Sprinting => sprinting.Value;

        // Server only. True while the monster stands still after injuring a survivor, or because the stun gun holds it. The later end counts.
        public bool MonsterStopped => IsServer && (Time.realtimeSinceStartupAsDouble < monsterStoppedUntil || Stunned);

        internal void StopMonsterOnServer(double seconds)
        {
            if (!IsServer || !(seconds > 0)) return;
            // Stops do not add up: the one that ends later counts.
            monsterStoppedUntil = System.Math.Max(monsterStoppedUntil, Time.realtimeSinceStartupAsDouble + seconds);
        }

        private static ChaseTuning ChaseTuningOrNull()
        {
            var run = RoomTestRun.Active;
            return run != null && run.HasChaseSettings ? run.Chase.Tuning : null;
        }

        // A new round, a new floor or a despawn: no stop, no sprint and a full bar.
        private void ClearChaseOnServer()
        {
            monsterStoppedUntil = 0; serverSprint = sprintingNow = false;
            lunge = ChaseLunge.Fresh(); dashAimed = false;
            var tuning = ChaseTuningOrNull();
            stamina = tuning != null ? ChaseStamina.Full(tuning) : new ChaseStamina { Seconds = 1, SinceSprint = 1 };
            if (!IsServer || !IsSpawned) return;
            staminaFraction.Value = 1; sprinting.Value = false; lungeReadyAt.Value = stunnedUntil.Value = 0;
        }

        // Host: the energy drink fills the bar once, and nobody is exhausted after it (decision 099).
        private bool StaminaFullOnServer => ChaseTuningOrNull() is ChaseTuning tuning && stamina.Fraction(tuning) >= 1;
        private void RefillStaminaOnServer()
        {
            if (!(ChaseTuningOrNull() is ChaseTuning tuning)) return;
            stamina = ChaseStamina.Full(tuning); staminaFraction.Value = 1;
        }

        // Called every FixedUpdate. Stamina drains only while a free survivor moves forward with Shift held.
        private void StepStaminaOnServer(bool canMove)
        {
            var run = RoomTestRun.Active;
            var tuning = ChaseTuningOrNull();
            if (tuning == null || !run.PvpRunning) { sprintingNow = false; return; }
            bool survivor = run.AssignedRole(OwnerClientId) == VoiceRole.Survivor;
            // Nobody sprints with the hands at a gate or at a find, or crouched.
            bool wants = canMove && survivor && serverSprint && serverAxes.y > 0 && !HandsBusyOnServer && !Crouched;
            sprintingNow = stamina.Step(tuning, wants, Time.fixedDeltaTime);
            float fraction = stamina.Fraction(tuning);
            bool edge = (fraction <= 0 || fraction >= 1) && fraction != staminaFraction.Value;
            if (edge || Mathf.Abs(fraction - staminaFraction.Value) >= 0.01f) staminaFraction.Value = fraction;
            if (sprinting.Value != sprintingNow) sprinting.Value = sprintingNow;
        }

        // The chase numbers apply only in a running PvP round. Everywhere else, including the original arena,
        // the player keeps WalkSpeed in every direction.
        private float ServerMoveSpeed(Vector2 axes)
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpRunning || !run.HasChaseSettings) return WalkSpeed;
            if (MonsterStopped || lunge.Stopped(FixedNow)) return 0;
            bool monster = run.AssignedRole(OwnerClientId) == VoiceRole.Monster;
            float speed = Crouched ? BodyRules.CrouchedSpeed(axes.y, run.Chase.Tuning.BackwardFactor) : ChaseRules.MoveSpeed(run.Chase.Tuning, monster, axes.y, sprintingNow, run.Lobby.FastMonster);
            return WorkingAtGateOnServer ? Mathf.Min(speed, GateRules.LiftMoveSpeed) : WindsOwnArmOnServer ? Mathf.Min(speed, FindRules.BandageMoveSpeed) : speed;
        }

        // A 160 x 10 bar above the life status box, for a survivor who can move. Hidden for the monster and at the station.
        private void DrawStamina()
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpRunning || run.AssignedRole(OwnerClientId) != VoiceRole.Survivor) return;
            if (CctvAllowed || SpectatingAllowed || UsingCctvStation || !Life.IsFree) return;
            var frame = new Rect(10, Screen.height - 186, 160, 10);
            GUI.Box(frame, GUIContent.none);
            var fill = new Rect(frame.x + 1, frame.y + 1, (frame.width - 2) * Mathf.Clamp01(StaminaFraction), frame.height - 2);
            var previous = GUI.color;
            GUI.color = StaminaFraction < 0.34f ? new Color(0.9f, 0.35f, 0.2f) : new Color(0.85f, 0.85f, 0.8f);
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // Right mouse button, for the monster with the mouse captured. A short local delay stops repeated requests.
        private bool RequestLunge()
        {
            if (!IsOwner || !CanAttack || Stunned || gateHold.Value.Gate != 0 || Time.realtimeSinceStartupAsDouble < nextLocalLunge) return false;
            nextLocalLunge = Time.realtimeSinceStartupAsDouble + 0.25;
            LungeRpc(inputStamp, inputLifeEpoch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void LungeRpc(uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            var tuning = ChaseTuningOrNull();
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || !CanAttack || !AcceptPlayerInput(stamp, epoch) ||
                tuning == null || !GameplayAllowed || !Life.IsFree || MonsterStopped || HoldingGate >= 0 || !lunge.TryStart(tuning, FixedNow)) return;
            dashAimed = false; lungeStamp = stamp;
            lungeReadyAt.Value = NetworkManager.ServerTime.Time + tuning.LungeWarningSeconds + tuning.LungeDashSeconds + tuning.LungeCooldownSeconds;
            LungeWarningRpc(stamp);
        }

        // The growl, heard at the monster by every player within footstep range who is not eliminated.
        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void LungeWarningRpc(uint stamp)
        {
            var run = RoomTestRun.Active; var tuning = ChaseTuningOrNull();
            if (run == null || !run.PvpRunning || run.Stamp != stamp || tuning == null) return;
            var listener = NetworkManager.LocalClient?.PlayerObject != null ? NetworkManager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
            if (listener == null || listener.Life.Condition == SurvivorCondition.Eliminated || listener.RejoinedSpectator ||
                Vector3.Distance(listener.transform.position, transform.position) > tuning.FootstepRange) return;
            GrowlsHeard++;
            if (!ChaseSounds.Silent) AudioSource.PlayClipAtPoint(ChaseSounds.Growl, transform.position + Vector3.up * 1.2f, 0.9f);
        }

        // Called every FixedUpdate: moves the lunge through its phases. A dash that runs out is a miss.
        private void AdvanceLungeOnServer()
        {
            var tuning = ChaseTuningOrNull();
            if (tuning == null || !lunge.Busy) return;
            bool dashing = lunge.Dashing;
            lunge.Advance(tuning, FixedNow);
            if (dashing && !lunge.Dashing) PublishLungeReadyAt();
        }

        private void PublishLungeReadyAt() =>
            lungeReadyAt.Value = NetworkManager.ServerTime.Time + System.Math.Max(0, lunge.ReadyAt - FixedNow);

        // One physics step of the dash, in place of walking. The direction is the monster's look when the dash began.
        // Each step strikes along the dash. A survivor hit ends it; a protected survivor or a wall ends it as a miss.
        private bool DashOnServer()
        {
            var tuning = ChaseTuningOrNull(); var run = RoomTestRun.Active;
            if (tuning == null || !lunge.Dashing) return false;
            if (!dashAimed) { dashAimed = true; dashDirection = Quaternion.Euler(0, serverYaw, 0) * Vector3.forward; LastDashDistanceOnServer = 0; }
            float step = tuning.LungeDashSpeed * run.DefenseSpeed(this) * Time.fixedDeltaTime;
            Vector3 start = transform.position;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += -20f * Time.fixedDeltaTime;
            controller.Move(dashDirection * step + Vector3.up * (verticalVelocity * Time.fixedDeltaTime));
            Vector3 moved = transform.position - start; moved.y = 0;
            LastDashDistanceOnServer += moved.magnitude;
            var result = StrikeOnServer(PhysicalEye, dashDirection, false, out var target);
            // The level strike passes over a crouched survivor. A second one, as high as a crouched body's chest, finds only such a one.
            if (result == AttackTestResult.Miss) result = StrikeOnServer(transform.position + Vector3.up * LowStrike, dashDirection, false, out target, true);
            if (result == AttackTestResult.HitSeen || result == AttackTestResult.HitUnseen)
            {
                lunge.EndWithHit(tuning, FixedNow);
                nextServerAttack = Time.realtimeSinceStartupAsDouble + AttackCooldown;
                StopAfterSeenInjury(result, target);
            }
            else if (result == AttackTestResult.Protected || moved.magnitude < 0.25f * step) lunge.EndWithMiss(tuning, FixedNow);
            if (target != null)
            {
                AttackFeedbackRpc(result, target.OwnerClientId, false, lungeStamp);
                target.AttackFeedbackRpc(result, OwnerClientId, true, lungeStamp);
            }
            if (!lunge.Dashing) PublishLungeReadyAt();
            return true;
        }

        private string LungeHudText()
        {
            double left = lungeReadyAt.Value - NetworkManager.ServerTime.Time;
            return "RMB: lunge | " + (left > 0.05 ? left.ToString("0.0") + " s" : "ready");
        }

#if UNITY_EDITOR || DEBUG
        // Test driver: the real owner RPC with a chosen stamp. The server still checks role, stamp and timing.
        public bool SendTestLunge(uint stamp)
        {
            if (!Debug.isDebugBuild || !IsSpawned || !IsOwner) return false;
            LungeRpc(stamp, Life.Epoch); return true;
        }
        // Test driver: how full the host has this survivor's sprint bar.
        internal void SetTestStamina(float fraction)
        {
            if (!Debug.isDebugBuild || !IsServer || !(ChaseTuningOrNull() is ChaseTuning tuning)) return;
            stamina = ChaseStamina.Full(tuning); stamina.Seconds *= fraction; stamina.SinceSprint = 0; staminaFraction.Value = fraction;
        }
#endif
    }
}
