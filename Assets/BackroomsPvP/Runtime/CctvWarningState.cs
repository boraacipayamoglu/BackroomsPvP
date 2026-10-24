using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public struct CctvWarningState : INetworkSerializable, IEquatable<CctvWarningState>
    {
        public const double Duration = 3, Cooldown = 45;
        public int Camera;
        public double ActiveUntil, ReadyAt;
        public uint Count;
        private static bool Valid(double now) => !double.IsNaN(now) && !double.IsInfinity(now) && now >= 0;
        public bool Ready(double now) => Valid(now) && now >= ReadyAt;
        public bool Active(double now) => Valid(now) && Count != 0 && now < ActiveUntil;
        public bool Lit(double now, int camera) => Active(now) && camera == Camera &&
            (int)(Math.Max(0, now - (ActiveUntil - Duration)) * 4) % 2 == 0;
        public bool TryTrigger(double now, int camera, out CctvWarningState next)
        {
            next = this;
            if (!Ready(now) || camera < 0 || camera >= CctvRules.CameraCount) return false;
            next.Camera = camera; next.ActiveUntil = now + Duration; next.ReadyAt = now + Cooldown; next.Count++;
            return true;
        }
        public static Vector3 LampPosition(int camera) => new Vector3(camera == 0 ? -5.4f : camera == 1 ? 4.6f : 5.4f, 2.15f, 2.25f);
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref Camera); s.SerializeValue(ref ActiveUntil); s.SerializeValue(ref ReadyAt); s.SerializeValue(ref Count); }
        public bool Equals(CctvWarningState other) => Camera == other.Camera && ActiveUntil == other.ActiveUntil && ReadyAt == other.ReadyAt && Count == other.Count;
    }
}
