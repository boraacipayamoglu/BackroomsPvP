namespace BackroomsPvP
{
    // The hand of whoever carries the stun gun (decision 137), on their own computer. The button brings the gun up, and letting go of it
    // fires as soon as the gun is up, so a short click fires too. E, Esc and everything that takes the hands away lower it without a shot.
    public struct GunPress
    {
        private double since;
        private bool letGo;
        public bool Up { get; private set; }
        public float Seconds(double now) => Up ? (float)(now - since) : 0;

        // Once a frame. began: the button went down in it. down: it is down. may: the hands are free for the gun. lower: E, or the mouse is
        // free again. True: the gun fires now.
        public bool Step(double now, bool began, bool down, bool may, bool lower)
        {
            if (!Up)
            {
                if (began && may && !lower) { Up = true; letGo = !down; since = now; }
                return false;
            }
            if (!may || lower) { Up = false; return false; }
            letGo |= !down;
            if (!letGo || now - since < FindRules.RaiseSeconds) return false;
            Up = false;
            return true;
        }

        public void Clear() => Up = false;
    }
}
