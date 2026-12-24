using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Where one of the fire's papers is. Whether a paper burned or survived comes only after its seconds in the fire: until
    // then no other computer knows.
    public enum PaperPlace : byte { Wall, Hand, Floor, Fire, Burned, Survived }

    // One paper of the fire room. Only what its place needs is sent.
    public struct StonePaper : INetworkSerializable, IEquatable<StonePaper>
    {
        public PaperPlace Place;
        public ulong Carrier;        // in a hand
        public Vector3 At;           // on the floor
        public float Turn;           // on the floor, in degrees
        public double Since;         // put into the fire, by the host's clock

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            var place = Place;
            serializer.SerializeValue(ref place);
            if (serializer.IsReader) this = new StonePaper { Place = place };
            if (place == PaperPlace.Hand) serializer.SerializeValue(ref Carrier);
            else if (place == PaperPlace.Floor) { serializer.SerializeValue(ref At); serializer.SerializeValue(ref Turn); }
            else if (place != PaperPlace.Wall) serializer.SerializeValue(ref Since);
        }

        public readonly bool Equals(StonePaper o) => Place == o.Place && Carrier == o.Carrier && At.Equals(o.At) && Turn == o.Turn && Since == o.Since;
    }

    // The eight papers, by symbol. Fields and no array: a board is copied by value.
    public struct StonePapers : INetworkSerializable, IEquatable<StonePapers>
    {
        private StonePaper p0, p1, p2, p3, p4, p5, p6, p7;

        public StonePaper this[int paper]
        {
            readonly get => paper switch { 0 => p0, 1 => p1, 2 => p2, 3 => p3, 4 => p4, 5 => p5, 6 => p6, 7 => p7, _ => throw new ArgumentOutOfRangeException(nameof(paper)) };
            set
            {
                switch (paper)
                {
                    case 0: p0 = value; break;
                    case 1: p1 = value; break;
                    case 2: p2 = value; break;
                    case 3: p3 = value; break;
                    case 4: p4 = value; break;
                    case 5: p5 = value; break;
                    case 6: p6 = value; break;
                    case 7: p7 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(paper));
                }
            }
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            p0.NetworkSerialize(serializer); p1.NetworkSerialize(serializer); p2.NetworkSerialize(serializer); p3.NetworkSerialize(serializer);
            p4.NetworkSerialize(serializer); p5.NetworkSerialize(serializer); p6.NetworkSerialize(serializer); p7.NetworkSerialize(serializer);
        }

        public readonly bool Equals(StonePapers o) => p0.Equals(o.p0) && p1.Equals(o.p1) && p2.Equals(o.p2) && p3.Equals(o.p3) &&
            p4.Equals(o.p4) && p5.Equals(o.p5) && p6.Equals(o.p6) && p7.Equals(o.p7);
    }
}
