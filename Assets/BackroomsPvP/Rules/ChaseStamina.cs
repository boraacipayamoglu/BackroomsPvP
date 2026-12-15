namespace BackroomsPvP
{
    // A survivor's sprint stamina in seconds, stepped by the host at the physics rate.
    public struct ChaseStamina
    {
        private const float Empty = 0.0001f; // Absorbs float error so a full bar lasts exactly its length in steps.
        public float Seconds;
        public float SinceSprint;
        public bool Exhausted;

        public static ChaseStamina Full(ChaseTuning t) => new ChaseStamina { Seconds = t.StaminaSeconds, SinceSprint = t.StaminaRefillDelay };
        public float Fraction(ChaseTuning t) => t.StaminaSeconds > 0 ? System.Math.Min(1f, Seconds / t.StaminaSeconds) : 0;

        // wantsSprint: Shift is held and the survivor is free, can move and moves forward. Returns whether it sprints this step.
        public bool Step(ChaseTuning t, bool wantsSprint, float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return false;
            if (Seconds <= 0) Exhausted = true;
            if (Exhausted && Seconds >= System.Math.Min(t.StaminaRestartSeconds, t.StaminaSeconds)) Exhausted = false;
            bool sprinting = wantsSprint && !Exhausted && Seconds > 0;
            if (sprinting)
            {
                Seconds -= dt;
                if (Seconds < Empty) Seconds = 0;
                SinceSprint = 0;
            }
            else
            {
                SinceSprint += dt;
                if (SinceSprint >= t.StaminaRefillDelay - Empty)
                    Seconds = System.Math.Min(t.StaminaSeconds, Seconds + dt * t.StaminaSeconds / t.StaminaRefillSeconds);
            }
            return sprinting;
        }
    }
}
