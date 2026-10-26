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
        public static bool TryCreate(LanSession session, NetworkManager manager, out RoomResetPlan plan)
        {
            plan = null;
            if (session == null || session.Rooms == null || manager == null || !manager.IsServer ||
                session.GetComponent<NetworkManager>() != manager) return false;
            var candidate = new RoomResetPlan();
            foreach (var client in manager.ConnectedClients.Values)
            {
                var obj = client.PlayerObject;
                var player = obj != null ? obj.GetComponent<LanPlayer>() : null;
                if (obj == null || !obj.IsSpawned || player == null || !player.IsSpawned || !player.IsServer || player.OwnerClientId != client.ClientId ||
                    !session.TryGetSpawnPosition(client.ClientId,out var feet)) return false;
                candidate.players.Add((player,feet));
            }
            if (candidate.players.Count == 0) return false;
            plan = candidate; return true;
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
