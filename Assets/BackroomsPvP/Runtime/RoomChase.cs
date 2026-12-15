using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // The chase numbers (decision 097). ChaseAssets saves and checks this reference. A round does not start without it.
        public ChaseSettings Chase;
        public bool HasChaseSettings => Chase != null && Chase.IsValid;
        private bool chaseProblemLogged;

        private bool ChaseReady()
        {
            if (HasChaseSettings) return true;
            if (!chaseProblemLogged) Debug.LogError("[BPVP-CHASE] Missing or invalid chase settings; round start is blocked.");
            chaseProblemLogged = true;
            return false;
        }
    }
}
