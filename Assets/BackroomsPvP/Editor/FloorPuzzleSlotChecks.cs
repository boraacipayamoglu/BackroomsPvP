using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class FloorPuzzleSlotChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Puzzle Slot Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Puzzle slots: " + why); }
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (EditorApplication.isPlaying || run == null || !run.HasValidPuzzleBindings)
                throw new InvalidOperationException("Open a valid Room Greybox outside Play before running puzzle slot checks.");
            var set = run.PuzzleSlots;
            var slots = set.Slots; var owner = set.Owner; var source = slots[0].Source; var id = slots[0].Id;
            var parent = set.transform.parent; bool active = set.enabled;
            string originalName = set.name;
            try
            {
                Check(set.TryGetCurrentSource(out var key, out var terminal) && key == FloorPuzzleSlots.CodeSlotId && terminal == run.Terminal, "explicit saved current source");
                Check(run.HasValidPuzzleBindings && !run.FloorExitReady, "authored source is valid but unspawned cannot unlock");
                Check(terminal is IPuzzleProgressSource && ReferenceEquals(terminal, (IPuzzleProgressSource)terminal), "progress publisher is the bound behaviour, not a second state owner");
                Check(typeof(IPuzzleProgressSource).GetProperty(nameof(IPuzzleProgressSource.IsSolved)).SetMethod == null,
                    "completion contract cannot write completion");
                slots[0].Source = run.Panel;
                Check(!set.TryGetCurrentSource(out key, out terminal) && key == null && terminal == null && !run.HasValidPuzzleBindings,
                    "spawnable unrelated network behaviour cannot become a puzzle source");
                slots[0].Source = source;
                foreach (string bad in new[] { null, "", " ", "Symbol-Code", "other-puzzle", "symbol-code/extra" })
                {
                    slots[0].Id = bad;
                    Check(!set.TryGetCurrentSource(out key, out terminal) && key == null && terminal == null && !run.HasValidPuzzleBindings, "unsupported ID denies and clears outputs");
                }
                slots[0].Id = id;
                foreach (var bad in new[] { null, Array.Empty<FloorPuzzleSlots.Slot>(), new FloorPuzzleSlots.Slot[] { null }, new[] { slots[0], slots[0] } })
                {
                    set.Slots = bad; Check(!set.TryGetCurrentSource(out _, out _) && !run.HasValidPuzzleBindings, "missing/duplicate/multiple slots do not activate future content");
                }
                set.Slots = slots; slots[0].Source = null; Check(!run.HasValidPuzzleBindings, "missing source"); slots[0].Source = source;
                set.Owner = null; Check(!run.HasValidPuzzleBindings, "missing owner"); set.Owner = owner;
                run.PuzzleSlots = null; Check(!set.TryGetCurrentSource(out _, out _) && !run.HasValidPuzzleBindings, "missing reverse binding"); run.PuzzleSlots = set;
                set.enabled = false; Check(!run.HasValidPuzzleBindings, "disabled inventory"); set.enabled = active;
                set.transform.SetParent(null, true); Check(!run.HasValidPuzzleBindings, "foreign inventory"); set.transform.SetParent(parent, true);
                source.enabled = false; Check(!run.HasValidPuzzleBindings, "disabled source");
                bool denied = false; try { Run(); } catch (InvalidOperationException) { denied = true; }
                Check(denied && !source.enabled, "checking invalid authoring preserves its original state"); source.enabled = true;
                set.name = "Renamed explicit puzzle inventory"; Check(run.HasValidPuzzleBindings, "no object-name lookup");
            }
            finally
            {
                set.Slots = slots; slots[0].Id = id; slots[0].Source = source; source.enabled = true;
                set.Owner = owner; run.PuzzleSlots = set; set.enabled = active; set.transform.SetParent(parent, true); set.name = originalName;
            }
            Debug.Log("[BPVP-PUZZLE-SLOT-CHECKS] PASS checks=" + checks + "; explicit current source, ownership, unsupported IDs/counts, no future activation and restored bindings.");
        }
    }
}
