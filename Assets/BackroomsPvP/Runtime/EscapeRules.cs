using UnityEngine;

namespace BackroomsPvP
{
    public static class EscapeRules
    {
        // Feet must be beyond the gate, on the existing bounded landing. Room 3 itself is not the exit.
        public static bool OnLanding(Vector3 feet) => feet.x >= 16.5f && feet.x <= 19.3f &&
            Mathf.Abs(feet.z) <= 1.5f && feet.y >= -0.15f && feet.y <= 0.5f;

        public static bool ValidCounts(int survivors, int free, int arrived) => survivors == 3 && free >= 0 && free <= survivors && arrived >= 0 && arrived <= free;
        public static PvpStopReason Outcome(bool exitOpen, int survivors, int free, int arrived)
        {
            if (!ValidCounts(survivors, free, arrived)) return PvpStopReason.None;
            if (free == 0) return PvpStopReason.MonsterWon; // Never award an empty survivor team an escape win.
            return exitOpen && arrived == free ? PvpStopReason.SurvivorsWon : PvpStopReason.None;
        }
    }
}
