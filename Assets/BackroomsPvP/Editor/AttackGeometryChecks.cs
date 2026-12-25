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
            // The stun gun's bolt against a body 0.4 m round and 2 m high, whose feet are 3 m before the eye.
            bool Bolt(Vector3 feet, float yaw, float pitch, float slack, out float enters, out Vector3 side, float reach = 4) =>
                AttackGeometry.InBolt(new Ray(Vector3.up * 1.65f, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward), feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.4f, slack, reach, out enters, out side);
            foreach (float beside in new[] { -1f, -0.76f, -0.74f, -0.41f, -0.39f, 0, 0.39f, 0.41f, 0.74f, 0.76f, 1 })
            {
                var feet = new Vector3(beside, 0, 3);
                Require(Bolt(feet, 0, 0, 0, out _, out _) == Mathf.Abs(beside) < 0.4f, "a bolt " + beside + " m beside a body, without slack"); checks++;
                bool hit = Bolt(feet, 0, 0, FindRules.ShotSlack, out float enters, out var side);
                Require(hit == Mathf.Abs(beside) < 0.75f, "a bolt " + beside + " m beside a body"); checks++;
                if (!hit) continue;       // the eye is 5 cm over the top of the middle line
                Require(Mathf.Abs(enters - (3 - Mathf.Sqrt(0.75f * 0.75f - beside * beside - 0.05f * 0.05f))) < 0.001f, "it comes near at " + enters); checks++;
                Require(Mathf.Abs(side.x) < 0.005f + Mathf.Max(0, Mathf.Abs(beside) - 0.34f) && Mathf.Abs(side.z - 3) < 0.01f, "the side of the body toward the bolt: " + side); checks++;
            }
            foreach (float away in new[] { 0.5f, 1, 2, 3.9f, 4.39f, 4.41f, 4.8f, 9 })
            { Require(Bolt(Vector3.forward * away, 0, 0, FindRules.ShotSlack, out _, out _) == away < 4.4f, "a bolt at a body " + away + " m away"); checks++; }
            foreach (float turn in new[] { 90f, 135, 180, 225, 270 }) { Require(!Bolt(Vector3.forward * 3, turn, 0, FindRules.ShotSlack, out _, out _), "a bolt to the side or behind at " + turn); checks++; }
            // Over the head and at the feet: the body ends there.
            foreach (var (pitch, hits) in new[] { (-85f, false), (-20f, false), (-12f, true), (0f, true), (25f, true), (30f, true), (45f, false), (85f, false) })
            { Require(Bolt(Vector3.forward * 3, 0, pitch, FindRules.ShotSlack, out _, out _) == hits, "a bolt with the pitch " + pitch); checks++; }
            // Straight down on somebody below, along the middle line.
            Require(AttackGeometry.InBolt(new Ray(Vector3.up * 5, Vector3.down), Vector3.up * 0.4f, Vector3.up * 1.6f, 0.4f, 0, 4, out _, out _) &&
                !AttackGeometry.InBolt(new Ray(Vector3.up * 7, Vector3.down), Vector3.up * 0.4f, Vector3.up * 1.6f, 0.4f, 0, 4, out _, out _), "a bolt straight down"); checks++;
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity })
            {
                Require(!AttackGeometry.InBolt(new Ray(Vector3.right * invalid, Vector3.forward), Vector3.forward, Vector3.forward + Vector3.up, 0.4f, FindRules.ShotSlack, 4, out _, out _) &&
                    !AttackGeometry.InBolt(new Ray(Vector3.zero, Vector3.forward), Vector3.forward * invalid, Vector3.forward + Vector3.up, 0.4f, FindRules.ShotSlack, 4, out _, out _) &&
                    !AttackGeometry.InBolt(new Ray(Vector3.zero, Vector3.forward), Vector3.forward, Vector3.forward + Vector3.up, invalid, FindRules.ShotSlack, 4, out _, out _) &&
                    !AttackGeometry.InBolt(new Ray(Vector3.zero, Vector3.forward), Vector3.forward, Vector3.forward + Vector3.up, 0.4f, FindRules.ShotSlack, invalid, out _, out _), "a bolt without numbers"); checks++;
            }
            Require(!AttackGeometry.InsideView(Vector3.zero, Vector3.forward, 100) &&
                !AttackGeometry.InsideView(Vector3.forward, Vector3.zero, 100), "Degenerate view"); checks++;
            Debug.Log("[BPVP-ATTACK-CHECKS] PASS checks=" + checks + "; horizontal/vertical cone boundaries, exact reach, malformed aim and finite values.");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException("Attack geometry: " + message); }
    }
}
