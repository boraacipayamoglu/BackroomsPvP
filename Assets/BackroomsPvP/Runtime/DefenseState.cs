using System;
using Unity.Netcode;
using UnityEngine;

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
        public static bool Inside(Vector3 feet) => feet.x >= 7.5f && feet.x <= 12.5f &&
            feet.z >= -4.5f && feet.z <= -0.5f && feet.y >= -0.15f && feet.y <= 0.5f;
        public float Speed(double now, Vector3 feet, bool monster) => monster && Active(now) && Inside(feet) ? 0.5f : 1;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref Broken); s.SerializeValue(ref ActiveUntil); s.SerializeValue(ref ReadyAt); s.SerializeValue(ref Epoch); }
        public bool Equals(DefenseState other) => Broken == other.Broken && ActiveUntil == other.ActiveUntil && ReadyAt == other.ReadyAt && Epoch == other.Epoch;
    }
}
