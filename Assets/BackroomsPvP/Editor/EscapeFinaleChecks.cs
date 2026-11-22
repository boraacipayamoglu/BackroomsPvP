using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;

namespace BackroomsPvP.Editor
{
    public static class EscapeFinaleChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Escape Finale Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Escape finale: " + name); checks++; }
            var idle = new EscapeFinaleState();
            Check(!idle.Started && idle.Remaining(20) == 0 && !idle.Lit(20), "idle has no countdown or warning");
            Check(idle.TryStart(100, out var state) && state.StartedAt == 100 && state.Deadline == 220, "exact one-hundred-twenty seconds");
            Check(!state.TryStart(120, out var duplicate) && duplicate.Equals(state), "repeat solution cannot extend time");
            Check(state.Remaining(99) == 120 && state.Remaining(100) == 120 && state.Remaining(219) == 1 &&
                state.Remaining(220) == 0 && state.Remaining(221) == 0, "bounded client clock display");
            foreach (double now in new[] { 100, 100.25, 101, 219.25 }) Check(state.Lit(now), "red beacon on phase");
            foreach (double now in new[] { 99.9, 100.5, 100.75, 219.75, 220.001 }) Check(!state.Lit(now), "red beacon off phase");
            foreach (double now in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
            {
                Check(!idle.TryStart(now, out _) && !state.Lit(now) && state.Remaining(now) == 0, "invalid time");
                Check(state.Outcome(now, true, 3, 1, 1) == PvpStopReason.None, "invalid outcome time fails closed");
            }
            foreach (double now in new[] { 219.999, 220.0, 220.001 })
            foreach (bool open in new[] { false, true })
            for (int free = 0; free <= 3; free++)
            for (int arrived = 0; arrived <= free; arrived++)
            {
                var expected = now > 220 ? PvpStopReason.EveryoneDefeated : EscapeRules.Outcome(open, 3, free, arrived);
                Check(state.Outcome(now, open, 3, free, arrived) == expected, "deadline priority/team counts");
            }
            Check(state.Outcome(220, true, 3, 2, 2) == PvpStopReason.SurvivorsWon, "exact deadline arrival wins");
            Check(state.Outcome(220.001, true, 3, 2, 2) == PvpStopReason.EveryoneDefeated, "late arrival loses for everyone");
            Check(state.Outcome(221, true, 2, 2, 2) == PvpStopReason.None &&
                state.Outcome(221, true, 3, 1, 2) == PvpStopReason.None, "invalid roster/counts cannot end a match");
            Check(idle.Outcome(200, false, 3, 0, 0) == PvpStopReason.MonsterWon, "normal no-free loss before puzzle remains");
            var reset = state.Reset();
            Check(!reset.Started && reset.Epoch != state.Epoch && reset.TryStart(200, out var fresh) && fresh.Deadline == 320, "new round gets a fresh clock");
            using var writer = new FastBufferWriter(128, Allocator.Temp);
            writer.WriteNetworkSerializable(state);
            var result = PvpLobbyState.Empty; result.Reason = PvpStopReason.EveryoneDefeated;
            writer.WriteNetworkSerializable(result);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out EscapeFinaleState restored);
            reader.ReadNetworkSerializable(out PvpLobbyState restoredResult);
            Check(state.Equals(restored) && result.Equals(restoredResult), "atomic deadline and all-defeat result serialization");
            UnityEngine.Debug.Log("[BPVP-FINALE-CHECKS] PASS checks=" + checks + "; one-hundred-twenty-second clock, equality/late-arrival outcomes, everyone defeat, flash phases, reset and serialization.");
        }
    }
}
