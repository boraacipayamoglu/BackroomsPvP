using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public struct DefenseState : INetworkSerializable, IEquatable<DefenseState>
    {
        public const double Duration = 8, Cooldown = 20, RepairSeconds = 2;
        public bool Broken;
        public double ActiveUntil, ReadyAt;
        public uint Epoch;
        private static bool Valid(double time) => !double.IsNaN(time) && !double.IsInfinity(time) && time >= 0;
        public bool Active(double now) => Valid(now) && !Broken && now < ActiveUntil;
        public bool Ready(double now) => Valid(now) && !Broken && now >= ReadyAt;
        public bool TryActivate(double now, out DefenseState next)
        {
            next = this;
            if (!Ready(now)) return false;
            next.ActiveUntil = now + Duration; next.ReadyAt = now + Cooldown; next.Epoch++;
            return true;
        }
        public bool TryBreak(out DefenseState next)
        {
            next = this;
            if (Broken) return false;
            next.Broken = true; next.ActiveUntil = 0; next.Epoch++; return true;
        }
        public bool TryRepair(uint epoch, out DefenseState next)
        {
            next = this;
            if (!Broken || epoch != Epoch) return false;
            next.Broken = false; next.ActiveUntil = 0; next.Epoch++; return true;
        }
        public DefenseState Reset() => new DefenseState { Epoch = Epoch + 1 };
        public float Speed(double now, bool insideZone, bool monster) => monster && Active(now) && insideZone ? 0.5f : 1;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref Broken); s.SerializeValue(ref ActiveUntil); s.SerializeValue(ref ReadyAt); s.SerializeValue(ref Epoch); }
        public bool Equals(DefenseState other) => Broken == other.Broken && ActiveUntil == other.ActiveUntil && ReadyAt == other.ReadyAt && Epoch == other.Epoch;
    }
}
