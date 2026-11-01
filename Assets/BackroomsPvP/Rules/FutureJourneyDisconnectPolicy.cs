namespace BackroomsPvP
{
    public enum JourneyDepartureOutcome : byte { Invalid, Continue, Interrupted, MonsterWin }

    // Selected future rules only. No connection, identity, avatar or live round mutation occurs here.
    public static class FutureJourneyDisconnectPolicy
    {
        public static bool TryEvaluateAfterDeparture(bool authorityAvailable, bool monsterConnected,
            int connectedParticipants, int freeSurvivors, out JourneyDepartureOutcome outcome)
        {
            outcome = JourneyDepartureOutcome.Invalid;
            int monsterCount = monsterConnected ? 1 : 0;
            // Counts are server facts AFTER removal. Spectators count as connected, never as free survivors.
            if (connectedParticipants < monsterCount || connectedParticipants > 3 + monsterCount ||
                freeSurvivors < 0 || freeSurvivors > 3 || freeSurvivors > connectedParticipants - monsterCount) return false;
            outcome = !authorityAvailable || !monsterConnected || connectedParticipants == 0 ? JourneyDepartureOutcome.Interrupted :
                freeSurvivors == 0 ? JourneyDepartureOutcome.MonsterWin : JourneyDepartureOutcome.Continue;
            return true;
        }

        // This evaluates eligibility from trusted facts, not authentication or admission by itself.
        public static bool CanRejoinAsSpectator(bool journeyRunning, bool verifiedOriginalParticipant,
            bool alreadyConnected, int connectedParticipants) =>
            journeyRunning && verifiedOriginalParticipant && !alreadyConnected &&
            connectedParticipants >= 1 && connectedParticipants < 4;
    }
}
