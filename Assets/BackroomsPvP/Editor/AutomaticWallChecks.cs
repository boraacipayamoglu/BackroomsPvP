using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class AutomaticWallChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Automatic Wall Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Automatic wall: " + name); checks++; }
            var state = new ShiftingWallState();
            Check(state.TryQueueAutomatic(10, out state), "initial crossing queues");
            Check(!state.TryQueueAutomatic(20, out _), "pending crossing cannot queue another change");
            Check(!state.TryApply(true, 20, out _), "wait does not start cooldown");
            Check(state.AutoReadyAt == 0, "no cooldown during wait");
            Check(state.TryApply(false, 21, out state) && state.AutoReadyAt == 26, "cooldown starts at actual application");
            Check(!state.TryQueueAutomatic(25.99999, out _), "strictly before cooldown blocked");
            Check(state.TryQueueAutomatic(26, out _), "exact ready time allowed");
            Check(state.TryQueue(out _), "manual host diagnostic bypass remains");
            Check(state.Cancel().AutoReadyAt == 26 && state.Cancel().Layout == 1, "cancel retains current layout and deadline");
            Check(state.Reset().AutoReadyAt == 0 && state.Reset().Layout == 0, "fresh round clears deadline and resets A");
            foreach (double now in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
                Check(!state.TryQueueAutomatic(now, out _), "invalid clock cannot queue");
            using (var writer = new FastBufferWriter(32, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(state);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.ReadNetworkSerializable(out ShiftingWallState received);
                Check(received.Equals(state) && received.AutoReadyAt == 26, "atomic layout/cooldown snapshot");
            }
            foreach (int direction in new[] { -1, 1 })
            {
                var tracker = new WallCrossingTracker();
                int events = 0;
                for (int sample = 0; sample <= 40; sample++)
                    if (tracker.Observe(new Vector3(direction * (-1 + sample * 0.05f), 0, 0.75f), 1, 1)) events++;
                Check(events == 1, "continuous crossing once in each direction");
                for (int sample = 0; sample < 8; sample++)
                    Check(!tracker.Observe(new Vector3(direction, 0, 0.75f), 1, 1), "stationary frames cannot repeat");
            }
            foreach (float z in new[] { -4f, -1.5f, 1.5f, 4f })
            {
                var tracker = new WallCrossingTracker(); bool fired = false;
                for (int sample = 0; sample <= 40; sample++) fired |= tracker.Observe(new Vector3(-1 + sample * 0.05f, 0, z), 1, 1);
                Check(!fired, "outside aperture cannot trigger");
            }
            foreach (int kind in new[] { 0, 1, 2 })
            {
                var tracker = new WallCrossingTracker(); tracker.Observe(new Vector3(-0.3f, 0, 0.75f), 1, 1);
                Check(!tracker.Observe(new Vector3(kind == 0 ? 1 : 0.15f, 0, 0.75f),
                    kind == 1 ? 2u : 1u, kind == 2 ? 2u : 1u), "jump/reposition/life transition rebaseline");
                Check(!tracker.Observe(new Vector3(0.3f, 0, 0.75f), kind == 1 ? 2u : 1u,
                    kind == 2 ? 2u : 1u), "no stale crossing after discontinuity");
            }
            var jitter = new WallCrossingTracker();
            jitter.Observe(new Vector3(-0.4f, 0, 0.75f), 1, 1);
            for (int sample = 0; sample < 20; sample++)
                Check(!jitter.Observe(new Vector3(sample % 2 == 0 ? -0.05f : 0.05f, 0, 0.75f), 1, 1), "plane jitter stays inside dead band");
            Check(jitter.Observe(new Vector3(0.3f, 0, 0.75f), 1, 1), "leaving dead band fires once");
            Check(!jitter.Observe(new Vector3(float.NaN, 0, 0), 1, 1) &&
                !jitter.Observe(new Vector3(-0.3f, 0, 0.75f), 1, 1), "invalid position clears history");
            var abandoned = new WallCrossingTracker();
            abandoned.Observe(new Vector3(-0.3f, 0, 0.75f), 1, 1);
            abandoned.Observe(new Vector3(0.02f, 0, 0.75f), 1, 1);
            for (int sample = 1; sample <= 23; sample++) abandoned.Observe(new Vector3(0.02f, 0, 0.75f + sample * 0.2f), 1, 1);
            Check(!abandoned.Observe(new Vector3(0.3f, 0, 5.35f), 1, 1), "leaving the local approach clears an unfinished crossing");
            Debug.Log("[BPVP-AUTO-WALL-CHECKS] PASS checks=" + checks + "; bidirectional continuous crossing, aperture/deadband, teleport/life fences, pending/cooldown boundaries and snapshot.");
        }
    }
}
