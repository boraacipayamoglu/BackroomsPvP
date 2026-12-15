using UnityEngine;

namespace BackroomsPvP
{
    // The saved chase numbers (decision 097). Room Greybox's RoomTestRun references one; the host's copy counts.
    public sealed class ChaseSettings : ScriptableObject
    {
        public ChaseTuning Tuning = ChaseTuning.Default();
        public bool IsValid => Tuning != null && Tuning.IsValid(out _);
    }
}
