namespace BackroomsPvP
{
    public static class VoiceInputPolicy
    {
        // On a floor without a radio (decision 135) B does nothing, and V still talks while B is down.
        public static VoiceChannel Channel(VoiceScope scope,bool microphoneEnabled,bool canSpeak,bool focused,
            bool pointerCapturedOrStation,bool proximityKey,bool radioKey,bool radio=true)
        {
            if(!microphoneEnabled || !canSpeak || !focused)return VoiceChannel.Unknown;
            if(scope==VoiceScope.Party)return proximityKey?VoiceChannel.Party:VoiceChannel.Unknown;
            if((scope!=VoiceScope.Technical && scope!=VoiceScope.Round) || !pointerCapturedOrStation)return VoiceChannel.Unknown;
            return radioKey && radio?VoiceChannel.Radio:proximityKey?VoiceChannel.Proximity:VoiceChannel.Unknown;
        }
    }
}
