using Unity.Netcode;

namespace BackroomsPvP
{
    // Fixed, bounded wire payload. No free text, puzzle lookup, sender identity or claimed position.
    public struct SymbolMessage
    {
        public const int Bytes = 18;
        public const string Alphabet = "0123456789+X=?";
        public uint Stamp, Revision, Sequence;
        public VoiceChannel Channel;
        public string Text;

        public static bool ValidText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 4) return false;
            foreach (char symbol in text) if (Alphabet.IndexOf(symbol) < 0) return false;
            return true;
        }

        public void Write(FastBufferWriter writer)
        {
            writer.WriteValueSafe(Stamp); writer.WriteValueSafe(Revision); writer.WriteValueSafe(Sequence);
            writer.WriteValueSafe((byte)Channel); writer.WriteValueSafe((byte)Text.Length);
            for (int i = 0; i < 4; i++) writer.WriteValueSafe(i < Text.Length ? (byte)Text[i] : (byte)0);
        }

        public static bool Read(FastBufferReader reader, out SymbolMessage message)
        {
            message = default;
            if (reader.Length - reader.Position != Bytes) return false;
            reader.ReadValueSafe(out message.Stamp); reader.ReadValueSafe(out message.Revision);
            reader.ReadValueSafe(out message.Sequence); reader.ReadValueSafe(out byte channel);
            reader.ReadValueSafe(out byte length);
            if (length < 1 || length > 4 || (channel != (byte)VoiceChannel.Proximity && channel != (byte)VoiceChannel.Radio)) return false;
            var characters = new char[length];
            for (int i = 0; i < 4; i++)
            {
                reader.ReadValueSafe(out byte symbol);
                if (i < length) characters[i] = (char)symbol;
                else if (symbol != 0) return false;
            }
            message.Channel = (VoiceChannel)channel;
            message.Text = new string(characters);
            return ValidText(message.Text);
        }
    }
}
