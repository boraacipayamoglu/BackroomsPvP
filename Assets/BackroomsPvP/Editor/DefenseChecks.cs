using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class DefenseChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Defense Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Defense: " + name); checks++; }
            var state = new DefenseState();
            Check(state.TryActivate(10, out state), "fresh activation");
            Check(state.ActiveUntil == 18 && state.ReadyAt == 30, "eight-second effect and twenty-second cooldown");
            Check(state.Active(17.999) && !state.Active(18), "exact expiry");
            Check(!state.TryActivate(29.999, out _) && state.TryActivate(30, out _), "exact cooldown boundary");
            Check(state.Speed(11, true, true) == 0.5f && state.Speed(11, true, false) == 1, "monster-only effect");
            Check(state.Speed(18, true, true) == 1 && state.Speed(11, false, true) == 1, "expired/outside speed");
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
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(state);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out DefenseState restored);
            Check(state.Equals(restored), "atomic state serialization");
            Debug.Log("[BPVP-DEFENSE-CHECKS] PASS checks=" + checks + "; effect/cooldown, fuse epoch, repair, reset, contained/excluded speed and snapshot; authored geometry checked separately.");
        }
    }
}
