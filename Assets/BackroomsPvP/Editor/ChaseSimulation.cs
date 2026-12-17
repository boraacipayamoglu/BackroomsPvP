using System;

namespace BackroomsPvP.Editor
{
    // A straight-line chase at the game's 50 Hz, as in the chase plan. The survivor runs straight ahead and sprints
    // whenever the stamina rules allow. The monster lunges as soon as the dash reaches even a sprinting survivor: from
    // further away, a sprint that returns during the dash makes it miss. There are no corners, doors, slowing zone, lost sight or human mistakes, and no warning before the dash.
    public static class ChaseSimulation
    {
        public const float Reach = 2f; // LanPlayer.AttackReach
        private const float Dt = 0.02f;
        private const double Limit = 240;

        // Returns when the monster is within reach and able to strike, and how far the survivor ran; null if never.
        public static (double seconds, double metres)? Chase(ChaseTuning t, double lead, bool sprint, bool lunge, double startStamina, double initialStop)
        {
            var lungeTuning = t.Copy(); lungeTuning.LungeWarningSeconds = 0;
            var stamina = ChaseStamina.Full(t);
            stamina.Seconds = (float)Math.Max(0, Math.Min(t.StaminaSeconds, startStamina));
            var dash = ChaseLunge.Fresh();
            double gap = lead, time = 0, metres = 0, stop = initialStop;
            double dashRange = Reach + (t.LungeDashSpeed - t.SprintSpeed) * t.LungeDashSeconds;
            while (time < Limit)
            {
                bool sprinting = stamina.Step(t, sprint, Dt);
                double survivor = ChaseRules.MoveSpeed(t, false, 1, sprinting), monster;
                dash.Advance(lungeTuning, time);
                if (stop > 0) { monster = 0; stop -= Dt; }
                else if (dash.Dashing) monster = t.LungeDashSpeed;
                else if (dash.Stopped(time)) monster = 0;
                else
                {
                    monster = ChaseRules.MoveSpeed(t, true, 1, false);
                    if (lunge && gap > Reach && gap <= dashRange && dash.TryStart(lungeTuning, time)) monster = t.LungeDashSpeed;
                }
                gap += (survivor - monster) * Dt; metres += survivor * Dt; time += Dt;
                if (gap <= Reach && stop <= 0 && !dash.Stopped(time)) return (time, metres);
            }
            return null;
        }
    }
}
