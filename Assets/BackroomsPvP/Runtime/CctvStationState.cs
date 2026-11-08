using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public struct CctvStationState : INetworkSerializable, IEquatable<CctvStationState>
    {
        public ulong Operator;
        public uint Epoch;
        public uint FeedRevision;
        public int Camera;
        public bool Occupied => Operator != ulong.MaxValue;
        public static CctvStationState Empty => new CctvStationState { Operator = ulong.MaxValue, Camera = -1 };
        public CctvStationState Change(ulong owner) => new CctvStationState
        { Operator = owner, Epoch = Epoch + 1, FeedRevision = FeedRevision + 1, Camera = owner == ulong.MaxValue ? -1 : 0 };
        public bool TrySelect(int camera, out CctvStationState next)
        {
            next = this;
            if (!Occupied || camera < 0 || camera >= CctvRules.CameraCount) return false;
            if (next.Camera != camera) next.FeedRevision++;
            next.Camera = camera; return true;
        }
        public bool Matches(ulong owner, uint epoch) => Occupied && Operator == owner && Epoch == epoch;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref Operator); s.SerializeValue(ref Epoch); s.SerializeValue(ref FeedRevision); s.SerializeValue(ref Camera); }
        public bool Equals(CctvStationState other) => Operator == other.Operator && Epoch == other.Epoch &&
            FeedRevision == other.FeedRevision && Camera == other.Camera;
    }
}
