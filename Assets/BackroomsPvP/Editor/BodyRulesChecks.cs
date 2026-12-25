using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Rule checks for a survivor's body on the new Floor 1 (BodyRules, decision 136): its heights, its eye and its speed when
    // crouched. The four-player test on the new Floor 1 checks the same rules with real players.
    public static class BodyRulesChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Body Rule Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool value, string name) { if (!value) throw new InvalidOperationException("Body: " + name); checks++; }
            bool Near(float a, float b, float tolerance = 0.0001f) => Mathf.Abs(a - b) <= tolerance;
            var tuning = ChaseTuning.Default();

            // The body follows its eye between the two heights and never leaves them.
            Check(Near(BodyRules.HeightAt(BodyRules.StandEye), 2.0f) && Near(BodyRules.HeightAt(BodyRules.CrouchEye), 1.1f), "a standing body is 2.0 m high and a crouched one 1.1 m");
            Check(Near(BodyRules.HeightAt(3), 2.0f) && Near(BodyRules.HeightAt(0), 1.1f), "no eye makes a body higher or lower than that");
            float last = 0;
            for (float eye = 0.8f; eye <= 1.75f; eye += 0.05f) { float height = BodyRules.HeightAt(eye); Check(height >= last && height > eye, "the body of an eye at " + eye + " is " + height + " m high"); last = height; }
            Check(Near((BodyRules.StandEye - BodyRules.CrouchEye) / BodyRules.EyeSpeed, 0.15f), "the picture's eye is down after 0.15 s");

            // Speeds: 2.0 m/s, backwards slower as at a walk. Slower than every other way of moving, and a monster is faster.
            Check(Near(BodyRules.CrouchedSpeed(1, tuning.BackwardFactor), 2.0f) && Near(BodyRules.CrouchedSpeed(0, tuning.BackwardFactor), 2.0f), "a crouched survivor moves at 2.0 m/s");
            Check(Near(BodyRules.CrouchedSpeed(-1, tuning.BackwardFactor), 1.2f), "backwards at 1.2 m/s");
            foreach (float axis in new[] { -1f, 0f, 1f })
                Check(BodyRules.CrouchedSpeed(axis, tuning.BackwardFactor) < ChaseRules.MoveSpeed(tuning, false, axis, false) && BodyRules.CrouchedSpeed(axis, tuning.BackwardFactor) < ChaseRules.MoveSpeed(tuning, true, axis, false), "a crouched survivor is slower than a walking one and the monster");
            Check(BodyRules.CrouchStepsHeard == 6 && BodyRules.CrouchStepsHeard < tuning.FootstepRange, "crouched steps are heard within " + BodyRules.CrouchStepsHeard + " m");

            // A jump: 1.0 m up, whatever the time of a step, and back down after 0.63 s. Onto things of 1.0 m, not onto things of 1.1 m.
            foreach (float dt in new[] { 0.005f, 0.02f, 0.05f })
            {
                float speed = BodyRules.JumpSpeed, high = 0, top = 0, seconds = 0;
                for (int step = 0; step < 400 && (step == 0 || high > 0); step++) { float before = speed; speed -= BodyRules.Gravity * dt; high += (before + speed) / 2 * dt; top = Mathf.Max(top, high); seconds += dt; }
                Check(Near(top, 1.0f, 0.007f) && Near(seconds, BodyRules.AirSeconds(0), dt), "with steps of " + dt + " s a jump goes " + top + " m up and lasts " + seconds + " s");
            }
            Check(Near(BodyRules.AirSeconds(0), 0.632f, 0.001f) && Near(BodyRules.AirSeconds(0.8f), 0.458f, 0.001f) && Near(BodyRules.AirSeconds(1), 0.316f, 0.001f), "a jump lasts 0.63 s, and 0.46 s up onto a desk of 0.8 m");
            Check(BodyRules.AirSeconds(1.0f) > 0 && BodyRules.AirSeconds(1.1f) == 0, "nobody jumps onto something of 1.1 m");
            Check(Near(tuning.SprintSpeed * BodyRules.AirSeconds(0), 3.48f, 0.01f) && Near(tuning.SurvivorWalk * BodyRules.AirSeconds(0), 2.53f, 0.01f), "a jump goes 3.5 m far out of a sprint and 2.5 m out of a walk");
            // A press at the top of a jump is no second one. A step down is no jump, and a jump always lands with a sound.
            Check(BodyRules.JumpWishSeconds > 0 && BodyRules.JumpWishSeconds < BodyRules.AirSeconds(0) / 2, "a press counts for " + BodyRules.JumpWishSeconds + " s, less than the way down from the top");
            Check(BodyRules.OffGroundSeconds < BodyRules.LandingSeconds && BodyRules.LandingSeconds < BodyRules.AirSeconds(0) / 2, "a landing sounds after " + BodyRules.LandingSeconds + " s in the air");
            Check(BodyRules.StepOffset < 0.5f && BodyRules.StandEye + BodyRules.JumpApex > 2.5f && BodyRules.Gravity == 20, "a jumping survivor looks over things of 2.5 m");

            Debug.Log("[BPVP-BODY-RULES] PASS checks=" + checks);
        }
    }
}
