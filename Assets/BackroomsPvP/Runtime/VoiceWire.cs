using Unity.Netcode;

namespace BackroomsPvP
{
    public static class VoiceWire
    {
        public const int ContextBytes=sizeof(ulong)+sizeof(byte)+sizeof(uint)+sizeof(ulong);
        public const int StateHeaderBytes=sizeof(uint)+ContextBytes+sizeof(byte);
        public const int FrameHeaderBytes=StateHeaderBytes+sizeof(uint);
        public const int UpBytes=FrameHeaderBytes+VoiceAudioBuffer.FrameBytes, DownBytes=UpBytes+8;
        public static void WriteContext(FastBufferWriter writer,VoiceContext context)
        {
            writer.WriteValueSafe(context.Session);writer.WriteValueSafe((byte)context.Scope);writer.WriteValueSafe(context.Stamp);
            writer.WriteValueSafe(context.Topology);
        }
        // Call only after the enclosing message's exact byte-count checks.
        public static VoiceContext ReadContext(FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong session);reader.ReadValueSafe(out byte scope);reader.ReadValueSafe(out uint stamp);
            reader.ReadValueSafe(out ulong topology);
            return new VoiceContext(session,(VoiceScope)scope,stamp,topology);
        }
        public static void WriteFrameHeader(FastBufferWriter writer,uint revision,VoiceContext context,VoiceChannel channel,uint sequence)
        {
            writer.WriteValueSafe(revision);WriteContext(writer,context);writer.WriteValueSafe((byte)channel);writer.WriteValueSafe(sequence);
        }
        public static void ReadFrameHeader(FastBufferReader reader,out uint revision,out VoiceContext context,out VoiceChannel channel,out uint sequence)
        {
            reader.ReadValueSafe(out revision);context=ReadContext(reader);reader.ReadValueSafe(out byte rawChannel);
            channel=(VoiceChannel)rawChannel;reader.ReadValueSafe(out sequence);
        }
    }
}
