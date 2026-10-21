using UnityEngine;

namespace BackroomsPvP
{
    // Fixed prototype geometry in world coordinates. Feet crossing a doorway plane
    // enter the next room; acoustic areas deliberately match rooms for this slice.
    public sealed class RoomLayout : MonoBehaviour
    {
        public const float RoomWidth = 10f, HalfDepth = 5f, DoorHalfWidth = 1.5f;

        public static int RoomAt(Vector3 position)
        {
            if (!Finite(position.x) || !Finite(position.y) || !Finite(position.z) ||
                position.x < -15 || position.x > 15 || position.z < -HalfDepth ||
                position.z > HalfDepth || position.y < -1 || position.y > 4) return 0;
            return position.x < -5 ? 1 : position.x < 5 ? 2 : 3;
        }

        public static int AreaForRoom(int room) => room >= 1 && room <= 3 ? room : -1;

        public static Vector3 SpawnPosition(int slot)
        {
            return new Vector3(slot % 2 == 0 ? -12 : -9, 0.1f, slot < 2 ? -2 : 2);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
