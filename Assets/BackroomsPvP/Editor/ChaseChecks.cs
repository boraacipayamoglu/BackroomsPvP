using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Rule checks for the chase (decision 097): speeds, stamina, the lunge timing, the saved numbers and a
    // straight-line simulation of whole chases. The four-player chase test checks the same rules in real players.
    public static class ChaseChecks
    {
        private const float Step = 0.02f; // The game's 50 Hz physics step.

        [MenuItem("BackroomsPvP/Checks/Run Chase Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Chase: " + name); checks++; }
            bool Near(double a, double b, double tolerance = 1e-6) => Math.Abs(a - b) <= tolerance;

            var t = ChaseTuning.Default();
            Check(t.IsValid(out string problem), "default tuning valid: " + problem);
            // The host checks the numbers several times per player per physics step, and every client once per frame.
            t.IsValid(out _);
            // Unity's runtime reports no per-thread allocation count, so this compares the heap size, with no collection between.
            int collections = GC.CollectionCount(0);
            long before = GC.GetTotalMemory(false);
            for (int i = 0; i < 1000; i++) t.IsValid(out _);
            long allocated = GC.GetTotalMemory(false) - before;
            Check(GC.CollectionCount(0) != collections || allocated < 4096,
                "checking the numbers makes no garbage: " + allocated + " bytes for 1000 checks");

            // Speeds before the defense multiplier.
            Check(ChaseRules.MoveSpeed(t, false, 1, false) == 4f && ChaseRules.MoveSpeed(t, true, 1, false) == 4.8f, "walk speeds");
            Check(Near(ChaseRules.MoveSpeed(t, false, -1, false), 2.4f) && Near(ChaseRules.MoveSpeed(t, true, -0.5f, false), 2.88f),
                "backward 60% incl. diagonal");
            Check(ChaseRules.MoveSpeed(t, false, 1, true) == 5.5f && ChaseRules.MoveSpeed(t, true, 1, true) == 4.8f, "only survivors sprint");
            Check(Near(ChaseRules.MoveSpeed(t, false, -1, true), 2.4f) && ChaseRules.MoveSpeed(t, false, 0, true) == 4f,
                "no sprint backwards or sideways");
            Check(ChaseRules.MoveSpeed(t, false, 0, false) == 4f, "pure strafe is full speed");
            // The host's other choice (decision 137) changes the monster's walk and nothing else.
            Check(ChaseRules.MoveSpeed(t, true, 1, false, true) == 5f && Near(ChaseRules.MoveSpeed(t, true, -1, false, true), 3f) && ChaseRules.MoveSpeed(t, true, 1, true, true) == 5f, "the fast monster");
            Check(ChaseRules.MoveSpeed(t, false, 1, false, true) == 4f && ChaseRules.MoveSpeed(t, false, 1, true, true) == 5.5f, "survivors walk as before");
            // Walking survivors and the monster sound the same (decision 097), so they step at the same rhythm.
            Check(Near(t.SurvivorWalk / ChaseRules.FootstepStride(t, false), t.MonsterWalk / ChaseRules.FootstepStride(t, true), 1e-5) &&
                  ChaseRules.FootstepStride(t, false) == t.FootstepStride && Near(ChaseRules.FootstepStride(t, true, true), 2f) && ChaseRules.FootstepStride(t, false, true) == t.FootstepStride, "walking steps per second are the same for every role");

            // Stamina: three seconds of sprint at 50 Hz, then the exhausted latch.
            var s = ChaseStamina.Full(t);
            Check(s.Fraction(t) == 1, "starts full");
            int steps = 0;
            while (s.Step(t, true, Step) && steps < 1000) steps++;
            Check(steps == 150, "three seconds of sprint: " + steps);
            Check(s.Seconds == 0 && s.Exhausted && s.Fraction(t) == 0, "empty after three seconds");
            Check(!s.Step(t, true, Step), "exhausted-latch: empty bar refuses Shift");
            // The refill waits one second after the sprint ends.
            s = ChaseStamina.Full(t);
            for (int i = 0; i < 150; i++) s.Step(t, true, Step);
            for (int i = 0; i < 48; i++) s.Step(t, false, Step);
            Check(s.Seconds == 0, "no refill during the first second");
            for (int i = 0; i < 4; i++) s.Step(t, false, Step);
            Check(s.Seconds > 0, "refill starts after one second");
            // Held Shift does not sprint again until one second of stamina has returned (refill 0.25 s per second).
            s = ChaseStamina.Full(t);
            for (int i = 0; i < 151; i++) s.Step(t, true, Step);
            int waited = 0;
            while (!s.Step(t, true, Step) && waited < 1000) waited++;
            Check(waited >= 248 && waited <= 252, "restart after one second of stamina: " + waited);
            // An empty bar fills in twelve seconds after the one-second delay.
            s = ChaseStamina.Full(t);
            for (int i = 0; i < 150; i++) s.Step(t, true, Step);
            for (int i = 0; i < 640; i++) s.Step(t, false, Step);
            Check(s.Fraction(t) < 1, "not full at 12.8 s");
            for (int i = 0; i < 20; i++) s.Step(t, false, Step);
            Check(s.Fraction(t) == 1 && !s.Exhausted, "full after thirteen seconds");
            // No drain when the caller says the survivor cannot sprint (still, imprisoned, at the station, monster).
            s = ChaseStamina.Full(t);
            for (int i = 0; i < 500; i++) Check(!s.Step(t, false, Step), "no-drain-when-still: no sprint");
            Check(s.Fraction(t) == 1, "no-drain-when-still: still full");

            // Lunge: warning, dash, then a miss or a hit. The cooldown counts from the end of the lunge.
            var lunge = ChaseLunge.Fresh();
            Check(lunge.Phase == LungePhase.Ready && !lunge.Dashing && !lunge.Stopped(0), "reset: fresh lunge is ready");
            Check(lunge.TryStart(t, 10) && lunge.Phase == LungePhase.Warning && Near(lunge.PhaseEndsAt, 10.3), "warning for 0.3 s");
            Check(!lunge.TryStart(t, 10.1), "no second lunge during the warning");
            lunge.Advance(t, 10.29);
            Check(lunge.Phase == LungePhase.Warning && !lunge.Dashing, "still warning before 10.3");
            lunge.Advance(t, 10.3);
            Check(lunge.Dashing && Near(lunge.PhaseEndsAt, 10.74), "dash until 10.74");
            lunge.Advance(t, 10.74);
            Check(lunge.Phase == LungePhase.Recover && lunge.Stopped(10.74) && Near(lunge.PhaseEndsAt, 12.24) && Near(lunge.ReadyAt, 18.74),
                "a dash that runs out is a miss: stopped until 12.24, ready at 18.74");
            Check(lunge.Stopped(12.23) && !lunge.TryStart(t, 12.23), "stopped and refused during the miss stop");
            lunge.Advance(t, 12.24);
            Check(lunge.Phase == LungePhase.Ready && !lunge.Stopped(12.24), "the miss stop ends at 12.24");
            Check(!lunge.TryStart(t, 18.73) && lunge.TryStart(t, 18.74), "cooldown ends at 18.74");
            lunge = ChaseLunge.Fresh();
            lunge.TryStart(t, 10); lunge.Advance(t, 10.3);
            lunge.EndWithHit(t, 10.5);
            Check(lunge.Phase == LungePhase.Ready && !lunge.Stopped(10.5) && Near(lunge.ReadyAt, 18.5), "a hit: no stop, ready at 18.5");
            lunge = ChaseLunge.Fresh();
            lunge.TryStart(t, 10); lunge.Advance(t, 10.3);
            lunge.EndWithMiss(t, 10.4);
            Check(lunge.Phase == LungePhase.Recover && Near(lunge.PhaseEndsAt, 11.9) && Near(lunge.ReadyAt, 18.4), "a wall ends the dash as a miss");
            lunge.Advance(t, 50);
            Check(lunge.Phase == LungePhase.Ready, "a late update still ends the miss stop");
            lunge = ChaseLunge.Fresh();
            lunge.TryStart(t, 10); lunge.Advance(t, 11);
            Check(lunge.Phase == LungePhase.Recover && Near(lunge.ReadyAt, 18.74), "one late update passes warning and dash in order");
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
                Check(!ChaseLunge.Fresh().TryStart(t, invalid), "invalid time refused");
            // The stun gun ends a lunge in its warning or in its dash. The stop after a miss and a lunge that is over stay as they are.
            foreach (double at in new[] { 10.1, 10.5 })
            {
                lunge = ChaseLunge.Fresh(); lunge.TryStart(t, 10); lunge.Advance(t, at);
                Check(lunge.Phase == (at < 10.3 ? LungePhase.Warning : LungePhase.Dash) && lunge.Break(t, at), "a lunge breaks off at " + at);
                Check(!lunge.Busy && !lunge.Stopped(at) && Near(lunge.ReadyAt, at + 8) && !lunge.TryStart(t, at + 7.9) && lunge.TryStart(t, at + 8), "the rest begins at " + at);
            }
            lunge = ChaseLunge.Fresh();
            Check(!lunge.Break(t, 5) && lunge.TryStart(t, 5), "no lunge, nothing to break off");
            lunge = ChaseLunge.Fresh(); lunge.TryStart(t, 10); lunge.Advance(t, 10.8);
            Check(lunge.Phase == LungePhase.Recover && !lunge.Break(t, 10.8) && Near(lunge.ReadyAt, 18.74), "a missed lunge is over already");
            var noWarning = t.Copy(); noWarning.LungeWarningSeconds = 0;
            lunge = ChaseLunge.Fresh();
            Check(lunge.TryStart(noWarning, 5) && lunge.Dashing && Near(lunge.PhaseEndsAt, 5.44), "a warning of 0 goes straight to the dash");
            Check(t.LungeWarningSeconds == 0.3f, "copy does not change the original");

            // Invalid numbers are refused.
            foreach (Action<ChaseTuning> spoil in new Action<ChaseTuning>[] {
                x => x.MonsterWalk = float.NaN, x => x.FastMonsterWalk = float.NaN, x => x.FastMonsterWalk = 21, x => x.FastMonsterWalk = 4.7f, x => x.SurvivorWalk = -1, x => x.LungeDashSeconds = 0,
                x => x.BackwardFactor = 1.1f, x => x.SprintSpeed = 4, x => x.StaminaSeconds = 0,
                x => x.StaminaRestartSeconds = 5, x => x.SprintFootstepRange = 10, x => x.FootstepStride = 0,
                x => x.LungeCooldownSeconds = float.PositiveInfinity })
            {
                var bad = t.Copy(); spoil(bad);
                Check(!bad.IsValid(out _), "invalid tuning refused");
            }

            // Whole straight chases, as in the chase plan. The survivor sprints whenever it can.
            double Caught(ChaseTuning tuning, double lead, bool sprint, bool lunges, double stamina, double stop, double low, double high, string name)
            {
                var result = ChaseSimulation.Chase(tuning, lead, sprint, lunges, stamina, stop);
                Check(result.HasValue && result.Value.seconds >= low && result.Value.seconds <= high,
                    name + ": " + (result.HasValue ? result.Value.seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s" : "never caught"));
                return result.Value.seconds;
            }
            double five = Caught(t, 5, true, true, t.StaminaSeconds, 0, 6, 9, "5 m lead");
            double ten = Caught(t, 10, true, true, t.StaminaSeconds, 0, 15, 20, "10 m lead");
            double twenty = Caught(t, 20, true, true, t.StaminaSeconds, 0, 33, 39, "20 m lead");
            double hitEmpty = Caught(t, 1.5, true, true, 0, t.InjuryStopSeconds, 10, 15, "after an injury, empty bar");
            double hitFull = Caught(t, 1.5, true, true, t.StaminaSeconds, t.InjuryStopSeconds, 17, 21, "after an injury, full bar");
            var today = t.Copy(); today.MonsterWalk = today.SurvivorWalk;
            Check(!ChaseSimulation.Chase(today, 10, false, false, 0, 0).HasValue, "today's rules never catch a head start");
            // The fast monster ends a chase sooner, and one with a long lead still gets some way.
            var fast = t.Copy(); fast.MonsterWalk = t.MonsterSpeed(true);
            double fastTen = Caught(fast, 10, true, true, t.StaminaSeconds, 0, 9, 16, "10 m lead before the fast monster");
            Check(fastTen < ten - 1, "the fast monster is there sooner: " + fastTen);
            var slower = t.Copy(); slower.MonsterWalk = 4.6f;
            Caught(slower, 10, true, true, slower.StaminaSeconds, 0, 22, 240, "a 4.6 m/s monster is too slow");

            // The saved numbers: valid, and a 10 m lead still ends in a chase of sensible length.
            var saved = AssetDatabase.LoadAssetAtPath<ChaseSettings>(ChaseAssets.AssetPath);
            Check(saved != null && saved.IsValid, "saved chase settings at " + ChaseAssets.AssetPath);
            double savedTen = Caught(saved.Tuning, 10, true, true, saved.Tuning.StaminaSeconds, 0, 8, 40, "saved numbers, 10 m lead");
            string tuned = saved.Tuning.SameAs(t) ? "saved numbers are the defaults" : "saved numbers differ from the defaults";

            string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
            Debug.Log("[BPVP-CHASE-CHECKS] PASS checks=" + checks + "; speeds, stamina, lunge timing, invalid numbers; simulated catch " +
                "5m=" + F(five) + "s 10m=" + F(ten) + "s 20m=" + F(twenty) + "s afterInjury=" + F(hitEmpty) + "-" + F(hitFull) +
                "s fast10m=" + F(fastTen) + "s saved10m=" + F(savedTen) + "s; " + tuned + ".");
        }
    }
}
