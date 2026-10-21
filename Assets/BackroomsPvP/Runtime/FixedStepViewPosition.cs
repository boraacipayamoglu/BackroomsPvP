using UnityEngine;

namespace BackroomsPvP
{
    // Presentation only: never write this position back to the authoritative player.
    public sealed class FixedStepViewPosition
    {
        private Vector3 previous, current;
        private bool ready;

        public void Reset(Vector3 position)
        {
            previous = current = position;
            ready = true;
        }

        public void RecordStep(Vector3 before, Vector3 after)
        {
            // External repositioning or a large step must snap, not sweep through the map.
            if (!ready || (before - current).sqrMagnitude > 0.000001f ||
                (after - before).sqrMagnitude > 1f)
            {
                Reset(after);
                return;
            }
            previous = before;
            current = after;
        }

        public Vector3 Sample(Vector3 authoritativePosition, float fraction)
        {
            if (!ready || (authoritativePosition - current).sqrMagnitude > 0.000001f)
                Reset(authoritativePosition);
            return Vector3.Lerp(previous, current, Mathf.Clamp01(fraction));
        }
    }
}
