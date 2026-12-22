using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Rule checks for the iron-bar gates (decisions 102 to 108 and 131): the lift curves, the latch, letting go, the tug and
    // the fall. The four-player round test on the new Floor 1 checks the same rules with real players.
    public static class GateRulesChecks
    {
        private const float Step = 0.02f; // The game's 50 Hz physics step.

        [MenuItem("BackroomsPvP/Checks/Run Gate Rule Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Gates: " + name); checks++; }
            bool Near(float a, float b, float tolerance = 0.0001f) => Mathf.Abs(a - b) <= tolerance;
            var survivor = GateRules.Survivor; var monster = GateRules.Monster;

            // The curves at their corners.
            Check(GateRules.LiftAt(survivor, 0) == 0 && GateRules.LiftAt(survivor, 0.35f) == 0, "nothing lifts while a survivor grabs");
            Check(Near(GateRules.LiftAt(survivor, 1.15f), 0.45f), "a survivor's legs bring the gate to 0.45: " + GateRules.LiftAt(survivor, 1.15f));
            Check(Near(GateRules.LiftAt(survivor, 1.4f), 1), "a survivor has the gate at the top after 1.4 s: " + GateRules.LiftAt(survivor, 1.4f));
            Check(GateRules.LiftAt(monster, 0.25f) == 0 && Near(GateRules.LiftAt(monster, 0.8f), 0.7f), "the monster's legs bring the gate to 0.7");
            Check(Near(GateRules.LiftAt(monster, 1.0f), 1), "the monster has the gate at the top after 1.0 s");
            Check(Near(GateRules.LiftAt(survivor, 1.5f), 1) && Near(GateRules.LiftAt(monster, 1.1f), 1), "the latch's overshoot comes back to the top");
            Check(GateRules.LiftAt(survivor, 1.45f) > 1 && GateRules.LiftAt(survivor, 1.45f) <= 1 + GateRules.LatchOvershoot + 0.0001f, "the gate goes over the top into the latch");
            float last = 0;
            for (float t = 0; t <= survivor.PullEnd; t += 0.01f) { float lift = GateRules.LiftAt(survivor, t); Check(lift >= last - 0.00001f, "a survivor's pull never sinks at " + t); last = lift; }
            last = 0;
            for (float t = 0; t <= monster.PullEnd; t += 0.01f) { float lift = GateRules.LiftAt(monster, t); Check(lift >= last - 0.00001f, "the monster's lift never sinks at " + t); last = lift; }
            Check(GateRules.EyeAt(survivor, 0.1f) == GateRules.CrouchEye && Near(GateRules.EyeAt(survivor, 1.15f), GateRules.StandEye) &&
                Near(GateRules.EyeAt(survivor, 1.5f), GateRules.StandEye), "a survivor's eye is down at the bar while grabbing and standing after the legs");
            Check(GateRules.EyeAt(monster, 0.1f) == GateRules.CrouchEye && Near(GateRules.EyeAt(monster, 0.8f), GateRules.StandEye), "the monster's eye goes the same way");
            Check(Near(GateRules.EyeSpeed(survivor), 0.75f / 0.35f) && Near(GateRules.EyeSpeed(monster), 0.75f / 0.25f), "the eye reaches the bar within the grab");
            for (int k = 1; k <= 10; k++)
            {
                float lift = k / 10f;
                Check(Near(GateRules.LiftAt(survivor, GateRules.TimeAt(survivor, lift)), lift, 0.001f), "a survivor's pull goes on from lift " + lift);
                Check(Near(GateRules.LiftAt(monster, GateRules.TimeAt(monster, lift)), lift, 0.001f), "the monster's lift goes on from lift " + lift);
            }
            Check(GateRules.TimeAt(survivor, 0) == 0, "a gate that is down is grabbed first");

            // A whole lift at the game's physics step.
            int Latch(bool asMonster, out GateMotion gate)
            {
                gate = default;
                var action = gate.Begin(asMonster, out float hold);
                Check(action == GateAction.Lift && hold == 0, "a closed gate is lifted from the start");
                int steps = 1;
                while (!gate.Hold(action, asMonster, ref hold, Step) && steps < 1000) steps++;
                return steps;
            }
            int survivorSteps = Latch(false, out var open);
            Check(survivorSteps == 75, "a survivor latches a gate after 1.5 s: " + survivorSteps + " steps");
            Check(open.Open && open.Lift == 1 && !open.Falling, "a latched gate is open at the top");
            int monsterSteps = Latch(true, out var lifted);
            Check(monsterSteps == 55 && lifted.Open && lifted.Lift == 1, "the monster latches a gate after 1.1 s: " + monsterSteps + " steps");
            open.Tick(0, 1);
            Check(open.Open && open.Lift == 1, "a latched gate stays up");

            // Let go before the latch: it falls by its weight.
            var early = new GateMotion();
            var pull = early.Begin(false, out float held);
            for (int i = 0; i < 45; i++) Check(!early.Hold(pull, false, ref held, Step), "0.9 s do not latch a gate");
            float reached = early.Lift;
            Check(reached > 0.2f && reached < 1, "a survivor has the gate part way up after 0.9 s: " + reached);
            early.LetGo(pull);
            Check(early.Falling && !early.Open, "a gate let go before the latch falls");
            float top = early.Lift; int fall = 0;
            while (early.Falling && fall < 1000) { early.Tick(0, Step); Check(early.Lift <= top + 0.00001f, "a falling gate never rises"); top = early.Lift; fall++; }
            Check(early.Lift == 0 && fall * Step < 1, "it is down in less than a second: " + fall * Step);

            // A falling gate is caught where it is, and the pull goes on from there.
            var caught = new GateMotion { Lift = 0.6f, Falling = true, Speed = 1 };
            var again = caught.Begin(false, out float from);
            Check(again == GateAction.Lift && !caught.Falling && caught.Speed == 0 && from > survivor.Grab, "a falling gate is caught");
            caught.Hold(again, false, ref from, Step);
            Check(caught.Lift >= 0.6f - 0.001f && caught.Lift < 0.7f, "the pull goes on from where the gate is: " + caught.Lift);
            var grabbed = new GateMotion();
            var grab = grabbed.Begin(false, out float grabTime);
            for (int i = 0; i < 10; i++) grabbed.Hold(grab, false, ref grabTime, Step);
            grabbed.LetGo(grab);
            Check(grabbed.Lift == 0 && !grabbed.Falling, "a gate let go while grabbing stays down");

            // The tug.
            var tugged = open;
            var tug = tugged.Begin(false, out float tugTime);
            Check(tug == GateAction.Tug && tugTime == 0, "a survivor tugs an open gate");
            int tugSteps = 1;
            while (!tugged.Hold(tug, false, ref tugTime, Step) && tugSteps < 1000) { Check(tugged.Open && tugged.Lift > 0.97f && tugged.Lift <= 1, "the tug pulls a little against the latch"); tugSteps++; }
            Check(tugSteps == 15 && !tugged.Open && tugged.Falling && tugged.Lift == 1, "the latch is free after 0.3 s: " + tugSteps + " steps");
            var half = open;
            var halfTug = half.Begin(false, out float halfTime);
            for (int i = 0; i < 7; i++) half.Hold(halfTug, false, ref halfTime, Step);
            half.LetGo(halfTug);
            Check(half.Open && half.Lift == 1 && !half.Falling, "a tug let go early leaves the gate latched");
            var guarded = open;
            Check(guarded.Begin(true, out _) == GateAction.None && guarded.Open && guarded.Lift == 1, "the monster cannot pull a gate down");

            // A body in the opening: the gate stays over it and falls on when the opening is free.
            var over = tugged;
            for (int i = 0; i < 100; i++) { over.Tick(0.9f, Step); Check(over.Lift >= 0.9f - 0.00001f, "a gate never comes lower than a body allows"); }
            Check(Near(over.Lift, 0.9f) && over.Falling && over.Speed == 0, "it rests over the body");
            for (int i = 0; i < 100; i++) over.Tick(0, Step);
            Check(over.Lift == 0 && !over.Falling, "it falls on when the opening is free");
            var high = new GateMotion { Lift = 0.5f, Falling = true };
            high.Tick(0.8f, Step);
            Check(high.Lift <= 0.5f, "a body under a gate does not push it up");
            var kept = new GateMotion { Lift = 1, Falling = true };
            for (int i = 0; i < 50; i++) kept.Tick(1.02f, Step);
            Check(kept.Lift == 1 && kept.Falling, "a standing body keeps a freed gate at the top");
            var lifter = kept;
            var on = lifter.Begin(true, out float onTime);
            Check(on == GateAction.Lift && Near(onTime, monster.PullEnd, 0.001f), "a freed gate at the top is latched again from the top");

            Debug.Log("[BPVP-GATE-RULES] PASS checks=" + checks);
        }
    }
}
