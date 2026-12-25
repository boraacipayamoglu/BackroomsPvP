using System;
using Unity.Netcode;

namespace BackroomsPvP
{
    public enum PvpPhase : byte { TechnicalTest, Lobby, Running, Intermission }
    public enum PvpStopReason : byte { None, PlayerLeft, HostEnded, MonsterWon, SurvivorsWon, EveryoneDefeated, FloorUnavailable }

    // One server-written snapshot keeps the roster, random assignment and round context together.
    public struct PvpLobbyState : INetworkSerializable, IEquatable<PvpLobbyState>
    {
        public PvpPhase Phase;
        public PvpStopReason Reason;
        public uint Round;
        public byte Floor;
        // The authored layout the round shows (FloorLayouts). Floor is the step of the journey.
        public byte Layout;
        // The host's choice in the lobby (decision 137): the monster walks 5.0 m/s in place of 4.8. It stays until the host changes it.
        public bool FastMonster;
        public ulong Player0, Player1, Player2, Player3, Monster, Departed;
        public bool InProgress => Phase == PvpPhase.Running || Phase == PvpPhase.Intermission;
        public static PvpLobbyState Empty => new PvpLobbyState { Phase = PvpPhase.Lobby,
            Player0 = ulong.MaxValue, Player1 = ulong.MaxValue, Player2 = ulong.MaxValue,
            Player3 = ulong.MaxValue, Monster = ulong.MaxValue, Departed = ulong.MaxValue };
        public ulong PlayerAt(int index) => index == 0 ? Player0 : index == 1 ? Player1 : index == 2 ? Player2 :
            index == 3 ? Player3 : throw new ArgumentOutOfRangeException(nameof(index));
        public int Count => (Player0 == ulong.MaxValue ? 0 : 1) + (Player1 == ulong.MaxValue ? 0 : 1) +
            (Player2 == ulong.MaxValue ? 0 : 1) + (Player3 == ulong.MaxValue ? 0 : 1);

        public VoiceRole RoleOf(ulong id)
        {
            if (!InProgress || id == ulong.MaxValue) return VoiceRole.Unknown;
            for (int i = 0; i < 4; i++) if (PlayerAt(i) == id) return id == Monster ? VoiceRole.Monster : VoiceRole.Survivor;
            return VoiceRole.Unknown;
        }

        public bool TryStart(int randomIndex, out PvpLobbyState started)
        {
            started = this;
            if (Phase != PvpPhase.Lobby || Count != 4 || randomIndex < 0 || randomIndex > 3) return false;
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (PlayerAt(i) == PlayerAt(j)) return false;
            started.Phase = PvpPhase.Running; started.Round++; started.Monster = PlayerAt(randomIndex);
            started.Reason = PvpStopReason.None; started.Departed = ulong.MaxValue;
            return true;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Phase); serializer.SerializeValue(ref Reason); serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Floor); serializer.SerializeValue(ref Layout); serializer.SerializeValue(ref FastMonster);
            serializer.SerializeValue(ref Player0); serializer.SerializeValue(ref Player1);
            serializer.SerializeValue(ref Player2); serializer.SerializeValue(ref Player3);
            serializer.SerializeValue(ref Monster); serializer.SerializeValue(ref Departed);
        }

        public bool Equals(PvpLobbyState other) => Phase == other.Phase && Reason == other.Reason && Round == other.Round &&
            Floor == other.Floor && Layout == other.Layout && FastMonster == other.FastMonster &&
            Player0 == other.Player0 && Player1 == other.Player1 && Player2 == other.Player2 && Player3 == other.Player3 &&
            Monster == other.Monster && Departed == other.Departed;
    }
}
