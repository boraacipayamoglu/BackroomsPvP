namespace BackroomsPvP
{
    public static class VoiceInputPolicy
    {
        public static VoiceChannel Channel(VoiceScope scope,bool microphoneEnabled,bool canSpeak,bool focused,
            bool pointerCapturedOrStation,bool proximityKey,bool radioKey)
        {
            if(!microphoneEnabled || !canSpeak || !focused)return VoiceChannel.Unknown;
            if(scope==VoiceScope.Party)return proximityKey?VoiceChannel.Party:VoiceChannel.Unknown;
            if((scope!=VoiceScope.Technical && scope!=VoiceScope.Round) || !pointerCapturedOrStation)return VoiceChannel.Unknown;
            return radioKey?VoiceChannel.Radio:proximityKey?VoiceChannel.Proximity:VoiceChannel.Unknown;
        }
    }
}
