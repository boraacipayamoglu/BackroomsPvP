using System;

namespace BackroomsPvP
{
    // The chase numbers from decision 097. The saved ChaseSettings asset holds one copy; the host's copy counts.
    [Serializable]
    public sealed class ChaseTuning
    {
        public float SurvivorWalk = 4f, MonsterWalk = 4.8f, BackwardFactor = 0.6f;
        public float FastMonsterWalk = 5f;               // the host's other choice in the lobby (decision 137)
        public float SprintSpeed = 5.5f, StaminaSeconds = 3f, StaminaRefillSeconds = 12f, StaminaRefillDelay = 1f, StaminaRestartSeconds = 1f;
        public float InjuryStopSeconds = 2f;
        public float LungeWarningSeconds = 0.3f, LungeDashSeconds = 0.44f, LungeDashSpeed = 11f, LungeMissStopSeconds = 1.5f, LungeCooldownSeconds = 8f;
        public float FootstepRange = 12f, SprintFootstepRange = 18f, FootstepStride = 1.6f;

        public static ChaseTuning Default() => new ChaseTuning();
        public float MonsterSpeed(bool fast) => fast ? FastMonsterWalk : MonsterWalk;
        public ChaseTuning Copy() => (ChaseTuning)MemberwiseClone();

        private float[] Values => new[] { SurvivorWalk, MonsterWalk, FastMonsterWalk, BackwardFactor, SprintSpeed, StaminaSeconds, StaminaRefillSeconds,
            StaminaRefillDelay, StaminaRestartSeconds, InjuryStopSeconds, LungeWarningSeconds, LungeDashSeconds, LungeDashSpeed,
            LungeMissStopSeconds, LungeCooldownSeconds, FootstepRange, SprintFootstepRange, FootstepStride };

        public bool SameAs(ChaseTuning other)
        {
            if (other == null) return false;
            float[] mine = Values, theirs = other.Values;
            for (int i = 0; i < mine.Length; i++) if (!mine[i].Equals(theirs[i])) return false;
            return true;
        }

        private static bool Usable(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;

        public bool IsValid(out string problem)
        {
            problem = null;
            // Field by field, not through Values: the host checks the numbers every physics step, so this must make no garbage.
            if (!(Usable(SurvivorWalk) && Usable(MonsterWalk) && Usable(FastMonsterWalk) && Usable(BackwardFactor) && Usable(SprintSpeed) && Usable(StaminaSeconds) &&
                  Usable(StaminaRefillSeconds) && Usable(StaminaRefillDelay) && Usable(StaminaRestartSeconds) && Usable(InjuryStopSeconds) &&
                  Usable(LungeWarningSeconds) && Usable(LungeDashSeconds) && Usable(LungeDashSpeed) && Usable(LungeMissStopSeconds) &&
                  Usable(LungeCooldownSeconds) && Usable(FootstepRange) && Usable(SprintFootstepRange) && Usable(FootstepStride)))
            { problem = "every number must be finite and not negative"; return false; }
            if (SurvivorWalk <= 0 || MonsterWalk <= 0 || SprintSpeed <= 0 || LungeDashSpeed <= 0 ||
                Math.Max(Math.Max(SurvivorWalk, FastMonsterWalk), Math.Max(SprintSpeed, LungeDashSpeed)) > 20)
                problem = "speeds must be above 0 and at most 20 m/s";
            else if (FastMonsterWalk < MonsterWalk) problem = "the fast monster must not be slower than the other one";
            else if (BackwardFactor <= 0 || BackwardFactor > 1) problem = "the backward factor must be above 0 and at most 1";
            else if (SprintSpeed <= SurvivorWalk) problem = "a sprint must be faster than walking";
            else if (StaminaSeconds <= 0 || StaminaRefillSeconds <= 0 || LungeDashSeconds <= 0) problem = "stamina, refill and dash times must be above 0";
            else if (StaminaRestartSeconds <= 0 || StaminaRestartSeconds > StaminaSeconds) problem = "the restart amount must be above 0 and at most the full bar";
            else if (Math.Max(Math.Max(StaminaSeconds, StaminaRefillSeconds), Math.Max(StaminaRefillDelay, InjuryStopSeconds)) > 60 ||
                     Math.Max(Math.Max(LungeWarningSeconds, LungeDashSeconds), Math.Max(LungeMissStopSeconds, LungeCooldownSeconds)) > 60)
                problem = "times must be at most 60 s";
            else if (FootstepRange <= 0 || SprintFootstepRange < FootstepRange || SprintFootstepRange > 50) problem = "footstep ranges must be above 0, sprint at least walking, at most 50 m";
            else if (FootstepStride <= 0 || FootstepStride > 5) problem = "the stride must be above 0 and at most 5 m";
            return problem == null;
        }
    }
}
