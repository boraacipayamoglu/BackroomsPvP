using System;

namespace BackroomsPvP
{
    public enum PaperState : byte { Waiting, Burning, Burned, Survived }

    // The fire of one game: eight papers, one at a time. Four burn and four survive, as the deal says. Times are in seconds of the
    // caller's clock.
    public sealed class FireRules
    {
        public const double BurnSeconds = 3;
        private readonly StonePuzzleDeal deal;
        private readonly double[] putAt = new double[StonePuzzleDeal.Symbols];

        public FireRules(StonePuzzleDeal deal)
        {
            this.deal = deal ?? throw new ArgumentNullException(nameof(deal));
            for (int i = 0; i < putAt.Length; i++) putAt[i] = double.NaN;
        }

        public bool Put(int symbol, double now)
        {
            if (symbol < 0 || symbol >= putAt.Length || State(symbol, now) != PaperState.Waiting || Busy(now)) return false;
            putAt[symbol] = now;
            return true;
        }

        public bool Busy(double now)
        {
            for (int i = 0; i < putAt.Length; i++) if (State(i, now) == PaperState.Burning) return true;
            return false;
        }

        // How long ago this paper was put on the fire; below 0 when it was not.
        public double Since(int symbol, double now) => double.IsNaN(putAt[symbol]) ? -1 : now - putAt[symbol];

        public PaperState State(int symbol, double now) => double.IsNaN(putAt[symbol]) ? PaperState.Waiting :
            now - putAt[symbol] < BurnSeconds - 1e-9 ? PaperState.Burning : deal.Survives(symbol) ? PaperState.Survived : PaperState.Burned;
    }
}
