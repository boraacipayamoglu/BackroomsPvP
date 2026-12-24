namespace BackroomsPvP
{
    // Presentation policy only. Received profiles still drive the unchanged voice permission rules.
    public static class VoicePanelText
    {
        // The new Floor 1 has no radio, and its pipes carry a nearby voice (decision 135).
        public static string Title(bool party,bool radio) =>
            "VOICE SETUP | "+(party?"V talk to everyone":radio?"V nearby / B radio":"V nearby")+" | Esc releases mouse";
        public static string Keys(bool station,bool radio) =>
            (station?"V: nearby at the station. ":radio?"V: nearby within your sector (8 m). ":
                "V: nearby within your sector (8 m), and into the pipe at the fire and the right one at the symbols. ")+
            (!radio?"This floor has no radio.":station?"B: same-sector radio.":"B: survivors in the same sector, any distance.");
        public static string Prisoner(bool radio) =>
            radio?"Call a teammate. They must aim at you and hold E for 2 s.":"Everyone within 8 m hears you, the monster too.\nA friend must aim at you and hold E for 2 s.";
        // What a survivor reads at a pipe, and while they hold B where there is no radio; null for nothing. at: the end beside
        // them. open: its other end is out of the wall. talks: V is down. free: not a prisoner and not at the Security seat.
        // The symbols hang between two pipes: whoever reads them may look at one and stand nearer to the other.
        public static string TalkLine(PipeMouth at,bool open,bool microphone,bool talks,bool radioAsked,bool free)
        {
            bool takes=free && StoneSet.ComesOut(at)!=PipeMouth.None;
            string pipe=at==PipeMouth.Out?"right pipe":"pipe";
            if(takes && open && microphone && talks)return "You talk into the "+pipe+".";
            if(radioAsked)return "No radio on this floor."+(free?" Talk nearby or through the pipes.":"");
            if(takes)return !open?"The "+pipe+" is blocked. Its other end is still in the wall.":microphone?"Hold V to talk into the "+pipe+".":
                "Your microphone is off. Press Esc and click Enable microphone, then V talks into the "+pipe+".";
            return free && at!=PipeMouth.None && talks?(at==PipeMouth.In?"The left pipe":"This pipe")+" does not carry your voice back. Knock on it to answer.":null;
        }
        public static string Idle(bool station,bool radio) =>
            "Push-to-talk idle. "+(station?"Hold V":"Click the world, then hold V")+(radio?" or B":"")+(station?" at the station.":".");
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
