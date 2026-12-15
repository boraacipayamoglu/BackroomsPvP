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

        // Owner and server. 1 is a full bar.
        public float StaminaFraction => staminaFraction.Value;
        // Everyone. True while the host moves this survivor at sprint speed.
        public bool Sprinting => sprinting.Value;

        // Server only. True while the monster stands still after injuring a survivor.
        public bool MonsterStopped => IsServer && Time.realtimeSinceStartupAsDouble < monsterStoppedUntil;

        internal void StopMonsterOnServer(double seconds)
        {
            if (!IsServer || !(seconds > 0)) return;
            monsterStoppedUntil = Time.realtimeSinceStartupAsDouble + seconds;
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
            var tuning = ChaseTuningOrNull();
            stamina = tuning != null ? ChaseStamina.Full(tuning) : new ChaseStamina { Seconds = 1, SinceSprint = 1 };
            if (!IsServer || !IsSpawned) return;
            staminaFraction.Value = 1; sprinting.Value = false;
        }

        // Called every FixedUpdate. Stamina drains only while a free survivor moves forward with Shift held.
        private void StepStaminaOnServer(bool canMove)
        {
            var run = RoomTestRun.Active;
            var tuning = ChaseTuningOrNull();
            if (tuning == null || !run.PvpRunning) { sprintingNow = false; return; }
            bool survivor = run.AssignedRole(OwnerClientId) == VoiceRole.Survivor;
            bool wants = canMove && survivor && serverSprint && serverAxes.y > 0;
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
            if (MonsterStopped) return 0;
            bool monster = run.AssignedRole(OwnerClientId) == VoiceRole.Monster;
            return ChaseRules.MoveSpeed(run.Chase.Tuning, monster, axes.y, sprintingNow);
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
    }
}
