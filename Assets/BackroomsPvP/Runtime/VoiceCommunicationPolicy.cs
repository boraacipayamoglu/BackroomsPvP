namespace BackroomsPvP
{
    public static class VoiceCommunicationPolicy
    {
        public static bool AllowsChannel(VoiceContext context,VoiceChannel channel) => context.IsUsable &&
            (context.Scope==VoiceScope.Party ? channel==VoiceChannel.Party :
                channel==VoiceChannel.Proximity || channel==VoiceChannel.Radio ||
                context.Scope==VoiceScope.Round && channel==VoiceChannel.Camera);
        public static bool CanReceive(VoiceContext context,VoiceParticipant sender,VoiceParticipant recipient,VoiceChannel channel)
            => CanReceive(context,sender,recipient,channel,FloorCommunicationDefinition.ThreeRoomPrototype);
        public static bool CanReceive(VoiceContext context,VoiceParticipant sender,VoiceParticipant recipient,VoiceChannel channel,
            FloorCommunicationDefinition definition)
        {
            if(!AllowsChannel(context,channel) || sender.ClientId==ulong.MaxValue || recipient.ClientId==ulong.MaxValue ||
                sender.ClientId==recipient.ClientId)return false;
            // Caller supplies connected, spawned, server-owned participants. Party permissions ignore gameplay profiles.
            return context.Scope==VoiceScope.Party || VoiceRoutingPolicy.CanReceive(sender,recipient,channel,definition);
        }
    }
}
