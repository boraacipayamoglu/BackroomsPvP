namespace BackroomsPvP
{
    // Transition decisions only. The NetworkBehaviour adapter owns the commits and scene work.
    public static class RoundLifecycleRules
    {
        public static bool TryStart(PvpLobbyState current, uint stamp, int monsterIndex,
            out PvpLobbyState next, out uint nextStamp)
        {
            next = current; nextStamp = stamp;
            if ((stamp & 1) != 0 || !current.TryStart(monsterIndex,out var started)) return false;
            next = started; nextStamp = unchecked(stamp + 2); return true;
        }

        public static bool ValidRunningRoster(PvpLobbyState current)
            => current.Phase == PvpPhase.Running && ValidAcceptedRoster(current);

        private static bool ValidAcceptedRoster(PvpLobbyState current)
        {
            if (!current.InProgress || current.Count != 4 || current.RoleOf(current.Monster) != VoiceRole.Monster) return false;
            for (int i=0;i<4;i++) for (int j=i+1;j<4;j++) if (current.PlayerAt(i) == current.PlayerAt(j)) return false;
            return true;
        }

        public static bool TryStop(PvpLobbyState current, uint stamp, PvpStopReason reason, ulong departed,
            out PvpLobbyState next, out uint nextStamp)
        {
            next = current; nextStamp = stamp;
            if ((stamp & 1) != 0 || !ValidAcceptedRoster(current) || reason < PvpStopReason.PlayerLeft ||
                reason > PvpStopReason.FloorUnavailable) return false;
            if (reason == PvpStopReason.PlayerLeft ? current.RoleOf(departed) == VoiceRole.Unknown : departed != ulong.MaxValue) return false;
            next.Phase = PvpPhase.Lobby; next.Reason = reason; next.Departed = departed; next.Monster = ulong.MaxValue;
            next.Floor = 0; next.Layout = FloorLayouts.Base;
            nextStamp = unchecked(stamp + 2); return true;
        }

        public static bool TryCompleteNeutral(uint stamp, out uint next)
        { next = stamp; if ((stamp & 1) != 0) return false; next = unchecked(stamp + 1); return true; }
        public static bool TryRestartNeutral(uint stamp, out uint next)
        { next = stamp; if ((stamp & 1) == 0) return false; next = unchecked(stamp + 1); return true; }
    }
}
