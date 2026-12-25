using UnityEngine;

namespace BackroomsPvP
{
    public enum AttackTestResult : byte { None, Miss, HitSeen, HitUnseen, Protected, FuseDisabled }

    public static class AttackGeometry
    {
        public static bool ValidAim(float yaw, float pitch) => Finite(yaw) && Finite(pitch) && pitch >= -85 && pitch <= 85;
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);

        // Eye-to-eye distance keeps reach independent of the test capsule's radius.
        public static bool InReach(Vector3 delta, float reach) => Finite(delta) && Finite(reach) && reach > 0 &&
            delta.sqrMagnitude > 0.000001f && delta.sqrMagnitude <= reach * reach;

        // The same reach across the floor, for a survivor whose eye is lower or higher than the monster's.
        public static bool InReachFlat(Vector3 delta, float reach) => Finite(delta) && InReach(new Vector3(delta.x, 0, delta.z), reach);

        public static bool InsideView(Vector3 toMonster, Vector3 viewForward, float fullAngle)
        {
            if (!Finite(toMonster) || !Finite(viewForward) || !Finite(fullAngle) || fullAngle <= 0 || fullAngle > 180 ||
                toMonster.sqrMagnitude < 0.000001f || viewForward.sqrMagnitude < 0.000001f) return false;
            return Vector3.Dot(toMonster.normalized, viewForward.normalized) + 0.000001f >=
                Mathf.Cos(fullAngle * 0.5f * Mathf.Deg2Rad);
        }
    }
}
