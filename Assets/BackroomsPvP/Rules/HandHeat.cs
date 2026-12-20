using System;

namespace BackroomsPvP
{
    // A hand that goes into the fire: once warms it, twice in a row makes it too hot to go in again for a while. One per survivor,
    // so two survivors can take turns. Times are in seconds of the caller's clock.
    public struct HandHeat
    {
        public const double WarmSeconds = 4, HotSeconds = 4;
        private bool warm;
        private double reachedAt, hotUntil;

        public void Reach(double now)
        {
            if (warm && now - reachedAt < WarmSeconds - 1e-9) { warm = false; hotUntil = now + HotSeconds; return; }
            warm = true; reachedAt = now;
        }

        public double HotLeft(double now) => Math.Max(0, hotUntil - now);
    }
}
