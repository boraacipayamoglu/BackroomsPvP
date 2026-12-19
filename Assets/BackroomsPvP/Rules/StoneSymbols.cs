using System;

namespace BackroomsPvP
{
    // The eight symbols of the stone puzzle as lines in a square from 0 to 1, x to the right and y up. Four pairs look alike
    // (0 and 1, 2 and 3, 4 and 5, 6 and 7), so that players have to describe them.
    public static class StoneSymbols
    {
        private static readonly float[] Triangle = { 0.12f, 0.36f, 0.88f, 0.36f, 0.5f, 0.94f, 0.12f, 0.36f };
        private static readonly float[] Stick = { 0.5f, 0.36f, 0.5f, 0.06f };
        private static readonly float[] Stem = { 0.5f, 0.06f, 0.5f, 0.94f };
        private static readonly float[] Prongs = { 0.16f, 0.94f, 0.16f, 0.4f, 0.84f, 0.4f, 0.84f, 0.94f };

        private static readonly float[][][] All =
        {
            new[] { Triangle, Stick },                                                        // a triangle on a stick
            new[] { Triangle, Stick, new[] { 0.28f, 0.17f, 0.72f, 0.17f } },                  // ... with a line across the stick
            new[] { Spiral(1) },                                                              // a spiral that opens to the right
            new[] { Spiral(-1) },                                                             // ... to the left
            new[] { Lid(1), Lid(-1), new[] { 0.5f, 0.28f, 0.5f, 0.72f } },                    // an eye with one line in it
            new[] { Lid(1), Lid(-1), new[] { 0.38f, 0.3f, 0.38f, 0.7f }, new[] { 0.62f, 0.3f, 0.62f, 0.7f } },   // ... with two
            new[] { Stem, Prongs },                                                           // a fork with three prongs
            new[] { Stem, Prongs, new[] { 0.32f, 0.72f, 0.68f, 0.72f } },                     // ... the middle one crossed
        };

        public static float[][] Lines(int symbol) => All[symbol];

        // Two turns from the middle out; the outer end lies on this side.
        private static float[] Spiral(int side)
        {
            const int points = 41;
            var line = new float[points * 2];
            for (int i = 0; i < points; i++)
            {
                double t = (double)i / (points - 1), angle = t * Math.PI * 4, r = 0.03 + 0.42 * t;
                line[2 * i] = (float)(0.5 + side * r * Math.Cos(angle));
                line[2 * i + 1] = (float)(0.5 + r * Math.Sin(angle));
            }
            return line;
        }

        private static float[] Lid(int side)
        {
            const int points = 13;
            var line = new float[points * 2];
            for (int i = 0; i < points; i++)
            {
                double t = (double)i / (points - 1);
                line[2 * i] = (float)(0.05 + 0.9 * t);
                line[2 * i + 1] = (float)(0.5 + side * 0.32 * Math.Sin(Math.PI * t));
            }
            return line;
        }
    }
}
