using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Authored source inventory, not completion state. Only the existing code puzzle is supported today.
    public sealed class FloorPuzzleSlots : MonoBehaviour
    {
        public const string CodeSlotId = "symbol-code";
        [Serializable] public sealed class Slot
        {
            public string Id;
            public NetworkBehaviour Source;
        }
        public RoomTestRun Owner;
        public Slot[] Slots;

        public bool TryGetCurrentSource(out string id, out NetworkBehaviour source)
        {
            id = null; source = null;
            if (!isActiveAndEnabled || Owner == null || !Owner.isActiveAndEnabled || Owner.PuzzleSlots != this ||
                transform == Owner.transform || !transform.IsChildOf(Owner.transform) ||
                gameObject.scene != Owner.gameObject.scene || Slots == null || Slots.Length != 1 ||
                Slots[0] == null || !string.Equals(Slots[0].Id, CodeSlotId, StringComparison.Ordinal) ||
                Slots[0].Source == null || !(Slots[0].Source is IPuzzleProgressSource) ||
                !(Slots[0].Source is RoomCodeTerminal) || !Slots[0].Source.isActiveAndEnabled ||
                Slots[0].Source.gameObject.scene != Owner.gameObject.scene) return false;
            id = Slots[0].Id; source = Slots[0].Source; return true;
        }
    }
}
