namespace BackroomsPvP
{
    // What a survivor's right hand holds (decision 138). A thing is named by one number: 0 nothing, 1 to 12 the find of that number
    // plus one, 13 the one thing of the puzzle.
    public static class HandRules
    {
        public const byte Empty = 0, Puzzle = FindRules.MaxFinds + 1;
        public const int Loops = 2;                      // places for finds at the belt; the puzzle's thing has one of its own
        public const float HalfChange = 0.15f;           // the hand goes down to the belt, and it takes as long to come up again

        public static byte Of(int find) => find >= 0 && find < FindRules.MaxFinds ? (byte)(find + 1) : Empty;
        public static int FindIn(byte thing) => thing > Empty && thing < Puzzle ? thing - 1 : -1;
    }

    // The mouse wheel: one turn is one step, also for a long swipe on a trackpad, whose moves follow each other without a rest.
    public struct WheelTurn
    {
        private const double Rest = 0.15, Notch = 0.05;  // seconds without a move before a step; between two whole notches of a wheel
        private const float Whole = 0.9f;
        private double last;
        private bool still;

        // Once a frame with what the wheel moved in it. Down is one place to the right (1), up one to the left (-1). A Mac turns the
        // wheel sideways while Shift is down, so the larger direction counts.
        public int Step(double now, float x, float y)
        {
            float moved = System.Math.Abs(x) > System.Math.Abs(y) ? x : y;
            if (moved == 0 || float.IsNaN(moved)) { still = true; return 0; }
            double rest = now - last;
            bool step = rest >= Rest || still && rest >= Notch && System.Math.Abs(moved) >= Whole;
            last = now; still = false;
            return !step ? 0 : moved < 0 ? 1 : -1;
        }
    }

    // Which of the carried things the survivor has chosen. The places are those of the bar: two for finds, then the puzzle's. What is new
    // among them comes into the hand, and what is gone leaves the hand empty at its place.
    public struct HandPick
    {
        private byte first, second;
        private int puzzle;
        public byte Thing { get; private set; }
        public int Place { get; private set; }

        private byte At(int place) => place == 0 ? first : place == 1 ? second : puzzle != 0 ? HandRules.Puzzle : HandRules.Empty;

        // puzzle: 0, or another number for each thing of the puzzle. worn: it is the glasses. They go onto the face, and the hand keeps what it has.
        // True: the hand gets another thing than before.
        public bool Follow(byte first, byte second, int puzzle, bool worn = false)
        {
            if (worn && puzzle != this.puzzle)
            {
                // For the paper in the hand they leave the frame where it is.
                bool changed = Thing == HandRules.Puzzle;
                this.puzzle = puzzle;
                return Follow(first, second, puzzle) || changed;
            }
            int place = puzzle != 0 && puzzle != this.puzzle ? 2 : second != HandRules.Empty && second != this.second ? 1 : first != HandRules.Empty && first != this.first ? 0 : -1;
            this.first = first; this.second = second; this.puzzle = puzzle;
            if (place >= 0) { Place = place; Thing = At(place); return true; }
            if (Thing == HandRules.Empty || Thing == At(Place)) return false;
            Thing = HandRules.Empty;
            return true;
        }

        private int NextPlace(int step)
        {
            for (int i = 1; i <= 3; i++)
            {
                int place = ((Place + step * i) % 3 + 3) % 3;
                if (At(place) != HandRules.Empty && At(place) != Thing) return place;
            }
            return -1;
        }

        // What a turn would bring; empty: there is nothing else.
        public byte Next(int step) { int place = NextPlace(step); return place < 0 ? HandRules.Empty : At(place); }

        public bool Turn(int step)
        {
            int place = step == 0 ? -1 : NextPlace(step);
            if (place < 0) return false;
            Place = place; Thing = At(place);
            return true;
        }
    }

    // The right hand on its way: it goes down with what it held and comes up with the next thing.
    public struct HandMotion
    {
        public byte Thing { get; private set; }
        public float Way { get; private set; }           // 0 at the belt, 1 up

        public void Step(byte wants, float dt)
        {
            float move = dt / HandRules.HalfChange;
            if (Thing != wants)
            {
                if (Way > move) { Way -= move; return; }
                move -= Way; Way = 0; Thing = wants;
            }
            Way = wants == HandRules.Empty ? 0 : System.Math.Min(1, Way + move);
        }

        // The picture jumps to other eyes: nothing is on its way.
        public void Put(byte thing) { Thing = thing; Way = thing == HandRules.Empty ? 0 : 1; }

        // It is up in the hand and can be used.
        public bool Holds(byte thing) => Thing == thing && (thing == HandRules.Empty || Way >= 1);
    }

    // One press of the left mouse button on the computer of the survivor. It is for the thing that is chosen when the button goes down, and it
    // waits until that thing is up in the hand. The wheel ends a press that waits, and it leaves a use alone.
    public struct HandPress
    {
        private bool let, lasts;
        public byte Thing { get; private set; }          // what it is for; empty: there is no press
        public bool Runs { get; private set; }           // the use has begun
        public bool Waits => Thing != HandRules.Empty && !Runs;
        public bool Early { get; private set; }          // in this frame the button went up before the thing was in the hand

        // Once a frame. began: the button went down in it. down: it is down. chosen: the thing in the frame. up: that thing is up in the hand.
        // busy: the hands work, and this press is nothing. click: a short click counts for this thing, and the use goes on after the button is up,
        // until End. True: the use begins now.
        public bool Step(bool began, bool down, byte chosen, bool up, bool busy, bool click)
        {
            Early = false;
            if (Runs)
            {
                if (!down && !lasts) End();
                return false;
            }
            if (began) { End(); if (!busy && HandRules.FindIn(chosen) >= 0) Thing = chosen; }
            if (Thing == HandRules.Empty) return false;
            if (chosen != Thing) { End(); return false; }
            let |= !down;
            if (let && !click) { End(); Early = true; return false; }
            if (!up) return false;
            Runs = true; lasts = click;
            return true;
        }

        // The use is over: done, refused or stopped.
        public void End() { Thing = HandRules.Empty; Runs = let = lasts = false; }
    }
}
