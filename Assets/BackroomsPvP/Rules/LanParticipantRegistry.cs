using System;
using System.Collections.Generic;

namespace BackroomsPvP
{
    // Anonymous LAN prototype claims, not account authentication. IDs are scoped to one hosting session.
    public sealed class LanParticipantRegistry
    {
        public const int MaximumActive = 4, MaximumRemembered = 64;
        private readonly Dictionary<Guid, ulong> remembered = new Dictionary<Guid, ulong>();
        private readonly Dictionary<Guid, ulong> activeProfiles = new Dictionary<Guid, ulong>();
        private readonly Dictionary<ulong, Guid> connections = new Dictionary<ulong, Guid>();
        public int ActiveCount => connections.Count;
        public int RememberedCount => remembered.Count;

        public bool TryBind(Guid profile, ulong connection, out ulong participant, out bool returning)
        {
            participant = 0; returning = false;
            if (profile == Guid.Empty || connection == ulong.MaxValue || connections.ContainsKey(connection) ||
                activeProfiles.ContainsKey(profile) || ActiveCount >= MaximumActive) return false;
            bool known = remembered.TryGetValue(profile, out ulong id);
            if (!known && RememberedCount >= MaximumRemembered) return false;
            if (!known) { id = (ulong)RememberedCount + 1; remembered.Add(profile, id); }
            connections.Add(connection, profile); activeProfiles.Add(profile, connection);
            participant = id; returning = known; return true;
        }
        public bool TryGetParticipant(ulong connection, out ulong participant)
        {
            participant = 0;
            return connections.TryGetValue(connection, out var profile) && remembered.TryGetValue(profile, out participant);
        }
        public bool TryGetRememberedParticipant(Guid profile, out ulong participant) => remembered.TryGetValue(profile, out participant);
        public bool Release(ulong connection)
        {
            if (!connections.TryGetValue(connection, out var profile)) return false;
            connections.Remove(connection); activeProfiles.Remove(profile); return true;
        }
        public void Clear() { remembered.Clear(); activeProfiles.Clear(); connections.Clear(); }
    }
}
