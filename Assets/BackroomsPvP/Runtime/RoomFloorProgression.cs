using System;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // Current capability deliberately projects one existing replicated terminal. No extra solved state.
        private RoomCodeTerminal progressTerminal;
        private bool floorProgressActive;
        public event Action FloorProgressChanged;
        public bool HasValidPuzzleBindings => isActiveAndEnabled && Terminal != null && Terminal.isActiveAndEnabled &&
            Exit != null && Exit.isActiveAndEnabled && Exit.Run == this && Exit.Terminal == Terminal &&
            Terminal.gameObject.scene == gameObject.scene && Exit.gameObject.scene == gameObject.scene;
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
            progressTerminal = Terminal; floorProgressActive = true;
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
            FloorProgressChanged?.Invoke();
        }
    }
}
