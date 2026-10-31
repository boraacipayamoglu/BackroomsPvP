namespace BackroomsPvP
{
    // Immutable completion facts. No Unity, networking, puzzle mechanics or persistent journey state.
    public readonly struct FloorPuzzleProgress
    {
        public int RequiredCount { get; }
        public int SolvedMask { get; }
        private FloorPuzzleProgress(int count, int mask) { RequiredCount = count; SolvedMask = mask; }
        public bool IsValid => RequiredCount >= 1 && RequiredCount <= 3 && (SolvedMask & ~((1 << RequiredCount) - 1)) == 0;
        public int CompletedCount
        {
            get { if (!IsValid) return 0; int count = 0; for (int i = 0; i < RequiredCount; i++) if ((SolvedMask & (1 << i)) != 0) count++; return count; }
        }
        public bool AllComplete => IsValid && CompletedCount == RequiredCount;
        public bool GateUnlocked(int gateNumber) => IsValid && gateNumber >= 1 && gateNumber <= RequiredCount && CompletedCount >= gateNumber;
        public static bool TryCreate(int requiredCount, int solvedMask, out FloorPuzzleProgress progress)
        {
            progress = default;
            if (requiredCount < 1 || requiredCount > 3 || solvedMask < 0 || (solvedMask & ~((1 << requiredCount) - 1)) != 0) return false;
            progress = new FloorPuzzleProgress(requiredCount, solvedMask); return true;
        }
        public bool TryComplete(int puzzleIndex, out FloorPuzzleProgress next)
        {
            next = this;
            if (!IsValid || puzzleIndex < 0 || puzzleIndex >= RequiredCount || (SolvedMask & (1 << puzzleIndex)) != 0) return false;
            next = new FloorPuzzleProgress(RequiredCount, SolvedMask | (1 << puzzleIndex)); return true;
        }
    }
}
