using UnityEngine;

namespace BackroomsPvP
{
    public static class EscapeRules
    {
        // Geometry is authored by the scene. These coordinates are already in the volume's local space.
        public static bool ValidLandingBounds(Vector3 min, Vector3 max) => Finite(min) && Finite(max) &&
            min.x < max.x && min.y < max.y && min.z < max.z;
        public static bool OnLanding(Vector3 feet, Vector3 min, Vector3 max) => Finite(feet) &&
            ValidLandingBounds(min, max) && feet.x >= min.x && feet.x <= max.x &&
            feet.z >= min.z && feet.z <= max.z && feet.y >= min.y && feet.y <= max.y;
        private static bool Finite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        public static bool ValidCounts(int survivors, int free, int arrived) => survivors == 3 && free >= 0 && free <= survivors && arrived >= 0 && arrived <= free;
        public static PvpStopReason Outcome(bool exitOpen, int survivors, int free, int arrived)
        {
            if (!ValidCounts(survivors, free, arrived)) return PvpStopReason.None;
            if (free == 0) return PvpStopReason.MonsterWon; // Never award an empty survivor team an escape win.
            return exitOpen && arrived == free ? PvpStopReason.SurvivorsWon : PvpStopReason.None;
        }
    }
}
