using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // Preflight captures every player/position before any player state changes. Applied synchronously once.
    internal sealed class RoomResetPlan
    {
        private readonly List<(LanPlayer player, Vector3 feet)> players = new List<(LanPlayer,Vector3)>(4);
        private bool applied;
        private RoomResetPlan() { }
        public static bool TryCreate(LanSession session, NetworkManager manager, out RoomResetPlan plan, PvpLobbyState? startingRoster=null)
        {
            plan = null;
            if (session == null || session.Rooms == null || manager == null || !manager.IsServer ||
                session.GetComponent<NetworkManager>() != manager) return false;
            if(startingRoster.HasValue && (!RoundLifecycleRules.ValidRunningRoster(startingRoster.Value) ||
                manager.ConnectedClients.Count!=4 || session.Rooms.PvpEntries==null || !session.Rooms.PvpEntries.IsValid))return false;
            // A round on an authored layout starts at that layout's entries (FloorLayouts).
            var layout = startingRoster.HasValue ? session.Rooms.LayoutFor(startingRoster.Value.Layout) : null;
            if (startingRoster.HasValue && startingRoster.Value.Layout != FloorLayouts.Base && layout == null) return false;
            var candidate = new RoomResetPlan();
            foreach (var client in manager.ConnectedClients.Values)
            {
                var obj = client.PlayerObject;
                var player = obj != null ? obj.GetComponent<LanPlayer>() : null;
                if (obj == null || !obj.IsSpawned || player == null || !player.IsSpawned || !player.IsServer || player.OwnerClientId != client.ClientId ||
                    !session.TryGetSpawnPosition(client.ClientId,out var feet)) return false;
                // Keep admission-data preflight; PvP reset destinations come from the accepted new roles.
                if(startingRoster.HasValue && !(layout != null ? layout.TryGetEntry(startingRoster.Value,client.ClientId,out feet) :
                    session.Rooms.PvpEntries.TryGetPosition(startingRoster.Value,client.ClientId,out feet)))return false;
                candidate.players.Add((player,feet));
            }
            if (candidate.players.Count == 0) return false;
            plan = candidate; return true;
        }

        public static bool TryCreateForNextFloor(LanSession session, NetworkManager manager, PvpLobbyState next,
            JourneyRoster roster, out RoomResetPlan plan)
        {
            plan = null;
            var entries = session.Rooms.PvpEntries;
            var floor = session.Rooms.LayoutFor(next.Layout);
            if (entries == null || !entries.IsValid || roster == null || !roster.IsOpen ||
                !RoundLifecycleRules.ValidRunningRoster(next)) return false;

            var candidate = new RoomResetPlan();
            for (int i = 0; i < JourneyRoster.Capacity; i++)
            {
                var member = roster.MemberAt(i);
                if (member.Mode != JourneyConnectionMode.RoundPlayer) continue;
                ulong id = member.ConnectionId;
                if (!session.IsPlayerReady(id) || !manager.ConnectedClients.TryGetValue(id, out var client) ||
                    client.PlayerObject == null || !client.PlayerObject.TryGetComponent<LanPlayer>(out var player) ||
                    !player.IsSpawned || !player.IsServer || player.OwnerClientId != id || player.RejoinedSpectator ||
                    !(floor != null ? floor.TryGetEntry(next, id, out var feet) : entries.TryGetPosition(next, id, out feet))) return false;
                if (player.Life.Condition != SurvivorCondition.Eliminated) candidate.players.Add((player, feet));
            }
            if (candidate.players.Count == 0) return false;
            plan = candidate;
            return true;
        }

        public void ApplyPlayers()
        {
            if (applied) throw new System.InvalidOperationException("A reset plan can only be applied once.");
            applied = true;
            foreach (var entry in players)
            {
                entry.player.ResetLifeOnServer();
                entry.player.ResetForRunOnServer(entry.feet);
            }
        }
    }
}
