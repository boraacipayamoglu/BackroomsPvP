using System;

namespace BackroomsPvP
{
    public enum SheetState : byte { Away, OnFloor, Hanging }
    public enum PullResult : byte { Nothing, Stuck, Wrong, Right }

    // The stone place of one game: the hidden pipe, the sheet and the stones. Times are in seconds of the caller's clock.
    public sealed class StoneWallRules
    {
        public const double StuckSeconds = 20;
        private readonly StonePuzzleDeal deal;
        private readonly bool[] holes = new bool[StonePuzzleDeal.Symbols * StonePuzzleDeal.Symbols];
        private double stuckUntil = double.NegativeInfinity;

        public StoneWallRules(StonePuzzleDeal deal) { this.deal = deal ?? throw new ArgumentNullException(nameof(deal)); }

        public bool PipeOut { get; private set; }
        public SheetState Sheet { get; private set; }
        public bool Solved { get; private set; }
        public bool CutThisTime { get; private set; }       // one square is cut before each hanging
        public bool AnyHole { get; private set; }

        private static bool OnSheet(int column, int row) => column >= 0 && column < StonePuzzleDeal.Symbols && row >= 0 && row < StonePuzzleDeal.Symbols;
        private static int Index(int column, int row) => row * StonePuzzleDeal.Symbols + column;

        public bool Search(int place)
        {
            if (place != deal.Place) return false;
            return PipeOut = true;
        }

        public bool LayDown()
        {
            if (!PipeOut || Sheet != SheetState.Away) return false;
            Sheet = SheetState.OnFloor;
            return true;
        }

        public bool IsCut(int column, int row) => OnSheet(column, row) && holes[Index(column, row)];
        public bool CanCut(int column, int row) => Sheet == SheetState.OnFloor && !CutThisTime && OnSheet(column, row) && !holes[Index(column, row)];

        public bool Cut(int column, int row)
        {
            if (!CanCut(column, row)) return false;
            return holes[Index(column, row)] = CutThisTime = AnyHole = true;
        }

        public bool HangUp()
        {
            if (Sheet != SheetState.OnFloor || !AnyHole) return false;
            Sheet = SheetState.Hanging;
            return true;
        }

        public bool TakeDown()
        {
            if (Sheet != SheetState.Hanging || Solved) return false;
            Sheet = SheetState.OnFloor; CutThisTime = false;
            return true;
        }

        public double StuckLeft(double now) => Math.Max(0, stuckUntil - now);

        // Only a stone that shows through a hole in the hanging sheet can be pulled. A wrong one sticks all stones, for everyone.
        public PullResult Pull(int column, int row, double now)
        {
            if (Sheet != SheetState.Hanging || Solved || !IsCut(column, row)) return PullResult.Nothing;
            if (StuckLeft(now) > 1e-9) return PullResult.Stuck;
            if (column == deal.Column && row == deal.Row) { Solved = true; return PullResult.Right; }
            stuckUntil = now + StuckSeconds;
            return PullResult.Wrong;
        }
    }

    // The hand of a survivor who pulled a wrong stone.
    public struct HandCurse
    {
        public const double Seconds = 20;
        private double until;
        private bool started;
        public void Start(double now) { until = now + Seconds; started = true; }
        public double Left(double now) => started ? Math.Max(0, until - now) : 0;
    }
}
