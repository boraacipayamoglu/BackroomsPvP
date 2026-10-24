using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class SpectatorViewChecks
    {
        [MenuItem("BackroomsPvP/Run Spectator View Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool condition, string label) { if (!condition) throw new InvalidOperationException("Spectator view: " + label); checks++; }
            foreach (int rate in new[] { 30, 60, 144 })
            {
                var look = new SpectatorLookSmoothing(); look.Sample(0, 0, true, 0, true);
                Quaternion shown = Quaternion.identity;
                for (int i = 0; i < rate; i++)
                {
                    shown = look.Sample(90, 30, true, 1f / rate, false);
                    Check(Quaternion.Angle(shown, Quaternion.Euler(30, 90, 0)) <= 95, "bounded response");
                }
                Check(Quaternion.Angle(shown, Quaternion.Euler(30, 90, 0)) < 0.1f, "settles at " + rate + " Hz");
                shown = look.Sample(220, -35, true, 1f / rate, true);
                Check(Quaternion.Angle(shown, Quaternion.Euler(-35, 220, 0)) < 0.01f, "target/teleport cut");
                shown = look.Sample(20, 10, true, 0.5f, false);
                Check(Quaternion.Angle(shown, Quaternion.Euler(10, 20, 0)) < 0.01f, "long hitch resets history");
                shown = look.Sample(120, 10, false, 1f / rate, false);
                Check(Mathf.Abs(Mathf.DeltaAngle(shown.eulerAngles.y, 120)) < 0.01f, "client yaw is not interpolated twice");
            }
            var wrap = new SpectatorLookSmoothing(); wrap.Sample(350, 0, true, 0, true);
            var q = wrap.Sample(10, 0, true, 1f / 60, false);
            Check(Mathf.DeltaAngle(350, q.eulerAngles.y) > 0 && Mathf.DeltaAngle(350, q.eulerAngles.y) < 20, "short wraparound path");
            Check(RoomLayout.RoomAt(RoomTestRun.CctvStationPosition) == 1 && RoomTestRun.CctvStationPosition.x < -14,
                "station is on west wall away from the south-wall clues");
            Debug.Log("[BPVP-SPECTATOR-VIEW-CHECKS] PASS checks=" + checks + "; render-rate smoothing, snap/reset, yaw wrap, no duplicate client yaw smoothing and west-wall console.");
        }
    }
}
