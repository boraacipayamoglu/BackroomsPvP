namespace BackroomsPvP
{
    // Presentation policy only. Received profiles still drive the unchanged voice permission rules.
    public static class VoicePanelText
    {
        public static string LocalStatus(VoiceRole role,VoiceLifeState life,int room,int area,bool pvp) =>
            role+" / "+life+(pvp?"":" | Room "+room+" | Area "+area);
        public static string Participant(ulong id,ulong localId,VoiceRole role,VoiceLifeState life,int room,int area,bool pvp,bool restricted)
        {
            bool self=id==localId;
            string name="Player "+id+(self?" (you)":"");
            if(pvp && !self)return name;
            return name+": "+role+" / "+life+(!pvp && !restricted?" / Room "+room+" / Area "+area:"");
        }
    }
}
