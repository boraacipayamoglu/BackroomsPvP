namespace BackroomsPvP
{
    // Serial revisions identify an unchanged permission context, not an authentication credential.
    public static class VoiceRevisionPolicy
    {
        public static uint Next(uint current) { uint next = unchecked(current+1); return next == 0 ? 1u : next; }
        public static bool Newer(uint value,uint previous) => value != 0 && unchecked((int)(value-previous)) > 0;
        public static bool AtLeast(uint value,uint minimum) => value != 0 && minimum != 0 && unchecked((int)(value-minimum)) >= 0;
        public static bool AcceptUp(uint packet,uint current,uint senderSince) => current != 0 && AtLeast(packet,senderSince) &&
            unchecked((int)(current-packet)) >= 0;
        // Only for messages already authenticated as coming from the server. Their newer state message
        // may still be in transit; refusing those frames would interrupt unrelated conversations.
        public static bool AcceptDown(uint packet,uint senderSince,uint recipientSince) =>
            AtLeast(packet,senderSince) && AtLeast(packet,recipientSince);
    }
}
