using System;

namespace BackroomsPvP
{
    // A variant ID enumerates 10 * 9 * 8 distinct symbol-to-digit mappings, without RNG dependencies.
    public static class PuzzleMapping
    {
        public const int Count = 720;
        public const string SymbolText = "SYMBOL SEQUENCE\n\n+    X    =    +\n\nRead left to right.\nAsk Sector B for the digits.";
        public const string WaitingText = "TRANSLATION KEY\n\nHost or join to reveal\nthis test's mapping.\n\nKeep the symbol order.";

        public static string Answer(int id)
        {
            Digits(id, out int plus, out int cross, out int equals);
            return new string(new[] { (char)('0' + plus), (char)('0' + cross), (char)('0' + equals), (char)('0' + plus) });
        }

        public static string TranslationText(int id)
        {
            Digits(id, out int plus, out int cross, out int equals);
            return "TRANSLATION KEY\n\n= means " + equals + "\n+ means " + plus + "\nX means " + cross +
                "\n\nKeep the symbol order.";
        }

        private static void Digits(int id, out int plus, out int cross, out int equals)
        {
            if (id < 0 || id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
            plus = id / 72;
            cross = Remaining((id % 72) / 8, plus, -1);
            equals = Remaining(id % 8, plus, cross);
        }

        private static int Remaining(int index, int excludedA, int excludedB)
        {
            for (int digit = 0; digit < 10; digit++)
                if (digit != excludedA && digit != excludedB && index-- == 0) return digit;
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
