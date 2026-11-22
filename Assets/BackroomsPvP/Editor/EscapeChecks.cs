using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class EscapeChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Escape Checks")]
        public static void Run()
        {
            int checks = 0;
            var min = new Vector3(16.5f, -0.15f, -1.5f);
            var max = new Vector3(19.3f, 0.5f, 1.5f);
            foreach (bool open in new[] { false, true })
            for (int free = 0; free <= 3; free++)
            for (int arrived = 0; arrived <= free; arrived++)
            {
                var expected = free == 0 ? PvpStopReason.MonsterWon : open && arrived == free ?
                    PvpStopReason.SurvivorsWon : PvpStopReason.None;
                Require(EscapeRules.Outcome(open, 3, free, arrived) == expected, "Team counts"); checks++;
            }
            foreach (int invalid in new[] { -1, 0, 1, 2, 4 })
            { Require(EscapeRules.Outcome(true, invalid, 1, 1) == PvpStopReason.None, "Incomplete/invalid roster"); checks++; }
            Require(EscapeRules.Outcome(true, 3, 4, 4) == PvpStopReason.None &&
                EscapeRules.Outcome(true, 3, 2, 3) == PvpStopReason.None &&
                EscapeRules.Outcome(true, 3, -1, 0) == PvpStopReason.None &&
                EscapeRules.Outcome(true, 3, 1, -1) == PvpStopReason.None, "Invalid counts"); checks++;
            foreach (float x in new[] { 16.49f, 16.5f, 17, 19.3f, 19.31f })
            foreach (float z in new[] { -1.51f, -1.5f, 0, 1.5f, 1.51f })
            foreach (float y in new[] { -0.16f, -0.15f, 0.1f, 0.5f, 0.51f })
            {
                bool expected = x >= 16.5f && x <= 19.3f && z >= -1.5f && z <= 1.5f && y >= -0.15f && y <= 0.5f;
                Require(EscapeRules.OnLanding(new Vector3(x, y, z), min, max) == expected, "Landing boundary"); checks++;
            }
            foreach (float invalid in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity })
            {
                Require(!EscapeRules.OnLanding(new Vector3(invalid, 0, 0), min, max) &&
                    !EscapeRules.OnLanding(new Vector3(17, invalid, 0), min, max) &&
                    !EscapeRules.OnLanding(new Vector3(17, 0, invalid), min, max), "Nonfinite landing"); checks++;
            }
            Debug.Log("[BPVP-ESCAPE-CHECKS] PASS checks=" + checks + "; locked/open team outcomes, no-free defeat, roster validation and landing bounds.");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException("Escape: " + message); }
    }
}
