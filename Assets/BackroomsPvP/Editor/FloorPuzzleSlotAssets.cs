using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorPuzzleSlotAssets
    {
        public static void Ensure(RoomTestRun run)
        {
            if (run.PuzzleSlots != null)
            {
                if (!run.PuzzleSlots.TryGetCurrentSource(out _, out var source) || source != run.Terminal)
                    throw new InvalidOperationException("Repair the authored puzzle slots; existing data is preserved.");
                return;
            }
            if (run.Terminal == null || run.GetComponentInChildren<FloorPuzzleSlots>(true) != null)
                throw new InvalidOperationException("Bind the existing puzzle inventory explicitly before migration.");
            var root = new GameObject("Floor puzzle slots"); root.transform.SetParent(run.transform, false);
            var slots = root.AddComponent<FloorPuzzleSlots>(); slots.Owner = run;
            slots.Slots = new[] { new FloorPuzzleSlots.Slot { Id = FloorPuzzleSlots.CodeSlotId, Source = run.Terminal } };
            run.PuzzleSlots = slots;
            if (!slots.TryGetCurrentSource(out _, out _)) throw new InvalidOperationException("Invalid default puzzle slot.");
            EditorUtility.SetDirty(run); EditorUtility.SetDirty(slots);
        }
    }
}
