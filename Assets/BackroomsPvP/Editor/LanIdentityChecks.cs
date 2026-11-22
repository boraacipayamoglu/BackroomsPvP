using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class LanIdentityChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run LAN Identity Checks")]
        public static void Run()
        {
            int checks = 0;
            void Check(bool ok, string why) { checks++; if (!ok) throw new InvalidOperationException("LAN identity: " + why); }
            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            string protocol = LanSession.RoomProtocol;
            Check(LanJoinPayload.TryEncode(protocol, a, out var payload) && payload.Length <= LanJoinPayload.MaximumBytes, "bounded encoded claim");
            Check(LanJoinPayload.TryDecode(payload, protocol, out var decoded) && decoded == a, "claim round trip");
            void Reject(byte[] value, string expected, string why) => Check(!LanJoinPayload.TryDecode(value, expected, out var id) && id == Guid.Empty, why);
            Reject(null, protocol, "null"); Reject(new byte[98], protocol, "oversized");
            Reject(Encoding.ASCII.GetBytes(protocol), protocol, "old unframed version");
            Reject(payload, protocol + "x", "version mismatch"); Reject(payload, "bad protocol", "invalid expected protocol");
            foreach (int index in new[] { 0, protocol.Length, payload.Length - 1 })
            { var bad = (byte[])payload.Clone(); bad[index] = 255; Reject(bad, protocol, "bad byte at " + index); }
            Reject(Encoding.ASCII.GetBytes(protocol + "\n" + new string('A', 32)), protocol, "noncanonical uppercase");
            Reject(Encoding.ASCII.GetBytes(protocol + "\n" + new string('0', 32)), protocol, "empty profile");
            Reject(Encoding.ASCII.GetBytes(protocol + "\n" + a.ToString("N") + "x"), protocol, "trailing data");
            Check(!LanJoinPayload.TryEncode(protocol, Guid.Empty, out var empty) && empty == null, "empty encode denied");
            foreach (string invalid in new[] { null, "", "bad\nversion", "nonascii-\u00e9", new string('x', 65) })
                Check(!LanJoinPayload.TryEncode(invalid, a, out var data) && data == null, "invalid protocol encode denied");
            Check(LanJoinPayload.TryEncode(new string('x', 64), a, out var max) && max.Length == 97 &&
                LanJoinPayload.TryDecode(max, new string('x', 64), out _), "maximum exact payload");

            var registry = new LanParticipantRegistry();
            Check(!registry.TryBind(Guid.Empty, 0, out _, out _) && !registry.TryBind(a, ulong.MaxValue, out _, out _), "invalid bindings denied");
            Check(registry.TryBind(a, 0, out ulong first, out bool known) && first == 1 && !known, "host connection zero valid");
            Check(registry.TryBind(b, 5, out ulong second, out known) && second != first && !known, "different connection and profile");
            Check(!registry.TryBind(a, 6, out var denied, out known) && denied == 0 && !known, "duplicate active profile denied");
            Check(!registry.TryBind(Guid.NewGuid(), 5, out _, out _) && registry.ActiveCount == 2 && registry.RememberedCount == 2, "duplicate connection has no mutation");
            Check(registry.Release(0) && registry.TryBind(a, 9, out ulong returned, out known) && returned == first && known, "rejoin preserves participant across connection changes");
            Check(!registry.Release(0) && registry.TryGetParticipant(9, out returned) && returned == first, "stale disconnect cannot remove replacement");
            Check(!registry.TryGetParticipant(0, out returned) && returned == 0, "departed connection no longer resolves");
            Check(registry.TryBind(Guid.NewGuid(), 10, out _, out _) && registry.TryBind(Guid.NewGuid(), 11, out _, out _) &&
                !registry.TryBind(Guid.NewGuid(), 12, out _, out _) && registry.ActiveCount == 4 && registry.RememberedCount == 4, "four active limit atomic");
            registry.Clear();
            Check(registry.ActiveCount == 0 && registry.RememberedCount == 0 && !registry.TryGetParticipant(9, out _), "host reset clears all mappings");
            for (int i = 0; i < LanParticipantRegistry.MaximumRemembered; i++)
            {
                Guid profile = i == 0 ? a : Guid.NewGuid();
                Check(registry.TryBind(profile, (ulong)i, out ulong id, out known) && id == (ulong)i + 1 && !known && registry.Release((ulong)i), "bounded remembered entry " + i);
            }
            Check(!registry.TryBind(Guid.NewGuid(), 100, out _, out _) && registry.ActiveCount == 0 && registry.RememberedCount == 64, "remembered cap rejects without mutation");
            Check(registry.TryBind(a, 101, out returned, out known) && returned == 1 && known, "known profile can return at history cap");
            registry.Clear(); Check(registry.TryBind(a, 0, out returned, out known) && returned == 1 && !known, "fresh hosting session starts fresh history");

            string folder = Path.GetFullPath(Path.Combine("TestResults/LanIdentityChecks", Guid.NewGuid().ToString("N")));
            Check(LanLocalIdentity.TryLoad(folder, 0, true, out var host) && LanLocalIdentity.TryLoad(folder, 0, false, out var client) && host != client, "default host/client profiles distinct on one PC");
            for (int i = 0; i <= 3; i++)
            {
                Check(LanLocalIdentity.TryLoad(folder, i, false, out var saved) && LanLocalIdentity.TryLoad(folder, i, false, out var loaded) && saved == loaded, "persisted local client " + i);
                Check(LanLocalIdentity.TryLoad(folder, i, true, out var localHost) && localHost != saved, "host distinct for profile " + i);
            }
            Check(!LanLocalIdentity.TryLoad(folder, -1, false, out _) && !LanLocalIdentity.TryLoad(folder, 4, false, out _), "out of range profile denied");
            string corrupt = Path.Combine(folder, "client-3.id"); File.WriteAllText(corrupt, "corrupt");
            Check(!LanLocalIdentity.TryLoad(folder, 3, false, out _) && File.ReadAllText(corrupt) == "corrupt", "corrupt data not silently replaced");
            Check(LanLocalIdentity.ProfileFor(new[] { "-lanProfile", "2", "-cctvSlot", "1" }) == 2, "explicit profile wins");
            foreach (string value in new[] { "-1", "4", "nonsense" }) Check(LanLocalIdentity.ProfileFor(new[] { "-lanProfile", value }) == -1, "invalid explicit profile");
            Check(LanLocalIdentity.ProfileFor(new[] { "-lanProfile" }) == -1 && LanLocalIdentity.ProfileFor(Array.Empty<string>()) == 0, "missing/default profile");
            Check(LanLocalIdentity.DirectoryFor(new[] { "-lanProfileDirectory", folder, "-cctvLifecycleFolder", "ignored" }) == folder, "explicit directory wins");
            foreach (var args in new[] { new[] { "-lanProfileDirectory" }, new[] { "-lanProfileDirectory", " " } })
            {
                bool rejected = false; try { LanLocalIdentity.DirectoryFor(args); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "malformed explicit directory cannot silently switch identity storage");
            }
            Debug.Log("[BPVP-LAN-IDENTITY-CHECKS] PASS checks=" + checks + "; payload, active/remembered identity mapping, stale release, limits and local persistence. Not live spectator admission.");
        }
    }
}
