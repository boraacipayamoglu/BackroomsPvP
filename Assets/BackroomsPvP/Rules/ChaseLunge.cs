namespace BackroomsPvP
{
    public enum LungePhase : byte { Ready, Warning, Dash, Recover }

    // The monster's lunge, in host time: a warning, a straight dash, then a hit or a miss. The cooldown counts from
    // the end of the lunge. A miss also stops the monster.
    public struct ChaseLunge
    {
        public LungePhase Phase;
        public double PhaseEndsAt, ReadyAt;

        public static ChaseLunge Fresh() => new ChaseLunge();
        public bool Dashing => Phase == LungePhase.Dash;
        public bool Busy => Phase != LungePhase.Ready;
        public bool Stopped(double now) => Phase == LungePhase.Recover && !Reached(now, PhaseEndsAt);
        // Saved times are floats; 0.3f is 0.30000001. Round to the microsecond so phases end at the authored time.
        private static double Seconds(float value) => System.Math.Round((double)value, 6);
        // A time within a nanosecond of a phase end has reached it; sums such as 10.3 + 0.4 land a hair past 10.7.
        private static bool Reached(double now, double at) => now >= at - 1e-9;
        private static bool Valid(double time) => !double.IsNaN(time) && !double.IsInfinity(time) && time >= 0;

        public bool TryStart(ChaseTuning t, double now)
        {
            if (!Valid(now) || Phase != LungePhase.Ready || !Reached(now, ReadyAt)) return false;
            if (t.LungeWarningSeconds > 0) { Phase = LungePhase.Warning; PhaseEndsAt = now + Seconds(t.LungeWarningSeconds); }
            else { Phase = LungePhase.Dash; PhaseEndsAt = now + Seconds(t.LungeDashSeconds); }
            return true;
        }

        // Moves on through every phase whose time has ended, each from its own scheduled end.
        public void Advance(ChaseTuning t, double now)
        {
            if (!Valid(now)) return;
            if (Phase == LungePhase.Warning && Reached(now, PhaseEndsAt)) { Phase = LungePhase.Dash; PhaseEndsAt += Seconds(t.LungeDashSeconds); }
            if (Phase == LungePhase.Dash && Reached(now, PhaseEndsAt)) EndWithMiss(t, PhaseEndsAt);
            if (Phase == LungePhase.Recover && Reached(now, PhaseEndsAt)) Phase = LungePhase.Ready;
        }

        // Something stops the monster in the middle of a lunge (the stun gun, decision 137): the warning or the dash ends here, and the
        // cooldown begins.
        public bool Break(ChaseTuning t, double now)
        {
            if (Phase != LungePhase.Warning && Phase != LungePhase.Dash || !Valid(now)) return false;
            Phase = LungePhase.Ready; ReadyAt = now + Seconds(t.LungeCooldownSeconds);
            return true;
        }

        public void EndWithHit(ChaseTuning t, double now)
        {
            if (Phase != LungePhase.Dash || !Valid(now)) return;
            Phase = LungePhase.Ready; ReadyAt = now + Seconds(t.LungeCooldownSeconds);
        }

        public void EndWithMiss(ChaseTuning t, double now)
        {
            if (Phase != LungePhase.Dash || !Valid(now)) return;
            Phase = LungePhase.Recover; PhaseEndsAt = now + Seconds(t.LungeMissStopSeconds); ReadyAt = now + Seconds(t.LungeCooldownSeconds);
        }
    }
}
