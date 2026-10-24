using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class DefenseChecks
    {
        [MenuItem("BackroomsPvP/Run Defense Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Defense: " + name); checks++; }
            var state = new DefenseState();
            Check(state.TryActivate(10, out state), "fresh activation");
            Check(state.ActiveUntil == 18 && state.ReadyAt == 30, "eight-second effect and twenty-second cooldown");
            Check(state.Active(17.999) && !state.Active(18), "exact expiry");
            Check(!state.TryActivate(29.999, out _) && state.TryActivate(30, out _), "exact cooldown boundary");
            var inside = new Vector3(10, 0.1f, -3);
            Check(state.Speed(11, inside, true) == 0.5f && state.Speed(11, inside, false) == 1, "monster-only effect");
            Check(state.Speed(18, inside, true) == 1 && state.Speed(11, new Vector3(10, 0, 0), true) == 1, "expired/outside speed");
            Check(state.TryBreak(out state) && state.Broken && !state.Active(11), "breaking cancels active zone");
            Check(!state.TryActivate(100, out _) && !state.TryBreak(out _), "broken fuse blocks activation and repeated break");
            Check(!state.TryRepair(state.Epoch - 1, out _), "stale repair epoch");
            Check(state.TryRepair(state.Epoch, out state) && !state.Broken && !state.Active(12), "repair does not activate");
            Check(state.ReadyAt == 30 && !state.Ready(12), "repair preserves cooldown");
            Check(!state.TryRepair(state.Epoch, out _), "healthy fuse cannot be repaired");
            var reset = state.Reset();
            Check(reset.Epoch != state.Epoch && reset.Ready(0) && !reset.Active(0), "fresh round clears timers");
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
                Check(!reset.Ready(invalid) && !state.Active(invalid) && !reset.TryActivate(invalid, out _), "invalid time");
            foreach (var point in new[] { new Vector3(7.5f, -0.15f, -4.5f), new Vector3(12.5f, 0.5f, -0.5f), inside })
                Check(DefenseState.Inside(point), "included zone edge");
            foreach (var point in new[] { new Vector3(7.49f, 0, -3), new Vector3(12.51f, 0, -3),
                new Vector3(10, 0, -4.51f), new Vector3(10, 0, -0.49f), new Vector3(10, -0.16f, -3),
                new Vector3(10, 0.51f, -3), new Vector3(float.NaN, 0, -3), new Vector3(10, float.PositiveInfinity, -3) })
                Check(!DefenseState.Inside(point), "outside/nonfinite zone");
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(state);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out DefenseState restored);
            Check(state.Equals(restored), "atomic state serialization");
            Debug.Log("[BPVP-DEFENSE-CHECKS] PASS checks=" + checks + "; effect/cooldown, fuse epoch, repair, reset, zone bounds and snapshot.");
        }
    }
}
