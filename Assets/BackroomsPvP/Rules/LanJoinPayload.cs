using System;

namespace BackroomsPvP
{
    public static class LanJoinPayload
    {
        public const int MaximumBytes = 97;
        private static bool ValidProtocol(string protocol)
        {
            if (string.IsNullOrEmpty(protocol) || protocol.Length > 64) return false;
            foreach (char c in protocol) if (c < 33 || c > 126) return false;
            return true;
        }
        public static bool TryEncode(string protocol, Guid profile, out byte[] data)
        {
            data = null;
            if (!ValidProtocol(protocol) || profile == Guid.Empty) return false;
            string text = protocol + "\n" + profile.ToString("N"); data = new byte[text.Length];
            for (int i = 0; i < text.Length; i++) data[i] = (byte)text[i];
            return true;
        }
        public static bool TryDecode(byte[] data, string expectedProtocol, out Guid profile)
        {
            profile = Guid.Empty;
            if (!ValidProtocol(expectedProtocol) || data == null || data.Length > MaximumBytes ||
                data.Length != expectedProtocol.Length + 33) return false;
            for (int i = 0; i < expectedProtocol.Length; i++) if (data[i] != (byte)expectedProtocol[i]) return false;
            if (data[expectedProtocol.Length] != 10) return false;
            var chars = new char[32];
            for (int i = 0; i < chars.Length; i++)
            {
                byte b = data[expectedProtocol.Length + 1 + i];
                if (!((b >= '0' && b <= '9') || (b >= 'a' && b <= 'f'))) return false;
                chars[i] = (char)b;
            }
            return Guid.TryParseExact(new string(chars), "N", out profile) && profile != Guid.Empty;
        }
    }
}
