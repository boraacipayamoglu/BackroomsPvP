namespace BackroomsPvP
{
    // The mouse button that uses a find. Only a press with the captured mouse counts, and only while it is down: the click that
    // captures the mouse uses nothing, however long it is held.
    public struct UsePress
    {
        private bool held;

        // Once a frame. captured: the mouse was captured before this frame. pressed: the button went down in it. down: it is down at the end
        // of it. A click that goes down and up within one frame counts for that frame.
        public bool Step(bool captured, bool pressed, bool down)
        {
            bool now = captured && (pressed || held && down);
            held = now && down;
            return now;
        }
        public void Clear() => held = false;
    }
}
