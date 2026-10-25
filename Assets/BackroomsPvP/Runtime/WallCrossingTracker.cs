using UnityEngine;

namespace BackroomsPvP
{
    // Server samples only. A small dead band prevents hovering on the room plane from retriggering.
    public struct WallCrossingTracker
    {
        public const float PlaneX = -5, DeadBand = 0.25f;
        private bool initialized, crossedDoor;
        private int side;
        private uint reposition, life;
        private Vector3 previous;

        public bool Observe(Vector3 position, uint repositionEpoch, uint lifeEpoch)
        {
            if (RoomLayout.RoomAt(position) == 0) { this = default; return false; }
            int nextSide = position.x <= PlaneX - DeadBand ? -1 : position.x >= PlaneX + DeadBand ? 1 : 0;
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
                float fraction = (PlaneX - previous.x) / dx;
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
