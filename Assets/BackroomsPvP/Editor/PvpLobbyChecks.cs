using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class PvpLobbyChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run PvP Lobby Checks")]
        public static void Run()
        {
            int checks = 0;
            var lobby = PvpLobbyState.Empty;
            Require(lobby.Count == 0 && !lobby.TryStart(0, out _), "Empty start"); checks++;
            lobby.Player0 = 0; lobby.Player1 = 7; lobby.Player2 = 19; lobby.Player3 = 12345;
            for (int selected = 0; selected < 4; selected++)
            {
                Require(lobby.TryStart(selected, out var running), "Four-player start");
                Require(running.Monster == lobby.PlayerAt(selected) && running.Round == 1, "Chosen role/generation");
                int monsters = 0, survivors = 0;
                for (int i = 0; i < 4; i++)
                {
                    var role = running.RoleOf(lobby.PlayerAt(i));
                    if (role == VoiceRole.Monster) monsters++; else if (role == VoiceRole.Survivor) survivors++;
                }
                Require(monsters == 1 && survivors == 3 && running.RoleOf(99) == VoiceRole.Unknown &&
                    running.RoleOf(ulong.MaxValue) == VoiceRole.Unknown && !running.TryStart(0, out _), "Role membership/start guard");
                running.Layout = FloorLayouts.NewFloorOne; running.FastMonster = true;
                using var writer = new FastBufferWriter(128, Allocator.Temp);
                writer.WriteNetworkSerializable(running);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.ReadNetworkSerializable(out PvpLobbyState decoded);
                Require(decoded.Equals(running) && decoded.Layout == FloorLayouts.NewFloorOne && decoded.FastMonster, "Snapshot round trip");
                var otherLayout = running; otherLayout.Layout = FloorLayouts.Ventilation;
                Require(!otherLayout.Equals(running), "Layout is part of the snapshot");
                var otherSpeed = running; otherSpeed.FastMonster = false;
                Require(!otherSpeed.Equals(running) && !PvpLobbyState.Empty.FastMonster, "The monster's speed is part of the snapshot, and a new session begins without it");
                checks += 2;
                running.Phase = PvpPhase.Lobby; running.Reason = PvpStopReason.PlayerLeft;
                running.Departed = 19; running.Monster = ulong.MaxValue;
                Require(running.RoleOf(0) == VoiceRole.Unknown && running.TryStart(selected, out var restarted) &&
                    restarted.Round == 2 && restarted.Reason == PvpStopReason.None && restarted.Departed == ulong.MaxValue, "Lobby/restart");
                checks += 5;
            }
            foreach (int invalid in new[] { -1, 4, int.MinValue, int.MaxValue })
            { Require(!lobby.TryStart(invalid, out _), "Invalid selection"); checks++; }
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++)
            {
                var duplicate = lobby;
                if (j == 1) duplicate.Player1 = duplicate.PlayerAt(i);
                else if (j == 2) duplicate.Player2 = duplicate.PlayerAt(i);
                else duplicate.Player3 = duplicate.PlayerAt(i);
                Require(!duplicate.TryStart(0, out _), "Duplicate roster accepted"); checks++;
            }
            for (int count = 3; count >= 1; count--)
            {
                if (count == 3) lobby.Player3 = ulong.MaxValue;
                if (count == 2) lobby.Player2 = ulong.MaxValue;
                if (count == 1) lobby.Player1 = ulong.MaxValue;
                Require(lobby.Count == count && !lobby.TryStart(0, out _), "Incomplete roster accepted"); checks++;
            }
            Debug.Log("[BPVP-LOBBY-CHECKS] PASS checks=" + checks + "; every possible monster index, exact 1+3 roster, membership, bounds, snapshot and restart.");
        }

        private static void Require(bool condition, string reason)
        { if (!condition) throw new InvalidOperationException("PvP lobby checks: " + reason); }
    }
}
