using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public struct ShiftingWallState : INetworkSerializable, IEquatable<ShiftingWallState>
    {
        public byte Layout;
        public bool Pending;
        public uint Epoch;
        public double AutoReadyAt;
        public const double AutoCooldownSeconds = 5;
        public static readonly Vector3 Size = new Vector3(0.3f, 2.5f, 1.5f);
        // Union of both poses, with a small clearance margin. Touching also counts as occupied.
        public static Bounds SweptBounds => new Bounds(new Vector3(-5, 1.25f, 0), new Vector3(0.5f, 2.7f, 3.2f));
        public static Vector3 Position(byte layout) => new Vector3(-5, 1.25f, layout == 1 ? 0.75f : -0.75f);
        public static float PassageCenter(byte layout) => layout == 1 ? -0.75f : 0.75f;
        public bool TryQueue(out ShiftingWallState next)
        {
            next = this;
            if (Layout > 1 || Pending) return false;
            next.Pending = true; next.Epoch++; return true;
        }
        public bool TryQueueAutomatic(double now, out ShiftingWallState next)
        {
            next = this;
            return !double.IsNaN(now) && !double.IsInfinity(now) && now >= AutoReadyAt && TryQueue(out next);
        }
        public bool TryApply(bool occupied, double now, out ShiftingWallState next)
        {
            next = this;
            if (Layout > 1 || !Pending || occupied || double.IsNaN(now) || double.IsInfinity(now)) return false;
            next.Layout = (byte)(1 - Layout); next.Pending = false; next.Epoch++;
            next.AutoReadyAt = now + AutoCooldownSeconds; return true;
        }
        public ShiftingWallState Cancel() => new ShiftingWallState { Layout = Layout, Epoch = Epoch + 1, AutoReadyAt = AutoReadyAt };
        public ShiftingWallState Reset() => new ShiftingWallState { Epoch = Epoch + 1 };
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
            { s.SerializeValue(ref Layout); s.SerializeValue(ref Pending); s.SerializeValue(ref Epoch); s.SerializeValue(ref AutoReadyAt); }
        public bool Equals(ShiftingWallState other) => Layout == other.Layout && Pending == other.Pending && Epoch == other.Epoch && AutoReadyAt == other.AutoReadyAt;
    }
}
