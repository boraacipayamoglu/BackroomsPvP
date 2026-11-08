using UnityEngine;

namespace BackroomsPvP
{
    public sealed class SecurityAccessLayout : MonoBehaviour
    {
        public const int DoorCount = 3;
        public BoxCollider Card;
        public BoxCollider[] Doors;

        public bool HasBindings(RoomTestRun owner)
        {
            if (owner == null || transform.parent != owner.transform || Card == null ||
                !Card.transform.IsChildOf(transform) || Doors == null || Doors.Length != DoorCount) return false;
            for (int i = 0; i < Doors.Length; i++)
            {
                var door = Doors[i];
                if (door == null || door == Card || !door.transform.IsChildOf(transform) || !door.TryGetComponent<Renderer>(out _)) return false;
                for (int j = 0; j < i; j++) if (door == Doors[j]) return false;
            }
            return Card.TryGetComponent<Renderer>(out _);
        }
    }
}
