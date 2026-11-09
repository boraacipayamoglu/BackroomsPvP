using UnityEngine;

namespace BackroomsPvP
{
    // Server samples only. A small dead band prevents hovering on the room plane from retriggering.
    public struct WallCrossingTracker
    {
        public const float DeadBand = 0.25f;
        private bool initialized, crossedDoor;
        private int side;
        private uint reposition, life;
        private Vector3 previous;

        public bool Observe(Vector3 position, uint repositionEpoch, uint lifeEpoch)
        {
            // All samples are in doorway space. A different floor can place the plane outside the original rooms.
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z) ||
                Mathf.Abs(position.z) > RoomLayout.HalfDepth || position.y < -1f || position.y > 4f)
            { this = default; return false; }
            int nextSide = position.x <= -DeadBand ? -1 : position.x >= DeadBand ? 1 : 0;
            if (!initialized || reposition != repositionEpoch || life != lifeEpoch ||
                (position - previous).sqrMagnitude > 0.25f)
            {
                initialized = true; reposition = repositionEpoch; life = lifeEpoch;
                previous = position; side = nextSide; crossedDoor = false;
                return false;
            }
            float dx = position.x - previous.x;
            if (Mathf.Abs(dx) > 0.00001f)
            {
                float fraction = -previous.x / dx;
                if (fraction >= 0 && fraction <= 1)
                {
                    Vector3 atPlane = Vector3.Lerp(previous, position, fraction);
                    crossedDoor = Mathf.Abs(atPlane.z) < RoomLayout.DoorHalfWidth &&
                        atPlane.y >= -0.2f && atPlane.y <= 0.5f;
                }
            }
            previous = position;
            if (nextSide == 0 || nextSide == side) return false;
            bool crossed = side != 0 && crossedDoor;
            side = nextSide; crossedDoor = false;
            return crossed;
        }
    }
}
