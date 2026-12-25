using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public enum SurvivorCondition : byte { Healthy, Injured, Imprisoned, Eliminated }

    // Server-written atomic snapshot. Epoch invalidates input queued before a life transition.
    public struct SurvivorState : INetworkSerializable, IEquatable<SurvivorState>
    {
        public SurvivorCondition Condition;
        public byte Captures;
        public uint Epoch;
        public double ProtectedUntil;
        public bool IsFree => Condition == SurvivorCondition.Healthy || Condition == SurvivorCondition.Injured;
        public VoiceLifeState VoiceLife => IsFree ? VoiceLifeState.Free :
            Condition == SurvivorCondition.Imprisoned ? VoiceLifeState.Imprisoned : VoiceLifeState.Eliminated;

        public SurvivorState Reset() => new SurvivorState { Epoch = Epoch + 1 };

        public bool Hit(bool seen, double now)
        {
            if (!IsFree || now < ProtectedUntil || double.IsNaN(now) || double.IsInfinity(now)) return false;
            Epoch++;
            if (seen && Condition == SurvivorCondition.Healthy) Condition = SurvivorCondition.Injured;
            else
            {
                Captures++;
                Condition = Captures >= 2 ? SurvivorCondition.Eliminated : SurvivorCondition.Imprisoned;
            }
            return true;
        }

        public bool Rescue(double now)
        {
            if (Condition != SurvivorCondition.Imprisoned || double.IsNaN(now) || double.IsInfinity(now)) return false;
            Condition = SurvivorCondition.Healthy; Epoch++; ProtectedUntil = now + 3;
            return true;
        }

        // A bandage. It is no new life: what the healed player's hands and feet do goes on, so the epoch stays.
        public bool Heal()
        {
            if (Condition != SurvivorCondition.Injured) return false;
            Condition = SurvivorCondition.Healthy;
            return true;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Condition); serializer.SerializeValue(ref Captures);
            serializer.SerializeValue(ref Epoch); serializer.SerializeValue(ref ProtectedUntil);
        }
        public bool Equals(SurvivorState other) => Condition == other.Condition && Captures == other.Captures &&
            Epoch == other.Epoch && ProtectedUntil == other.ProtectedUntil;
    }
}
