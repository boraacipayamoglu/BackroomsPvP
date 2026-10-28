namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private ulong voiceSession;
        private VoiceContext communicationContext;
        private bool hasCommunicationContext;
        public VoiceContext CommunicationContext => communicationContext;
        public bool PartyVoice => HasCurrentVoiceContext && communicationContext.Scope==VoiceScope.Party;
        private FloorCommunicationDefinition SpatialCommunication => !AutomaticRooms?FloorCommunicationDefinition.ThreeRoomPrototype:
            roomLayout.TryGetCommunication(out var definition)?definition:null;
        private bool HasCurrentVoiceContext => hasCommunicationContext && communicationContext.IsUsable && communicationContext.Equals(LiveVoiceContext);
        private VoiceContext LiveVoiceContext
        {
            get
            {
                if(manager==null || !manager.IsConnectedClient || manager.ShutdownInProgress || messaging==null || voiceSession==0)
                    return new VoiceContext(voiceSession,VoiceScope.Unavailable,0);
                if(!AutomaticRooms)return new VoiceContext(voiceSession,VoiceScope.Technical,0);
                var run=RoomTestRun.Active;
                if(run==null || !run.IsSpawned || run.Session==null || run.Session.Rooms!=roomLayout)
                    return new VoiceContext(voiceSession,VoiceScope.Unavailable,0);
                if(!run.PvpEnabled)return new VoiceContext(voiceSession,VoiceScope.Technical,0);
                var result=new VoiceContext(voiceSession,run.PvpRunning?VoiceScope.Round:VoiceScope.Party,run.Stamp);
                return result.IsValid?result:new VoiceContext(voiceSession,VoiceScope.Unavailable,0);
            }
        }
    }
}
