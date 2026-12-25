namespace BackroomsPvP
{
    public static class ChaseRules
    {
        // Speed before the electrical defense multiplier. Only a survivor moving forward sprints. Any backward input,
        // also diagonal, moves at the backward factor.
        // fast: the host chose the faster monster (decision 137).
        public static float MoveSpeed(ChaseTuning t, bool monster, float forwardAxis, bool sprinting, bool fast = false)
        {
            float speed = monster ? t.MonsterSpeed(fast) : sprinting && forwardAxis > 0 ? t.SprintSpeed : t.SurvivorWalk;
            return forwardAxis < 0 ? speed * t.BackwardFactor : speed;
        }

        // Metres per footstep. A walking survivor and the walking monster sound the same, so the monster's longer stride
        // keeps the same steps per second at its faster walk. A sprint keeps the survivor's stride and so steps faster.
        public static float FootstepStride(ChaseTuning t, bool monster, bool fast = false) =>
            monster ? t.FootstepStride * t.MonsterSpeed(fast) / t.SurvivorWalk : t.FootstepStride;
    }
}
