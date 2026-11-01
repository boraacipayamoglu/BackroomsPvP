using System;

namespace BackroomsPvP
{
    public enum JourneyRosterRole : byte { Unknown, Survivor, Monster }
    // Life (healthy/injured/imprisoned/eliminated) is a separate gameplay fact.
    public enum JourneyConnectionMode : byte { Disconnected, RoundPlayer, RejoinedSpectator }

    public readonly struct JourneyRosterMember
    {
        public ulong ParticipantId { get; }
        public JourneyRosterRole OriginalRole { get; }
        public ulong ConnectionId { get; }
        public JourneyConnectionMode Mode { get; }
        internal JourneyRosterMember(ulong participant, JourneyRosterRole role, ulong connection, JourneyConnectionMode mode)
        { ParticipantId = participant; OriginalRole = role; ConnectionId = connection; Mode = mode; }
    }

    // One accepted four-player journey. Original identities/roles never change; returned members only watch.
    // Host-owned model, not authentication, replication, life state or a gameplay-permission service.
    public sealed class JourneyRoster
    {
        public const int Capacity = 4;
        private readonly JourneyRosterMember[] members = new JourneyRosterMember[Capacity];
        public bool IsOpen { get; private set; } = true;
        // Current bindings while open; retained snapshot at Close. This is NOT the free survivor count.
        public int BoundCount
        {
            get { int count = 0; foreach (var member in members) if (member.Mode != JourneyConnectionMode.Disconnected) count++; return count; }
        }
        private JourneyRoster(ulong[] participants, ulong[] connections, int monsterIndex)
        {
            for (int i = 0; i < Capacity; i++) members[i] = new JourneyRosterMember(participants[i],
                i == monsterIndex ? JourneyRosterRole.Monster : JourneyRosterRole.Survivor, connections[i], JourneyConnectionMode.RoundPlayer);
        }
        public static bool TryCreate(ulong[] participants, ulong[] connections, int monsterIndex, out JourneyRoster roster)
        {
            roster = null;
            if (participants == null || connections == null || participants.Length != Capacity || connections.Length != Capacity ||
                monsterIndex < 0 || monsterIndex >= Capacity) return false;
            for (int i = 0; i < Capacity; i++)
            {
                if (participants[i] == 0 || participants[i] == ulong.MaxValue || connections[i] == ulong.MaxValue) return false;
                for (int j = 0; j < i; j++) if (participants[i] == participants[j] || connections[i] == connections[j]) return false;
            }
            roster = new JourneyRoster(participants, connections, monsterIndex); return true;
        }
        public JourneyRosterMember MemberAt(int index) => index >= 0 && index < Capacity ? members[index] : throw new ArgumentOutOfRangeException(nameof(index));
        public bool TryGetParticipant(ulong participant, out JourneyRosterMember member)
        {
            foreach (var candidate in members) if (candidate.ParticipantId == participant) { member = candidate; return true; }
            member = default; return false;
        }
        public bool TryGetConnection(ulong connection, out JourneyRosterMember member)
        {
            foreach (var candidate in members)
                if (candidate.Mode != JourneyConnectionMode.Disconnected && candidate.ConnectionId == connection) { member = candidate; return true; }
            member = default; return false;
        }
        public bool TryDisconnect(ulong connection, out ulong participant)
        {
            participant = 0;
            if (!IsOpen) return false;
            for (int i = 0; i < Capacity; i++)
            {
                var current = members[i];
                if (current.Mode == JourneyConnectionMode.Disconnected || current.ConnectionId != connection) continue;
                participant = current.ParticipantId;
                members[i] = new JourneyRosterMember(participant, current.OriginalRole, ulong.MaxValue, JourneyConnectionMode.Disconnected);
                return true;
            }
            return false;
        }
        // Future admission primitive only. The runtime does not call this until rejoin permissions exist.
        public bool TryRejoinAsSpectator(ulong participant, ulong connection)
        {
            if (!IsOpen || connection == ulong.MaxValue || TryGetConnection(connection, out _)) return false;
            for (int i = 0; i < Capacity; i++)
            {
                var current = members[i];
                if (current.ParticipantId != participant || current.OriginalRole != JourneyRosterRole.Survivor ||
                    current.Mode != JourneyConnectionMode.Disconnected) continue;
                members[i] = new JourneyRosterMember(participant, current.OriginalRole, connection, JourneyConnectionMode.RejoinedSpectator);
                return true;
            }
            return false;
        }
        public bool Close() { if (!IsOpen) return false; IsOpen = false; return true; }
    }
}
