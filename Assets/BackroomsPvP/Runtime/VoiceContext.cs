using System;

namespace BackroomsPvP
{
    public enum VoiceScope : byte { Unavailable, Technical, Party, Round }

    // Session identity and gameplay generation are separate from participant profile revisions.
    public readonly struct VoiceContext : IEquatable<VoiceContext>
    {
        public readonly ulong Session;
        public readonly VoiceScope Scope;
        public readonly uint Stamp;
        public readonly ulong Topology;
        public VoiceContext(ulong session,VoiceScope scope,uint stamp,ulong topology=0)
        { Session=session;Scope=scope;Stamp=stamp;Topology=topology; }
        public bool IsValid => Session!=0 && (Scope==VoiceScope.Round || Topology==0) &&
            (Scope==VoiceScope.Unavailable || Scope==VoiceScope.Technical ? Stamp==0 :
            (Scope==VoiceScope.Party || Scope==VoiceScope.Round) && (Stamp&1)==0);
        public bool IsUsable => IsValid && Scope!=VoiceScope.Unavailable && (Scope!=VoiceScope.Round || Topology!=0);
        public bool Equals(VoiceContext other) => Session==other.Session && Scope==other.Scope && Stamp==other.Stamp && Topology==other.Topology;
        public override bool Equals(object obj) => obj is VoiceContext other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Session, Scope, Stamp, Topology);
    }
}
