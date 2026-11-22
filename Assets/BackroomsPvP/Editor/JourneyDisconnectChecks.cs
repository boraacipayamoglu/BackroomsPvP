using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class JourneyDisconnectChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Future Journey Disconnect Policy Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Journey disconnect policy: " + why); }
            void Scenario(bool authority, bool monster, int connected, int free, JourneyDepartureOutcome expected, string why)
            {
                Check(FutureJourneyDisconnectPolicy.TryEvaluateAfterDeparture(authority, monster, connected, free, out var outcome) && outcome == expected, why);
            }
            Scenario(true, true, 3, 2, JourneyDepartureOutcome.Continue, "one free survivor leaves; two can continue");
            Scenario(true, true, 3, 1, JourneyDepartureOutcome.Continue, "prisoner leaves; remaining free player still counts");
            Scenario(true, true, 2, 1, JourneyDepartureOutcome.Continue, "monster and last free survivor can continue");
            Scenario(true, true, 3, 0, JourneyDepartureOutcome.MonsterWin, "last free survivor leaves; prisoners/spectators cannot prevent defeat");
            Scenario(true, true, 1, 0, JourneyDepartureOutcome.MonsterWin, "only monster connected is not an empty-session survivor win");
            Scenario(true, false, 3, 3, JourneyDepartureOutcome.Interrupted, "monster leaves; no survivor win award");
            Scenario(true, false, 2, 0, JourneyDepartureOutcome.Interrupted, "monster loss precedes no-free defeat");
            Scenario(true, false, 0, 0, JourneyDepartureOutcome.Interrupted, "everyone gone ends without a winner");
            Scenario(false, true, 3, 2, JourneyDepartureOutcome.Interrupted, "listen-server authority lost even if friends remain");
            Scenario(false, true, 1, 0, JourneyDepartureOutcome.Interrupted, "authority loss cannot award a monster win");
            foreach (var facts in new[] { (-1,0,false), (5,0,true), (4,0,false), (0,0,true), (2,-1,true), (4,4,true), (2,2,true), (0,1,false) })
                Check(!FutureJourneyDisconnectPolicy.TryEvaluateAfterDeparture(true, facts.Item3, facts.Item1, facts.Item2, out var outcome) && outcome == JourneyDepartureOutcome.Invalid,
                    "impossible counts deny with invalid output");
            foreach (int count in new[] { 1, 2, 3 })
            {
                Check(FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, true, false, count), "verified original friend can watch a running journey");
                Check(!FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(false, true, false, count), "ended journey cannot be resumed");
                Check(!FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, false, false, count), "unverified/new guest does not inherit the reserved spectator access");
                Check(!FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, true, true, count), "duplicate connection denied");
            }
            foreach (int count in new[] { int.MinValue, -1, 0, 4, 5, int.MaxValue })
                Check(!FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, true, false, count), "empty/full/invalid participant counts deny rejoin");
            // Repeated evaluation cannot consume a seat or restart a journey: the policy owns no mutable state.
            Scenario(true, true, 3, 2, JourneyDepartureOutcome.Continue, "repeated facts preserve the same result");
            Check(FutureJourneyDisconnectPolicy.CanRejoinAsSpectator(true, true, false, 3), "eligibility evaluation does not itself admit or occupy a seat");
            Debug.Log("[BPVP-JOURNEY-DISCONNECT-CHECKS] PASS checks=" + checks + "; selected future outcomes, spectator-only eligibility, impossible facts and no state mutation. Not live reconnect support.");
        }
    }
}
