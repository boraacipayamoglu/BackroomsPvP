namespace BackroomsPvP
{
    // Which authored layout a round shows (PvpLobbyState.Layout). PvpLobbyState.Floor stays the step of the journey.
    // The IDs match the old floor numbers, so the journey's Floor 2 keeps layout 2 (decision 128).
    public static class FloorLayouts
    {
        public const byte Base = 0, Ventilation = 2, NewFloorOne = 3;
    }
}
