using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class ViewPositionChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run View Position Checks")]
        public static void Run()
        {
            // A 4 m/s walk simulated at 50 Hz must render continuously at several display rates.
            foreach (int rate in new[] { 30, 60, 144 })
            {
                var view = new FixedStepViewPosition();
                view.Reset(Vector3.zero);
                int tick = 0;
                Vector3 body = Vector3.zero;
                for (int frame = 1; frame <= rate * 3; frame++)
                {
                    double time = (double)frame / rate;
                    while ((tick + 1) * 0.02 <= time)
                    {
                        Vector3 before = body;
                        body = Vector3.right * (++tick * 0.08f);
                        view.RecordStep(before, body);
                    }
                    Vector3 shown = view.Sample(body, (float)((time - tick * 0.02) / 0.02));
                    float expected = (float)Math.Max(0, (time - 0.02) * 4);
                    Require(Mathf.Abs(shown.x - expected) < 0.00001f, "constant velocity at " + rate + " Hz");
                    Require(shown.x <= body.x + 0.00001f, "never extrapolate past collision position");
                }
                view.RecordStep(body, body);
                Require(view.Sample(body, 0) == body, "settles after stopping at a wall");
                view.Reset(new Vector3(-12, 0.1f, 0));
                Require(view.Sample(new Vector3(-12, 0.1f, 0), 0.5f).x == -12, "fresh spawn resets history");
            }
            var teleport = new FixedStepViewPosition();
            teleport.Reset(Vector3.zero);
            teleport.RecordStep(Vector3.zero, Vector3.right * 0.08f);
            Require(teleport.Sample(Vector3.right * 10, 0.5f).x == 10, "teleport between physics and render snaps");
            teleport.RecordStep(Vector3.right * 20, Vector3.right * 20.08f);
            Require(teleport.Sample(Vector3.right * 20.08f, 0).x == 20.08f, "teleport before physics snaps");
            teleport.RecordStep(Vector3.right * 20.08f, Vector3.right * 30);
            Require(teleport.Sample(Vector3.right * 30, 0).x == 30, "large simulation discontinuity snaps");
            teleport.RecordStep(Vector3.right * 30, Vector3.right * 30.08f);
            Require(teleport.Sample(Vector3.right * 30.08f, -1).x == 30 &&
                teleport.Sample(Vector3.right * 30.08f, 2).x == 30.08f, "frame fraction bounded");
            Debug.Log("[BPVP-VIEW-CHECKS] PASS: 50 Hz motion at 30/60/144 Hz, collision stop, spawn, teleport and fraction bounds.");
        }

        private static void Require(bool passed, string message)
        { if (!passed) throw new InvalidOperationException("[BPVP-VIEW-CHECKS] FAIL " + message); }
    }
}
