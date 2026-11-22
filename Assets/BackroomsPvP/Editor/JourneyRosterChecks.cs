using System;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class JourneyRosterChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Journey Roster Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("Journey roster: " + why); }
            ulong[] participants = { 41, 7, 92, 18 }, connections = { 0, 15, 9, 37 };
            void Reject(ulong[] p, ulong[] c, int monster, string why) => Check(!JourneyRoster.TryCreate(p, c, monster, out var bad) && bad == null, why);
            Reject(null, connections, 0, "missing identities"); Reject(participants, null, 0, "missing connections");
            foreach (int length in new[] { 0, 1, 3, 5 })
            { Reject(new ulong[length], connections, 0, "exactly four identities"); Reject(participants, new ulong[length], 0, "exactly four connections"); }
            Reject(participants, connections, -1, "negative monster index"); Reject(participants, connections, 4, "out of range monster");
            for (int i = 0; i < 4; i++)
            {
                foreach (ulong invalid in new[] { 0UL, ulong.MaxValue })
                { var bad = (ulong[])participants.Clone(); bad[i] = invalid; Reject(bad, connections, 0, "invalid participant at " + i); }
                var noConnection = (ulong[])connections.Clone(); noConnection[i] = ulong.MaxValue; Reject(participants, noConnection, 0, "missing original binding");
                for (int j = 0; j < i; j++)
                {
                    var p = (ulong[])participants.Clone(); p[i] = p[j]; Reject(p, connections, 0, "duplicate participant");
                    var c = (ulong[])connections.Clone(); c[i] = c[j]; Reject(participants, c, 0, "duplicate connection");
                }
            }
            for (int monster = 0; monster < 4; monster++)
            {
                Check(JourneyRoster.TryCreate(participants, connections, monster, out var roster) && roster.IsOpen && roster.BoundCount == 4, "accepted roster");
                for (int i = 0; i < 4; i++)
                {
                    var member = roster.MemberAt(i);
                    Check(member.ParticipantId == participants[i] && member.ConnectionId == connections[i] && member.Mode == JourneyConnectionMode.RoundPlayer &&
                        member.OriginalRole == (i == monster ? JourneyRosterRole.Monster : JourneyRosterRole.Survivor), "original fact independent from connection number");
                    Check(roster.TryGetParticipant(participants[i], out var byParticipant) && member.Equals(byParticipant) &&
                        roster.TryGetConnection(connections[i], out var byConnection) && member.Equals(byConnection), "both lookups");
                    Check(!roster.TryRejoinAsSpectator(participants[i], 100), "already-bound member cannot take another connection");
                }
                Check(!roster.TryDisconnect(12345, out var absent) && absent == 0 && roster.BoundCount == 4, "unknown disconnect atomic");
                int survivor = (monster + 1) % 4; var before = roster.MemberAt(survivor);
                Check(roster.TryDisconnect(before.ConnectionId, out ulong departed) && departed == before.ParticipantId && roster.BoundCount == 3, "release original survivor");
                Check(roster.TryGetParticipant(departed, out var missing) && missing.ParticipantId == before.ParticipantId &&
                    missing.OriginalRole == JourneyRosterRole.Survivor && missing.Mode == JourneyConnectionMode.Disconnected && missing.ConnectionId == ulong.MaxValue &&
                    !roster.TryGetConnection(before.ConnectionId, out _), "original facts survive departure");
                Check(before.Mode == JourneyConnectionMode.RoundPlayer && before.ConnectionId == connections[survivor], "returned member value is immutable snapshot");
                Check(!roster.TryRejoinAsSpectator(departed, connections[monster]) && !roster.TryRejoinAsSpectator(departed, ulong.MaxValue) &&
                    !roster.TryRejoinAsSpectator(999, 100) && !roster.TryRejoinAsSpectator(0, 100) && roster.BoundCount == 3, "invalid/unknown/duplicate return no mutation");
                Check(roster.TryRejoinAsSpectator(departed, 100) && roster.TryGetConnection(100, out var returned) &&
                    returned.ParticipantId == departed && returned.OriginalRole == JourneyRosterRole.Survivor && returned.Mode == JourneyConnectionMode.RejoinedSpectator && roster.BoundCount == 4,
                    "return binds only spectator, never original playable role");
                Check(!roster.TryDisconnect(before.ConnectionId, out _) && !roster.TryRejoinAsSpectator(departed, 101) &&
                    roster.TryGetConnection(100, out _), "old disconnect/duplicate return cannot steal current binding");
                Check(roster.TryDisconnect(100, out _) && roster.TryRejoinAsSpectator(departed, 101) &&
                    roster.TryGetConnection(101, out returned) && returned.Mode == JourneyConnectionMode.RejoinedSpectator, "repeated reconnect stays spectator");
                Check(roster.TryDisconnect(connections[monster], out var monsterParticipant) && monsterParticipant == participants[monster] &&
                    !roster.TryRejoinAsSpectator(monsterParticipant, 102), "departed monster cannot restore or inherit survivor mode");
                var retained = roster.MemberAt(survivor); int bound = roster.BoundCount;
                Check(roster.Close() && !roster.IsOpen && !roster.Close(), "close once");
                Check(!roster.TryDisconnect(101, out _) && !roster.TryRejoinAsSpectator(monsterParticipant, 102) &&
                    retained.Equals(roster.MemberAt(survivor)) && roster.BoundCount == bound, "closed snapshot cannot be resumed or mutated");
            }
            var inputP = (ulong[])participants.Clone(); var inputC = (ulong[])connections.Clone();
            Check(JourneyRoster.TryCreate(inputP, inputC, 2, out var independent), "owned storage setup"); inputP[0] = 999; inputC[0] = 999;
            Check(independent.MemberAt(0).ParticipantId == participants[0] && independent.MemberAt(0).ConnectionId == 0, "caller array mutation cannot rewrite roster");
            foreach (int index in new[] { -1, 4 })
            { bool denied = false; try { independent.MemberAt(index); } catch (ArgumentOutOfRangeException) { denied = true; } Check(denied, "invalid lookup index"); }
            Check(!independent.TryGetParticipant(0, out var unknown) && unknown.Mode == JourneyConnectionMode.Disconnected &&
                !independent.TryGetConnection(ulong.MaxValue, out _), "unknown lookups cannot invent host connection zero");
            independent.Close();
            Check(JourneyRoster.TryCreate(participants, connections, 1, out var fresh) && fresh.IsOpen && fresh.MemberAt(1).OriginalRole == JourneyRosterRole.Monster &&
                fresh.MemberAt(0).Mode == JourneyConnectionMode.RoundPlayer && !independent.IsOpen, "explicit new journey has fresh roles/bindings; old snapshot stays closed");
            Debug.Log("[BPVP-JOURNEY-ROSTER-CHECKS] PASS checks=" + checks + "; original facts, connection/mode separation, spectator-only returns, stale/duplicate denial and closed snapshots. No live rejoin admission.");
        }
    }
}
