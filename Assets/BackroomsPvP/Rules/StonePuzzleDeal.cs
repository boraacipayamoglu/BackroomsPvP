using System;

namespace BackroomsPvP
{
    public enum SymbolColour : byte { White, Red, Blue }

    // What one game of the stone puzzle deals, from a seed (Docs/StonePuzzlePlan.md). Four of the eight symbols survive the fire:
    // the right red one, the right blue one and two false ones, which stay white through the glasses. The other four burn.
    public sealed class StonePuzzleDeal
    {
        public const int Symbols = 8, Places = 5;
        public int Seed { get; private set; }                // the lower 32 bits of what the deal was made from
        public bool RedIsColumns { get; private set; }      // else blue means columns
        public int Column { get; private set; }             // the right square: column 0 on the left ...
        public int Row { get; private set; }                // ... and row 0 at the top
        public int Place { get; private set; }              // which of the five walls
        public int GlassesSpot { get; private set; }
        public int SheetSpot { get; private set; }
        private readonly bool[] survives = new bool[Symbols];
        private readonly SymbolColour[] colour = new SymbolColour[Symbols];
        private int[] columns, rows, wall;

        private StonePuzzleDeal() { }

        // spots: how many places the glasses and the sheet can lie in.
        public static StonePuzzleDeal Create(int seed, int spots) => Create(unchecked((ulong)seed), spots);

        // The game deals from 64 bits. A round shows everyone the strips and where the sheet lies; from a 32-bit seed a
        // changed client could try every seed until those fit, and read the wall and the right square from it.
        public static StonePuzzleDeal Create(ulong seed, int spots)
        {
            if (spots < 2) throw new ArgumentOutOfRangeException(nameof(spots), spots, "The glasses and the sheet need two places.");
            var random = new Dice(seed);
            var deal = new StonePuzzleDeal { Seed = unchecked((int)seed) };
            // The order of the shuffled symbols gives the parts: right red, right blue, two false, two red and two blue that burn.
            int[] part = random.Shuffled(Symbols);
            for (int i = 0; i < Symbols; i++)
            {
                deal.survives[part[i]] = i < 4;
                deal.colour[part[i]] = i == 0 || i == 4 || i == 5 ? SymbolColour.Red : i == 2 || i == 3 ? SymbolColour.White : SymbolColour.Blue;
            }
            deal.RedIsColumns = random.Below(2) == 0;
            deal.columns = random.Shuffled(Symbols); deal.rows = random.Shuffled(Symbols); deal.wall = random.Shuffled(Symbols);
            deal.Column = Array.IndexOf(deal.columns, deal.RedIsColumns ? part[0] : part[1]);
            deal.Row = Array.IndexOf(deal.rows, deal.RedIsColumns ? part[1] : part[0]);
            deal.Place = random.Below(Places);
            deal.GlassesSpot = random.Below(spots);
            deal.SheetSpot = random.Below(spots - 1);
            if (deal.SheetSpot >= deal.GlassesSpot) deal.SheetSpot++;
            return deal;
        }

        public bool Survives(int symbol) => survives[symbol];
        public SymbolColour Colour(int symbol) => colour[symbol];
        public int ColumnSymbol(int column) => columns[column];
        public int RowSymbol(int row) => rows[row];
        public int WallSymbol(int slot) => wall[slot];

        // Its own small generator (splitmix64): System.Random may differ between runtimes, and every player needs the same deal.
        private struct Dice
        {
            private ulong state;
            public Dice(ulong seed) { state = seed; }
            private ulong Next()
            {
                unchecked
                {
                    ulong z = state += 0x9E3779B97F4A7C15UL;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }
            public int Below(int count) => (int)((Next() >> 32) * (ulong)count >> 32);
            public int[] Shuffled(int count)
            {
                var list = new int[count];
                for (int i = 0; i < count; i++) list[i] = i;
                for (int i = count - 1; i > 0; i--) { int j = Below(i + 1); (list[i], list[j]) = (list[j], list[i]); }
                return list;
            }
        }
    }
}
