using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // The chase numbers (decision 097). ChaseAssets saves and checks this reference. A round does not start without it.
        public ChaseSettings Chase;
        public bool HasChaseSettings => Chase != null && Chase.IsValid;
        private bool chaseProblemLogged;

        // How fast the monster walks in this round, on every computer.
        internal float MonsterWalk => Chase.Tuning.MonsterSpeed(Lobby.FastMonster);

        // Host, in the lobby, before a round (decision 137).
        public bool TryChooseFastMonster(bool fast)
        {
            if (!IsHost || !PvpEnabled || JourneyInProgress || transitionInProgress || NetworkManager.ShutdownInProgress || !HasChaseSettings) return false;
            var next = Lobby; next.FastMonster = fast;
            if (!next.Equals(Lobby)) lobby.Value = next;
            return true;
        }

        private string MonsterSpeedLine => !HasChaseSettings ? "Monster speed: no settings" : "Monster speed: " + Metres(MonsterWalk) + " m/s";
#if UNITY_EDITOR || DEBUG
        internal string TestMonsterSpeedLine => MonsterSpeedLine;
#endif
        private static string Metres(float speed) => speed.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
        // The host changes it with a click; the others read it.
        private void DrawMonsterSpeed()
        {
            if (!IsHost || !HasChaseSettings) { GUILayout.Label(MonsterSpeedLine); return; }
            if (GUILayout.Button(MonsterSpeedLine + "  (click: " + Metres(Chase.Tuning.MonsterSpeed(!Lobby.FastMonster)) + ")")) TryChooseFastMonster(!Lobby.FastMonster);
        }

        private bool ChaseReady()
        {
            if (HasChaseSettings) return true;
            if (!chaseProblemLogged) Debug.LogError("[BPVP-CHASE] Missing or invalid chase settings; round start is blocked.");
            chaseProblemLogged = true;
            return false;
        }
    }
}
