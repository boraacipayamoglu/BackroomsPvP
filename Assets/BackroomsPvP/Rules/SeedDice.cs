namespace BackroomsPvP
{
    // The dice of a round's deals, from a seed (splitmix64). System.Random may differ between runtimes, and a deal from the
    // same seed must be the same everywhere.
    internal struct SeedDice
    {
        private ulong state;
        public SeedDice(ulong seed) { state = seed; }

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
