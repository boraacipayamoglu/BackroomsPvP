namespace BackroomsPvP
{
    public static class ChaseRules
    {
        // Speed before the electrical defense multiplier. Only a survivor moving forward sprints. Any backward input,
        // also diagonal, moves at the backward factor.
        public static float MoveSpeed(ChaseTuning t, bool monster, float forwardAxis, bool sprinting)
        {
            float speed = monster ? t.MonsterWalk : sprinting && forwardAxis > 0 ? t.SprintSpeed : t.SurvivorWalk;
            return forwardAxis < 0 ? speed * t.BackwardFactor : speed;
        }
    }
}
