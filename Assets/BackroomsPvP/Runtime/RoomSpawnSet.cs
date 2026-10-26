using UnityEngine;

namespace BackroomsPvP
{
    // Four authored foot positions. Rotation remains the prototype's fixed east-facing heading.
    public sealed class RoomSpawnSet : MonoBehaviour
    {
        public Transform Slot0, Slot1, Slot2, Slot3;
        public Transform Anchor(int slot) => slot == 0 ? Slot0 : slot == 1 ? Slot1 :
            slot == 2 ? Slot2 : slot == 3 ? Slot3 : null;

        public static bool ValidPosition(Vector3 position) => RoomLayout.RoomAt(position) == 1 &&
            position.y >= 0 && position.y <= 0.5f;

        public bool IsValid
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                for (int i = 0; i < LanSession.PlayerLimit; i++)
                {
                    var anchor = Anchor(i);
                    if (anchor == null || !anchor.gameObject.activeInHierarchy ||
                        !anchor.IsChildOf(transform) || anchor == transform || !ValidPosition(anchor.position)) return false;
                    for (int j = 0; j < i; j++)
                    {
                        var delta = anchor.position - Anchor(j).position; delta.y = 0;
                        if (delta.sqrMagnitude < 0.9f * 0.9f) return false;
                    }
                }
                return true;
            }
        }

        public bool TryGetPosition(int slot, out Vector3 position)
        {
            position = default;
            if (slot < 0 || slot >= LanSession.PlayerLimit || !IsValid) return false;
            position = Anchor(slot).position;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            var color = Gizmos.color;
            try
            {
                Gizmos.color = IsValid ? Color.cyan : Color.red;
                for (int i = 0; i < LanSession.PlayerLimit; i++)
                    if (Anchor(i) != null) Gizmos.DrawWireSphere(Anchor(i).position + Vector3.up, 0.35f);
            }
            finally { Gizmos.color = color; }
        }
    }
}
