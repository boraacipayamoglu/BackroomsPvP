using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class SymbolMessageChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Symbol Message Checks")]
        public static void Run()
        {
            int cases = 0;
            foreach (string text in new[] { "0", "0120", "+X=+", "?", "9876" })
            foreach (var channel in new[] { VoiceChannel.Proximity, VoiceChannel.Radio })
            {
                byte[] bytes = Encode(text, channel);
                using var reader = new FastBufferReader(bytes, Allocator.Temp);
                Require(bytes.Length == 18 && SymbolMessage.Read(reader, out var message) &&
                    message.Text == text && message.Channel == channel && message.Stamp == 42 &&
                    message.Revision == 17 && message.Sequence == uint.MaxValue, "Round-trip lost text or context.");
                // NGO readers can start after a consumed message header. Validate unread length, not total length.
                var prefixed = new byte[bytes.Length + 5]; Array.Copy(bytes, 0, prefixed, 5, bytes.Length);
                using var afterHeader = new FastBufferReader(prefixed, Allocator.Temp);
                afterHeader.Seek(5);
                Require(SymbolMessage.Read(afterHeader, out message) && message.Text == text, "Consumed header rejected.");
                cases += 2;
            }
            byte[] valid = Encode("0", VoiceChannel.Proximity);
            for (int length = 0; length <= 20; length++)
            {
                if (length == 18) continue;
                var resized = new byte[length]; Array.Copy(valid, resized, Math.Min(length, valid.Length));
                Reject(resized); cases++;
            }
            // All invalid byte values for channel, count and character fields, plus nonzero padding.
            for (int value = 0; value <= byte.MaxValue; value++)
            {
                if (value != (byte)VoiceChannel.Proximity && value != (byte)VoiceChannel.Radio)
                { Reject(Changed(valid, 12, (byte)value)); cases++; }
                if (value < 1 || value > 4) { Reject(Changed(valid, 13, (byte)value)); cases++; }
                if (SymbolMessage.Alphabet.IndexOf((char)value) < 0)
                { Reject(Changed(valid, 14, (byte)value)); cases++; }
                if (value > 0) { Reject(Changed(valid, 17, (byte)value)); cases++; }
            }
            foreach (string invalid in new[] { null, "", "12345", "<b>", "é", "\n", "x", "1 2" })
            { Require(!SymbolMessage.ValidText(invalid), "Invalid local draft accepted."); cases++; }
            Debug.Log("[BPVP-SYMBOL-CHECKS] PASS cases=" + cases +
                ": leading zeros, symbols, context, consumed headers, exact bounds, malformed fields and drafts.");
        }

        private static byte[] Encode(string text, VoiceChannel channel)
        {
            using var writer = new FastBufferWriter(SymbolMessage.Bytes, Allocator.Temp);
            new SymbolMessage { Stamp = 42, Revision = 17, Sequence = uint.MaxValue, Channel = channel, Text = text }.Write(writer);
            return writer.ToArray();
        }

        private static byte[] Changed(byte[] input, int index, byte value)
        { var copy = (byte[])input.Clone(); copy[index] = value; return copy; }

        private static void Reject(byte[] bytes)
        { using var reader = new FastBufferReader(bytes, Allocator.Temp); Require(!SymbolMessage.Read(reader, out _), "Malformed payload accepted."); }

        private static void Require(bool valid, string message)
        { if (!valid) throw new InvalidOperationException("Symbol message checks: " + message); }
    }
}
