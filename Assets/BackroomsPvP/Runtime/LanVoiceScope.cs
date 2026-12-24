namespace BackroomsPvP
{
    public sealed partial class LanVoice
    {
        private ulong voiceSession;
        private VoiceContext communicationContext;
        private bool hasCommunicationContext;
        private FloorCommunicationDefinition topologyDefinition;
        private string topologyLayout;
        private int topologyFloor;
        private ulong topologyId;
        public VoiceContext CommunicationContext => communicationContext;
        public bool PartyVoice => HasCurrentVoiceContext && communicationContext.Scope==VoiceScope.Party;
        // The layout whose voice areas a running round uses (FloorLayouts).
        private int SpatialLayout => RoomTestRun.Active is { PvpRunning: true } run &&
            run.Session != null && run.Session.Rooms == roomLayout ? run.Lobby.Layout : FloorLayouts.Base;
        private FloorCommunicationDefinition SpatialCommunication => !AutomaticRooms?FloorCommunicationDefinition.ThreeRoomPrototype:
            roomLayout.TryGetCommunication(SpatialLayout, out var definition)?definition:null;
        // The new Floor 1 has none (decision 135).
        public bool HasRadio => SpatialCommunication is { RadioLinkCount: > 0 };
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
                var result = run.PvpRunning
                    ? new VoiceContext(voiceSession, VoiceScope.Round, run.Stamp, RoundTopology(run))
                    : new VoiceContext(voiceSession, VoiceScope.Party, run.Stamp);
                return result.IsValid?result:new VoiceContext(voiceSession,VoiceScope.Unavailable,0);
            }
        }

        private ulong RoundTopology(RoomTestRun run)
        {
            var definition = SpatialCommunication;
            return definition == null ? 0 : TopologyFor(run, definition, run.Lobby.Layout, run.Lobby.Floor);
        }

        // The content comes from the layout; the ID also fences the journey's floors from each other.
        private ulong TopologyFor(RoomTestRun run, FloorCommunicationDefinition definition, int layout, int floor)
        {
            FloorContentIdentity content = run.AcceptedContent;
            if (!manager.IsServer && !roomLayout.TryGetContentIdentity(layout, out content)) return 0;
            if (content == null) return 0;
            if (topologyDefinition != definition || topologyLayout != content.ResultTag || topologyFloor != floor)
            {
                topologyDefinition = definition;
                topologyLayout = content.ResultTag;
                topologyFloor = floor;
                topologyId = definition.FloorVoiceId(content, floor);
            }
            return topologyId;
        }
    }
}
