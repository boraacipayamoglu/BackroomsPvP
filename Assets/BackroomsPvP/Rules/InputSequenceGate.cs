namespace BackroomsPvP
{
    // A player object's continuous input stream. Keep across run/life transitions;
    // reset only when that network object spawns/despawns. Validate the request first.
    public struct InputSequenceGate
    {
        public bool HasValue { get; private set; }
        public uint Latest { get; private set; }

        public bool TryAccept(uint sequence)
        {
            // Serial arithmetic permits wraparound. Equal, older and the ambiguous
            // half-range distance are rejected without changing the accepted value.
            if (HasValue && unchecked((int)(sequence - Latest)) <= 0) return false;
            Latest = sequence;
            HasValue = true;
            return true;
        }
    }
}
