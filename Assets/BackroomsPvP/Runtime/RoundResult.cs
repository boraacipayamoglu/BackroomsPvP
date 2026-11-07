using System;
using Unity.Collections;
using Unity.Netcode;

namespace BackroomsPvP
{
    // A value snapshot with a read-only public API; later lobby edits cannot alter its participants/roles.
    public struct RoundResult : INetworkSerializable, IEquatable<RoundResult>
    {
        private PvpLobbyState original;
        private PvpStopReason reason;
        private ulong departed;
        private uint stamp;
        private int puzzleId;
        private FixedString128Bytes protocol;
        private FixedString64Bytes content;
        public bool HasResult => reason != PvpStopReason.None;
        public PvpStopReason Reason => reason;
        public uint Round => original.Round;
        public int Floor => original.Floor;
        public uint RunStamp => stamp;
        public ulong Departed => HasResult ? departed : ulong.MaxValue;
        public ulong Monster => HasResult ? original.Monster : ulong.MaxValue;
        public int Count => HasResult ? original.Count : 0;
        public int PuzzleId => HasResult ? puzzleId : -1;
        public FixedString128Bytes Protocol => protocol;
        public FixedString64Bytes Content => content;
        public ulong PlayerAt(int index) => HasResult ? original.PlayerAt(index) : ulong.MaxValue;
        public VoiceRole RoleOf(ulong id) => HasResult ? original.RoleOf(id) : VoiceRole.Unknown;

        public static bool TryCreate(PvpLobbyState running, uint runStamp, PvpStopReason stop, ulong left,
            int puzzle, FixedString128Bytes protocolId, FixedString64Bytes contentId, out RoundResult result)
        {
            result = default;
            if (!RoundLifecycleRules.TryStop(running,runStamp,stop,left,out _,out _) ||
                puzzle < -1 || puzzle >= PuzzleMapping.Count || protocolId.Length == 0 || contentId.Length == 0) return false;
            result = new RoundResult { original = running, stamp = runStamp, reason = stop, departed = left,
                puzzleId = puzzle, protocol = protocolId, content = contentId };
            return true;
        }
        public bool Equals(RoundResult other) => original.Equals(other.original) && reason == other.reason && departed == other.departed &&
            stamp == other.stamp && puzzleId == other.puzzleId && protocol.Equals(other.protocol) && content.Equals(other.content);
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref original); s.SerializeValue(ref reason); s.SerializeValue(ref departed); s.SerializeValue(ref stamp);
            s.SerializeValue(ref puzzleId); s.SerializeValue(ref protocol); s.SerializeValue(ref content);
        }
    }
}
