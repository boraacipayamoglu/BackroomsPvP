using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class AttackGeometryChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Attack Geometry Checks")]
        public static void Run()
        {
            int checks = 0;
            foreach (float angle in new[] { -180f, -90, -50.1f, -50, -49.9f, 0, 49.9f, 50, 50.1f, 90, 180 })
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Require(AttackGeometry.InsideView(direction, Vector3.forward, 100) == (Mathf.Abs(angle) <= 50), "Horizontal boundary " + angle); checks++;
                direction = Quaternion.Euler(angle, 0, 0) * Vector3.forward;
                Require(AttackGeometry.InsideView(direction, Vector3.forward, 100) == (Mathf.Abs(angle) <= 50), "Vertical boundary " + angle); checks++;
            }
            foreach (float distance in new[] { 0f, 0.1f, 1.99f, 2f, 2.01f, 3f })
            { Require(AttackGeometry.InReach(Vector3.right * distance, 2) == (distance > 0 && distance <= 2), "Reach " + distance); checks++; }
            // Across the floor the height does not count, and the distance is the same one.
            foreach (float height in new[] { -1.5f, -0.75f, 0f, 1f, 2.5f })
                foreach (float distance in new[] { 0f, 0.1f, 1.2f, 1.99f, 2f, 2.01f, 3f })
                { Require(AttackGeometry.InReachFlat(new Vector3(distance, height, 0), 2) == (distance > 0 && distance <= 2), "Flat reach " + distance + " at height " + height); checks++; }
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                Require(!AttackGeometry.ValidAim(invalid, 0) && !AttackGeometry.ValidAim(0, invalid), "Nonfinite aim");
                Require(!AttackGeometry.InReach(new Vector3(invalid, 0, 0), 2) && !AttackGeometry.InReach(Vector3.one, invalid), "Nonfinite reach");
                Require(!AttackGeometry.InReachFlat(new Vector3(1, invalid, 0), 2) && !AttackGeometry.InReachFlat(Vector3.one, invalid), "Nonfinite flat reach");
                Require(!AttackGeometry.InsideView(Vector3.forward, Vector3.forward, invalid), "Nonfinite angle"); checks += 4;
            }
            Require(AttackGeometry.ValidAim(720, 85) && AttackGeometry.ValidAim(-720, -85) &&
                !AttackGeometry.ValidAim(0, 85.1f) && !AttackGeometry.ValidAim(0, -85.1f), "Aim bounds"); checks++;
            Require(!AttackGeometry.InsideView(Vector3.zero, Vector3.forward, 100) &&
                !AttackGeometry.InsideView(Vector3.forward, Vector3.zero, 100), "Degenerate view"); checks++;
            Debug.Log("[BPVP-ATTACK-CHECKS] PASS checks=" + checks + "; horizontal/vertical cone boundaries, exact reach, malformed aim and finite values.");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException("Attack geometry: " + message); }
    }
}
