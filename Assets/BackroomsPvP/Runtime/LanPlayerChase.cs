using UnityEngine;

namespace BackroomsPvP
{
    // Chase speeds and the monster's stop after an injury (decision 097). The host decides both; clients send only axes.
    public sealed partial class LanPlayer
    {
        private double monsterStoppedUntil;

        // Server only. True while the monster stands still after injuring a survivor.
        public bool MonsterStopped => IsServer && Time.realtimeSinceStartupAsDouble < monsterStoppedUntil;

        internal void StopMonsterOnServer(double seconds)
        {
            if (!IsServer || !(seconds > 0)) return;
            monsterStoppedUntil = Time.realtimeSinceStartupAsDouble + seconds;
        }

        private void ClearChaseOnServer() => monsterStoppedUntil = 0;

        // The chase numbers apply only in a running PvP round. Everywhere else, including the original arena,
        // the player keeps WalkSpeed in every direction.
        private float ServerMoveSpeed(Vector2 axes)
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.PvpRunning || !run.HasChaseSettings) return WalkSpeed;
            if (MonsterStopped) return 0;
            bool monster = run.AssignedRole(OwnerClientId) == VoiceRole.Monster;
            return ChaseRules.MoveSpeed(run.Chase.Tuning, monster, axes.y, false);
        }
    }
}
