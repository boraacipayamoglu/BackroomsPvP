using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        // Current capability deliberately projects one existing replicated terminal. No extra solved state.
        private NetworkBehaviour progressBehaviour;
        private IPuzzleProgressSource progressPublisher;
        private FloorPuzzleSlots progressSlots;
        private string progressSlotId;
        private bool floorProgressActive;
        public event Action FloorProgressChanged;
        public bool HasValidPuzzleBindings => isActiveAndEnabled && PuzzleSlots != null &&
            PuzzleSlots.TryGetCurrentSource(out var slotId, out var source) && source == Terminal &&
            Exit != null && Exit.isActiveAndEnabled && Exit.Run == this && Exit.Terminal == Terminal &&
            Exit.gameObject.scene == gameObject.scene &&
            (!floorProgressActive || (progressSlots == PuzzleSlots && progressBehaviour == source && progressSlotId == slotId));
        public bool TryGetFloorProgress(out FloorPuzzleProgress progress)
        {
            progress = default;
            return floorProgressActive && IsSpawned && HasValidPuzzleBindings && progressBehaviour != null &&
                progressBehaviour.IsSpawned && progressBehaviour.NetworkManager == NetworkManager && progressPublisher != null &&
                FloorPuzzleProgress.TryCreate(1, progressPublisher.IsSolved ? 1 : 0, out progress);
        }
        // On a floor with the stone puzzle the exit key opens the exit (decisions 130 and 133); elsewhere the code does.
        public bool FloorExitReady => StoneSetShown != null ? StonesOpenExit : TryGetFloorProgress(out var progress) && progress.AllComplete;
        private void InitializeFloorProgression()
        {
            progressSlots = PuzzleSlots;
            if (progressSlots != null) progressSlots.TryGetCurrentSource(out progressSlotId, out progressBehaviour);
            progressPublisher = progressBehaviour as IPuzzleProgressSource;
            floorProgressActive = true;
            if (progressPublisher != null) progressPublisher.SolvedStateChanged += FloorPuzzleChanged;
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
            // Detach the accepted publisher, even if public authoring changed or Unity destroyed its wrapper.
            if (progressPublisher != null) progressPublisher.SolvedStateChanged -= FloorPuzzleChanged;
            progressPublisher = null; progressBehaviour = null;
            progressSlots = null; progressSlotId = null;
            FloorProgressChanged?.Invoke();
        }
    }
}
