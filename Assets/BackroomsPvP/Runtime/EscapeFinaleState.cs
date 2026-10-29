using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public struct EscapeFinaleState : INetworkSerializable, IEquatable<EscapeFinaleState>
    {
        public const double Duration = 120;
        public double StartedAt, Deadline;
        public uint Epoch;
        private static bool Valid(double time) => !double.IsNaN(time) && !double.IsInfinity(time) && time >= 0;
        public bool Started => Valid(StartedAt) && Valid(Deadline) && Deadline > StartedAt;
        public bool TryStart(double now, out EscapeFinaleState next)
        {
            next = this;
            if (Started || !Valid(now) || !Valid(now + Duration) || now + Duration <= now) return false;
            next.StartedAt = now; next.Deadline = now + Duration; next.Epoch++; return true;
        }
        public double Remaining(double now) => Started && Valid(now) ? Math.Min(Duration, Math.Max(0, Deadline - now)) : 0;
        public bool Lit(double now) => Started && Valid(now) && now >= StartedAt && now <= Deadline &&
            (int)((now - StartedAt) * 2) % 2 == 0;
        public PvpStopReason Outcome(double now, bool open, int survivors, int free, int arrived)
        {
            if (!EscapeRules.ValidCounts(survivors, free, arrived) || Started && !Valid(now)) return PvpStopReason.None;
            // Late arrival cannot turn a timeout into a win. Equality still allows the normal outcome.
            if (Started && now > Deadline) return PvpStopReason.EveryoneDefeated;
            return EscapeRules.Outcome(open, survivors, free, arrived);
        }
        public EscapeFinaleState Reset() => new EscapeFinaleState { Epoch = Epoch + 1 };
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref StartedAt); s.SerializeValue(ref Deadline); s.SerializeValue(ref Epoch); }
        public bool Equals(EscapeFinaleState other) => StartedAt == other.StartedAt && Deadline == other.Deadline && Epoch == other.Epoch;
    }
}
