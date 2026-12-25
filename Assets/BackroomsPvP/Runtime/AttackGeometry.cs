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

        // A straight bolt from the eye that passes a standing body, whose middle line goes from low to high, at most this far beside its
        // skin. reach: how far away the body may be. enters: how far along the view the bolt comes that near. side: the place just under the
        // body's skin that the view passes nearest to.
        public static bool InBolt(Ray view, Vector3 low, Vector3 high, float radius, float slack, float reach, out float enters, out Vector3 side)
        {
            enters = 0; side = low;
            if (!Finite(view.origin) || !Finite(view.direction) || !Finite(low) || !Finite(high) || !Finite(radius) || !Finite(slack) || !Finite(reach) ||
                radius <= 0 || slack < 0 || reach <= 0 || view.direction.sqrMagnitude < 0.5f) return false;
            // The nearest points of the view and of the middle line. Along the line it is the end that the view comes to first.
            Vector3 way = view.direction, up = high - low, off = view.origin - low;
            float b = Vector3.Dot(way, up), c = up.sqrMagnitude, d = Vector3.Dot(way, off), e = Vector3.Dot(up, off), flat = c - b * b;
            float on = c < 0.000001f ? 0 : Mathf.Clamp01(flat < 0.000001f ? (b < 0 ? 1 : 0) : (e - b * d) / flat);
            float along = Mathf.Max(0, Vector3.Dot(low + up * on - view.origin, way));
            if (c >= 0.000001f) on = Mathf.Clamp01(Vector3.Dot(view.GetPoint(along) - low, up) / c);
            along = Vector3.Dot(low + up * on - view.origin, way);
            if (along <= 0 || along > reach + radius) return false;
            Vector3 middle = low + up * on, beside = view.GetPoint(along) - middle; float away = beside.magnitude, near = radius + slack;
            if (away > near) return false;
            enters = Mathf.Max(0, along - Mathf.Sqrt(near * near - away * away));
            float skin = radius * 0.85f;
            side = middle + (away > skin ? beside * (skin / away) : beside);
            return true;
        }

        public static bool InsideView(Vector3 toMonster, Vector3 viewForward, float fullAngle)
        {
            if (!Finite(toMonster) || !Finite(viewForward) || !Finite(fullAngle) || fullAngle <= 0 || fullAngle > 180 ||
                toMonster.sqrMagnitude < 0.000001f || viewForward.sqrMagnitude < 0.000001f) return false;
            return Vector3.Dot(toMonster.normalized, viewForward.normalized) + 0.000001f >=
                Mathf.Cos(fullAngle * 0.5f * Mathf.Deg2Rad);
        }
    }
}
