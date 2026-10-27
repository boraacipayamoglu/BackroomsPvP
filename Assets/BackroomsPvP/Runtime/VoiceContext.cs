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
        public VoiceContext(ulong session,VoiceScope scope,uint stamp)
        { Session=session;Scope=scope;Stamp=stamp; }
        public bool IsValid => Session!=0 && (Scope==VoiceScope.Unavailable || Scope==VoiceScope.Technical ? Stamp==0 :
            (Scope==VoiceScope.Party || Scope==VoiceScope.Round) && (Stamp&1)==0);
        public bool IsUsable => IsValid && Scope!=VoiceScope.Unavailable;
        public bool Equals(VoiceContext other) => Session==other.Session && Scope==other.Scope && Stamp==other.Stamp;
        public override bool Equals(object obj) => obj is VoiceContext other && Equals(other);
        public override int GetHashCode() => Session.GetHashCode() ^ ((int)Scope*397) ^ (int)Stamp;
    }
}
