using System;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // Current capability deliberately projects one existing replicated terminal. No extra solved state.
        private RoomCodeTerminal progressTerminal;
        private FloorPuzzleSlots progressSlots;
        private string progressSlotId;
        private bool floorProgressActive;
        public event Action FloorProgressChanged;
        public bool HasValidPuzzleBindings => isActiveAndEnabled && PuzzleSlots != null &&
            PuzzleSlots.TryGetCurrentSource(out var slotId, out var source) && source == Terminal &&
            Exit != null && Exit.isActiveAndEnabled && Exit.Run == this && Exit.Terminal == Terminal &&
            Exit.gameObject.scene == gameObject.scene &&
            (!floorProgressActive || (progressSlots == PuzzleSlots && progressTerminal == source && progressSlotId == slotId));
        public bool TryGetFloorProgress(out FloorPuzzleProgress progress)
        {
            progress = default;
            return floorProgressActive && IsSpawned && HasValidPuzzleBindings && progressTerminal == Terminal &&
                Terminal.IsSpawned && Terminal.NetworkManager == NetworkManager &&
                FloorPuzzleProgress.TryCreate(1, Terminal.IsSolved ? 1 : 0, out progress);
        }
        public bool FloorExitReady => TryGetFloorProgress(out var progress) && progress.AllComplete;
        private void InitializeFloorProgression()
        {
            progressSlots = PuzzleSlots;
            if (progressSlots != null) progressSlots.TryGetCurrentSource(out progressSlotId, out progressTerminal);
            floorProgressActive = true;
            if (progressTerminal != null) progressTerminal.SolvedStateChanged += FloorPuzzleChanged;
            FloorPuzzleChanged(false);
        }
        private void FloorPuzzleChanged(bool ignored)
        {
            FloorProgressChanged?.Invoke();
            EnsureEscapeStarted(); // Preserve same-event countdown start after the exit view updates.
        }
        private void ClearFloorProgression()
        {
            floorProgressActive = false;
            if (progressTerminal != null) progressTerminal.SolvedStateChanged -= FloorPuzzleChanged;
            progressTerminal = null;
            progressSlots = null; progressSlotId = null;
            FloorProgressChanged?.Invoke();
        }
    }
}
