using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public struct CctvStationState : INetworkSerializable, IEquatable<CctvStationState>
    {
        public ulong Operator;
        public uint Epoch;
        public bool Occupied => Operator != ulong.MaxValue;
        public static CctvStationState Empty => new CctvStationState { Operator = ulong.MaxValue };
        public CctvStationState Change(ulong owner) => new CctvStationState { Operator = owner, Epoch = Epoch + 1 };
        public bool Matches(ulong owner, uint epoch) => Occupied && Operator == owner && Epoch == epoch;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        { s.SerializeValue(ref Operator); s.SerializeValue(ref Epoch); }
        public bool Equals(CctvStationState other) => Operator == other.Operator && Epoch == other.Epoch;
    }
}
